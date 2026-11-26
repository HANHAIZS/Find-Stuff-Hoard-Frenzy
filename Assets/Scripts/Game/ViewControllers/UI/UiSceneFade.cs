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
        private CanvasGroup curtain;
        public float Opacity=>curtain==null?0:curtain.alpha;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic(){active=null;}
        public static bool Begin(Func<bool> navigate,Func<bool> ready,Action failed)
        {
            if(active!=null||navigate==null||ready==null)return false;
            var root=new GameObject("Scene Fade",typeof(RectTransform),typeof(Canvas),typeof(GraphicRaycaster),typeof(CanvasGroup));
            active=root.AddComponent<UiSceneFade>();DontDestroyOnLoad(root);
            var canvas=root.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32760;
            active.curtain=root.GetComponent<CanvasGroup>();active.curtain.alpha=0;active.curtain.blocksRaycasts=true;
            var image=new GameObject("Curtain",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(root.transform,false);image.rectTransform.anchorMin=Vector2.zero;image.rectTransform.anchorMax=Vector2.one;
            image.rectTransform.offsetMin=image.rectTransform.offsetMax=Vector2.zero;image.color=Color.black;image.raycastTarget=true;
            active.StartCoroutine(active.Transition(navigate,ready,failed));return true;
        }
        private IEnumerator Fade(float from,float to,float duration)
        {
            for(var elapsed=0f;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
            {var t=Mathf.Clamp01(elapsed/duration);curtain.alpha=Mathf.Lerp(from,to,t*t*(3-2*t));yield return null;}
            curtain.alpha=to;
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
                        if(Ready(ready,out faulted))break;
                        if(faulted||Time.realtimeSinceStartup>=deadline){NotifyFailure(failed);break;}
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
