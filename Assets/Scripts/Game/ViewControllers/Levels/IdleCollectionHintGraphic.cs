using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // One reusable, texture-free halo; source art and hit geometry are untouched.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class IdleCollectionHintGraphic:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();AddBand(mesh,.82f,.98f,0,.9f);AddBand(mesh,.98f,1.1f,.9f,0);
        }
        private void AddBand(VertexHelper mesh,float inner,float outer,float innerAlpha,float outerAlpha)
        {
            const int segments=48;var rect=rectTransform.rect;var radius=rect.size*.5f;
            var a=color;a.a*=innerAlpha;var b=color;b.a*=outerAlpha;
            for(var i=0;i<segments;i++)
            {
                var angle0=i*Mathf.PI*2/segments;var angle1=(i+1)*Mathf.PI*2/segments;
                var p0=new Vector2(Mathf.Cos(angle0)*radius.x,Mathf.Sin(angle0)*radius.y);
                var p1=new Vector2(Mathf.Cos(angle1)*radius.x,Mathf.Sin(angle1)*radius.y);var start=mesh.currentVertCount;
                mesh.AddVert(rect.center+p0*inner,a,Vector2.zero);mesh.AddVert(rect.center+p0*outer,b,Vector2.zero);
                mesh.AddVert(rect.center+p1*outer,b,Vector2.zero);mesh.AddVert(rect.center+p1*inner,a,Vector2.zero);
                mesh.AddTriangle(start,start+1,start+2);mesh.AddTriangle(start,start+2,start+3);
            }
        }
    }
}
