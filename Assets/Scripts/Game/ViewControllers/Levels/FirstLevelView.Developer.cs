#if UNITY_EDITOR || DEVELOPMENT_BUILD
using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        public Font DeveloperFont=>interfaceFont;
        public bool DeveloperEntryAvailable=>victorySettlement==null||!victorySettlement.IsVisible||victorySettlement.IsSettlement;
        public bool DeveloperBusy=>busy||victoryActionInProgress||timeActionInProgress||!IsReady||!isActiveAndEnabled;
        private IUnRegister developerGateSubscription,developerBusySubscription,developerNavigationSubscription,developerWinSubscription;
        private void InitializeDeveloperPresentation()
        {
            developerGateSubscription=navigation.DeveloperPanelOpen.Register(_=>{TickLevelClock(false);RefreshLevelInput();});
            developerBusySubscription=navigation.DeveloperBusy.Register(_=>RefreshLevelInput());
            developerNavigationSubscription=this.RegisterEvent<DeveloperNavigationPreparingEvent>(_=>DismissDeveloperBusinessPopups());
            developerWinSubscription=this.RegisterEvent<DeveloperLevelCompletedEvent>(e=>
            {
                if(!IsReady||e.Generation!=gameplayGeneration)return;
                DismissDeveloperBusinessPopups();CancelCategoryFeedback();RenderState();ShowResult();RefreshLevelInput();
            });
        }
        private void DismissDeveloperBusinessPopups()
        {
            energyShortage?.Close();levelQuit?.Close();levelSettings?.Close();storageFullFailure?.Close();timeExpiredPopup?.Close();
            if(modal!=null&&modal.gameObject.activeSelf)resultMotion.Hide(RefreshLevelInput);
            UiMotion.FinishClosures(transform);
        }
        private void DisposeDeveloperPresentation()
        {
            developerGateSubscription?.UnRegister();developerBusySubscription?.UnRegister();developerNavigationSubscription?.UnRegister();developerWinSubscription?.UnRegister();
        }
    }
}
#endif
