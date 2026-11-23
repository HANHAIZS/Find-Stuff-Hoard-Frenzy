using System;
using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed class MenuNavigationSystem : AbstractSystem
    {
        private const float SweepSeconds=0.85f;
        private const float FullHoldSeconds=0.12f;
        private MenuModel menu;
        private ProgressModel progress;
        private WalletSystem wallet;
        private ISceneLoadingGateway gateway;
        private ISceneLoadingOperation pending;
        private Action completion;
        private float fullHold;
        private bool fullBarRendered;
        private bool charged;
        private int targetLevel;
        private string targetScene;
        private MenuTab targetMenuTab;
        protected override void OnInit()
        {
            menu=this.GetModel<MenuModel>();progress=this.GetModel<ProgressModel>();
            wallet=this.GetSystem<WalletSystem>();gateway=this.GetUtility<ISceneLoadingGateway>();
        }
        internal bool Open(int level, MenuTab menuTab = MenuTab.Home)
        {
            if(menu.Loading.Value||menu.SettingsOpen.Value||menu.ShopPurchaseOpen.Value||menu.LevelQuitOpen.Value||menu.EnergyShortageOpen.Value)return false;
            if (level == 0 && (menuTab < MenuTab.Shop || menuTab > MenuTab.Levels)) return false;
            if(level<0)level=progress.PlayableLevel;
            var scene=level==0?"MainMenu":LevelCatalog.SceneName(level);
            if(scene==null||level>progress.PlayableLevel||!gateway.CanLoad(scene))
            {
                menu.Notice.Value="This level is not available yet.";return false;
            }
            if(level>0&&!wallet.TrySpendEnergy())
            {
                menu.Notice.Value="Not enough energy.";return false;
            }
            return BeginLoad(scene,level,level>0,level>0&&gateway.ActiveSceneName=="MainMenu",menuTab);
        }
        internal bool StartGame()
        {
            if(menu.Loading.Value||menu.SettingsOpen.Value||menu.ShopPurchaseOpen.Value||menu.LevelQuitOpen.Value||menu.EnergyShortageOpen.Value||gateway.ActiveSceneName!="Startup")return false;
            if(!gateway.CanLoad("MainMenu"))
            {
                menu.Notice.Value="Unable to open this page. Please try again.";return false;
            }
            return BeginLoad("MainMenu",0,false,true);
        }
        internal bool ConfirmLevelQuit()
        {
            if (!menu.LevelQuitOpen.Value || menu.Loading.Value || menu.SettingsOpen.Value ||
                menu.ShopPurchaseOpen.Value || menu.EnergyShortageOpen.Value || LevelCatalog.Number(gateway.ActiveSceneName) < 1)
                return false;
            if (!gateway.CanLoad("MainMenu"))
            {
                menu.Notice.Value = "Unable to open this page. Please try again.";
                return false;
            }
            return BeginLoad("MainMenu", 0, false, false);
        }
        private bool BeginLoad(string scene,int level,bool spendsEnergy,bool showTransition, MenuTab menuTab = MenuTab.Home)
        {
            targetMenuTab = menuTab;
            charged=spendsEnergy;targetLevel=level;targetScene=scene;fullHold=0;fullBarRendered=false;
            menu.Notice.Value=null;menu.LoadingProgress.Value=0;
            menu.TransitionVisible.Value=showTransition;
            menu.Loading.Value=true;
            try
            {
                var operation=gateway.Load(scene,menu.TransitionVisible.Value);
                if(operation==null)throw new InvalidOperationException("Missing scene operation.");
                pending=operation;
                completion=()=>Complete(operation);
                operation.Completed+=completion;
                if(operation.IsDone)Complete(operation);
                return true;
            }
            catch(Exception)
            {
                Fail();return false;
            }
        }
        internal void AdvanceTransition(float deltaTime)
        {
            if(pending==null||!menu.Loading.Value||!menu.TransitionVisible.Value||deltaTime<=0||float.IsNaN(deltaTime)||float.IsInfinity(deltaTime))return;
            var ready=pending.Progress>=0.9f||pending.IsDone;
            var target=ready?1f:Mathf.Clamp(pending.Progress,0f,0.9f);
            var next=Mathf.MoveTowards(menu.LoadingProgress.Value,target,deltaTime/SweepSeconds);
            // Unity can report noisy/intermediate progress, but the displayed bar never goes backwards.
            menu.LoadingProgress.Value=Mathf.Max(menu.LoadingProgress.Value,next);
            if(ready&&menu.LoadingProgress.Value>=1f)
            {
                // Begin the hold on a subsequent tick so 100% is rendered even after a long frame.
                if(!fullBarRendered){fullBarRendered=true;return;}
                fullHold+=deltaTime;
                if(fullHold>=FullHoldSeconds)pending.AllowActivation=true;
            }
        }
        internal void ReleaseTransition()
        {
            // AsyncOperation cannot be cancelled. Owner teardown must never strand held activation.
            if(pending!=null&&menu.TransitionVisible.Value)pending.AllowActivation=true;
        }
        private void Complete(ISceneLoadingOperation operation)
        {
            if(!ReferenceEquals(pending,operation))return;
            if(gateway.ActiveSceneName!=targetScene){Fail();return;}
            if(targetLevel==0){menu.Selected.Value=targetMenuTab;menu.LevelQuitOpen.Value=false;}
            Clear();
        }
        private void Fail()
        {
            if(charged){charged=false;wallet.RefundEnergy();}
            menu.Notice.Value="Unable to open this page. Please try again.";
            Clear();
        }
        private void Clear()
        {
            if(pending!=null&&completion!=null)pending.Completed-=completion;
            pending=null;completion=null;charged=false;targetScene=null;fullHold=0;
            menu.TransitionVisible.Value=false;menu.Loading.Value=false;
        }
    }
}
