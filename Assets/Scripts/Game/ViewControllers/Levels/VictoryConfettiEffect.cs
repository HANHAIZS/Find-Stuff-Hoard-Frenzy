// Supplied by the user in 胜利结算彩带特效.zip; see Docs/Features/victory-settlement.md.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed class VictoryConfettiEffect : ClutterHuntController
    {
        private const int ArrowsBurstCount = 4;
        private const int ArrowsPiecesPerBurstPerSide = 20;
        private const int ArrowsMinimumPieceCount = ArrowsBurstCount * ArrowsPiecesPerBurstPerSide * 2;
        private const float ArrowsBurstIntervalSeconds = 0.16f;
        private const float ArrowsEmitterInset = 1f;
        private const float ArrowsConeHalfAngleDegrees = 8f;
        private const float ArrowsLeftEmitterAngleDegrees = 82f;
        private const float ArrowsRightEmitterAngleDegrees = 98f;
        private const float ArrowsMinimumDurationSeconds = 2.45f;
        private const float ArrowsMinimumGravity = 1100f;
        private const string GeneratedPieceNamePrefix = "ConfettiPiece_Auto_";
        private static readonly Color[] ArrowsPalette =
        {
            new Color(1f, 0.34f, 0.42f, 1f),
            new Color(1f, 0.82f, 0.18f, 1f),
            new Color(0.24f, 0.76f, 1f, 1f),
            new Color(0.36f, 0.92f, 0.48f, 1f),
            new Color(0.72f, 0.42f, 1f, 1f)
        };

        [SerializeField] private RectTransform mLayer;
        [SerializeField] private int mExpectedPieceCount = ArrowsMinimumPieceCount;
        [SerializeField] private float mDurationSeconds = 2.45f;
        [SerializeField] private float mGravity = 1200f;
        [SerializeField] private float mEdgePadding = ArrowsEmitterInset;
        [SerializeField] private Vector2 mPieceMinSize = new Vector2(16f, 16f);
        [SerializeField] private Vector2 mPieceMaxSize = new Vector2(32f, 32f);
        [SerializeField] private Sprite mConfettiSpriteBound;
        [SerializeField] private Color[] mColors =
        {
            new Color(1f, 0.34f, 0.42f, 1f),
            new Color(1f, 0.82f, 0.18f, 1f),
            new Color(0.24f, 0.76f, 1f, 1f),
            new Color(0.36f, 0.92f, 0.48f, 1f),
            new Color(0.72f, 0.42f, 1f, 1f)
        };

        private readonly List<ConfettiPiece> mPieces = new List<ConfettiPiece>(ArrowsMinimumPieceCount);
        private Coroutine mRoutine;
        private Sprite mConfettiSprite;
        private float mLastPieceEndAt;

        public int PieceCount => mPieces.Count;
        public float RemainingSeconds => IsPlaying ? Mathf.Max(0f, mLastPieceEndAt - Time.unscaledTime) : 0f;

        public bool IsPlaying { get; private set; }

        private void Awake()
        {
            CachePieces();
            HidePieces(false);
        }

        private void OnDisable()
        {
            Stop();
        }

        /// <summary>
        /// 播放 Arrows 风格胜利撒花：底部双发射器分批向内上方喷射 UI 粒子。
        /// </summary>
        public void Play()
        {
            CachePieces();
            Stop(false);
            if (mPieces.Count <= 0)
            {
                return;
            }

            gameObject.SetActive(true);
            transform.SetAsLastSibling();
            var rect = LayerRect();
            var width = Mathf.Max(1f, rect.rect.width > 1f ? rect.rect.width : Screen.width);
            var height = Mathf.Max(1f, rect.rect.height > 1f ? rect.rect.height : Screen.height);
            mLastPieceEndAt = Time.unscaledTime;
            for (var i = 0; i < mPieces.Count; i++)
            {
                ActivatePiece(mPieces[i], i, width, height);
                if (mPieces[i] != null)
                {
                    mLastPieceEndAt = Mathf.Max(mLastPieceEndAt, mPieces[i].StartedAt + mPieces[i].Lifetime);
                }
            }

            IsPlaying = true;
            mRoutine = StartCoroutine(PlayRoutine());
        }

        /// <summary>
        /// 停止当前撒花动画并隐藏所有碎片，弹窗关闭时可安全重复调用。
        /// </summary>
        public void Stop()
        {
            Stop(true);
        }

        /// <summary>
        /// 缓存子 Image 作为可复用碎片，并补足 Arrows 双发射器需要的粒子数量。
        /// </summary>
        public void CachePieces()
        {
            mPieces.Clear();
            var rect = LayerRect();
            var sprite = LoadConfettiSprite();
            var images = rect.GetComponentsInChildren<Image>(true);
            var targetCount = TargetPieceCount();
            for (var i = 0; i < images.Length && mPieces.Count < targetCount; i++)
            {
                var image = images[i];
                if (!image || image.transform == rect)
                {
                    continue;
                }

                image.sprite = sprite;
                image.preserveAspect = false;
                image.raycastTarget = false;
                image.type = Image.Type.Simple;
                mPieces.Add(new ConfettiPiece(image.rectTransform, image));
            }

            EnsureGeneratedPieces(rect, sprite, targetCount);
        }

        /// <summary>
        /// 初始化单个撒花粒子的位置、分批喷射时间、速度、颜色和尺寸。
        /// </summary>
        private void ActivatePiece(ConfettiPiece piece, int index, float layerWidth, float layerHeight)
        {
            if (piece == null || !piece.Rect || !piece.Image)
            {
                return;
            }

            var fromLeft = index % 2 == 0;
            var sideIndex = index / 2;
            var burstIndex = Mathf.Min(ArrowsBurstCount - 1, sideIndex / ArrowsPiecesPerBurstPerSide);
            var emitterInset = EffectiveEmitterInset();
            var startX = fromLeft ? -layerWidth * 0.5f + emitterInset : layerWidth * 0.5f - emitterInset;
            var startY = -layerHeight * 0.5f + emitterInset;
            var angleOffset = Random.Range(-ArrowsConeHalfAngleDegrees, ArrowsConeHalfAngleDegrees);
            var angleDegrees = fromLeft
                ? ArrowsLeftEmitterAngleDegrees + angleOffset
                : ArrowsRightEmitterAngleDegrees - angleOffset;
            var angle = angleDegrees * Mathf.Deg2Rad;
            var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)).normalized;
            var speed = Random.Range(layerHeight * 0.78f, layerHeight * 1.3f);
            var minSize = EffectiveMinPieceSize();
            var maxSize = EffectiveMaxPieceSize();
            var color = EffectiveColor(index);
            var size = Random.Range(minSize.x, maxSize.x);

            piece.Rect.anchoredPosition = new Vector2(startX, startY);
            piece.Rect.sizeDelta = new Vector2(size, Mathf.Clamp(size, minSize.y, maxSize.y));
            piece.Rect.localScale = Vector3.one;
            piece.Rect.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            color.a=0;
            piece.Image.color = color;
            piece.Velocity = direction * speed;
            piece.AngularVelocity = Random.Range(-270f, 270f);
            piece.Lifetime = Random.Range(1.65f, EffectiveDurationSeconds());
            piece.StartedAt = Time.unscaledTime + burstIndex * ArrowsBurstIntervalSeconds + Random.Range(0f, 0.04f);
            piece.Rect.gameObject.SetActive(true);
        }

        /// <summary>
        /// 逐帧推进撒花碎片的位移、旋转和淡出。
        /// </summary>
        private IEnumerator PlayRoutine()
        {
            while (true)
            {
                var now = Time.unscaledTime;
                var activeCount = 0;
                for (var i = 0; i < mPieces.Count; i++)
                {
                    if (UpdatePiece(mPieces[i], now))
                    {
                        activeCount++;
                    }
                }

                if (activeCount <= 0)
                {
                    break;
                }

                yield return null;
            }

            mRoutine = null;
            IsPlaying = false;
            mLastPieceEndAt = 0f;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 更新单个撒花碎片，返回它是否仍在播放。
        /// </summary>
        private bool UpdatePiece(ConfettiPiece piece, float now)
        {
            if (piece == null || !piece.Rect || !piece.Rect.gameObject.activeSelf)
            {
                return false;
            }

            var age = now - piece.StartedAt;
            if (age < 0f)
            {
                return true;
            }

            if (age >= piece.Lifetime)
            {
                piece.Rect.gameObject.SetActive(false);
                return false;
            }

            var deltaTime = Time.unscaledDeltaTime;
            piece.Velocity += Vector2.down * (EffectiveGravity() * deltaTime);
            piece.Rect.anchoredPosition += piece.Velocity * deltaTime;
            piece.Rect.Rotate(0f, 0f, piece.AngularVelocity * deltaTime);
            var color = piece.Image.color;
            color.a = Mathf.Clamp01(1f - Mathf.InverseLerp(piece.Lifetime * 0.62f, piece.Lifetime, age));
            piece.Image.color = color;
            return true;
        }

        /// <summary>
        /// 返回特效层 RectTransform，未显式绑定时使用自身节点。
        /// </summary>
        private RectTransform LayerRect()
        {
            if (!mLayer)
            {
                mLayer = transform as RectTransform;
            }

            return mLayer;
        }

        /// <summary>
        /// 返回当前撒花池目标数量，保证旧 prefab/scene 序列化值也能补足复刻密度。
        /// </summary>
        private int TargetPieceCount()
        {
            return Mathf.Max(mExpectedPieceCount, ArrowsMinimumPieceCount);
        }

        /// <summary>
        /// 返回 Arrows 撒花持续时间下限，避免旧场景参数让粒子过早消失。
        /// </summary>
        private float EffectiveDurationSeconds()
        {
            return Mathf.Max(mDurationSeconds, ArrowsMinimumDurationSeconds);
        }

        /// <summary>
        /// 返回 Arrows 撒花重力下限，保持底部喷射后的回落速度稳定。
        /// </summary>
        private float EffectiveGravity()
        {
            return Mathf.Max(mGravity, ArrowsMinimumGravity);
        }

        /// <summary>
        /// 返回底角发射器贴边距离，旧矩形撒花的边距序列化值过大时自动收敛。
        /// </summary>
        private float EffectiveEmitterInset()
        {
            return Mathf.Max(ArrowsEmitterInset, Mathf.Min(mEdgePadding, 8f));
        }

        /// <summary>
        /// 返回 Arrows 粒子最小尺寸，补偿旧场景里序列化的长条矩形尺寸。
        /// </summary>
        private Vector2 EffectiveMinPieceSize()
        {
            return new Vector2(Mathf.Max(mPieceMinSize.x, 16f), Mathf.Max(mPieceMinSize.y, 16f));
        }

        /// <summary>
        /// 返回 Arrows 粒子最大尺寸，保证贴图粒子在高分辨率 UI 中足够可见。
        /// </summary>
        private Vector2 EffectiveMaxPieceSize()
        {
            return new Vector2(Mathf.Max(mPieceMaxSize.x, 32f), Mathf.Max(mPieceMaxSize.y, 32f));
        }

        /// <summary>
        /// 返回撒花调色板颜色，旧 Inspector 色盘缺失时仍有稳定回退。
        /// </summary>
        private Color EffectiveColor(int index)
        {
            if (mColors != null && mColors.Length > 0)
            {
                return mColors[index % mColors.Length];
            }

            return ArrowsPalette[index % ArrowsPalette.Length];
        }

        /// <summary>
        /// 读取复刻包粒子贴图，缺失时回退为纯色 UI 方片。
        /// </summary>
        private Sprite LoadConfettiSprite()
        {
            if(!mConfettiSprite)mConfettiSprite=mConfettiSpriteBound;
            return mConfettiSprite;
        }

        /// <summary>
        /// 运行时仅在初始化时补足缺少的 UI 粒子节点，后续播放复用池避免反复分配。
        /// </summary>
        private void EnsureGeneratedPieces(RectTransform rect, Sprite sprite, int targetCount)
        {
            while (mPieces.Count < targetCount)
            {
                var generated = new GameObject($"{GeneratedPieceNamePrefix}{mPieces.Count:000}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                var generatedRect = (RectTransform)generated.transform;
                generatedRect.SetParent(rect, false);
                generatedRect.anchorMin = new Vector2(0.5f, 0.5f);
                generatedRect.anchorMax = new Vector2(0.5f, 0.5f);
                generatedRect.pivot = new Vector2(0.5f, 0.5f);
                generatedRect.sizeDelta = EffectiveMaxPieceSize();

                var image = generated.GetComponent<Image>();
                image.sprite = sprite;
                image.preserveAspect = false;
                image.raycastTarget = false;
                image.type = Image.Type.Simple;
                image.color = Color.clear;
                generated.SetActive(false);

                mPieces.Add(new ConfettiPiece(generatedRect, image));
            }
        }

        /// <summary>
        /// 结束协程并按需隐藏整个特效层。
        /// </summary>
        private void Stop(bool hideLayer)
        {
            if (mRoutine != null)
            {
                StopCoroutine(mRoutine);
                mRoutine = null;
            }

            IsPlaying = false;
            mLastPieceEndAt = 0f;
            HidePieces(hideLayer);
        }

        /// <summary>
        /// 隐藏全部预置碎片，并按需隐藏父层。
        /// </summary>
        private void HidePieces(bool hideLayer)
        {
            for (var i = 0; i < mPieces.Count; i++)
            {
                if (mPieces[i].Rect)
                {
                    mPieces[i].Rect.gameObject.SetActive(false);
                }
            }

            if (hideLayer)
            {
                gameObject.SetActive(false);
            }
        }

        private sealed class ConfettiPiece
        {
            public readonly RectTransform Rect;
            public readonly Image Image;
            public Vector2 Velocity;
            public float AngularVelocity;
            public float Lifetime;
            public float StartedAt;

            /// <summary>
            /// 缓存撒花碎片组件和第一版运动状态。
            /// </summary>
            public ConfettiPiece(RectTransform rect, Image image)
            {
                Rect = rect;
                Image = image;
            }
        }
    }
}
