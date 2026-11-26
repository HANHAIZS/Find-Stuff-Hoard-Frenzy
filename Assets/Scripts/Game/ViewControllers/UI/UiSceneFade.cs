using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // A transaction-local cross-scene Blockers owner; no startup resident or gameplay state.
    [RequireComponent(typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasGroup))]
    public sealed class UiSceneFade : ClutterHuntController
    {
        private static UiSceneFade active;
        public const string ResourceKey="Prefabs/UI/FailureSceneTransition";
        private CanvasGroup curtain;
        private RectTransform viewport,logo,frame,track;
        private Image fill;
        private Text percent;
        private Vector2 lastSize;
        private Rect lastSafe;
        private float progress;
        private int displayedPercent=-1;
        public float Opacity=>curtain==null?0:curtain.alpha;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic(){active=null;}
        public static bool Begin(Func<bool> navigate,Func<bool> ready,Action failed)
        {
            if(active!=null||navigate==null||ready==null)return false;
            var prefab=Resources.Load<GameObject>(ResourceKey);
            if(prefab==null||prefab.transform.Find("Background")==null||prefab.transform.Find("Logo")==null||prefab.transform.Find("ProgressFrame/Track/Fill")==null||prefab.transform.Find("ProgressFrame/Percent")==null)
            {Debug.LogWarning("Missing or invalid failure transition: "+ResourceKey);return false;}
            var root=new GameObject("Scene Fade",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasGroup));
            active=root.AddComponent<UiSceneFade>();DontDestroyOnLoad(root);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
            active.curtain=root.GetComponent<CanvasGroup>();active.curtain.alpha=0;active.curtain.blocksRaycasts=true;
            var scaler=root.AddComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(720,1560);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            var art=Instantiate(prefab,root.transform,false);art.name="Transition";art.SetActive(true);
            active.viewport=(RectTransform)root.transform;active.logo=(RectTransform)art.transform.Find("Logo");
            active.frame=(RectTransform)art.transform.Find("ProgressFrame");active.track=(RectTransform)active.frame.Find("Track");
            active.fill=active.track.Find("Fill").GetComponent<Image>();active.percent=active.frame.Find("Percent").GetComponent<Text>();
            Canvas.ForceUpdateCanvases();active.Layout();active.SetProgress(0);
            active.StartCoroutine(active.Transition(navigate,ready,failed));return true;
        }
        private IEnumerator Fade(float from,float to,float duration)
        {
            for(var elapsed=0f;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
            {var t=Mathf.Clamp01(elapsed/duration);curtain.alpha=Mathf.Lerp(from,to,t*t*(3-2*t));if(to>from)SetProgress(.9f*t);yield return null;}
            curtain.alpha=to;if(to>from)SetProgress(.9f);
        }
        private void LateUpdate(){Layout();}
        private void Layout()
        {
            var size=viewport.rect.size;var safe=UnityEngine.Device.Screen.safeArea;
            if(size==lastSize&&safe==lastSafe)return;
            lastSize=size;lastSafe=safe;
            var width=size.x*.52f;logo.sizeDelta=new Vector2(width,width*682f/848f);
            var height=size.x*.8f*98f/1071f;frame.sizeDelta=new Vector2(size.x*.8f,height);
            frame.anchoredPosition=new Vector2(0,Mathf.Max(size.y*.085f,size.y*safe.yMin/Mathf.Max(1,UnityEngine.Device.Screen.height)+height*.5f+12));
            Canvas.ForceUpdateCanvases();fill.pixelsPerUnitMultiplier=58f/Mathf.Max(1,track.rect.height);
            percent.fontSize=Mathf.RoundToInt(height*.65f);SetProgress(progress);
        }
        private void SetProgress(float value)
        {
            progress=Mathf.Clamp01(value);fill.enabled=progress>0;
            fill.rectTransform.sizeDelta=new Vector2(track.rect.width*progress,0);
            var number=progress>=1?100:Mathf.FloorToInt(progress*100);
            if(number!=displayedPercent){displayedPercent=number;percent.text=number+"%";}
        }
        private bool Ready(Func<bool> ready,out bool faulted)
        {
            faulted=false;
            try{return ready();}catch(Exception error){faulted=true;Debug.LogWarning(error.Message,this);return false;}
        }
        private void NotifyFailure(Action failed)
        {try{failed?.Invoke();}catch(Exception error){Debug.LogWarning(error.Message,this);}}
        private IEnumerator Transition(Func<bool> navigate,Func<bool> ready,Action failed)
        {
            try
            {
                yield return Fade(0,1,.22f);
                var accepted=false;
                try{accepted=navigate();}catch(Exception error){Debug.LogWarning(error.Message,this);}
                if(accepted)
                {
                    var deadline=Time.realtimeSinceStartup+30f;
                    for(;;)
                    {
                        bool faulted;
                        if(Ready(ready,out faulted)){SetProgress(1);break;}
                        if(faulted||Time.realtimeSinceStartup>=deadline){NotifyFailure(failed);break;}
                        SetProgress(Mathf.Min(.99f,progress+Time.unscaledDeltaTime*.025f));
                        yield return null;
                    }
                }
                else NotifyFailure(failed);
                yield return Fade(1,0,.28f);
            }
            finally
            {
                if(active==this)active=null;
                if(this!=null)Destroy(gameObject);
            }
        }
        private void OnDestroy(){if(active==this)active=null;}
    }
}
