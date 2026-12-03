using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace ClutterHunt
{
    /// <summary>Original frost art with a feathered edge-in reveal and spatial ice tint.</summary>
    internal sealed class FreezeFrostGraphic : Image
    {
        private float reveal;
        public float Reveal
        {
            get => reveal;
            set { var next=Mathf.Clamp01(value);if(Mathf.Approximately(reveal,next))return;reveal=next;SetVerticesDirty(); }
        }
        protected override void OnPopulateMesh(VertexHelper helper)
        {
            helper.Clear();
            var rect=GetPixelAdjustedRect();var side=Mathf.Min(rect.width,rect.height);
            if(side<=0)return;
            var uv=sprite!=null?DataUtility.GetOuterUV(sprite):new Vector4(0,0,1,1);
            var columns=Mathf.Clamp(Mathf.CeilToInt(rect.width/side*48),2,64);
            var rows=Mathf.Clamp(Mathf.CeilToInt(rect.height/side*48),2,144);
            var front=Mathf.Lerp(-.03f,.27f,Mathf.SmoothStep(0,1,reveal));
            var white=new Color(1,.98f,.95f,1);var blue=new Color(.57f,.84f,1,1);
            for(var y=0;y<=rows;y++)for(var x=0;x<=columns;x++)
            {
                var u=(float)x/columns;var v=(float)y/rows;
                var distance=Mathf.Min(Mathf.Min(u*rect.width,(1-u)*rect.width),Mathf.Min(v*rect.height,(1-v)*rect.height))/side;
                var tint=Color.Lerp(white,blue,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.015f,.09f,distance)));
                var edgeFade=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.055f,.23f,distance));
                var growth=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(front-.025f,front+.025f,distance));
                tint*=color;tint.a*=edgeFade*growth;
                helper.AddVert(new Vector3(rect.xMin+u*rect.width,rect.yMin+v*rect.height,0),tint,
                    new Vector2(Mathf.Lerp(uv.x,uv.z,u),Mathf.Lerp(uv.y,uv.w,v)));
            }
            for(var y=0;y<rows;y++)for(var x=0;x<columns;x++)
            {
                var a=y*(columns+1)+x;var b=a+columns+1;
                helper.AddTriangle(a,b,a+1);helper.AddTriangle(a+1,b,b+1);
            }
        }
    }
}
