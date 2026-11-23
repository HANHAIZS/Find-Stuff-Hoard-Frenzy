#if UNITY_EDITOR || DEVELOPMENT_BUILD
using QFramework;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        private void BindDeveloperPresentation()
        {
            subscriptions.Add(model.DeveloperPanelOpen.Register(_=>ApplyMenuInput()));
            subscriptions.Add(model.DeveloperBusy.Register(_=>ApplyMenuInput()));
            subscriptions.Add(this.RegisterEvent<DeveloperNavigationPreparingEvent>(_=>
            {
                energyShortage?.Close();settingsPopup?.Close();shopPurchasePopup?.Close();
                UiMotion.FinishClosures(transform);
            }));
        }
    }
}
#endif
