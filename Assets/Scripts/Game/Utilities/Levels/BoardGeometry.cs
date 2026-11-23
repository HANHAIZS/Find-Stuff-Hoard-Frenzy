using System;
using System.Collections.Generic;
using UnityEngine;

namespace ClutterHunt
{
    internal sealed class BoardGeometry
    {
        private const float GridStep = 5f;
        private const float DefaultCoveredFraction = 0.05f;
        private const int EndSample = -1;

        private readonly Vector2[][][] polygons;
        private readonly Rect[] bounds;
        private readonly int[][] coverSamples;
        private readonly int[] coveredThresholds;
        private readonly float coveredFraction;

        public BoardGeometry(LevelDefinition level)
        {
            coveredFraction = level.coverageThreshold > 0 ? level.coverageThreshold : DefaultCoveredFraction;
            var count = level.placements.Length;
            polygons = new Vector2[count][][];
            bounds = new Rect[count];
            coverSamples = new int[count][];
            coveredThresholds = new int[count];
            for (var i = 0; i < count; i++)
            {
                var placement = level.placements[i];
                var shape = level.shapes[placement.shape];
                var rotation = Quaternion.Euler(0, 0, placement.angle);
                var minimum = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
                var maximum = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
                var newRings = shape.rings != null && shape.rings.Length > 0;
                var rings = new Vector2[newRings ? shape.rings.Length : 1][];
                for (var ring = 0; ring < rings.Length; ring++)
                {
                    var points = newRings ? shape.rings[ring].points : shape.outline;
                    var polygon = new Vector2[points.Length];
                    for (var point = 0; point < points.Length; point++)
                    {
                        polygon[point] = placement.position + (Vector2)(rotation * Vector2.Scale(points[point], placement.scale));
                        minimum = Vector2.Min(minimum, polygon[point]);
                        maximum = Vector2.Max(maximum, polygon[point]);
                    }
                    rings[ring] = polygon;
                }
                polygons[i] = rings;
                bounds[i] = Rect.MinMaxRect(minimum.x, minimum.y, maximum.x, maximum.y);
            }

            for (var i = 0; i < count; i++)
                coverSamples[i] = BuildSamples(i);
        }

        public int Hit(Vector2 point, IReadOnlyList<bool> remaining)
        {
            for (var item = polygons.Length - 1; item >= 0; item--)
                if (remaining[item] && Contains(item, point))
                    return item;
            return -1;
        }

        public bool IsCovered(int item, IReadOnlyList<bool> remaining)
        {
            var covered = 0;
            var blocked = false;
            foreach (var blocker in coverSamples[item])
            {
                if (blocker != EndSample)
                {
                    blocked |= remaining[blocker];
                    continue;
                }

                if (blocked && ++covered >= coveredThresholds[item])
                    return true;
                blocked = false;
            }
            return false;
        }

        private int[] BuildSamples(int item)
        {
            var rect = bounds[item];
            var candidates = new List<int>();
            for (var above = item + 1; above < bounds.Length; above++)
                if (rect.Overlaps(bounds[above]))
                    candidates.Add(above);
            if (candidates.Count == 0)
                return Array.Empty<int>();

            var width = Mathf.Max(1, Mathf.CeilToInt(rect.width / GridStep));
            var height = Mathf.Max(1, Mathf.CeilToInt(rect.height / GridStep));
            // One entry per overlapping item at each sample, followed by a separator.
            // Empty samples contribute to the threshold and need no stored entries.
            var blockers = new List<int>();
            var sampleCount = 0;
            for (var x = 0; x < width; x++)
            for (var y = 0; y < height; y++)
            {
                var point = new Vector2(rect.xMin + (x + 0.5f) * rect.width / width,
                                        rect.yMin + (y + 0.5f) * rect.height / height);
                if (!Contains(item, point))
                    continue;

                sampleCount++;
                var start = blockers.Count;
                foreach (var above in candidates)
                    if (Contains(above, point))
                        blockers.Add(above);
                if (blockers.Count > start)
                    blockers.Add(EndSample);
            }
            coveredThresholds[item] = Mathf.CeilToInt(sampleCount * coveredFraction);
            return blockers.ToArray();
        }

        private bool Contains(int item, Vector2 point)
        {
            if (!bounds[item].Contains(point))
                return false;

            var inside = false;
            // Even-odd across the whole contour handles both holes and separate regions.
            foreach (var polygon in polygons[item])
            {
                var previous = polygon[polygon.Length - 1];
                foreach (var current in polygon)
                {
                    if ((previous.y > point.y) != (current.y > point.y) &&
                        point.x < (current.x - previous.x) * (point.y - previous.y) /
                        (current.y - previous.y) + previous.x)
                        inside = !inside;
                    previous = current;
                }
            }
            return inside;
        }
    }
}
