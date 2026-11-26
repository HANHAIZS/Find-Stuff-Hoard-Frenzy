using System.Collections;
using System.Reflection;
using ClutterHunt;
using NUnit.Framework;
using QFramework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed class ExtraStoragePlayModeTests
{
    private object previous;
    private System.Action<ClutterHuntApp> previousPatch;
    private static System.Reflection.FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>)
        .GetField("mArchitecture",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic);
    [SetUp] public void SetUp()
    {
        previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);
        ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<GameFoundation.Save.ISaveStore>(new GameFoundation.Save.MemorySaveStore());
    }
    [UnityTearDown] public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("StorageCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }

    [UnityTest] public IEnumerator AllSevenLevelsHaveOpenStorageAndInertToolsAndWorkingSettings()
    {
        for(var level=1;level<=7;level++)
        {
            yield return GameplayTestSupport.LoadLevel(level);for(var i=0;i<8;i++)yield return null;
            var view=Object.FindObjectOfType<FirstLevelView>();var hud=view.transform.Find("Safe Area/Layers/HUD");
            foreach(var button in view.GetComponentsInChildren<Button>(true))if(button.name!="DimBackground"&&button.name!="Backdrop")Assert.That(button.GetComponent<UiButtonPress>(),Is.Not.Null,button.name);
            var m=ClutterHuntApp.Interface.GetModel<LevelModel>();Assert.That(m.OrderSlotCount,Is.EqualTo(3));Assert.That(m.CurrentStashCapacity,Is.EqualTo(7));
            Assert.That(hud.Find("Locked Order"),Is.Null);var tray=hud.Find("Stash Tray");Assert.That(tray.GetComponent<Image>().sprite.name,Is.EqualTo("Tray"));
            for(var i=1;i<=7;i++){Assert.That(tray.Find("Slot "+i+"/Stored Item"),Is.Not.Null);Assert.That(m.IsStashSlotOpen(i-1),Is.True);}
            var remaining=m.RemainingCount;
            while(ClutterHuntApp.Interface.GetModel<WalletModel>().Energy.Value<5)
                ClutterHuntApp.Interface.SendCommand(new AddWalletBalanceCommand(WalletCurrency.Energy));
            var board=(RectTransform)typeof(FirstLevelView).GetField("board",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(view);
            var trayRect=(RectTransform)tray;var lower=trayRect.anchoredPosition.y+trayRect.rect.height*.5f*trayRect.localScale.y;
            var upper=float.PositiveInfinity;
            for(var order=1;order<=3;order++){var badge=(RectTransform)hud.Find("Order "+order+"/Count Badge");upper=Mathf.Min(upper,hud.InverseTransformPoint(badge.TransformPoint(new Vector2(0,badge.rect.yMin))).y-8f);}
            for(var item=0;item<m.Definition.placements.Length;item++)
            {
                var placement=m.Definition.placements[item];var min=float.PositiveInfinity;var max=float.NegativeInfinity;
                var shape=m.Definition.shapes[placement.shape];var vertices=new System.Collections.Generic.List<Vector2>();
                if(shape.outline!=null)vertices.AddRange(shape.outline);
                if(shape.rings!=null)foreach(var ring in shape.rings)vertices.AddRange(ring.points);
                Assert.That(vertices,Is.Not.Empty);
                foreach(var vertex in vertices)
                {
                    var local=placement.position+(Vector2)(Quaternion.Euler(0,0,placement.angle)*(Vector3)Vector2.Scale(vertex,placement.scale));
                    var y=hud.InverseTransformPoint(board.TransformPoint(local)).y;min=Mathf.Min(min,y);max=Mathf.Max(max,y);
                }
                Assert.That(max,Is.GreaterThan(lower+4),"Level "+level+" item "+item+" must extend above the tray");
                Assert.That(min,Is.LessThan(upper),"Level "+level+" item "+item+" must extend below the actual order HUD input boundary");
                var testY=Mathf.Clamp((min+max)*.5f,lower+1f,upper-1f);
                var testPoint=RectTransformUtility.WorldToScreenPoint(null,hud.TransformPoint(new Vector2(0,testY)));
                Assert.That((bool)typeof(FirstLevelView).GetMethod("CanUseBoard",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,new object[]{testPoint,null}),Is.True,"The visible item band must accept board input.");
            }
            for(var i=1;i<=4;i++)
            {
                var tool=hud.Find("Tool Navigation/Tool "+i);
                Assert.That(tool.GetComponent<Button>().interactable,Is.False,"Level "+level+" tool "+i+" is locked.");
                Assert.That(tool.Find("Icon").GetComponent<Image>().sprite.name,Is.EqualTo("ToolLock"));
                Assert.That(tool.Find("Icon").GetComponent<Image>().color,Is.EqualTo(Color.white));
                Assert.That(tool.GetComponent<Image>().canvasRenderer.GetColor(),Is.EqualTo(Color.white),"Locked base retains its blue art without disabled tint.");
                Click(tool);
            }
            Assert.That(m.RemainingCount,Is.EqualTo(remaining));
            Click(hud.Find("Level Settings"));yield return new WaitForSecondsRealtime(.76f);Assert.That(Object.FindObjectOfType<LevelSettingsPopupView>(),Is.Not.Null);
            var rail=Object.FindObjectOfType<LevelSettingsPopupView>();rail.Close();yield return new WaitForSecondsRealtime(.52f);yield return null;
            typeof(LevelModel).GetProperty("Status").SetValue(m,LevelStatus.Failed);
            typeof(FirstLevelView).GetMethod("ShowResult",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(view,null);yield return null;
            Click(view.transform.Find("Safe Area/Layers/Popups/Result Modal/PopupContent/Replay"));yield return null;
            Assert.That(m.OrderSlotCount,Is.EqualTo(3));Assert.That(m.CurrentStashCapacity,Is.EqualTo(7));
        }
    }
    [UnityTest] public IEnumerator StorageToolbarPortraitCaptures()
    {
#if UNITY_EDITOR
        var asm=typeof(UnityEditor.Editor).Assembly;var st=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(st).GetProperty("instance").GetValue(null,null);
        var group=st.GetProperty("currentGroup").GetValue(sizes,null);var gt=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gt);var original=(int)gt.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var vp in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=System.Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),System.Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),vp.x,vp.y,"Storage HUD");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            gt.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
            try
            {
                foreach(var level in new[]{1,3,7})
                {
                    yield return GameplayTestSupport.LoadLevel(level);for(var i=0;i<12;i++)yield return null;
                    var view=Object.FindObjectOfType<FirstLevelView>();var hud=view.transform.Find("Safe Area/Layers/HUD");Canvas.ForceUpdateCanvases();
                    foreach(var name in new[]{"Stash Tray","Tool Navigation/Tool 1","Tool Navigation/Tool 4","Level Settings","Order 1","Order 3"})
                    {
                        var r=(RectTransform)hud.Find(name);var corners=new Vector3[4];r.GetWorldCorners(corners);
                        var bottom=name.StartsWith("Tool Navigation")||name=="Level Settings" ? -24f*vp.y/1560f : 0f;
                        foreach(var c in corners){Assert.That(c.x,Is.InRange(0f,(float)vp.x),name);Assert.That(c.y,Is.InRange(bottom,(float)vp.y),name);}
                    }
                    System.IO.Directory.CreateDirectory("/private/tmp/clutter-storage-ui");
                    var file="/private/tmp/clutter-storage-ui/Level"+level+"-"+vp.x+"x"+vp.y+".png";
                    ScreenCapture.CaptureScreenshot(file);for(var i=0;i<15;i++)yield return null;
                    Assert.That(System.IO.File.Exists(file),Is.True);
                }
            }
            finally{gt.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
#endif
    }

    private static void Click(Transform control)
    {
        var rect = (RectTransform)control;
        Canvas.ForceUpdateCanvases();
        var point = RectTransformUtility.WorldToScreenPoint(null, rect.position);
        var click = new PointerEventData(EventSystem.current) { position = point };
        var hits = new System.Collections.Generic.List<RaycastResult>();
        EventSystem.current.RaycastAll(click, hits);
        Assert.That(hits, Is.Not.Empty, control.name);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, click, ExecuteEvents.pointerClickHandler),
            Is.EqualTo(control.gameObject), control.name);
    }
}
