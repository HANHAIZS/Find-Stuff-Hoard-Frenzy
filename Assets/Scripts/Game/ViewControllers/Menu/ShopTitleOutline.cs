using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class ShopTitleOutline : RoundedTextOutline
    {
        protected override float StrokeRadius => 6f;
        protected override Color32 StrokeColor => new Color32(4, 29, 109, 255);
    }
}
