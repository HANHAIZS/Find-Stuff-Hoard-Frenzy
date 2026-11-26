using System;
using System.Collections;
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
        private bool initialized,actionPending;
        private Coroutine actionRoutine;
        private int actionVersion;
        private Rect lastPixels, lastSafe;
        public string PopupId => "StorageFullFailure";
        public bool IsOpen { get; private set; }
        internal bool CanAct => initialized && IsOpen && isActiveAndEnabled && !actionPending &&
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
            clear.onClick.AddListener(() => QueueAction(clear,revive));
            close.onClick.AddListener(() => QueueAction(close,home));
            initialized = true;
        }
        public void Open(object arguments)
        {
            if (!initialized) throw new InvalidOperationException("Initialize storage-full popup before opening.");
            IsOpen = true;
            gameObject.SetActive(true);
            Fit(true);
            motion = UiPopupMotion.Bind(gameObject, content, backdrop);
            motion.OpenDuration=.34f;motion.CloseDuration=.20f;motion.FadeDuration=.22f;
            motion.OpenStartScale=.76f;motion.OpenPeakScale=1.06f;motion.CloseEndScale=.9f;
            foreach(var b in new[]{clear,close})
            {
                var press=b.GetComponent<UiButtonPress>();press.PressedScale=.88f;press.OvershootScale=1.06f;
            }
            motion.Show();
        }
        public void Close()
        {
            if (!IsOpen) return;
            CancelAction();
            IsOpen = false;
            if (motion != null) motion.Hide(() => closed?.Invoke(this));
            else { gameObject.SetActive(false); closed?.Invoke(this); }
        }
        private void QueueAction(Button button,Action action)
        {
            if(!CanAct)return;
            actionPending=true;var version=++actionVersion;
            button.GetComponent<UiButtonPress>()?.PlayClick();
            actionRoutine=StartCoroutine(AfterPress(action,version));
        }
        private IEnumerator AfterPress(Action action,int version)
        {
            yield return new WaitForSecondsRealtime(.11f);
            if(version!=actionVersion)yield break;
            actionRoutine=null;actionPending=false;
            if(CanAct)action();
        }
        private void CancelAction()
        {
            actionVersion++;actionPending=false;
            if(actionRoutine!=null)StopCoroutine(actionRoutine);actionRoutine=null;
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
            var scale = Mathf.Clamp(Mathf.Min((available.x-32f)/676f,(available.y-64f)/900f),.1f,1f);
            content.anchoredPosition = (lower + upper) * .5f;
            content.localScale = Vector3.one * scale;
        }
        private void OnDisable()
        {
            CancelAction();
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
