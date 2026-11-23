using System;
using System.Collections.Generic;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed class SettingsPopupView : ClutterHuntController,IUiPopupView
    {
        public const string Id="Settings";
        public const string ResourceKey="Prefabs/UI/Popups/SettingsPopup";
        [SerializeField] private RectTransform content;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button[] preferenceButtons;
        [SerializeField] private GameObject[] offIndicators;
        private readonly List<IUnRegister> subscriptions=new List<IUnRegister>();
        private UserSettingsModel settings;private MenuModel menu;private Canvas canvas;
        private RectTransform root;private Rect lastSafe;private Vector2 lastViewport;
        private Action<SettingsPopupView> closed;private Action<string> notice;
        private bool initialized;
        public string PopupId=>Id;
        private UiPopupMotion motion;
        public bool IsOpen {get;private set;}
        public void Initialize(Action<SettingsPopupView> closed,Action<string> notice)
        {
            if(initialized)return;
            if(content==null||closeButton==null||preferenceButtons==null||preferenceButtons.Length!=3||
                offIndicators==null||offIndicators.Length!=3)throw new InvalidOperationException("Settings popup bindings are incomplete.");
            for(var i=0;i<3;i++)if(preferenceButtons[i]==null||offIndicators[i]==null)
                throw new InvalidOperationException("Settings preference binding is missing.");
            this.closed=closed;this.notice=notice;
            settings=this.GetModel<UserSettingsModel>();menu=this.GetModel<MenuModel>();
            canvas=GetComponentInParent<Canvas>();root=(RectTransform)transform;
            closeButton.onClick.AddListener(()=>{if(CanAct)Close();});
            for(var i=0;i<3;i++)
            {
                var kind=(UserSetting)i;
                preferenceButtons[i].onClick.AddListener(()=>{if(CanAct)this.SendCommand(new ToggleUserSettingCommand(kind));});
            }
            subscriptions.Add(settings.Music.Register(_=>Render()));
            subscriptions.Add(settings.Sound.Register(_=>Render()));
            subscriptions.Add(settings.Haptics.Register(_=>Render()));
            subscriptions.Add(settings.SaveNotice.Register(Notify));
            initialized=true;Render();
        }
        private bool CanAct=>initialized&&IsOpen&&menu.SettingsOpen.Value&&!menu.Loading.Value;
        public void ShowSaveNotice()=>Notify(settings.SaveNotice.Value);
        private void Notify(string text){if(!string.IsNullOrEmpty(text))notice?.Invoke(text);}
        private void Render()
        {
            offIndicators[0].SetActive(!settings.Music.Value);
            offIndicators[1].SetActive(!settings.Sound.Value);
            offIndicators[2].SetActive(!settings.Haptics.Value);
        }
        public void Open(object arguments)
        {
            if(!initialized)throw new InvalidOperationException("Settings popup must be initialized before opening.");
            IsOpen=true;gameObject.SetActive(true);Render();Fit(true);motion=UiPopupMotion.Bind(gameObject,content,(RectTransform)transform.Find("DimBackground"));motion.Show();
        }
        public void Close()
        {
            if(!IsOpen)return;
            IsOpen=false;
            if(motion!=null)motion.Hide(()=>closed?.Invoke(this));
            else {gameObject.SetActive(false);closed?.Invoke(this);}
        }
        private void LateUpdate(){if(IsOpen)Fit(false);}
        private void Fit(bool force)
        {
            var viewport=root.rect.size;var safe=UnityEngine.Device.Screen.safeArea;
            if(!force&&viewport==lastViewport&&safe==lastSafe)return;
            var pixels=canvas.pixelRect;if(pixels.width<=0||pixels.height<=0)return;
            lastViewport=viewport;lastSafe=safe;
            var min=Rect.PointToNormalized(pixels,safe.min);var max=Rect.PointToNormalized(pixels,safe.max);
            if(max.x<=min.x||max.y<=min.y){min=Vector2.zero;max=Vector2.one;}
            min=Vector2.Max(Vector2.zero,min);max=Vector2.Min(Vector2.one,max);
            var size=Vector2.Scale(max-min,viewport);
            var scale=Mathf.Clamp(Mathf.Min((size.x-32)/676f,(size.y-64)/900f),0.1f,1f);
            content.localScale=Vector3.one*scale;
            content.anchoredPosition=Vector2.Scale((min+max)*0.5f-Vector2.one*0.5f,viewport)+new Vector2(0,-12*scale);
        }
        private void OnDisable(){if(IsOpen){IsOpen=false;closed?.Invoke(this);}}
        private void OnDestroy()
        {
            foreach(var subscription in subscriptions)subscription.UnRegister();subscriptions.Clear();
            if(IsOpen){IsOpen=false;closed?.Invoke(this);}
            closed=null;notice=null;
        }
    }
}
