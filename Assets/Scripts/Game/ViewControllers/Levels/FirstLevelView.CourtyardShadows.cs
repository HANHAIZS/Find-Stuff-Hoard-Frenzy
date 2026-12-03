using UnityEngine;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private CourtyardContactShadowGraphic[] courtyardShadows;

        private void BuildCourtyardShadow(int item)
        {
            if (LevelCatalog.LegacyNumber(levelNumber) != 1) return;
            if (courtyardShadows == null) courtyardShadows = new CourtyardContactShadowGraphic[definition.placements.Length];
            var placement = definition.placements[item];
            var shape = definition.shapes[placement.shape];
            var min = Vector2.positiveInfinity;
            var max = Vector2.negativeInfinity;
            var rotation = Quaternion.Euler(0, 0, placement.angle);
            foreach (var ring in shape.rings)
            foreach (var point in ring.points)
            {
                var transformed = placement.position + (Vector2)(rotation * Vector2.Scale(point, placement.scale));
                min = Vector2.Min(min, transformed); max = Vector2.Max(max, transformed);
            }
            var graphic = new GameObject("Contact Shadow " + item, typeof(RectTransform), typeof(CourtyardContactShadowGraphic))
                .GetComponent<CourtyardContactShadowGraphic>();
            graphic.transform.SetParent(board, false);
            graphic.rectTransform.anchoredPosition = new Vector2((min.x + max.x) * .5f, min.y + 2f);
            graphic.rectTransform.sizeDelta = new Vector2((max.x - min.x) * .92f, Mathf.Clamp((max.y - min.y) * .22f, 10f, 25f));
            graphic.color = new Color(0.16f, 0.08f, 0.035f, .22f);
            graphic.raycastTarget = false;
            courtyardShadows[item] = graphic;
        }

        private void SetCourtyardShadowVisible(int item, bool visible)
        {
            if (courtyardShadows != null && courtyardShadows[item] != null)
                courtyardShadows[item].gameObject.SetActive(visible);
        }
    }
}
