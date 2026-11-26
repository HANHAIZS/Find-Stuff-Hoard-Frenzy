#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class IPhone11UiAdaptationPlayModeTests
{
    private const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
    private const string Evidence="/private/tmp/iphone11-ui";
    private object previous;private Action<ClutterHuntApp> patch;private bool background;
    private EditorWindow simulator;private object simulatorMain;private PropertyInfo deviceIndex;private int previousDevice;
    private Type playView;private UnityEngine.Object[] devices;
    private readonly List<string> report=new List<string>();
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",Flags);
    private static IArchitecture App=>ClutterHuntApp.Interface;
    [SetUp]public void Setup()
    {
        previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);
        ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());
        background=Application.runInBackground;Application.runInBackground=true;
        var type=Type.GetType("UnityEditor.DeviceSimulation.SimulatorWindow, UnityEditor.DeviceSimulatorModule");Assert.That(type,Is.Not.Null);
        simulator=EditorWindow.GetWindow(type);simulator.Show();simulatorMain=type.GetField("m_Main",Flags).GetValue(simulator);
        deviceIndex=simulatorMain.GetType().GetProperty("deviceIndex",Flags);previousDevice=(int)deviceIndex.GetValue(simulatorMain,null);
        devices=((Array)simulatorMain.GetType().GetProperty("devices",Flags).GetValue(simulatorMain,null)).Cast<UnityEngine.Object>().ToArray();
        playView=typeof(Editor).Assembly.GetType("UnityEditor.PlayModeView");Directory.CreateDirectory(Evidence);
    }
    [UnityTearDown]public IEnumerator Cleanup()
    {
        File.WriteAllLines(Evidence+"/"+GetType().Name+"-"+report.Count+".txt",report);
        var scene=SceneManager.GetActiveScene();var clean=SceneManager.CreateScene("iPhone UI cleanup");SceneManager.SetActiveScene(clean);
        if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        var audio=GameObject.Find("Game Audio");if(audio!=null)UnityEngine.Object.Destroy(audio);yield return null;
        if(simulatorMain!=null){deviceIndex.SetValue(simulatorMain,previousDevice,null);simulator.Repaint();}
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;Application.runInBackground=background;
    }
    private void Device(string name)
    {
        var index=Array.FindIndex(devices,d=>d.name==name);Assert.That(index,Is.GreaterThanOrEqualTo(0),name);
        deviceIndex.SetValue(simulatorMain,index,null);simulator.Focus();playView.GetMethod("SetFocus",Flags).Invoke(simulator,new object[]{true});simulator.Repaint();
    }
    private static Rect ScreenBounds(RectTransform rect)
    {
        var c=new Vector3[4];rect.GetWorldCorners(c);var min=Vector2.positiveInfinity;var max=Vector2.negativeInfinity;
        foreach(var corner in c){var p=RectTransformUtility.WorldToScreenPoint(null,corner);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
    }
    private void CheckButtons(Transform root,string label)
    {
        Canvas.ForceUpdateCanvases();var safe=UnityEngine.Device.Screen.safeArea;var screen=new Rect(0,0,UnityEngine.Device.Screen.width,UnityEngine.Device.Screen.height);
        var checkedCount=0;
        foreach(var button in root.GetComponentsInChildren<Button>(false))
        {
            if(button.name=="DimBackground")continue; // Full-screen dismiss surface is verified separately.
            if(button.name.IndexOf("Developer",StringComparison.OrdinalIgnoreCase)>=0||button.GetComponentsInChildren<Text>().Any(t=>t.text=="DEV"))continue;
            var bounds=ScreenBounds((RectTransform)button.transform);var visible=bounds;
            foreach(var mask in button.GetComponentsInParent<RectMask2D>())
            {
                var clip=ScreenBounds(mask.rectTransform);visible=Rect.MinMaxRect(Mathf.Max(visible.xMin,clip.xMin),Mathf.Max(visible.yMin,clip.yMin),Mathf.Min(visible.xMax,clip.xMax),Mathf.Min(visible.yMax,clip.yMax));
            }
            if(visible.width<=1||visible.height<=1)continue;
            Assert.That(visible.xMin,Is.GreaterThanOrEqualTo(screen.xMin-2),label+" left: "+button.name);
            Assert.That(visible.xMax,Is.LessThanOrEqualTo(screen.xMax+2),label+" right: "+button.name);
            var footer=root.GetComponent<FirstLevelView>()!=null&&(button.name.StartsWith("Tool ")||button.name=="Level Settings");
            if(footer)
            {
                // Preserve the approved low circular row: its art may overlap the gesture inset.
                Assert.That(bounds.yMin,Is.GreaterThanOrEqualTo(-2f),label+" physical floor: "+button.name);
                Assert.That(bounds.center.y,Is.GreaterThan(safe.yMin),label+" center unsafe: "+button.name);
                Assert.That(bounds.yMax-Mathf.Max(bounds.yMin,safe.yMin),Is.GreaterThan(bounds.height*.5f),label+" majority hit area: "+button.name);
            }
            else Assert.That(visible.yMin,Is.GreaterThanOrEqualTo(safe.yMin-2),label+" bottom unsafe: "+button.name);
            Assert.That(visible.yMax,Is.LessThanOrEqualTo(safe.yMax+2),label+" top unsafe: "+button.name);checkedCount++;
        }
        report.Add(label+" | safe="+safe+" | visibleButtons="+checkedCount);
    }
    private void CheckNavigation(MainMenuView view,string label)
    {
        var pages=view.transform.Find("Content/Layers/Pages");var nav=pages.Find("SafeArea/Navigation");
        var bar=(RectTransform)pages.Find("BottomBar");var frame=(RectTransform)nav.Find("SelectionFrame");
        Assert.That(bar.rect.height,Is.EqualTo(128).Within(.1));Assert.That(frame.rect.height,Is.EqualTo(168).Within(.1));
        Assert.That(ScreenBounds(bar).yMin,Is.EqualTo(0).Within(2));
        foreach(var name in new[]{"Shop","Rank","Home","Team","Levels"})
        {
            var tab=(RectTransform)nav.Find(name+"Tab");var icon=(RectTransform)tab.Find("Icon");
            Assert.That((ScreenBounds(tab).yMax-ScreenBounds(icon).yMax)/view.GetComponent<Canvas>().scaleFactor,Is.GreaterThanOrEqualTo(11.7f),label+" icon rim: "+name);
        }
        CheckButtons(view.transform,label);
    }
    private IEnumerator Capture(string device,string label)
    {
        simulator.Focus();playView.GetMethod("SetFocus",Flags).Invoke(simulator,new object[]{true});simulator.Repaint();yield return new WaitForEndOfFrame();yield return null;
        var target=(Vector2)simulatorMain.GetType().GetProperty("targetSize",Flags).GetValue(simulatorMain,null);
        var rt=(RenderTexture)playView.GetField("m_TargetTexture",Flags).GetValue(simulator);Assert.That(rt,Is.Not.Null);
        Assert.That(rt.width,Is.EqualTo((int)target.x));Assert.That(rt.height,Is.EqualTo((int)target.y));
        var old=RenderTexture.active;var texture=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);
        try
        {
            RenderTexture.active=rt;texture.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);texture.Apply();
            if(SystemInfo.graphicsUVStartsAtTop)
            {
                var pixels=texture.GetPixels32();for(var y=0;y<texture.height/2;y++)for(var x=0;x<texture.width;x++)
                {var a=y*texture.width+x;var b=(texture.height-1-y)*texture.width+x;var pixel=pixels[a];pixels[a]=pixels[b];pixels[b]=pixel;}
                texture.SetPixels32(pixels);texture.Apply();
            }
            File.WriteAllBytes(Evidence+"/"+device.Replace(" ","")+"-"+label+".jpg",texture.EncodeToJPG(85));
            report.Add(device+" "+label+" | nativeRender="+rt.width+"x"+rt.height);
        }
        finally{RenderTexture.active=old;UnityEngine.Object.Destroy(texture);}
    }
    private IEnumerator PopupFamilies(string device,MainMenuView menu)
    {
        var host=menu.transform.Find("Content/Layers/Popups");Assert.That(host,Is.Not.Null);
        foreach(var name in new[]{"SettingsPopup","EnergyShortagePopup","ShopPurchasePopup","LevelSettingsPopup","LevelQuitPopup","StorageFullFailurePopup","OutOfTimePopup","VictorySettlementPopup"})
        {
            var prefab=Resources.Load<GameObject>("Prefabs/UI/Popups/"+name);Assert.That(prefab,Is.Not.Null,name);
            var instance=UnityEngine.Object.Instantiate(prefab,host,false);
            try
            {
                var owner=instance.GetComponents<MonoBehaviour>().First(c=>c.GetType().Namespace=="ClutterHunt");
                var initialize=owner.GetType().GetMethod("Initialize",Flags);Assert.That(initialize,Is.Not.Null,name);
                var args=initialize.GetParameters().Select(p=>p.ParameterType==typeof(Func<bool>)?(object)new Func<bool>(()=>true):
                    p.ParameterType==typeof(Action)?new Action(()=>{}):p.ParameterType==typeof(Action<string>)?(object)new Action<string>(_=>{}):null).ToArray();initialize.Invoke(owner,args);
                if(name=="VictorySettlementPopup")
                {owner.GetType().GetMethod("Show",Flags).Invoke(owner,new object[]{71d,3});yield return new WaitForSecondsRealtime(.2f);yield return Capture(device,"VictoryCelebration");owner.GetType().GetMethod("Advance",Flags).Invoke(owner,null);}
                else owner.GetType().GetMethod("Open",Flags).Invoke(owner,new object[]{null});
                yield return new WaitForSecondsRealtime(1.1f);CheckButtons(instance.transform,device+" "+name);yield return Capture(device,name);
                var dim=instance.transform.Find("DimBackground");if(dim!=null)
                {var bounds=ScreenBounds((RectTransform)dim);Assert.That(bounds.xMin,Is.LessThanOrEqualTo(1));Assert.That(bounds.yMin,Is.LessThanOrEqualTo(1));Assert.That(bounds.xMax,Is.GreaterThanOrEqualTo(UnityEngine.Device.Screen.width-1));Assert.That(bounds.yMax,Is.GreaterThanOrEqualTo(UnityEngine.Device.Screen.height-1));}
            }
            finally{UnityEngine.Object.Destroy(instance);}yield return null;
        }
    }
    [UnityTest]public IEnumerator IPhone11FamilyFitsAllMainPagesPopupFamiliesAndSevenLevelHuds()
    {
        foreach(var device in new[]{"Apple iPhone 11","Apple iPhone 11 Pro","Apple iPhone 11 Pro Max"})
        {
            Device(device);yield return new WaitForSecondsRealtime(.5f);
            yield return SceneManager.LoadSceneAsync("Startup");yield return new WaitForSecondsRealtime(.12f);yield return Capture(device,"Startup");yield return GameplayTestSupport.WaitForMenuReady();
            var menu=UnityEngine.Object.FindObjectOfType<MainMenuView>();
            foreach(var tab in new[]{"Home","Shop","Rank","Team","Levels","Home"})
            {
                menu.transform.Find("Content/Layers/Pages/SafeArea/Navigation/"+tab+"Tab").GetComponent<Button>().onClick.Invoke();
                yield return new WaitForSecondsRealtime(.65f);CheckNavigation(menu,device+" "+tab);yield return Capture(device,tab=="Levels"?"Map":tab);
                if(tab=="Shop"||tab=="Levels")
                {
                    foreach(var scroll in menu.GetComponentsInChildren<ScrollRect>(false).Where(s=>s.vertical))
                    {
                        var original=scroll.verticalNormalizedPosition;
                        foreach(var end in new[]{0f,1f})
                        {
                            scroll.StopMovement();scroll.verticalNormalizedPosition=end;Canvas.ForceUpdateCanvases();yield return new WaitForSecondsRealtime(.15f);
                            var viewport=ScreenBounds(scroll.viewport);var bar=ScreenBounds((RectTransform)menu.transform.Find("Content/Layers/Pages/BottomBar"));
                            Assert.That(viewport.yMin,Is.GreaterThanOrEqualTo(bar.yMax-2f),"Scroll viewport stays above fixed navigation: "+tab);
                            CheckButtons(menu.transform,device+" "+tab+" scroll="+end);yield return Capture(device,(tab=="Levels"?"Map":tab)+(end==0?"Bottom":"Top"));
                        }
                        scroll.verticalNormalizedPosition=original;
                    }
                }
            }
            yield return PopupFamilies(device,menu);
            for(var level=1;level<=7;level++)
            {
                yield return GameplayTestSupport.LoadLevel(level);yield return new WaitForSecondsRealtime(.4f);
                var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();CheckButtons(view.transform,device+" Gameplay"+level);
                var hud=view.transform.Find("Safe Area/Layers/HUD");var bar=(RectTransform)hud.Find("Tool Navigation");
                Assert.That(ScreenBounds(bar).yMin,Is.EqualTo(0).Within(2));var edge=ScreenBounds((RectTransform)bar.Find("Top Edge")).center.y;
                var tray=ScreenBounds((RectTransform)typeof(FirstLevelView).GetField("storageTray",Flags).GetValue(view));
                foreach(var control in Enumerable.Range(1,4).Select(i=>(RectTransform)bar.Find("Tool "+i)).Concat(new[]{(RectTransform)hud.Find("Level Settings")}))
                {var bounds=ScreenBounds(control);Assert.That(bounds.center.y,Is.EqualTo(edge).Within(1));Assert.That(tray.yMin,Is.GreaterThan(bounds.yMax));}
                yield return Capture(device,"Gameplay"+level);
            }
            foreach(var level in new[]{1,2})
            {
                yield return GameplayTestSupport.LoadLevel(level,true);yield return new WaitForSecondsRealtime(.5f);yield return Capture(device,"Tutorial"+level);
                var guide=UnityEngine.Object.FindObjectOfType<FirstLevelView>().transform.Find("Safe Area/Layers/Guides/"+(level==1?"First Level Tutorial":"Zoom Tutorial"));
                Assert.That(guide,Is.Not.Null);Assert.That(guide.gameObject.activeInHierarchy,Is.True);
            }
        }
    }
    private void CheckGameplayHeader(string label)
    {
        Canvas.ForceUpdateCanvases();
        var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var hud=view.transform.Find("Safe Area/Layers/HUD");
        var timer=(RectTransform)hud.Find("Gameplay Countdown");
        var bounds=ScreenBounds(timer);var safe=UnityEngine.Device.Screen.safeArea;
        var scale=timer.lossyScale.x;
        Assert.That((bounds.xMin-safe.xMin)/scale,Is.EqualTo(12f).Within(.15f),label+" timer left");
        Assert.That((safe.yMax-bounds.yMax)/scale,Is.EqualTo(1f).Within(.15f),label+" timer top");
        Assert.That(timer.rect.size,Is.EqualTo(new Vector2(250,35)));
        Assert.That(timer.GetComponentsInChildren<Graphic>(true).All(g=>!g.raycastTarget),Is.True);
        Assert.That(timer.Find("Time").GetComponent<Text>().font.name,Is.EqualTo("MikadoBlack"));
        var watch=(RectTransform)timer.Find("Stopwatch");
        var watchBounds=ScreenBounds(watch);
        Assert.That(watch.rect.size,Is.EqualTo(new Vector2(49,54)));
        Assert.That(watch.anchoredPosition.y,Is.EqualTo(((RectTransform)timer.Find("Timer Panel")).anchoredPosition.y),"Clock and panel share a vertical center");
        Assert.That(watchBounds.Overlaps(ScreenBounds((RectTransform)timer.Find("Timer Panel"))),Is.True,"Clock overlaps panel left edge");
        Assert.That(watchBounds.xMin,Is.GreaterThanOrEqualTo(safe.xMin));
        Assert.That(watchBounds.yMax,Is.LessThanOrEqualTo(UnityEngine.Device.Screen.height));
        // All supported portrait iPhones have a central top cutout; reserve an even wider70percent exclusion.
        var notchExclusion=new Rect(safe.xMin+safe.width*.15f,safe.yMax,safe.width*.7f,UnityEngine.Device.Screen.height-safe.yMax);
        Assert.That(watchBounds.Overlaps(notchExclusion),Is.False,label+" clock avoids notch");
        var timerText=timer.Find("Time").GetComponent<Text>();
        Assert.That(timerText.fontSize,Is.EqualTo(42));
        var inkMin=float.PositiveInfinity;var inkMax=float.NegativeInfinity;var inkLeft=float.PositiveInfinity;
        foreach(var vertex in timerText.cachedTextGenerator.verts)
        {
            var screen=RectTransformUtility.WorldToScreenPoint(null,timerText.rectTransform.TransformPoint(vertex.position/timerText.pixelsPerUnit));
            inkMin=Mathf.Min(inkMin,screen.y);inkMax=Mathf.Max(inkMax,screen.y);
            if(vertex.color.a>0)inkLeft=Mathf.Min(inkLeft,screen.x);
        }
        Assert.That(watchBounds.xMax,Is.LessThan(inkLeft),label+" clock avoids digits");
        Assert.That(inkMax,Is.LessThanOrEqualTo(safe.yMax+.5f),label+" numeral ink avoids notch");
        for(var i=1;i<=3;i++)
        {
            var box=(RectTransform)hud.Find("Order "+i);var boxBounds=ScreenBounds(box);
            Assert.That(box.anchoredPosition.y,Is.EqualTo(674f).Within(.1f));
            Assert.That(box.rect.size,Is.EqualTo(new Vector2(200,138)),"Preserve basket size");
            Assert.That(bounds.yMin,Is.GreaterThan(boxBounds.yMax),label+" header/basket overlap");
            Assert.That(inkMin,Is.GreaterThan(boxBounds.yMax),label+" numeral ink avoids basket");
            // The circular clock may extend beside the basket's transparent upper-left corner.
            if(watchBounds.Overlaps(boxBounds))
                Assert.That(watchBounds.xMax,Is.LessThan(boxBounds.xMin+50f*scale),label+" clock stays beside the basket corner");
            var badge=(RectTransform)box.Find("Count Badge");
            var point=RectTransformUtility.WorldToScreenPoint(null,badge.TransformPoint(new Vector2(0,badge.rect.yMin)))-Vector2.up*12f*scale;
            Assert.That((bool)typeof(FirstLevelView).GetMethod("CanUseBoard",Flags).Invoke(view,new object[]{point,null}),Is.True,label+" space beneath raised basket stays tappable");
        }
        var dev=UnityEngine.Object.FindObjectOfType<DeveloperPanelView>();
        Assert.That(dev,Is.Not.Null);
        var entry=(RectTransform)dev.transform.Find("Safe Area/DEV");var entryBounds=ScreenBounds(entry);
        Assert.That(entryBounds.center.x,Is.GreaterThan(safe.center.x),label+" DEV right");
        Assert.That(entryBounds.yMin,Is.GreaterThan(ScreenBounds((RectTransform)hud.Find("Order 3")).yMax),label+" DEV/basket overlap");
        Assert.That(bounds.Overlaps(entryBounds),Is.False);
        report.Add(label+" | timer="+bounds+" | DEV="+entryBounds+" | safe="+safe);
    }
    [UnityTest]public IEnumerator GameplayHeaderFitsFifteenIPhoneProfilesAndAllSevenLevels()
    {
        var profiles=new[]{"Apple iPhone 11","Apple iPhone 11 Pro","Apple iPhone 11 Pro Max","Apple iPhone 12","Apple iPhone 12 mini","Apple iPhone 12 Pro","Apple iPhone 12 Pro Max","Apple iPhone 13","Apple iPhone 13 mini","Apple iPhone 13 Pro","Apple iPhone 13 Pro Max","Apple iPhone 14","Apple iPhone 14 Plus","Apple iPhone 14 Pro","Apple iPhone 14 Pro Max"};
        foreach(var device in profiles)
        {
            Device(device);yield return new WaitForSecondsRealtime(.2f);
            yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(.85f);
            typeof(FirstLevelView).GetMethod("OnApplicationFocus",Flags).Invoke(UnityEngine.Object.FindObjectOfType<FirstLevelView>(),new object[]{true});
            CheckGameplayHeader(device+" Level01");
            if(device=="Apple iPhone 11"||device=="Apple iPhone 14 Pro")yield return Capture(device,"RaisedGameplayHeader");
        }
        for(var level=2;level<=7;level++)
        {
            yield return GameplayTestSupport.LoadLevel(level);yield return new WaitForSecondsRealtime(.85f);
            typeof(FirstLevelView).GetMethod("OnApplicationFocus",Flags).Invoke(UnityEngine.Object.FindObjectOfType<FirstLevelView>(),new object[]{true});
            CheckGameplayHeader("Apple iPhone 14 Pro Max Level"+level);
            if(level==3)yield return Capture("Apple iPhone 14 Pro Max","RaisedGameplayHeaderLevel03");
        }
    }
    [UnityTest]public IEnumerator StorageFailurePopupFitsIPhone11Through14()
    {
        foreach(var device in new[]{"Apple iPhone 11","Apple iPhone 12 mini","Apple iPhone 13 Pro Max","Apple iPhone 14 Pro"})
        {
            Device(device);yield return new WaitForSecondsRealtime(.2f);
            yield return GameplayTestSupport.LoadLevel(3);yield return new WaitForSecondsRealtime(.6f);
            var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
            var prefab=Resources.Load<GameObject>(StorageFullFailurePopupView.ResourceKey);
            var popup=UnityEngine.Object.Instantiate(prefab,view.transform.Find("Safe Area/Layers/Popups"),false).GetComponent<StorageFullFailurePopupView>();
            try
            {
                typeof(StorageFullFailurePopupView).GetMethod("Initialize",Flags).Invoke(popup,new object[]{null,new Action(()=>{}),new Action(()=>{})});
                popup.Open(null);yield return new WaitForSecondsRealtime(.5f);
                CheckButtons(popup.transform,device+" StorageFullFailure");yield return Capture(device,"StorageFailurePolished");
                var dim=ScreenBounds((RectTransform)popup.transform.Find("DimBackground"));
                Assert.That(dim.xMin,Is.LessThanOrEqualTo(1));Assert.That(dim.yMin,Is.LessThanOrEqualTo(1));
                Assert.That(dim.xMax,Is.GreaterThanOrEqualTo(UnityEngine.Device.Screen.width-1));Assert.That(dim.yMax,Is.GreaterThanOrEqualTo(UnityEngine.Device.Screen.height-1));
            }
            finally{UnityEngine.Object.Destroy(popup.gameObject);}
            yield return null;
        }
    }
    [UnityTest]public IEnumerator TimeoutAndFailureLoadingArtworkFitIPhone11Through14()
    {
        foreach(var device in new[]{"Apple iPhone 11","Apple iPhone 12 mini","Apple iPhone 13 Pro Max","Apple iPhone 14 Pro"})
        {
            Device(device);yield return new WaitForSecondsRealtime(.2f);
            yield return GameplayTestSupport.LoadLevel(3);yield return new WaitForSecondsRealtime(2.5f);
            var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
            var instance=UnityEngine.Object.Instantiate(Resources.Load<GameObject>(TimeExpiredPopupView.ResourceKey),view.transform.Find("Safe Area/Layers/Popups"),false);
            UiSceneFade fade=null;
            try
            {
                var popup=instance.GetComponent<TimeExpiredPopupView>();
                typeof(TimeExpiredPopupView).GetMethod("Initialize",Flags).Invoke(popup,new object[]{null,new Action(()=>{}),new Action(()=>{})});
                popup.Open(null);yield return new WaitForSecondsRealtime(.5f);
                CheckButtons(popup.transform,device+" Timeout");yield return Capture(device,"TimeoutDarkDim");
                Assert.That(instance.transform.Find("DimBackground").GetComponent<Image>().color.a,Is.EqualTo(.97f).Within(.001));
                var ready=false;Assert.That(UiSceneFade.Begin(()=>true,()=>ready,()=>{}),Is.True);
                yield return new WaitForSecondsRealtime(.3f);fade=UnityEngine.Object.FindObjectOfType<UiSceneFade>();Assert.That(fade,Is.Not.Null);
                Assert.That(fade.Opacity,Is.EqualTo(1));
                var art=fade.transform.Find("Transition");
                var percent=art.Find("ProgressFrame/Percent").GetComponent<Text>();
                Assert.That(int.Parse(percent.text.TrimEnd('%')),Is.InRange(90,99),"Keep progress below 100 until destination readiness");
                var bg=ScreenBounds((RectTransform)art.Find("Background"));
                Assert.That(bg.xMin,Is.LessThanOrEqualTo(1));Assert.That(bg.yMin,Is.LessThanOrEqualTo(1));
                Assert.That(bg.xMax,Is.GreaterThanOrEqualTo(UnityEngine.Device.Screen.width-1));Assert.That(bg.yMax,Is.GreaterThanOrEqualTo(UnityEngine.Device.Screen.height-1));
                var bar=ScreenBounds((RectTransform)art.Find("ProgressFrame"));var safe=UnityEngine.Device.Screen.safeArea;
                Assert.That(bar.yMin,Is.GreaterThanOrEqualTo(safe.yMin));Assert.That(bar.xMin,Is.GreaterThanOrEqualTo(safe.xMin));Assert.That(bar.xMax,Is.LessThanOrEqualTo(safe.xMax));
                yield return Capture(device,"FailureLoadingArtwork");
                ready=true;yield return new WaitForSecondsRealtime(.4f);Assert.That(UnityEngine.Object.FindObjectOfType<UiSceneFade>(),Is.Null);
            }
            finally
            {
                if(fade!=null)UnityEngine.Object.Destroy(fade.gameObject);
                UnityEngine.Object.Destroy(instance);
            }
            yield return null;
        }
    }
    [UnityTest]public IEnumerator ExistingTwelveProfilesKeepFixedNavigationAndRimClearance()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();
        foreach(var device in new[]{"Apple iPhone 12","Apple iPhone 12 mini","Apple iPhone 12 Pro","Apple iPhone 12 Pro Max","Apple iPhone 13","Apple iPhone 13 mini","Apple iPhone 13 Pro","Apple iPhone 13 Pro Max","Apple iPhone 14","Apple iPhone 14 Plus","Apple iPhone 14 Pro","Apple iPhone 14 Pro Max"})
        {
            Device(device);yield return new WaitForSecondsRealtime(.5f);var menu=UnityEngine.Object.FindObjectOfType<MainMenuView>();
            foreach(var tab in new[]{"Shop","Rank","Team","Levels","Home"})
            {menu.transform.Find("Content/Layers/Pages/SafeArea/Navigation/"+tab+"Tab").GetComponent<Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(.2f);}
            yield return new WaitForSecondsRealtime(.3f);CheckNavigation(menu,device);yield return Capture(device,"Home");
        }
    }
}
#endif
