#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class MainMenuBottomNavigationPlayModeTests
{
    private object previous; private Action<ClutterHuntApp> patch; private Scene loaded;
    private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    [SetUp] public void Setup() { previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore()); }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        if(loaded.IsValid()&&loaded.isLoaded){var clean=SceneManager.CreateScene("MenuBottomCleanup");SceneManager.SetActiveScene(clean);yield return SceneManager.UnloadSceneAsync(loaded);}
        App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private IEnumerator Load(){yield return SceneManager.LoadSceneAsync("MainMenu");loaded=SceneManager.GetActiveScene();yield return new WaitForSecondsRealtime(.35f);}
    private static Rect Bounds(RectTransform rect,RectTransform space)
    {
        var c=new Vector3[4];rect.GetWorldCorners(c);var a=(Vector2)space.InverseTransformPoint(c[0]);var b=(Vector2)space.InverseTransformPoint(c[2]);return Rect.MinMaxRect(a.x,a.y,b.x,b.y);
    }
    private static void Layout(MainMenuView view)=>typeof(MainMenuView).GetMethod("LayoutTabs",Private).Invoke(view,null);
    private static void Advance(MainMenuView view){for(var i=0;i<12;i++)typeof(MainMenuView).GetMethod("AdvanceSelection",Private).Invoke(view,new object[]{.05f});}
    private static void Check(MainMenuView view)
    {
        var root=(RectTransform)view.transform;var pages=(RectTransform)root.Find("Content/Layers/Pages");var safe=(RectTransform)pages.Find("SafeArea");var nav=(RectTransform)safe.Find("Navigation");
        var screen=root.rect;var usable=Bounds(safe,root);var bar=Bounds((RectTransform)pages.Find("BottomBar"),root);var cap=Bounds((RectTransform)nav.Find("SelectionFrame"),root);
        Assert.That(bar.yMin,Is.LessThanOrEqualTo(screen.yMin+.1f));Assert.That(bar.xMin,Is.LessThanOrEqualTo(screen.xMin+.1f));Assert.That(bar.xMax,Is.GreaterThanOrEqualTo(screen.xMax-.1f));
        Assert.That(bar.height,Is.EqualTo(128f).Within(.1f),"The normal bar height is fixed; safe-area insets must not make it taller.");
        Assert.That(cap.height,Is.EqualTo(168f).Within(.1f),"The selected surface has a fixed crest height.");
        Assert.That(cap.yMin,Is.EqualTo(screen.yMin).Within(.1f));
        var play=(RectTransform)safe.Find("PageContent/HomeContent/PlayButton");
        Assert.That(Bounds(play,root).yMin-cap.yMax,Is.EqualTo(21f).Within(.2f),"The start control keeps its authored clearance above the fixed bar.");
        var gloss=(RectTransform)nav.Find("GlossBackground");Assert.That(!gloss.gameObject.activeSelf||Bounds(gloss,root).yMin<=screen.yMin+.1f,Is.True,"A second gradient must not end at the safe boundary and expose a dark seam.");
        foreach(var name in new[]{"Shop","Rank","Home","Team","Levels"})
        {
            var tab=(RectTransform)nav.Find(name+"Tab");var hit=Bounds(tab,root);Assert.That(hit.yMin,Is.GreaterThan(usable.yMin),"Navigation hit areas need safe-area clearance.");
            Assert.That(hit.xMin,Is.GreaterThanOrEqualTo(usable.xMin-.1f));Assert.That(hit.xMax,Is.LessThanOrEqualTo(usable.xMax+.1f));
            var icon=Bounds((RectTransform)tab.Find("Icon"),root);Assert.That(hit.Contains(icon.center),Is.True,"The visible icon center must belong to the safe touch target.");
            Assert.That(icon.yMax,Is.LessThanOrEqualTo(hit.yMax+.1f));
            Assert.That(hit.yMax-icon.yMax,Is.GreaterThanOrEqualTo(11.8f),"Icons must leave visible breathing room below the upper white rim.");
        }
    }
    private static void Click(Transform control)
    {
        Canvas.ForceUpdateCanvases();var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,control.position),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(control.gameObject));
    }
    [UnityTest] public IEnumerator LoweringIconsPreservesTheirOriginalSize()
    {
        yield return Load();var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();view.enabled=false;
        var safe=(RectTransform)view.transform.Find("Content/Layers/Pages/SafeArea");safe.anchorMin=Vector2.zero;safe.anchorMax=Vector2.one;
        Canvas.ForceUpdateCanvases();Layout(view);Advance(view);yield return null;Check(view);
        foreach(var name in new[]{"Shop","Rank","Home","Team","Levels"})
        {
            var tab=(RectTransform)safe.Find("Navigation/"+name+"Tab");var icon=(RectTransform)tab.Find("Icon");
            // Snapshot of the original responsive sizes before the rim-spacing work.
            Assert.That(icon.rect.height,Is.EqualTo(name=="Home"?121.4458f:100.3279f).Within(.1f),"Spacing must not shrink the original icon: "+name);
            var margin=Bounds(tab,(RectTransform)view.transform).yMax-Bounds(icon,(RectTransform)view.transform).yMax;
            Assert.That(margin,Is.EqualTo(name=="Home"?14f:16f).Within(.2f),"Only translate the icon lower: "+name);
        }
    }
    [UnityTest] public IEnumerator ChangingInsetsKeepsBarHeightFixedAndAllFiveTabsClickable()
    {
        yield return Load();var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();view.enabled=false;
        var safe=(RectTransform)view.transform.Find("Content/Layers/Pages/SafeArea");
        foreach(var inset in new[]{new Vector4(0,.04f,0,.06f),new Vector4(.04f,.045f,.02f,.08f),Vector4.zero})
        {
            safe.anchorMin=new Vector2(inset.x,inset.y);safe.anchorMax=new Vector2(1-inset.z,1-inset.w);Canvas.ForceUpdateCanvases();Layout(view);Advance(view);yield return null;Check(view);
            foreach(var name in new[]{"Shop","Rank","Home","Team","Levels","Home"})
            {
                var tab=(RectTransform)safe.Find("Navigation/"+name+"Tab");var point=tab.TransformPoint(tab.rect.center); // Button pivot is lower-left, so click its actual center.
                var data=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,point),button=PointerEventData.InputButton.Left};
                Canvas.ForceUpdateCanvases();
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty,name+" point="+point+" rect="+tab.rect+" canvas="+view.GetComponent<Canvas>().pixelRect+" cull="+tab.GetComponent<Image>().canvasRenderer.cull+" raycast="+tab.GetComponent<Image>().raycastTarget);
                Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(tab.gameObject));Advance(view);yield return null;Check(view);
                Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Selected.Value.ToString(),Is.EqualTo(name));
            }
        }
    }
    [UnityTest] public IEnumerator SelectedCrestKeepsItsMeshHeightWhenTheBottomInsetChanges()
    {
        yield return Load();var view=UnityEngine.Object.FindObjectOfType<MainMenuView>();view.enabled=false;
        var safe=(RectTransform)view.transform.Find("Content/Layers/Pages/SafeArea");var image=safe.Find("Navigation/SelectionFrame").GetComponent<Image>();var reference=-1f;
        foreach(var bottom in new[]{0f,.035f,.045f})
        {
            safe.anchorMin=new Vector2(0,bottom);safe.anchorMax=new Vector2(1,.94f);Canvas.ForceUpdateCanvases();Layout(view);Advance(view);Canvas.ForceUpdateCanvases();yield return null;
            var mesh=image.canvasRenderer.GetMesh();Assert.That(mesh,Is.Not.Null);var ys=mesh.vertices.Select(v=>Mathf.Round(v.y*100f)/100f).Distinct().OrderBy(v=>v).ToArray();
            Assert.That(ys.Length,Is.GreaterThanOrEqualTo(4),"The extensible selected surface needs an independently preserved top crest and bottom edge.");
            var crest=ys[ys.Length-1]-ys[ys.Length-2];if(reference<0)reference=crest;else Assert.That(crest,Is.EqualTo(reference).Within(.1f),"The cap must extend its body without stretching the crest.");
        }
    }
    [UnityTest] public IEnumerator HomeNavigationPaintsThePhysicalBottomWithoutSceneColoredPixels()
    {
        yield return Load();var path=System.IO.Path.Combine(Application.temporaryCachePath,"menu-bottom-"+Guid.NewGuid().ToString("N")+".png");var image=new Texture2D(2,2);
        try
        {
            ScreenCapture.CaptureScreenshot(path);for(var f=0;f<240&&!System.IO.File.Exists(path);f++)yield return null;Assert.That(System.IO.File.Exists(path),Is.True);yield return null;yield return null;
            ImageConversion.LoadImage(image,System.IO.File.ReadAllBytes(path));foreach(var x in new[]{image.width/10,image.width/2,image.width*9/10})
            {var color=image.GetPixel(x,1);Assert.That(color.b>.65f&&color.r<.2f,Is.True,"Bottom paint must belong to navigation, not garden/background leaking through art padding: "+color);}
        }
        finally{UnityEngine.Object.Destroy(image);if(System.IO.File.Exists(path))System.IO.File.Delete(path);}
    }
}
#endif
