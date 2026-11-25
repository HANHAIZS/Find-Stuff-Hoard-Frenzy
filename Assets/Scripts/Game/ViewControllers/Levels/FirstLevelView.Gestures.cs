using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private readonly LevelPinchGesture viewportPinch=new LevelPinchGesture();
        private readonly List<ViewportContact> viewportContacts=new List<ViewportContact>(10);
        private readonly List<RaycastResult> viewportHits=new List<RaycastResult>(16);
        private Func<Vector2,bool> viewportCanBegin;
        private PointerEventData viewportProbe;
        private EventSystem viewportEventSystem;
        private bool viewportHudBlocked,pinchInProgress,rawTouchSession;
        private float pinchStartZoom;
        private int lastTouchSampleFrame=-1,panClickSuppressedFrame=-1;
        private bool dragExceededThreshold;
        private Vector2 dragScreenOrigin;
        private bool ViewportPointerBlocked=>viewportHudBlocked||Input.touchCount>1;
        private bool ViewportCanInteract=>IsReady&&isActiveAndEnabled&&model!=null&&model.Status==LevelStatus.Playing&&
            !busy&&!FirstLevelTutorialActive&&!GameplayModalOpen&&!applicationPaused&&(Application.isEditor||applicationFocused);
        private void InitializeViewportInput(){viewportCanBegin=CanBeginViewportContact;portraitScale.SetZoomEligibility(()=>ViewportCanInteract);}
        private bool CanBeginViewportContact(Vector2 point)
        {
            if(!ViewportCanInteract||!CanUseBoard(point,null)||EventSystem.current==null)return false;
            if(viewportProbe==null||viewportEventSystem!=EventSystem.current)
            {viewportEventSystem=EventSystem.current;viewportProbe=new PointerEventData(viewportEventSystem);}
            viewportProbe.position=point;viewportHits.Clear();viewportEventSystem.RaycastAll(viewportProbe,viewportHits);
            return viewportHits.Count>0&&ExecuteEvents.GetEventHandler<IPointerClickHandler>(viewportHits[0].gameObject)==gameObject;
        }
        private void TickViewportInput()
        {
            if(!ViewportCanInteract&&(pinchInProgress||dragPointer.HasValue||portraitScale.IsZooming||viewportPinch.HasBoardContact))CancelViewportInput();
            if(Input.touchCount==0&&!rawTouchSession)return;
            if(lastTouchSampleFrame==Time.frameCount)return;lastTouchSampleFrame=Time.frameCount;
            viewportContacts.Clear();
            for(var i=0;i<Input.touchCount;i++){var touch=Input.GetTouch(i);viewportContacts.Add(new ViewportContact(touch.fingerId,touch.position,touch.phase));}
            ProcessViewportContacts(viewportContacts);rawTouchSession=Input.touchCount>0||viewportHudBlocked;
        }
        private void ProcessViewportContacts(IReadOnlyList<ViewportContact> contacts)
        {
            if(!ViewportCanInteract){if(pinchInProgress||dragPointer.HasValue||viewportPinch.HasBoardContact)viewportPinch.Cancel();portraitScale.FreezeZoom();}
            var frame=viewportPinch.Step(contacts,viewportCanBegin);
            if(frame.BlockHud){dragPointer=null;dragExceededThreshold=false;SuspendIdleHint();}
            if(frame.Began)
            {pinchInProgress=true;pinchStartZoom=portraitScale.ZoomFactor;portraitScale.BeginZoom(frame.Focus);}
            if(frame.Zoom)portraitScale.SetZoomTarget(pinchStartZoom*frame.Ratio);
            else if(pinchInProgress){pinchInProgress=false;portraitScale.EndZoom();}
            if(viewportHudBlocked!=frame.BlockHud){viewportHudBlocked=frame.BlockHud;RefreshLevelInput();}
        }
        public void OnPointerDown(PointerEventData eventData)
        {
            if(eventData.pointerId<0){panClickSuppressedFrame=-1;return;}
            // Sampling here shields a HUD second finger even when EventSystem runs before Update.
            if(Input.touchCount>1)TickViewportInput();
        }
        public void OnInitializePotentialDrag(PointerEventData eventData)
        {if(CanBeginViewportContact(eventData.pressPosition))eventData.useDragThreshold=false;}
        public void OnScroll(PointerEventData eventData)
        {
#if UNITY_EDITOR
            if(!ViewportCanInteract||ViewportPointerBlocked||!CanBeginViewportContact(eventData.position))return;
            SuspendIdleHint();var target=portraitScale.ZoomTarget*Mathf.Exp(Mathf.Clamp(eventData.scrollDelta.y,-20,20)*.12f);
            portraitScale.ZoomAt(eventData.position,target,eventData.pressEventCamera);
#endif
        }
        private void CancelViewportInput()
        {
            var hold=viewportHudBlocked||pinchInProgress||viewportPinch.HasBoardContact||Input.touchCount>0;
            if(hold)viewportPinch.Cancel();else viewportPinch.Reset();
            viewportContacts.Clear();pinchInProgress=false;viewportHudBlocked=rawTouchSession=hold;
            dragPointer=null;dragExceededThreshold=false;panClickSuppressedFrame=-1;
            if(portraitScale!=null)portraitScale.FreezeZoom();
            RefreshLevelInput();
        }
    }
}
