using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string levelSettingsResource = LevelSettingsPopupView.ResourceKey;

        private UiPopupRouter levelSettingsRouter;
        private LevelSettingsPopupView levelSettings;
        private RectTransform levelSettingsGear;

        private bool GameplayModalOpen =>
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            (navigation!=null&&navigation.DeveloperPanelOpen.Value)||
#endif
            VictoryVisible || StorageFullFailureVisible || TimeExpiredVisible ||
            (modal != null && modal.gameObject.activeSelf) ||
            (levelSettings != null && levelSettings.IsOpen) ||
            (levelQuit != null && levelQuit.IsOpen) ||
            (navigation != null && (navigation.SettingsOpen.Value || navigation.LevelQuitOpen.Value || navigation.EnergyShortageOpen.Value || navigation.Loading.Value));

        private void BuildLevelSettings()
        {
            var sprite = Resources.Load<Sprite>("Sprites/UI/LevelSettings/Gear");
            if (sprite == null)
            {
                Debug.LogWarning("Level settings gear sprite is missing.", this);
                return;
            }

            levelSettingsRouter = this.GetUtility<UiPopupRouter>();
            InitializeLevelQuit();
            InitializeEnergyShortage();
            var gear = Picture("Level Settings", hud, sprite, Vector2.zero, new Vector2(108, 108), Color.white);
            gear.preserveAspect = true;
            levelSettingsGear = gear.rectTransform;
            ButtonOn(gear, OpenLevelSettings).transition = Selectable.Transition.None;
            portraitScale.SetSettingsLayout(levelSettingsGear);
        }

        private void OpenLevelSettings()
        {
            if ((busy && !BasketToolPresentationRunning) || GameplayModalOpen || model.Status != LevelStatus.Playing ||
                navigation.Loading.Value || navigation.SettingsOpen.Value)
                return;

            if (levelSettings == null && !TryCreateLevelSettings())
                return;

            TickLevelClock(false);
            if(model.TimeExpired){ShowResult();return;}
            this.SendCommand(new SetSettingsOpenCommand(true));
            if (!levelSettingsRouter.Show(levelSettings.PopupId, UiPopupOpenMode.Replace))
            {
                this.SendCommand(new SetSettingsOpenCommand(false));
                ShowNotice("Unable to open settings. Please try again.");
                return;
            }
            dragPointer = null;
            levelSettingsGear.gameObject.SetActive(false);
            SetPageInput(false);
        }

        private bool TryCreateLevelSettings()
        {
            GameObject instance = null;
            try
            {
                var prefab = Resources.Load<GameObject>(levelSettingsResource);
                if (prefab == null || prefab.GetComponent<LevelSettingsPopupView>() == null)
                    throw new InvalidOperationException("Missing level settings popup: " + levelSettingsResource);

                instance = Instantiate(prefab, popups, false);
                var popup = instance.GetComponent<LevelSettingsPopupView>();
                popup.Initialize(OnLevelSettingsClosed, ShowNotice, OpenLevelQuit);
                portraitScale.SetSettingsLayout(levelSettingsGear, popup.Rail, popup.Backdrop);
                levelSettingsRouter.Register(popup);
                levelSettings = popup;
                return true;
            }
            catch (Exception error)
            {
                if (instance != null)
                    Destroy(instance);
                Debug.LogWarning(error.Message, this);
                ShowNotice("Unable to open settings. Please try again.");
                return false;
            }
        }

        private void OnLevelSettingsClosed(LevelSettingsPopupView popup)
        {
            levelSettingsRouter.NotifyClosed(popup);
            this.SendCommand(new SetSettingsOpenCommand(false));
            if(levelSettingsGear!=null)levelSettingsGear.gameObject.SetActive(true);
            this.SendCommand(new PersistSettingsCommand());
            SetPageInput(!GameplayModalOpen && !navigation.Loading.Value);
        }

        private void OnEnable()
        {
            if(IsReady)RefreshLevelInput();
            if (roundStarted && model != null && navigation != null && !navigation.Loading.Value &&
                (model.Status == LevelStatus.Won || (model.Status == LevelStatus.Failed && (model.TimeExpired || model.Stash.Count == model.CurrentStashCapacity))))
                ShowResult();
        }

        private void OnDisable()
        {
            HideFirstLevelTutorial();
            HideSecondLevelTutorial();
            CancelViewportInput();
            ResetIdleHint();
            TickLevelClock(false);
            StopFanReturn();
            StopBasketSwap();
            StopMagnet();
            StopTimeFreeze();
            CancelBlockedShake();
            CancelCollectionFeedback();
            CancelCategoryFeedback();
            SuspendVictory();
            storageFullFailure?.Close();timeExpiredPopup?.Close();
            energyShortage?.Close();
            levelQuit?.Close();
            if (levelSettings != null && levelSettings.IsOpen)
                levelSettings.Close();
            UiMotion.FinishClosures(transform);
        }

        private void OnDestroy()
        {
            IsReady=false;
            stashTransferSubscription?.UnRegister();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DisposeDeveloperPresentation();
#endif
            if(sceneNavigation!=null&&gameplayGeneration!=0)this.SendCommand(new ReleaseGameplayViewCommand(gameplayGeneration));
            sprites.Clear();itemSprites=null;study=null;backgroundExtension=null;
            DisposeVictory();
            DisposeTimeFreeze();
            DisposeStorageFullFailure();DisposeCountdown();
            energyShortage?.Dispose();
            DisposeLevelQuit();
            if (!ReferenceEquals(levelSettings, null))
                levelSettingsRouter?.Unregister(levelSettings);
        }
    }
}
