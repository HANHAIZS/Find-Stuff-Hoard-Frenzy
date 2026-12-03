#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections.Generic;
using System.Linq;
using QFramework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace ClutterHunt
{
    // A single development-only overlay. It borrows existing font references; no release Resources prefab.
    [RequireComponent(typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster))]
    public sealed class DeveloperPanelView:ClutterHuntController
    {
        private static DeveloperPanelView instance;
        private IArchitecture architecture;private MenuModel menu;private LevelModel level;private DeveloperToolsSystem tools;
        private readonly List<IUnRegister> subscriptions=new List<IUnRegister>();
        private readonly List<Button> actionButtons=new List<Button>();
        private readonly Dictionary<DeveloperAction,Button> actions=new Dictionary<DeveloperAction,Button>();
        private RectTransform entrySafe,overlaySafe,window,levelsRoot;
        private GameObject overlay,actionsRoot,confirm;private Text message;private Button entry,yes,no;
        private Font font;private Canvas canvas;private FirstLevelView gameplay;private int[] levelIds;
        private Rect lastPixels,lastSafe;private bool built;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic(){instance=null;}
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            if(instance==null)instance=Object.FindObjectOfType<DeveloperPanelView>();
            if(instance!=null)return;
            new GameObject("Developer Panel",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster),typeof(DeveloperPanelView));
        }
        private void Awake()
        {
            if(instance!=null&&instance!=this){Destroy(gameObject);return;}
            instance=this;DontDestroyOnLoad(gameObject);Build();SceneManager.sceneLoaded+=OnSceneLoaded;Bind(SceneManager.GetActiveScene());
        }
        private void OnSceneLoaded(Scene scene,LoadSceneMode mode){Bind(scene);}
        private void Bind(Scene scene)
        {
            if(!built)return;
            if(architecture!=null&&menu!=null&&menu.DeveloperPanelOpen.Value)architecture.SendCommand<bool>(new SetDeveloperPanelOpenCommand(false));
            foreach(var subscription in subscriptions)subscription.UnRegister();subscriptions.Clear();
            architecture=ClutterHuntApp.Interface;menu=architecture.GetModel<MenuModel>();level=architecture.GetModel<LevelModel>();tools=architecture.GetSystem<DeveloperToolsSystem>();
            gameplay=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<FirstLevelView>(true)).FirstOrDefault();
            var borrowed=gameplay!=null?gameplay.DeveloperFont:scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<Text>(true)).Select(t=>t.font).FirstOrDefault(f=>f!=null&&f.name=="MikadoBlack");
            if(borrowed!=null){font=borrowed;foreach(var text in GetComponentsInChildren<Text>(true))text.font=font;}
            var ids=tools.ConfiguredLevels();if(levelIds==null||!levelIds.SequenceEqual(ids)){BuildLevelButtons(ids);levelIds=ids;}
            subscriptions.Add(menu.DeveloperPanelOpen.Register(_=>Render()));subscriptions.Add(menu.DeveloperBusy.Register(_=>Render()));
            subscriptions.Add(menu.DeveloperResetConfirmation.Register(_=>Render()));subscriptions.Add(menu.DeveloperMessage.Register(_=>Render()));subscriptions.Add(menu.Loading.Register(_=>Render()));
            Render();Layout(true);
        }
        private void Build()
        {
            font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=32000;
            var scaler=GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(720,1560);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            entrySafe=Stretch("Safe Area",transform);
            entry=Button("DEV",entrySafe,"DEV",new Vector2(56,-38),new Vector2(90,52),()=>SetOpen(!menu.DeveloperPanelOpen.Value));
            entry.gameObject.SetActive(false);
            entry.GetComponent<RectTransform>().anchorMin=entry.GetComponent<RectTransform>().anchorMax=new Vector2(0,1);
            overlay=Stretch("Overlay",transform).gameObject;
            var shade=Stretch("Backdrop",overlay.transform).gameObject.AddComponent<Image>();shade.color=new Color(0,0,0,.97f);shade.raycastTarget=true;
            shade.gameObject.AddComponent<Button>().onClick.AddListener(()=>SetOpen(false));
            overlaySafe=Stretch("Safe Area",overlay.transform);window=Rect("Window",overlaySafe,Vector2.zero,new Vector2(660,880));
            var background=window.gameObject.AddComponent<Image>();background.color=new Color32(13,47,91,255);background.raycastTarget=true;
            Label("Title",window,"DEV",new Vector2(0,390),new Vector2(500,60),34);
            Button("Close",window,"×",new Vector2(280,390),new Vector2(58,58),()=>SetOpen(false));
            message=Label("Message",window,"",new Vector2(0,325),new Vector2(600,54),22);
            actionsRoot=Rect("Actions",window,Vector2.zero,new Vector2(660,880)).gameObject;
            AddAction("Coins","+1,000 Coins",DeveloperAction.Coins,new Vector2(-153,247));AddAction("Energy","+1 Energy",DeveloperAction.Energy,new Vector2(153,247));
            AddAction("Win","Win Level",DeveloperAction.Win,new Vector2(-153,151));AddAction("Restart","Restart Level",DeveloperAction.Restart,new Vector2(153,151));
            AddAction("UnlockAll","Unlock All Levels",DeveloperAction.UnlockAll,new Vector2(-153,55));AddAction("ResetSave","Reset Save",DeveloperAction.ResetSave,new Vector2(153,55));
            levelsRoot=Rect("Levels",window,Vector2.zero,new Vector2(660,880));Label("Heading",levelsRoot,"Play Level",new Vector2(0,-35),new Vector2(550,50),28);
            confirm=Rect("Confirm",window,Vector2.zero,new Vector2(660,640)).gameObject;
            Label("Prompt",confirm.transform,"Reset all save data?\nProgress, coins, energy and settings\nwill return to defaults.",new Vector2(0,110),new Vector2(580,240),30);
            yes=Button("ConfirmReset",confirm.transform,"Reset Save",new Vector2(-153,-100),new Vector2(278,80),()=>architecture.SendCommand<bool>(new ConfirmDeveloperResetCommand(true)));
            no=Button("CancelReset",confirm.transform,"Cancel",new Vector2(153,-100),new Vector2(278,80),()=>architecture.SendCommand<bool>(new ConfirmDeveloperResetCommand(false)));
            built=true;overlay.SetActive(false);confirm.SetActive(false);
        }
        private void AddAction(string name,string caption,DeveloperAction action,Vector2 position)
        {
            var button=Button(name,actionsRoot.transform,caption,position,new Vector2(278,80),()=>architecture.SendCommand<bool>(new DeveloperActionCommand(action)));
            actions.Add(action,button);actionButtons.Add(button);
        }
        private void BuildLevelButtons(int[] ids)
        {
            foreach(Transform child in levelsRoot)if(child.name.StartsWith("Level")){actionButtons.Remove(child.GetComponent<Button>());Destroy(child.gameObject);}
            for(var i=0;i<ids.Length;i++)
            {
                var id=ids[i];var button=Button("Level"+id.ToString("00"),levelsRoot,"Play Level "+id.ToString("00"),new Vector2((i%3-1)*207,-112-(i/3)*92),new Vector2(190,76),()=>architecture.SendCommand<bool>(new DeveloperActionCommand(DeveloperAction.PlayLevel,id)),23);
                actionButtons.Add(button);
            }
        }
        private void SetOpen(bool open)
        {
            if(architecture==null||menu==null)return;
            if(open&&(gameplay!=null&&gameplay.DeveloperBusy))return;
            architecture.SendCommand<bool>(new SetDeveloperPanelOpenCommand(open));
        }
        private void Render()
        {
            if(menu==null)return;
            overlay.SetActive(menu.DeveloperPanelOpen.Value);var waiting=menu.Loading.Value||menu.DeveloperBusy.Value;
            var reset=menu.DeveloperResetConfirmation.Value;confirm.SetActive(reset);actionsRoot.SetActive(!reset);levelsRoot.gameObject.SetActive(!reset);
            foreach(var button in actionButtons)if(button!=null)button.interactable=!waiting&&!reset;
            var ready=level.CurrentLevel>0&&(gameplay==null||!gameplay.DeveloperBusy);
            actions[DeveloperAction.Win].interactable=!waiting&&!reset&&ready&&level.Status!=LevelStatus.Won;
            actions[DeveloperAction.Restart].interactable=!waiting&&!reset&&ready;
            yes.interactable=no.interactable=!waiting;message.text=menu.DeveloperMessage.Value??string.Empty;
            RefreshEntry();
        }
        private void RefreshEntry()
        {
            var visible = tools.CanShow && !menu.Loading.Value
                && (gameplay == null || gameplay.DeveloperEntryAvailable);
            if (entry.gameObject.activeSelf != visible) entry.gameObject.SetActive(visible);
            entry.interactable = visible && !menu.DeveloperBusy.Value && (gameplay == null || !gameplay.DeveloperBusy);
        }
        private void Update()
        {
            if(menu==null)return;
            RefreshEntry();
            if(Input.GetKeyDown(KeyCode.F9))SetOpen(!menu.DeveloperPanelOpen.Value);
            if(menu.DeveloperPanelOpen.Value&&Input.GetKeyDown(KeyCode.Escape))SetOpen(false);
            Layout(false);
        }
        private void Layout(bool force)
        {
            var pixels=canvas.pixelRect;var safe=UnityEngine.Device.Screen.safeArea;if(!force&&pixels==lastPixels&&safe==lastSafe)return;lastPixels=pixels;lastSafe=safe;
            if(pixels.width<=0||pixels.height<=0)return;
            var min=new Vector2(Mathf.Clamp01((safe.xMin-pixels.xMin)/pixels.width),Mathf.Clamp01((safe.yMin-pixels.yMin)/pixels.height));
            var max=new Vector2(Mathf.Clamp01((safe.xMax-pixels.xMin)/pixels.width),Mathf.Clamp01((safe.yMax-pixels.yMin)/pixels.height));
            entrySafe.anchorMin=overlaySafe.anchorMin=min;entrySafe.anchorMax=overlaySafe.anchorMax=max;
            var entryRect=(RectTransform)entry.transform;
            entryRect.anchorMin=entryRect.anchorMax=new Vector2(gameplay!=null?1f:0f,1f);
            entryRect.sizeDelta=new Vector2(90,gameplay!=null?28:52);
            entryRect.anchoredPosition=gameplay!=null?new Vector2(-56,-16):new Vector2(56,-38);
            var size=Vector2.Scale(((RectTransform)transform).rect.size,max-min);window.localScale=Vector3.one*Mathf.Min(1,size.x/700f,size.y/940f);
        }
        private void OnDisable(){if(architecture!=null&&menu!=null&&menu.DeveloperPanelOpen.Value)architecture.SendCommand<bool>(new SetDeveloperPanelOpenCommand(false));}
        private void OnDestroy()
        {
            SceneManager.sceneLoaded-=OnSceneLoaded;foreach(var subscription in subscriptions)subscription.UnRegister();subscriptions.Clear();
            if(instance==this)instance=null;
        }
        private static RectTransform Rect(string name,Transform parent,Vector2 position,Vector2 size)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.anchoredPosition=position;rect.sizeDelta=size;return rect;
        }
        private static RectTransform Stretch(string name,Transform parent)
        {var rect=Rect(name,parent,Vector2.zero,Vector2.zero);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;}
        private Text Label(string name,Transform parent,string text,Vector2 position,Vector2 size,int points)
        {
            var label=Rect(name,parent,position,size).gameObject.AddComponent<Text>();label.font=font;label.fontSize=points;label.fontStyle=FontStyle.Normal;label.text=text;label.alignment=TextAnchor.MiddleCenter;label.color=Color.white;label.raycastTarget=false;return label;
        }
        private Button Button(string name,Transform parent,string caption,Vector2 position,Vector2 size,UnityEngine.Events.UnityAction action,int points=27)
        {
            var rect=Rect(name,parent,position,size);var image=rect.gameObject.AddComponent<Image>();image.color=new Color32(20,111,215,255);image.raycastTarget=true;
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=image;UiButtonSound.Bind(button);button.onClick.AddListener(action);
            Label("Caption",rect,caption,Vector2.zero,size-new Vector2(16,8),points);return button;
        }
    }
}
#endif
