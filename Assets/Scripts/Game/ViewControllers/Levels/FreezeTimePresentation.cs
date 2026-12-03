// Reused from ARROWFALL LevelFreezePresentation; see freeze-time-tool Feature Spec for provenance.
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    internal sealed class FreezeTimePresentation
    {
        public const float LaunchSeconds = LevelSystem.FreezeLaunchSeconds;
        private readonly RectTransform viewport;
        private const float ThawSeconds = 0.4f;
        private readonly RectTransform screen;
        private readonly RectTransform hud;
        private readonly Transform countdownParent;
        private readonly int countdownSibling;
        private readonly Image source;
        private readonly RectTransform clockLayer;
        private readonly Image plate;
        private readonly Image clock;
        private readonly FreezeFrostGraphic frost;
        private readonly Image flyer;
        private readonly Image flash;
        private readonly Image progressBack;
        private readonly Image progress;
        private readonly Image[] snow = new Image[36];
        private readonly AudioSource audio;
        private readonly AudioClip impact;
        private readonly AudioClip thaw;
        private float hold;
        private float thawAge;
        private bool arrived;
        private bool thawing;

        public bool IsPlaying { get; private set; }
        public bool HasArrived => arrived;

        public FreezeTimePresentation(RectTransform host, RectTransform hud, RectTransform viewport, Image source, Sprite plateSprite,
            Sprite clockSprite, Sprite edgeSprite, Sprite snowSprite, Sprite flashSprite, AudioClip impact, AudioClip thaw)
        {
            this.hud = hud;
            countdownParent = hud.parent;
            countdownSibling = hud.GetSiblingIndex();
            this.viewport = viewport;
            this.source = source;
            this.impact = impact;
            this.thaw = thaw;
            screen = NewRect(host, "Frozen Watch Effects");
            screen.anchorMin = Vector2.zero;
            screen.anchorMax = Vector2.one;
            screen.sizeDelta = Vector2.zero;
            screen.SetAsFirstSibling();
            frost = NewRect(screen, "Screen Frost").gameObject.AddComponent<FreezeFrostGraphic>();
            frost.sprite = edgeSprite;
            frost.raycastTarget = false;
            frost.rectTransform.anchorMin = Vector2.zero;
            frost.rectTransform.anchorMax = Vector2.one;
            frost.rectTransform.sizeDelta = Vector2.zero;
            for (int i = 0; i < snow.Length; i++) snow[i] = NewImage(screen, "Snow", snowSprite);
            flash = NewImage(screen, "Impact Snowflake", flashSprite);
            flyer = NewImage(screen, "Flying Frozen Watch", source.sprite);
            flyer.preserveAspect = true;
            audio = host.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;

            clockLayer = NewRect(hud, "Frozen Watch HUD");
            clockLayer.anchorMin = Vector2.zero;
            clockLayer.anchorMax = Vector2.one;
            clockLayer.sizeDelta = Vector2.zero;
            plate = NewImage(clockLayer, "Clock Backplate", plateSprite);
            plate.rectTransform.anchoredPosition = new Vector2(20, 0);
            plate.rectTransform.sizeDelta = new Vector2(220, 53);
            plate.type = Image.Type.Sliced;
            plate.fillCenter = false;
            plate.pixelsPerUnitMultiplier = 12f;
            clock = NewImage(clockLayer, "Iced Pocket Watch", clockSprite);
            clock.preserveAspect = true;
            clock.rectTransform.anchoredPosition = new Vector2(-78, 0);
            clock.rectTransform.sizeDelta = new Vector2(49, 54);
            progressBack = NewImage(clockLayer, "Freeze Progress Track", null);
            progressBack.rectTransform.anchoredPosition = new Vector2(20, -27);
            progressBack.rectTransform.sizeDelta = new Vector2(180, 5);
            progress = NewImage(progressBack.rectTransform, "Freeze Progress Fill", null);
            progress.rectTransform.anchorMin = Vector2.zero;
            progress.rectTransform.anchorMax = Vector2.one;
            progress.rectTransform.sizeDelta = new Vector2(-4f, -3f);
            Reset();
        }

        public void Begin(float holdSeconds)
        {
            Reset();
            RefreshScreenBounds();
            hold = holdSeconds;
            IsPlaying = true;
            // Reuse the registered Effects host; keep the entire timer above the screen ice.
            hud.SetParent(screen.parent, true);
            hud.SetSiblingIndex(screen.GetSiblingIndex() + 1);
            screen.gameObject.SetActive(true);
            flyer.gameObject.SetActive(true);
            SampleFlight(0f);
        }

        public void Sample(float remaining, float delta, bool soundEnabled)
        {
            RefreshScreenBounds();
            if (remaining > hold)
            {
                SampleFlight(1f - (remaining - hold) / LaunchSeconds);
                return;
            }

            if (!arrived)
            {
                arrived = true;
                flyer.gameObject.SetActive(false);
                clockLayer.gameObject.SetActive(true);
                frost.gameObject.SetActive(true);
                flash.gameObject.SetActive(true);
                foreach (Image flake in snow) flake.gameObject.SetActive(true);
                if (soundEnabled && remaining > 0f) Play(impact);
            }

            if (remaining <= 0f)
            {
                if (!thawing)
                {
                    thawing = true;
                    if (soundEnabled) Play(thaw);
                }
                else thawAge += delta;
            }

            float strength = 1f - Mathf.Clamp01(thawAge / ThawSeconds);
            SampleIce(hold - remaining, Mathf.Clamp01(remaining / hold), strength);
            if (strength <= 0f) Hide();
        }

        private void SampleFlight(float fraction)
        {
            float elapsed = Mathf.Clamp01(fraction) * LaunchSeconds;
            Vector2 start = screen.InverseTransformPoint(source.rectTransform.position);
            Vector2 end = screen.InverseTransformPoint(clock.rectTransform.position);
            float shortSide = Mathf.Min(screen.rect.width, screen.rect.height);
            float direction = Mathf.Sign(start.y - end.y);
            Vector2 show = new Vector2(0f, -shortSide * .09f * direction);
            float rise = Mathf.Clamp01(elapsed / .32f);
            float flight = Mathf.Clamp01((elapsed - .75f) / .65f);
            float lift = 1f - Mathf.Pow(1f - rise, 3f);
            float travel = flight * flight * (3f - 2f * flight);
            Vector2 point = Vector2.Lerp(Vector2.Lerp(start, show, lift), end, travel);
            point.x += Mathf.Sin(travel * Mathf.PI) * shortSide * .15f;
            Vector2 sourceSize = screen.InverseTransformVector(source.rectTransform.TransformVector(source.rectTransform.rect.size));
            Vector2 clockSize = screen.InverseTransformVector(clock.rectTransform.TransformVector(clock.rectTransform.rect.size));
            Vector2 popupSize = Vector2.one * (shortSide * .26f);
            float shakeEnvelope = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .32f) / .06f)) *
                (1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - .65f) / .1f)));
            float shake = Mathf.Sin((elapsed - .32f) * Mathf.PI * 7f) * shakeEnvelope;
            point += new Vector2(shake * 3f, Mathf.Sin(elapsed * Mathf.PI * 8f) * .6f * shakeEnvelope);
            flyer.rectTransform.anchoredPosition = point;
            flyer.rectTransform.sizeDelta = Vector2.Lerp(Vector2.Lerp(sourceSize, popupSize, lift), clockSize, travel);
            flyer.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -17f * Mathf.Sin(travel * Mathf.PI) + shake * 3.5f);
            flyer.rectTransform.localScale = Vector3.one * (1 + Mathf.Sin(elapsed * Mathf.PI * 6f) * .01f * shakeEnvelope);
        }

        private void SampleIce(float age, float fraction, float strength)
        {
            float bloom = Mathf.SmoothStep(0, 1, Mathf.Clamp01(age / .15f));
            frost.Reveal = age / .7f;
            frost.color = new Color(1f, 1f, 1f, .78f * strength * bloom);
            plate.color = new Color(1f, 1f, 1f, strength);
            clock.color = plate.color;
            Vector2 baseClock = new Vector2(-78, 0);
            clock.rectTransform.anchoredPosition = baseClock + Vector2.right *
                (Mathf.Sin(age * 66f) * 7f * (1f - Mathf.Clamp01(age / .29f)));
            progressBack.color = new Color(.01f, .08f, .2f, .95f * strength);
            progress.color = new Color(.53f, .91f, 1f, strength);
            progress.rectTransform.anchorMax = new Vector2(fraction, 1f);
            progress.enabled = fraction > .025f;

            Vector2 hit = screen.InverseTransformPoint(clock.rectTransform.position);
            float flashT = Mathf.Clamp01(age / .39f);
            float shortSide = Mathf.Min(screen.rect.width, screen.rect.height);
            flash.rectTransform.anchoredPosition = hit;
            flash.rectTransform.sizeDelta = Vector2.one * shortSide * Mathf.Lerp(.06f, .30f, flashT);
            Color flashTint = Color.Lerp(new Color(1f, .88f, .67f), new Color(.68f, .91f, 1f), Mathf.Clamp01(age / .14f));
            flashTint.a = Mathf.Pow(1f - flashT, 1.4f) * Mathf.Clamp01(age / .055f);
            flash.color = flashTint;

            SampleSnow(age, strength, hit, shortSide);
        }

        private void SampleSnow(float age, float strength, Vector2 hit, float shortSide)
        {
            for (int i = 0; i < snow.Length; i++)
            {
                int depth = i % 3;
                float seed = (i + 1) * .618034f;
                float lane = Mathf.Repeat((i + 1) * .7548777f, 1f);
                float speed = .045f + depth * .025f + (i % 4) * .006f;
                float phase = Mathf.Repeat(seed + age * speed, 1f);
                // Most flakes skirt the sides, with a lighter population across the board.
                float x = i % 4 == 0 ? (lane - .5f) * .94f :
                    i % 2 == 0 ? -.48f + lane * .23f : .25f + lane * .23f;
                float sway = Mathf.Sin(age * (.7f + depth * .2f) + seed * 6.28f) * (.009f + depth * .005f);
                Vector2 point = new Vector2((x + sway) * screen.rect.width, (.56f - phase * 1.12f) * screen.rect.height);
                float bloom = Mathf.SmoothStep(0f, 1f, age / .14f);
                float appear = (.46f + depth * .19f) * bloom *
                    Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(phase / .12f)) *
                    (1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((phase - .88f) / .12f)));

                // Keep the reused arrival burst, then ease into the continuous falling lanes.
                if (age < .9f)
                {
                    float burst = Mathf.Clamp01(age / .56f);
                    float angle = seed * 8.9f;
                    Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    Vector2 burstPoint = hit + ray * shortSide * (.012f + .28f * burst);
                    float settle = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - .4f) / .5f));
                    point = Vector2.Lerp(burstPoint, point, settle);
                    appear = Mathf.Lerp(Mathf.Sin(burst * Mathf.PI) * .9f, appear, settle);
                }

                float fall = 1f - strength;
                if (thawing) point += new Vector2(Mathf.Sin(seed * 8.9f) * 35f, -110f) * fall * fall;
                Image flake = snow[i];
                flake.rectTransform.anchoredPosition = point;
                flake.rectTransform.sizeDelta = Vector2.one * shortSide * (.014f + depth * .009f + (i % 5) * .0015f);
                flake.rectTransform.localRotation = Quaternion.Euler(0f, 0f,
                    i * 37f + age * (12f + depth * 11f) * (i % 2 == 0 ? 1f : -1f) + fall * 70f);
                Color tint = Color.Lerp(new Color(.65f, .86f, 1f), new Color(.94f, .99f, 1f), depth * .5f);
                tint.a = Mathf.Clamp01(appear) * strength;
                flake.color = tint;
            }
        }

        public void SetAudioPaused(bool paused)
        {
            if (!audio) return;
            if (paused) audio.Pause();
            else audio.UnPause();
        }

        public void MuteAudio()
        {
            if (audio) audio.Stop();
        }

        private void Play(AudioClip clip)
        {
            if (!audio || clip == null) return;
            audio.clip = clip;
            audio.Play();
        }

        public void Reset()
        {
            Hide();
            MuteAudio();
            arrived = false;
            thawing = false;
            thawAge = 0f;
            if (!screen) return;
            frost.Reveal = 0;
            frost.gameObject.SetActive(false);
            flyer.gameObject.SetActive(false);
            flash.gameObject.SetActive(false);
            foreach (Image flake in snow) flake.gameObject.SetActive(false);
        }

        private void Hide()
        {
            IsPlaying = false;
            if (screen) screen.gameObject.SetActive(false);
            if (clockLayer) clockLayer.gameObject.SetActive(false);
            if (hud && countdownParent && hud.parent != countdownParent)
            {
                hud.SetParent(countdownParent, true);
                hud.SetSiblingIndex(countdownSibling);
            }
        }

        public void Dispose()
        {
            Reset();
            if (screen) Object.Destroy(screen.gameObject);
            if (clockLayer) Object.Destroy(clockLayer.gameObject);
            if (audio) Object.Destroy(audio);
        }

        private void RefreshScreenBounds()
        {
            // Effects is safe-area hosted, but the screen ice must hug the physical viewport.
            var parent = (RectTransform)screen.parent;
            var min = (Vector2)parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
            var max = (Vector2)parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
            screen.anchorMin = screen.anchorMax = Vector2.one * .5f;
            screen.anchoredPosition = (min + max) * .5f;
            screen.sizeDelta = max - min;
        }

        private static RectTransform NewRect(RectTransform parent, string name)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image NewImage(RectTransform parent, string name, Sprite sprite)
        {
            Image image = NewRect(parent, name).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            return image;
        }
    }
}
