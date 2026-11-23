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
        private IUnRegister rewardBalanceSubscription;
        private Coroutine rewardRoutine;
        private readonly List<GameObject> rewardGhosts=new List<GameObject>();
        private Vector3 rewardIconScale=Vector3.one;
        private bool coinRewardActive;
        private void InitializeCoinReward()
        {
            rewardWalletModel=this.GetModel<WalletModel>();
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
            coinRewardActive=true;rewardRoutine=StartCoroutine(AnimateCoinReward(amount,completed));
        }
        private IEnumerator AnimateCoinReward(int amount,Action completed)
        {
            const int count=10;const float flight=.42f,stagger=.022f;
            var images=new Image[count];var starts=new Vector2[count];var arrived=new bool[count];var arrivals=0;
            var startBalance=rewardWalletModel.Coins.Value-amount;RenderRewardBalance(startBalance);
            var source=(Vector2)coinEffects.InverseTransformPoint(coinPile.TransformPoint(coinPile.rect.center));
            for(var i=0;i<count;i++)
            {
                var rect=new GameObject("Reward Coin",typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(coinEffects,false);rect.sizeDelta=Vector2.one*(26+i%3*3);
                var image=rect.gameObject.AddComponent<Image>();image.sprite=coinIcon.sprite;image.preserveAspect=true;image.raycastTarget=false;
                var angle=i*Mathf.PI*2/count;starts[i]=source+new Vector2(Mathf.Cos(angle)*22,Mathf.Sin(angle)*15);rect.anchoredPosition=starts[i];
                images[i]=image;rewardGhosts.Add(rect.gameObject);
            }
            var elapsed=0f;var lastArrival=-1f;var duration=flight+(count-1)*stagger+.16f;
            while(elapsed<duration)
            {
                var target=(Vector2)coinEffects.InverseTransformPoint(coinIcon.rectTransform.TransformPoint(coinIcon.rectTransform.rect.center));
                for(var i=0;i<count;i++)
                {
                    if(arrived[i])continue;
                    var t=Mathf.Clamp01((elapsed-i*stagger)/flight);var control=(starts[i]+target)*.5f+new Vector2(-65,65);
                    images[i].rectTransform.anchoredPosition=(1-t)*(1-t)*starts[i]+2*(1-t)*t*control+t*t*target;
                    images[i].rectTransform.localScale=Vector3.one*Mathf.Lerp(1,.7f,t);
                    if(t>=1){arrived[i]=true;arrivals++;images[i].gameObject.SetActive(false);lastArrival=elapsed;RenderRewardBalance(startBalance+Mathf.RoundToInt(amount*arrivals/(float)count));}
                }
                var pulse=lastArrival<0?0:Mathf.Sin(Mathf.Clamp01((elapsed-lastArrival)/.15f)*Mathf.PI)*.16f;
                coinIcon.rectTransform.localScale=rewardIconScale*(1+pulse);
                yield return null;elapsed+=Time.unscaledDeltaTime;
            }
            rewardRoutine=null;ClearRewardCoins();coinRewardActive=false;coinIcon.rectTransform.localScale=rewardIconScale;RenderRewardBalance(rewardWalletModel.Coins.Value);completed?.Invoke();
        }
        private void ClearRewardCoins()
        {
            foreach(var ghost in rewardGhosts)if(ghost!=null){ghost.SetActive(false);Destroy(ghost);}rewardGhosts.Clear();
        }
        private void CancelCoinReward()
        {
            if(rewardRoutine!=null)StopCoroutine(rewardRoutine);rewardRoutine=null;ClearRewardCoins();coinRewardActive=false;
            if(coinIcon!=null)coinIcon.rectTransform.localScale=rewardIconScale;
            if(rewardWalletModel!=null)RenderRewardBalance(rewardWalletModel.Coins.Value);
        }
        private void DisposeCoinReward(){CancelCoinReward();rewardBalanceSubscription?.UnRegister();}
    }
}
