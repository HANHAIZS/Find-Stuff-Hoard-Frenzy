using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private const int TutorialBallCategory = 236;
        private RectTransform tutorialRoot, tutorialArrow;
        private TutorialSpotlightGraphic tutorialMask;
        private IdleCollectionHintGraphic tutorialHalo;
        private Sprite tutorialArrowSprite;
        private readonly Vector3[] tutorialCorners = new Vector3[4];
        private bool tutorialRunning;
        private int tutorialTarget = -1, tutorialBasket = -1;
        private float tutorialBob;
        private bool FirstLevelTutorialActive => tutorialRunning && levelNumber == 1;

        private void BeginFirstLevelTutorial()
        {
            EndFirstLevelTutorial();
            if (levelNumber != 1) return;
            if (tutorialRoot == null)
            {
                tutorialArrowSprite = Resources.Load<Sprite>("Sprites/UI/Tutorial/DownArrow");
                if (tutorialArrowSprite == null)
                { Debug.LogWarning("Missing tutorial arrow: Sprites/UI/Tutorial/DownArrow", this); return; }
                var host = hud.parent.Find("Guides");
                tutorialRoot = Rect("First Level Tutorial", host, Vector2.zero, DesignSize);
                tutorialMask = Rect("Mask", tutorialRoot, Vector2.zero, DesignSize).gameObject.AddComponent<TutorialSpotlightGraphic>();
                tutorialMask.color = new Color(0, 0, 0, .66f); tutorialMask.raycastTarget = true;
                tutorialHalo = Rect("Target Halo", tutorialMask.transform, Vector2.zero, Vector2.one).gameObject.AddComponent<IdleCollectionHintGraphic>();
                tutorialHalo.color = new Color(1f, .87f, .22f, .9f); tutorialHalo.raycastTarget = false;
                var arrow = Picture("Arrow", tutorialMask.transform, tutorialArrowSprite, Vector2.zero, new Vector2(58, 116), Color.white);
                arrow.preserveAspect = true; tutorialArrow = arrow.rectTransform;
            }
            tutorialRoot.gameObject.SetActive(false);
            tutorialRunning = true; tutorialBob = 0; tutorialTarget = tutorialBasket = -1;
            ResetIdleHint();
        }
        private void EndFirstLevelTutorial()
        {
            tutorialRunning = false; tutorialTarget = tutorialBasket = -1;
            if (tutorialRoot != null) tutorialRoot.gameObject.SetActive(false);
        }
        private void HideFirstLevelTutorial()
        { if (tutorialRoot != null) tutorialRoot.gameObject.SetActive(false); }
        private void LateUpdate() { TickFirstLevelTutorial(); TickSecondLevelTutorial(); }
        private Rect TutorialBounds(RectTransform source, RectTransform space, float padding)
        {
            source.GetWorldCorners(tutorialCorners);
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (var i = 0; i < tutorialCorners.Length; i++)
            {
                var point = (Vector2)space.InverseTransformPoint(tutorialCorners[i]);
                min = Vector2.Min(min, point); max = Vector2.Max(max, point);
            }
            return UnityEngine.Rect.MinMaxRect(min.x - padding, min.y - padding, max.x + padding, max.y + padding);
        }
        private bool TutorialCanCollect(Vector2 local)
            => !FirstLevelTutorialActive || (!busy && tutorialTarget >= 0 && idleHintSystem.CanCollectItemAt(tutorialTarget, local));
        private bool SelectTutorialTarget()
        {
            tutorialTarget = -1;
            for (var item = boardItems.Length - 1; item >= 0; item--)
            {
                if (!model.HasItem(item) || definition.shapes[definition.placements[item].shape].category != TutorialBallCategory) continue;
                var source = boardItems[item].rectTransform; var rect = source.rect;
                for (var y = 1; y < 8; y++) for (var x = 1; x < 8; x++)
                {
                    var world = source.TransformPoint(rect.min + Vector2.Scale(rect.size, new Vector2(x / 8f, y / 8f)));
                    if (!CanUseBoard(RectTransformUtility.WorldToScreenPoint(null, world), null)) continue;
                    if (!idleHintSystem.CanCollectItemAt(item, board.InverseTransformPoint(world))) continue;
                    tutorialTarget = item; return true;
                }
            }
            return false;
        }
        private void TickFirstLevelTutorial()
        {
            if (!FirstLevelTutorialActive) return;
            if (!IsReady || !isActiveAndEnabled || GameplayModalOpen || applicationPaused ||
                (!Application.isEditor && !applicationFocused)) { HideFirstLevelTutorial(); return; }
            if (model.Status != LevelStatus.Playing) { EndFirstLevelTutorial(); return; }
            if (!busy)
            {
                tutorialBasket = -1;
                for (var i = 0; i < model.OrderSlotCount; i++)
                    if (model.OrderAt(i)?.category == TutorialBallCategory) { tutorialBasket = i; break; }
                if (tutorialBasket < 0 || (tutorialTarget < 0 || !model.HasItem(tutorialTarget)) && !SelectTutorialTarget())
                { EndFirstLevelTutorial(); return; }
            }
            if (tutorialBasket < 0) { EndFirstLevelTutorial(); return; }
            var full = TutorialBounds((RectTransform)transform, tutorialRoot, 0);
            tutorialMask.rectTransform.anchoredPosition = full.center; tutorialMask.rectTransform.sizeDelta = full.size;
            var basket = TutorialBounds(orderBoxes[tutorialBasket], tutorialMask.rectTransform, 8);
            var badge = TutorialBounds((RectTransform)orderCounts[tutorialBasket].transform.parent, tutorialMask.rectTransform, 6);
            basket = UnityEngine.Rect.MinMaxRect(Mathf.Min(basket.xMin, badge.xMin), Mathf.Min(basket.yMin, badge.yMin),
                Mathf.Max(basket.xMax, badge.xMax), Mathf.Max(basket.yMax, badge.yMax));
            var targetVisible = !busy && tutorialTarget >= 0 && model.HasItem(tutorialTarget);
            var item = targetVisible ? TutorialBounds(boardItems[tutorialTarget].rectTransform, tutorialMask.rectTransform, 9) : UnityEngine.Rect.zero;
            tutorialMask.SetWindows(item, basket);
            tutorialArrow.gameObject.SetActive(targetVisible); tutorialHalo.gameObject.SetActive(targetVisible);
            if (targetVisible)
            {
                tutorialBob += Time.unscaledDeltaTime;
                var bob = Mathf.Sin(tutorialBob * Mathf.PI * 2 / 1.8f) * 7f;
                tutorialArrow.anchoredPosition = new Vector2(item.center.x, item.yMax + tutorialArrow.sizeDelta.y * .5f + 3f + bob);
                tutorialHalo.rectTransform.anchoredPosition = item.center; tutorialHalo.rectTransform.sizeDelta = item.size - Vector2.one * 6;
            }
            tutorialRoot.gameObject.SetActive(true);
            if (notice != null) notice.transform.parent.gameObject.SetActive(false);
        }
    }
}
