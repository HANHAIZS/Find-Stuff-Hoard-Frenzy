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
using UnityEngine.Video;

public sealed class VictorySettlementPlayModeTests
{
    private object previous;
    private Action<ClutterHuntApp> patch;
    private static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void Setup(){previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());}
    [UnityTearDown] public IEnumerator Cleanup()
    {
        Time.timeScale=1;var scene=SceneManager.GetActiveScene();var temp=SceneManager.CreateScene("VictoryCleanup");SceneManager.SetActiveScene(temp);
        if(scene.IsValid()&&scene.isLoaded)yield return SceneManager.UnloadSceneAsync(scene);
        App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;
    }
    private static void Win(FirstLevelView view,double seconds=71,int stars=3)
    {
        var app=ClutterHuntApp.Interface;var model=app.GetModel<LevelModel>();
        typeof(LevelModel).GetProperty("ElapsedSeconds").SetValue(model,seconds);
        typeof(LevelModel).GetProperty("VictoryStars").SetValue(model,stars);
        typeof(LevelModel).GetProperty("Status").SetValue(model,LevelStatus.Won);
        app.GetModel<ProgressModel>().CompletedThrough.Value=model.CurrentLevel;
        typeof(FirstLevelView).GetMethod("ShowResult",Private).Invoke(view,null);
    }
    private static Transform Popup(FirstLevelView v)=>v.transform.Find("Safe Area/Layers/Popups/Victory Settlement Popup");
    private static void Click(Transform target,Vector2? point=null)
    {
        Canvas.ForceUpdateCanvases();Assert.That(target,Is.Not.Null);var rect=(RectTransform)target;
        var data=new PointerEventData(EventSystem.current){position=point??RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center)),button=PointerEventData.InputButton.Left};
        var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(data,hits);Assert.That(hits,Is.Not.Empty);
        Assert.That(ExecuteEvents.ExecuteHierarchy(hits[0].gameObject,data,ExecuteEvents.pointerClickHandler),Is.EqualTo(target.gameObject));
    }
    private static Transform Continue(Transform p)=>p.Find("PopupContent/Settlement/Continue");
    private static AudioSource CoinAudio()
    {
        var host=GameObject.Find("Game Audio");Assert.That(host,Is.Not.Null);
        var child=host.transform.Find("Coin Reward");Assert.That(child,Is.Not.Null,"Install approved first-version coin collection cue");
        return child.GetComponent<AudioSource>();
    }
    private static void ToggleAudio(UserSetting setting)
    {
        var app=ClutterHuntApp.Interface;app.SendCommand(new SetSettingsOpenCommand(true));
        app.SendCommand(new ToggleUserSettingCommand(setting));app.SendCommand(new SetSettingsOpenCommand(false));
    }
    [UnityTest] public IEnumerator FirstCoinPreviewStartsOnContinueOnceAndStopsWhenFlightIsCancelled()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();wallet.Energy.Value=0;var before=wallet.Coins.Value;
        Win(view);yield return null;var popup=Popup(view);var audio=CoinAudio();Assert.That(audio.clip.name,Is.EqualTo("CoinReward"));
        Assert.That(audio.isPlaying,Is.False,"Win/celebration must not start collection audio");
        Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.35f);Assert.That(audio.isPlaying,Is.False);
        ToggleAudio(UserSetting.Music);Time.timeScale=0;Click(Continue(popup));Assert.That(audio.isPlaying,Is.True);
        Assert.That(wallet.Coins.Value,Is.EqualTo(before+30));yield return new WaitForSecondsRealtime(.12f);
        var elapsed=audio.time;Assert.That(elapsed,Is.GreaterThan(.04f));Continue(popup).GetComponent<Button>().onClick.Invoke();
        Assert.That(audio.time,Is.GreaterThanOrEqualTo(elapsed-.02f),"Duplicate clicks must not restart audio");
        view.enabled=false;yield return null;Assert.That(audio.isPlaying,Is.False,"Cancel sound with the active flight");
        view.enabled=true;yield return new WaitForSecondsRealtime(.35f);Assert.That(audio.isPlaying,Is.False,"Reopen cannot replay a claimed reward");
        Assert.That(wallet.Coins.Value,Is.EqualTo(before+30));
    }
    [UnityTest] public IEnumerator CoinAudioRespectsMuteWithoutLateReplayAndStopsOnSoundOff()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();wallet.Energy.Value=0;
        Win(view);yield return null;var popup=Popup(view);Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.35f);
        var audio=CoinAudio();ToggleAudio(UserSetting.Sound);Click(Continue(popup));Assert.That(audio.isPlaying,Is.False);
        yield return new WaitForSecondsRealtime(.12f);ToggleAudio(UserSetting.Sound);Assert.That(audio.isPlaying,Is.False,"No delayed cue after unmute");
        view.enabled=false;yield return null;
        yield return GameplayTestSupport.LoadLevel(3);view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();wallet.Energy.Value=0;
        Win(view);yield return null;popup=Popup(view);Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.35f);
        Click(Continue(popup));Assert.That(audio.isPlaying,Is.True);ToggleAudio(UserSetting.Sound);Assert.That(audio.isPlaying,Is.False);
    }
    [UnityTest] public IEnumerator ContinueAwardsThirtyOnceAndFliesCoinsToTheVisibleWalletBeforeNavigation()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var app=ClutterHuntApp.Interface;var wallet=app.GetModel<WalletModel>();var before=wallet.Coins.Value;
        Win(view);yield return null;var popup=Popup(view);var icon=popup.Find("Wallet HUD/Icon");Assert.That(icon,Is.Not.Null,"Victory needs a top-left coin destination.");
        Assert.That(icon.GetComponent<Image>().sprite.name,Is.EqualTo("Coins"));Assert.That(popup.Find("PopupContent/Settlement/Coins/Reward Amount").GetComponent<Text>().text,Is.EqualTo("30"));
        Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.35f);Canvas.ForceUpdateCanvases();Assert.That(popup.Find("PopupContent/Settlement/Coins/Reward Amount").GetComponent<Text>().cachedTextGenerator.characterCountVisible,Is.GreaterThanOrEqualTo(2),"Reward amount must visibly render both digits.");var generation=app.GetModel<LevelModel>().ReadyGeneration;
        Click(Continue(popup));Continue(popup).GetComponent<Button>().onClick.Invoke();Assert.That(wallet.Coins.Value,Is.EqualTo(before+30));Assert.That(app.GetModel<MenuModel>().Loading.Value,Is.False,"Collection effect should be visible before scene loading.");
        var effects=popup.Find("Coin Reward Effects");Assert.That(effects,Is.Not.Null);var coins=effects.GetComponentsInChildren<Image>();Assert.That(coins.Length,Is.GreaterThan(3));Assert.That(coins.All(c=>!c.raycastTarget),Is.True);
        var from=coins[0].rectTransform.anchoredPosition;yield return new WaitForSecondsRealtime(.12f);Assert.That(Vector2.Distance(coins[0].rectTransform.anchoredPosition,from),Is.GreaterThan(10f));
        yield return GameplayTestSupport.WaitForLevelReady(4,generation);Assert.That(wallet.Coins.Value,Is.EqualTo(before+30));
    }
    [UnityTest] public IEnumerator ReferenceCoinFeedbackPopsInPlaceThenFlipsAndSparklesOnArrival()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();wallet.Energy.Value=0;var before=wallet.Coins.Value;
        Win(view);yield return null;var popup=Popup(view);Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.35f);
        var effects=(RectTransform)popup.Find("Coin Reward Effects");var pile=(RectTransform)popup.Find("PopupContent/Settlement/Coins");var origin=(Vector2)effects.InverseTransformPoint(pile.TransformPoint(pile.rect.center));
        Click(Continue(popup));yield return new WaitForSecondsRealtime(.22f);System.IO.Directory.CreateDirectory("/private/tmp/victory-coin-refinement");ScreenCapture.CaptureScreenshot("/private/tmp/victory-coin-refinement/pop.png");var captureStart=Time.realtimeSinceStartup;var capturedFlight=false;var capturedArrival=false;var coins=effects.GetComponentsInChildren<Image>();Assert.That(coins.Length,Is.GreaterThanOrEqualTo(5));
        Assert.That(coins.Max(c=>Vector2.Distance(c.rectTransform.anchoredPosition,origin)),Is.LessThan(140f),"Coins first pop into a compact group near the reward, then launch.");
        Assert.That(popup.Find("Wallet HUD/Balance").GetComponent<Text>().text,Is.EqualTo(before.ToString()));
        var sawFlip=false;var sawBurst=false;var deadline=Time.realtimeSinceStartup+3f;
        while(!ClutterHuntApp.Interface.GetModel<MenuModel>().EnergyShortageOpen.Value&&Time.realtimeSinceStartup<deadline)
        {
            foreach(var coin in effects.GetComponentsInChildren<Image>())if(Mathf.Abs(coin.rectTransform.localScale.x)<coin.rectTransform.localScale.y*.65f)sawFlip=true;
            sawBurst|=effects.GetComponentsInChildren<Graphic>().Any(g=>g.GetType().Name=="CoinRewardBurstGraphic");
            if(!capturedFlight&&Time.realtimeSinceStartup-captureStart>.3f){ScreenCapture.CaptureScreenshot("/private/tmp/victory-coin-refinement/flight.png");capturedFlight=true;}
            if(!capturedArrival&&sawBurst&&Time.realtimeSinceStartup-captureStart>.57f){ScreenCapture.CaptureScreenshot("/private/tmp/victory-coin-refinement/arrival.png");capturedArrival=true;}
            yield return null;
        }
        Assert.That(sawFlip,Is.True,"Flight includes visible coin turns.");Assert.That(sawBurst,Is.True,"Arrivals sparkle at the wallet target.");Assert.That(wallet.Coins.Value,Is.EqualTo(before+30));
        yield return null;Assert.That(effects.childCount,Is.Zero);
    }
    [UnityTest] public IEnumerator InterruptingCoinCollectionKeepsTheSavedRewardAndReopeningCannotClaimAgain()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();wallet.Energy.Value=0;var before=wallet.Coins.Value;
        Win(view);yield return null;var popup=Popup(view);Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.35f);Click(Continue(popup));yield return null;
        Assert.That(wallet.Coins.Value,Is.EqualTo(before+30));view.enabled=false;yield return null;Assert.That(popup.gameObject.activeSelf,Is.False);
        view.enabled=true;yield return null;Assert.That(popup.gameObject.activeSelf,Is.True);Assert.That(popup.Find("Coin Reward Effects").childCount,Is.Zero);
        Click(Continue(popup));yield return new WaitForSecondsRealtime(.3f);Assert.That(wallet.Coins.Value,Is.EqualTo(before+30));Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().EnergyShortageOpen.Value,Is.True);
    }
    private static AudioSource StarAudio()
    {
        var host=GameObject.Find("Game Audio");Assert.That(host,Is.Not.Null);
        var child=host.transform.Find("Star Reward");Assert.That(child,Is.Not.Null,"Install supplied star arrival cue");
        return child.GetComponent<AudioSource>();
    }
    [UnityTest] public IEnumerator SuppliedStarAudioStartsAtRevealAndOnlySoundsForEarnedStars()
    {
        foreach(var count in new[]{1,2,3})
        {
            yield return GameplayTestSupport.LoadLevel(3);Time.timeScale=0;var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
            Win(view,71,count);yield return null;var popup=Popup(view);var audio=StarAudio();Assert.That(audio.isPlaying,Is.False);
            Click(popup.Find("DimBackground"));Assert.That(audio.isPlaying,Is.True,"Reveal should start its matching audio");
            if(count==1)Assert.That(audio.clip.length,Is.InRange(.50f,.579f),"Exclude the second unearned strike at .58s");
            else if(count==2)Assert.That(audio.clip.length,Is.InRange(.72f,.799f),"Exclude the third unearned strike at .80s");
            else Assert.That(audio.clip.length,Is.EqualTo(1.4f).Within(.001f));
            yield return new WaitForSecondsRealtime(.40f);
            Assert.That(popup.Find("PopupContent/Settlement/StarLeft").localScale.x,Is.GreaterThan(.9f));
            yield return new WaitForSecondsRealtime(1.1f);Assert.That(audio.isPlaying,Is.False);
        }
    }
    [UnityTest] public IEnumerator StarAudioStopsOnOwnerCancellationAndRespectsMuteWithoutReplay()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Win(view);yield return null;
        var popup=Popup(view);var audio=StarAudio();Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.2f);Assert.That(audio.isPlaying,Is.True);
        view.enabled=false;yield return null;Assert.That(audio.isPlaying,Is.False);view.enabled=true;yield return new WaitForSecondsRealtime(.3f);Assert.That(audio.isPlaying,Is.False);
        yield return GameplayTestSupport.LoadLevel(3);view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Win(view);yield return null;popup=Popup(view);
        ToggleAudio(UserSetting.Sound);Click(popup.Find("DimBackground"));Assert.That(audio.isPlaying,Is.False);
        ToggleAudio(UserSetting.Sound);yield return new WaitForSecondsRealtime(.15f);Assert.That(audio.isPlaying,Is.False,"Unmute cannot replay a stale sequence");
        yield return GameplayTestSupport.LoadLevel(3);view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Win(view);yield return null;popup=Popup(view);
        Click(popup.Find("DimBackground"));Assert.That(audio.isPlaying,Is.True);ToggleAudio(UserSetting.Sound);Assert.That(audio.isPlaying,Is.False);
    }
    [UnityTest] public IEnumerator EarnedStarsAppearInOrderAndBounceAtPausedTimeScale()
    {
        foreach(var count in new[]{3,2,1})
        {
            yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Time.timeScale=0;
            Win(view,71,count);yield return null;var popup=Popup(view);Click(popup.Find("DimBackground"));
            var stars=new[]{"StarLeft","StarCenter","StarRight"}.Select(n=>popup.Find("PopupContent/Settlement/"+n)).ToArray();
            for(var i=0;i<count;i++)Assert.That(stars[i].localScale.x,Is.Zero,"Stars must begin empty, then grow in order.");
            var onsets=new[]{-1f,-1f,-1f};var peaks=new float[3];var rebounds=new[]{2f,2f,2f};var elapsed=0f;
            while(elapsed<1.35f)
            {
                yield return null;elapsed+=Time.unscaledDeltaTime;
                for(var i=0;i<count;i++)
                {
                    var scale=stars[i].localScale.x;if(onsets[i]<0&&scale>.02f)onsets[i]=elapsed;
                    peaks[i]=Mathf.Max(peaks[i],scale);if(peaks[i]>1.1f)rebounds[i]=Mathf.Min(rebounds[i],scale);
                }
            }
            for(var i=0;i<3;i++)
            {
                Assert.That(stars[i].gameObject.activeSelf,Is.EqualTo(i<count));Assert.That(stars[i].localScale,Is.EqualTo(Vector3.one));
                if(i>=count)continue;Assert.That(onsets[i],Is.GreaterThan(0));Assert.That(peaks[i],Is.GreaterThan(1.1f));Assert.That(rebounds[i],Is.LessThan(.98f));
                if(i>0)Assert.That(onsets[i]-onsets[i-1],Is.GreaterThan(.1f));
            }
        }
    }
    [UnityTest] public IEnumerator InterruptedStarSequenceReopensAtAuthoredScaleWithoutReplaying()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Win(view);yield return null;
        var popup=Popup(view);Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(.2f);
        var right=popup.Find("PopupContent/Settlement/StarRight");Assert.That(right.localScale.x,Is.Zero);
        view.enabled=false;yield return null;view.enabled=true;yield return null;
        Assert.That(popup.gameObject.activeSelf,Is.True);Assert.That(popup.Find("PopupContent/Settlement").gameObject.activeSelf,Is.True);
        foreach(var name in new[]{"StarLeft","StarCenter","StarRight"})Assert.That(popup.Find("PopupContent/Settlement/"+name).localScale,Is.EqualTo(Vector3.one));
        yield return new WaitForSecondsRealtime(.6f);Assert.That(right.localScale,Is.EqualTo(Vector3.one));
    }
    [UnityTest] public IEnumerator TwoStagesAnimateWithOriginalArtAndConfettiWithoutClickThrough()
    {
        yield return GameplayTestSupport.LoadLevel(3);for(var i=0;i<12;i++)yield return null;
        var v=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Assert.That(Popup(v),Is.Null);
        Time.timeScale=0;Win(v);yield return null;var p=Popup(v);Assert.That(p,Is.Not.Null,"Two-stage victory popup is missing.");
        Assert.That(p.GetComponentsInChildren<Canvas>(true),Is.Empty);
        var effects=v.transform.Find("Safe Area/Layers/Effects");var confetti=effects.GetComponentsInChildren<Image>(true);
        Assert.That(confetti.Length,Is.EqualTo(160));Assert.That(confetti.All(x=>!x.raycastTarget),Is.True);
        yield return WaitForVideos(p);
        var players=p.GetComponentsInChildren<VideoPlayer>(true);
        Assert.That(players.Length,Is.EqualTo(2));
        Assert.That(players.All(player=>player.frame>=4),Is.True);
        Assert.That(p.Find("PopupContent/Celebration/Logo").gameObject.activeSelf,Is.False);
        Assert.That(p.Find("PopupContent/Celebration").localScale,Is.EqualTo(Vector3.one));
        Assert.That(confetti.Any(x=>x.gameObject.activeSelf&&x.color.a>0),Is.True);
        Click(p.Find("DimBackground"),new Vector2(20,Screen.height-20));
        Assert.That(p.Find("PopupContent/Settlement").gameObject.activeSelf,Is.True);
        Assert.That(p.Find("PopupContent/Celebration").gameObject.activeSelf,Is.False);
        Continue(p).GetComponent<Button>().onClick.Invoke();Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().Loading.Value,Is.False,"Advancing tap must not trigger Continue in the same frame.");
        yield return new WaitForSecondsRealtime(.35f);
        Assert.That(p.Find("PopupContent/Settlement").localScale,Is.EqualTo(Vector3.one));
        Assert.That(p.Find("PopupContent/Settlement/Timer/Time").GetComponent<Text>().text,Is.EqualTo("1:11"));
        var id=p.GetInstanceID();v.enabled=false;yield return null;Assert.That(p.gameObject.activeSelf,Is.False);
        v.enabled=true;yield return null;Assert.That(Popup(v).GetInstanceID(),Is.EqualTo(id));Assert.That(p.Find("PopupContent/Settlement").gameObject.activeSelf,Is.True);
    }
    private static IEnumerator WaitForVideos(Transform popup)
    {
        var players=popup.GetComponentsInChildren<VideoPlayer>(true);var deadline=Time.realtimeSinceStartup+8f;
        while(players.Any(player=>player.frame<4)&&Time.realtimeSinceStartup<deadline)yield return null;
        Assert.That(players.All(player=>player.isPrepared&&player.frame>=4),Is.True,"Both celebration videos must decode and advance.");
    }
    [UnityTest] public IEnumerator SuppliedVideosCompositeAlphaUnscaledAndReleaseOnSettlement()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        Time.timeScale=0;Win(view);yield return null;var popup=Popup(view);yield return WaitForVideos(popup);
        var players=popup.GetComponentsInChildren<VideoPlayer>(true);Assert.That(Math.Abs(players[0].frame-players[1].frame),Is.LessThanOrEqualTo(2));
        yield return new WaitForSecondsRealtime(.6f);
        System.IO.Directory.CreateDirectory("/private/tmp/victory-video-analysis/runtime");
        var textures=players.Select(player=>player.targetTexture).ToArray();
        foreach(var player in players)
        {
            Assert.That(player.audioOutputMode,Is.EqualTo(VideoAudioOutputMode.AudioSource));
            Assert.That(player.timeUpdateMode,Is.EqualTo(VideoTimeUpdateMode.UnscaledGameTime));
            var rt=player.targetTexture;Assert.That(rt.IsCreated(),Is.True);var previous=RenderTexture.active;RenderTexture.active=rt;
            var pixels=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);pixels.Apply();RenderTexture.active=previous;
            var alpha=pixels.GetPixels32();Assert.That(alpha.Any(c=>c.a==0),Is.True,"Transparent pixels must survive native video decoding.");
            Assert.That(alpha.Any(c=>c.a>240),Is.True,"The character/logo must remain visible over transparency.");
            System.IO.File.WriteAllBytes("/private/tmp/victory-video-analysis/runtime/"+player.clip.name+".png",pixels.EncodeToPNG());UnityEngine.Object.Destroy(pixels);
        }
        ScreenCapture.CaptureScreenshot("/private/tmp/victory-video-analysis/runtime/combined.png");yield return new WaitForSecondsRealtime(2.5f);
        foreach(var player in players)
        {
            Assert.That(player.isPlaying,Is.False,"Each clip plays once and holds its final frame.");
            Assert.That(player.frame,Is.GreaterThanOrEqualTo((long)player.clip.frameCount-2));
            var previous=RenderTexture.active;var rt=player.targetTexture;RenderTexture.active=rt;
            var end=new Texture2D(rt.width,rt.height,TextureFormat.RGBA32,false);end.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);end.Apply();RenderTexture.active=previous;
            var visible=end.GetPixels32().Count(c=>c.a>240);
            Assert.That(visible,player.clip.name=="VictoryLogo"?Is.GreaterThan(100):Is.EqualTo(0));UnityEngine.Object.Destroy(end);
        }
        ScreenCapture.CaptureScreenshot("/private/tmp/victory-video-analysis/runtime/final-frame.png");yield return null;
        Click(popup.Find("DimBackground"));yield return null;
        Assert.That(players.All(player=>!player.isPlaying&&player.targetTexture==null),Is.True);
        Assert.That(textures.All(texture=>!texture.IsCreated()),Is.True);
        Assert.That(popup.Find("PopupContent/Settlement").gameObject.activeSelf,Is.True);
    }
    [UnityTest] public IEnumerator CelebrationUsesBothOriginalTracksWithMusicSettingAndSkip()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        Time.timeScale=0;Win(view);yield return null;var popup=Popup(view);yield return WaitForVideos(popup);
        var players=popup.GetComponentsInChildren<VideoPlayer>(true);
        foreach(var player in players)
        {
            Assert.That(player.audioOutputMode,Is.EqualTo(VideoAudioOutputMode.AudioSource),"Original track must be audible through the music setting.");
            Assert.That(player.audioTrackCount,Is.EqualTo(1));Assert.That(player.IsAudioTrackEnabled(0),Is.True);
            var source=player.GetTargetAudioSource(0);Assert.That(source,Is.Not.Null);
            Assert.That(source.spatialBlend,Is.Zero);Assert.That(source.loop||source.playOnAwake||source.mute,Is.False);
            Assert.That(source.volume,Is.EqualTo(.65f).Within(.001f));
        }
        var sources=players.Select(player=>player.GetTargetAudioSource(0)).ToArray();var peaks=new float[2];var data=new float[512];
        var deadline=Time.realtimeSinceStartup+.6f;
        while(Time.realtimeSinceStartup<deadline)
        {
            for(var i=0;i<sources.Length;i++){sources[i].GetOutputData(data,0);foreach(var sample in data)peaks[i]=Mathf.Max(peaks[i],Mathf.Abs(sample));}
            yield return null;
        }
        Assert.That(peaks.All(peak=>peak>.0001f),Is.True,"Both native video audio sources must output samples.");
        var settings=ClutterHuntApp.Interface.GetModel<UserSettingsModel>();settings.Music.Value=false;
        Assert.That(sources.All(source=>source.mute),Is.True);
        var frames=players.Select(player=>player.frame).ToArray();yield return new WaitForSecondsRealtime(.15f);
        Assert.That(players.Select((player,i)=>player.frame>frames[i]).All(advanced=>advanced),Is.True,"Muting music must not pause or restart the animations.");
        settings.Sound.Value=false;settings.Music.Value=true;Assert.That(sources.All(source=>!source.mute),Is.True,"Sound is independent of victory music.");
        var background=GameObject.Find("Game Audio").transform.Find("Music").GetComponent<AudioSource>();
        Assert.That(background.isPlaying,Is.False);Assert.That(background.clip,Is.Null,"Legacy victory music must not overlap the new tracks.");
        Click(popup.Find("DimBackground"));yield return null;
        Assert.That(sources.All(source=>!source.isPlaying),Is.True);Assert.That(players.All(player=>!player.isPlaying),Is.True);
        settings.Music.Value=false;Assert.That(sources.All(source=>!source.isPlaying),Is.True,"Hidden videos cannot restart through settings.");
    }
    [UnityTest] public IEnumerator VideoPreparationCanBeSkippedAndOwnerPauseAndMissingClipRecover()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Win(view);yield return null;
        var popup=Popup(view);var players=popup.GetComponentsInChildren<VideoPlayer>(true);yield return WaitForVideos(popup);
        popup.SendMessage("OnApplicationPause",true);Assert.That(players.All(player=>!player.isPlaying&&player.targetTexture==null),Is.True);
        popup.SendMessage("OnApplicationPause",false);yield return WaitForVideos(popup);
        view.enabled=false;yield return null;Assert.That(players.All(player=>!player.isPlaying&&player.targetTexture==null),Is.True);
        view.enabled=true;yield return null;yield return WaitForVideos(popup);
        popup.GetComponent<VictorySettlementPopupView>().SendMessage("HideForOwner");yield return null;
        players.First(player=>player.clip.name=="VictoryLogo").clip=null;
        typeof(VictorySettlementPopupView).GetMethod("Show",Private).Invoke(popup.GetComponent<VictorySettlementPopupView>(),new object[]{71d,3});yield return null;
        Assert.That(popup.Find("PopupContent/Celebration/Logo").gameObject.activeSelf,Is.True,"Missing video falls back to the original interactive logo.");
        Click(popup.Find("DimBackground"));yield return null;Assert.That(popup.Find("PopupContent/Settlement").gameObject.activeSelf,Is.True);
    }
    [UnityTest] public IEnumerator TapDuringPreparationCancelsBothVideosWithoutLateRestart()
    {
        yield return GameplayTestSupport.LoadLevel(3);Win(UnityEngine.Object.FindObjectOfType<FirstLevelView>());
        var popup=Popup(UnityEngine.Object.FindObjectOfType<FirstLevelView>());yield return null;Click(popup.Find("DimBackground"));
        yield return new WaitForSecondsRealtime(.5f);Assert.That(popup.Find("PopupContent/Settlement").gameObject.activeSelf,Is.True);
        Assert.That(popup.GetComponentsInChildren<VideoPlayer>(true).All(player=>!player.isPlaying&&player.targetTexture==null),Is.True);
    }
    [UnityTest] public IEnumerator InsufficientEnergyKeepsSettlementThenContinueLoadsNextOnlyOnce()
    {
        yield return GameplayTestSupport.LoadLevel(3);for(var i=0;i<12;i++)yield return null;
        var v=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var app=ClutterHuntApp.Interface;var w=app.GetModel<WalletModel>();w.Energy.Value=0;
        Win(v);yield return null;var p=Popup(v);Assert.That(p,Is.Not.Null,"Two-stage victory popup is missing.");Click(p.Find("DimBackground"));yield return new WaitForSecondsRealtime(.35f);
        Click(Continue(p));var energyDeadline=Time.realtimeSinceStartup+3f;while(!app.GetModel<MenuModel>().EnergyShortageOpen.Value&&Time.realtimeSinceStartup<energyDeadline)yield return null;
        Assert.That(app.GetModel<MenuModel>().EnergyShortageOpen.Value,Is.True);Assert.That(p.gameObject.activeSelf,Is.True);
        var shortage=v.GetComponentsInChildren<EnergyShortagePopupView>(true).Single().transform;
        var shortageMotion=shortage.GetComponent<UiPopupMotion>();while(shortageMotion.IsAnimating&&Time.realtimeSinceStartup<energyDeadline)yield return null;
        var close=shortage.GetComponentsInChildren<Button>(true).First(x=>x.name=="Close");Click(close.transform);yield return new WaitForSecondsRealtime(.25f);
        var beforeContinue=app.GetModel<LevelModel>().ReadyGeneration;w.Energy.Value=3;Click(Continue(p));Continue(p).GetComponent<Button>().onClick.Invoke();Assert.That(w.Energy.Value,Is.EqualTo(2));
        yield return GameplayTestSupport.WaitForLevelReady(4,beforeContinue);
        Assert.That(ClutterHuntApp.Interface.GetModel<LevelModel>().CurrentLevel,Is.EqualTo(4));Assert.That(w.Energy.Value,Is.EqualTo(2));
    }
    [UnityTest] public IEnumerator FinalAvailableLevelReturnsHomeWithoutSpendingEnergy()
    {
        yield return GameplayTestSupport.LoadLevel(7);for(var i=0;i<12;i++)yield return null;
        var v=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var w=ClutterHuntApp.Interface.GetModel<WalletModel>();var energy=w.Energy.Value;
        Win(v,901,1);yield return null;var p=Popup(v);Assert.That(p,Is.Not.Null,"Two-stage victory popup is missing.");Click(p.Find("DimBackground"));yield return new WaitForSecondsRealtime(.35f);
        Assert.That(p.Find("PopupContent/Settlement/StarLeft").gameObject.activeSelf,Is.True);
        Assert.That(p.Find("PopupContent/Settlement/StarCenter").gameObject.activeSelf,Is.False);
        Assert.That(p.Find("PopupContent/Settlement/StarRight").gameObject.activeSelf,Is.False);
        Click(Continue(p));yield return GameplayTestSupport.WaitForMenuReady();
        Assert.That(SceneManager.GetActiveScene().name,Is.EqualTo("MainMenu"));Assert.That(w.Energy.Value,Is.EqualTo(energy));
    }
    [UnityTest] public IEnumerator BackgroundAndOwnerDisableExcludeWaitingFromTheRealRound()
    {
        yield return GameplayTestSupport.LoadLevel(3);for(var i=0;i<12;i++)yield return null;
        var v=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var model=ClutterHuntApp.Interface.GetModel<LevelModel>();
        typeof(FirstLevelView).GetMethod("OnApplicationFocus",Private).Invoke(v,new object[]{true});
        typeof(FirstLevelView).GetMethod("OnApplicationPause",Private).Invoke(v,new object[]{true});var before=model.ElapsedSeconds;
        yield return new WaitForSecondsRealtime(.2f);Assert.That(model.ElapsedSeconds,Is.EqualTo(before));
        typeof(FirstLevelView).GetMethod("OnApplicationPause",Private).Invoke(v,new object[]{false});
        yield return new WaitForSecondsRealtime(.1f);Assert.That(model.ElapsedSeconds-before,Is.InRange(.05,.18));
        v.enabled=false;before=model.ElapsedSeconds;yield return new WaitForSecondsRealtime(.2f);v.enabled=true;yield return null;
        Assert.That(model.ElapsedSeconds-before,Is.LessThan(.08));
    }
    [UnityTest] public IEnumerator FocusAndPauseCallbacksExcludeBackgroundInEitherOrder()
    {
        yield return GameplayTestSupport.LoadLevel(3);for(var i=0;i<12;i++)yield return null;
        var v=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var model=ClutterHuntApp.Interface.GetModel<LevelModel>();
        var focus=typeof(FirstLevelView).GetMethod("OnApplicationFocus",Private);var pause=typeof(FirstLevelView).GetMethod("OnApplicationPause",Private);
        Assert.That(focus,Is.Not.Null,"Desktop focus loss must suspend the round with runInBackground enabled.");
        focus.Invoke(v,new object[]{true});yield return new WaitForSecondsRealtime(.05f);focus.Invoke(v,new object[]{false});var before=model.ElapsedSeconds;
        pause.Invoke(v,new object[]{true});yield return new WaitForSecondsRealtime(.15f);focus.Invoke(v,new object[]{true});yield return new WaitForSecondsRealtime(.15f);
        Assert.That(model.ElapsedSeconds,Is.EqualTo(before),"Focus gain must not resume an application that is still paused.");
        pause.Invoke(v,new object[]{false});yield return new WaitForSecondsRealtime(.1f);Assert.That(model.ElapsedSeconds-before,Is.InRange(.05,.18));
        focus.Invoke(v,new object[]{false});before=model.ElapsedSeconds;pause.Invoke(v,new object[]{true});pause.Invoke(v,new object[]{false});yield return new WaitForSecondsRealtime(.15f);
        Assert.That(model.ElapsedSeconds,Is.EqualTo(before),"Resume must not accrue time while focus is still absent.");
        focus.Invoke(v,new object[]{true});yield return new WaitForSecondsRealtime(.1f);Assert.That(model.ElapsedSeconds-before,Is.InRange(.05,.18));
    }
    [UnityTest] public IEnumerator PortraitLayoutsShowAllThreeRatingsAndCaptureOriginalSprites()
    {
        var asm=typeof(UnityEditor.Editor).Assembly;var sizesType=asm.GetType("UnityEditor.GameViewSizes");
        var sizes=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null,null);
        var group=sizesType.GetProperty("currentGroup").GetValue(sizes,null);var gameType=asm.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(gameType);var original=(int)gameType.GetProperty("selectedSizeIndex").GetValue(window,null);
        foreach(var viewport in new[]{new Vector2Int(720,1560),new Vector2Int(1080,1920)})
        {
            var size=Activator.CreateInstance(asm.GetType("UnityEditor.GameViewSize"),Enum.Parse(asm.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),viewport.x,viewport.y,"Victory verification");
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});var index=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            try
            {
                gameType.GetProperty("selectedSizeIndex").SetValue(window,index,null);window.Repaint();
                yield return GameplayTestSupport.LoadLevel(3);for(var i=0;i<12;i++)yield return null;
                var v=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Win(v);yield return new WaitForSecondsRealtime(.72f);var popup=Popup(v);Assert.That(popup,Is.Not.Null);
                System.IO.Directory.CreateDirectory("/private/tmp/victory-implementation/captures");
                var logo="/private/tmp/victory-implementation/captures/Logo-"+viewport.x+"x"+viewport.y+"-"+Guid.NewGuid().ToString("N")+".png";
                ScreenCapture.CaptureScreenshot(logo);for(var i=0;i<120&&!System.IO.File.Exists(logo);i++)yield return null;Assert.That(System.IO.File.Exists(logo),Is.True);
                var background=new Texture2D(2,2);ImageConversion.LoadImage(background,System.IO.File.ReadAllBytes(logo));var corner=background.GetPixel(5,5);UnityEngine.Object.Destroy(background);
                Assert.That(Mathf.Max(corner.r,Mathf.Max(corner.g,corner.b)),Is.InRange(.02f,.6f),"Victory uses a translucent dim: the underlying level remains visible.");
                Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(2.5f);
                foreach(var count in new[]{3,2,1})
                {
                    var model=ClutterHuntApp.Interface.GetModel<LevelModel>();typeof(LevelModel).GetProperty("VictoryStars").SetValue(model,count);
                    var controller=popup.GetComponent(popup.GetComponents<MonoBehaviour>().Single(x=>x.GetType().Name=="VictorySettlementPopupView").GetType());
                    controller.GetType().GetMethod("Show",Private).Invoke(controller,new object[]{count==3?71d:count==2?611d:901d,count});yield return null;
                    foreach(var element in new[]{"StarBase","StarLeft","StarCenter","StarRight","Continue","Timer"})
                    {
                        var r=(RectTransform)popup.Find("PopupContent/Settlement/"+element);var corners=new Vector3[4];r.GetWorldCorners(corners);
                        foreach(var c in corners){var pt=RectTransformUtility.WorldToScreenPoint(null,c);Assert.That(pt.x,Is.InRange(-1f,Screen.width+1f),element);Assert.That(pt.y,Is.InRange(-1f,Screen.height+1f),element);}
                    }
                    foreach(var name in new[]{"StarBase","StarLeft","StarCenter","StarRight"})
                        Assert.That(UnityEditor.AssetDatabase.GetAssetPath(popup.Find("PopupContent/Settlement/"+name).GetComponent<Image>().sprite),Is.EqualTo("Assets/Sprites/UI/Victory/"+name+".png"));
                    Assert.That(popup.Find("PopupContent/Settlement/StarCenter").gameObject.activeSelf,Is.EqualTo(count>=2));
                    Assert.That(popup.Find("PopupContent/Settlement/StarRight").gameObject.activeSelf,Is.EqualTo(count==3));
                    var file="/private/tmp/victory-implementation/captures/Settlement-"+count+"-"+viewport.x+"x"+viewport.y+"-"+Guid.NewGuid().ToString("N")+".png";
                    ScreenCapture.CaptureScreenshot(file);for(var i=0;i<120&&!System.IO.File.Exists(file);i++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
                }
            }
            finally{gameType.GetProperty("selectedSizeIndex").SetValue(window,original,null);group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{index});}
        }
    }
    private static Mesh RayMesh(VictoryRaysGraphic ray)
    {
        var mesh=new Mesh();
        using(var vertices=new VertexHelper())
        {
            typeof(VictoryRaysGraphic).GetMethod("OnPopulateMesh",Private|BindingFlags.DeclaredOnly).Invoke(ray,new object[]{vertices});
            vertices.FillMesh(mesh);
        }
        return mesh;
    }
    [UnityTest] public IEnumerator RewardRaysFlowAndBreatheUnscaledWithoutMovingRewardsAndResetOnReopen()
    {
        yield return GameplayTestSupport.LoadLevel(3);var view=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
        Win(view);yield return null;var popup=Popup(view);Click(popup.Find("DimBackground"));yield return new WaitForSecondsRealtime(1.3f);
        var stage=popup.Find("PopupContent/Settlement");var rays=new[]{stage.Find("StarRays").GetComponent<VictoryRaysGraphic>(),stage.Find("CoinRays").GetComponent<VictoryRaysGraphic>()};
        var rewards=new[]{stage.Find("StarLeft"),stage.Find("StarCenter"),stage.Find("StarRight"),stage.Find("Coins"),stage.Find("Timer")};
        var positions=rewards.Select(t=>t.localPosition).ToArray();var scales=rewards.Select(t=>t.localScale).ToArray();var colors=rays.Select(t=>t.color).ToArray();
        var before=rays.Select(RayMesh).ToArray();Time.timeScale=0;yield return new WaitForSecondsRealtime(.75f);
        for(var n=0;n<rays.Length;n++)
        {
            var after=RayMesh(rays[n]);var a=before[n];var b=after;
            Assert.That(a.vertices.Length!=b.vertices.Length||a.vertices.Where((v,j)=>Vector3.Distance(v,b.vertices[j])>.2f).Any(),Is.True,"Ray angles must flow even at timeScale0.");
            Assert.That(Mathf.Abs(a.colors32[0].a-b.colors32[0].a),Is.GreaterThan(1),"Ray brightness must breathe.");
            if(n==0)Assert.That(b.vertices.All(v=>v.y>=-.001f),Is.True,"Gold rays remain above the plate center.");
            Assert.That(rays[n].color,Is.EqualTo(colors[n]));Assert.That(rays[n].raycastTarget,Is.False);
            UnityEngine.Object.Destroy(a);UnityEngine.Object.Destroy(b);
        }
        for(var n=0;n<rewards.Length;n++){Assert.That(rewards[n].localPosition,Is.EqualTo(positions[n]));Assert.That(rewards[n].localScale,Is.EqualTo(scales[n]));}
        System.IO.Directory.CreateDirectory("/private/tmp/victory-dynamic-rays");
        ScreenCapture.CaptureScreenshot("/private/tmp/victory-dynamic-rays/settlement.png");yield return new WaitForSecondsRealtime(.15f);
        var clock=typeof(VictoryRaysGraphic).GetField("elapsed",Private);stage.gameObject.SetActive(false);var held=(float)clock.GetValue(rays[0]);yield return new WaitForSecondsRealtime(.2f);
        Assert.That((float)clock.GetValue(rays[0]),Is.EqualTo(held));stage.gameObject.SetActive(true);
        Assert.That((float)clock.GetValue(rays[0]),Is.EqualTo(0f));yield return null;Assert.That((float)clock.GetValue(rays[0]),Is.GreaterThan(0));
    }
    [UnityTest] public IEnumerator DecorativeStarRaysProduceVisiblePixels()
    {
        yield return GameplayTestSupport.LoadLevel(3);for(var i=0;i<12;i++)yield return null;
        var v=UnityEngine.Object.FindObjectOfType<FirstLevelView>();Win(v);yield return null;var popup=Popup(v);Click(popup.Find("DimBackground"));
        yield return new WaitForSecondsRealtime(3f);var stage=popup.Find("PopupContent/Settlement");
        foreach(Transform child in stage)if(child.name!="StarRays")child.gameObject.SetActive(false);
        var ray=stage.Find("StarRays");ray.gameObject.SetActive(false);Canvas.ForceUpdateCanvases();yield return null;
        var baselineFile="/private/tmp/victory-implementation/rays-baseline-"+Guid.NewGuid().ToString("N")+".png";
        ScreenCapture.CaptureScreenshot(baselineFile);for(var i=0;i<120&&!System.IO.File.Exists(baselineFile);i++)yield return null;
        Assert.That(System.IO.File.Exists(baselineFile),Is.True);var baseline=new Texture2D(2,2);ImageConversion.LoadImage(baseline,System.IO.File.ReadAllBytes(baselineFile));var before=baseline.GetPixels32();UnityEngine.Object.Destroy(baseline);
        ray.gameObject.SetActive(true);Canvas.ForceUpdateCanvases();yield return null;
        var file="/private/tmp/victory-implementation/rays-"+Guid.NewGuid().ToString("N")+".png";
        ScreenCapture.CaptureScreenshot(file);for(var i=0;i<120&&!System.IO.File.Exists(file);i++)yield return null;Assert.That(System.IO.File.Exists(file),Is.True);
        var image=new Texture2D(2,2);ImageConversion.LoadImage(image,System.IO.File.ReadAllBytes(file));var after=image.GetPixels32();UnityEngine.Object.Destroy(image);
        var visible=Enumerable.Range(0,before.Length).Count(i=>after[i].r-before[i].r>20||after[i].g-before[i].g>20);
        Assert.That(visible,Is.GreaterThan(100),"Victory rays must visibly change the rendered pixels over the dimmed level.");
    }
    [UnityTest] public IEnumerator GoldStarContoursFitInsideTheirOwnFrameSockets()
    {
        yield return GameplayTestSupport.LoadLevel(3);yield return null;
        var prefab=UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Prefabs/UI/Popups/VictorySettlementPopup.prefab");
        var stage=prefab.transform.Find("PopupContent/Settlement");var plate=stage.Find("StarBase").GetComponent<Image>();
        int width,height;var pixels=ReadSourcePixels(plate.sprite,out width,out height);var plateRect=DrawnRect(plate);
        var seeds=new[]{new Vector2Int(212,253),new Vector2Int(548,318),new Vector2Int(885,251)};
        var names=new[]{"StarLeft","StarCenter","StarRight"};
        for(var slot=0;slot<3;slot++)
        {
            var hole=new bool[width*height];var queue=new Queue<int>();var seed=seeds[slot].y*width+seeds[slot].x;
            hole[seed]=true;queue.Enqueue(seed);var holeCount=0;
            while(queue.Count>0)
            {
                var index=queue.Dequeue();holeCount++;
                foreach(var next in new[]{index-1,index+1,index-width,index+width})
                {
                    if(next<0||next>=hole.Length||hole[next])continue;var c=pixels[next];
                    if(c.a<=200||c.r>=60||c.g>=100||c.b<=70||c.b<=c.g*1.5f)continue;
                    hole[next]=true;queue.Enqueue(next);
                }
            }
            Assert.That(holeCount,Is.GreaterThan(40000),"Independent source-art socket mask must be complete.");
            var star=stage.Find(names[slot]).GetComponent<Image>();int sw,sh;var gold=ReadSourcePixels(star.sprite,out sw,out sh);var rect=DrawnRect(star);
            var a=(Vector2)plate.rectTransform.InverseTransformPoint(star.rectTransform.TransformPoint(rect.min));
            var b=(Vector2)plate.rectTransform.InverseTransformPoint(star.rectTransform.TransformPoint(rect.max));
            var left=Mathf.FloorToInt((a.x-plateRect.xMin)/plateRect.width*width)-1;var right=Mathf.CeilToInt((b.x-plateRect.xMin)/plateRect.width*width)+1;
            var bottom=Mathf.FloorToInt((a.y-plateRect.yMin)/plateRect.height*height)-1;var top=Mathf.CeilToInt((b.y-plateRect.yMin)/plateRect.height*height)+1;
            // The reference gold reaches through the dark inner shadow to the white wall.
            var allowed=(bool[])hole.Clone();
            for(var y=8;y<height-8;y++)for(var x=8;x<width-8;x++)
            {
                if(!hole[y*width+x])continue;
                for(var dy=-8;dy<=8;dy++)for(var dx=-8;dx<=8;dx++)
                    if(dx*dx+dy*dy<=64)allowed[(y+dy)*width+x+dx]=true;
            }
            var fill=0;var overlap=0;var insideWall=0;
            for(var y=bottom;y<=top;y++)for(var x=left;x<=right;x++)
            {
                var local=new Vector2(plateRect.xMin+(x+.5f)/width*plateRect.width,plateRect.yMin+(y+.5f)/height*plateRect.height);
                var point=(Vector2)star.rectTransform.InverseTransformPoint(plate.rectTransform.TransformPoint(local));
                var sx=Mathf.FloorToInt((point.x-rect.xMin)/rect.width*sw);var sy=Mathf.FloorToInt((point.y-rect.yMin)/rect.height*sh);
                if(sx<0||sy<0||sx>=sw||sy>=sh||gold[sy*sw+sx].a<128)continue;
                fill++;if(x>=0&&x<width&&y>=0&&y<height)
                {if(hole[y*width+x])overlap++;if(allowed[y*width+x])insideWall++;}
            }
            Assert.That(fill,Is.GreaterThan(40000),names[slot]);
            Assert.That((fill-insideWall)/(float)fill,Is.LessThan(.025f),names[slot]+" spills over the white frame.");
            Assert.That((holeCount-overlap)/(float)holeCount,Is.LessThan(.003f),names[slot]+" leaves a visible blue gap in its socket.");
        }
    }
    private static Rect DrawnRect(Image image)
    {
        var rect=image.rectTransform.rect;if(!image.preserveAspect)return rect;var native=image.sprite.rect.size;
        var scale=Mathf.Min(rect.width/native.x,rect.height/native.y);var size=native*scale;
        return new Rect(rect.center-size*.5f,size);
    }
    private static Color32[] ReadSourcePixels(Sprite sprite,out int width,out int height)
    {
        var texture=new Texture2D(2,2);ImageConversion.LoadImage(texture,System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(sprite)));
        width=texture.width;height=texture.height;var pixels=texture.GetPixels32();UnityEngine.Object.DestroyImmediate(texture);return pixels;
    }
    [UnityTest] public IEnumerator MissingPresentationUsesTheExistingResultFallback()
    {
        yield return GameplayTestSupport.LoadLevel(3);for(var i=0;i<12;i++)yield return null;
        var v=UnityEngine.Object.FindObjectOfType<FirstLevelView>();var field=typeof(FirstLevelView).GetField("victorySettlementResource",Private);
        Assert.That(field,Is.Not.Null,"Victory resource configuration is missing.");field.SetValue(v,"MissingVictoryPopup");
        LogAssert.Expect(LogType.Warning,"Missing or invalid victory popup: MissingVictoryPopup");Win(v);yield return null;
        Assert.That(v.transform.Find("Safe Area/Layers/Popups/Result Modal").gameObject.activeSelf,Is.True);
        Assert.That(v.transform.Find("Pages").GetComponent<CanvasGroup>().blocksRaycasts,Is.False);
        yield return new WaitForSecondsRealtime(.35f);var wallet=ClutterHuntApp.Interface.GetModel<WalletModel>();var coins=wallet.Coins.Value;var generation=ClutterHuntApp.Interface.GetModel<LevelModel>().ReadyGeneration;
        Click(((Button)typeof(FirstLevelView).GetField("confirm",Private).GetValue(v)).transform);
        yield return GameplayTestSupport.WaitForLevelReady(4,generation);Assert.That(wallet.Coins.Value,Is.EqualTo(coins+30),"Fallback Continue must also grant the earned reward.");
    }
}
#endif
