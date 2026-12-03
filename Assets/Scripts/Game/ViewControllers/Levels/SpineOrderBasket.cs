using System;
using Spine;
using Spine.Unity;
using Spine.Unity.AttachmentTools;
using UnityEngine;

namespace ClutterHunt
{
    // Presentation only. Each instance owns its filtered skin; imported skeleton data stays shared.
    internal sealed class SpineOrderBasket
    {
        private readonly SkeletonGraphic graphic;
        private float? pausedTimeScale;
        private readonly int[] hiddenSlots;
        private readonly Skin[] colorSkins = new Skin[4];
        private static readonly string[] ColorNames = { "蓝", "红", "黄", "紫" };
        private int motionVersion;
        private Action pendingArrival;
        private RectTransform categoryLabel, countBadge;
        private Vector2 categoryHome, countHome, bodyHome;
        private Slot bodySlot;
        private float bodyFit;
        private readonly float[] bodyVertices = new float[8];
        public bool IsTransitioning { get; private set; }
        public int ColorIndex { get; private set; }
        private static readonly string Body = "ChatGPT 图像 2026年11月17日 20_44_33";

        public void SetPaused(bool paused)
        {
            if (paused && !pausedTimeScale.HasValue)
            {
                pausedTimeScale = graphic.timeScale;
                graphic.timeScale = 0;
            }
            else if (!paused && pausedTimeScale.HasValue)
            {
                graphic.timeScale = pausedTimeScale.Value;
                pausedTimeScale = null;
            }
        }

        private SpineOrderBasket(SkeletonGraphic graphic, int index)
        {
            this.graphic = graphic;
            var skeleton = graphic.Skeleton;
            var data = skeleton.Data;
            var blue = data.FindSkin("蓝");
            if (blue == null) throw new InvalidOperationException("Missing blue basket skin");
            var skin = new Skin("Gameplay Blue");
            skin.AddSkin(blue);
            var hiddenNames = index == 1 ? new[] { "图层 884" } : index == 2 ? new[] {
                "紫/图层 3", "ChatGPT 图像 2026年11月17日 20_44_26",
                "ChatGPT 图像 2026年11月17日 20_44_36", "ChatGPT 图像 2026年11月17日 20_44_30"
            } : new string[0];
            hiddenSlots = Array.ConvertAll(hiddenNames, data.FindSlotIndex);
            if (index == 2)
            {
                var bodyIndex = data.FindSlotIndex(Body);
                var original = (RegionAttachment)blue.GetAttachment(bodyIndex, Body);
                const string blueName = "ChatGPT 图像 2026年11月17日 20_44_26";
                var replacement = (RegionAttachment)blue.GetAttachment(data.FindSlotIndex(blueName), blueName).Copy();
                replacement.X = original.X; replacement.Y = original.Y;
                replacement.Rotation = original.Rotation;
                replacement.UpdateOffset();
                skin.SetAttachment(bodyIndex, Body, replacement);
            }
            skeleton.SetSkin(skin);
            skeleton.SetToSetupPose();
            Filter(graphic);
            skeleton.UpdateWorldTransform();
            var bodyName = index == 0 ? "ChatGPT 图像 2026年11月17日 20_44_26 拷贝 2" : Body;
            var slot = skeleton.FindSlot(bodyName);
            var body = slot.Attachment as RegionAttachment;
            if (body == null) throw new InvalidOperationException("Missing basket body attachment");
            var vertices = new float[8];
            body.ComputeWorldVertices(slot.Bone, vertices, 0);
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (var i = 0; i < 8; i += 2)
            {
                var point = new Vector2(vertices[i], vertices[i + 1]);
                min = Vector2.Min(min, point); max = Vector2.Max(max, point);
            }
            var fit = 200f / (max.x - min.x);
            bodySlot = slot; bodyHome = (min + max) * .5f; bodyFit = fit;
            if (float.IsNaN(fit) || float.IsInfinity(fit)) throw new InvalidOperationException("Invalid basket bounds");
            // SkeletonGraphic scales its generated vertices by the Canvas reference PPU.
            graphic.rectTransform.localScale = Vector3.one * (fit / graphic.canvas.referencePixelsPerUnit);
            graphic.rectTransform.anchoredPosition = -(min + max) * (.5f * fit);
            for (var color = 0; color < colorSkins.Length; color++)
            {
                var selected = data.FindSkin(ColorNames[color]);
                if (selected == null) throw new InvalidOperationException("Missing basket skin: " + ColorNames[color]);
                var variant = new Skin("Gameplay " + ColorNames[color]);
                foreach (var entry in skin.GetAttachments())
                {
                    if (Array.IndexOf(hiddenSlots, entry.SlotIndex) >= 0) continue;
                    var template = entry.Attachment as RegionAttachment;
                    if (template == null) throw new InvalidOperationException("Unsupported normalized basket attachment: " + entry.Name);
                    Attachment source = selected.GetAttachment(entry.SlotIndex, entry.Name) ?? entry.Attachment;
                    if (index == 2 && entry.Name == Body)
                    {
                        // The right export puts all four bodies in the blue skin, with misleading aliases.
                        var suffix = new[] { "26", "36", "30", "33" }[color];
                        var sourceName = "ChatGPT 图像 2026年11月17日 20_44_" + suffix;
                        source = blue.GetAttachment(data.FindSlotIndex(sourceName), sourceName);
                    }
                    var renderer = source as IHasRendererObject;
                    var region = renderer == null ? null : renderer.RendererObject as AtlasRegion;
                    if (region == null) throw new InvalidOperationException("Missing basket region: " + entry.Name);
                    var copy = (RegionAttachment)template.Copy();
                    copy.SetRegion(region);
                    // Reuse the original fitted quad; differing export trim/margins must not move labels or mouth.
                    Array.Copy(template.Offset, copy.Offset, template.Offset.Length);
                    variant.SetAttachment(entry.SlotIndex, entry.Name, copy);
                }
                colorSkins[color] = variant;
            }
            ApplyColor(0);
            graphic.UpdateLocal += Filter;
            graphic.UpdateComplete += FollowBody;
            graphic.Update(0);
            graphic.UpdateMesh();
        }

