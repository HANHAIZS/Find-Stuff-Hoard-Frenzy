using System;
using System.Globalization;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string countdownHudResource="Prefabs/UI/GameplayCountdownHud";
        [SerializeField] private string timeExpiredResource=TimeExpiredPopupView.ResourceKey;
        private Text countdownLabel;
        private int displayedCountdown=-1;
        private TimeExpiredPopupView timeExpiredPopup;
        private bool timeActionInProgress;
        private bool TimeExpiredVisible=>timeExpiredPopup!=null&&timeExpiredPopup.gameObject.activeSelf;
        private void BuildCountdownHud()
        {
            displayedCountdown=-1;
            var prefab=Resources.Load<GameObject>(countdownHudResource);
            if(prefab==null||prefab.transform.Find("Time")==null||prefab.GetComponentsInChildren<Canvas>(true).Length>0)
            {Debug.LogWarning("Missing or invalid countdown HUD: "+countdownHudResource,this);BuildCountdownFallback();return;}
            var instance=Instantiate(prefab,hud,false);instance.name="Gameplay Countdown";
            countdownLabel=instance.transform.Find("Time").GetComponent<Text>();
            if(countdownLabel==null){Destroy(instance);Debug.LogWarning("Missing countdown text binding.",this);BuildCountdownFallback();return;}
            foreach(var graphic in instance.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
            portraitScale.SetCountdownLayout((RectTransform)instance.transform);
        }
        private void BuildCountdownFallback()
        {
            var root=Rect("Gameplay Countdown",hud,Vector2.zero,new Vector2(250,35));
            countdownLabel=Label("Time",root,"15:00",new Vector2(20,0),new Vector2(190,35),42,Color.white);
            portraitScale.SetCountdownLayout(root);
        }
        private void TickCountdown()
        {
            if(countdownLabel!=null)
            {
                var seconds=(int)Math.Ceiling(model.RemainingSeconds);
                if(seconds!=displayedCountdown)
                {
                    displayedCountdown=seconds;
                    countdownLabel.text=(seconds/60).ToString("00",CultureInfo.InvariantCulture)+":"+(seconds%60).ToString("00",CultureInfo.InvariantCulture);
                }
            }
            if(model.TimeExpired&&!busy&&!GameplayModalOpen)ShowResult();
        }
        private bool TryOpenTimeExpired()
        {
            if(!model.TimeExpired||model.Status!=LevelStatus.Failed)return false;
            if(TimeExpiredVisible)return true;
            if(timeExpiredPopup==null)
            {
                GameObject instance=null;
                try
                {
                    var prefab=Resources.Load<GameObject>(timeExpiredResource);
                    if(prefab==null||prefab.GetComponent<TimeExpiredPopupView>()==null)throw new InvalidOperationException("Missing time-expired popup: "+timeExpiredResource);
                    instance=Instantiate(prefab,popups,false);instance.name="Out of Time Popup";
                    var popup=instance.GetComponent<TimeExpiredPopupView>();popup.Initialize(OnTimeExpiredClosed,BuyExtraTime,()=>NavigateFromTimeExpired(MenuTab.Home));
                    levelSettingsRouter.Register(popup);timeExpiredPopup=popup;
                }
                catch(Exception error){if(instance!=null)Destroy(instance);Debug.LogWarning(error.Message,this);return false;}
            }
            if(!levelSettingsRouter.Show(timeExpiredPopup.PopupId,GameFoundation.UI.UiPopupOpenMode.Replace))return false;
            if(modal!=null&&modal.gameObject.activeSelf)resultMotion.Hide(RefreshLevelInput);
            dragPointer=null;ResetIdleHint();noticeUntil=0;if(notice!=null)notice.transform.parent.gameObject.SetActive(false);
            SetPageInput(false);return true;
        }
        private void BuyExtraTime()
        {
            if(timeActionInProgress||timeExpiredPopup==null||!timeExpiredPopup.CanAct)return;
            timeActionInProgress=true;
            try
            {
                if(storageFullWallet.Coins.Value<LevelSystem.ExtraTimeCost){NavigateFromTimeExpired(MenuTab.Shop);return;}
                if(!this.SendCommand<bool>(new ExtendLevelTimeCommand()))return;
                TickCountdown();timeExpiredPopup.Close();
            }
            finally{timeActionInProgress=false;}
        }
        private void NavigateFromTimeExpired(MenuTab tab)
        {
            if(!isActiveAndEnabled||timeExpiredPopup==null||!timeExpiredPopup.CanAct)return;
            var menu=navigation;
            if(UiSceneFade.Begin(()=>this.SendCommand<bool>(new OpenGameSceneCommand(0,tab)),
                ()=>UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="MainMenu"&&!menu.Loading.Value,
                ()=>
                {
                    if(this==null||!isActiveAndEnabled)return;
                    levelSettingsRouter.Show(timeExpiredPopup.PopupId,GameFoundation.UI.UiPopupOpenMode.Replace);
                    SetPageInput(false);ShowNotice(menu.Notice.Value);
                }))
            {timeExpiredPopup.Close();SetPageInput(false);}
            else ShowNotice("Please wait for the transition to finish.");
        }
        private void OnTimeExpiredClosed(TimeExpiredPopupView popup)
        {levelSettingsRouter?.NotifyClosed(popup);RefreshLevelInput();}
        private void DisposeCountdown()
        {
            if(timeExpiredPopup==null)return;
            timeExpiredPopup.Close();levelSettingsRouter?.Unregister(timeExpiredPopup);Destroy(timeExpiredPopup.gameObject);
        }
    }
}
