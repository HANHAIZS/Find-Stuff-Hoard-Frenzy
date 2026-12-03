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
        [SerializeField] private string fanEffectResource = "Prefabs/UI/Effects/Fan";
        private Button fanToolButton;
        private Image fanToolIcon;
        private Sprite fanWindSprite, fanSwirlSprite, fanBodySprite, fanBladeSprite, fanRingSprite;
        private FanReturnPlan fanPlan;
        private Coroutine fanRoutine;
        private RectTransform fanRoot;
        private FanVisuals fanVisuals;
        private readonly List<FanFlight> fanFlights = new List<FanFlight>(3);
        private float fanTime;
        private bool fanCommitted;
        private bool FanPresentationRunning => fanRoot != null;
        private bool FanCanAdvance => isActiveAndEnabled && IsReady && !applicationPaused &&
            (Application.isEditor || applicationFocused) && !GameplayModalOpen && !navigation.Loading.Value && model.Status == LevelStatus.Playing;

        private sealed class FanVisuals
        {
            public RectTransform Fan;
            public Image Body, Blade, Ring;
            public readonly Image[] Links = new Image[6];
            public readonly Image[] Winds = new Image[3];
            public Vector2 Origin, Hover, Target;
            public float End;
        }
        private sealed class FanFlight
        {
            public int Item;
            public Image Source, Board, Ghost, Tail;
            public Vector2 From, To;
            public Vector3 FromScale, ToScale;
            public Quaternion ToRotation;
            public bool Started, Landed, Offscreen;
        }

        private void BindFanTool(Button button, Image icon)
        {
            fanToolButton = button;
            fanToolIcon = icon;
            button.onClick.AddListener(RequestFanReturn);
        }
        private bool EnsureFanArt()
        {
            if (fanWindSprite != null && fanSwirlSprite != null && fanBodySprite != null && fanBladeSprite != null && fanRingSprite != null) return true;
            var template = Resources.Load<GameObject>(fanEffectResource);
            if (template == null) return false;
            var wind = template.transform.Find("Wind")?.GetComponent<Image>();
            var swirl = template.transform.Find("Swirl")?.GetComponent<Image>();
            var body = template.transform.Find("FanBody")?.GetComponent<Image>();
            var blade = template.transform.Find("Blade")?.GetComponent<Image>();
            var ring = template.transform.Find("Ring")?.GetComponent<Image>();
            if (wind?.sprite == null || swirl?.sprite == null || body?.sprite == null || blade?.sprite == null || ring?.sprite == null) return false;
            fanWindSprite = wind.sprite; fanSwirlSprite = swirl.sprite;
            fanBodySprite = body.sprite; fanBladeSprite = blade.sprite; fanRingSprite = ring.sprite;
            return true;
        }
        private void RequestFanReturn()
        {
            if (!ViewportCanInteract || ViewportPointerBlocked || zoomTutorialRunning || BasketToolPresentationRunning ||
                fanToolButton == null || !fanToolButton.interactable || navigation.Loading.Value) return;
            if (!EnsureFanArt()) { ShowNotice("Fan is unavailable. Please try again."); return; }
            var plan = this.SendCommand<FanReturnPlan>(new BeginFanReturnCommand());
            if (plan == null) return;
            fanPlan = plan; fanCommitted = false; fanTime = 0;
            busy = true; dragPointer = null;
            portraitScale.FreezeZoom(); ResetIdleHint();
            noticeUntil = 0;
            if (notice != null) notice.transform.parent.gameObject.SetActive(false);
            fanToolButton.interactable = false;
            TickLevelClock(false);
            try
            {
                fanRoot = Rect("Fan Effects", effects, Vector2.zero, DesignSize);
                PrepareFanFlights();
                PrepareFanVisuals();
                fanRoutine = StartCoroutine(AnimateFanReturn());
            }
            catch (Exception error)
            {
                Debug.LogWarning("Could not prepare fan presentation: " + error.Message, this);
                CleanupFanReturn();
                ShowNotice("Fan is unavailable. Please try again.");
            }
        }
        private void PrepareFanFlights()
        {
            var bounds = MagnetViewport();
            foreach (var item in fanPlan.Items)
            {
                var slot = Array.IndexOf(displayedStashItems, item);
                if (slot < 0 || slot >= stashIcons.Length || stashIcons[slot] == null) throw new InvalidOperationException("Missing reserved stash source.");
                var source = stashIcons[slot]; var original = boardItems[item];
                var from = MagnetPoint(source.rectTransform); var destination = MagnetPoint(original.rectTransform);
                var offscreen = !bounds.Contains(destination);
                var size = original.rectTransform.sizeDelta; var sourceScale = ScaleInEffects(source.rectTransform);
                var fit = Mathf.Min(source.rectTransform.sizeDelta.x * Mathf.Abs(sourceScale.x) / Mathf.Max(1, size.x),
                    source.rectTransform.sizeDelta.y * Mathf.Abs(sourceScale.y) / Mathf.Max(1, size.y));
                var tail = Picture("Return Swirl", fanRoot, fanSwirlSprite, from, new Vector2(90, 70), Color.white);
                var ghost = Picture("Returning Item " + item, fanRoot, original.sprite, from, size, Color.white);
                ghost.preserveAspect = original.preserveAspect;
                ghost.gameObject.SetActive(false); tail.gameObject.SetActive(false);
                fanFlights.Add(new FanFlight { Item = item, Source = source, Board = original, Ghost = ghost, Tail = tail,
                    From = from, To = offscreen ? ClampMagnetPoint(destination, bounds) : destination, Offscreen = offscreen,
                    FromScale = Vector3.one * fit, ToScale = ScaleInEffects(original.rectTransform),
                    ToRotation = Quaternion.Inverse(effects.rotation) * original.rectTransform.rotation });
            }
        }
        private void PrepareFanVisuals()
        {
            var origin = MagnetPoint(fanToolIcon.rectTransform);
            var target = MagnetPoint(storageTray);
            if (fanFlights.Count > 0)
            {
                target = Vector2.zero;
                foreach (var flight in fanFlights) target += flight.From;
                target /= fanFlights.Count;
            }
            var bounds = MagnetViewport();
            var safe = UnityEngine.Rect.MinMaxRect(bounds.xMin + 100, bounds.yMin + 100, bounds.xMax - 100, bounds.yMax - 100);
            var hover = ClampMagnetPoint(MagnetPoint((RectTransform)transform), safe);
            fanVisuals = new FanVisuals { Origin = origin, Target = target, Hover = hover,
                End = fanFlights.Count == 0 ? 1.45f : .95f + (fanFlights.Count - 1) * .12f + .85f + .25f };
            for (var i = 0; i < fanVisuals.Winds.Length; i++)
                fanVisuals.Winds[i] = Picture("Fan Gust " + (i + 1), fanRoot, fanWindSprite, origin, new Vector2(200, 60), new Color(1, 1, 1, 0));
            fanVisuals.Ring = Picture("Central Wind Ring", fanRoot, fanRingSprite, hover, new Vector2(340, 285), new Color(1, 1, 1, 0));
            for (var i = 0; i < fanVisuals.Links.Length; i++)
                fanVisuals.Links[i] = Picture("Wind Connection " + i, fanRoot, fanWindSprite, hover, new Vector2(150, 40), new Color(1, 1, 1, 0));
            fanVisuals.Fan = Rect("Flying Fan", fanRoot, origin, new Vector2(180, 180));
            fanVisuals.Body = Picture("Body", fanVisuals.Fan, fanBodySprite, Vector2.zero, new Vector2(136, 178), Color.white);
            fanVisuals.Body.preserveAspect = true;
            fanVisuals.Blade = Picture("Blade", fanVisuals.Fan, fanBladeSprite, new Vector2(4, 16), new Vector2(178, 178), Color.white);
            fanVisuals.Blade.preserveAspect = true;
            fanToolIcon.color = new Color(1, 1, 1, .35f);
        }
        private IEnumerator AnimateFanReturn()
        {
            var end = fanVisuals.End;
            while (true)
            {
                if (!IsReady || model.Status != LevelStatus.Playing || !ReferenceEquals(definition, model.Definition))
                {
                    fanRoutine = null;
                    CleanupFanReturn();
                    yield break;
                }
                if (!FanCanAdvance) { yield return null; continue; }
                var t = Mathf.Min(fanTime, end);
                SampleFanVisuals(t);
                for (var i = 0; i < fanFlights.Count; i++)
                {
                    var flight = fanFlights[i]; var start = .95f + i * .12f;
                    if (t < start) continue;
                    if (!flight.Started)
                    {
                        flight.Started = true;
                        flight.Source.gameObject.SetActive(false);
                        flight.Ghost.gameObject.SetActive(true);
                    }
                    var progress = Mathf.Clamp01((t - start) / .85f);
                    SampleFanFlight(flight, progress, i);
                    if (progress >= 1 && !flight.Landed)
                    {
                        flight.Landed = true;
                        flight.Ghost.gameObject.SetActive(false);
                        flight.Tail.gameObject.SetActive(false);
                        // Preview the original renderer in its true board sibling order before atomic commit.
                        flight.Board.gameObject.SetActive(true);
                        SetCourtyardShadowVisible(flight.Item, true);
                    }
                }
                if (t >= end) break;
                fanTime = Mathf.Min(end, fanTime + Mathf.Min(Time.unscaledDeltaTime, .1f));
                yield return null;
            }
            fanCommitted = this.SendCommand<bool>(new CompleteFanReturnCommand(fanPlan));
            fanRoutine = null;
            var completed = fanCommitted;
            CleanupFanReturn();
            if (!completed) ShowNotice("Fan could not finish. Please try again.");
        }
        private void SampleFanVisuals(float t)
        {
            var v = fanVisuals;
            var travel = Mathf.SmoothStep(0, 1, Mathf.Clamp01(t / .4f));
            var returnProgress = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - (v.End - .25f)) / .25f));
            var position = Vector2.Lerp(v.Origin, v.Hover, travel) + Vector2.right * (70 * Mathf.Sin(travel * Mathf.PI));
            position = Vector2.Lerp(position, v.Origin, returnProgress);
            v.Fan.anchoredPosition = position;
            var heroScale = t < .4f ? Mathf.Lerp(.75f, 1.6f, travel) : Mathf.Lerp(1.6f, 1.15f, Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .55f) / .25f)));
            v.Fan.localScale = Vector3.one * Mathf.Lerp(heroScale, .3f, returnProgress);
            var fade = 1 - returnProgress;
            v.Body.color = v.Blade.color = new Color(1, 1, 1, fade);
            var spin = t < .4f ? 900 * t * t : 144 + (t - .4f) * 1200;
            if (t > v.End - .35f) spin -= Mathf.Pow(t - (v.End - .35f), 2) * 1100;
            v.Blade.rectTransform.localRotation = Quaternion.Euler(0, 0, -spin);
            var charge = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .35f) / .3f));
            v.Ring.rectTransform.anchoredPosition = v.Hover + new Vector2(4, 16);
            v.Ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(.55f, 1.1f, charge);
            v.Ring.rectTransform.localRotation = Quaternion.Euler(0, 0, -t * 75);
            v.Ring.color = new Color(1, 1, 1, charge * fade * .5f);
            var connect = Mathf.SmoothStep(0, 1, Mathf.Clamp01((t - .65f) / .3f));
            var control = (v.Hover + v.Target) * .5f + Vector2.right * 150;
            for (var i = 0; i < v.Links.Length; i++)
            {
                var u = (i + .5f) / v.Links.Length;
                var path = (1-u)*(1-u)*v.Hover + 2*(1-u)*u*control + u*u*v.Target;
                var tangent = Vector2.Lerp(control-v.Hover, v.Target-control, u);
                v.Links[i].rectTransform.anchoredPosition = path;
                v.Links[i].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg);
                v.Links[i].color = new Color(1,1,1,connect * fade * .13f * Mathf.Clamp01((connect-u)*6));
            }
            for (var i = 0; i < v.Winds.Length; i++)
            {
                var from = v.Target + new Vector2((i - 1) * 30, -50);
                var to = v.Target + new Vector2((i - 1) * 55, 165);
                var direction = to - from;
                var flow = Mathf.Repeat(Mathf.Max(0, t - .95f) * 2 + i * .28f, 1);
                v.Winds[i].rectTransform.anchoredPosition = Vector2.Lerp(from, to, flow);
                v.Winds[i].rectTransform.sizeDelta = new Vector2(100 + 50 * flow, 38 + 22 * flow);
                v.Winds[i].rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
                v.Winds[i].color = new Color(1, 1, 1, fade * Mathf.Clamp01((t - .85f) / .2f) * Mathf.Sin(flow * Mathf.PI) * .5f);
            }
        }
        private static void SampleFanFlight(FanFlight flight, float progress, int index)
        {
            if (flight.Landed) return;
            var lift = Mathf.Clamp01(progress / .22f);
            var travel = Mathf.Clamp01((progress - .22f) / .78f);
            var eased = Mathf.SmoothStep(0, 1, travel);
            var raised = flight.From + Vector2.up * 55;
            var control = (raised + flight.To) * .5f + new Vector2(index % 2 == 0 ? 80 : -80, 60);
            var position = progress < .22f ? Vector2.Lerp(flight.From, raised, lift) + Vector2.right * (5 * Mathf.Sin(lift * Mathf.PI * 3)) :
                (1 - eased) * (1 - eased) * raised + 2 * (1 - eased) * eased * control + eased * eased * flight.To;
            flight.Ghost.rectTransform.anchoredPosition = position;
            flight.Ghost.rectTransform.localScale = Vector3.Lerp(flight.FromScale, flight.ToScale, eased) * (1 + .06f * Mathf.Sin(progress * Mathf.PI));
            flight.Ghost.rectTransform.localRotation = Quaternion.Slerp(Quaternion.identity, flight.ToRotation, eased) * Quaternion.Euler(0, 0, 22 * Mathf.Sin(progress * Mathf.PI * 2) * (1 - travel));
            var fade = flight.Offscreen ? 1 - Mathf.Clamp01((travel - .8f) / .2f) : 1;
            flight.Ghost.color = new Color(1, 1, 1, fade);
            var tangent = Vector2.Lerp(control - raised, flight.To - control, eased).normalized;
            flight.Tail.gameObject.SetActive(progress > .22f && progress < 1);
            flight.Tail.rectTransform.anchoredPosition = position - tangent * 35;
            flight.Tail.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
            flight.Tail.color = new Color(1, 1, 1, Mathf.Sin(travel * Mathf.PI) * .65f * fade);
        }
        private void StopFanReturn()
        {
            if (fanRoutine != null) StopCoroutine(fanRoutine);
            fanRoutine = null;
            CleanupFanReturn();
        }
        private void CleanupFanReturn()
        {
            var hadPresentation = FanPresentationRunning || fanPlan != null;
            if (fanPlan != null && !fanCommitted) this.SendCommand(new CancelFanReturnCommand(fanPlan));
            if (fanRoot != null) Destroy(fanRoot.gameObject);
            fanRoot = null; fanVisuals = null; fanFlights.Clear(); fanPlan = null; fanCommitted = false;
            foreach (var basket in spineBaskets) basket?.SetPaused(false);
            if (fanToolIcon != null) fanToolIcon.color = Color.white;
            if (fanToolButton != null) fanToolButton.interactable = true;
            if (hadPresentation)
            {
                busy = false;
                if (IsReady && ReferenceEquals(definition, model.Definition)) RenderState();
                RefreshLevelInput();
            }
        }
    }
}
