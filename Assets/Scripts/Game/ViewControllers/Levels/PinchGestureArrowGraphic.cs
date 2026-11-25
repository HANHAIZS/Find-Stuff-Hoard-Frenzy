using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PinchGestureArrowGraphic : MaskableGraphic
    {
        private Vector2 Point(float t)
        {
            var rect = rectTransform.rect; var a = new Vector2(-.25f, -.43f); var b = new Vector2(-.58f, .13f); var c = new Vector2(.28f, .43f);
            return rect.center + Vector2.Scale(rect.size, (1 - t) * (1 - t) * a + 2 * (1 - t) * t * b + t * t * c);
        }
        private Vector2 Normal(float t)
        {
            var direction = Point(Mathf.Min(1, t + .001f)) - Point(Mathf.Max(0, t - .001f));
            return new Vector2(-direction.y, direction.x).normalized;
        }
        private void Stroke(VertexHelper mesh, float width, bool white)
        {
            const int steps = 20; var start = mesh.currentVertCount;
            for (var i = 0; i <= steps; i++)
            {
                var t = i * .81f / steps; var point = Point(t); var normal = Normal(t) * width * .5f;
                var tint = white ? Color.white : Color.Lerp(new Color(.04f, .5f, 1), new Color(.15f, .80f, 1), i / (float)steps);
                tint.a = color.a;
                mesh.AddVert(point - normal, tint, Vector2.zero); mesh.AddVert(point + normal, tint, Vector2.zero);
                if (i == 0) continue;
                var index = start + (i - 1) * 2;
                mesh.AddTriangle(index, index + 1, index + 3); mesh.AddTriangle(index, index + 3, index + 2);
            }
            var cap = mesh.currentVertCount; var capColor = white ? Color.white : new Color(.04f, .5f, 1); capColor.a = color.a;
            mesh.AddVert(Point(0), capColor, Vector2.zero);
            for (var i = 0; i <= 16; i++)
            {
                var angle = i * Mathf.PI * 2 / 16;
                mesh.AddVert(Point(0) + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * width * .5f, capColor, Vector2.zero);
                if (i > 0) mesh.AddTriangle(cap, cap + i, cap + i + 1);
            }
        }
        private void Head(VertexHelper mesh, float width, float length, bool white)
        {
            var end = Point(1); var direction = (end - Point(.9f)).normalized;
            if (!white) end -= direction * 3;
            var normal = new Vector2(-direction.y, direction.x) * width * .5f;
            var tint = white ? Color.white : new Color(.15f, .80f, 1); tint.a = color.a;
            var start = mesh.currentVertCount;
            mesh.AddVert(end, tint, Vector2.zero); mesh.AddVert(end - direction * length - normal, tint, Vector2.zero);
            mesh.AddVert(end - direction * length + normal, tint, Vector2.zero); mesh.AddTriangle(start, start + 1, start + 2);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); Stroke(mesh, 13, true); Head(mesh, 30, 23, true);
            Stroke(mesh, 7, false); Head(mesh, 19, 17, false);
        }
    }
}
