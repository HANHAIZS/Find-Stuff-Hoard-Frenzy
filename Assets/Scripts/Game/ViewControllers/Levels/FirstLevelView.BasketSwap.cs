using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using QFramework;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string swapEffectResource = "Prefabs/UI/Effects/BasketSwap";
        private Button swapToolButton;
        private Image swapToolIcon;
        private Sprite swapArcSprite, swapGlowSprite, swapSparkleSprite;
        private BasketSwapPlan swapPlan;
        private Coroutine swapRoutine;
        private RectTransform swapRoot;
        private SwapVisuals swapVisuals;
        private float swapTime;
        private bool swapCommitted;
        private bool SwapPresentationRunning => swapRoot != null;
        private bool BasketToolPresentationRunning => MagnetPresentationRunning || SwapPresentationRunning || FanPresentationRunning;
        private bool BasketToolCanAdvance => MagnetPresentationRunning ? MagnetCanAdvance : SwapPresentationRunning ? SwapCanAdvance : FanCanAdvance;
        private bool SwapCanAdvance => isActiveAndEnabled && IsReady && !applicationPaused &&
            (Application.isEditor || applicationFocused) && !GameplayModalOpen && !navigation.Loading.Value &&
            (model.Status == LevelStatus.Playing || (swapCommitted && model.Status == LevelStatus.Won));

        private sealed class SwapVisuals
        {
            public Image Arc, Glow, Arrows, Scan;
            public readonly Image[] Selections = new Image[3];
            public readonly Vector2[] BasketPoints = new Vector2[3];
            public readonly bool[] ActiveBaskets = new bool[3];
            public readonly Image[] Sparks = new Image[8];
            public Vector2 Origin, Center, Destination, Hover;
            public LevelOrder ArrivalOrder;
            public int ArrivalCount;
            public bool StaticArrival;
        }

        private void BindSwapTool(Button button, Image icon)
        {
            swapToolButton = button;
            swapToolIcon = icon;
            button.onClick.AddListener(RequestBasketSwap);
        }

        private bool EnsureSwapArt()
        {
            if (swapArcSprite != null && swapGlowSprite != null && swapSparkleSprite != null) return true;
            var template = Resources.Load<GameObject>(swapEffectResource);
            if (template == null) return false;
            var arc = template.transform.Find("Arc")?.GetComponent<Image>();
            var glow = template.transform.Find("Glow")?.GetComponent<Image>();
            var sparkle = template.transform.Find("Sparkle")?.GetComponent<Image>();
            if (arc?.sprite == null || glow?.sprite == null || sparkle?.sprite == null) return false;
            swapArcSprite = arc.sprite;
            swapGlowSprite = glow.sprite;
            swapSparkleSprite = sparkle.sprite;
            return true;
        }

        private void RequestBasketSwap()
        {
            if (!ViewportCanInteract || ViewportPointerBlocked || zoomTutorialRunning || BasketToolPresentationRunning ||
                swapToolButton == null || !swapToolButton.interactable || navigation.Loading.Value) return;
            if (!EnsureSwapArt()) { ShowNotice("Swap is unavailable. Please try again."); return; }
            var plan = this.SendCommand<BasketSwapPlan>(new BeginBasketSwapCommand());
            if (plan == null) { ShowNotice("No different basket is available."); return; }
            swapPlan = plan;
            swapCommitted = false;
            swapTime = 0;
            busy = true;
            dragPointer = null;
            portraitScale.FreezeZoom();
            ResetIdleHint();
            noticeUntil = 0;
            if (notice != null) notice.transform.parent.gameObject.SetActive(false);
            swapToolButton.interactable = false;
            TickLevelClock(false);
            try
            {
                PrepareSwapVisuals();
                swapRoutine = StartCoroutine(AnimateBasketSwap());
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not prepare basket swap: " + error.Message, this);
                CleanupBasketSwap();
                ShowNotice("Swap is unavailable. Please try again.");
            }
        }

        private void PrepareSwapVisuals()
        {
            swapRoot = Rect("Basket Swap Effects", effects, Vector2.zero, DesignSize);
            var origin = MagnetPoint(swapToolIcon.rectTransform);
            var destination = MagnetPoint(orderBoxes[swapPlan.Slot]);
            var bounds = MagnetViewport();
            var hoverBounds = UnityEngine.Rect.MinMaxRect(bounds.xMin + 125, bounds.yMin + 125, bounds.xMax - 125, bounds.yMax - 125);
            var hover = ClampMagnetPoint(destination + new Vector2(0, 65), hoverBounds);
            swapVisuals = new SwapVisuals { Origin = origin, Center = MagnetPoint((RectTransform)transform), Destination = destination, Hover = hover };
            swapVisuals.Glow = Picture("Exchange Glow", swapRoot, swapGlowSprite, origin, new Vector2(300, 220), Color.white);
            swapVisuals.Arc = Picture("Exchange Arcs", swapRoot, swapArcSprite, origin, new Vector2(310, 270), Color.white);
            for (var slot = 0; slot < swapVisuals.Selections.Length; slot++)
            {
                var point = MagnetPoint(orderBoxes[slot]);
                swapVisuals.BasketPoints[slot] = point;
                swapVisuals.ActiveBaskets[slot] = model.OrderAt(slot) != null;
                swapVisuals.Selections[slot] = Picture("Basket Selection " + slot, swapRoot, swapGlowSprite, point, new Vector2(245, 170), new Color(1,1,1,0));
            }
            swapVisuals.Scan = Picture("Basket Scan", swapRoot, swapGlowSprite, destination, new Vector2(120,170), new Color(1,1,1,0));
            swapVisuals.Scan.rectTransform.localRotation = Quaternion.Euler(0,0,-15);
            swapVisuals.Arrows = Picture("Flying Swap Arrows", swapRoot, swapToolIcon.sprite, origin, new Vector2(88, 88), Color.white);
            swapVisuals.Arrows.preserveAspect = true;
            for (var i = 0; i < swapVisuals.Sparks.Length; i++)
                swapVisuals.Sparks[i] = Picture("Exchange Sparkle", swapRoot, swapSparkleSprite, origin, new Vector2(28, 28), new Color(1, 1, 1, 0));
            swapToolIcon.color = new Color(1, 1, 1, .35f);
        }

        private IEnumerator AnimateBasketSwap()
        {
            while (true)
            {
                if (!SwapCanAdvance) { yield return null; continue; }
                SampleSwapVisuals(Mathf.Min(swapTime, 1.1f));
                if (swapTime >= 1.1f) break;
                swapTime = Mathf.Min(1.1f, swapTime + Mathf.Min(Time.unscaledDeltaTime, .1f));
                yield return null;
            }
            swapCommitted = this.SendCommand<bool>(new CompleteBasketSwapCommand(swapPlan));
            if (!swapCommitted)
            {
                CleanupBasketSwap();
                ShowNotice("Swap could not finish. Please try again.");
                yield break;
            }
            var slot = swapPlan.Slot;
            ResetOrderLanding(slot);
            swapVisuals.ArrivalOrder = model.OrderAt(slot);
            swapVisuals.ArrivalCount = model.CollectedAt(slot);
            foreach (var transfer in stashTransfers)
                if (transfer.Destination == slot) { swapVisuals.ArrivalOrder = transfer.Order; swapVisuals.ArrivalCount = transfer.Collected - 1; break; }
            if (spineBaskets[slot] != null) ReceiveBasketOrder(slot, true);
            while (true)
            {
                if (!SwapCanAdvance) { yield return null; continue; }
                SampleSwapVisuals(Mathf.Min(swapTime, 2f));
                if (spineBaskets[slot] == null) SampleStaticSwap(Mathf.Clamp01((swapTime - 1.1f) / .8f));
                if (swapTime >= 2f) break;
                swapTime = Mathf.Min(2f, swapTime + Mathf.Min(Time.unscaledDeltaTime, .1f));
                yield return null;
            }
            if (spineBaskets[slot] == null) ResetOrderLanding(slot);
            yield return RunBasketToolTransitions(WaitForBasketTransitions());
            yield return RunBasketToolTransitions(AnimateStashTransfers());
            swapRoutine = null;
            CleanupBasketSwap();
            if (isActiveAndEnabled && model.Status != LevelStatus.Playing) ShowResult();
        }

        private void SampleSwapVisuals(float t)
        {
            var v = swapVisuals;
            var enter = Mathf.SmoothStep(0,1,Mathf.Clamp01(t/.35f));
            var targetFlight = Mathf.SmoothStep(0,1,Mathf.Clamp01((t-.8f)/.3f));
            var centerPosition = Vector2.Lerp(v.Origin,v.Center,enter) + Vector2.right * (45*Mathf.Sin(enter*Mathf.PI));
            var position = Vector2.Lerp(centerPosition,v.Hover,targetFlight) + Vector2.up * (40*Mathf.Sin(targetFlight*Mathf.PI));
            var fade = 1-Mathf.Clamp01((t-1.8f)/.2f);
            v.Arrows.rectTransform.anchoredPosition = position;
            var hero = Mathf.Lerp(1,1.6f,enter);
            v.Arrows.rectTransform.localScale = Vector3.one * Mathf.Lerp(hero,1f,targetFlight);
            var accelerationAge = Mathf.Clamp(t-.8f,0,.3f);
            var rotation = 45*Mathf.Min(t,.8f) + 45*accelerationAge + 225*accelerationAge*accelerationAge + 180*Mathf.Max(0,t-1.1f);
            v.Arrows.rectTransform.localRotation = Quaternion.Euler(0,0,-rotation);
            v.Arrows.color = new Color(1,1,1,fade);
            var scan = Mathf.Clamp01((t-.5f)/.3f);
            var scanning = t>=.5f && t<.8f;
            v.Scan.rectTransform.anchoredPosition = Vector2.Lerp(v.BasketPoints[0],v.BasketPoints[2],Mathf.SmoothStep(0,1,scan));
            v.Scan.color = new Color(1,1,1,scanning ? Mathf.Sin(scan*Mathf.PI)*.6f : 0);
            for (var slot=0;slot<v.Selections.Length;slot++)
            {
                var pass = 1-Mathf.Clamp01(Mathf.Abs(scan*2-slot)*1.5f);
                var locked = t>=.8f && slot==swapPlan.Slot;
                var alpha = locked ? .55f : scanning ? pass*.35f : 0;
                v.Selections[slot].color = new Color(1,1,1,v.ActiveBaskets[slot] ? alpha*fade : 0);
                v.Selections[slot].rectTransform.localScale = Vector3.one * (locked ? 1.03f+.025f*Mathf.Sin((t-.8f)*9) : 1);
            }
            var center = position;
            v.Glow.rectTransform.anchoredPosition = center;
            v.Glow.rectTransform.localScale = Vector3.one * (Mathf.Lerp(.8f+.3f*enter,1,targetFlight));
            v.Glow.color = new Color(1,1,1,fade*(t<.8f ? .25f*enter : .4f));
            v.Arc.rectTransform.anchoredPosition = center;
            v.Arc.rectTransform.localRotation = Quaternion.Euler(0,0,-rotation);
            v.Arc.rectTransform.localScale = Vector3.one * (Mathf.Lerp(.85f,.8f,targetFlight));
            v.Arc.color = new Color(1,1,1,fade*(t<.8f ? .16f*enter : .75f*targetFlight));
            var burst = Mathf.Clamp01((t-1.7f)/.3f);
            for (var i=0;i<v.Sparks.Length;i++)
            {
                var angle=i*Mathf.PI*2/v.Sparks.Length-t*2;
                var radius=65+burst*45;
                v.Sparks[i].rectTransform.anchoredPosition=center+new Vector2(Mathf.Cos(angle)*radius*1.35f,Mathf.Sin(angle)*radius*.8f);
                v.Sparks[i].color=new Color(1,1,1,t<1.1f?0:fade*(.35f+.25f*Mathf.Sin(t*8+i)));
            }
        }

        private void SampleStaticSwap(float progress)
        {
            var slot = swapPlan.Slot;
            if (progress >= .5f && !swapVisuals.StaticArrival)
            {
                swapVisuals.StaticArrival = true;
                ShowBasketOrder(slot, swapVisuals.ArrivalOrder, swapVisuals.ArrivalCount);
            }
            var lift = progress < .5f ? Mathf.SmoothStep(0, 1, progress * 2) : 1 - Mathf.SmoothStep(0, 1, (progress - .5f) * 2);
            orderBoxes[slot].anchoredPosition = OrderPosition(slot) + Vector2.up * (220 * lift);
            orderBoxes[slot].localScale = new Vector3(1 + .04f * lift, 1 - .08f * lift, 1);
        }

        private void StopBasketSwap()
        {
            if (swapRoutine != null) StopCoroutine(swapRoutine);
            swapRoutine = null;
            CleanupBasketSwap();
        }

        private void CleanupBasketSwap()
        {
            var hadPresentation = SwapPresentationRunning;
            if (swapPlan != null && !swapCommitted) this.SendCommand(new CancelBasketSwapCommand(swapPlan));
            if (hadPresentation && swapPlan != null) ResetOrderLanding(swapPlan.Slot);
            foreach (var basket in spineBaskets) basket?.SetPaused(false);
            if (swapRoot != null) Destroy(swapRoot.gameObject);
            swapRoot = null;
            swapVisuals = null;
            swapPlan = null;
            swapCommitted = false;
            if (swapToolIcon != null) swapToolIcon.color = Color.white;
            if (swapToolButton != null) swapToolButton.interactable = true;
            if (hadPresentation)
            {
                busy = false;
                if (IsReady && ReferenceEquals(definition, model.Definition)) RenderState();
                RefreshLevelInput();
            }
        }
    }
}
