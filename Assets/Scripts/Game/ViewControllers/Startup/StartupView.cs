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
        [SerializeField] private Button skipButton;
        [SerializeField] private Text failureMessage;
        private MenuModel model;
        private Canvas canvas;
        private RectTransform root;
        private IUnRegister progressSubscription,loadingSubscription,noticeSubscription;
        private Vector2 lastViewport;
        private Rect lastSafe;
        private float lastAdvanceTime;
        private void Awake()
        {
            if(transitionLogo==null||transitionFrame==null||transitionTrack==null||transitionFill==null||transitionPercent==null||retryButton==null||skipButton==null||failureMessage==null)
                throw new InvalidOperationException("Startup presentation bindings are incomplete.");
            canvas=GetComponent<Canvas>();root=(RectTransform)transform;model=this.GetModel<MenuModel>();
            progressSubscription=model.LoadingProgress.Register(RenderProgress);
            loadingSubscription=model.Loading.Register(_=>RenderFailure());
            noticeSubscription=model.Notice.Register(_=>RenderFailure());
            UiMotion.BindButtons(transform);
            retryButton.onClick.AddListener(Begin);
            skipButton.onClick.AddListener(Skip);
            RefreshLayout(true);RenderProgress(0);RenderFailure();
        }
        private void Start(){Begin();}
        private void Begin()
        {
            this.SendCommand<bool>(new StartGameCommand());
            // The cold-load frame began before this request and must not count as visible opening time.
            lastAdvanceTime=Time.realtimeSinceStartup;RenderFailure();
        }
        private void OnEnable(){lastAdvanceTime=Time.realtimeSinceStartup;}
        private void OnApplicationFocus(bool focused){lastAdvanceTime=Time.realtimeSinceStartup;}
        private void OnApplicationPause(bool paused){lastAdvanceTime=Time.realtimeSinceStartup;}
        private void Skip()
        {
            if(this.SendCommand<bool>(new SkipStartupCommand()))skipButton.interactable=false;
        }
        private void RenderFailure()
        {
            var failed=!model.Loading.Value&&!string.IsNullOrEmpty(model.Notice.Value);
            skipButton.interactable=model.Loading.Value;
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
            var now=Time.realtimeSinceStartup;var elapsed=Mathf.Max(0,now-lastAdvanceTime);lastAdvanceTime=now;
            if(model.Loading.Value&&(Application.isEditor||Application.isFocused))
                this.SendCommand(new AdvanceSceneTransitionCommand(elapsed,true));
        }
        private void LateUpdate(){RefreshLayout(false);}
        private void RefreshLayout(bool force)
        {
            var viewport=root.rect.size;var safe=UnityEngine.Device.Screen.safeArea;
            if(!force&&viewport==lastViewport&&safe==lastSafe)return;
            lastViewport=viewport;lastSafe=safe;
            var logoWidth=viewport.x*.52f;transitionLogo.sizeDelta=new Vector2(logoWidth,logoWidth*682f/848f);
            var width=viewport.x*.8f;var height=width*98f/1071f;transitionFrame.sizeDelta=new Vector2(width,height);
            var pixels=canvas.pixelRect;
            var safeRight=pixels.width>0?Mathf.Max(0,(pixels.xMax-safe.xMax)/pixels.width)*viewport.x:0;
            var safeTop=pixels.height>0?Mathf.Max(0,(pixels.yMax-safe.yMax)/pixels.height)*viewport.y:0;
            skipButton.GetComponent<RectTransform>().anchoredPosition=new Vector2(-safeRight-24,-safeTop-16);
            var safeBottom=pixels.height>0?Mathf.Clamp01((safe.yMin-pixels.yMin)/pixels.height):0;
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
