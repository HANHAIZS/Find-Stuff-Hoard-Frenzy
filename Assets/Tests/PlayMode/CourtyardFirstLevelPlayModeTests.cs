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

public sealed class CourtyardFirstLevelPlayModeTests
{
    private object previous; private Action<ClutterHuntApp> patch;
    private UnityEditor.EditorWindow gameWindow; private int previousSize; private object sizeGroup; private int addedSize=-1;
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void Setup()
    {
        previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);
        ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);sizeGroup=group;var gt=asm.GetType("UnityEditor.GameView");
        gameWindow=UnityEditor.EditorWindow.GetWindow(gt);previousSize=(int)gt.GetProperty("selectedSizeIndex").GetValue(gameWindow,null);
        var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),720,1560,"Courtyard first level verification");
        group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
        addedSize=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
        gt.GetProperty("selectedSizeIndex").SetValue(gameWindow,addedSize,null);gameWindow.Show();gameWindow.Focus();
        asm.GetType("UnityEditor.PlayModeView").GetMethod("SetFocus",BindingFlags.Static|BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).Invoke(gameWindow,new object[]{true});gameWindow.Repaint();
    }
    [UnityTearDown] public IEnumerator Cleanup()
    {
        var scene=SceneManager.GetActiveScene();var clean=SceneManager.CreateScene("CourtyardCleanup");SceneManager.SetActiveScene(clean);
        if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        if(gameWindow!=null)gameWindow.GetType().GetProperty("selectedSizeIndex").SetValue(gameWindow,previousSize,null);
        if(sizeGroup!=null&&addedSize>=0)sizeGroup.GetType().GetMethod("RemoveCustomSize").Invoke(sizeGroup,new object[]{addedSize});
        App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private static FirstLevelView View=>UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model=>ClutterHuntApp.Interface.GetModel<LevelModel>();
    private static object Geometry=>typeof(LevelSystem).GetField("board",Private).GetValue(ClutterHuntApp.Interface.GetSystem<LevelSystem>());
    private static IEnumerator Idle(FirstLevelView view)
    {
        var deadline=Time.realtimeSinceStartup+4f;
        while((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view)&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view),Is.False,"Pickup animation must release input.");
        yield return null;
    }
    private static void Click(Transform target)
    {
        var rect=(RectTransform)target;ClickScreen(RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),target.gameObject);
    }
    private static void ClickScreen(Vector2 screen,GameObject expected)
    {
        var data=new PointerEventData(EventSystem.current){position=screen,pressPosition=screen,button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(expected));
    }
    private static int Pick(FirstLevelView view,int? category,bool activeOnly,int? specific=null)
    {
        var model=Model;var geometry=Geometry;var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(model,null);
        var bounds=(Rect[])geometry.GetType().GetField("bounds",Private).GetValue(geometry);
        var board=(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(view);
        var active=Enumerable.Range(0,model.OrderSlotCount).Select(i=>model.OrderAt(i)?.category??-1).ToArray();
        for(var item=model.Definition.placements.Length-1;item>=0;item--)
        {
            if(!model.HasItem(item)||specific.HasValue&&item!=specific.Value)continue;var type=model.Definition.shapes[model.Definition.placements[item].shape].category;
            if(category.HasValue&&type!=category.Value||activeOnly&&!active.Contains(type))continue;
            if((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{item,remaining}))continue;
            for(var y=1;y<8;y++)for(var x=1;x<8;x++)
            {
                var local=bounds[item].min+Vector2.Scale(bounds[item].size,new Vector2(x/8f,y/8f));
                if((int)geometry.GetType().GetMethod("Hit").Invoke(geometry,new object[]{local,remaining})!=item)continue;
                var screen=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(local));
                if(screen.x<1||screen.x>Screen.width-1||screen.y<1||screen.y>Screen.height-1)continue;
                if(!(bool)typeof(FirstLevelView).GetMethod("CanUseBoard",Private).Invoke(view,new object[]{screen,null}))continue;
                ClickScreen(screen,view.gameObject);Assert.That(model.HasItem(item),Is.False,"Visible courtyard item must respond to actual pointer click: "+item+" busy="+typeof(FirstLevelView).GetField("busy",Private).GetValue(view)+" modal="+typeof(FirstLevelView).GetProperty("GameplayModalOpen",Private).GetValue(view,null)+" pointerBlocked="+typeof(FirstLevelView).GetProperty("ViewportPointerBlocked",Private).GetValue(view,null)+" touches="+Input.touchCount+" status="+model.Status);return item;
            }
        }
        return -1;
    }
    private int[] returnedItems;
    private IEnumerator TriggerStashReturn()
    {
        yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(.8f);
        // Only the chair snack is initially uncovered. Clear the red ball and books to expose a second.
        Assert.That(Pick(View,236,true,20),Is.EqualTo(20));yield return Idle(View);
        for(var attempt=0;Model.Stash.Count<2&&attempt<10;attempt++)
        {
            var item=Pick(View,100,false);if(item<0)item=Pick(View,422,true);
            Assert.That(item,Is.GreaterThanOrEqualTo(0),"Expose the second snack through real pickups.");yield return Idle(View);
        }
        Assert.That(Model.Stash.Count,Is.EqualTo(2));
        for(var attempt=0;attempt<24;attempt++)
        {
            var before=Model.Stash.ToArray();Assert.That(Pick(View,null,true),Is.GreaterThanOrEqualTo(0));
            returnedItems=before.Where(item=>!Model.Stash.Contains(item)).ToArray();
            if(returnedItems.Length>0)yield break;
            yield return Idle(View);
        }
        Assert.Fail("Expected a replacement order to collect the two waiting snacks.");
    }
    [UnityTest] public IEnumerator ContactShadowsFollowPickupDisableAndReplayWithoutInterceptingInput()
    {
        yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(.8f);
        var view=View;var board=(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(view);
        var shadows=board.Cast<Transform>().Where(t=>t.name.StartsWith("Contact Shadow ")).ToArray();
        Assert.That(shadows.Length,Is.EqualTo(24));
        Assert.That(shadows.All(t=>!t.GetComponent<Graphic>().raycastTarget),Is.True);
        var item=Pick(view,422,true);Assert.That(item,Is.GreaterThanOrEqualTo(0));
        Assert.That(shadows[item].gameObject.activeSelf,Is.False,"Source shadow must disappear when its pickup starts.");
        view.gameObject.SetActive(false);yield return null;view.gameObject.SetActive(true);yield return null;
        Assert.That(shadows[item].gameObject.activeSelf,Is.False);
        typeof(FirstLevelView).GetMethod("Restart",Private).Invoke(view,null);yield return null;
        Assert.That(shadows.All(t=>t.gameObject.activeSelf),Is.True);
        yield return GameplayTestSupport.LoadLevel(2);yield return null;
        Assert.That(View.GetComponentsInChildren<Graphic>(true).Any(g=>g.name.StartsWith("Contact Shadow ")),Is.False,"Other levels retain original rendering.");
    }
    [UnityTest] public IEnumerator WaitingItemsVisiblyFlyFromStashToReplacementBasketExactlyOnce()
    {
        yield return TriggerStashReturn();Assert.That(returnedItems,Has.Length.EqualTo(2));
        var view=View;var effects=view.transform.Find("Safe Area/Layers/Effects");
        var icons=(Image[])typeof(FirstLevelView).GetField("stashIcons",Private).GetValue(view);
        Assert.That(icons.Count(icon=>icon.gameObject.activeSelf),Is.EqualTo(2),"Keep source icons until their flights launch.");
        var seen=new HashSet<int>();var travel=new Dictionary<int,Vector2>();var movement=0f;var deadline=Time.realtimeSinceStartup+3f;
        while((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view)&&Time.realtimeSinceStartup<deadline)
        {
            var ghost=effects.Find("Stash To Basket");
            if(ghost!=null)
            {
                var image=ghost.GetComponent<Image>();Assert.That(image.raycastTarget,Is.False);
                var id=ghost.GetInstanceID();var point=((RectTransform)ghost).anchoredPosition;seen.Add(id);
                if(travel.ContainsKey(id))movement=Mathf.Max(movement,Vector2.Distance(point,travel[id]));else travel[id]=point;
                Assert.That(view.GetComponentsInChildren<VictorySettlementPopupView>(),Is.Empty,"Result must wait for visual transfers.");
            }
            yield return null;
        }
        Assert.That(seen.Count,Is.EqualTo(2),"Every consumed stash item needs its own flight.");Assert.That(movement,Is.GreaterThan(50f));
        Assert.That((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view),Is.False);
        Assert.That(Model.Stash,Is.Empty);Assert.That(icons.All(icon=>!icon.gameObject.activeSelf),Is.True);
        yield return null;Assert.That(effects.Find("Stash To Basket"),Is.Null);
    }
    [UnityTest] public IEnumerator ReceivingBasketIsRevealedBeforeItsFirstStashFlight()
    {
        yield return TriggerStashReturn();var view=View;
        var transfers=(IEnumerable<StashToOrderEvent>)typeof(FirstLevelView).GetField("stashTransfers",Private).GetValue(view);
        var transfer=transfers.First();var boxes=(RectTransform[])typeof(FirstLevelView).GetField("orderBoxes",Private).GetValue(view);
        var basket=boxes[transfer.Destination];basket.gameObject.SetActive(false);
        var locked=new GameObject("Previously locked basket",typeof(RectTransform),typeof(Image)).GetComponent<Image>();locked.transform.SetParent(view.transform,false);
        typeof(FirstLevelView).GetField("lockedOrder",Private).SetValue(view,locked);
        var effects=view.transform.Find("Safe Area/Layers/Effects");var deadline=Time.realtimeSinceStartup+3f;
        while(effects.Find("Stash To Basket")==null&&(bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view)&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(effects.Find("Stash To Basket"),Is.Not.Null);
        Assert.That(basket.gameObject.activeInHierarchy,Is.True,"An unlocked receiving basket must be visible while the item is flying.");
        Assert.That(locked.gameObject.activeSelf,Is.False,"The old lock surface must retire before arrival.");
    }
    [UnityTest] public IEnumerator DisablingOrReplayingDuringStashTransferLeavesNoGhostsOrDuplicateItems()
    {
        yield return TriggerStashReturn();var view=View;var effects=view.transform.Find("Safe Area/Layers/Effects");var deadline=Time.realtimeSinceStartup+3f;
        while(effects.Find("Stash To Basket")==null&&(bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view)&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(effects.Find("Stash To Basket"),Is.Not.Null,"Need a live stash flight to exercise cancellation.");
        var count=Model.RemainingCount;view.gameObject.SetActive(false);yield return new WaitForSecondsRealtime(.3f);
        Assert.That(effects.Find("Stash To Basket"),Is.Null);Assert.That(Model.RemainingCount,Is.EqualTo(count));Assert.That(Model.Stash,Is.Empty);
        view.gameObject.SetActive(true);Assert.That((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view),Is.False);typeof(FirstLevelView).GetMethod("Restart",Private).Invoke(view,null);yield return new WaitForSecondsRealtime(.3f);
        Assert.That(Model.RemainingCount,Is.EqualTo(24));Assert.That(Model.Stash,Is.Empty);Assert.That(effects.Find("Stash To Basket"),Is.Null);
        Assert.That((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(view),Is.False);
    }
    [UnityTest] public IEnumerator CourtyardItemsRemainVisibleAndPlayThroughStashWinReplayAndContinue()
    {
        yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(.8f);
        var view=View;var model=Model;var board=(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(view);
        Assert.That(model.Definition.title,Is.EqualTo("Courtyard Cleanup"));Assert.That(model.RemainingCount,Is.EqualTo(24));Assert.That(((Image[])typeof(FirstLevelView).GetField("boardItems",Private).GetValue(view)).Length,Is.EqualTo(24));
        Assert.That(view.transform.Find("Study Background").GetComponent<RawImage>().texture.name,Is.EqualTo("Courtyard"));
        Assert.That(Enumerable.Range(0,3).Select(i=>model.OrderAt(i).label),Is.EqualTo(new[]{"Books","Clothes","Balls"}));
        var geometry=Geometry;var bounds=(Rect[])geometry.GetType().GetField("bounds",Private).GetValue(geometry);
        for(var i=0;i<bounds.Length;i++)
        {
            var lo=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(bounds[i].min));var hi=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(bounds[i].max));
            Assert.That(lo.x,Is.GreaterThanOrEqualTo(0),"Left crop: "+i);Assert.That(hi.x,Is.LessThanOrEqualTo(Screen.width),"Right crop: "+i);
            Assert.That(lo.y,Is.GreaterThan(0));Assert.That(hi.y,Is.LessThan(Screen.height));
        }
        Assert.That(Pick(view,100,false),Is.GreaterThanOrEqualTo(0),"An inactive snack category must be accessible for temporary storage.");yield return Idle(view);
        Assert.That(model.Stash.Count,Is.EqualTo(1));
        var hadReturn=false;var peak=model.Stash.Count;var picks=1;
        while(model.RemainingCount>0&&picks<25)
        {
            var before=model.Stash.Count;var item=Pick(view,null,true);if(item<0)item=Pick(view,null,false);
            Assert.That(item,Is.GreaterThanOrEqualTo(0),"The courtyard must have a complete reachable solve path.");picks++;yield return Idle(view);
            peak=Math.Max(peak,model.Stash.Count);hadReturn|=before>model.Stash.Count;
            Assert.That(model.Status,Is.Not.EqualTo(LevelStatus.Failed));
        }
        Assert.That(picks,Is.EqualTo(24));Assert.That(hadReturn,Is.True,"Completing an order must refill and consume the waiting snack.");Assert.That(peak,Is.LessThan(7));
        Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(model.Stash,Is.Empty);yield return new WaitForSecondsRealtime(.65f);
        var popup=view.transform.Find("Safe Area/Layers/Popups/Victory Settlement Popup");Assert.That(popup,Is.Not.Null);
        Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.4f);var energy=ClutterHuntApp.Interface.GetModel<WalletModel>().Energy.Value;
        var beforeContinue=model.ReadyGeneration;Click(popup.Find("PopupContent/Settlement/Continue"));
        yield return GameplayTestSupport.WaitForLevelReady(2,beforeContinue);
        Assert.That(ClutterHuntApp.Interface.GetModel<LevelModel>().CurrentLevel,Is.EqualTo(2));Assert.That(ClutterHuntApp.Interface.GetModel<WalletModel>().Energy.Value,Is.EqualTo(energy-1));
        yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(.8f);view=View;
        Assert.That(Pick(view,null,true),Is.GreaterThanOrEqualTo(0));yield return Idle(view);
        typeof(FirstLevelView).GetMethod("Restart",Private).Invoke(view,null);yield return null;
        Assert.That(Model.RemainingCount,Is.EqualTo(24));Assert.That(Model.Stash,Is.Empty);Assert.That(Model.Status,Is.EqualTo(LevelStatus.Playing));
        Assert.That(((Image[])typeof(FirstLevelView).GetField("boardItems",Private).GetValue(view)).Count(i=>i.gameObject.activeSelf),Is.EqualTo(24));
    }
}
#endif
