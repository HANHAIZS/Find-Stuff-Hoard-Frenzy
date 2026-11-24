using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CoinRewardBurstGraphic:MaskableGraphic
    {
        private float progress;
        public void SetProgress(float value){progress=Mathf.Clamp01(value);SetVerticesDirty();}
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var fade=(1-progress)*(1-progress);var radius=20+18*(1-Mathf.Pow(1-progress,3));
            for(var i=0;i<7;i++)
            {
                var angle=i*Mathf.PI*2/7+.3f+progress*.4f;
                var center=rectTransform.rect.center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
                var tint=i%2==0?Color.white:new Color(1f,.87f,.25f);tint.a=fade*.95f;
                AddStar(mesh,center,Mathf.Lerp(10+i%3,2,progress),tint,angle*.3f);
            }
        }
        private static void AddStar(VertexHelper mesh,Vector2 center,float size,Color tint,float rotation)
        {
            var start=mesh.currentVertCount;mesh.AddVert(center,tint,Vector2.zero);
            for(var i=0;i<8;i++)
            {
                var angle=i*Mathf.PI/4+rotation;var radius=i%2==0?size:size*.23f;
                mesh.AddVert(center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,tint,Vector2.zero);
            }
            for(var i=0;i<8;i++)mesh.AddTriangle(start,start+1+i,start+1+(i+1)%8);
        }
    }
}
