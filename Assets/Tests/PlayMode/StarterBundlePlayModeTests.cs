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
public sealed class StarterBundlePlayModeTests
{
    private object previous;private Action<ClutterHuntApp> previousPatch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator TearDown()
    {
        var active=SceneManager.GetActiveScene();var cleanup=SceneManager.CreateScene("StarterTestCleanup");SceneManager.SetActiveScene(cleanup);
        if(active.IsValid()&&active.isLoaded)yield return SceneManager.UnloadSceneAsync(active);
        AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;
    }
    private static Transform Root=>UnityEngine.Object.FindObjectOfType<MainMenuView>().transform;
    private static Transform Safe=>Root.Find("Content/Layers/Pages/SafeArea");
    private static void Click(Transform t)
    {
        var r=(RectTransform)t;var e=new PointerEventData(EventSystem.current){position=RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(e,hits);Assert.That(hits.Count,Is.GreaterThan(0),t.name);
        ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerDownHandler);ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerUpHandler);ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,e,ExecuteEvents.pointerClickHandler);
    }
    private static Rect Bounds(RectTransform r){var c=new Vector3[4];r.GetWorldCorners(c);return Rect.MinMaxRect(c[0].x,c[0].y,c[2].x,c[2].y);}
    [UnityTest] public IEnumerator SpecialOffersStayHiddenAndAuthoredAcrossShopReentry()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();
        Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.5f);
        var scroll=Safe.Find("PageContent/ShopContent/ShopScroll").GetComponent<ScrollRect>();
        var bundle=scroll.content.Find("StarterBundle");var card=bundle.Find("Card");var id=bundle.GetInstanceID();
        Assert.That(bundle.gameObject.activeSelf,Is.False);
        Assert.That(bundle.Find("Header/Title").GetComponent<Text>().text,Is.EqualTo("Special Offers"));
        Assert.That(card.Find("Title").GetComponent<Text>().text,Is.EqualTo("Starter Bundle"));
        Assert.That(card.Find("Coins/Quantity").GetComponent<Text>().text,Is.EqualTo("4000"));
        Assert.That(card.Find("PriceButton/Price").GetComponent<Text>().text,Is.EqualTo("$7.99"));
        Assert.That(card.Find("EnergyInset/InfiniteEnergy/Duration").GetComponent<Text>().text,Is.EqualTo("15m"));
        var offers=scroll.content.Find("CoinOffers");Assert.That(offers.gameObject.activeInHierarchy,Is.True);
        Assert.That(offers.GetComponentsInChildren<Button>().Length,Is.EqualTo(6));
        Click(Safe.Find("Navigation/HomeTab"));yield return new WaitForSecondsRealtime(.3f);
        Click(Safe.Find("Navigation/ShopTab"));yield return new WaitForSecondsRealtime(.3f);
        Assert.That(bundle.GetInstanceID(),Is.EqualTo(id));Assert.That(bundle.gameObject.activeSelf,Is.False);
        Assert.That(scroll.content.Find("Bundles").gameObject.activeSelf,Is.False);
    }
}
#endif
