using System;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // A circular item window and rounded basket window; only the item passes input through.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialSpotlightGraphic : MaskableGraphic
    {
        private Rect itemWindow, basketWindow;
        private readonly float[] rows = new float[100];
        public void SetWindows(Rect item, Rect basket)
        {
            if (itemWindow == item && basketWindow == basket) return;
            itemWindow = item; basketWindow = basket; SetVerticesDirty();
        }
        public override bool Raycast(Vector2 screen, Camera camera)
        {
            if (!base.Raycast(screen, camera)) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screen, camera, out var local) ||
                itemWindow.width <= 0 || itemWindow.height <= 0) return true;
            var delta = local - itemWindow.center;
            delta = new Vector2(delta.x * 2 / itemWindow.width, delta.y * 2 / itemWindow.height);
            return delta.sqrMagnitude > 1;
        }
        private static void Span(Rect window, bool ellipse, float y, out float left, out float right)
        {
            var rx = ellipse ? window.width * .5f : Mathf.Min(16, window.width * .5f, window.height * .5f);
            var ry = ellipse ? window.height * .5f : rx;
            var dy = ellipse ? y - window.center.y : y - Mathf.Clamp(y, window.yMin + ry, window.yMax - ry);
            var edge = rx * Mathf.Sqrt(Mathf.Max(0, 1 - dy * dy / (ry * ry)));
            left = window.xMin + rx - edge; right = window.xMax - rx + edge;
        }
        private void Strip(VertexHelper mesh, float y0, float y1, float left0, float left1, float right0, float right1)
        {
            var bounds = rectTransform.rect;
            left0 = Mathf.Clamp(left0, bounds.xMin, bounds.xMax); left1 = Mathf.Clamp(left1, bounds.xMin, bounds.xMax);
            right0 = Mathf.Clamp(right0, bounds.xMin, bounds.xMax); right1 = Mathf.Clamp(right1, bounds.xMin, bounds.xMax);
            if (right0 <= left0 && right1 <= left1) return;
            var start = mesh.currentVertCount;
            mesh.AddVert(new Vector2(left0, y0), color, Vector2.zero); mesh.AddVert(new Vector2(left1, y1), color, Vector2.zero);
            mesh.AddVert(new Vector2(right1, y1), color, Vector2.zero); mesh.AddVert(new Vector2(right0, y0), color, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2); mesh.AddTriangle(start, start + 2, start + 3);
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear(); var bounds = rectTransform.rect; var count = 0;
            rows[count++] = bounds.yMin; rows[count++] = bounds.yMax;
            for (var window = 0; window < 2; window++)
            {
                var rect = window == 0 ? itemWindow : basketWindow;
                if (rect.width <= 0 || rect.height <= 0) continue;
                for (var step = 0; step <= 48; step++) rows[count++] = Mathf.Clamp(Mathf.Lerp(rect.yMin, rect.yMax, step / 48f), bounds.yMin, bounds.yMax);
            }
            Array.Sort(rows, 0, count);
            for (var row = 0; row < count - 1; row++)
            {
                var y0 = rows[row]; var y1 = rows[row + 1]; if (y1 <= y0) continue;
                var mid = (y0 + y1) * .5f;
                var item = itemWindow.width > 0 && mid > itemWindow.yMin && mid < itemWindow.yMax;
                var basket = basketWindow.width > 0 && mid > basketWindow.yMin && mid < basketWindow.yMax;
                if (!item && !basket) { Strip(mesh, y0, y1, bounds.xMin, bounds.xMin, bounds.xMax, bounds.xMax); continue; }
                var first = item ? itemWindow : basketWindow; var circle = item;
                Span(first, circle, y0, out var l0, out var r0); Span(first, circle, y1, out var l1, out var r1);
                if (item && basket)
                {
                    Span(basketWindow, false, y0, out var bl0, out var br0); Span(basketWindow, false, y1, out var bl1, out var br1);
                    if (bl0 + bl1 < l0 + l1)
                    { var swap=l0;l0=bl0;bl0=swap;swap=l1;l1=bl1;bl1=swap;swap=r0;r0=br0;br0=swap;swap=r1;r1=br1;br1=swap; }
                    Strip(mesh, y0, y1, bounds.xMin, bounds.xMin, l0, l1);
                    Strip(mesh, y0, y1, r0, r1, bl0, bl1);
                    Strip(mesh, y0, y1, Mathf.Max(r0, br0), Mathf.Max(r1, br1), bounds.xMax, bounds.xMax);
                }
                else
                {
                    Strip(mesh, y0, y1, bounds.xMin, bounds.xMin, l0, l1);
                    Strip(mesh, y0, y1, r0, r1, bounds.xMax, bounds.xMax);
                }
            }
        }
    }
}
