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

public sealed class GameAudioPlayModeTests
{
    private const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private object previous;private Action<ClutterHuntApp> patch;
    private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    private static IArchitecture App=>ClutterHuntApp.Interface;
    private static FirstLevelView View=>UnityEngine.Object.FindObjectOfType<FirstLevelView>();
    private static LevelModel Model=>App.GetModel<LevelModel>();
    private static GameObject Host {get {var host=GameObject.Find("Game Audio");Assert.That(host,Is.Not.Null,"MainMenu/Gameplay must install the supplied game audio player.");return host;}}
    private static AudioSource Source(string name){var t=Host.transform.Find(name);Assert.That(t,Is.Not.Null,name);return t.GetComponent<AudioSource>();}
    [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown]public IEnumerator Cleanup()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");
        var host=GameObject.Find("Game Audio");if(host!=null)UnityEngine.Object.Destroy(host);yield return null;
        FirstLevelView.EditorPreviewLevel=1;AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private static IEnumerator Load(){yield return GameplayTestSupport.LoadLevel(1);yield return new WaitForSecondsRealtime(.8f);}
    private static void Toggle(UserSetting setting)
    {App.SendCommand(new SetSettingsOpenCommand(true));App.SendCommand(new ToggleUserSettingCommand(setting));App.SendCommand(new SetSettingsOpenCommand(false));}
    private static IEnumerator Idle()
    {var deadline=Time.realtimeSinceStartup+5;while((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(View)&&Time.realtimeSinceStartup<deadline)yield return null;Assert.That((bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(View),Is.False);yield return null;}
    private static void StopEffects(){foreach(var name in new[]{"Correct Pickup","Stash Pickup","Basket Complete","Blocked Pickup","Button Click","Coin Reward","Star Reward"})Source(name).Stop();}
    private static int Pick(int? category=null,bool activeOnly=true,int? specificItem=null)
    {
        var view=View;var model=Model;var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(App.GetSystem<LevelSystem>());
        var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(model,null);
        var bounds=(Rect[])geometry.GetType().GetField("bounds",Private).GetValue(geometry);var board=(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(view);
        var active=Enumerable.Range(0,model.OrderSlotCount).Select(i=>model.OrderAt(i)?.category??-1).ToArray();
        for(var item=model.Definition.placements.Length-1;item>=0;item--)
        {
            if(!model.HasItem(item)||specificItem.HasValue&&item!=specificItem.Value)continue;var type=model.Definition.shapes[model.Definition.placements[item].shape].category;
            if(category.HasValue&&type!=category.Value||activeOnly&&!active.Contains(type))continue;
            if((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{item,remaining}))continue;
            for(var y=1;y<8;y++)for(var x=1;x<8;x++)
            {
                var local=bounds[item].min+Vector2.Scale(bounds[item].size,new Vector2(x/8f,y/8f));
                if((int)geometry.GetType().GetMethod("Hit").Invoke(geometry,new object[]{local,remaining})!=item)continue;
                var point=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(local));
                if(point.x<1||point.x>Screen.width-1||point.y<1||point.y>Screen.height-1)continue;
                if(!(bool)typeof(FirstLevelView).GetMethod("CanUseBoard",Private).Invoke(view,new object[]{point,null}))continue;
                var data=new PointerEventData(EventSystem.current){position=point,pressPosition=point,button=PointerEventData.InputButton.Left};
                var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
                Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(view.gameObject));
                Assert.That(model.HasItem(item),Is.False);return item;
            }
        }
        return -1;
    }
    private static int ClickCovered()
    {
        var view=View;var model=Model;var geometry=typeof(LevelSystem).GetField("board",Private).GetValue(App.GetSystem<LevelSystem>());
        var remaining=typeof(LevelModel).GetProperty("RemainingItems",Private).GetValue(model,null);
        var bounds=(Rect[])geometry.GetType().GetField("bounds",Private).GetValue(geometry);
        var board=(RectTransform)typeof(FirstLevelView).GetField("board",Private).GetValue(view);
        for(var item=0;item<bounds.Length;item++)
        {
            if(!model.HasItem(item)||!(bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{item,remaining}))continue;
            for(var y=1;y<16;y++)for(var x=1;x<16;x++)
            {
                var local=bounds[item].min+Vector2.Scale(bounds[item].size,new Vector2(x/16f,y/16f));
                if((int)geometry.GetType().GetMethod("Hit").Invoke(geometry,new object[]{local,remaining})!=item)continue;
                var point=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(local));
                if(point.x<1||point.x>=Screen.width||point.y<1||point.y>=Screen.height)continue;
                if(!(bool)typeof(FirstLevelView).GetMethod("CanUseBoard",Private).Invoke(view,new object[]{point,null}))continue;
                view.OnPointerClick(new PointerEventData(EventSystem.current){position=point,pressPosition=point,button=PointerEventData.InputButton.Left});
                return item;
            }
        }
        return -1;
    }
    [UnityTest]public IEnumerator CoveredItemClickPlaysOnlyBlockedCueAndRespectsSoundAndPause()
    {
        yield return GameplayTestSupport.LoadLevel(2);yield return new WaitForSecondsRealtime(.8f);
        var count=Model.RemainingCount;var item=ClickCovered();Assert.That(item,Is.GreaterThanOrEqualTo(0),"Need exposed pixels on a blocked lower item.");
        Assert.That(Model.HasItem(item),Is.True);Assert.That(Model.RemainingCount,Is.EqualTo(count));
        var blocked=Source("Blocked Pickup");Assert.That(blocked.clip.name,Is.EqualTo("BlockedPickup"));Assert.That(blocked.isPlaying,Is.True);
        Assert.That(Source("Correct Pickup").isPlaying||Source("Stash Pickup").isPlaying||Source("Basket Complete").isPlaying,Is.False);
        Toggle(UserSetting.Sound);Assert.That(blocked.isPlaying,Is.False);Assert.That(ClickCovered(),Is.GreaterThanOrEqualTo(0));Assert.That(blocked.isPlaying,Is.False);
        Toggle(UserSetting.Sound);Assert.That(ClickCovered(),Is.GreaterThanOrEqualTo(0));Assert.That(blocked.isPlaying,Is.True);
        Host.SendMessage("OnApplicationPause",true);Assert.That(blocked.isPlaying,Is.False);
        Host.SendMessage("OnApplicationPause",false);yield return null;Assert.That(blocked.isPlaying,Is.False);
    }
    private static void ClickButton(Button button)
    {
        var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
        ExecuteEvents.Execute(button.gameObject,data,ExecuteEvents.pointerClickHandler);
    }
    [UnityTest]public IEnumerator AcceptedButtonsAndNavigationPlayClickButCancelledDisabledAndMutedDoNot()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();
        var audio=Source("Button Click");Assert.That(audio.clip.name,Is.EqualTo("ButtonClick"));
        var menu=UnityEngine.Object.FindObjectOfType<MainMenuView>();
        var nav=menu.transform.Find("Content/Layers/Pages/SafeArea/Navigation");
        foreach(var tab in new[]{"Shop","Rank","Home","Team","Levels"})
        {
            audio.Stop();var b=nav.Find(tab+"Tab").GetComponent<Button>();ClickButton(b);
            Assert.That(audio.isPlaying,Is.True,"Navigation: "+tab);yield return new WaitForSecondsRealtime(.65f);
        }
        var home=nav.Find("HomeTab").GetComponent<Button>();audio.Stop();home.interactable=false;ClickButton(home);
        Assert.That(audio.isPlaying,Is.False);home.interactable=true;
        var data=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left,pointerId=3};
        ExecuteEvents.Execute(home.gameObject,data,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(home.gameObject,data,ExecuteEvents.pointerExitHandler);ExecuteEvents.Execute(home.gameObject,data,ExecuteEvents.pointerUpHandler);
        Assert.That(audio.isPlaying,Is.False,"No accepted click on cancelled press");
        ExecuteEvents.Execute(home.gameObject,new BaseEventData(EventSystem.current),ExecuteEvents.submitHandler);
        Assert.That(audio.isPlaying,Is.True,"Keyboard submit uses the same accepted-click cue");
        Toggle(UserSetting.Music);audio.Stop();ClickButton(home);Assert.That(audio.isPlaying,Is.True,"Sound does not depend on Music");
        Toggle(UserSetting.Sound);Assert.That(audio.isPlaying,Is.False);ClickButton(home);Assert.That(audio.isPlaying,Is.False);
        Toggle(UserSetting.Sound);ClickButton(home);Assert.That(audio.isPlaying,Is.True);
        Host.SendMessage("OnApplicationPause",true);Assert.That(audio.isPlaying,Is.False);Host.SendMessage("OnApplicationPause",false);
        var host=Host.GetInstanceID();yield return GameplayTestSupport.LoadLevel(2);yield return new WaitForSecondsRealtime(.5f);
        Assert.That(Host.GetInstanceID(),Is.EqualTo(host));Assert.That(Source("Button Click"),Is.SameAs(audio));
        audio.Stop();var gear=View.GetComponentsInChildren<Button>().First(b=>b.name=="Level Settings");ClickButton(gear);
        Assert.That(audio.isPlaying,Is.True,"Gameplay settings button");
        yield return new WaitForSecondsRealtime(.8f);
        var popup=UnityEngine.Object.FindObjectOfType<LevelSettingsPopupView>();Assert.That(popup,Is.Not.Null);
        var action=popup.GetComponentsInChildren<Button>().First(b=>b.interactable&&b.name!="DimBackground");audio.Stop();ClickButton(action);
        Assert.That(audio.isPlaying,Is.True,"Gameplay settings action");
    }
    [UnityTest]public IEnumerator LoopSurvivesScenesAndMusicAndSoundAreIndependentlyControlled()
    {
        yield return SceneManager.LoadSceneAsync("MainMenu");yield return GameplayTestSupport.WaitForMenuReady();
        var host=Host.GetInstanceID();var music=Source("Music");Assert.That(music.clip.name,Is.EqualTo("BackgroundLoop"));Assert.That(music.loop&&music.isPlaying,Is.True);
        yield return new WaitForSecondsRealtime(.2f);var before=music.time;
        yield return Load();Assert.That(Host.GetInstanceID(),Is.EqualTo(host));Assert.That(Source("Music"),Is.SameAs(music));Assert.That(music.time,Is.GreaterThan(before));
        Toggle(UserSetting.Music);Assert.That(music.isPlaying,Is.False);Assert.That(App.GetModel<UserSettingsModel>().Sound.Value,Is.True);
        Assert.That(Pick(),Is.GreaterThanOrEqualTo(0));Assert.That(Source("Correct Pickup").isPlaying,Is.True);yield return Idle();
        Toggle(UserSetting.Sound);Assert.That(Source("Correct Pickup").isPlaying,Is.False);
        Assert.That(Pick(100,false),Is.GreaterThanOrEqualTo(0));Assert.That(Source("Stash Pickup").isPlaying,Is.False);yield return Idle();
        Toggle(UserSetting.Music);yield return null;Assert.That(music.isPlaying,Is.True);Assert.That(App.GetModel<UserSettingsModel>().Sound.Value,Is.False);
        yield return GameplayTestSupport.LoadLevel(2);Assert.That(Host.GetInstanceID(),Is.EqualTo(host));Assert.That(music.isPlaying,Is.True);
        Assert.That(UnityEngine.Object.FindObjectsOfType<AudioSource>().Count(a=>a.transform.root.name=="Game Audio"),Is.EqualTo(8));
    }
    [UnityTest]public IEnumerator RealAcceptedPickupsChooseTheSuppliedCorrectAndStashClips()
    {
        yield return Load();StopEffects();
        Assert.That(Pick(100,false),Is.GreaterThanOrEqualTo(0));var wrong=Source("Stash Pickup");Assert.That(wrong.clip.name,Is.EqualTo("StashPickup"));Assert.That(wrong.isPlaying,Is.True);Assert.That(Source("Correct Pickup").isPlaying,Is.False);Assert.That(Source("Basket Complete").isPlaying,Is.False);
        yield return Idle();StopEffects();Assert.That(Pick(),Is.GreaterThanOrEqualTo(0));var correct=Source("Correct Pickup");Assert.That(correct.clip.name,Is.EqualTo("CorrectPickup"));Assert.That(correct.isPlaying,Is.True);Assert.That(wrong.isPlaying,Is.False);
        correct.Stop();wrong.Stop();View.OnPointerClick(new PointerEventData(EventSystem.current){position=Vector2.zero,button=PointerEventData.InputButton.Left});Assert.That(correct.isPlaying||wrong.isPlaying,Is.False,"Busy/rejected clicks cannot emit a second cue.");
        yield return Idle();
    }
    private sealed class AudioFixtureProvider:ILevelPresentationProvider
    {
        private readonly PreparedLevel content;public AudioFixtureProvider(PreparedLevel value){content=value;}
        public bool Contains(int level)=>level==1;
        public ILevelPreparation Prepare(int level)=>new AudioFixturePreparation(content);
        public ILevelResourceOperation CollectUnused()=>null;
        private sealed class AudioFixturePreparation:ILevelPreparation
        {
            public AudioFixturePreparation(PreparedLevel value){Content=value;}
            public PreparedLevel Content{get;private set;}public string Error=>null;public bool IsDone=>true;public float Progress=>1;
            public event Action Completed{add{}remove{}}public void Dispose(){Content=null;}
        }
    }
    [UnityTest]public IEnumerator CompletingPrimaryAndAutomaticStashArrivalsEachPlayTheBoxCue()
    {
        // The production first level has only one uncovered snack at entry. A two-snack
        // in-memory order isolates automatic *completion* audio without changing production content.
        var presentation=Resources.Load<LevelPresentation>("Levels/Presentations/Level01");var definition=presentation.Validate(1);
        definition.placements=definition.placements.Where(p=>definition.shapes[p.shape].category!=100||
            definition.shapes[p.shape].sprite=="100-1"||definition.shapes[p.shape].sprite=="100-6").ToArray();
        definition.orders.Single(order=>order.category==100).target=2;
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<ILevelPresentationProvider>(new AudioFixtureProvider(new PreparedLevel(presentation,definition)));};
        yield return Load();var full=Source("Basket Complete");Assert.That(full.clip.name,Is.EqualTo("BasketComplete"));
        var red=Enumerable.Range(0,Model.Definition.placements.Length).Single(i=>Model.Definition.shapes[Model.Definition.placements[i].shape].sprite=="236-4");
        Assert.That(Pick(236,true,red),Is.EqualTo(red));yield return Idle();
        for(var attempt=0;Model.Stash.Count<2&&attempt<10;attempt++)
        {
            var item=Pick(100,false);if(item<0)item=Pick(422,true);
            Assert.That(item,Is.GreaterThanOrEqualTo(0));yield return Idle();
            Assert.That(Model.Status,Is.EqualTo(LevelStatus.Playing));
        }
        Assert.That(Model.Stash.Count,Is.EqualTo(2));Assert.That(full.isPlaying,Is.False,"Filling temporary storage is not a completed receiving box.");
        var transferred=false;
        for(var attempt=0;attempt<Model.Definition.placements.Length&&!transferred;attempt++)
        {
            full.Stop();var before=Model.Stash.Count;Assert.That(Pick(),Is.GreaterThanOrEqualTo(0));Assert.That(full.isPlaying,Is.False,"Box cue must wait for arrival.");
            transferred=before>Model.Stash.Count;
            if(transferred)
            {
                var deadline=Time.realtimeSinceStartup+4;while(!full.isPlaying&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(full.isPlaying,Is.True,"Primary completing arrival needs a cue.");full.Stop();
                while(!full.isPlaying&&(bool)typeof(FirstLevelView).GetField("busy",Private).GetValue(View)&&Time.realtimeSinceStartup<deadline)yield return null;
                Assert.That(full.isPlaying,Is.True,"The final automatic snack completing the replacement order needs its own cue.");
            }
            yield return Idle();
        }
        Assert.That(transferred,Is.True);
    }
    [UnityTest]public IEnumerator VictoryStopsLegacyMusicAcrossReopenAndReplayRestoresLoop()
    {
        yield return Load();var music=Source("Music");Assert.That(App.SendCommand<bool>(new SetDeveloperPanelOpenCommand(true)),Is.True);Assert.That(App.SendCommand<bool>(new DeveloperActionCommand(DeveloperAction.Win)),Is.True);yield return new WaitForSecondsRealtime(.15f);
        Assert.That(Model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(music.clip,Is.Null);Assert.That(music.loop,Is.False);Assert.That(music.isPlaying,Is.False);
        yield return new WaitForSecondsRealtime(.3f);var time=music.time;View.enabled=false;yield return null;View.enabled=true;yield return null;
        Assert.That(music.time,Is.GreaterThanOrEqualTo(time-.02f),"Reopening the same result must not replay the victory track.");
        Toggle(UserSetting.Sound);Assert.That(music.isPlaying,Is.False,"The legacy music source stays silent while videos own victory audio.");
        typeof(FirstLevelView).GetMethod("Restart",Private).Invoke(View,null);yield return null;
        Assert.That(Model.Status,Is.EqualTo(LevelStatus.Playing));Assert.That(music.clip.name,Is.EqualTo("BackgroundLoop"));Assert.That(music.loop&&music.isPlaying,Is.True);
    }
    [UnityTest]public IEnumerator DeactivatingAudioRootResumesLoopButDoesNotReviveLegacyVictory()
    {
        yield return Load();var host=Host;var music=Source("Music");yield return new WaitForSecondsRealtime(.4f);var position=music.time;
        host.SetActive(false);yield return null;host.SetActive(true);yield return null;
        Assert.That(music.isPlaying,Is.True,"Reactivating the audio root must restore a stopped child AudioSource.");
        Assert.That(music.time,Is.GreaterThanOrEqualTo(position-.06f),"Reactivation must retain the previous track position.");
        Assert.That(App.SendCommand<bool>(new SetDeveloperPanelOpenCommand(true)),Is.True);Assert.That(App.SendCommand<bool>(new DeveloperActionCommand(DeveloperAction.Win)),Is.True);
        var deadline=Time.realtimeSinceStartup+15f;
        while(music.isPlaying&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(music.clip,Is.Null);Assert.That(music.isPlaying,Is.False,"Video soundtracks replace the old victory music.");
        host.SetActive(false);yield return null;host.SetActive(true);yield return null;
        Assert.That(music.isPlaying,Is.False,"A finished victory must remain finished after reactivation.");
    }
    [UnityTest]public IEnumerator ApplicationPauseAndDisableResumeMusicWithoutStaleEffects()
    {
        yield return Load();Assert.That(Pick(100,false),Is.GreaterThanOrEqualTo(0));var wrong=Source("Stash Pickup");Assert.That(wrong.isPlaying,Is.True);
        Host.SendMessage("OnApplicationPause",true);Assert.That(Source("Music").isPlaying||wrong.isPlaying,Is.False);
        Host.SendMessage("OnApplicationPause",false);yield return null;Assert.That(Source("Music").isPlaying,Is.True);Assert.That(wrong.isPlaying,Is.False);
        var component=Host.GetComponents<MonoBehaviour>().Single();component.enabled=false;Assert.That(Source("Music").isPlaying,Is.False);component.enabled=true;yield return null;Assert.That(Source("Music").isPlaying,Is.True);
        Toggle(UserSetting.Music);Assert.That(Source("Music").isPlaying,Is.False,"Re-enable must restore exactly one settings subscription.");yield return Idle();
    }
}
#endif
