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
public sealed class SecondLevelZoomTutorialPlayModeTests
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private static FirstLevelView View=>UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static T Field<T>(string name)=>(T)typeof(FirstLevelView).GetField(name,Private).GetValue(View);
    private static Transform Guide=>View.transform.Find("Safe Area/Layers/Guides/Zoom Tutorial");
    private static object Layout=>Field<Component>("portraitScale");
    private static float Zoom=>(float)Layout.GetType().GetProperty("ZoomFactor",Private|BindingFlags.Public).GetValue(Layout);
    private static Vector2 Focus=>RectTransformUtility.WorldToScreenPoint(null,Field<RectTransform>("board").TransformPoint(new Vector2(0,-100)));
    private static ViewportContact C(int id,Vector2 point,TouchPhase phase=TouchPhase.Moved)=>new ViewportContact(id,point,phase);
    private static void Contacts(params ViewportContact[] contacts)=>typeof(FirstLevelView).GetMethod("ProcessViewportContacts",Private).Invoke(View,new object[]{contacts});
    [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup(){Time.timeScale=1;yield return SceneManager.LoadSceneAsync("MainMenu");FirstLevelView.EditorPreviewLevel=1;AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private static IEnumerator Ready(){yield return GameplayTestSupport.LoadLevel(2,true);yield return new WaitForSecondsRealtime(.8f);Assert.That(Guide,Is.Not.Null,"Second-level animated zoom guide is missing.");Assert.That(Guide.gameObject.activeInHierarchy,Is.True);}
    private static Vector3[] HandVertices(Graphic hand)
    {
        var mesh=new Mesh();using(var vh=new VertexHelper()){hand.GetType().GetMethod("OnPopulateMesh",Private|BindingFlags.DeclaredOnly).Invoke(hand,new object[]{vh});vh.FillMesh(mesh);}
        var points=mesh.vertices;UnityEngine.Object.Destroy(mesh);return points;
    }
    [UnityTest]public IEnumerator FingerMeshAnimatesUnscaledWhileWristSceneAndHudRemainFixed()
    {
        yield return Ready();Time.timeScale=0;var hand=Guide.Find("Hand").GetComponent<Graphic>();Assert.That(hand.mainTexture,Is.Not.Null);
        Assert.That(Guide.GetComponentsInChildren<Graphic>(true).All(g=>!g.raycastTarget),Is.True);
        var root=(RectTransform)Guide;var position=root.anchoredPosition;var room=Field<RectTransform>("board").parent;var roomScale=room.localScale;
        var tray=Field<RectTransform>("storageTray");var trayPosition=tray.position;var mesh=HandVertices(hand);var arrow=(RectTransform)Guide.Find("Index Direction");var arrowPosition=arrow.anchoredPosition;var arrowTravel=0f;
        var deadline=Time.realtimeSinceStartup+.8f;
        while(Time.realtimeSinceStartup<deadline){arrowTravel=Mathf.Max(arrowTravel,Vector2.Distance(arrowPosition,arrow.anchoredPosition));yield return null;}
        var changed=HandVertices(hand);Assert.That(mesh.Length,Is.EqualTo(changed.Length));
        Assert.That(mesh.Select((p,i)=>Vector3.Distance(p,changed[i])).Max(),Is.GreaterThan(2));
        Assert.That(Vector3.Distance(mesh[0],changed[0]),Is.LessThan(.001f),"Wrist/palm base must remain fixed while fingers articulate.");
        Assert.That(arrowTravel,Is.GreaterThan(1));Assert.That(root.anchoredPosition,Is.EqualTo(position));
        Assert.That(room.localScale,Is.EqualTo(roomScale));Assert.That(tray.position,Is.EqualTo(trayPosition));Assert.That(Zoom,Is.EqualTo(1f));
    }
    [UnityTest]public IEnumerator PinchDismissesOnlyAfterActualScaleChangeAndCannotReturnUntilRestart()
    {
        yield return Ready();var focus=Focus;var a=focus+Vector2.left*70;var b=focus+Vector2.right*70;
        Contacts(C(1,a,TouchPhase.Began),C(2,b,TouchPhase.Began));yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True,"Two fingers down are not yet zoom.");
        Contacts(C(1,a+Vector2.right*12),C(2,b+Vector2.right*12));yield return new WaitForSecondsRealtime(.12f);Assert.That(Guide.gameObject.activeSelf,Is.True,"Pair translation does not zoom.");
        Contacts(C(1,focus+Vector2.left*100),C(2,focus+Vector2.right*100));yield return new WaitForSecondsRealtime(.25f);
        Assert.That(Zoom,Is.GreaterThan(1.01f));Assert.That(Guide.gameObject.activeSelf,Is.False);Contacts();yield return null;
        View.enabled=false;yield return null;View.enabled=true;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);
        typeof(FirstLevelView).GetMethod("Restart",Private).Invoke(View,null);yield return null;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);Assert.That(Zoom,Is.EqualTo(1f));
    }
    [UnityTest]public IEnumerator WheelAndHudContactsRespectExistingGatesAndMinimumZoom()
    {
        yield return Ready();var focus=Focus;View.OnScroll(new PointerEventData(EventSystem.current){position=focus,scrollDelta=Vector2.down*5});yield return new WaitForSecondsRealtime(.2f);
        Assert.That(Zoom,Is.EqualTo(1f));Assert.That(Guide.gameObject.activeSelf,Is.True,"Clamped wheel input does not count as zoom.");
        var hud=RectTransformUtility.WorldToScreenPoint(null,Field<RectTransform>("storageTray").position);
        Contacts(C(4,hud,TouchPhase.Began),C(5,hud+Vector2.right*30,TouchPhase.Began));Contacts(C(4,hud+Vector2.left*30),C(5,hud+Vector2.right*60));yield return null;Contacts();Contacts();yield return null;
        Assert.That(Zoom,Is.EqualTo(1f));Assert.That(Guide.gameObject.activeSelf,Is.True);
        View.OnScroll(new PointerEventData(EventSystem.current){position=focus,scrollDelta=Vector2.up*2});yield return new WaitForSecondsRealtime(.25f);
        Assert.That(Zoom,Is.GreaterThan(1.01f));Assert.That(Guide.gameObject.activeSelf,Is.False);
    }
    [UnityTest]public IEnumerator PortraitGuideFitsPlayableAreaAndCapturesActualAnimation()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        var directory="/private/tmp/second-level-gesture/runtime";System.IO.Directory.CreateDirectory(directory);
        foreach(var viewport in new[]{new Vector2Int(1170,2532),new Vector2Int(1284,2778),new Vector2Int(1179,2556)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Zoom guide verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            try
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();yield return Ready();yield return new WaitForSecondsRealtime(.4f);Time.timeScale=0;
                Assert.That(Screen.width,Is.EqualTo(viewport.x));Assert.That(Screen.height,Is.EqualTo(viewport.y));
                var corners=new Vector3[4];var tray=Field<RectTransform>("storageTray");tray.GetWorldCorners(corners);var lower=RectTransformUtility.WorldToScreenPoint(null,corners[1]).y;
                foreach(var graphic in Guide.GetComponentsInChildren<Graphic>())
                {
                    graphic.rectTransform.GetWorldCorners(corners);
                    foreach(var corner in corners){var point=RectTransformUtility.WorldToScreenPoint(null,corner);Assert.That(point.x,Is.InRange(1f,Screen.width-1f));Assert.That(point.y,Is.GreaterThan(lower+10));Assert.That(point.y,Is.LessThan(Screen.height*.8f));}
                }
                var data=new PointerEventData(EventSystem.current){position=Focus};var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);
                Assert.That(hits.Any(hit=>hit.gameObject.transform.IsChildOf(Guide)),Is.False,"All tutorial visuals must pass input through.");
                for(var frame=0;frame<(viewport.x==1170?8:1);frame++)
                {
                    typeof(FirstLevelView).GetField("zoomTutorialElapsed",Private).SetValue(View,frame*.1875f);
                    yield return null;var file=directory+"/guide-"+viewport.x+"x"+viewport.y+"-"+frame.ToString("00")+".png";if(System.IO.File.Exists(file))System.IO.File.Delete(file);
                    ScreenCapture.CaptureScreenshot(file);for(var i=0;i<120&&!System.IO.File.Exists(file);i++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
                }
                Time.timeScale=1;
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
    [UnityTest]public IEnumerator PendingGuideSuspendsForModalsPauseAndDisableAndIsOnlyInLevelTwo()
    {
        yield return Ready();Time.timeScale=0;var menu=ClutterHuntApp.Interface.GetModel<MenuModel>();menu.SettingsOpen.Value=true;yield return null;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);
        menu.SettingsOpen.Value=false;yield return null;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);
        View.SendMessage("OnApplicationPause",true);yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);View.SendMessage("OnApplicationPause",false);yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);
        View.enabled=false;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.False);View.enabled=true;yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);
        yield return GameplayTestSupport.LoadLevel(3,true);yield return null;Assert.That(Guide,Is.Null);
        yield return GameplayTestSupport.LoadLevel(2,true);yield return null;Assert.That(Guide.gameObject.activeSelf,Is.True);
    }
}
#endif