        public void BindLabels(RectTransform label, RectTransform badge)
        {
            categoryLabel = label; countBadge = badge;
            categoryHome = label.anchoredPosition; countHome = badge.anchoredPosition;
        }

        private void FollowBody(ISkeletonAnimation animation)
        {
            if (categoryLabel == null || countBadge == null) return;
            var body = bodySlot.Attachment as RegionAttachment;
            if (body == null) return;
            body.ComputeWorldVertices(bodySlot.Bone, bodyVertices, 0);
            var center = Vector2.zero;
            for (var i=0;i<8;i+=2) center += new Vector2(bodyVertices[i], bodyVertices[i+1]) * .25f;
            var shift = (center - bodyHome) * bodyFit;
            categoryLabel.anchoredPosition = categoryHome + shift;
            countBadge.anchoredPosition = countHome + shift;
        }

        private void Filter(ISkeletonAnimation animation)
        {
            foreach (var slot in hiddenSlots)
                if (slot >= 0) graphic.Skeleton.Slots.Items[slot].Attachment = null;
        }

        public static SpineOrderBasket TryMount(SkeletonGraphic source, RectTransform parent, int index)
        {
            SkeletonGraphic instance = null;
            try
            {
                if (source == null || source.skeletonDataAsset == null || source.material == null) return null;
                instance = SkeletonGraphic.NewSkeletonGraphicGameObject(source.skeletonDataAsset, parent, source.material);
                instance.name = "Spine Basket";
                instance.raycastTarget = false;
                instance.unscaledTime = true;
                instance.transform.SetAsFirstSibling();
                if (instance.Skeleton == null) throw new InvalidOperationException("Unable to initialize basket skeleton");
                foreach (var animation in new[] { "luo", "qi", "wupin" })
                    if (instance.Skeleton.Data.FindAnimation(animation) == null) throw new InvalidOperationException("Missing " + animation);
                return new SpineOrderBasket(instance, index);
            }
            catch (Exception exception)
            {
                if (instance != null) { instance.gameObject.SetActive(false); UnityEngine.Object.Destroy(instance.gameObject); }
                Debug.LogWarning("Spine basket uses static fallback: " + exception.Message);
                return null;
            }
        }

        public void ApplyColor(int color)
        {
            if (color < 0 || color >= colorSkins.Length) throw new ArgumentOutOfRangeException(nameof(color));
            ColorIndex = color;
            graphic.Skeleton.SetSkin(colorSkins[color]);
            graphic.Skeleton.SetSlotsToSetupPose();
            Filter(graphic);
        }

        public void Enter()
        {
            motionVersion++;
            pendingArrival = null;
            IsTransitioning = false;
            if (categoryLabel != null) categoryLabel.anchoredPosition = categoryHome;
            if (countBadge != null) countBadge.anchoredPosition = countHome;
            graphic.AnimationState.ClearTracks();
            graphic.Skeleton.SetToSetupPose();
            Filter(graphic);
            graphic.AnimationState.SetAnimation(0, "luo", false);
        }

        public void Receive(bool completed, bool replacement, Action arrival = null)
        {
            var version = ++motionVersion;
            pendingArrival = arrival;
            IsTransitioning = completed;
            var exit = graphic.AnimationState.SetAnimation(0, completed ? "qi" : "wupin", false);
            if (!completed) { pendingArrival = null; return; }
            if (replacement)
            {
                var enter = graphic.AnimationState.AddAnimation(0, "luo", false, 0);
                enter.Start += _ => { if (version == motionVersion) Arrive(); };
                enter.Complete += _ => { if (version == motionVersion) IsTransitioning = false; };
            }
            else exit.Complete += _ =>
            {
                if (version != motionVersion) return;
                Arrive(); IsTransitioning = false;
            };
        }

        private void Arrive()
        {
            var callback = pendingArrival;
            pendingArrival = null;
            callback?.Invoke();
        }

        public void FinishTransition()
        {
            Arrive();
            CancelTransition();
        }

        public void CancelTransition()
        {
            motionVersion++;
            pendingArrival = null;
            IsTransitioning = false;
            graphic.AnimationState.ClearTracks();
            graphic.Skeleton.SetToSetupPose();
            Filter(graphic);
            graphic.Skeleton.UpdateWorldTransform();
            FollowBody(graphic);
        }
    }
}
