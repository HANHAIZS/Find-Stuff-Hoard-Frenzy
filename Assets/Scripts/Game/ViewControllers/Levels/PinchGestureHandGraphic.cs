using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;
namespace ClutterHunt
{
    // Articulates only the extended thumb/index; the palm and cuff do not scale or travel.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PinchGestureHandGraphic : MaskableGraphic
    {
        private Sprite sprite;
        private Vector4 uv;
        private float spread;
        public override Texture mainTexture => sprite != null ? sprite.texture : Texture2D.whiteTexture;
        public void SetSprite(Sprite value)
        { sprite = value; if (sprite != null) uv = DataUtility.GetOuterUV(sprite); SetAllDirty(); }
        public float Spread
        {
            get => spread;
            set { var next = Mathf.Clamp01(value); if (spread == next) return; spread = next; SetVerticesDirty(); }
        }
        private static Vector2 Rotate(Vector2 point, Vector2 pivot, float sine, float cosine)
        { var d = point - pivot; return pivot + new Vector2(d.x * cosine - d.y * sine, d.x * sine + d.y * cosine); }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); if (sprite == null) return;
            const int steps = 24; var rect = rectTransform.rect;
            var indexAngle = Mathf.Lerp(12, -12, spread) * Mathf.Deg2Rad;
            var thumbAngle = Mathf.Lerp(-15, 15, spread) * Mathf.Deg2Rad;
            var indexSin = Mathf.Sin(indexAngle); var indexCos = Mathf.Cos(indexAngle);
            var thumbSin = Mathf.Sin(thumbAngle); var thumbCos = Mathf.Cos(thumbAngle);
            for (var y = 0; y <= steps; y++) for (var x = 0; x <= steps; x++)
            {
                var source = new Vector2(x / (float)steps, y / (float)steps);
                var indexWeight = Mathf.SmoothStep(0, 1, (source.y - .55f) / .22f) * Mathf.SmoothStep(0, 1, (.68f - source.x) / .18f);
                var thumbWeight = Mathf.SmoothStep(0, 1, (.48f - source.x) / .20f) * Mathf.SmoothStep(0, 1, (.65f - source.y) / .13f) * Mathf.SmoothStep(0, 1, (source.y - .30f) / .08f);
                var deformed = source + (Rotate(source, new Vector2(.56f, .51f), indexSin, indexCos) - source) * indexWeight +
                    (Rotate(source, new Vector2(.44f, .39f), thumbSin, thumbCos) - source) * thumbWeight;
                mesh.AddVert(rect.min + Vector2.Scale(rect.size, deformed), color,
                    new Vector2(Mathf.Lerp(uv.x, uv.z, source.x), Mathf.Lerp(uv.y, uv.w, source.y)));
            }
            for (var y = 0; y < steps; y++) for (var x = 0; x < steps; x++)
            {
                var start = y * (steps + 1) + x;
                mesh.AddTriangle(start, start + steps + 1, start + steps + 2);
                mesh.AddTriangle(start, start + steps + 2, start + 1);
            }
        }
    }
}
