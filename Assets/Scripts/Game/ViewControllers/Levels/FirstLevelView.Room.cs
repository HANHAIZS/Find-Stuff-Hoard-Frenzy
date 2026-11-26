using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private int? dragPointer;
        private float dragStartX;
        private float roomStartX;
        private Coroutine blockedShake;
        private RectTransform blockedShakeTarget;
        private Vector2 blockedShakeOrigin;

        private void ShakeBlockedItem(int item)
        {
            CancelBlockedShake();
            if(boardItems==null||item<0||item>=boardItems.Length||boardItems[item]==null||!model.HasItem(item))return;
            blockedShakeTarget=boardItems[item].rectTransform;
            blockedShakeOrigin=blockedShakeTarget.anchoredPosition;
            blockedShake=StartCoroutine(AnimateBlockedShake());
        }
        private IEnumerator AnimateBlockedShake()
        {
            const float duration=.24f;
            for(var elapsed=0f;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
            {
                if(blockedShakeTarget==null||!blockedShakeTarget.gameObject.activeSelf||GameplayModalOpen)break;
                var t=elapsed/duration;
                var offset=Mathf.Sin(t*Mathf.PI*8f)*6f*(1f-t);
                blockedShakeTarget.anchoredPosition=blockedShakeOrigin+Vector2.right*offset;
                yield return null;
            }
            if(blockedShakeTarget!=null)blockedShakeTarget.anchoredPosition=blockedShakeOrigin;
            blockedShakeTarget=null;blockedShake=null;
        }
        private void CancelBlockedShake()
        {
            if(blockedShake!=null)StopCoroutine(blockedShake);
            if(blockedShakeTarget!=null)blockedShakeTarget.anchoredPosition=blockedShakeOrigin;
            blockedShake=null;blockedShakeTarget=null;
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (model == null || FirstLevelTutorialActive || GameplayModalOpen || ViewportPointerBlocked ||
                eventData.button != PointerEventData.InputButton.Left)
                return;

            if (!CanUseBoard(eventData.pressPosition, eventData.pressEventCamera) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)board.parent,
                    eventData.pressPosition, eventData.pressEventCamera, out var point))
                return;

            if (dragPointer.HasValue)
                return;

            SuspendIdleHint();portraitScale.FreezeZoom();
            dragExceededThreshold=false;dragScreenOrigin=eventData.pressPosition;
            dragPointer = eventData.pointerId;
            dragStartX = point.x;
            roomStartX = board.anchoredPosition.x;
        }

        public void OnDrag(PointerEventData eventData)
        {
            if (dragPointer != eventData.pointerId || GameplayModalOpen || ViewportPointerBlocked)
                return;

            if(!dragExceededThreshold&&(eventData.position-dragScreenOrigin).sqrMagnitude<100f)return;
            dragExceededThreshold=true;eventData.eligibleForClick=false;
            if(!horizontalRoom)return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)board.parent,
                    eventData.position, eventData.pressEventCamera, out var point))
                portraitScale.PanTo(roomStartX + point.x - dragStartX);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragPointer == eventData.pointerId)
            {if(dragExceededThreshold)panClickSuppressedFrame=Time.frameCount;dragPointer=null;dragExceededThreshold=false;}
        }

        private IEnumerator AnimatePickup(Pickup pickup)
        {
            var feedbackVersion = categoryFeedbackVersion;
            gameAudio?.PlayPickup(pickup.Status);
            busy = true;
            var source = boardItems[pickup.Item].rectTransform;
            var from = (Vector2)effects.InverseTransformPoint(source.position);
            var matching = pickup.Status == PickupStatus.Order;
            var destination = matching ? OrderPosition(pickup.Destination) + Vector2.up * 53f :
                StashPosition(pickup.Destination);
            var ghost = Picture("Collecting", effects, boardItems[pickup.Item].sprite, from, source.sizeDelta, Color.white);
            collectionGhost=ghost;
            var fly = ghost.rectTransform;
            var originalScale = ScaleInEffects(source);
            var originalRotation = source.localRotation;
            fly.localRotation = originalRotation;
            fly.localScale = originalScale;
            source.gameObject.SetActive(false);
            SetCourtyardShadowVisible(pickup.Item, false);

            var check = matching ? PickupCheck(from + Vector2.up * 18, 1f) : null;
            collectionMark=check;
            var liftDuration = matching ? 0.05f : 0.14f;
            var lifted = from + Vector2.up * 20f;
            for (var elapsed = 0f; elapsed < liftDuration; elapsed += Time.unscaledDeltaTime)
            {
                var progress = Mathf.SmoothStep(0f, 1f, elapsed / liftDuration);
                fly.anchoredPosition = Vector2.Lerp(from, lifted, progress);
                fly.localScale = originalScale * Mathf.Lerp(1f, 1.18f, progress);
                if (check != null)
                    check.anchoredPosition = fly.anchoredPosition + Vector2.up * 18f;
                yield return null;
            }
            if (check != null)
                Destroy(check.gameObject);
            collectionMark=null;

            var distance = Vector2.Distance(lifted, destination);
            var duration = matching ? Mathf.Clamp(distance / 3400f, 0.12f, 0.28f) :
                Mathf.Clamp(distance / 2300f, 0.20f, 0.44f);
            var absoluteSize = new Vector2(source.sizeDelta.x * Mathf.Abs(originalScale.x),
                source.sizeDelta.y * Mathf.Abs(originalScale.y));
            var fit = (matching ? 34f : 59f) / Mathf.Max(absoluteSize.x, absoluteSize.y);
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                if (!matching) destination = StashPosition(pickup.Destination);
                var progress = elapsed / duration;
                fly.anchoredPosition = Vector2.Lerp(lifted, destination, progress) +
                    Vector2.up * ((matching ? 105f : 64f) * Mathf.Sin(progress * Mathf.PI));
                fly.localScale = originalScale * Mathf.Lerp(1.18f, fit, progress);
                fly.localRotation = Quaternion.Slerp(originalRotation, Quaternion.identity, progress);
                yield return null;
            }
            FinishPickupFlight(pickup, ghost);

            if (matching && model.OrderAt(pickup.Destination) != pickup.Order)
            {
                orderCounts[pickup.Destination].text = $"{pickup.Order.target}/{pickup.Order.target}";
                var complete = PickupCheck(Vector2.down * 30f, 1.2f, orderBoxes[pickup.Destination]);
                collectionMark=complete;
                yield return new WaitForSecondsRealtime(0.10f);
                Destroy(complete.gameObject);
                collectionMark=null;
            }
            yield return WaitForBasketTransitions();
            yield return AnimateStashTransfers();
            FinishPickup(pickup);
            if (feedbackVersion == categoryFeedbackVersion) ShowStashCategory(pickup);
        }

        private void FinishPickupFlight(Pickup pickup, Image ghost)
        {
            Destroy(ghost.gameObject);
            collectionGhost=null;
            if (pickup.Status == PickupStatus.Order)
            {
                var index = pickup.Destination;
                if(pickup.Order!=null&&model.OrderAt(index)!=pickup.Order)gameAudio?.PlayBasketComplete();
                ResetOrderLanding(index);
                if (!PlaySpineLanding(pickup))
                    orderLandings[index] = StartCoroutine(AnimateOrderLanding(index));
            }
        }

        private void ResetOrderLanding(int index)
        {
            if (orderLandings[index] != null)
                StopCoroutine(orderLandings[index]);
            orderLandings[index] = null;
            ApplyOrderLandingPose(index, OrderBoxLandingPose(0));
        }

        private IEnumerator AnimateOrderLanding(int index)
        {
            const float duration = 0.24f;
            for (var elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                ApplyOrderLandingPose(index, OrderBoxLandingPose(elapsed / duration));
                yield return null;
            }

            ApplyOrderLandingPose(index, OrderBoxLandingPose(1));
            orderLandings[index] = null;
        }

        private void ApplyOrderLandingPose(int index, Vector3 pose)
        {
            var box = orderBoxes[index];
            box.localScale = new Vector3(pose.x, pose.y, 1f);
            box.anchoredPosition = OrderPosition(index) + Vector2.up * pose.z;
        }

        private static Vector3 OrderBoxLandingPose(float progress)
        {
            var rest = new Vector3(1f, 1f, 0f);
            var impact = new Vector3(1.045f, 0.94f, -3f);
            var rise = new Vector3(0.987f, 1.035f, 8f);
            if (progress <= 0.18f)
                return Vector3.Lerp(rest, impact, Mathf.SmoothStep(0f, 1f, progress / 0.18f));
            if (progress <= 0.55f)
                return Vector3.Lerp(impact, rise, Mathf.SmoothStep(0f, 1f, (progress - 0.18f) / 0.37f));
            return Vector3.Lerp(rise, rest, Mathf.SmoothStep(0f, 1f, (progress - 0.55f) / 0.45f));
        }

        private RectTransform PickupCheck(Vector2 position, float scale, Transform parent = null)
        {
            var mark = Rect("Pickup Check", parent == null ? effects : parent, position, new Vector2(48, 42));
            mark.localScale = Vector3.one * scale;
            var green = new Color32(74, 167, 68, 255);
            var shortBar = Picture("Short Stroke", mark, null, new Vector2(-10, -4), new Vector2(18, 7), green);
            shortBar.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
            var longBar = Picture("Long Stroke", mark, null, new Vector2(4, 1), new Vector2(29, 7), green);
            longBar.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            return mark;
        }
    }
}
