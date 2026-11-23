using System;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // Scene-local opening presentation; shared loading rules stay in MenuNavigationSystem.
    public sealed class StartupView : ClutterHuntController
    {
        [SerializeField] private RectTransform transitionLogo;
        [SerializeField] private RectTransform transitionFrame;
        [SerializeField] private RectTransform transitionTrack;
        [SerializeField] private Image transitionFill;
        [SerializeField] private Text transitionPercent;
        [SerializeField] private Button retryButton;
        [SerializeField] private Text failureMessage;
        private MenuModel model;
        private Canvas canvas;
        private RectTransform root;
        private IUnRegister progressSubscription,loadingSubscription,noticeSubscription;
        private Vector2 lastViewport;
        private Rect lastSafe;
        private void Awake()
        {
            if(transitionLogo==null||transitionFrame==null||transitionTrack==null||transitionFill==null||transitionPercent==null||retryButton==null||failureMessage==null)
                throw new InvalidOperationException("Startup presentation bindings are incomplete.");
            canvas=GetComponent<Canvas>();root=(RectTransform)transform;model=this.GetModel<MenuModel>();
            progressSubscription=model.LoadingProgress.Register(RenderProgress);
            loadingSubscription=model.Loading.Register(_=>RenderFailure());
            noticeSubscription=model.Notice.Register(_=>RenderFailure());
            UiMotion.BindButtons(transform);
            retryButton.onClick.AddListener(Begin);
            RefreshLayout(true);RenderProgress(0);RenderFailure();
        }
        private void Start(){Begin();}
        private void Begin(){this.SendCommand<bool>(new StartGameCommand());RenderFailure();}
        private void RenderFailure()
        {
            var failed=!model.Loading.Value&&!string.IsNullOrEmpty(model.Notice.Value);
            retryButton.gameObject.SetActive(failed);failureMessage.gameObject.SetActive(failed);
            failureMessage.text=failed?model.Notice.Value:string.Empty;
        }
        private void RenderProgress(float value)
        {
            value=Mathf.Clamp01(value);transitionFill.enabled=value>0;
            transitionFill.rectTransform.sizeDelta=new Vector2(transitionTrack.rect.width*value,0);
            transitionPercent.text=(value>=1?100:Mathf.FloorToInt(value*100))+"%";
        }
        private void Update()
        {
            if(model.Loading.Value)
                this.SendCommand(new AdvanceSceneTransitionCommand(Time.unscaledDeltaTime,Application.isEditor||Application.isFocused));
        }
        private void LateUpdate(){RefreshLayout(false);}
        private void RefreshLayout(bool force)
        {
            var viewport=root.rect.size;var safe=UnityEngine.Device.Screen.safeArea;
            if(!force&&viewport==lastViewport&&safe==lastSafe)return;
            lastViewport=viewport;lastSafe=safe;
            var logoWidth=viewport.x*.52f;transitionLogo.sizeDelta=new Vector2(logoWidth,logoWidth*682f/848f);
            var width=viewport.x*.8f;var height=width*98f/1071f;transitionFrame.sizeDelta=new Vector2(width,height);
            var pixels=canvas.pixelRect;var safeBottom=pixels.height>0?Mathf.Clamp01((safe.yMin-pixels.yMin)/pixels.height):0;
            transitionFrame.anchoredPosition=new Vector2(0,Mathf.Max(viewport.y*.085f,viewport.y*safeBottom+height*.5f+12));
            transitionFill.pixelsPerUnitMultiplier=58f/Mathf.Max(1,transitionTrack.rect.height);
            transitionPercent.fontSize=Mathf.RoundToInt(height*.65f);RenderProgress(model.LoadingProgress.Value);
        }
        private void OnDestroy()
        {
            progressSubscription?.UnRegister();loadingSubscription?.UnRegister();noticeSubscription?.UnRegister();
            if(model!=null)this.SendCommand(new ReleaseSceneTransitionCommand());
        }
    }
}
