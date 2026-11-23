using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // Native rounded, shaded UI indicator; no replacement or modification of the supplied green icons.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SettingsOffSlash : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var size=rectTransform.rect.size;
            Capsule(vh,size+new Vector2(3,3),new Vector2(0,-2),new Color32(84,0,0,180),new Color32(110,0,0,210));
            Capsule(vh,size,Vector2.zero,new Color32(156,0,5,255),new Color32(255,44,32,255));
            Capsule(vh,new Vector2(size.x-8,size.y*0.18f),new Vector2(0,size.y*0.23f),new Color32(255,150,130,35),new Color32(255,210,180,110));
        }
        private static void Capsule(VertexHelper vh,Vector2 size,Vector2 offset,Color bottom,Color top)
        {
            const int steps=16;const int count=(steps+1)*2;
            var r=size.y*0.5f;var arm=Mathf.Max(0,(size.x-size.y)*0.5f);var start=vh.currentVertCount;
            vh.AddVert(offset,Color.Lerp(bottom,top,0.5f),Vector2.zero);
            for(var i=0;i<count;i++)
            {
                var right=i<=steps;var index=right?i:i-steps-1;
                var angle=(right?-90:90)+180f*index/steps;var radians=angle*Mathf.Deg2Rad;
                var point=new Vector2((right?arm:-arm)+Mathf.Cos(radians)*r,Mathf.Sin(radians)*r);
                vh.AddVert(point+offset,Color.Lerp(bottom,top,(point.y+r)/(2*r)),Vector2.zero);
            }
            for(var i=0;i<count;i++)vh.AddTriangle(start,start+1+i,start+1+(i+1)%count);
        }
    }
}
