using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class PurchasePriceOutline : RoundedTextOutline
    {
        private Text label;
        private float FontSize => (label != null ? label : (label = GetComponent<Text>())).fontSize;
        protected override float StrokeRadius => FontSize * .043f;
        protected override Color32 StrokeColor => new Color32(15,83,5,255);
        // Bias the same contour slightly; do not stack another shadow behind an outlined mesh.
        protected override Vector2 StrokeOffset => new Vector2(FontSize * .007f,-FontSize * .01f);
    }
}
