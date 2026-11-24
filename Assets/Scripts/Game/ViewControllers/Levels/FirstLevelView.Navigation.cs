using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private Sprite homeNavigationIcon;
        private MenuModel navigation;
        private Image insufficientEnergyHome;
        private void ShowEnergyShortage(string message = "Not enough energy.")
        {
            if(insufficientEnergyHome!=null)insufficientEnergyHome.gameObject.SetActive(true);
            OpenEnergyShortage();
        }
        private void BuildHomeNavigation()
        {
            if (useCompactHud || homeNavigationIcon == null) return;
            var home = Picture("Home", hud.Find("Header"), homeNavigationIcon,
                new Vector2(-235, 0), new Vector2(55, 55), Color.white);
            home.preserveAspect = true;
            ButtonOn(home, ReturnHome);
        }
        private void ReturnHome()
        {
            if (navigation != null && !navigation.Loading.Value)
                {
                if (this.SendCommand<bool>(new OpenGameSceneCommand(0))) SetPageInput(false);
                else ShowNotice(navigation.Notice.Value);
            }
        }
        private void OnApplicationFocus(bool focused)
        {
            if (!focused) { CancelViewportInput();SuspendIdleHint();TickLevelClock(false); }
            applicationFocused = focused;
            if (focused) TickLevelClock(true);
        }
        private void OnApplicationPause(bool paused)
        {
            if (paused) { CancelViewportInput();SuspendIdleHint();TickLevelClock(false); }
            applicationPaused = paused;
            if (!paused) TickLevelClock(true);
            if (paused && model != null)
            {
                this.SendCommand(new PersistProgressCommand());
                this.SendCommand(new PersistWalletCommand());
            }
        }
    }
}
