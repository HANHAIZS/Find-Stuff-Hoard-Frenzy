using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed class LevelQuitPopupView : ClutterHuntController, IUiPopupView
    {
        public const string ResourceKey = "Prefabs/UI/Popups/LevelQuitPopup";
        [SerializeField] private RectTransform content;
        [SerializeField] private RectTransform backdrop;
        [SerializeField] private Button close;
        [SerializeField] private Button quit;
        private Action<LevelQuitPopupView> closed;
        private MenuModel menu;
        private IUnRegister noticeSubscription;
        private bool initialized;
        public string PopupId => "LevelQuit";
        private UiPopupMotion motion;
        public bool IsOpen { get; private set; }
        internal RectTransform Content => content;
        internal RectTransform Backdrop => backdrop;

        internal void Initialize(Action<LevelQuitPopupView> onClosed, Action confirm, Action<string> notice)
        {
            if (initialized) return;
            if (content == null || backdrop == null || close == null || quit == null ||
                confirm == null || GetComponentInParent<Canvas>() == null)
                throw new InvalidOperationException("Incomplete level quit popup bindings or Canvas.");
            menu = this.GetModel<MenuModel>();
            closed = onClosed;
            close.onClick.AddListener(() => { if (CanAct) Close(); });
            quit.onClick.AddListener(() => { if (CanAct) confirm(); });
            noticeSubscription = menu.Notice.Register(message =>
            {
                if (IsOpen && !string.IsNullOrEmpty(message)) notice(message);
            });
            initialized = true;
        }
        private bool CanAct => initialized && IsOpen && isActiveAndEnabled &&
            menu.LevelQuitOpen.Value && !menu.Loading.Value;
        public void Open(object arguments)
        {
            if (!initialized) throw new InvalidOperationException("Initialize level quit popup before opening.");
            IsOpen = true;
            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            motion=UiPopupMotion.Bind(gameObject,content,backdrop);motion.Show();
        }
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen=false;
            if(motion!=null)motion.Hide(()=>closed?.Invoke(this));
            else {gameObject.SetActive(false);closed?.Invoke(this);}
        }
        private void OnDisable(){if(IsOpen){IsOpen=false;closed?.Invoke(this);}}
        private void OnDestroy()
        {
            noticeSubscription?.UnRegister();
            if (IsOpen) { IsOpen = false; closed?.Invoke(this); }
            closed = null;
        }
    }
}
