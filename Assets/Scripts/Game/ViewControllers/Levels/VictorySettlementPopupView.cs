using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class VictorySettlementPopupView : ClutterHuntController
    {
        public const string ResourceKey = "Prefabs/UI/Popups/VictorySettlementPopup";
        [SerializeField] private RectTransform content, backdrop, celebration, settlement;
        [SerializeField] private Image[] stars;
        [SerializeField] private Text time;
        [SerializeField] private Button advance, continueButton;
        private Canvas canvas;
        private RectTransform root;
        private CanvasGroup input;
        private Action continueAction;
        private Func<bool> canAct;
        private Coroutine entrance, starEntrance;
        private Vector3[] starScales;
        private int earnedStars;
        private const float StarLeadIn=.12f, StarStagger=.22f, StarDuration=.48f;
        private int phase, settlementFrame;
        private bool initialized;
        private Rect lastPixels, lastSafe;
        private Vector3 lastScale, lastPosition;
        public bool IsVisible => gameObject.activeSelf;
        public bool IsSettlement => phase == 2;

        internal void Initialize(Action onContinue, Func<bool> allowInput)
        {
            if (initialized) return;
            canvas = GetComponentInParent<Canvas>();
            if (content == null || backdrop == null || celebration == null || settlement == null ||
                time == null || advance == null || continueButton == null || canvas == null ||
                stars == null || stars.Length != 3 || Array.Exists(stars, star => star == null || star.sprite == null))
                throw new InvalidOperationException("Incomplete victory popup bindings.");
            root = (RectTransform)transform;
            input = GetComponent<CanvasGroup>();
            if (input == null) throw new InvalidOperationException("Victory popup CanvasGroup is missing.");
            continueAction = onContinue; canAct = allowInput;
            advance.onClick.AddListener(Advance);
            continueButton.onClick.AddListener(Continue);
            UiMotion.BindButton(continueButton);
            starScales = new Vector3[stars.Length];
            for (var i=0;i<stars.Length;i++) starScales[i]=stars[i].rectTransform.localScale;
            InitializeCoinReward();
            InitializeCelebrationVideo();
            initialized = true;
        }
        internal void Show(double seconds, int count)
        {
            if (!initialized) throw new InvalidOperationException("Initialize victory popup before opening.");
            var whole = (long)Math.Floor(Math.Max(0, seconds));
            time.text = (whole / 60).ToString() + ":" + (whole % 60).ToString("00");
            CancelStarEntrance();
            earnedStars=Mathf.Clamp(count,0,stars.Length);
            for (var i = 0; i < stars.Length; i++) stars[i].gameObject.SetActive(i < earnedStars);
            var first = phase == 0;
            if (first) phase = 1;
            gameObject.SetActive(true); transform.SetAsLastSibling(); Fit(true);
            celebration.gameObject.SetActive(phase == 1); settlement.gameObject.SetActive(phase == 2);
            CancelEntrance();
            if (phase==1)
                for (var i=0;i<earnedStars;i++) stars[i].rectTransform.localScale=Vector3.zero;
            if (phase == 1)
            {
                if (!BeginCelebrationVideo())
                {
                    if (fallbackLogo != null) fallbackLogo.SetActive(true);
                    if (first) entrance = StartCoroutine(Pop(celebration, true));
                }
            }
            RefreshInteraction();
        }
        private bool CanAct => initialized && isActiveAndEnabled && canAct != null && canAct();
        private void Advance()
        {
            if (!CanAct || phase != 1) return;
            StopCelebrationVideo();
            CancelEntrance(); phase = 2; settlementFrame = Time.frameCount;
            celebration.gameObject.SetActive(false); settlement.gameObject.SetActive(true);
            entrance = StartCoroutine(Pop(settlement, false));
            starEntrance = StartCoroutine(RevealStars()); RefreshInteraction();
        }
        private void Continue()
        {
            if (CanAct && phase == 2 && Time.frameCount > settlementFrame) continueAction?.Invoke();
        }
        internal void RefreshInteraction()
        {
            if (!initialized) return;
            input.interactable = CanAct;
            continueButton.interactable = CanAct && phase == 2 && Time.frameCount > settlementFrame;
        }
        private void Update() { RefreshInteraction(); TickCelebrationVideo(); }
        private void LateUpdate() { if (initialized) Fit(false); }
        internal void HideForOwner() { gameObject.SetActive(false); }
        internal void ResetRound() { phase = 0; ResetCoinRewardPresentation(); HideForOwner(); }
        private void CancelEntrance()
        {
            if (entrance != null) StopCoroutine(entrance);
            entrance = null; celebration.localScale = settlement.localScale = Vector3.one;
        }
        private IEnumerator Pop(RectTransform target, bool logo)
        {
            var duration = logo ? .65f : .3f;
            var elapsed = 0f;
            target.localScale = Vector3.one * .85f;
            while (elapsed < duration)
            {
                yield return null;
                elapsed += Time.unscaledDeltaTime;
                var t = Mathf.Clamp01(elapsed / duration);
                float factor;
                if (logo)
                    factor = t < .45f ? Mathf.Lerp(.85f, 1.15f, Smooth(t / .45f)) :
                        t < .75f ? Mathf.Lerp(1.15f, .95f, Smooth((t - .45f) / .3f)) : Mathf.Lerp(.95f, 1, Smooth((t - .75f) / .25f));
                else factor = t < .65f ? Mathf.Lerp(.85f, 1.05f, Smooth(t / .65f)) : Mathf.Lerp(1.05f, 1, Smooth((t - .65f) / .35f));
                target.localScale = Vector3.one * factor;
            }
            target.localScale = Vector3.one; entrance = null;
        }
        private IEnumerator RevealStars()
        {
            if(rewardAudio!=null)rewardAudio.PlayStarReward(earnedStars);
            var elapsed=0f;
            var duration=StarLeadIn+Mathf.Max(0,earnedStars-1)*StarStagger+StarDuration;
            while(elapsed<duration)
            {
                for(var i=0;i<earnedStars;i++)
                {
                    var t=Mathf.Clamp01((elapsed-StarLeadIn-i*StarStagger)/StarDuration);
                    var factor=t<.5f?Mathf.Lerp(0,1.2f,Smooth(t/.5f)):
                        t<.72f?Mathf.Lerp(1.2f,.9f,Smooth((t-.5f)/.22f)):
                        t<.88f?Mathf.Lerp(.9f,1.04f,Smooth((t-.72f)/.16f)):
                        Mathf.Lerp(1.04f,1,Smooth((t-.88f)/.12f));
                    stars[i].rectTransform.localScale=starScales[i]*factor;
                }
                yield return null;
                elapsed+=Time.unscaledDeltaTime;
            }
            RestoreStarScales();starEntrance=null;
        }
        private void RestoreStarScales()
        {
            for(var i=0;i<stars.Length;i++) stars[i].rectTransform.localScale=starScales[i];
        }
        private void CancelStarEntrance()
        {
            if(rewardAudio!=null)rewardAudio.StopStarReward();
            if(starEntrance!=null)StopCoroutine(starEntrance);
            starEntrance=null;RestoreStarScales();
        }
        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        private void Fit(bool force)
        {
            var pixels = canvas.pixelRect; var safe = UnityEngine.Device.Screen.safeArea;
            var scale = root.lossyScale; var position = root.position;
            if (!force && pixels == lastPixels && safe == lastSafe && scale == lastScale && position == lastPosition) return;
            if (pixels.width <= 0 || pixels.height <= 0) return;
            lastPixels = pixels; lastSafe = safe; lastScale = scale; lastPosition = position;
            var canvasRect = (RectTransform)canvas.transform;
            var parent = (RectTransform)backdrop.parent;
            var min = (Vector2)parent.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.min));
            var max = (Vector2)parent.InverseTransformPoint(canvasRect.TransformPoint(canvasRect.rect.max));
            backdrop.anchoredPosition = (min + max) * .5f;
            backdrop.sizeDelta = max - min - Vector2.Scale(parent.rect.size, backdrop.anchorMax - backdrop.anchorMin);
            var safeMin = Vector2.Max(pixels.min, safe.min); var safeMax = Vector2.Min(pixels.max, safe.max);
            if (safeMax.x <= safeMin.x || safeMax.y <= safeMin.y) { safeMin = pixels.min; safeMax = pixels.max; }
            Vector2 lower, upper;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safeMin, camera, out lower) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(root, safeMax, camera, out upper)) return;
            var available = upper - lower;
            content.localScale = Vector3.one * Mathf.Min(available.x / 498f, available.y / 1080f);
            content.anchoredPosition = (lower + upper) * .5f;
            if(rewardWallet!=null)rewardWallet.anchoredPosition=new Vector2(lower.x+120f,upper.y-102f);
        }
        private void OnDisable() { if (initialized) { StopCelebrationVideo(); CancelEntrance(); CancelStarEntrance(); CancelCoinReward(); } }
        private void OnDestroy() { DisposeCelebrationVideo(); DisposeCoinReward(); continueAction = null; canAct = null; }
    }
}
