using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed class ShopPurchasePopupView : ClutterHuntController,IUiPopupView
    {
        public const string Id="ShopPurchase";
        public const string ResourceKey="Prefabs/UI/Popups/ShopPurchasePopup";
        [SerializeField] private RectTransform content;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button continueButton;
        private Text failureMessage;
        private Action<ShopPurchasePopupView> closed;
        private MenuModel menu;
        private Canvas canvas;
        private RectTransform root;
        private Vector2 lastViewport;
        private Rect lastSafe;
        private bool initialized;
        public string PopupId=>Id;
        private UiPopupMotion motion;
        public bool IsOpen{get;private set;}
        public void Initialize(Action<ShopPurchasePopupView> onClosed)
        {
            if(initialized)return;
            if(content==null||closeButton==null||continueButton==null)
                throw new InvalidOperationException("Shop purchase popup bindings are incomplete.");
            canvas=GetComponentInParent<Canvas>();
            if(canvas==null)throw new InvalidOperationException("Shop purchase popup Canvas is missing.");
            failureMessage=content.Find("Inset/Message")?.GetComponent<Text>();
            root=(RectTransform)transform;menu=this.GetModel<MenuModel>();closed=onClosed;
            closeButton.onClick.AddListener(CloseFromInput);continueButton.onClick.AddListener(CloseFromInput);
            initialized=true;
        }
        private void CloseFromInput()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if(menu!=null&&menu.DeveloperKeyboardBlocked)return;
#endif
            if(initialized&&IsOpen&&menu.ShopPurchaseOpen.Value&&!menu.Loading.Value)Close();
        }
        public void Open(object arguments)
        {
            if(!initialized)throw new InvalidOperationException("Initialize Shop purchase popup before opening.");
            if(failureMessage!=null)failureMessage.text="Purchase failed!";
            IsOpen=true;gameObject.SetActive(true);Fit(true);motion=UiPopupMotion.Bind(gameObject,content,(RectTransform)transform.Find("DimBackground"));motion.Show();
        }
        public void Close()
        {
            if(!IsOpen)return;
            IsOpen=false;
            if(motion!=null)motion.Hide(()=>closed?.Invoke(this));
            else {gameObject.SetActive(false);closed?.Invoke(this);}
        }
        private void Update(){if(IsOpen&&Input.GetKeyDown(KeyCode.Escape))CloseFromInput();}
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
            var scale=Mathf.Clamp(Mathf.Min((size.x-32)/676f,(size.y-64)/900f),.1f,1f);
            content.localScale=Vector3.one*scale;
            content.anchoredPosition=Vector2.Scale((min+max)*.5f-Vector2.one*.5f,viewport)+new Vector2(0,-12*scale);
        }
        private void OnDisable(){if(IsOpen){IsOpen=false;closed?.Invoke(this);}}
        private void OnDestroy()
        {
            if(IsOpen){IsOpen=false;closed?.Invoke(this);}
            closed=null;
        }
    }
}
