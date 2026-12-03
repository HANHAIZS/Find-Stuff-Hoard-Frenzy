using UnityEngine;
namespace ClutterHunt
{
    internal sealed partial class PortraitScale
    {
        private bool fitArtwork;
        private float artworkBackgroundScale=1f;
        private float artworkItemBottom,artworkItemTop;
        internal void ConfigureArtwork(LevelDefinition definition)
        {
            fitArtwork=definition.fitArtwork;
            artworkBackgroundScale=definition.backgroundScale>0?definition.backgroundScale:1f;
        }
        internal void SetArtworkVerticalBounds(float bottom,float top)
        {artworkItemBottom=bottom;artworkItemTop=top;}
        private void FitSquareArtwork(float trayTop)
        {
            var viewport=(RectTransform)room.parent;
            var safeMin=(Vector2)viewport.InverseTransformPoint(safeArea.TransformPoint(safeArea.rect.min));
            var safeMax=(Vector2)viewport.InverseTransformPoint(safeArea.TransformPoint(safeArea.rect.max));
            // Basket labels follow animated Spine bones during entry. Fit against their stable
            // authored parents, otherwise a resize during the entry animation caches a false top.
            var orderTop=safeMax.y-16f;
            foreach(var badge in orderBadges)
                if(badge!=null)
                {
                    var order=(RectTransform)badge.parent;
                    var edge=viewport.InverseTransformPoint(order.TransformPoint(new Vector2(0,order.rect.yMin-64f))).y;
                    orderTop=Mathf.Min(orderTop,edge);
                }
            var top=orderTop;
            var bottom=trayTop+24f;
            // Fill portrait vertically and explore horizontally, as with the seven legacy rooms.
            // Cap only for vertical item clearance; the full-viewport RawImage always fills the screen.
            var scale=lastViewport.height/artworkSize.y;
            if(artworkItemTop>artworkItemBottom)
                scale=Mathf.Min(scale,Mathf.Max(1f,top-bottom)/(artworkItemTop-artworkItemBottom));
            baseRoomScale=Vector2.one*scale;
            verticalShift=(top+bottom)*.5f-(artworkItemTop+artworkItemBottom)*scale*.5f;
            room.anchoredPosition=new Vector2((safeMin.x+safeMax.x)*.5f,verticalShift);
            room.localScale=new Vector3(scale*zoomFactor,scale*zoomFactor,1);
            RecalculatePanLimit();
            board.anchoredPosition=new Vector2(Mathf.Clamp(board.anchoredPosition.x,-panLimit,panLimit),board.anchoredPosition.y);
            UpdateBackground();
        }
        private void UpdateSquareArtwork(Vector2 scale)
        {
            var size=Vector2.Scale(designSize,scale);
            var center=lastViewport.center+room.anchoredPosition+Vector2.Scale(board.anchoredPosition,scale);
            // Background magnification affects UVs only, never placement transforms or collider geometry.
            background.uvRect=BackgroundUv(lastViewport,new Rect(center-size*.5f,size),artworkSize*artworkBackgroundScale,designSize);
        }
    }
}
