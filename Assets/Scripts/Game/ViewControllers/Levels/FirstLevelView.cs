using System;
using System.Collections;
using System.Collections.Generic;
using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ClutterHunt
{
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster))]
    public sealed partial class FirstLevelView : ClutterHuntController, IPointerClickHandler,
        IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerDownHandler, IInitializePotentialDragHandler, IScrollHandler
    {
        private bool horizontalRoom;
        private Sprite[] itemSprites;
        private Sprite study;
        private Material backgroundExtension;
        private int levelNumber,nextLevel;
        private long gameplayGeneration;
        private MenuNavigationSystem sceneNavigation;
        public bool IsReady { get; private set; }
#if UNITY_EDITOR
        public static int EditorPreviewLevel { get; set; }=1;
#endif
        [SerializeField] private Sprite slotBar;
        [SerializeField] private Sprite lockedBox;
        [SerializeField] private Sprite counter;
        [SerializeField] private Sprite slot;
        [SerializeField] private Sprite replay;

        private static readonly Vector2 DesignSize = new Vector2(720, 1560);
        private static readonly Color Ink = new Color32(83, 51, 26, 255);
        private static readonly Color Cream = new Color32(255, 248, 228, 255);
        private static readonly Color Disabled = new Color32(81, 66, 56, 255);

        private readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        private readonly RectTransform[] orderBoxes = new RectTransform[LevelModel.MaxOpenOrders];
        private readonly Coroutine[] orderLandings = new Coroutine[LevelModel.MaxOpenOrders];
        private readonly Text[] orderLabels = new Text[LevelModel.MaxOpenOrders];
        private readonly Text[] orderCounts = new Text[LevelModel.MaxOpenOrders];
        private readonly Image[] stashIcons = new Image[LevelModel.MaxStashCapacity];
        private readonly Button[] extraStashButtons = new Button[LevelModel.MaxStashCapacity - LevelModel.StashCapacity];
        private readonly Text[] extraStashLabels = new Text[LevelModel.MaxStashCapacity - LevelModel.StashCapacity];
        private Image lockedOrder;
        private RectTransform pages;
        private RectTransform boardInput;
        private RectTransform hud;
        private PortraitScale portraitScale;
        private RectTransform board;
        private RectTransform popups;
        private RectTransform effects;
        private RectTransform modal;
        private UiPopupMotion resultMotion;
        private CanvasGroup pageInput;
        private CanvasGroup hudInput;
        private CanvasGroup panelInput;
        private Text notice;
        private Text modalText;
        private Text confirmText;
        private Text cancelText;
        private Button confirm;
        private Button cancel;
        private Image modalArt;
        private Image[] boardItems;
        [SerializeField] private Font interfaceFont;
        private Font font;
        private const float CompactHudLift = 92f;
        internal const float OrderHudLift = 24f;
        private bool useCompactHud;
        private float StorageHudOffset => useCompactHud ? CompactHudLift : 0f;
        private GameAudioView gameAudio;
        private bool roundStarted;
        private LevelDefinition definition;
        private LevelModel model;
        private bool busy;
        private float noticeUntil;

        private IEnumerator Start()
        {
            font=interfaceFont!=null?interfaceFont:Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            model=this.GetModel<LevelModel>();navigation=this.GetModel<MenuModel>();
            sceneNavigation=this.GetSystem<MenuNavigationSystem>();
            gameAudio=GameAudioView.Ensure();
            InitializeIdleHint();
            if(gameObject.scene.name!=LevelCatalog.GameplayScene)
            {
                BootstrapFailure("Open the shared Gameplay scene to preview a level.");
                this.SendCommand(new InvalidGameplayContextCommand());yield break;
            }
#if UNITY_EDITOR
            if(sceneNavigation.PendingGeneration==0)this.SendCommand<bool>(new PreviewGameplayCommand(EditorPreviewLevel));
#endif
            gameplayGeneration=sceneNavigation.PendingGeneration;
            while(gameplayGeneration!=0&&sceneNavigation.PendingGeneration==gameplayGeneration&&sceneNavigation.PreparedContent==null)yield return null;
            var prepared=sceneNavigation.PreparedContent;
            if(gameplayGeneration==0||sceneNavigation.PendingGeneration!=gameplayGeneration||prepared==null)
            {
                BootstrapFailure("Unable to prepare this level. Please return home and try again.");
                this.SendCommand(new InvalidGameplayContextCommand());yield break;
            }
            try
            {
                var presentation=prepared.Presentation;
                levelNumber=presentation.levelId;nextLevel=presentation.nextLevel;
                horizontalRoom=presentation.horizontalRoom;study=presentation.background;
                itemSprites=presentation.itemSprites;backgroundExtension=presentation.backgroundExtension;
                definition=prepared.Definition;useCompactHud=true;
                BuildLayers();
                foreach(var sprite in itemSprites)sprites.Add(sprite.name,sprite);
                InitializeCategoryNames();BuildBoard();InitializeViewportInput();BuildCountdownHud();BuildHomeNavigation();BuildLevelSettings();
                InitializeStorageFullFailure();
                InitializeStashTransfers();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                InitializeDeveloperPresentation();
#endif
                Restart();
                IsReady=true;
                this.SendCommand(new GameplayReadyCommand(gameplayGeneration));
                RefreshLevelInput();
            }
            catch(Exception error)
            {
                Debug.LogWarning("Could not initialize Gameplay level "+levelNumber+": "+error.Message,this);
                BootstrapFailure("Unable to open this level. Please return home and try again.");
                this.SendCommand(new GameplayFailedCommand(gameplayGeneration));
            }
        }
        private void BootstrapFailure(string message)
        {
            IsReady=false;
            var overlay=Picture("Gameplay Load Failure",transform,null,Vector2.zero,DesignSize,new Color32(245,233,213,255));
            overlay.rectTransform.anchorMin=Vector2.zero;overlay.rectTransform.anchorMax=Vector2.one;overlay.rectTransform.sizeDelta=Vector2.zero;
            overlay.raycastTarget=true;
            Label("Message",overlay.transform,message,new Vector2(0,80),new Vector2(590,180),30,Ink);
            var home=Picture("Return Home",overlay.transform,null,new Vector2(0,-80),new Vector2(300,85),new Color32(0,92,224,255));
            Label("Caption",home.transform,"Return Home",Vector2.zero,new Vector2(300,85),30,Color.white);
            ButtonOn(home,()=>this.SendCommand<bool>(new OpenGameSceneCommand(0)));
        }

        private void Update()
        {
            if(navigation!=null&&navigation.Loading.Value)
                this.SendCommand(new AdvanceSceneTransitionCommand(Time.unscaledDeltaTime,!applicationPaused&&(Application.isEditor||applicationFocused)));
            if(!IsReady)return;
            TickViewportInput();
            TickLevelClock(true);
            TickCountdown();
            TickTimeFreeze();
            TickBasketToolSuspension();
            TickIdleHint(Time.unscaledDeltaTime);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(navigation.DeveloperKeyboardBlocked)return;
#endif
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (TimeExpiredVisible) NavigateFromTimeExpired(MenuTab.Home);
                else if (StorageFullFailureVisible) OpenStorageFullMenu(MenuTab.Home);
                else if (levelQuit != null && levelQuit.IsOpen) CancelLevelQuit();
                else if (levelSettings != null && levelSettings.IsOpen && !navigation.Loading.Value)
                    levelSettings.Close();
            }

            if (notice != null && Time.unscaledTime >= noticeUntil && notice.transform.parent.gameObject.activeSelf)
                notice.transform.parent.gameObject.SetActive(false);
        }

        private void BuildLayers()
        {
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = DesignSize;
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var background = Rect("Study Background", transform, Vector2.zero, Vector2.zero)
                .gameObject.AddComponent<RawImage>();
            background.rectTransform.anchorMin = Vector2.zero;
            background.rectTransform.anchorMax = Vector2.one;
            background.rectTransform.sizeDelta = Vector2.zero;
            background.texture = study == null ? null : study.texture;
            ApplyBackgroundExtension(background);
            background.raycastTarget = false;

            pages = Layer("Pages", transform, true);
            pages.anchorMin = Vector2.zero;
            pages.anchorMax = Vector2.one;
            pages.sizeDelta = Vector2.zero;
            pageInput = pages.GetComponent<CanvasGroup>();

            var input = Picture("Board Input", pages, null, Vector2.zero, Vector2.zero, Color.clear);
            boardInput = input.rectTransform;
            boardInput.anchorMin = Vector2.zero;
            boardInput.anchorMax = Vector2.one;
            input.canvasRenderer.cullTransparentMesh = false;
            input.raycastTarget = true;

            var boardSize = definition.fitArtwork ? definition.artworkSize : DesignSize;
            var room = Rect("Room", pages, Vector2.zero, boardSize);
            board = Rect("Board", room, Vector2.zero, boardSize);

            var safeRoot = Rect("Safe Area", transform, Vector2.zero, Vector2.zero);
            var layerRoot = Rect("Layers", safeRoot, Vector2.zero, DesignSize);
            hud = Rect("HUD", layerRoot, Vector2.zero, DesignSize);
            hudInput = hud.gameObject.AddComponent<CanvasGroup>();
            panelInput = Layer("Panels", layerRoot, true).GetComponent<CanvasGroup>();
            popups = Layer("Popups", layerRoot, true);
            Layer("Guides", layerRoot, true);
            effects = Layer("Effects", layerRoot, false);
            var toasts = Layer("Toasts", layerRoot, false);
            Layer("Blockers", layerRoot, true);
            portraitScale = gameObject.AddComponent<PortraitScale>();
            portraitScale.ConfigureArtwork(definition);
            portraitScale.Initialize(canvas, background, safeRoot, layerRoot, board, horizontalRoom);

            var toast = Picture("Hint", toasts, null, new Vector2(0, 300), new Vector2(660, 96),
                new Color32(78, 51, 34, 222));
            notice = Label("Hint Text", toast.transform, "", Vector2.zero, new Vector2(630, 86), 32, Cream);
            notice.horizontalOverflow = HorizontalWrapMode.Wrap;
            notice.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void BuildBoard()
        {
            boardItems = new Image[definition.placements.Length];
            for (var i = 0; i < boardItems.Length; i++)
            {
                var placement = definition.placements[i];
                var shape = definition.shapes[placement.shape];
                var sprite = sprites[shape.sprite];
                var displaySize = shape.displaySize.x > 0f && shape.displaySize.y > 0f ? shape.displaySize : sprite.rect.size;
                BuildCourtyardShadow(i);
                var image = Picture($"Item {i + 1:00} · {sprite.name}", board, sprite, placement.position,
                    displaySize, Color.white);
                image.rectTransform.localScale = new Vector3(placement.scale.x, placement.scale.y, 1);
                image.rectTransform.localRotation = Quaternion.Euler(0, 0, placement.angle);
                boardItems[i] = image;
            }

            if (!useCompactHud)
            {
                var bar = Picture("Header", hud, null, new Vector2(0, 724), new Vector2(720, 112), Cream);
                bar.raycastTarget = true;
                Label("Room Title", bar.transform, definition.title, new Vector2(180, 0), new Vector2(300, 75), 43, Ink);
            }

            if (useCompactHud && BuildStorageHud()) return;

            var tapUnlock = definition.tapToUnlockExtras;
            var orderSlots = tapUnlock || useCompactHud ? LevelModel.MaxOpenOrders : LevelModel.OpenOrders;
            for (var i = 0; i < orderSlots; i++)
            {
                var box = Picture($"Order {i + 1}", hud, null, OrderPosition(i), new Vector2(190, 147), new Color32(0, 129, 238, 255));
                box.raycastTarget = true;
                orderBoxes[i] = box.rectTransform;
                orderLabels[i] = Label("Category", box.transform, "", new Vector2(0, -14), new Vector2(172, 53), 34, CategoryInk);
                ApplyCategoryTypography(orderLabels[i]);
                var badge = Picture("Count Badge", box.transform, counter, new Vector2(0, -65), new Vector2(77, 35), Color.white);
                orderCounts[i] = Label("Count", badge.transform, "", Vector2.zero, badge.rectTransform.sizeDelta, 25, Ink);
            }

            lockedOrder = Picture("Locked Order", hud, lockedBox, OrderPosition(LevelModel.OpenOrders),
                new Vector2(190, 147), Disabled);
            Label("Locked Label", lockedOrder.transform, tapUnlock ? "点击解锁" : "广告解锁",
                new Vector2(0, -9), new Vector2(174, 39), 25, Cream);
            if (tapUnlock)
                ButtonOn(lockedOrder, () => UnlockStorage());
            else
            {
                Label("Ad Label", lockedOrder.transform, "AD", new Vector2(0, -45), new Vector2(48, 27), 22, Cream);
                ButtonOn(lockedOrder, OfflineAd);
            }

            var tray = Picture("Stash Tray", hud, slotBar, new Vector2(0, 452 + StorageHudOffset), new Vector2(612, 115), Color.white);
            tray.raycastTarget = true;
            for (var i = 0; i < LevelModel.MaxStashCapacity; i++)
            {
                var position = StashPosition(i);
                var extra = i >= LevelModel.StashCapacity;
                var square = Picture($"Slot {i + 1}", hud, slot, position, new Vector2(76, 76),
                    extra ? Disabled : Color.white);
                if (!extra || tapUnlock || useCompactHud)
                {
                    square.raycastTarget = true;
                    stashIcons[i] = Picture("Stored Item", square.transform, null, Vector2.zero, new Vector2(62, 62), Color.white);
                    stashIcons[i].preserveAspect = true;
                }

                if (!extra || useCompactHud)
                    continue;
                if (tapUnlock)
                {
                    var index = i - LevelModel.StashCapacity;
                    var stashSlot = i;
                    extraStashLabels[index] = Label("Unlock Label", square.transform, "解锁",
                        Vector2.zero, square.rectTransform.sizeDelta, 22, Cream);
                    extraStashButtons[index] = ButtonOn(square, () => UnlockStorage(stashSlot));
                    extraStashButtons[index].transition = Selectable.Transition.None;
                }
                else
                {
                    Label("Ad Label", square.transform, "AD", Vector2.zero, new Vector2(48, 30), 22, Cream);
                    ButtonOn(square, OfflineAd);
                }
            }
        }

        private void UnlockStorage(int? stashSlot = null)
        {
            if (busy || GameplayModalOpen)
                return;
            if (!this.SendCommand(new UnlockLevelStorageCommand(stashSlot)))
                return;

            if(stashTransfers.Count>0)collectionRoutine=StartCoroutine(AnimateUnlockedStashTransfers());
            else
            {
                RenderState();
                if(model.Status!=LevelStatus.Playing)ShowResult();
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (model == null || busy || GameplayModalOpen ||
                eventData.button != PointerEventData.InputButton.Left || ViewportPointerBlocked || dragExceededThreshold || panClickSuppressedFrame==Time.frameCount)
                return;
            if (!CanUseBoard(eventData.position, eventData.pressEventCamera) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(board, eventData.position,
                    eventData.pressEventCamera, out var point))
                return;

            if (!TutorialCanCollect(point)) return;
            var pickup = this.SendCommand(new PickLevelItemCommand(point));
            if(pickup.Item>=0)ResetIdleHint();
            switch (pickup.Status)
            {
                case PickupStatus.Covered:
                    gameAudio?.PlayPickup(pickup.Status);
                    ShakeBlockedItem(pickup.Item);
                    ShowNotice("Blocked! Clear the items on top first.", 1.7f);
                    break;
                case PickupStatus.Order:
                case PickupStatus.Stash:
                    CancelBlockedShake();
                    collectionRoutine=StartCoroutine(AnimatePickup(pickup));
                    break;
            }
        }

        private void FinishPickup(Pickup pickup)
        {
            collectionRoutine=null;
            busy = false;
            RenderState();
            if (model.Status != LevelStatus.Playing)
                ShowResult();
            else if (pickup.Status == PickupStatus.Stash && model.Stash.Count == model.CurrentStashCapacity - 1)
                ShowNotice("You have one space left!");
        }

        private void RenderState()
        {
            for (var i = 0; i < boardItems.Length; i++)
            {
                boardItems[i].gameObject.SetActive(model.HasItem(i));
                SetCourtyardShadowVisible(i, model.HasItem(i));
            }
            if (lockedOrder != null) lockedOrder.gameObject.SetActive(model.OrderSlotCount == LevelModel.OpenOrders);
            if (definition.tapToUnlockExtras && !modernStorage)
                orderBoxes[LevelModel.OpenOrders].gameObject.SetActive(model.OrderSlotCount == LevelModel.MaxOpenOrders);
            for (var i = 0; i < model.OrderSlotCount; i++)
            {
                var order = model.OrderAt(i);
                if (spineBaskets[i] == null || !spineBaskets[i].IsTransitioning)
                    ShowBasketOrder(i, order, model.CollectedAt(i));
            }
            for (var i = 0; i < stashIcons.Length; i++)
            {
                var icon = stashIcons[i];
                if (icon == null)
                    continue;

                var item = model.StashedItemAt(i);
                displayedStashItems[i]=item;
                icon.gameObject.SetActive(item >= 0);
                if (item >= 0)
                    icon.sprite = boardItems[item].sprite;
            }
            for (var i = 0; i < extraStashButtons.Length && definition.tapToUnlockExtras && !modernStorage; i++)
            {
                var open = model.IsStashSlotOpen(i + LevelModel.StashCapacity);
                extraStashLabels[i].gameObject.SetActive(!open);
                extraStashButtons[i].enabled = !open;
                extraStashButtons[i].image.color = open ? Color.white : Disabled;
            }
        }

        private void Restart()
        {
            if (roundStarted && navigation != null && (navigation.Loading.Value || navigation.EnergyShortageOpen.Value || (resultMotion!=null && resultMotion.IsClosing))) return;
            if (roundStarted && !this.SendCommand<bool>(new SpendEnergyCommand()))
            {
                ShowEnergyShortage();
                return;
            }
            ResetIdleHint();
            StopFanReturn();
            StopBasketSwap();
            StopMagnet();
            StopTimeFreeze();
            CancelViewportInput();portraitScale.ResetViewport();
            roundStarted = true;
            for (var i = 0; i < orderBoxes.Length; i++)
                if (orderBoxes[i] != null)
                    ResetOrderLanding(i);
            CancelBlockedShake();
            CancelCollectionFeedback();
            CancelCategoryFeedback();
            victorySettlement?.ResetRound(); victoryConfetti?.Stop();timeExpiredPopup?.Close();
            this.SendCommand(new StartLevelCommand(definition,levelNumber));
            gameAudio?.BeginRound();
            BeginBasketColors();
            CloseModal();
            RenderState();
            if (horizontalRoom)
            {
                dragPointer = null;
                portraitScale.PanTo(0);
            }
            EndFirstLevelTutorial(); // The original four-ball guide is retired for all levels.
            BeginSecondLevelTutorial();
            if (!FirstLevelTutorialActive && !zoomTutorialRunning) ShowNotice(horizontalRoom ? "Swipe to explore. Tap items to fill the boxes." : "Tap items to fill the boxes.");
        }

        private void ShowResult()
        {
            if(model.Status==LevelStatus.Won)gameAudio?.PlayVictory();
            if (TryOpenVictory()) return;
            if (TryOpenTimeExpired()) return;
            if (TryOpenStorageFullFailure()) return;
            var won = model.Status == LevelStatus.Won;
            ShowModal(model.TimeExpired ? "Time's up!" : won ? "所有订单已完成" : "暂存槽满了", model.TimeExpired ? "Try Again" : "再玩一次", null);
            if (won && nextLevel>0)
            {
                confirmText.text = "下一关";
                cancelText.text = "再玩一次";
                cancel.gameObject.SetActive(true);
            }
        }

        private void ShowModal(string text, string action, Sprite art)
        {
            energyShortage?.Close();
            levelQuit?.Close();
            levelSettings?.Close();
            if (modal == null)
                BuildModal();
            insufficientEnergyHome.gameObject.SetActive(false);
            modalArt.sprite = art;
            modalArt.gameObject.SetActive(art != null);
            modalText.text = text;
            confirmText.text = action;
            confirm.transform.localPosition = new Vector3(0, -105, 0);
            cancelText.text = "继续";
            cancel.gameObject.SetActive(false);
            modal.gameObject.SetActive(true);
            resultMotion.Show();
            SetPageInput(false);
            noticeUntil = 0;
        }

        private void BuildModal()
        {
            modal = Rect("Result Modal", popups, Vector2.zero, DesignSize);
            resultInput = modal.gameObject.AddComponent<CanvasGroup>();
            var dim = Picture("DimBackground", modal, null, Vector2.zero, DesignSize, new Color(0, 0, 0, .97f));
            dim.raycastTarget = true;
            portraitScale.SetBackdrop(dim.rectTransform);
            var content = Picture("PopupContent", modal, null, Vector2.zero, new Vector2(550, 415), Cream);
            insufficientEnergyHome = Picture("Insufficient Energy Home", content.transform, homeNavigationIcon,
                new Vector2(-240, 175), new Vector2(44, 44), Color.white);
            insufficientEnergyHome.preserveAspect = true;
            ButtonOn(insufficientEnergyHome, ReturnHome);
            insufficientEnergyHome.gameObject.SetActive(false);
            modalArt = Picture("Result Art", content.transform, null, new Vector2(0, 104), new Vector2(435, 122), Color.white);
            modalArt.preserveAspect = true;
            modalText = Label("Result Text", content.transform, "", new Vector2(0, 20), new Vector2(495, 68), 38, Ink);
            var button = Picture("Replay", content.transform, replay, Vector2.zero, new Vector2(260, 80), Color.white);
            confirm = ButtonOn(button, ConfirmModal);
            confirmText = Label("Replay Text", button.transform, "", Vector2.zero, button.rectTransform.sizeDelta, 32, Ink);
            var cancelImage = Picture("Cancel", content.transform, null, new Vector2(0, -133),
                new Vector2(196, 55), new Color32(228, 207, 173, 255));
            cancel = ButtonOn(cancelImage, CancelModal);
            cancelText = Label("Cancel Text", cancelImage.transform, "继续", Vector2.zero, cancelImage.rectTransform.sizeDelta, 27, Ink);
            resultMotion=UiPopupMotion.Bind(modal.gameObject,content.rectTransform,dim.rectTransform);
        }

        private void ConfirmModal()
        {
            if (navigation.Loading.Value || navigation.EnergyShortageOpen.Value || (resultMotion!=null && resultMotion.IsClosing)) return;
            if (model.Status == LevelStatus.Won && nextLevel>0)
            {
                if(!TryClaimVictoryReward(out _))return;
                confirm.interactable = false;
                cancel.interactable = false;
                if (!this.SendCommand<bool>(new OpenGameSceneCommand(nextLevel)))
                {
                    confirm.interactable = true;
                    cancel.interactable = true;
                    ShowEnergyShortage(navigation.Notice.Value);
                }
                return;
            }

            Restart();
        }

        private void CancelModal()
        {
            if (navigation.Loading.Value || navigation.EnergyShortageOpen.Value || (resultMotion!=null && resultMotion.IsClosing)) return;
            if (model.Status == LevelStatus.Won)
                Restart();
            else
                CloseModal();
        }

        private void CloseModal()
        {
            storageFullFailure?.Close();
            if (modal != null && modal.gameObject.activeSelf)
                resultMotion.Hide(()=>SetPageInput(!GameplayModalOpen));
            else SetPageInput(!GameplayModalOpen);
        }

        private void SetPageInput(bool enabled)
        {
            // Failed content initialization may tear down before any of these hosts exist.
            if (pageInput != null) pageInput.interactable = pageInput.blocksRaycasts = enabled;
            if (hudInput != null) hudInput.interactable = hudInput.blocksRaycasts = enabled && !viewportHudBlocked;
            if (panelInput != null) panelInput.interactable = panelInput.blocksRaycasts = enabled;
        }

        private bool CanUseBoard(Vector2 position, Camera camera)
        {
            const float hudBottom = 394.5f;
            return IsReady && model.CurrentLevel==levelNumber && model.ReadyGeneration==gameplayGeneration && !navigation.Loading.Value &&
                   RectTransformUtility.RectangleContainsScreenPoint(boardInput, position, camera) &&
                   RectTransformUtility.ScreenPointToLocalPointInRectangle(hud, position, camera, out var point) &&
                   point.y <= (modernStorage ? OrderHudInputBottom() : hudBottom + StorageHudOffset) &&
                   (!modernStorage || point.y > hud.InverseTransformPoint(storageTray.TransformPoint(new Vector2(storageTray.rect.center.x, storageTray.rect.yMax))).y);
        }

        private float OrderHudInputBottom()
        {
            var bottom = float.PositiveInfinity;
            foreach (var count in orderCounts)
            {
                if (count == null) continue;
                var badge = (RectTransform)count.transform.parent;
                var lowerEdge = badge.TransformPoint(new Vector2(badge.rect.center.x, badge.rect.yMin));
                bottom = Mathf.Min(bottom, hud.InverseTransformPoint(lowerEdge).y);
            }
            return float.IsPositiveInfinity(bottom) ? 550f : bottom - 8f;
        }

        private Vector3 ScaleInEffects(RectTransform source)
        {
            var x = effects.InverseTransformVector(source.TransformVector(Vector3.right)).magnitude;
            var y = effects.InverseTransformVector(source.TransformVector(Vector3.up)).magnitude;
            return new Vector3(Mathf.Sign(source.localScale.x) * x, Mathf.Sign(source.localScale.y) * y, 1f);
        }

        private void OfflineAd() => ShowNotice("Ads aren't available offline.");

        private void ShowNotice(string text) => ShowNotice(text, 2.7f);

        private void ShowNotice(string text, float duration)
        {
            notice.text = text;
            notice.transform.parent.gameObject.SetActive(true);
            noticeUntil = Time.unscaledTime + duration;
        }

        private Vector2 OrderPosition(int index) => new Vector2((index - 1) * 220, modernStorage ? 650 + OrderHudLift : (useCompactHud ? 669 : 602));
        private Vector2 StashPosition(int index) => modernStorage ? (Vector2)effects.InverseTransformPoint(stashIcons[index].rectTransform.TransformPoint(stashIcons[index].rectTransform.rect.center)) : new Vector2((index - 3) * 81, 452 + StorageHudOffset);

        private static RectTransform Rect(string name, Transform parent, Vector2 center, Vector2 size)
        {
            var child = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            child.SetParent(parent, false);
            child.anchoredPosition = center;
            child.sizeDelta = size;
            return child;
        }

        private static RectTransform Layer(string name, Transform parent, bool acceptsInput)
        {
            var root = Rect(name, parent, Vector2.zero, DesignSize);
            var group = root.gameObject.AddComponent<CanvasGroup>();
            group.interactable = group.blocksRaycasts = acceptsInput;
            return root;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, Vector2 center, Vector2 size, Color tint)
        {
            var image = Rect(name, parent, center, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.color = tint;
            image.raycastTarget = false;
            return image;
        }

        private Text Label(string name, Transform parent, string value, Vector2 center, Vector2 size, int points, Color color)
        {
            var label = Rect(name, parent, center, size).gameObject.AddComponent<Text>();
            label.font = font;
            label.text = value;
            label.fontSize = points;
            label.fontStyle = FontStyle.Normal;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = color;
            label.raycastTarget = false;
            return label;
        }

        private static Button ButtonOn(Image image, UnityEngine.Events.UnityAction action)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            UiMotion.BindButton(button);
            button.onClick.AddListener(action);
            return button;
        }
    }
}
