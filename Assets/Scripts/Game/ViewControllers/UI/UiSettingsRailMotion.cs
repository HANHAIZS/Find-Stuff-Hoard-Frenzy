using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    [DefaultExecutionOrder(10002)]
    public sealed class UiSettingsRailMotion : ClutterHuntController
    {
        public const float ItemSeconds=.52f, OpenStagger=.065f;
        public const float CloseItemSeconds=.34f, CloseStagger=.045f;
        public const float MaskSeconds=.26f, GearSeconds=.45f;
        private const float StartScale=.72f, OffsetY=26f;
        private RectTransform[] rows;
        private Vector2[] positions,fromPositions;
        private Vector3[] scales,fromScales;
        private CanvasGroup[] groups;
        private float[] fromAlpha;
        private bool[] settled;
        private UiPopupMotion motion;
        private RectTransform gear;
        private UiButtonPress gearPress;
        private bool gearPressEnabled,running,closing;
        private Vector3 gearScale,fromGearScale;
        private Quaternion gearRotation,fromGearRotation;

        // Buttons are ordered bottom to top, matching the existing level HUD.
        public void Initialize(UiPopupMotion popup,Button[] buttons,RectTransform gearTransform=null)
        {
            motion=popup;
            motion.OpenDuration=ItemSeconds+Mathf.Max(0,buttons.Length-1)*OpenStagger;
            motion.CloseDuration=Mathf.Max(GearSeconds,CloseItemSeconds+Mathf.Max(0,buttons.Length-1)*CloseStagger);
            motion.FadeDuration=MaskSeconds;
            rows=new RectTransform[buttons.Length];positions=new Vector2[rows.Length];scales=new Vector3[rows.Length];
            fromPositions=new Vector2[rows.Length];fromScales=new Vector3[rows.Length];fromAlpha=new float[rows.Length];
            groups=new CanvasGroup[rows.Length];settled=new bool[rows.Length];
            for(var i=0;i<rows.Length;i++)
            {
                rows[i]=(RectTransform)buttons[i].transform;positions[i]=rows[i].anchoredPosition;scales[i]=rows[i].localScale;
                groups[i]=rows[i].GetComponent<CanvasGroup>();
                if(groups[i]==null)groups[i]=rows[i].gameObject.AddComponent<CanvasGroup>();
            }
            gear=gearTransform;
            if(gear!=null)
            {
                gearScale=gear.localScale;gearRotation=gear.localRotation;
                gearPress=gear.GetComponent<UiButtonPress>();gearPressEnabled=gearPress!=null&&gearPress.enabled;
            }
        }
        public void Open()
        {
            running=true;closing=false;
            if(gearPress!=null)gearPress.enabled=false;
            for(var i=0;i<rows.Length;i++)
            {
                settled[i]=false;groups[i].interactable=false;groups[i].alpha=0;
                rows[i].anchoredPosition=positions[i]+Vector2.up*OffsetY;rows[i].localScale=scales[i]*StartScale;
            }
            if(gear!=null){gear.localScale=gearScale;gear.localRotation=gearRotation;}
        }
        public void Close()
        {
            closing=true;running=true;
            if(gearPress!=null)gearPress.enabled=false;
            for(var i=0;i<rows.Length;i++)
            {
                groups[i].interactable=false;
                fromPositions[i]=rows[i].anchoredPosition;fromScales[i]=rows[i].localScale;fromAlpha[i]=groups[i].alpha;
            }
            if(gear!=null){fromGearScale=gear.localScale;fromGearRotation=gear.localRotation;}
        }
        private void LateUpdate()
        {
            if(!running||motion==null)return;
            var allDone=motion.ElapsedSeconds>=GearSeconds;
            for(var i=0;i<rows.Length;i++)
            {
                if(!closing&&settled[i])continue;
                var delay=(closing?rows.Length-1-i:i)*(closing?CloseStagger:OpenStagger);
                var t=motion.Progress>=1?1:Mathf.Clamp01((motion.ElapsedSeconds-delay)/(closing?CloseItemSeconds:ItemSeconds));
                var eased=SettingsRailEasing.Evaluate(t);allDone&=t>=1;
                if(closing)
                {
                    rows[i].anchoredPosition=Vector2.LerpUnclamped(fromPositions[i],positions[i]+Vector2.up*OffsetY,eased);
                    rows[i].localScale=Vector3.LerpUnclamped(fromScales[i],scales[i]*StartScale,eased);
                    groups[i].alpha=fromAlpha[i]*(1-Mathf.Clamp01(eased*2));
                }
                else
                {
                    rows[i].anchoredPosition=positions[i]+Vector2.up*((1-eased)*OffsetY);
                    rows[i].localScale=scales[i]*Mathf.LerpUnclamped(StartScale,1,eased);groups[i].alpha=Mathf.Clamp01(eased*2);
                    if(t>=1){groups[i].interactable=true;settled[i]=true;}
                }
            }
            if(gear!=null)
            {
                var eased=SettingsRailEasing.Evaluate(motion.ElapsedSeconds/GearSeconds);
                gear.localScale=Vector3.LerpUnclamped(closing?fromGearScale:gearScale,closing?gearScale:gearScale*.9f,eased);
                gear.localRotation=Quaternion.SlerpUnclamped(closing?fromGearRotation:gearRotation,
                    closing?gearRotation:gearRotation*Quaternion.Euler(0,0,-90),eased);
            }
            if(allDone){running=false;if(gearPress!=null)gearPress.enabled=gearPressEnabled;}
        }
        private void OnDisable()
        {
            running=false;if(rows==null)return;
            for(var i=0;i<rows.Length;i++)if(rows[i]!=null)
            {
                rows[i].anchoredPosition=positions[i];rows[i].localScale=scales[i];groups[i].alpha=1;groups[i].interactable=true;
            }
            if(gear!=null){gear.localScale=gearScale;gear.localRotation=gearRotation;}
            if(gearPress!=null)gearPress.enabled=gearPressEnabled;
        }
    }
}
