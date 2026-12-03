using System;
using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    // One transaction owns resource preparation, scene activation, view readiness and energy reservation.
    public sealed partial class MenuNavigationSystem : AbstractSystem
    {
        private const float SweepSeconds=.85f,FullHoldSeconds=.12f;
        public float ForegroundTimeoutSeconds { get; set; }=30f;
        private MenuModel menu;private ProgressModel progress;private LevelModel levelModel;
        private WalletSystem wallet;private ISceneLoadingGateway gateway;private ILevelPresentationProvider provider;
        private Request request;private long generation,activeGeneration;private bool recovering;private int lastAdvancedFrame=-1;
        private ILevelPreparation activeContent;private bool releasedContent;
        public long PendingGeneration=>request!=null&&!request.Abandoned?request.Generation:0;
        public PreparedLevel PreparedContent=>request!=null&&!request.Abandoned?request.Content?.Content:null;
        private sealed class Request
        {
            public long Generation;public int Level;public string Scene,RecoveryNotice;public MenuTab Tab;
            public bool Charged,SceneDone,ViewReady,Preview,Abandoned,CleanupStarted,OwnerReleased;
            public float Elapsed,FullHold;public bool FullBarRendered;
            public ILevelPreparation Content;public Action Prepared;
            public ISceneLoadingOperation Operation;public Action SceneCompleted;
            public ILevelResourceOperation Cleanup;public Action Cleaned;
            public UnityEngine.Events.UnityAction OwnerlessTick;
        }
        protected override void OnInit()
        {
            menu=this.GetModel<MenuModel>();progress=this.GetModel<ProgressModel>();levelModel=this.GetModel<LevelModel>();
            wallet=this.GetSystem<WalletSystem>();gateway=this.GetUtility<ISceneLoadingGateway>();
            provider=this.GetUtility<ILevelPresentationProvider>();
        }
        private bool Blocked=>recovering||request!=null||menu.Loading.Value||menu.SettingsOpen.Value||menu.ShopPurchaseOpen.Value||menu.LevelQuitOpen.Value||menu.EnergyShortageOpen.Value
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            ||menu.DeveloperPanelOpen.Value||menu.DeveloperBusy.Value
#endif
            ;
        internal bool Open(int level,MenuTab menuTab=MenuTab.Home)
        {
            if(Blocked)return false;
            if(level==0&&(menuTab<MenuTab.Shop||menuTab>MenuTab.Levels))return false;
            if(level<0)level=progress.PlayableLevel;
            var scene=level==0?"MainMenu":LevelCatalog.GameplayScene;
            if(level<0||level>LevelCatalog.Count||level>progress.PlayableLevel||!gateway.CanLoad(scene)||(level>0&&!provider.Contains(level)))
            {menu.Notice.Value="This level is not available yet.";return false;}
            return Begin(scene,level,level>0,level>0&&gateway.ActiveSceneName=="MainMenu",menuTab,false);
        }
        internal bool StartGame()
        {
            if(Blocked||gateway.ActiveSceneName!="Startup")return false;
            if(!gateway.CanLoad("MainMenu")){menu.Notice.Value="Unable to open this page. Please try again.";return false;}
            return Begin("MainMenu",0,false,true,MenuTab.Home,false);
        }
        internal bool SkipStartup()
        {
            var next=request;
            if(gateway.ActiveSceneName!="Startup"||next==null||next.Abandoned||next.OwnerReleased||
                next.Level!=0||next.Scene!="MainMenu"||next.Operation==null||!menu.Loading.Value)return false;
            // Native loading still waits for readiness; only the decorative sweep/hold is skipped.
            menu.LoadingProgress.Value=1;next.FullBarRendered=true;next.FullHold=FullHoldSeconds;
            next.Operation.AllowActivation=true;
            return true;
        }
        internal bool ConfirmLevelQuit()
        {
            if(request!=null||!menu.LevelQuitOpen.Value||menu.Loading.Value||menu.SettingsOpen.Value||
                menu.ShopPurchaseOpen.Value||menu.EnergyShortageOpen.Value||gateway.ActiveSceneName!=LevelCatalog.GameplayScene||levelModel.CurrentLevel<1)return false;
            if(!gateway.CanLoad("MainMenu")){menu.Notice.Value="Unable to open this page. Please try again.";return false;}
            return Begin("MainMenu",0,false,false,MenuTab.Home,false);
        }
#if UNITY_EDITOR
        internal bool Preview(int level)
        {
            if(request!=null||gateway.ActiveSceneName!=LevelCatalog.GameplayScene||!provider.Contains(level))return false;
            return Begin(LevelCatalog.GameplayScene,level,false,false,MenuTab.Home,true);
        }
#endif
        private bool Begin(string scene,int level,bool spend,bool transition,MenuTab tab,bool preview,string recoveryNotice=null)
        {
            var next=new Request{Generation=++generation,Level=level,Scene=scene,Tab=tab,Preview=preview,SceneDone=preview,RecoveryNotice=recoveryNotice};
            // Reserve transaction identity before wallet observers can reenter navigation.
            request=next;
            if(spend&&!wallet.TrySpendEnergy()){request=null;menu.Notice.Value="Not enough energy.";return false;}
            next.Charged=spend;
            menu.Notice.Value=null;menu.LoadingProgress.Value=0;menu.TransitionVisible.Value=transition;menu.Loading.Value=true;
            try
            {
                if(level==0)LoadScene(next);
                else
                {
                    next.Content=provider.Prepare(level);
                    if(next.Content==null)throw new InvalidOperationException("Missing content operation.");
                    next.Prepared=()=>OnPrepared(next);next.Content.Completed+=next.Prepared;
                    if(next.Content.IsDone)OnPrepared(next);
                }
                return ReferenceEquals(request,next)?!next.Abandoned:menu.Notice.Value==null;
            }
            catch(Exception){Fail(next);return false;}
        }
        private void OnPrepared(Request next)
        {
            if(!ReferenceEquals(request,next)||next.Abandoned)return;
            if(!string.IsNullOrEmpty(next.Content.Error)||next.Content.Content==null||next.Content.Content.Presentation.levelId!=next.Level)
            {Fail(next);return;}
            if(!next.Preview)LoadScene(next);
        }
        private void LoadScene(Request next)
        {
            try
            {
                next.Operation=gateway.Load(next.Scene,menu.TransitionVisible.Value&&!next.OwnerReleased);
                if(next.Operation==null)throw new InvalidOperationException("Missing scene operation.");
                next.SceneCompleted=()=>OnSceneCompleted(next);next.Operation.Completed+=next.SceneCompleted;
                if(next.Operation.IsDone)OnSceneCompleted(next);
            }
            catch(Exception){Fail(next);}
        }
        private void OnSceneCompleted(Request next)
        {
            if(!ReferenceEquals(request,next)||next.SceneDone)return;
            next.SceneDone=true;
            if(next.Abandoned){Recover(next);return;}
            if(gateway.ActiveSceneName!=next.Scene){Fail(next);return;}
            TryFinish(next);
        }
        internal void ReportReady(long ticket)
        {
            var next=request;
            if(next==null||next.Generation!=ticket||next.Abandoned||next.Level==0||next.Content?.Content==null||
                gateway.ActiveSceneName!=LevelCatalog.GameplayScene||!ReferenceEquals(levelModel.Definition,next.Content.Content.Definition))return;
            next.ViewReady=true;TryFinish(next);
        }
        internal void ReportFailure(long ticket)
        {
            var next=request;if(next!=null&&next.Generation==ticket)Fail(next);
        }
        internal void InvalidGameplayContext()
        {
            if(request!=null)return;
            menu.Notice.Value="Unable to open this level. Returning home.";
            if(gateway.CanLoad("MainMenu"))Begin("MainMenu",0,false,false,MenuTab.Home,false,menu.Notice.Value);
        }
        internal void ReleaseView(long ticket)
        {
            if(ticket==activeGeneration)
            {
                ReleaseActive();
                if(request==null)levelModel.CurrentLevel=0;
                else ReleaseTransition();
            }
            else if(request!=null&&ticket==request.Generation&&!request.Abandoned)Fail(request);
        }
        private void TryFinish(Request next)
        {
            if(!ReferenceEquals(request,next)||next.Abandoned||!next.SceneDone||(next.Level>0&&!next.ViewReady)||next.CleanupStarted)return;
            ReleaseActive();
            if(next.Level>0)
            {
                next.Content.Completed-=next.Prepared;
                activeContent=next.Content;next.Content=null;activeGeneration=next.Generation;
                levelModel.CurrentLevel=next.Level;levelModel.ReadyGeneration=next.Generation;
            }
            else {levelModel.CurrentLevel=0;menu.Selected.Value=next.Tab;menu.LevelQuitOpen.Value=false;}
            next.CleanupStarted=true;
            if(!releasedContent){Succeed(next);return;}
            releasedContent=false;
            try
            {
                next.Cleanup=provider.CollectUnused();
                if(next.Cleanup==null)throw new InvalidOperationException("Missing resource cleanup operation.");
                next.Cleaned=()=>{if(next.Abandoned)Recover(next);else Succeed(next);};
                next.Cleanup.Completed+=next.Cleaned;
                if(next.Cleanup.IsDone)next.Cleaned();
            }
            catch(Exception){Fail(next);}
        }
        private void Succeed(Request next)
        {
            if(!ReferenceEquals(request,next)||next.Abandoned)return;
            next.Charged=false;
            // Publish after the recovered menu has bound its notice listener and cleanup is done.
            if(!string.IsNullOrEmpty(next.RecoveryNotice))menu.Notice.Value=next.RecoveryNotice;
            Clear(next);
        }
        private void ReleaseActive()
        {
            if(activeContent==null)return;
            activeContent.Dispose();activeContent=null;activeGeneration=0;releasedContent=true;
        }
        private void Fail(Request next)
        {
            if(!ReferenceEquals(request,next)||next.Abandoned)return;
            next.Abandoned=true;
            if(next.Charged){next.Charged=false;wallet.RefundEnergy();}
            menu.Notice.Value="Unable to open this page. Please try again.";
            if(next.Operation!=null&&!next.Operation.IsDone)
            {
                // Unity cannot cancel a scene load. Drain it before issuing recovery loads.
                next.Operation.AllowActivation=true;return;
            }
            if(next.Cleanup!=null&&!next.Cleanup.IsDone)return;
            Recover(next);
        }
        private void Recover(Request next)
        {
            if(!ReferenceEquals(request,next))return;
            var activated=next.Level>0&&(next.Preview||(next.Operation!=null&&next.SceneDone&&gateway.ActiveSceneName==LevelCatalog.GameplayScene));
            var recovery=(activated||next.OwnerReleased)&&next.Scene==LevelCatalog.GameplayScene;
            if(recovery){ReleaseActive();levelModel.CurrentLevel=0;}
            var failureNotice=menu.Notice.Value;
            recovering=true;
            try
            {
                Clear(next);
                if(recovery&&gateway.CanLoad("MainMenu")){Begin("MainMenu",0,false,false,MenuTab.Home,false,failureNotice);ReleaseTransition();}
            }
            finally{recovering=false;}
        }
        private void Clear(Request next)
        {
            if(!ReferenceEquals(request,next))return;
            if(next.Content!=null){if(next.Prepared!=null)next.Content.Completed-=next.Prepared;next.Content.Dispose();next.Content=null;}
            if(next.Operation!=null&&next.SceneCompleted!=null)next.Operation.Completed-=next.SceneCompleted;
            if(next.Cleanup!=null&&next.Cleaned!=null)next.Cleanup.Completed-=next.Cleaned;
            StopOwnerlessTick(next);
            request=null;menu.TransitionVisible.Value=false;menu.Loading.Value=false;
        }
        internal void AdvanceTransition(float deltaTime,bool foreground=true)
        {
            var next=request;
            if(next==null||!menu.Loading.Value||deltaTime<=0||float.IsNaN(deltaTime)||float.IsInfinity(deltaTime))return;
            if(Application.isPlaying)lastAdvancedFrame=Time.frameCount;
            if(!next.Abandoned&&foreground)
            {
                next.Elapsed+=deltaTime;
                if(next.Elapsed>=ForegroundTimeoutSeconds){Fail(next);return;}
            }
            if(next.Abandoned||!menu.TransitionVisible.Value)return;
            var operation=next.Operation;
            var ready=operation!=null&&(operation.Progress>=.9f||operation.IsDone);
            var target=ready?1f:operation!=null?Mathf.Clamp(operation.Progress,0f,.9f):.2f*Mathf.Clamp01(next.Content?.Progress??0);
            menu.LoadingProgress.Value=Mathf.Max(menu.LoadingProgress.Value,Mathf.MoveTowards(menu.LoadingProgress.Value,target,deltaTime/SweepSeconds));
            if(ready&&menu.LoadingProgress.Value>=1)
            {
                if(!next.FullBarRendered){next.FullBarRendered=true;return;}
                next.FullHold+=deltaTime;if(next.FullHold>=FullHoldSeconds)operation.AllowActivation=true;
            }
        }
#if UNITY_EDITOR
        // The Editor ended the previous Play session; abandon its callbacks without touching saves/UI.
        internal void EndEditorSession()
        {
            var next = request;
            if (next != null)
            {
                StopOwnerlessTick(next);
                if (next.Operation != null && next.SceneCompleted != null) next.Operation.Completed -= next.SceneCompleted;
                if (next.Cleanup != null && next.Cleaned != null) next.Cleanup.Completed -= next.Cleaned;
                if (next.Content != null)
                {
                    if (next.Prepared != null) next.Content.Completed -= next.Prepared;
                    next.Content.Dispose();
                }
                request = null;
            }
            ReleaseActive();
        }
#endif
        private static void StopOwnerlessTick(Request next)
        {
            if(next.OwnerlessTick==null)return;Application.onBeforeRender-=next.OwnerlessTick;next.OwnerlessTick=null;
        }
        internal void ReleaseTransition()
        {
            var next=request;if(next==null)return;next.OwnerReleased=true;
            if(next.Operation!=null&&!next.Operation.IsDone)next.Operation.AllowActivation=true;
            if(!Application.isPlaying||next.OwnerlessTick!=null)return;
            // Scene-local Update disappears with its owner. Keep foreground deadlines alive
            // through that gap without another GameObject, Canvas or Architecture lookup.
            next.OwnerlessTick=()=>
            {
                if(!ReferenceEquals(request,next)||next.Abandoned||!Application.isPlaying){StopOwnerlessTick(next);return;}
                if(lastAdvancedFrame!=Time.frameCount)AdvanceTransition(Time.unscaledDeltaTime,Application.isEditor||Application.isFocused);
            };
            Application.onBeforeRender+=next.OwnerlessTick;
        }
    }
}
