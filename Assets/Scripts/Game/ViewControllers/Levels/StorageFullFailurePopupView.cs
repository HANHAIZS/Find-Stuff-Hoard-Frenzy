using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed class StorageFullFailurePopupView : ClutterHuntController, IUiPopupView
    {
        public const string ResourceKey = "Prefabs/UI/Popups/StorageFullFailurePopup";
        [SerializeField] private RectTransform content;
        [SerializeField] private RectTransform backdrop;
        [SerializeField] private Button clear;
        [SerializeField] private Button close;
        private MenuModel menu;
        private LevelModel level;
        private Canvas canvas;
        private UiPopupMotion motion;
        private Action<StorageFullFailurePopupView> closed;
        private bool initialized;
        private Rect lastPixels, lastSafe;
        public string PopupId => "StorageFullFailure";
        public bool IsOpen { get; private set; }
        internal bool CanAct => initialized && IsOpen && isActiveAndEnabled &&
            level.Status == LevelStatus.Failed && !menu.Loading.Value && !menu.SettingsOpen.Value &&
            !menu.LevelQuitOpen.Value && !menu.EnergyShortageOpen.Value && !menu.ShopPurchaseOpen.Value;

        internal void Initialize(Action<StorageFullFailurePopupView> onClosed, Action revive, Action home)
        {
            if (initialized) return;
            canvas = GetComponentInParent<Canvas>();
            if (content == null || backdrop == null || clear == null || close == null || canvas == null || revive == null || home == null)
                throw new InvalidOperationException("Incomplete storage-full popup bindings or Canvas.");
            menu = this.GetModel<MenuModel>();
            level = this.GetModel<LevelModel>();
            closed = onClosed;
            clear.onClick.AddListener(() => { if (CanAct) revive(); });
            close.onClick.AddListener(() => { if (CanAct) home(); });
            initialized = true;
        }
        public void Open(object arguments)
        {
            if (!initialized) throw new InvalidOperationException("Initialize storage-full popup before opening.");
            IsOpen = true;
            gameObject.SetActive(true);
            Fit(true);
            motion = UiPopupMotion.Bind(gameObject, content, backdrop);
            motion.Show();
        }
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            if (motion != null) motion.Hide(() => closed?.Invoke(this));
            else { gameObject.SetActive(false); closed?.Invoke(this); }
        }
        private void LateUpdate() { if (IsOpen) Fit(false); }
        private void Fit(bool force)
        {
            var pixels = canvas.pixelRect;
            var safe = UnityEngine.Device.Screen.safeArea;
            if (!force && pixels == lastPixels && safe == lastSafe) return;
            lastPixels = pixels; lastSafe = safe;
            var root = (RectTransform)transform;
            Vector2 lower, upper;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pixels.min, null, out lower);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, pixels.max, null, out upper);
            backdrop.anchoredPosition = (lower + upper) * .5f;
            backdrop.sizeDelta = upper - lower - Vector2.Scale(root.rect.size, backdrop.anchorMax - backdrop.anchorMin);
            var safeMin = Vector2.Max(safe.min, pixels.min);
            var safeMax = Vector2.Min(safe.max, pixels.max);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safeMin, null, out lower);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safeMax, null, out upper);
            var available = upper - lower;
            var scale = Mathf.Max(.01f, Mathf.Min(available.x / content.sizeDelta.x, available.y / content.sizeDelta.y));
            content.anchoredPosition = (lower + upper) * .5f;
            content.localScale = Vector3.one * scale;
        }
        private void OnDisable()
        {
            if (!IsOpen) return;
            IsOpen = false; closed?.Invoke(this);
        }
        private void OnDestroy()
        {
            if (IsOpen) { IsOpen = false; closed?.Invoke(this); }
            closed = null;
        }
    }
}
