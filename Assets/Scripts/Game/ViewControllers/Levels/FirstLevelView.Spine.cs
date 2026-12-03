using System.Collections;
using Spine.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private readonly BasketColorAssignments basketColors = new BasketColorAssignments();
        private readonly LevelOrder[] visibleBasketOrders = new LevelOrder[3];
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
                spineBaskets[i].BindLabels(orderLabels[i].rectTransform,(RectTransform)orderCounts[i].transform.parent);
                // Keep the transparent parent image as the existing input boundary.
                orderBoxes[i].GetComponent<Image>().color = Color.clear;
                orderBoxes[i].GetComponent<Image>().canvasRenderer.cullTransparentMesh = false;
                hud.Find("Basket Arm " + (i + 1)).gameObject.SetActive(false);
            }
        }

        private void BeginBasketColors()
        {
            basketColors.Reset();
            for(var i=0;i<spineBaskets.Length;i++)
            {
                visibleBasketOrders[i]=null;
                spineBaskets[i]?.Enter();
                ShowBasketOrder(i,model.OrderAt(i),model.CollectedAt(i));
            }
        }

        private void ShowBasketOrder(int slot, LevelOrder order, int count)
        {
            if(order!=null && visibleBasketOrders[slot]!=order)
            {
                var color=basketColors.Assign(slot,order.category);
                spineBaskets[slot]?.ApplyColor(color);
            }
            else if(order==null)basketColors.Assign(slot,-1);
            visibleBasketOrders[slot]=order;
            orderLabels[slot].text=order==null?"Done":CategoryName(order.category);
            orderCounts[slot].transform.parent.gameObject.SetActive(order!=null);
            if(order!=null)orderCounts[slot].text=$"{count}/{order.target}";
        }

        private void ReceiveBasketOrder(int slot, bool completed)
        {
            var next=model.OrderAt(slot);var count=model.CollectedAt(slot);
            foreach(var transfer in stashTransfers)
                if(transfer.Destination==slot){next=transfer.Order;count=transfer.Collected-1;break;}
            var arrivalOrder=next;var arrivalCount=count;
            spineBaskets[slot].Receive(completed,next!=null,()=>ShowBasketOrder(slot,arrivalOrder,arrivalCount));
        }

        private IEnumerator WaitForBasketTransitions()
        {
            var elapsed = 0f;
            var previous = Time.realtimeSinceStartup;
            for(;;)
            {
                var now = Time.realtimeSinceStartup;
                var delta = Mathf.Max(0, now - previous);
                previous = now;
                if (BasketToolPresentationRunning && !BasketToolCanAdvance) { yield return null; continue; }
                elapsed += BasketToolPresentationRunning ? Mathf.Min(delta, .1f) : delta;
                var moving=false;
                for(var slot=0;slot<spineBaskets.Length;slot++)
                    if(spineBaskets[slot]!=null&&spineBaskets[slot].IsTransitioning)
                    { orderBoxes[slot].gameObject.SetActive(true); moving=true; }
                if(!moving||!isActiveAndEnabled)yield break;
                if(elapsed >= 3f)
                {
                    foreach(var basket in spineBaskets)if(basket!=null&&basket.IsTransitioning)basket.FinishTransition();
                    yield break;
                }
                yield return null;
            }
        }

        private bool PlaySpineLanding(Pickup pickup)
        {
            var basket = spineBaskets[pickup.Destination];
            if (basket == null) return false;
            var current = model.OrderAt(pickup.Destination);
            ReceiveBasketOrder(pickup.Destination, current != pickup.Order);
            return true;
        }
    }
}
