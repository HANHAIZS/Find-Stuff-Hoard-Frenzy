using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed class LevelSettingsPopupView : ClutterHuntController, IUiPopupView
    {
        public const string ResourceKey = "Prefabs/UI/Popups/LevelSettingsPopup";
        [SerializeField] private Button backdrop;
        [SerializeField] private RectTransform rail;
        [SerializeField] private Button close;
        [SerializeField] private Button exit;
        [SerializeField] private Button[] toggles;
        [SerializeField] private GameObject[] offIndicators;

        private readonly IUnRegister[] subscriptions = new IUnRegister[4];
        private Action<LevelSettingsPopupView> onClosed;
        private UserSettingsModel settings;
        private MenuModel navigation;

        public string PopupId => "LevelSettings";
        private UiPopupMotion motion;
        private UiSettingsRailMotion sequence;
        public bool IsOpen { get; private set; }
        internal RectTransform Rail => rail;
        internal RectTransform Backdrop => (RectTransform)backdrop.transform;

        internal void Initialize(Action<LevelSettingsPopupView> closed, Action<string> showNotice, Action requestQuit)
        {
            if (backdrop == null || rail == null || close == null || exit == null || requestQuit == null || toggles == null ||
                offIndicators == null || toggles.Length != 3 || offIndicators.Length != 3)
                throw new InvalidOperationException("Incomplete level settings popup bindings.");
            for (var i = 0; i < toggles.Length; i++)
                if (toggles[i] == null || offIndicators[i] == null)
                    throw new InvalidOperationException("Missing level settings toggle or indicator.");

            onClosed = closed;
            settings = this.GetModel<UserSettingsModel>();
            navigation = this.GetModel<MenuModel>();
            close.onClick.AddListener(CloseFromInput);
            backdrop.onClick.AddListener(CloseFromInput);
            exit.onClick.AddListener(() => { if (CanAct&&exit.IsInteractable()) requestQuit(); });
            for (var i = 0; i < toggles.Length; i++)
            {
                var setting = (UserSetting)i;
                var control=toggles[i];
                toggles[i].onClick.AddListener(() =>
                {
                    if (CanAct&&control.IsInteractable())
                        this.SendCommand(new ToggleUserSettingCommand(setting));
                });
            }
            subscriptions[0] = settings.Music.Register(value => offIndicators[0].SetActive(!value));
            subscriptions[1] = settings.Sound.Register(value => offIndicators[1].SetActive(!value));
            subscriptions[2] = settings.Haptics.Register(value => offIndicators[2].SetActive(!value));
            subscriptions[3] = settings.SaveNotice.Register(message =>
            {
                if (IsOpen && !string.IsNullOrEmpty(message))
                    showNotice(message);
            });
        }
        private bool CanAct => IsOpen && isActiveAndEnabled && navigation.SettingsOpen.Value &&
            !navigation.LevelQuitOpen.Value && !navigation.Loading.Value;
        private void CloseFromInput() { if (CanAct) Close(); }

        public void Open(object arguments)
        {
            if (IsOpen || (motion != null && motion.IsClosing)) return;
            offIndicators[0].SetActive(!settings.Music.Value);
            offIndicators[1].SetActive(!settings.Sound.Value);
            offIndicators[2].SetActive(!settings.Haptics.Value);
            IsOpen = true;
            gameObject.SetActive(true);
            if(motion==null)
            {
                motion=UiPopupMotion.Bind(gameObject,rail,(RectTransform)backdrop.transform);motion.AnimatePanel=false;
                sequence=gameObject.AddComponent<UiSettingsRailMotion>();
                sequence.Initialize(motion,new[]{exit,toggles[0],toggles[2],toggles[1]},(RectTransform)close.transform);
            }
            motion.Show();sequence.Open();
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            IsOpen=false;
            if(motion!=null){sequence.Close();motion.Hide(()=>onClosed?.Invoke(this));}
            else {gameObject.SetActive(false);onClosed?.Invoke(this);}
        }

        private void OnDisable(){if(IsOpen){IsOpen=false;onClosed?.Invoke(this);}}
        private void OnDestroy()
        {
            foreach (var subscription in subscriptions)
                subscription?.UnRegister();
            onClosed = null;
        }
    }
}
