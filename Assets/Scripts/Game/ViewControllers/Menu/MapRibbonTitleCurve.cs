using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class MapRibbonTitleCurve : BaseMeshEffect
    {
        private const float EdgeDrop = 14f;

        public override void ModifyMesh(VertexHelper mesh)
        {
            var count = mesh.currentVertCount;
            if (!IsActive() || count < 4 || count % 4 != 0)
                return;

            var vertex = default(UIVertex);
            var left = float.PositiveInfinity;
            var right = float.NegativeInfinity;
            for (var i = 0; i < count; i++)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                left = Mathf.Min(left, vertex.position.x);
                right = Mathf.Max(right, vertex.position.x);
            }

            var halfWidth = (right - left) * 0.5f;
            if (halfWidth < 1f)
                return;

            var center = (left + right) * 0.5f;
            for (var i = 0; i < count; i += 4)
            {
                mesh.PopulateUIVertex(ref vertex, i);
                Vector2 glyphCenter = vertex.position;
                mesh.PopulateUIVertex(ref vertex, i + 2);
                glyphCenter = (glyphCenter + (Vector2)vertex.position) * 0.5f;

                var x = (glyphCenter.x - center) / halfWidth;
                var drop = EdgeDrop * x * x;
                var tangent = Mathf.Atan(-2f * EdgeDrop * x / halfWidth);
                var sin = Mathf.Sin(tangent);
                var cos = Mathf.Cos(tangent);

                for (var j = i; j < i + 4; j++)
                {
                    mesh.PopulateUIVertex(ref vertex, j);
                    var position = vertex.position;
                    var dx = position.x - glyphCenter.x;
                    var dy = position.y - glyphCenter.y;
                    position.x = glyphCenter.x - center + dx * cos - dy * sin;
                    position.y = glyphCenter.y - drop + dx * sin + dy * cos;
                    vertex.position = position;
                    mesh.SetUIVertex(vertex, j);
                }
            }
        }
    }
}
