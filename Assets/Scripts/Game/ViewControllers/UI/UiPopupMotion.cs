using System;
using UnityEngine;
namespace ClutterHunt
{
    [DefaultExecutionOrder(10000)]
    public sealed class UiPopupMotion : ClutterHuntController
    {
        public const float OpenSeconds=.25f, CloseSeconds=.15f;
        private RectTransform panel;
        private CanvasGroup panelOpacity,dimOpacity,input;
        private Vector3 baseline,lastApplied;
        private float originalPanelAlpha,originalDimAlpha,elapsed,fromScale,fromAlpha;
        private bool applied,closing,originalInput;
        private Action hidden;
        public float ScaleFactor {get;private set;}=1f;
        public float Opacity {get;private set;}=1f;
        public bool IsAnimating {get;private set;}
        public bool IsClosing=>closing;
        public float Progress {get;private set;}
        public bool AnimatePanel {get;set;}=true;
        public float OpenDuration {get;set;}=OpenSeconds;
        public float CloseDuration {get;set;}=CloseSeconds;
        public float FadeDuration {get;set;}
        public float ElapsedSeconds=>elapsed;
        public float OpenStartScale {get;set;}=.85f;
        public float OpenPeakScale {get;set;}=1.03f;
        public float CloseEndScale {get;set;}=.85f;
        public static float OpenScale(float t)
        {
            t=Mathf.Clamp01(t);
            return t<.7f ? Mathf.Lerp(.85f,1.03f,Ease(t/.7f)) : Mathf.Lerp(1.03f,1f,Ease((t-.7f)/.3f));
        }
        private static float Ease(float t)=>t*t*(3-2*t);
        public static UiPopupMotion Bind(GameObject root,RectTransform content,RectTransform dim)
        {
            var motion=root.GetComponent<UiPopupMotion>();if(motion!=null)return motion;
            motion=root.AddComponent<UiPopupMotion>();motion.panel=content;motion.baseline=content.localScale;
            motion.panelOpacity=Group(content.gameObject);motion.originalPanelAlpha=motion.panelOpacity.alpha;
            if(dim!=null){motion.dimOpacity=Group(dim.gameObject);motion.originalDimAlpha=motion.dimOpacity.alpha;}
            motion.input=Group(root);motion.originalInput=motion.input.interactable;
            UiMotion.BindButtons(root.transform);return motion;
        }
        private static CanvasGroup Group(GameObject go)
        {
            var group=go.GetComponent<CanvasGroup>();
            if(group==null)group=go.AddComponent<CanvasGroup>();
            return group;
        }
        public void Show()
        {
            // Replace retires the previous window before the new window accepts actions.
            if(transform.parent!=null)
                foreach(Transform sibling in transform.parent)
                {
                    if(sibling==transform)continue;
                    var previous=sibling.GetComponent<UiPopupMotion>();
                    if(previous!=null&&previous.IsClosing)previous.FinishClose();
                }
            hidden=null;closing=false;elapsed=0;IsAnimating=true;
            input.interactable=originalInput;gameObject.SetActive(true);transform.SetAsLastSibling();
            Progress=0;ScaleFactor=OpenStartScale;Opacity=0;Draw();
        }
        public void Hide(Action onHidden)
        {
            if(closing)return;
            closing=true;hidden=onHidden;elapsed=0;Progress=0;fromScale=ScaleFactor;fromAlpha=Opacity;
            input.interactable=false;IsAnimating=true;
            if(!isActiveAndEnabled)FinishClose();
        }
        public void FinishClose()
        {
            if(!closing)return;
            closing=false;IsAnimating=false;var done=hidden;hidden=null;
            Restore();gameObject.SetActive(false);done?.Invoke();
        }
        private void LateUpdate()
        {
            if(panel==null)return;
            if(IsAnimating)
            {
                elapsed+=Time.unscaledDeltaTime;
                if(closing)
                {
                    var t=Mathf.Clamp01(elapsed/Mathf.Max(.001f,CloseDuration));
                    Progress=t;
                    ScaleFactor=Mathf.Lerp(fromScale,CloseEndScale,Ease(t));
                    Opacity=Mathf.Lerp(fromAlpha,0,Ease(Mathf.Clamp01(elapsed/Mathf.Max(.001f,FadeDuration>0?FadeDuration:CloseDuration))));
                    if(t>=1){FinishClose();return;}
                }
                else
                {
                    var t=Mathf.Clamp01(elapsed/Mathf.Max(.001f,OpenDuration));Progress=t;ScaleFactor=t<.7f?Mathf.Lerp(OpenStartScale,OpenPeakScale,Ease(t/.7f)):Mathf.Lerp(OpenPeakScale,1f,Ease((t-.7f)/.3f));
                    Opacity=Ease(Mathf.Clamp01(elapsed/Mathf.Max(.001f,FadeDuration>0?FadeDuration:OpenDuration*.75f)));
                    if(t>=1){ScaleFactor=Opacity=1;IsAnimating=false;}
                }
            }
            Draw();
        }
        private void Draw()
        {
            // Layout owns baseline scale; compose the animation after all layout writers.
            if(!applied || (panel.localScale-lastApplied).sqrMagnitude>.00000001f)baseline=panel.localScale;
            lastApplied=baseline*(AnimatePanel?ScaleFactor:1);panel.localScale=lastApplied;applied=true;
            panelOpacity.alpha=originalPanelAlpha*(AnimatePanel?Opacity:1);if(dimOpacity!=null)dimOpacity.alpha=originalDimAlpha*Opacity;
        }
        private void Restore()
        {
            if(panel!=null && applied && (panel.localScale-lastApplied).sqrMagnitude<.00000001f)panel.localScale=baseline;
            applied=false;ScaleFactor=Opacity=1;
            if(panelOpacity!=null)panelOpacity.alpha=originalPanelAlpha;
            if(dimOpacity!=null)dimOpacity.alpha=originalDimAlpha;
            if(input!=null)input.interactable=originalInput;
        }
        private void OnDisable(){if(closing)FinishClose();else{IsAnimating=false;Restore();}}
        private void OnDestroy(){var done=hidden;hidden=null;closing=false;done?.Invoke();}
    }
}
