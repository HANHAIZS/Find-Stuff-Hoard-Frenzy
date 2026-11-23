using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // Static decorative mesh: no texture generation, input, animation or extra Canvas.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class VictoryRaysGraphic : MaskableGraphic
    {
        [SerializeField] private bool upperHalf;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); var radius = Mathf.Min(rectTransform.rect.width, rectTransform.rect.height) * .5f;
            var clear = color; clear.a = 0;
            for (var i = 0; i < (upperHalf ? 6 : 12); i++)
            {
                var angle = i * Mathf.PI / 6 + .12f; var spread = .11f;
                var a = new Vector2(Mathf.Cos(angle - spread), Mathf.Sin(angle - spread)) * radius;
                var b = new Vector2(Mathf.Cos(angle + spread), Mathf.Sin(angle + spread)) * radius;
                var start = mesh.currentVertCount;
                mesh.AddVert(Vector3.zero, color, Vector2.zero); mesh.AddVert(a, clear, Vector2.zero); mesh.AddVert(b, clear, Vector2.zero);
                mesh.AddTriangle(start, start + 2, start + 1);
            }
        }
    }
}
