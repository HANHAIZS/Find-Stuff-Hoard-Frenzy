using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;

namespace ClutterHunt
{
    // Presentation lifetime belongs to the existing scene controller, not a persistent manager.
    internal sealed class EnergyShortagePopupHost : IDisposable
    {
        private readonly ClutterHuntController owner;
        private readonly MenuModel menu;
        private readonly WalletModel wallet;
        private readonly UiPopupRouter router;
        private readonly Action applyInput;
        private readonly Action<string> notice;
        private EnergyShortagePopupView popup;
        private bool disposed;
        internal bool IsOpen => popup != null && popup.IsOpen;
        internal EnergyShortagePopupHost(ClutterHuntController owner, MenuModel menu, WalletModel wallet,
            UiPopupRouter router, Action applyInput, Action<string> notice)
        {
            this.owner = owner;this.menu = menu;this.wallet = wallet;this.router = router;
            this.applyInput = applyInput;this.notice = notice;
        }
        internal bool Show(RectTransform parent, string resource)
        {
            if (disposed || menu.Loading.Value || menu.SettingsOpen.Value || menu.ShopPurchaseOpen.Value ||
                menu.LevelQuitOpen.Value || menu.EnergyShortageOpen.Value) return false;
            owner.SendCommand(new RefreshWalletCommand());
            if (wallet.Energy.Value > 0) return false;
            GameObject instance = null;
            try
            {
                if (parent == null) throw new InvalidOperationException("Energy shortage popup host is missing.");
                if (popup == null)
                {
                    var prefab = Resources.Load<GameObject>(resource);
                    if (prefab == null || prefab.GetComponent<EnergyShortagePopupView>() == null)
                        throw new InvalidOperationException("Missing or invalid energy shortage popup: " + resource);
                    instance = UnityEngine.Object.Instantiate(prefab, parent, false);
                    var view = instance.GetComponent<EnergyShortagePopupView>();
                    view.Initialize(OnClosed, notice);router.Register(view);popup = view;
                }
                owner.SendCommand(new SetEnergyShortageOpenCommand(true));
                if (!menu.EnergyShortageOpen.Value) return false;
                if (!router.Show(popup.PopupId, UiPopupOpenMode.Replace))
                    throw new InvalidOperationException("Energy shortage popup could not open.");
                applyInput();return true;
            }
            catch (Exception error)
            {
                if (popup != null) { router.Unregister(popup);UnityEngine.Object.Destroy(popup.gameObject);popup = null; }
                else if (instance != null) UnityEngine.Object.Destroy(instance);
                owner.SendCommand(new SetEnergyShortageOpenCommand(false));
                applyInput();Debug.LogWarning(error.Message, owner);notice("Unable to open energy message. Please try again.");
                return false;
            }
        }
        private void OnClosed(EnergyShortagePopupView view)
        {
            router.NotifyClosed(view);owner.SendCommand(new SetEnergyShortageOpenCommand(false));
            if (!disposed) applyInput();
        }
        internal void Close() { if (popup != null) popup.Close(); }
        public void Dispose()
        {
            if (disposed) return;disposed = true;
            if (popup != null) { popup.Close();router.Unregister(popup);UnityEngine.Object.Destroy(popup.gameObject);popup = null; }
        }
    }
}
