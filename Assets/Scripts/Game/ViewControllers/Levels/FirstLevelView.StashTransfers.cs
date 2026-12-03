using System.Collections;
using System.Collections.Generic;
using QFramework;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private readonly Queue<StashToOrderEvent> stashTransfers=new Queue<StashToOrderEvent>();
        private readonly int[] displayedStashItems=new int[LevelModel.MaxStashCapacity];
        private IUnRegister stashTransferSubscription;
        private Image stashFlight, collectionGhost;
        private RectTransform collectionMark;
        private Coroutine collectionRoutine;
        private int stashFlightVersion;

        private void InitializeStashTransfers()
        {
            stashTransferSubscription=this.RegisterEvent<StashToOrderEvent>(transfer=>
            {
                if(isActiveAndEnabled&&roundStarted)stashTransfers.Enqueue(transfer);
            });
        }
        private bool HasStashTransfersFor(int slot)
        {
            foreach(var transfer in stashTransfers)if(transfer.Destination==slot)return true;
            return false;
        }
        private IEnumerator AnimateStashTransfers()
        {
            var version=stashFlightVersion;
            while(stashTransfers.Count>0&&version==stashFlightVersion&&isActiveAndEnabled)
            {
                var transfer=stashTransfers.Dequeue();
                var sourceSlot=System.Array.IndexOf(displayedStashItems,transfer.Item);
                if(sourceSlot<0||sourceSlot>=stashIcons.Length||stashIcons[sourceSlot]==null||transfer.Order==null)continue;
                orderBoxes[transfer.Destination].gameObject.SetActive(true);
                yield return WaitForBasketTransitions();
                if(version!=stashFlightVersion||!isActiveAndEnabled)yield break;
                var source=stashIcons[sourceSlot];
                var from=(Vector2)effects.InverseTransformPoint(source.rectTransform.TransformPoint(source.rectTransform.rect.center));
                var scale=ScaleInEffects(source.rectTransform);
                var ghost=Picture("Stash To Basket",effects,source.sprite,from,source.rectTransform.sizeDelta,Color.white);
                ghost.preserveAspect=true;ghost.rectTransform.localScale=scale;stashFlight=ghost;
                source.gameObject.SetActive(false);displayedStashItems[sourceSlot]=-1;
                var slot=transfer.Destination;
                orderBoxes[slot].gameObject.SetActive(true);
                if(lockedOrder!=null)lockedOrder.gameObject.SetActive(model.OrderSlotCount==LevelModel.OpenOrders);
                ShowBasketOrder(slot,transfer.Order,transfer.Collected-1);
                var destination=OrderPosition(slot)+Vector2.up*53f;
                var duration=Mathf.Clamp(Vector2.Distance(from,destination)/5200f,.14f,.22f);
                var absoluteSize=Vector2.Scale(source.rectTransform.sizeDelta,new Vector2(Mathf.Abs(scale.x),Mathf.Abs(scale.y)));
                var fit=34f/Mathf.Max(absoluteSize.x,absoluteSize.y);
                for(var elapsed=0f;elapsed<duration;elapsed+=Time.unscaledDeltaTime)
                {
                    if(version!=stashFlightVersion||!isActiveAndEnabled)yield break;
                    var t=elapsed/duration;
                    ghost.rectTransform.anchoredPosition=Vector2.Lerp(from,destination,t)+Vector2.up*(48f*Mathf.Sin(t*Mathf.PI));
                    ghost.rectTransform.localScale=scale*Mathf.Lerp(1f,fit,t);
                    yield return null;
                }
                if(version!=stashFlightVersion||!isActiveAndEnabled)yield break;
                Destroy(ghost.gameObject);stashFlight=null;
                orderCounts[slot].text=$"{transfer.Collected}/{transfer.Order.target}";
                ResetOrderLanding(slot);
                var complete=transfer.Collected>=transfer.Order.target;
                if(complete)gameAudio?.PlayBasketComplete();
                if(spineBaskets[slot]!=null)
                    ReceiveBasketOrder(slot,complete);
                else if (BasketToolPresentationRunning) yield return AnimateOrderLanding(slot);
                else orderLandings[slot]=StartCoroutine(AnimateOrderLanding(slot));
                yield return WaitForBasketTransitions();
            }
        }
        private IEnumerator AnimateUnlockedStashTransfers()
        {
            busy=true;
            yield return AnimateStashTransfers();
            collectionRoutine=null;busy=false;RenderState();
            if(isActiveAndEnabled&&model.Status!=LevelStatus.Playing)ShowResult();
        }
        private void CancelCollectionFeedback()
        {
            stashFlightVersion++;stashTransfers.Clear();
            if(collectionRoutine!=null)StopCoroutine(collectionRoutine);
            collectionRoutine=null;
            foreach(var basket in spineBaskets)basket?.CancelTransition();
            if(collectionGhost!=null)Destroy(collectionGhost.gameObject);
            if(collectionMark!=null)Destroy(collectionMark.gameObject);
            collectionGhost=null;collectionMark=null;busy=false;
            if(stashFlight!=null)Destroy(stashFlight.gameObject);
            stashFlight=null;
            if(IsReady&&ReferenceEquals(definition,model.Definition))RenderState();
        }
    }
}
