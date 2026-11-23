using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private readonly SpineOrderBasket[] spineBaskets = new SpineOrderBasket[3];

        private void BuildSpineBaskets()
        {
            var template = Resources.Load<GameObject>("Prefabs/UI/SpineOrderBaskets");
            if (template == null) return;
            var sources = template.GetComponentsInChildren<SkeletonGraphic>(true);
            if (sources.Length != 3) { Debug.LogWarning("Invalid Spine basket template", this); return; }
            for (var i = 0; i < spineBaskets.Length; i++)
            {
                spineBaskets[i] = SpineOrderBasket.TryMount(sources[i], orderBoxes[i], i);
                if (spineBaskets[i] == null) continue;
                // Keep the transparent parent image as the existing input boundary.
                orderBoxes[i].GetComponent<Image>().color = Color.clear;
                orderBoxes[i].GetComponent<Image>().canvasRenderer.cullTransparentMesh = false;
                hud.Find("Basket Arm " + (i + 1)).gameObject.SetActive(false);
            }
        }

        private bool PlaySpineLanding(Pickup pickup)
        {
            var basket = spineBaskets[pickup.Destination];
            if (basket == null) return false;
            var current = model.OrderAt(pickup.Destination);
            basket.Receive(current != pickup.Order, current != null || HasStashTransfersFor(pickup.Destination));
            return true;
        }
    }
}
