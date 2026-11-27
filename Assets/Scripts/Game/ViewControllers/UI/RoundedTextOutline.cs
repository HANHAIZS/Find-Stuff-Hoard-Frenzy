using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Text))]
    public abstract class RoundedTextOutline : BaseMeshEffect
    {
        private const int Samples = 24;
        protected abstract float StrokeRadius { get; }
        protected abstract Color32 StrokeColor { get; }
        protected virtual Vector2 StrokeOffset => Vector2.zero;
        private static readonly Vector2[] Offsets = BuildOffsets();
        private readonly List<UIVertex> original = new List<UIVertex>(32);
        private readonly List<UIVertex> outlined = new List<UIVertex>(800);

        private static Vector2[] BuildOffsets()
        {
            var offsets = new Vector2[Samples];
            for (var i = 0; i < Samples; i++)
            {
                var angle = i * (2f * Mathf.PI / Samples);
                offsets[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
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
            var edgeColor = StrokeColor;
            var radius = StrokeRadius;
            foreach (var direction in Offsets)
            {
                var offset = direction * radius + StrokeOffset;
                for (var i = 0; i < original.Count; i++)
                {
                    var vertex = original[i];
                    vertex.position += new Vector3(offset.x, offset.y, 0);
                    var color = edgeColor;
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
