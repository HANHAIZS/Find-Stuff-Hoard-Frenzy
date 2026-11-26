using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class MapRibbonTitleOutline : RoundedTextOutline
    {
        protected override float StrokeRadius => 4.5f;
        protected override Color32 StrokeColor => new Color32(178, 75, 4, 255);
    }
}
