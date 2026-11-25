using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace ClutterHunt
{
    public sealed partial class VictorySettlementPopupView
    {
        [SerializeField] private VideoPlayer logoVideo, charactersVideo;
        [SerializeField] private RawImage logoVideoImage, charactersVideoImage;
        private VideoPlayer[] celebrationPlayers;
        private RawImage[] celebrationImages;
        private RenderTexture[] celebrationTextures;
        private GameObject fallbackLogo;
        private Coroutine videoPreparation;
        private bool videoFailed, videoPaused;
        private bool videoFocused = true;

        private void InitializeCelebrationVideo()
        {
            fallbackLogo = celebration.Find("Logo")?.gameObject;
            celebrationPlayers = new[] { charactersVideo, logoVideo };
            celebrationImages = new[] { charactersVideoImage, logoVideoImage };
            celebrationTextures = new RenderTexture[2];
            foreach (var player in celebrationPlayers)
            {
                if (player == null) continue;
                player.errorReceived += OnCelebrationVideoError;
                player.loopPointReached += OnCelebrationVideoFinished;
            }
        }

        private bool BeginCelebrationVideo()
        {
            StopCelebrationVideo();
            for (var i = 0; i < celebrationPlayers.Length; i++)
            {
                if (celebrationPlayers[i] == null || celebrationImages[i] == null || celebrationPlayers[i].clip == null)
                    return false;
            }
            if (videoPaused || !videoFocused) return false;
            if (fallbackLogo != null) fallbackLogo.SetActive(false);
            videoPreparation = StartCoroutine(PrepareCelebrationVideos());
            return true;
        }

        private IEnumerator PrepareCelebrationVideos()
        {
            for (var i = 0; i < celebrationPlayers.Length; i++)
            {
                var player = celebrationPlayers[i];
                var clip = player.clip;
                if (celebrationTextures[i] == null)
                {
                    celebrationTextures[i] = new RenderTexture((int)clip.width, (int)clip.height, 0,
                        RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                    celebrationTextures[i].name = "Victory " + clip.name;
                }
                var texture = celebrationTextures[i];
                texture.Create();
                var previous = RenderTexture.active;
                RenderTexture.active = texture;
                GL.Clear(true, true, Color.clear);
                RenderTexture.active = previous;
                player.renderMode = VideoRenderMode.RenderTexture;
                player.targetTexture = texture;
                player.playOnAwake = false;
                player.isLooping = false;
                player.waitForFirstFrame = true;
                player.timeUpdateMode = VideoTimeUpdateMode.UnscaledGameTime;
                player.audioOutputMode = VideoAudioOutputMode.None;
                celebrationImages[i].texture = texture;
                celebrationImages[i].gameObject.SetActive(false);
                player.Prepare();
            }
            var deadline = Time.realtimeSinceStartup + 3f;
            while (!videoFailed && (!logoVideo.isPrepared || !charactersVideo.isPrepared) && Time.realtimeSinceStartup < deadline)
                yield return null;

            videoPreparation = null;
            if (videoFailed || !logoVideo.isPrepared || !charactersVideo.isPrepared)
            {
                RestoreCelebrationLogo();
                yield break;
            }
            // Both decoders start in the same frame, using unscaled presentation time.
            for (var i = 0; i < celebrationPlayers.Length; i++)
            {
                celebrationImages[i].gameObject.SetActive(true);
                celebrationPlayers[i].Play();
            }
        }

        private void OnCelebrationVideoFinished(VideoPlayer player)
        {
            // Retain the final Logo texture. The Characters' last frame is transparent.
            player.Pause();
        }

        private void OnCelebrationVideoError(VideoPlayer player, string message)
        {
            videoFailed = true;
            Debug.LogWarning("Victory video unavailable: " + message, this);
        }

        private void TickCelebrationVideo()
        {
            if (videoFailed && phase == 1 && videoPreparation == null)
                RestoreCelebrationLogo();
        }

        private void RestoreCelebrationLogo()
        {
            StopCelebrationVideo();
            if (fallbackLogo != null) fallbackLogo.SetActive(true);
        }

        private void StopCelebrationVideo()
        {
            if (videoPreparation != null) StopCoroutine(videoPreparation);
            videoPreparation = null;
            videoFailed = false;
            if (celebrationPlayers == null) return;
            for (var i = 0; i < celebrationPlayers.Length; i++)
            {
                if (celebrationPlayers[i] != null)
                {
                    celebrationPlayers[i].Stop();
                    celebrationPlayers[i].targetTexture = null;
                }
                if (celebrationImages[i] != null)
                {
                    celebrationImages[i].gameObject.SetActive(false);
                    celebrationImages[i].texture = null;
                }
                if (celebrationTextures[i] != null) celebrationTextures[i].Release();
            }
        }

        private void RefreshVideoSuspension()
        {
            if (!initialized || !isActiveAndEnabled || phase != 1) return;
            if (videoPaused || !videoFocused) RestoreCelebrationLogo();
            else BeginCelebrationVideo();
        }

        private void OnApplicationPause(bool paused)
        {
            videoPaused = paused;
            RefreshVideoSuspension();
        }
#if !UNITY_EDITOR
        private void OnApplicationFocus(bool focused)
        {
            videoFocused = focused;
            RefreshVideoSuspension();
        }
#endif
        private void DisposeCelebrationVideo()
        {
            StopCelebrationVideo();
            if (celebrationPlayers == null) return;
            for (var i = 0; i < celebrationPlayers.Length; i++)
            {
                if (celebrationPlayers[i] != null)
                {
                    celebrationPlayers[i].errorReceived -= OnCelebrationVideoError;
                    celebrationPlayers[i].loopPointReached -= OnCelebrationVideoFinished;
                }
                if (celebrationTextures[i] != null) Destroy(celebrationTextures[i]);
            }
        }
    }
}
