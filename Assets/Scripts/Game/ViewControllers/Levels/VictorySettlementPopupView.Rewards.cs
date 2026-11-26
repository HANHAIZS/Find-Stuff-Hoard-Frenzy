using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class VictorySettlementPopupView
    {
        [SerializeField] private RectTransform rewardWallet,coinPile,coinEffects;
        [SerializeField] private Image coinIcon;
        [SerializeField] private Text coinBalance,rewardAmount;
        private WalletModel rewardWalletModel;
        private GameAudioView rewardAudio;
        private IUnRegister rewardBalanceSubscription;
        private Coroutine rewardRoutine;
        private readonly List<GameObject> rewardGhosts=new List<GameObject>();
        private Vector3 rewardIconScale=Vector3.one;
        private bool coinRewardActive,coinPileConsumed;
        private CanvasGroup coinPileVisibility;
        private void InitializeCoinReward()
        {
            rewardWalletModel=this.GetModel<WalletModel>();
            rewardAudio=GameAudioView.Current;
            if(coinPile!=null)
            {
                coinPileVisibility=coinPile.GetComponent<CanvasGroup>();
                if(coinPileVisibility==null)coinPileVisibility=coinPile.gameObject.AddComponent<CanvasGroup>();
                coinPileVisibility.interactable=coinPileVisibility.blocksRaycasts=false;
            }
            rewardBalanceSubscription=rewardWalletModel.Coins.Register(value=>{if(!coinRewardActive)RenderRewardBalance(value);});
            if(coinIcon!=null)rewardIconScale=coinIcon.rectTransform.localScale;
            if(rewardAmount!=null)rewardAmount.text=LevelSystem.VictoryCoinReward.ToString(CultureInfo.InvariantCulture);
            RenderRewardBalance(rewardWalletModel.Coins.Value);
        }
        private void RenderRewardBalance(int value){if(coinBalance!=null)coinBalance.text=value.ToString(CultureInfo.InvariantCulture);}
        internal void PlayCoinReward(int amount,Action completed)
        {
            CancelCoinReward();
            if(amount<=0||coinIcon==null||coinPile==null||coinEffects==null){completed?.Invoke();return;}
            // Collection glints and incoming coins draw over the wallet without accepting input.
            coinEffects.SetAsLastSibling();
            coinRewardActive=true;coinPileConsumed=true;
            if(rewardAudio!=null)rewardAudio.PlayCoinReward();
            rewardRoutine=StartCoroutine(AnimateCoinReward(amount,completed));
        }
        private IEnumerator AnimateCoinReward(int amount,Action completed)
        {
            const int count=6;const float burstTime=.16f,settleTime=.12f,flight=.45f,stagger=.075f,tail=.26f;
            var offsets=new[]{new Vector2(-30,12),new Vector2(-10,25),new Vector2(20,18),new Vector2(-35,-8),new Vector2(30,-10),new Vector2(0,-20)};
            var images=new Image[count];var arrived=new bool[count];var arrivals=0;
            var startBalance=rewardWalletModel.Coins.Value-amount;RenderRewardBalance(startBalance);
            var source=(Vector2)coinEffects.InverseTransformPoint(coinPile.TransformPoint(coinPile.rect.center));
            for(var i=0;i<count;i++)
            {
                var rect=new GameObject("Reward Coin",typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(coinEffects,false);rect.sizeDelta=Vector2.one*(54+i%3*4.5f);
                var image=rect.gameObject.AddComponent<Image>();image.sprite=coinIcon.sprite;image.preserveAspect=true;image.raycastTarget=false;
                rect.anchoredPosition=source;rect.localScale=Vector3.one*.45f;images[i]=image;rewardGhosts.Add(rect.gameObject);
            }
            var sparkle=new GameObject("Coin Arrival Sparkles",typeof(RectTransform),typeof(CanvasRenderer),typeof(CoinRewardBurstGraphic)).GetComponent<CoinRewardBurstGraphic>();
            sparkle.rectTransform.SetParent(coinEffects,false);sparkle.rectTransform.sizeDelta=new Vector2(128,128);sparkle.raycastTarget=false;sparkle.gameObject.SetActive(false);rewardGhosts.Add(sparkle.gameObject);
            var elapsed=0f;var lastArrival=-1f;var launchTime=burstTime+settleTime;var duration=launchTime+flight+(count-1)*stagger+tail;
            while(elapsed<duration)
            {
                var target=(Vector2)coinEffects.InverseTransformPoint(coinIcon.rectTransform.TransformPoint(coinIcon.rectTransform.rect.center));
                if(coinPileVisibility!=null)coinPileVisibility.alpha=1-Mathf.Clamp01(elapsed/burstTime);
                for(var i=0;i<count;i++)
                {
                    if(arrived[i])continue;
                    var pop=CoinPopEase(Mathf.Clamp01(elapsed/burstTime));var start=source+offsets[i];
                    var position=source+offsets[i]*pop;var size=Mathf.LerpUnclamped(.45f,1,pop);
                    var flightAge=elapsed-launchTime-i*stagger;
                    if(flightAge>=0)
                    {
                        var t=Mathf.Clamp01(flightAge/flight);var pull=t*t;
                        var control=(start+target)*.5f+new Vector2(offsets[i].x*1.8f,65);
                        position=(1-pull)*(1-pull)*start+2*(1-pull)*pull*control+pull*pull*target;size=Mathf.Lerp(1,.75f,pull);
                        if(t>=1){arrived[i]=true;arrivals++;images[i].gameObject.SetActive(false);lastArrival=elapsed;RenderRewardBalance(startBalance+Mathf.RoundToInt(amount*arrivals/(float)count));}
                    }
                    else if(elapsed>burstTime)position+=Vector2.up*(Mathf.Sin(Mathf.Clamp01((elapsed-burstTime)/settleTime)*Mathf.PI)*3);
                    var turn=.23f+.77f*Mathf.Abs(Mathf.Cos(elapsed*9f+i*.75f));
                    images[i].rectTransform.anchoredPosition=position;images[i].rectTransform.localScale=new Vector3(size*turn,size,1);
                    images[i].rectTransform.localRotation=Quaternion.Euler(0,0,Mathf.Sin(elapsed*5+i)*9*(1-Mathf.Clamp01(flightAge/flight)));
                }
                if(lastArrival>=0)
                {
                    var age=elapsed-lastArrival;sparkle.gameObject.SetActive(true);sparkle.rectTransform.anchoredPosition=target;sparkle.SetProgress(age/tail);
                    coinIcon.rectTransform.localScale=rewardIconScale*(1+Mathf.Sin(Mathf.Clamp01(age/.16f)*Mathf.PI)*.2f);
                }
                yield return null;elapsed+=Time.unscaledDeltaTime;
            }
            rewardRoutine=null;ClearRewardCoins();coinRewardActive=false;coinIcon.rectTransform.localScale=rewardIconScale;RenderRewardBalance(rewardWalletModel.Coins.Value);completed?.Invoke();
        }
        private static float CoinPopEase(float t){var a=t-1;return 1+2.6f*a*a*a+1.6f*a*a;}
        private void ResetCoinRewardPresentation(){coinPileConsumed=false;if(coinPileVisibility!=null)coinPileVisibility.alpha=1;}
        private void ClearRewardCoins()
        {
            foreach(var ghost in rewardGhosts)if(ghost!=null){ghost.SetActive(false);Destroy(ghost);}rewardGhosts.Clear();
        }
        private void CancelCoinReward()
        {
            if(coinRewardActive&&rewardAudio!=null)rewardAudio.StopCoinReward();
            if(rewardRoutine!=null)StopCoroutine(rewardRoutine);rewardRoutine=null;ClearRewardCoins();coinRewardActive=false;
            if(coinPileVisibility!=null)coinPileVisibility.alpha=coinPileConsumed?0:1;
            if(coinIcon!=null)coinIcon.rectTransform.localScale=rewardIconScale;
            if(rewardWalletModel!=null)RenderRewardBalance(rewardWalletModel.Coins.Value);
        }
        private void DisposeCoinReward(){CancelCoinReward();rewardBalanceSubscription?.UnRegister();}
    }
}
