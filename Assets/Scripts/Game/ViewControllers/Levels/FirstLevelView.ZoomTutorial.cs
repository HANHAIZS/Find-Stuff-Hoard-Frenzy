using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private RectTransform zoomTutorialRoot, zoomIndexArrow, zoomThumbArrow;
        private PinchGestureHandGraphic zoomTutorialHand;
        private CanvasGroup zoomTutorialGroup;
        private bool zoomTutorialRunning;
        private float zoomTutorialElapsed, zoomTutorialBaseline;
        private void BeginSecondLevelTutorial()
        {
            EndSecondLevelTutorial();
            if (levelNumber != 2) return;
            if (zoomTutorialRoot == null)
            {
                var sprite = Resources.Load<Sprite>("Sprites/UI/Tutorial/ZoomHand");
                if (sprite == null) { Debug.LogWarning("Missing zoom tutorial hand: Sprites/UI/Tutorial/ZoomHand", this); return; }
                zoomTutorialRoot = Rect("Zoom Tutorial", hud.parent.Find("Guides"), Vector2.zero, new Vector2(230, 240));
                zoomTutorialGroup = zoomTutorialRoot.gameObject.AddComponent<CanvasGroup>();
                zoomTutorialGroup.blocksRaycasts = zoomTutorialGroup.interactable = false;
                zoomTutorialHand = Rect("Hand", zoomTutorialRoot, new Vector2(14, -5), new Vector2(190, 190f * sprite.rect.height / sprite.rect.width)).gameObject.AddComponent<PinchGestureHandGraphic>();
                zoomTutorialHand.SetSprite(sprite); zoomTutorialHand.raycastTarget = false;
                var upper = Rect("Index Direction", zoomTutorialRoot, Vector2.zero, new Vector2(54, 88)).gameObject.AddComponent<PinchGestureArrowGraphic>();
                var lower = Rect("Thumb Direction", zoomTutorialRoot, Vector2.zero, new Vector2(54, 88)).gameObject.AddComponent<PinchGestureArrowGraphic>();
                upper.raycastTarget = lower.raycastTarget = false; zoomIndexArrow = upper.rectTransform; zoomThumbArrow = lower.rectTransform;
                zoomThumbArrow.localScale = new Vector3(-1, 1, 1); zoomThumbArrow.localRotation = Quaternion.Euler(0, 0, 180);
            }
            zoomTutorialRoot.gameObject.SetActive(false); zoomTutorialElapsed = 0;
            zoomTutorialBaseline = portraitScale.ZoomFactor; zoomTutorialRunning = true;
        }
        private void EndSecondLevelTutorial()
        { zoomTutorialRunning = false; HideSecondLevelTutorial(); }
        private void HideSecondLevelTutorial()
        { if (zoomTutorialRoot != null) zoomTutorialRoot.gameObject.SetActive(false); }
        private void TickSecondLevelTutorial()
        {
            if (!zoomTutorialRunning) return;
            if (model.Status != LevelStatus.Playing) { EndSecondLevelTutorial(); return; }
            // Observe real view scale, not touch-down or a request clamped at the zoom limit.
            if (Mathf.Abs(portraitScale.ZoomFactor - zoomTutorialBaseline) >= .005f) { EndSecondLevelTutorial(); return; }
            if (!IsReady || !isActiveAndEnabled || busy || GameplayModalOpen || applicationPaused || (!Application.isEditor && !applicationFocused))
            { HideSecondLevelTutorial(); return; }
            var bottom = hud.InverseTransformPoint(storageTray.TransformPoint(new Vector2(storageTray.rect.center.x, storageTray.rect.yMax))).y;
            var top = OrderHudInputBottom(); var center = hud.TransformPoint(new Vector2(0, (top + bottom) * .5f));
            zoomTutorialRoot.position = center;
            var fit = Mathf.Min(1f, Mathf.Max(.1f, (top - bottom) / 280f)); zoomTutorialRoot.localScale = Vector3.one * fit;
            zoomTutorialElapsed += Time.unscaledDeltaTime;
            var phase = Mathf.Repeat(zoomTutorialElapsed, 1.5f);
            var spread = phase < .5f ? Mathf.SmoothStep(0, 1, phase / .5f) : phase < .65f ? 1f : Mathf.SmoothStep(1, 0, (phase - .65f) / .5f);
            zoomTutorialHand.Spread = spread;
            zoomIndexArrow.anchoredPosition = new Vector2(-55, 66) + new Vector2(6, 8) * spread;
            zoomThumbArrow.anchoredPosition = new Vector2(-83, 0) + new Vector2(-1, -8) * spread;
            zoomTutorialGroup.alpha = phase < 1.15f ? 1 : phase < 1.35f ? Mathf.Lerp(1, 0, (phase - 1.15f) / .2f) : Mathf.Lerp(0, 1, (phase - 1.35f) / .15f);
            zoomTutorialRoot.gameObject.SetActive(true);
        }
    }
}
