using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace ClutterHunt
{
    [DefaultExecutionOrder(10001)]
    public sealed class UiButtonPress : ClutterHuntController,IPointerDownHandler,IPointerUpHandler,IPointerExitHandler,ISubmitHandler
    {
        private Button button;private Vector3 baseline,lastApplied;
        private bool applied,pressed,animating;private int pointer;
        private float elapsed,start,factor=1;
        public float PressedScale {get;set;}=.93f;
        public float OvershootScale {get;set;}=1.03f;
        public void PlayClick(){if(!CanAct)return;pressed=false;factor=PressedScale;Begin();}
        private void Awake(){button=GetComponent<Button>();baseline=transform.localScale;}
        private bool CanAct=>button!=null&&button.IsActive()&&button.IsInteractable();
        public void OnPointerDown(PointerEventData e)
        {
            if(e.button!=PointerEventData.InputButton.Left||!CanAct||pressed)return;
            pointer=e.pointerId;pressed=true;Begin();
        }
        public void OnPointerUp(PointerEventData e){if(pressed&&e.pointerId==pointer){pressed=false;Begin();}}
        public void OnPointerExit(PointerEventData e){OnPointerUp(e);}
        public void OnSubmit(BaseEventData e){if(!CanAct)return;pressed=false;factor=PressedScale;Begin();}
        private void Begin(){start=factor;elapsed=0;animating=true;}
        private void LateUpdate()
        {
            if(!CanAct){Restore();return;}
            if(!animating)return;
            if(!applied||(transform.localScale-lastApplied).sqrMagnitude>.00000001f)baseline=transform.localScale;
            elapsed+=Time.unscaledDeltaTime;
            if(pressed){factor=Mathf.Lerp(start,PressedScale,Smooth(elapsed/.06f));if(elapsed>=.06f)animating=false;}
            else
            {
                factor=elapsed<.08f?Mathf.Lerp(start,OvershootScale,Smooth(elapsed/.08f)):Mathf.Lerp(OvershootScale,1f,Smooth((elapsed-.08f)/.08f));
                if(elapsed>=.16f){factor=1;animating=false;}
            }
            lastApplied=baseline*factor;transform.localScale=lastApplied;applied=true;
        }
        private static float Smooth(float t){t=Mathf.Clamp01(t);return t*t*(3-2*t);}
        private void Restore()
        {
            if(applied&&(transform.localScale-lastApplied).sqrMagnitude<.00000001f)transform.localScale=baseline;
            applied=pressed=animating=false;factor=1;
        }
        private void OnDisable(){Restore();}
    }
    public static class UiMotion
    {
        public static void BindButton(Button button)
        {
            if(button==null||button.name=="DimBackground"||button.name=="Backdrop")return;
            UiButtonSound.Bind(button);
            if(button.GetComponent<UiButtonPress>()!=null)return;
            button.gameObject.AddComponent<UiButtonPress>();
        }
        public static void BindButtons(Transform root,Transform excludedRoot=null)
        {
            foreach(var b in root.GetComponentsInChildren<Button>(true))
                if(excludedRoot==null||!b.transform.IsChildOf(excludedRoot))BindButton(b);
        }
        public static void FinishClosures(Transform root){foreach(var m in root.GetComponentsInChildren<UiPopupMotion>(true))m.FinishClose();}
    }
}
