using System;
using GameFoundation.UI;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private Button settingsButton;
        [SerializeField] private RectTransform popupHost;
        [SerializeField] private string settingsPopupResource=SettingsPopupView.ResourceKey;
        private UiPopupRouter popupRouter;
        private CanvasGroup popupInput;
        private SettingsPopupView settingsPopup;
        private bool disposingSettings;
        private void BindSettings()
        {
            popupRouter=this.GetUtility<UiPopupRouter>();
            popupInput=popupHost.GetComponent<CanvasGroup>();
            settingsButton.onClick.AddListener(ShowSettings);
            subscriptions.Add(model.SettingsOpen.Register(_=>ApplyMenuInput()));
        }
        private void ApplyMenuInput()
        {
            var developmentBlocked=false;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            developmentBlocked=model.DeveloperPanelOpen.Value||model.DeveloperBusy.Value;
#endif
            var open=model.SettingsOpen.Value||model.ShopPurchaseOpen.Value||model.EnergyShortageOpen.Value||developmentBlocked;var loading=model.Loading.Value;
            pageInput.interactable=pageInput.blocksRaycasts=!loading&&!open;
            if(popupHost!=null)
            {
                popupInput.interactable=popupInput.blocksRaycasts=!loading&&!developmentBlocked;
            }
        }
        private void ShowSettings()
        {
            if(disposingSettings||model.Selected.Value!=MenuTab.Home||model.Loading.Value||model.SettingsOpen.Value||model.ShopPurchaseOpen.Value||model.EnergyShortageOpen.Value)return;
            try
            {
                if(settingsPopup==null)
                {
                    if(popupHost==null)throw new InvalidOperationException("Settings popup host is missing.");
                    var prefab=Resources.Load<GameObject>(settingsPopupResource);
                    if(prefab==null||prefab.GetComponent<SettingsPopupView>()==null)
                        throw new InvalidOperationException("Settings popup resource is unavailable: "+settingsPopupResource);
                    var instance=Instantiate(prefab,popupHost,false);
                    try
                    {
                        var view=instance.GetComponent<SettingsPopupView>();
                        view.Initialize(OnSettingsClosed,ShowNotice);
                        popupRouter.Register(view);settingsPopup=view;
                    }
                    catch {Destroy(instance);throw;}
                }
                if(!popupRouter.Show(SettingsPopupView.Id,UiPopupOpenMode.Replace))
                    throw new InvalidOperationException("Settings popup could not open.");
                this.SendCommand(new SetSettingsOpenCommand(true));
                if(!model.SettingsOpen.Value){settingsPopup.Close();return;}
                settingsPopup.ShowSaveNotice();
            }
            catch(Exception error)
            {
                if(settingsPopup!=null)
                {
                    popupRouter.Unregister(settingsPopup);Destroy(settingsPopup.gameObject);settingsPopup=null;
                }
                this.SendCommand(new SetSettingsOpenCommand(false));
                Debug.LogWarning(error.Message,this);
                ShowNotice("Unable to open settings. Please try again.");
            }
        }
        private void OnSettingsClosed(SettingsPopupView popup)
        {
            if(disposingSettings)return;
            popupRouter.NotifyClosed(popup);
            this.SendCommand(new SetSettingsOpenCommand(false));
            this.SendCommand(new PersistSettingsCommand());
        }
        private void DisposeSettings()
        {
            disposingSettings=true;
            if(settingsPopup!=null)
            {
                popupRouter.Unregister(settingsPopup);settingsPopup.Close();Destroy(settingsPopup.gameObject);settingsPopup=null;
            }
            if(model!=null&&model.SettingsOpen.Value)this.SendCommand(new SetSettingsOpenCommand(false));
        }
    }
}
