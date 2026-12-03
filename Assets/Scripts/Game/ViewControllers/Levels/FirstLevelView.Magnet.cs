using System;
using System.Collections;
using System.Collections.Generic;
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string magnetEffectResource = "Prefabs/UI/Effects/Magnet";
        private Button magnetToolButton;
        private Image magnetToolIcon;
        private Sprite magnetGlowSprite, magnetTrailSprite, magnetSparkleSprite;
        private MagnetCollectionPlan magnetPlan;
        private Coroutine magnetRoutine;
        private RectTransform magnetRoot;
        private bool magnetCommitted;
        private float magnetTime;
        private const float MagnetAttractionStart = 1.25f;
        private const float MagnetFlightDuration = .65f;
        private readonly List<MagnetFlight> magnetFlights = new List<MagnetFlight>();
        private bool MagnetPresentationRunning => magnetRoot != null;
        private bool MagnetCanAdvance => isActiveAndEnabled && IsReady && !applicationPaused &&
            (Application.isEditor || applicationFocused) && !GameplayModalOpen && !navigation.Loading.Value &&
            (model.Status == LevelStatus.Playing || (magnetCommitted && model.Status == LevelStatus.Won));

        private sealed class MagnetFlight
        {
            public Image Ghost, Trail, Source;
            public Vector2 From;
            public Vector3 Scale;
            public Quaternion Rotation;
            public int Item;
            public bool Stashed, Started, Landed;
        }

        private void BindMagnetTool(Button button, Image icon)
        {
            magnetToolButton = button;
            magnetToolIcon = icon;
            button.onClick.AddListener(RequestMagnet);
        }

        private bool EnsureMagnetArt()
        {
            if (magnetGlowSprite != null && magnetTrailSprite != null && magnetSparkleSprite != null) return true;
            var template = Resources.Load<GameObject>(magnetEffectResource);
            if (template == null) return false;
            var glow = template.transform.Find("Glow")?.GetComponent<Image>();
            var trail = template.transform.Find("Trail")?.GetComponent<Image>();
            var sparkle = template.transform.Find("Sparkle")?.GetComponent<Image>();
            if (glow == null || trail == null || sparkle == null || glow.sprite == null || trail.sprite == null || sparkle.sprite == null) return false;
            magnetGlowSprite = glow.sprite;
            magnetTrailSprite = trail.sprite;
            magnetSparkleSprite = sparkle.sprite;
            return true;
        }

        private void RequestMagnet()
        {
            if (!ViewportCanInteract || ViewportPointerBlocked || zoomTutorialRunning || BasketToolPresentationRunning ||
                magnetToolButton == null || !magnetToolButton.interactable || navigation.Loading.Value) return;
            if (!EnsureMagnetArt())
            {
                ShowNotice("Magnet is unavailable. Please try again.");
                return;
            }
            var plan = this.SendCommand<MagnetCollectionPlan>(new BeginMagnetCollectionCommand());
            if (plan == null)
            {
                ShowNotice("No basket can be filled right now.");
                return;
            }
            magnetPlan = plan;
            magnetCommitted = false;
            magnetTime = 0;
            busy = true;
            dragPointer = null;
            portraitScale.FreezeZoom();
            ResetIdleHint();
            noticeUntil = 0;
            if (notice != null) notice.transform.parent.gameObject.SetActive(false);
            magnetToolButton.interactable = false;
            TickLevelClock(false);
            try
            {
                magnetRoot = Rect("Magnet Effects", effects, Vector2.zero, DesignSize);
                PrepareMagnetFlights(MagnetViewport());
                magnetRoutine = StartCoroutine(AnimateMagnet());
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not prepare magnet presentation: " + error.Message, this);
                CleanupMagnet();
                ShowNotice("Magnet is unavailable. Please try again.");
            }
        }

        private Vector2 MagnetPoint(RectTransform source)
        {
            return effects.InverseTransformPoint(source.TransformPoint(source.rect.center));
        }

        private Rect MagnetViewport()
        {
            var viewport = (RectTransform)transform;
            var min = (Vector2)effects.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
            var max = (Vector2)effects.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
            return UnityEngine.Rect.MinMaxRect(min.x + 35, min.y + 35, max.x - 35, max.y - 35);
        }

        private static Vector2 ClampMagnetPoint(Vector2 point, Rect bounds)
        {
            return new Vector2(Mathf.Clamp(point.x, bounds.xMin, bounds.xMax), Mathf.Clamp(point.y, bounds.yMin, bounds.yMax));
        }

        private IEnumerator AnimateMagnet()
        {
            var bounds = MagnetViewport();
            var origin = MagnetPoint(magnetToolIcon.rectTransform);
            var destination = (Vector2)effects.InverseTransformPoint(orderBoxes[magnetPlan.Slot].TransformPoint(new Vector3(0, 45, 0)));
            var screenCenter = MagnetPoint((RectTransform)transform);
            // Keep the basket's horizontal centerline. Only vertical clearance may constrain docking.
            var hover = new Vector2(destination.x, Mathf.Clamp(destination.y, bounds.yMin + 50, bounds.yMax - 50));
            var halo = Picture("Magnetic Halo", magnetRoot, magnetGlowSprite, origin, new Vector2(230, 210), Color.white);
            var basketGlow = Picture("Selected Basket Glow", magnetRoot, magnetGlowSprite, destination, new Vector2(245, 160), new Color(1, 1, 1, 0));
            var magnet = Picture("Flying Magnet", magnetRoot, magnetToolIcon.sprite, origin, new Vector2(84, 84), Color.white);
            magnet.preserveAspect = true;
            var sparks = new Image[10];
            for (var i = 0; i < sparks.Length; i++)
                sparks[i] = Picture("Magnetic Sparkle", magnetRoot, magnetSparkleSprite, origin, new Vector2(34, 34), new Color(1, 1, 1, 0));
            magnetToolIcon.color = new Color(1, 1, 1, .35f);
            halo.rectTransform.SetAsFirstSibling();
            basketGlow.rectTransform.SetAsFirstSibling();
            var spacing = Mathf.Min(.12f, .8f / Mathf.Max(1, magnetFlights.Count - 1));
            var lastArrival = MagnetAttractionStart + spacing * (magnetFlights.Count - 1) + MagnetFlightDuration;
            var end = lastArrival + .3f;
            var landed = 0;
            while (true)
            {
                if (!MagnetCanAdvance) { yield return null; continue; }
                var t = Mathf.Min(magnetTime, end);
                var enter = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .35f));
                var lockOn = Mathf.Clamp01((t - .7f) / .25f);
                var docking = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .95f) / .3f));
                var sway = Mathf.Sin(Mathf.Max(0, t - .35f) * Mathf.PI * 3);
                var chargedPosition = Vector2.Lerp(origin, screenCenter, enter) + Vector2.right * (45 * Mathf.Sin(enter * Mathf.PI));
                if (t >= .35f) chargedPosition = screenCenter + new Vector2(1.5f * sway, .5f * sway);
                var position = Vector2.Lerp(chargedPosition, hover, docking);
                if (t >= MagnetAttractionStart) position = hover;
                magnet.rectTransform.anchoredPosition = position;
                magnet.rectTransform.localScale = Vector3.one * Mathf.Lerp(Mathf.Lerp(1, 1.6f, enter), 1, docking);
                magnet.rectTransform.localRotation = Quaternion.Euler(0, 0, 5 * sway * (1 - docking));
                halo.rectTransform.anchoredPosition = position;
                halo.rectTransform.localRotation = Quaternion.Euler(0, 0, -t * 45);
                halo.rectTransform.localScale = Vector3.one * (Mathf.Lerp(1.25f, .85f, docking) + .04f * sway);
                halo.color = new Color(1, 1, 1, .75f + .15f * sway);
                basketGlow.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.15f, .85f, lockOn);
                basketGlow.color = new Color(1, 1, 1, lockOn * (.6f + .1f * Mathf.Sin(t * 8)));
                for (var i = 0; i < magnetFlights.Count; i++)
                {
                    var flight = magnetFlights[i];
                    var progress = Mathf.Clamp01((t - MagnetAttractionStart - spacing * i) / MagnetFlightDuration);
                    if (t < MagnetAttractionStart + spacing * i) continue;
                    if (!flight.Started)
                    {
                        flight.Started = true;
                        flight.Source.gameObject.SetActive(false);
                        if (!flight.Stashed) SetCourtyardShadowVisible(flight.Item, false);
                        flight.Ghost.gameObject.SetActive(true);
                    }
                    SampleMagnetFlight(flight, progress, destination, i);
                    if (progress >= 1 && !flight.Landed)
                    {
                        flight.Landed = true;
                        landed++;
                        orderCounts[magnetPlan.Slot].text = $"{magnetPlan.InitialCollected + landed}/{magnetPlan.Order.target}";
                        gameAudio?.PlayPickup(PickupStatus.Order);
                    }
                }
                var burst = Mathf.Clamp01((t - lastArrival) / .3f);
                for (var i = 0; i < sparks.Length; i++)
                {
                    var angle = i * Mathf.PI * 2 / sparks.Length + t;
                    var center = t < lastArrival ? position : destination;
                    var radius = t < lastArrival ? 62 + 12 * Mathf.Sin(t * 8 + i) : 25 + burst * 100;
                    sparks[i].rectTransform.anchoredPosition = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                    sparks[i].rectTransform.localScale = Vector3.one * (t < lastArrival ? .65f : 1.1f);
                    sparks[i].color = new Color(1, 1, 1, t < lastArrival ? .35f + .25f * Mathf.Sin(t * 9 + i) : 1 - burst);
                }
                if (t >= lastArrival)
                {
                    magnet.color = halo.color = new Color(1, 1, 1, 1 - burst);
                    basketGlow.rectTransform.localScale = Vector3.one * (1 + burst * .5f);
                    basketGlow.color = new Color(1, 1, 1, 1 - burst);
                }
                if (t >= end) break;
                magnetTime = Mathf.Min(end, magnetTime + Mathf.Min(Time.unscaledDeltaTime, .1f));
                yield return null;
            }
            magnetCommitted = this.SendCommand<bool>(new CompleteMagnetCollectionCommand(magnetPlan));
            if (!magnetCommitted)
            {
                CleanupMagnet();
                ShowNotice("Magnet could not finish. Please try again.");
                yield break;
            }
            gameAudio?.PlayBasketComplete();
            orderCounts[magnetPlan.Slot].text = $"{magnetPlan.Order.target}/{magnetPlan.Order.target}";
            ResetOrderLanding(magnetPlan.Slot);
            if (spineBaskets[magnetPlan.Slot] != null) ReceiveBasketOrder(magnetPlan.Slot, true);
            else yield return RunBasketToolTransitions(AnimateOrderLanding(magnetPlan.Slot));
            yield return RunBasketToolTransitions(WaitForBasketTransitions());
            yield return RunBasketToolTransitions(AnimateStashTransfers());
            magnetRoutine = null;
            CleanupMagnet();
            if (isActiveAndEnabled && model.Status != LevelStatus.Playing) ShowResult();
        }

        private void PrepareMagnetFlights(Rect bounds)
        {
            for (var i = 0; i < magnetPlan.Items.Count; i++)
            {
                var item = magnetPlan.Items[i];
                var stashed = magnetPlan.FromStash[i];
                var source = boardItems[item];
                if (stashed)
                {
                    var slot = Array.IndexOf(displayedStashItems, item);
                    source = stashIcons[slot];
                }
                var from = ClampMagnetPoint(MagnetPoint(source.rectTransform), bounds);
                var trail = Picture("Attraction Trail", magnetRoot, magnetTrailSprite, from, new Vector2(125, 45), Color.white);
                var ghost = Picture("Attracted Item " + item, magnetRoot, source.sprite, from, source.rectTransform.sizeDelta, Color.white);
                ghost.preserveAspect = true;
                var scale = ScaleInEffects(source.rectTransform);
                ghost.rectTransform.localScale = scale;
                ghost.rectTransform.localRotation = source.rectTransform.localRotation;
                ghost.gameObject.SetActive(false);
                trail.gameObject.SetActive(false);
                magnetFlights.Add(new MagnetFlight { Item = item, Source = source, Ghost = ghost, Trail = trail, From = from,
                    Scale = scale, Rotation = source.rectTransform.localRotation, Stashed = stashed });
            }
        }

        private static void SampleMagnetFlight(MagnetFlight flight, float progress, Vector2 destination, int index)
        {
            var lift = Mathf.Clamp01(progress / .2f);
            var travel = Mathf.Clamp01((progress - .2f) / .8f);
            var accelerated = travel * travel;
            var raised = flight.From + Vector2.up * 25;
            var bend = new Vector2((index % 2 == 0 ? 1 : -1) * 80, 120);
            var control = (raised + destination) * .5f + bend;
            var position = progress < .2f
                ? flight.From + new Vector2(Mathf.Sin(lift * Mathf.PI * 4) * 4, lift * 25)
                : (1 - accelerated) * (1 - accelerated) * raised + 2 * (1 - accelerated) * accelerated * control + accelerated * accelerated * destination;
            var tangent = Vector2.Lerp(control - raised, destination - control, accelerated).normalized;
            flight.Ghost.rectTransform.anchoredPosition = position;
            var absolute = Vector2.Scale(flight.Ghost.rectTransform.sizeDelta, new Vector2(Mathf.Abs(flight.Scale.x), Mathf.Abs(flight.Scale.y)));
            var fit = 34f / Mathf.Max(1, Mathf.Max(absolute.x, absolute.y));
            flight.Ghost.rectTransform.localScale = flight.Scale * Mathf.Lerp(1 + lift * .12f, fit, accelerated);
            flight.Ghost.rectTransform.localRotation = Quaternion.Slerp(flight.Rotation, Quaternion.identity, accelerated);
            flight.Trail.gameObject.SetActive(progress > .2f && progress < 1);
            flight.Trail.rectTransform.anchoredPosition = position - tangent * 35;
            flight.Trail.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
            flight.Trail.rectTransform.localScale = new Vector3(.35f + Mathf.Sin(travel * Mathf.PI), .85f, 1);
            flight.Trail.color = new Color(1, 1, 1, Mathf.Sin(travel * Mathf.PI) * .8f);
            if (progress >= 1) flight.Ghost.gameObject.SetActive(false);
        }

        private void TickBasketToolSuspension()
        {
            if (!BasketToolPresentationRunning) return;
            foreach (var basket in spineBaskets) basket?.SetPaused(!BasketToolCanAdvance);
        }

        private IEnumerator RunBasketToolTransitions(IEnumerator transition)
        {
            var steps = new Stack<IEnumerator>();
            steps.Push(transition);
            while (steps.Count > 0)
            {
                if (!BasketToolCanAdvance) { yield return null; continue; }
                var step = steps.Peek();
                if (!step.MoveNext()) { steps.Pop(); continue; }
                if (step.Current is IEnumerator nested) steps.Push(nested);
                else yield return step.Current;
            }
        }

        private void StopMagnet()
        {
            if (magnetRoutine != null) StopCoroutine(magnetRoutine);
            magnetRoutine = null;
            CleanupMagnet();
        }

        private void CleanupMagnet()
        {
            if (magnetPlan != null && !magnetCommitted) this.SendCommand(new CancelMagnetCollectionCommand(magnetPlan));
            var hadPresentation = MagnetPresentationRunning;
            if (hadPresentation && magnetPlan != null && spineBaskets[magnetPlan.Slot] == null)
                ResetOrderLanding(magnetPlan.Slot);
            foreach (var basket in spineBaskets) basket?.SetPaused(false);
            if (magnetRoot != null) Destroy(magnetRoot.gameObject);
            magnetRoot = null;
            magnetFlights.Clear();
            magnetPlan = null;
            magnetCommitted = false;
            if (magnetToolIcon != null) magnetToolIcon.color = Color.white;
            if (magnetToolButton != null) magnetToolButton.interactable = true;
            if (hadPresentation)
            {
                busy = false;
                if (IsReady && ReferenceEquals(definition, model.Definition)) RenderState();
                RefreshLevelInput();
            }
        }
    }
}
