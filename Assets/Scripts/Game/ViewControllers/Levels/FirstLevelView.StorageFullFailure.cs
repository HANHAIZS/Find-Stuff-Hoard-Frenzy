using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string storageFullFailureResource = StorageFullFailurePopupView.ResourceKey;
        private StorageFullFailurePopupView storageFullFailure;
        private UiPopupRouter storageFullRouter;
        private WalletModel storageFullWallet;
        private bool storageFullActionInProgress;
        private bool StorageFullFailureVisible => storageFullFailure != null && storageFullFailure.gameObject.activeSelf;

        private void InitializeStorageFullFailure()
        {
            storageFullRouter = this.GetUtility<UiPopupRouter>();
            storageFullWallet = this.GetModel<WalletModel>();
        }
        private bool TryOpenStorageFullFailure()
        {
            if (model.TimeExpired || model.Status != LevelStatus.Failed || model.Stash.Count != model.CurrentStashCapacity) return false;
            if (StorageFullFailureVisible) return true;
            if (storageFullFailure == null)
            {
                GameObject instance = null;
                try
                {
                    var prefab = Resources.Load<GameObject>(storageFullFailureResource);
                    if (prefab == null || prefab.GetComponent<StorageFullFailurePopupView>() == null)
                        throw new InvalidOperationException("Missing or invalid storage-full popup: " + storageFullFailureResource);
                    instance = Instantiate(prefab, popups, false);
                    instance.name = "Storage Full Failure Popup";
                    var popup = instance.GetComponent<StorageFullFailurePopupView>();
                    popup.Initialize(OnStorageFullFailureClosed, ReviveStorageFull, () => OpenStorageFullMenu(MenuTab.Home));
                    storageFullRouter.Register(popup);
                    storageFullFailure = popup;
                }
                catch (Exception error)
                {
                    if (instance != null) Destroy(instance);
                    Debug.LogWarning(error.Message, this);
                    return false;
                }
            }
            if (!storageFullRouter.Show(storageFullFailure.PopupId, UiPopupOpenMode.Replace)) return false;
            if (modal != null && modal.gameObject.activeSelf) resultMotion.Hide(RefreshLevelInput);
            dragPointer = null;
            noticeUntil = 0;
            if (notice != null) notice.transform.parent.gameObject.SetActive(false);
            SetPageInput(false);
            return true;
        }
        private void ReviveStorageFull()
        {
            if (storageFullActionInProgress || storageFullFailure == null || !storageFullFailure.CanAct) return;
            storageFullActionInProgress = true;
            try
            {
                if (storageFullWallet.Coins.Value < LevelSystem.StorageFullReviveCost)
                {
                    NavigateFromStorageFull(MenuTab.Shop);
                    return;
                }
                if (!this.SendCommand<bool>(new ReviveFromStorageFullCommand())) return;
                RenderState();
                storageFullFailure.Close();
            }
            finally { storageFullActionInProgress = false; }
        }
        private void OpenStorageFullMenu(MenuTab tab)
        {
            if (storageFullActionInProgress || storageFullFailure == null || !storageFullFailure.CanAct) return;
            storageFullActionInProgress = true;
            try { NavigateFromStorageFull(tab); }
            finally { storageFullActionInProgress = false; }
        }
        private void NavigateFromStorageFull(MenuTab tab)
        {
            var menu=navigation;
            if(UiSceneFade.Begin(()=>this.SendCommand<bool>(new OpenGameSceneCommand(0,tab)),
                ()=>SceneManager.GetActiveScene().name=="MainMenu"&&!menu.Loading.Value,
                ()=>
                {
                    if(this==null||!isActiveAndEnabled)return;
                    storageFullRouter.Show(storageFullFailure.PopupId,UiPopupOpenMode.Replace);
                    SetPageInput(false);ShowNotice(menu.Notice.Value);
                }))
            { storageFullFailure.Close();SetPageInput(false); }
            else ShowNotice("Please wait for the transition to finish.");
        }
        private void OnStorageFullFailureClosed(StorageFullFailurePopupView popup)
        {
            storageFullRouter?.NotifyClosed(popup);
            RefreshLevelInput();
        }
        private void DisposeStorageFullFailure()
        {
            if (ReferenceEquals(storageFullFailure, null)) return;
            storageFullFailure.Close();
            storageFullRouter?.Unregister(storageFullFailure);
            if (storageFullFailure != null) Destroy(storageFullFailure.gameObject);
        }
    }
}
