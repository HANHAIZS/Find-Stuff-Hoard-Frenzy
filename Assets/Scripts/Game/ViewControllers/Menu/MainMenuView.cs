using System;
using System.Collections.Generic;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class MainMenuView : ClutterHuntController
    {
        [Serializable]
        public sealed class TabBinding
        {
            public Button button;
            public Image divider;
            public RectTransform icon;
            public CanvasGroup caption;
            public GameObject page;
        }
        [SerializeField] private TabBinding[] tabs;
        [SerializeField] private Image homeBackground;
        [SerializeField] private Image commonBackground;
        [SerializeField] private RectTransform safeArea;
        [SerializeField] private RectTransform navigation;
        [SerializeField] private RectTransform backgroundBar;
        [SerializeField] private RectTransform navigationUnderlay;
        private float navigationSafeBottom;
        private float homePlayNavigationGap;
        private readonly RectTransform[] navigationCaptions = new RectTransform[5];
        private readonly Vector2[] captionPositions = new Vector2[5];
        private readonly Vector3[] captionScales = new Vector3[5];
        [SerializeField] private RectTransform selectionFrame;
        [SerializeField] private RectTransform topEdgeLeft;
        [SerializeField] private RectTransform topEdgeRight;
        [SerializeField] private float topEdgeY = 121.8f;
        [SerializeField] private Button playButton;
        [SerializeField] private Button homeAvatar;
        [SerializeField] private Text playLabel;
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private CanvasGroup pageInput;
        [SerializeField] private CanvasGroup blocker;
        [SerializeField] private Text notice;
        [SerializeField] private float transitionSeconds = 0.22f;
        [SerializeField] private float barHeight = 128f;
        [SerializeField] private float selectedHeight = 168f;
        [SerializeField] private float inactiveIconSize = 102f;
        [SerializeField] private float activeIconSize = 126f;
        [SerializeField] private float activeWidthRatio = 1.414f;
        private readonly float[] selection = new float[5];
        private readonly float[] selectionVelocity = new float[5];
        private float highlightX;
        private float highlightVelocity;
        private bool highlightPlaced;
        private readonly List<IUnRegister> subscriptions = new List<IUnRegister>();
        private MenuModel model;
        private ProgressModel progress;
        private int selected;
        private bool animating;
        private Rect lastSafeArea;
        private Vector2 lastViewport;
        private float lastSafeWidth;
        private Canvas canvas;
        private float noticeUntil;
        private bool initialized;
        private void Awake()
        {
            canvas = GetComponent<Canvas>();
            model = this.GetModel<MenuModel>();
            progress = this.GetModel<ProgressModel>();
            GameAudioView.Ensure();
            if (tabs == null || tabs.Length != 5 || levelButtons == null || levelButtons.Length != LevelCatalog.Count)
                throw new InvalidOperationException("Main menu bindings are incomplete.");
            for (var i = 0; i < tabs.Length; i++)
            {
                navigationCaptions[i] = (RectTransform)tabs[i].caption.transform;
                captionPositions[i] = navigationCaptions[i].anchoredPosition;
                captionScales[i] = navigationCaptions[i].localScale;
                var tab = (MenuTab)i;
                tabs[i].button.onClick.AddListener(() => this.SendCommand(new SelectMenuTabCommand(tab)));
            }
            for (var i = 0; i < levelButtons.Length; i++)
            {
                var level = i + 1;
                levelButtons[i].onClick.AddListener(() => TryEnterLevel(level));
            }
            homePlayNavigationGap = ((RectTransform)playButton.transform).anchoredPosition.y - selectedHeight;
            playButton.onClick.AddListener(() => TryEnterLevel());
            subscriptions.Add(model.Selected.Register(OnSelected));
            subscriptions.Add(model.Loading.Register(RenderLoading));
            subscriptions.Add(model.Notice.Register(ShowNotice));
            subscriptions.Add(progress.CompletedThrough.Register(_ => RenderProgress()));
            subscriptions.Add(progress.SaveNotice.Register(ShowNotice));
            UiMotion.BindButtons(transform,tabs[0].button.transform.parent);
            BindWallet();
            BindSettings();
            BindEnergyShortage();
            BindSceneTransition();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            BindDeveloperPresentation();
#endif
            BindShop();
            BindRank();
            BindTeam();
            BindLevels();
            BindShopHeader();
            selected = (int)model.Selected.Value;
            selection[selected] = 1f;
            initialized = true;
            RenderPage();
            RenderProgress();
            RenderLoading(model.Loading.Value);
            RefreshLayout();
            ShowNotice(progress.SaveNotice.Value);
            this.SendCommand(new PersistProgressCommand());
        }
        private void OnSelected(MenuTab tab)
        {
            selected = (int)tab;
            animating = true;
            RenderPage();
        }
        private void RenderPage()
        {
            homeBackground.gameObject.SetActive(selected == (int)MenuTab.Home);
            commonBackground.gameObject.SetActive(selected != (int)MenuTab.Home);
            rankTopBar.gameObject.SetActive(selected == (int)MenuTab.Rank);
            teamTopBar.gameObject.SetActive(selected == (int)MenuTab.Team);
            levelsTopBar.gameObject.SetActive(selected == (int)MenuTab.Levels);
            settingsButton.gameObject.SetActive(selected == (int)MenuTab.Home);
            if(homeAvatar!=null)homeAvatar.gameObject.SetActive(selected == (int)MenuTab.Home);
            RenderWalletVisibility();
            RetargetShopHeader();
            for (var i = 0; i < 5; i++) tabs[i].page.SetActive(i == selected);
        }
        private void RenderProgress()
        {
            playLabel.text = "Level " + progress.PlayableLevel;
            for (var i = 0; i < levelButtons.Length; i++)
                levelButtons[i].interactable = i < progress.PlayableLevel;
        }
        private void RenderLoading(bool loading)
        {
            ApplyMenuInput();
            sceneTransition.gameObject.SetActive(loading && model.TransitionVisible.Value);
            blocker.gameObject.SetActive(loading);
            blocker.blocksRaycasts = loading;
            blocker.interactable = loading;
        }
        private void ShowNotice(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            notice.text = message;
            notice.transform.parent.gameObject.SetActive(true);
            noticeUntil = Time.unscaledTime + 5f;
        }
        private void Update()
        {
            if (!initialized) return;
            if(model.SettingsOpen.Value
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                &&!model.DeveloperKeyboardBlocked
#endif
                &&Input.GetKeyDown(KeyCode.Escape)&&settingsPopup!=null)settingsPopup.Close();
            TickWallet();
            TickShopHeader(Time.unscaledDeltaTime);
            TickSceneTransition();
            if (animating) AdvanceSelection(Time.unscaledDeltaTime);
            if (noticeUntil > 0 && Time.unscaledTime >= noticeUntil)
            {
                notice.transform.parent.gameObject.SetActive(false);
                noticeUntil = 0;
            }
        }
        private void LateUpdate() { if (initialized) RefreshLayout(); }
        private void OnApplicationPause(bool paused)
        {
            if (paused && initialized)
            {
                this.SendCommand(new PersistProgressCommand());
                this.SendCommand(new PersistWalletCommand());
                this.SendCommand(new PersistSettingsCommand());
            }
        }
        private void OnDestroy()
        {
            energyShortage?.Dispose();
            foreach (var subscription in subscriptions) subscription.UnRegister();
            subscriptions.Clear();
            DisposeShopPurchase();
            DisposeSettings();
            this.SendCommand(new ReleaseSceneTransitionCommand());
        }
    }
}
