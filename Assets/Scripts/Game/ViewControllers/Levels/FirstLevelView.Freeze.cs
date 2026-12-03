using System;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private Button freezeToolButton;
        private bool freezeToolUnlocked;
        private Image freezeToolIcon;
        private Image freezeOriginalWatch;
        private UserSettingsModel freezeSettings;
        private FreezeTimePresentation freezePresentation;
        private float freezeVisualRemaining;

        private void BindFreezeTool(Button button, Image icon)
        {
            freezeToolButton = button;
            freezeToolUnlocked = button.interactable;
            freezeToolIcon = icon;
            freezeSettings = this.GetModel<UserSettingsModel>();
            button.onClick.AddListener(RequestTimeFreeze);
        }

        private bool FreezeCanAdvance => isActiveAndEnabled && IsReady && !BasketToolPresentationRunning && !applicationPaused && applicationFocused &&
            !GameplayModalOpen && model != null && model.Status == LevelStatus.Playing;

        private void RequestTimeFreeze()
        {
            if (!freezeToolUnlocked || freezeToolButton == null || !freezeToolButton.interactable) return;
            if (!FreezeCanAdvance || busy || FirstLevelTutorialActive || zoomTutorialRunning || viewportHudBlocked ||
                navigation.Loading.Value || (freezePresentation != null && freezePresentation.IsPlaying)) return;
            if (!EnsureFreezePresentation()) return;
            if (!this.SendCommand<bool>(new BeginLevelTimeFreezeCommand())) return;
            freezeToolButton.interactable = false;
            freezeVisualRemaining = (float)model.FreezeSecondsRemaining;
            freezePresentation.Begin(LevelSystem.FreezeHoldSeconds);
        }

        private bool EnsureFreezePresentation()
        {
            if (freezePresentation != null) return true;
            if (countdownLabel == null || freezeToolIcon == null) return false;
            var template = Resources.Load<GameObject>("Prefabs/UI/Effects/FreezeTime");
            if (template == null) { Debug.LogWarning("Missing freeze effect template.", this); return false; }
            try
            {
                var normalWatch = countdownLabel.transform.parent.Find("Stopwatch");
                freezeOriginalWatch = normalWatch == null ? null : normalWatch.GetComponent<Image>();
                var edge = template.transform.Find("Screen Frame").GetComponent<Image>().sprite;
                var timer = template.transform.Find("Countdown Frame").GetComponent<Image>().sprite;
                var snow = template.transform.Find("Snow").GetComponent<Image>().sprite;
                var impact = template.transform.Find("Impact").GetComponent<Image>().sprite;
                var hitSound = template.transform.Find("Impact Audio").GetComponent<AudioSource>().clip;
                var thawSound = template.transform.Find("Thaw Audio").GetComponent<AudioSource>().clip;
                if (edge == null || timer == null || snow == null || impact == null || hitSound == null || thawSound == null)
                    throw new InvalidOperationException("Incomplete freeze effect template.");
                freezePresentation = new FreezeTimePresentation(effects, (RectTransform)countdownLabel.transform.parent,
                    (RectTransform)transform, freezeToolIcon, timer, freezeToolIcon.sprite, edge, snow, impact, hitSound, thawSound);
                return true;
            }
            catch (Exception error) { Debug.LogWarning("Unable to prepare freeze effects: " + error.Message, this); return false; }
        }

        private void TickTimeFreeze()
        {
            if (freezePresentation == null || !freezePresentation.IsPlaying) return;
            if (model.Status != LevelStatus.Playing) { StopTimeFreeze(); return; }
            var active = FreezeCanAdvance;
            freezePresentation.SetAudioPaused(!active);
            if (!freezeSettings.Sound.Value) freezePresentation.MuteAudio();
            var delta = active ? Time.unscaledDeltaTime : 0f;
            // System-owned remaining time holds during modals/background; thaw is presentation-only.
            freezeVisualRemaining = (float)model.FreezeSecondsRemaining;
            freezePresentation.Sample(freezeVisualRemaining, delta, active && freezeSettings.Sound.Value);
            // Arrival activates the covering purple watch before the normal clock is hidden.
            if (freezeOriginalWatch != null) freezeOriginalWatch.enabled = !freezePresentation.HasArrived;
            if (!freezePresentation.IsPlaying)
            {
                if (freezeToolButton != null) freezeToolButton.interactable = freezeToolUnlocked;
                if (freezeOriginalWatch != null) freezeOriginalWatch.enabled = true;
            }
        }

        private void StopTimeFreeze()
        {
            if (model != null && model.FreezeSecondsRemaining > 0) this.SendCommand(new CancelLevelTimeFreezeCommand());
            freezePresentation?.Reset();
            if (freezeOriginalWatch != null) freezeOriginalWatch.enabled = true;
            freezeVisualRemaining = 0;
            if (freezeToolButton != null) freezeToolButton.interactable = freezeToolUnlocked;
        }

        private void DisposeTimeFreeze()
        {
            StopTimeFreeze();
            freezePresentation?.Dispose();
            freezePresentation = null;
        }
    }
}
