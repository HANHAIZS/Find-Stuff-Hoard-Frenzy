#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Linq;
using GameFoundation.Core;
using GameFoundation.Save;
using QFramework;
namespace ClutterHunt
{
    public sealed class DeveloperToolsSystem:AbstractSystem
    {
        private MenuModel menu;private LevelModel model;private WalletSystem wallet;private LevelSystem level;
        private ProgressSystem progress;private UserSettingsSystem settings;private MenuNavigationSystem navigation;
        private ISceneLoadingGateway scenes;private ILevelPresentationProvider content;
        private ISaveStore store;private ISaveSerializer serializer;private IFoundationClock clock;private bool acting;
        protected override void OnInit()
        {
            menu=this.GetModel<MenuModel>();model=this.GetModel<LevelModel>();wallet=this.GetSystem<WalletSystem>();level=this.GetSystem<LevelSystem>();
            progress=this.GetSystem<ProgressSystem>();settings=this.GetSystem<UserSettingsSystem>();navigation=this.GetSystem<MenuNavigationSystem>();
            scenes=this.GetUtility<ISceneLoadingGateway>();content=this.GetUtility<ILevelPresentationProvider>();
            store=this.GetUtility<ISaveStore>();serializer=this.GetUtility<ISaveSerializer>();clock=this.GetUtility<IFoundationClock>();
        }
        public int[] ConfiguredLevels()=>Enumerable.Range(1,LevelCatalog.Count).Where(content.Contains).ToArray();
        public bool CanShow=>scenes.ActiveSceneName=="MainMenu"||(scenes.ActiveSceneName==LevelCatalog.GameplayScene&&model.CurrentLevel>0);
        internal bool SetOpen(bool open)
        {
            if(open&&(acting||menu.Loading.Value||!CanShow))return false;
            level.UpdateClock(false);if(!open&&menu.DeveloperPanelOpen.Value)menu.DeveloperClosedFrame=UnityEngine.Time.frameCount;menu.DeveloperResetConfirmation.Value=false;menu.DeveloperPanelOpen.Value=open;return true;
        }
        private bool CanAct=>menu.DeveloperPanelOpen.Value&&!menu.Loading.Value&&!acting&&!menu.DeveloperBusy.Value&&CanShow;
        internal bool Execute(DeveloperAction action,int target=0)
        {
            if(!CanAct||menu.DeveloperResetConfirmation.Value)return false;
            if(action==DeveloperAction.ResetSave){menu.DeveloperResetConfirmation.Value=true;return true;}
            acting=true;menu.DeveloperBusy.Value=true;
            try
            {
                bool result;
                switch(action)
                {
                    case DeveloperAction.Coins:result=wallet.DeveloperCoins();break;
                    case DeveloperAction.Energy:result=wallet.DeveloperEnergy();break;
                    case DeveloperAction.UnlockAll:result=progress.DeveloperUnlockAll();break;
                    case DeveloperAction.PlayLevel:
                        result=target>=1&&target<=LevelCatalog.Count&&Navigate(target);break;
                    case DeveloperAction.Restart:
                        result=model.CurrentLevel>0&&Navigate(model.CurrentLevel);break;
                    case DeveloperAction.Win:
                        result=level.DeveloperComplete();
                        if(result){SetClosed();this.SendEvent(new DeveloperLevelCompletedEvent(model.ReadyGeneration));}
                        break;
                    default:return false;
                }
                menu.DeveloperMessage.Value=result?"Done.":"Action unavailable, limit reached, or save failed.";return result;
            }
            finally{menu.DeveloperBusy.Value=false;acting=false;}
        }
        private bool Navigate(int target)
        {
            if(!navigation.CanDeveloperOpen(target))return false;
            this.SendEvent(new DeveloperNavigationPreparingEvent());
            var accepted=navigation.DeveloperOpen(target);if(accepted)SetClosed();return accepted;
        }
        private void SetClosed(){SetOpen(false);}
        internal bool ConfirmReset(bool confirm)
        {
            if(!CanAct||!menu.DeveloperResetConfirmation.Value)return false;
            if(!confirm){menu.DeveloperResetConfirmation.Value=false;return true;}
            acting=true;menu.DeveloperBusy.Value=true;
            try
            {
                // Admit scene navigation first; a rejected/failed admission must never reset storage.
                if(!Navigate(0))return false;
                var result=DeveloperSaveTransaction.Reset(store,serializer,clock,out var error);
                if(result){wallet.DeveloperReload();progress.DeveloperReload();settings.DeveloperReload();}
                var message=result?"Save reset.":error;
                navigation.DeveloperCompletionNotice(message);menu.DeveloperMessage.Value=message;return result;
            }
            finally{menu.DeveloperResetConfirmation.Value=false;menu.DeveloperBusy.Value=false;acting=false;}
        }
    }
}
#endif
