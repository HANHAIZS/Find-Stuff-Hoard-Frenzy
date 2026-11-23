using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed class EnergyShortagePopupView : ClutterHuntController, IUiPopupView
    {
        public const string ResourceKey = "Prefabs/UI/Popups/EnergyShortagePopup";
        [SerializeField] private RectTransform content;
        [SerializeField] private RectTransform backdrop;
        [SerializeField] private Button close;
        [SerializeField] private Button buy;
        private Action<EnergyShortagePopupView> closed;
        private Action<string> showNotice;
        private MenuModel menu;
        private WalletModel wallet;
        private Canvas canvas;
        private RectTransform root;
        private Rect lastPixels, lastSafe;
        private Vector3 lastScale, lastPosition;
        private float nextRefresh;
        private bool initialized;
        public string PopupId => "EnergyShortage";
        private UiPopupMotion motion;
        public bool IsOpen { get; private set; }

        internal void Initialize(Action<EnergyShortagePopupView> onClosed, Action<string> notice)
        {
            if (initialized) return;
            canvas = GetComponentInParent<Canvas>();
            if (content == null || backdrop == null || close == null || buy == null || canvas == null)
                throw new InvalidOperationException("Incomplete energy shortage popup bindings or Canvas.");
            menu = this.GetModel<MenuModel>();wallet = this.GetModel<WalletModel>();
            root = (RectTransform)transform;closed = onClosed;showNotice = notice;
            close.onClick.AddListener(CloseFromInput);buy.onClick.AddListener(BuyFromInput);
            initialized = true;
        }
        private bool CanAct => initialized && IsOpen && isActiveAndEnabled &&
            menu.EnergyShortageOpen.Value && !menu.Loading.Value
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            && !menu.DeveloperKeyboardBlocked
#endif
            ;
        private void CloseFromInput() { if (CanAct) Close(); }
        private void BuyFromInput()
        {
            if (!CanAct) return;
            var purchased = this.SendCommand<bool>(new BuyEnergyCommand());
            if (purchased || wallet.Energy.Value > 0) Close();
            else if (!string.IsNullOrEmpty(menu.Notice.Value)) showNotice(menu.Notice.Value);
        }
        public void Open(object arguments)
        {
            if (!initialized) throw new InvalidOperationException("Initialize energy popup before opening.");
            IsOpen = true;gameObject.SetActive(true);transform.SetAsLastSibling();
            nextRefresh = Time.unscaledTime + 1f;Fit(true);motion=UiPopupMotion.Bind(gameObject,content,backdrop);motion.Show();
        }
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen=false;
            if(motion!=null)motion.Hide(()=>closed?.Invoke(this));
            else {gameObject.SetActive(false);closed?.Invoke(this);}
        }
        private void Update()
        {
            if (!CanAct) return;
            if (Input.GetKeyDown(KeyCode.Escape)) { CloseFromInput();return; }
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + 1f;
            this.SendCommand(new RefreshWalletCommand());
            if (wallet.Energy.Value > 0) Close();
        }
        private void LateUpdate() { if (IsOpen) Fit(false); }
        private void Fit(bool force)
        {
            var pixels = canvas.pixelRect;var safe = UnityEngine.Device.Screen.safeArea;
            var scale = root.lossyScale;var position = root.position;
            if (!force && pixels == lastPixels && safe == lastSafe && scale == lastScale && position == lastPosition) return;
            if (pixels.width <= 0 || pixels.height <= 0) return;
            lastPixels = pixels;lastSafe = safe;lastScale = scale;lastPosition = position;
            var canvasRect = (RectTransform)canvas.transform;var dimParent = (RectTransform)backdrop.parent;
            var min = (Vector2)dimParent.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.min));
            var max = (Vector2)dimParent.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.max));
            backdrop.anchoredPosition = (min + max) * .5f;
            backdrop.sizeDelta = max - min - Vector2.Scale(dimParent.rect.size, backdrop.anchorMax - backdrop.anchorMin);
            var safeMin = Vector2.Max(pixels.min, safe.min);var safeMax = Vector2.Min(pixels.max, safe.max);
            if (safeMax.x <= safeMin.x || safeMax.y <= safeMin.y) { safeMin = pixels.min;safeMax = pixels.max; }
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            Vector2 lower, upper;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safeMin, camera, out lower) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safeMax, camera, out upper)) return;
            var available = upper - lower;
            var fit = Mathf.Clamp(Mathf.Min((available.x - 32f) / 676f, (available.y - 64f) / 900f), .1f, 1f);
            content.localScale = Vector3.one * fit;content.anchoredPosition = (lower + upper) * .5f + Vector2.down * 12f * fit;
        }
        private void OnDisable(){if(IsOpen){IsOpen=false;closed?.Invoke(this);}}
        private void OnDestroy()
        {
            if (IsOpen) { IsOpen = false;closed?.Invoke(this); }
            closed = null;showNotice = null;
        }
    }
}
