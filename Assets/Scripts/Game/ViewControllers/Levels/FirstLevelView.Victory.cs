using System;
using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string victorySettlementResource = VictorySettlementPopupView.ResourceKey;
        [SerializeField] private string victoryConfettiResource = "Prefabs/UI/Effects/VictoryConfetti";
        private VictorySettlementPopupView victorySettlement;
        private VictoryConfettiEffect victoryConfetti;
        private bool confettiAttempted, victoryActionInProgress, applicationPaused;
        private bool applicationFocused = true;
        private readonly UpdateLevelClockCommand activeClock = new UpdateLevelClockCommand(true);
        private readonly UpdateLevelClockCommand inactiveClock = new UpdateLevelClockCommand(false);
        private bool VictoryVisible => victorySettlement != null && victorySettlement.IsVisible;
        private bool CanActOnVictory() => isActiveAndEnabled && !applicationPaused && model.Status == LevelStatus.Won &&
            !navigation.Loading.Value && !navigation.EnergyShortageOpen.Value && !victoryActionInProgress;
        private void TickLevelClock(bool enabled)
        {
            if (model != null && roundStarted)
                this.SendCommand(enabled && !BasketToolPresentationRunning && !applicationPaused && applicationFocused && !GameplayModalOpen ? activeClock : inactiveClock);
        }
        private bool TryOpenVictory()
        {
            if (model.Status != LevelStatus.Won) return false;
            if (VictoryVisible) return true;
            if (victorySettlement == null)
            {
                GameObject instance = null;
                try
                {
                    var prefab = Resources.Load<GameObject>(victorySettlementResource);
                    if (prefab == null || prefab.GetComponent<VictorySettlementPopupView>() == null)
                        throw new InvalidOperationException("Missing or invalid victory popup: " + victorySettlementResource);
                    instance = Instantiate(prefab, popups, false); instance.name = "Victory Settlement Popup";
                    var popup = instance.GetComponent<VictorySettlementPopupView>();
                    popup.Initialize(ContinueVictory, CanActOnVictory); victorySettlement = popup;
                }
                catch (Exception error)
                {
                    if (instance != null) Destroy(instance); Debug.LogWarning(error.Message, this); return false;
                }
            }
            energyShortage?.Close(); levelQuit?.Close(); levelSettings?.Close();
            var celebration = !victorySettlement.IsSettlement;
            victorySettlement.Show(model.ElapsedSeconds, model.VictoryStars);
            if (modal != null && modal.gameObject.activeSelf) resultMotion.Hide(RefreshLevelInput);
            dragPointer = null; noticeUntil = 0;
            if (notice != null) notice.transform.parent.gameObject.SetActive(false);
            SetPageInput(false);
            if (celebration) PlayVictoryConfetti();
            return true;
        }
        private void PlayVictoryConfetti()
        {
            if (!confettiAttempted)
            {
                confettiAttempted = true;
                var prefab = Resources.Load<GameObject>(victoryConfettiResource);
                if (prefab != null && prefab.GetComponent<VictoryConfettiEffect>() != null)
                {
                    var instance = Instantiate(prefab, effects, false); instance.name = "Victory Confetti";
                    victoryConfetti = instance.GetComponent<VictoryConfettiEffect>();
                }
                else Debug.LogWarning("Missing optional victory confetti: " + victoryConfettiResource, this);
            }
            if (victoryConfetti != null) victoryConfetti.Play();
        }
        private void ContinueVictory()
        {
            if(!VictoryVisible||!victorySettlement.IsSettlement||!CanActOnVictory())return;
            victoryActionInProgress=true;victorySettlement.RefreshInteraction();
            if(!TryClaimVictoryReward(out var amount))
            {
                victoryActionInProgress=false;victorySettlement.RefreshInteraction();return;
            }
            victorySettlement.PlayCoinReward(amount,CompleteVictoryContinue);
        }
        private bool TryClaimVictoryReward(out int amount)
        {
            var reward=this.SendCommand<VictoryReward>(new ClaimVictoryRewardCommand());amount=reward.Amount;
            if(!reward.Succeeded)ShowNotice(storageFullWallet.SaveNotice.Value??"Unable to collect reward. Please try again.");
            return reward.Succeeded;
        }
        private void CompleteVictoryContinue()
        {
            try
            {
                if(!isActiveAndEnabled)return;
                var target=nextLevel;
                if(!this.SendCommand<bool>(new OpenGameSceneCommand(target)))
                {
                    if(target>0&&storageFullWallet.Energy.Value<=0)OpenEnergyShortage();
                    else ShowNotice(navigation.Notice.Value);
                }
                RefreshLevelInput();
            }
            finally{victoryActionInProgress=false;}
        }
        private void SuspendVictory()
        {
            victorySettlement?.HideForOwner(); victoryConfetti?.Stop();victoryActionInProgress=false;
        }
        private void DisposeVictory()
        {
            SuspendVictory();
            if (victorySettlement != null) Destroy(victorySettlement.gameObject);
            if (victoryConfetti != null) Destroy(victoryConfetti.gameObject);
        }
    }
}
