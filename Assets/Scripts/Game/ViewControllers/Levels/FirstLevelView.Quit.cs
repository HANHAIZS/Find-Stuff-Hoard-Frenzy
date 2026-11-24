using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string levelQuitResource = LevelQuitPopupView.ResourceKey;
        private LevelQuitPopupView levelQuit;
        private IUnRegister levelLoadingSubscription;
        private CanvasGroup popupInput;

        private void InitializeLevelQuit()
        {
            popupInput = popups.GetComponent<CanvasGroup>();
            levelLoadingSubscription = navigation.Loading.Register(_ => RefreshLevelInput());
        }

        private void RefreshLevelInput()
        {
            if (pageInput == null || navigation == null) return;
            SetPageInput(!GameplayModalOpen);
            victorySettlement?.RefreshInteraction();
            var developerBlocked=false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            developerBlocked=navigation.DeveloperPanelOpen.Value||navigation.DeveloperBusy.Value;
#endif
            if (popupInput != null)
                popupInput.interactable = !navigation.Loading.Value&&!developerBlocked&&!viewportHudBlocked;
            if (resultInput != null)
                resultInput.interactable = resultInput.blocksRaycasts = !navigation.Loading.Value && !navigation.EnergyShortageOpen.Value&&!developerBlocked&&!viewportHudBlocked;
        }

        private void OpenLevelQuit()
        {
            if (levelSettings == null || !levelSettings.IsOpen || navigation.Loading.Value ||
                navigation.LevelQuitOpen.Value || model.Status != LevelStatus.Playing) return;
            // Validate and initialize before changing either the visible modal or its gate.
            if (levelQuit == null && !TryCreateLevelQuit()) return;
            this.SendCommand(new SetLevelQuitOpenCommand(true));
            if (!navigation.LevelQuitOpen.Value) return;
            if (!levelSettingsRouter.Show(levelQuit.PopupId, UiPopupOpenMode.Replace))
            {
                this.SendCommand(new SetLevelQuitOpenCommand(false));
                ShowNotice("Unable to open quit confirmation. Please try again.");
                return;
            }
            noticeUntil = 0;
            if (notice != null) notice.transform.parent.gameObject.SetActive(false);
            dragPointer = null;
            RefreshLevelInput();
        }

        private bool TryCreateLevelQuit()
        {
            GameObject instance = null;
            try
            {
                if (popups == null || levelSettingsRouter == null)
                    throw new InvalidOperationException("Level quit popup host is missing.");
                var prefab = Resources.Load<GameObject>(levelQuitResource);
                if (prefab == null || prefab.GetComponent<LevelQuitPopupView>() == null)
                    throw new InvalidOperationException("Missing or invalid level quit popup: " + levelQuitResource);
                instance = Instantiate(prefab, popups, false);
                var popup = instance.GetComponent<LevelQuitPopupView>();
                popup.Initialize(OnLevelQuitClosed, ConfirmLevelQuit, ShowNotice);
                portraitScale.SetQuitLayout(popup.Content, popup.Backdrop);
                levelSettingsRouter.Register(popup);
                levelQuit = popup;
                return true;
            }
            catch (Exception error)
            {
                if (instance != null) Destroy(instance);
                Debug.LogWarning(error.Message, this);
                ShowNotice("Unable to open quit confirmation. Please try again.");
                return false;
            }
        }

        private void CancelLevelQuit()
        {
            if (levelQuit != null && levelQuit.IsOpen && !navigation.Loading.Value) levelQuit.Close();
        }

        private void ConfirmLevelQuit()
        {
            if (levelQuit == null || !levelQuit.IsOpen || !navigation.LevelQuitOpen.Value ||
                navigation.Loading.Value) return;
            if (!this.SendCommand<bool>(new ConfirmLevelQuitCommand())) ShowNotice(navigation.Notice.Value);
            RefreshLevelInput();
        }

        private void OnLevelQuitClosed(LevelQuitPopupView popup)
        {
            levelSettingsRouter?.NotifyClosed(popup);
            this.SendCommand(new SetLevelQuitOpenCommand(false));
            RefreshLevelInput();
        }

        private void DisposeLevelQuit()
        {
            levelLoadingSubscription?.UnRegister();
            if (!ReferenceEquals(levelQuit, null))
            {
                levelQuit.Close();
                levelSettingsRouter?.Unregister(levelQuit);
                if (levelQuit != null) Destroy(levelQuit.gameObject);
            }
        }
    }
}
