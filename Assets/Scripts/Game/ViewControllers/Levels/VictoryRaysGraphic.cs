using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // Animated decorative mesh; existing popup owns visibility and lifecycle.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VictoryRaysGraphic : MaskableGraphic
    {
        [SerializeField] private bool upperHalf;
        private float elapsed;
        protected override void OnEnable()
        {
            base.OnEnable();elapsed=0;raycastTarget=false;
        }
        private void Update()
        {
            if(!Application.isPlaying)return;
            elapsed+=Time.unscaledDeltaTime;SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); var radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            var tint=color;
            tint.a*=.92f+.08f*Mathf.Cos(elapsed*Mathf.PI*2f/(upperHalf?3.8f:2.9f));
            var clear=tint;clear.a=0;
            var phase=elapsed*(upperHalf?8f:-13f)*Mathf.Deg2Rad;
            for (var i = 0; i < 12; i++)
            {
                var angle=Mathf.Repeat(i*Mathf.PI/6+.12f+phase,Mathf.PI*2);var spread=.11f;
                if(upperHalf&&angle>Mathf.PI*2-spread)angle-=Mathf.PI*2;
                var lower=angle-spread;var upper=angle+spread;
                if(upperHalf)
                {
                    if(upper<=0||lower>=Mathf.PI)continue;
                    lower=Mathf.Max(0,lower);upper=Mathf.Min(Mathf.PI,upper);
                }
                var a = new Vector2(Mathf.Cos(lower), Mathf.Sin(lower)) * radius;
                var b = new Vector2(Mathf.Cos(upper), Mathf.Sin(upper)) * radius;
                var start = mesh.currentVertCount;
                mesh.AddVert(Vector3.zero, tint, Vector2.zero); mesh.AddVert(a, clear, Vector2.zero); mesh.AddVert(b, clear, Vector2.zero);
                mesh.AddTriangle(start, start + 2, start + 1);
            }
        }
    }
}
