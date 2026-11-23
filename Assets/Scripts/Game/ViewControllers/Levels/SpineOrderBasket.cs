using System;
using Spine;
using Spine.Unity;
using UnityEngine;

namespace ClutterHunt
{
    // Presentation only. Each instance owns its filtered skin; imported skeleton data stays shared.
    internal sealed class SpineOrderBasket
    {
        private readonly SkeletonGraphic graphic;
        private readonly int[] hiddenSlots;
        private static readonly string Body = "ChatGPT 图像 2026年11月17日 20_44_33";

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
            if (float.IsNaN(fit) || float.IsInfinity(fit)) throw new InvalidOperationException("Invalid basket bounds");
            // SkeletonGraphic scales its generated vertices by the Canvas reference PPU.
            graphic.rectTransform.localScale = Vector3.one * (fit / graphic.canvas.referencePixelsPerUnit);
            graphic.rectTransform.anchoredPosition = -(min + max) * (.5f * fit);
            graphic.UpdateLocal += Filter;
            graphic.Update(0);
            graphic.UpdateMesh();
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

        public void Enter()
        {
            graphic.AnimationState.ClearTracks();
            graphic.Skeleton.SetToSetupPose();
            graphic.AnimationState.SetAnimation(0, "luo", false);
        }

        public void Receive(bool completed, bool replacement)
        {
            graphic.AnimationState.SetAnimation(0, completed ? "qi" : "wupin", false);
            if (completed && replacement) graphic.AnimationState.AddAnimation(0, "luo", false, 0);
        }
    }
}
