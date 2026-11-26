using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public sealed class ShopTitleOutline : BaseMeshEffect
    {
        private const int Samples = 24;
        private const float Radius = 6f;
        private static readonly Color32 EdgeColor = new Color32(4, 29, 109, 255);
        private static readonly Vector2[] Offsets = BuildOffsets();
        private readonly List<UIVertex> original = new List<UIVertex>(32);
        private readonly List<UIVertex> outlined = new List<UIVertex>(800);

        private static Vector2[] BuildOffsets()
        {
            var offsets = new Vector2[Samples];
            for (var i = 0; i < Samples; i++)
            {
                var angle = i * (2f * Mathf.PI / Samples);
                offsets[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Radius;
            }
            return offsets;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount == 0) return;
            original.Clear();
            outlined.Clear();
            mesh.GetUIVertexStream(original);
            var required = original.Count * (Samples + 1);
            if (outlined.Capacity < required) outlined.Capacity = required;
            // A circular stroke avoids the four-corner steps and offset double edge.
            foreach (var offset in Offsets)
            {
                for (var i = 0; i < original.Count; i++)
                {
                    var vertex = original[i];
                    vertex.position += new Vector3(offset.x, offset.y, 0);
                    var color = EdgeColor;
                    color.a = vertex.color.a;
                    vertex.color = color;
                    outlined.Add(vertex);
                }
            }
            // Keep the white glyphs on top, at their authored positions.
            outlined.AddRange(original);
            mesh.Clear();
            mesh.AddUIVertexTriangleStream(outlined);
        }
    }
}
