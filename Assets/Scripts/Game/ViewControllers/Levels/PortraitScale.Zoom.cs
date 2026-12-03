using System;
using UnityEngine;
namespace ClutterHunt
{
    internal sealed partial class PortraitScale
    {
        private Vector2 baseRoomScale;
        private float zoomFactor=1f,zoomTarget=1f;
        private Vector2 zoomScreenFocus,zoomBoardAnchor;
        private bool zoomAnchorValid,zoomAnchorHeld;
        private Camera zoomCamera;
        private Func<bool> zoomAllowed;
        internal void SetZoomEligibility(Func<bool> allowed){zoomAllowed=allowed;}
        internal float ZoomFactor=>zoomFactor;
        internal float ZoomTarget=>zoomTarget;
        internal bool IsZooming=>Mathf.Abs(zoomTarget-zoomFactor)>.0001f;
        internal void BeginZoom(Vector2 screenPoint,Camera camera=null,bool hold=true)
        {
            FreezeZoom();zoomScreenFocus=screenPoint;zoomCamera=camera;
            if(!RectTransformUtility.ScreenPointToWorldPointInRectangle(board,screenPoint,camera,out var world))return;
            zoomBoardAnchor=board.InverseTransformPoint(world);zoomAnchorValid=true;zoomAnchorHeld=hold;
        }
        internal void SetZoomTarget(float target)
        {if(!float.IsNaN(target)&&!float.IsInfinity(target))zoomTarget=Mathf.Clamp(target,1f,2f);}
        internal void ZoomAt(Vector2 screenPoint,float target,Camera camera=null)
        {BeginZoom(screenPoint,camera,false);SetZoomTarget(target);}
        internal void EndZoom(){zoomAnchorHeld=false;}
        internal void FreezeZoom(){zoomTarget=zoomFactor;zoomAnchorValid=zoomAnchorHeld=false;}
        internal void ResetViewport()
        {
            zoomFactor=zoomTarget=1f;zoomAnchorValid=zoomAnchorHeld=false;
            board.anchoredPosition=Vector2.zero;ApplyZoomPose();
        }
        private void RecalculatePanLimit()
        {
            panLimit=scrolls||Mathf.Abs(zoomFactor-1f)>.0001f
                ?HorizontalLimit(artworkSize.x*(fitArtwork?artworkBackgroundScale:1f),lastViewport.width/Mathf.Max(.0001f,baseRoomScale.x*zoomFactor)):0f;
        }
        private void ApplyZoomPose()
        {
            room.localScale=new Vector3(baseRoomScale.x*zoomFactor,baseRoomScale.y*zoomFactor,1f);
            var offset=board.anchoredPosition;
            if(zoomAnchorValid&&RectTransformUtility.ScreenPointToWorldPointInRectangle(room,zoomScreenFocus,zoomCamera,out var world))
                offset=(Vector2)room.InverseTransformPoint(world)-zoomBoardAnchor;
            RecalculatePanLimit();offset.x=Mathf.Clamp(offset.x,-panLimit,panLimit);board.anchoredPosition=offset;UpdateBackground();
        }
        private void TickZoom(float deltaTime)
        {
            if(zoomAllowed!=null&&!zoomAllowed()){FreezeZoom();return;}
            if(!zoomAnchorValid&&!IsZooming)return;
            if(zoomFactor==zoomTarget){if(!zoomAnchorHeld)zoomAnchorValid=false;return;}
            var t=1f-Mathf.Exp(-14f*Mathf.Min(.05f,Mathf.Max(0,deltaTime)));
            zoomFactor=Mathf.Lerp(zoomFactor,zoomTarget,t);
            if(Mathf.Abs(zoomFactor-zoomTarget)<.00005f)zoomFactor=zoomTarget;
            ApplyZoomPose();
            if(zoomFactor==zoomTarget&&!zoomAnchorHeld)zoomAnchorValid=false;
        }
    }
}
