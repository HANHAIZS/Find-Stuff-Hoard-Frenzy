using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    // Small texture-free contact ellipse. Its owning item controls lifetime/visibility.
    public sealed class CourtyardContactShadowGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int segments = 32;
            var rect = rectTransform.rect;
            var vertex = UIVertex.simpleVert;
            vertex.position = rect.center; vertex.color = color; mesh.AddVert(vertex);
            vertex.color = new Color(color.r, color.g, color.b, 0);
            for (var i = 0; i < segments; i++)
            {
                var angle = i * Mathf.PI * 2f / segments;
                vertex.position = rect.center + Vector2.Scale(rect.size * .5f, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)));
                mesh.AddVert(vertex);
            }
            for (var i = 0; i < segments; i++) mesh.AddTriangle(0, i + 1, (i + 1) % segments + 1);
        }
    }
}
