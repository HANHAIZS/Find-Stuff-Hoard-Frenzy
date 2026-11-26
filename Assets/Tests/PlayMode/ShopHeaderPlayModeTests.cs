#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
public sealed class ShopHeaderPlayModeTests
{
    private object previous;private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("ShopHeaderTestCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }
    private static Transform Root=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Control(string path)=>Root.Find("Content/Layers/Pages/SafeArea/"+path);
    private static void Click(Transform t)
    {
        Assert.That(t,Is.Not.Null);var r=(RectTransform)t;
        var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
        Assert.That(hits.Count,Is.GreaterThan(0),t.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    private static Rect Bounds(RectTransform r)
    {
        var c=new Vector3[4];r.GetWorldCorners(c);return Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y);
    }
    private static Rect CurrencyBounds(Transform t)
    {
        var result=Bounds((RectTransform)t.Find("AmountPanel"));var icon=Bounds((RectTransform)t.Find("Icon"));return Rect.MinMaxRect(Mathf.Min(result.xMin,icon.xMin),Mathf.Min(result.yMin,icon.yMin),Mathf.Max(result.xMax,icon.xMax),Mathf.Max(result.yMax,icon.yMax));
    }
    [UnityTest] public IEnumerator ShopTitleHasOneSymmetricRoundedEdge()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu"); yield return null;
        Click(Control("Navigation/ShopTab")); yield return new WaitForSecondsRealtime(.6f);
        var text=Control("PageContent/ShopContent/Heading/Title").GetComponent<Text>();
        Assert.That(text.GetComponents<IMeshModifier>().Length,Is.EqualTo(1),"A single stroke must own the title edge.");
        Assert.That(text.GetComponents<Shadow>(),Is.Empty,"Remove legacy outline and directional shadow copies.");
        Canvas.ForceUpdateCanvases(); yield return null; Canvas.ForceUpdateCanvases();
        var mesh=text.canvasRenderer.GetMesh(); Assert.That(mesh,Is.Not.Null);
        var inkMin=Vector2.positiveInfinity;var inkMax=Vector2.negativeInfinity;
        var edgeMin=Vector2.positiveInfinity;var edgeMax=Vector2.negativeInfinity;
        var vertices=mesh.vertices;var colors=mesh.colors32;var edgeCount=0;
        for(var i=0;i<vertices.Length;i++)
        {
            var c=colors[i];var point=(Vector2)vertices[i];
            if(c.r==255&&c.g==255&&c.b==255){inkMin=Vector2.Min(inkMin,point);inkMax=Vector2.Max(inkMax,point);}
            else if(c.r==4&&c.g==29&&c.b==109){edgeMin=Vector2.Min(edgeMin,point);edgeMax=Vector2.Max(edgeMax,point);edgeCount++;}
        }
        Assert.That(edgeCount,Is.GreaterThan(0));
        Assert.That(inkMin.x-edgeMin.x,Is.EqualTo(6).Within(.02));
        Assert.That(edgeMax.x-inkMax.x,Is.EqualTo(6).Within(.02));
        Assert.That(inkMin.y-edgeMin.y,Is.EqualTo(6).Within(.02));
        Assert.That(edgeMax.y-inkMax.y,Is.EqualTo(6).Within(.02));
    }
    [UnityTest]public IEnumerator ShopAwningClearsAnimatedWalletAndRestoresAuthoredPositions()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(gameType);var previousIndex=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Shop awning verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                yield return SceneManager.LoadSceneAsync("MainMenu");for(var f=0;f<10;f++)yield return null;
                Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.5f);
                var coins=(RectTransform)Control("WalletHud/Coins");var energy=(RectTransform)Control("WalletHud/Energy");var originalCoins=coins.anchoredPosition;var originalEnergy=energy.anchoredPosition;
                Click(Control("Navigation/ShopTab"));
                Assert.That(Control("PageContent/ShopContent/Heading").GetComponent<CanvasGroup>().alpha,Is.EqualTo(1f),"Shop title must appear in the same frame as its page.");
                Assert.That(coins.anchoredPosition,Is.EqualTo(originalCoins),"Tab click must not snap wallet endpoints.");
                yield return new WaitForSecondsRealtime(.05f);
                Assert.That(coins.anchoredPosition.x,Is.LessThan(originalCoins.x),"Coins must move outward for SHOP.");
                Assert.That(energy.anchoredPosition.x,Is.GreaterThan(originalEnergy.x));
                var moving=coins.anchoredPosition;
                Click(Control("Navigation/HomeTab"));Assert.That(coins.anchoredPosition,Is.EqualTo(moving),"Reverse click must keep current position.");
                yield return new WaitForSecondsRealtime(.04f);Click(Control("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.5f);Canvas.ForceUpdateCanvases();
                var header=Root.Find("Content/Layers/Pages/Background/ShopAwning");Assert.That(header,Is.Not.Null);Assert.That(header.gameObject.activeSelf,Is.True);
                Assert.That(header.GetComponent<Image>().sprite.name,Is.EqualTo("Awning"));
                var heading=Control("PageContent/ShopContent/Heading");var title=heading.Find("Title").GetComponent<Text>();Assert.That(title.text,Is.EqualTo("Shop"));Assert.That(title.font.name,Does.Contain("Mikado"));
                Assert.That(heading.GetComponent<CanvasGroup>().alpha,Is.EqualTo(1f).Within(.01f));
                var titleBounds=Bounds((RectTransform)heading);var cb=CurrencyBounds(coins);var eb=CurrencyBounds(energy);
                Assert.That(cb.xMax,Is.LessThan(titleBounds.xMin-5));Assert.That(eb.xMin,Is.GreaterThan(titleBounds.xMax+5));
                Assert.That(cb.xMin,Is.GreaterThanOrEqualTo(0));Assert.That(eb.xMax,Is.LessThanOrEqualTo(Screen.width));
                foreach(var g in header.GetComponentsInChildren<Graphic>())Assert.That(g.raycastTarget,Is.False);
                var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();var before=wallet.Coins.Value;Click(coins.Find("Add"));Assert.That(wallet.Coins.Value,Is.EqualTo(before));Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Shop));
                Assert.That(Control("SettingsButton").gameObject.activeInHierarchy,Is.False);
                var folder=Environment.GetEnvironmentVariable("CLUTTER_HUNT_CAPTURE_DIR")??Application.temporaryCachePath;Directory.CreateDirectory(folder);
                var file=Path.Combine(folder,"Shop-Awning-"+viewport.x+"x"+viewport.y+".png");ScreenCapture.CaptureScreenshot(file);for(var f=0;f<20;f++)yield return null;Assert.That(File.Exists(file),Is.True);
                var id=header.GetInstanceID();
                foreach(var name in new[]{"Rank","Team","Levels","Home"})
                {
                    Click(Control("Navigation/"+name+"Tab"));yield return new WaitForSecondsRealtime(.5f);
                    Assert.That(header.gameObject.activeSelf,Is.False);Assert.That(Vector2.Distance(coins.anchoredPosition,originalCoins),Is.LessThan(.01f));Assert.That(Vector2.Distance(energy.anchoredPosition,originalEnergy),Is.LessThan(.01f));
                    Click(Control("Navigation/ShopTab"));
                    Assert.That(heading.gameObject.activeInHierarchy,Is.True);
                    Assert.That(heading.GetComponent<CanvasGroup>().alpha,Is.EqualTo(1f),name+" to Shop must reveal the title synchronously.");
                    yield return new WaitForSecondsRealtime(.5f);
                }
                Click(Control("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.5f);
                Assert.That(Control("SettingsButton").gameObject.activeInHierarchy,Is.True);
                Click(Control("SettingsButton"));yield return null;Click(Control("Navigation/ShopTab"));Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Selected.Value,Is.EqualTo(MenuTab.Home));UnityEngine.Object.FindObjectOfType<SettingsPopupView>().Close();yield return null;
                Click(Control("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.5f);Assert.That(Root.Find("Content/Layers/Pages/Background/ShopAwning").GetInstanceID(),Is.EqualTo(id));
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,previousIndex,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
}
#endif
