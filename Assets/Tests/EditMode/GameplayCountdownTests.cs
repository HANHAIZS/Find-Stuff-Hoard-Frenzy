using System;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;

public sealed class GameplayCountdownTests
{
    private sealed class Clock:IFoundationClock
    {
        public float Now,Step;
        public DateTimeOffset UtcNow=>new DateTimeOffset(2026,11,24,0,0,0,TimeSpan.Zero);
        public float RealtimeSinceStartup {get{var value=Now;Now+=Step;return value;}}
    }
    private object previous;private Action<ClutterHuntApp> patch;private Clock clock;
    private IArchitecture app;private LevelModel model;
    private static FieldInfo App=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp]public void Setup()
    {
        previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);clock=new Clock();
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<IFoundationClock>(clock);};
        app=ClutterHuntApp.Interface;model=app.GetModel<LevelModel>();Start();
    }
    [TearDown]public void Cleanup(){App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private void Start()
    {
        var square=new[]{new Vector2(-10,-10),new Vector2(10,-10),new Vector2(10,10),new Vector2(-10,10)};
        app.SendCommand(new StartLevelCommand(new LevelDefinition{shapes=new[]{new LevelShape{category=1,outline=square}},orders=new[]{new LevelOrder{category=1,target=1}},placements=new[]{new LevelPlacement{shape=0,position=Vector2.zero,scale=Vector2.one}}},1));
    }
    private void Tick(bool active=true)=>app.SendCommand(new UpdateLevelClockCommand(active));
    private double Number(string name)
    {var p=typeof(LevelModel).GetProperty(name);Assert.That(p,Is.Not.Null,"Missing countdown state: "+name);return Convert.ToDouble(p.GetValue(model,null));}
    private bool Expired
    {get{var p=typeof(LevelModel).GetProperty("TimeExpired");Assert.That(p,Is.Not.Null);return (bool)p.GetValue(model,null);}}
    private bool Extend()
    {var t=typeof(LevelModel).Assembly.GetType("ClutterHunt.ExtendLevelTimeCommand");Assert.That(t,Is.Not.Null,"Missing paid extension command.");return app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(t));}
    [Test]public void StartsAtFifteenMinutesAndExpiresExactlyAtZeroWithoutCollectingLateTap()
    {
        Assert.That(Number("RemainingSeconds"),Is.EqualTo(900));clock.Now=899.5f;Tick();
        Assert.That(model.Status,Is.EqualTo(LevelStatus.Playing));Assert.That(Number("RemainingSeconds"),Is.EqualTo(.5));
        clock.Now=900;var pickup=app.SendCommand(new PickLevelItemCommand(Vector2.zero));
        Assert.That(pickup.Status,Is.EqualTo(PickupStatus.Ignored));Assert.That(model.Status,Is.EqualTo(LevelStatus.Failed));Assert.That(Expired,Is.True);
        Assert.That(model.RemainingCount,Is.EqualTo(1));Assert.That(model.VictoryStars,Is.Zero);Assert.That(Number("RemainingSeconds"),Is.Zero);
        clock.Now=5000;Tick();Assert.That(model.ElapsedSeconds,Is.EqualTo(900));
    }
    [Test]public void FinalPickupUsesOneDeadlineSnapshotSoItCannotLeaveAnEmptyFailedBoard()
    {
        clock.Now=899.99f;clock.Step=.02f;app.SendCommand(new PickLevelItemCommand(Vector2.zero));
        Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(model.RemainingCount,Is.Zero);
        Assert.That(Expired,Is.False);Assert.That(model.ElapsedSeconds,Is.LessThan(900));
    }
    [Test]public void InactiveIntervalsDoNotConsumeBudgetAndReplayRestoresFullBudget()
    {
        clock.Now=20;Tick(false);clock.Now=5000;Tick();clock.Now=5030;Tick();
        Assert.That(Number("RemainingSeconds"),Is.EqualTo(850));clock.Now=5880;Tick();Assert.That(Expired,Is.True);
        Start();Assert.That(Number("RemainingSeconds"),Is.EqualTo(900));Assert.That(Expired,Is.False);Assert.That(model.Status,Is.EqualTo(LevelStatus.Playing));
    }
    [Test]public void PaidExtensionKeepsBoardAndElapsedAddsTenMinutesAndRejectsDuplicateOrReentry()
    {
        Assert.That(Extend(),Is.False);var wallet=app.GetModel<WalletModel>();wallet.Coins.Value=3000;
        clock.Now=900;Tick();var definition=model.Definition;var reentry=true;
        var sub=wallet.Coins.Register(_=>reentry=Extend());Assert.That(Extend(),Is.True);sub.UnRegister();
        Assert.That(reentry,Is.False);Assert.That(wallet.Coins.Value,Is.EqualTo(2100));Assert.That(model.Definition,Is.SameAs(definition));
        Assert.That(model.RemainingCount,Is.EqualTo(1));Assert.That(model.ElapsedSeconds,Is.EqualTo(900));Assert.That(Number("RemainingSeconds"),Is.EqualTo(600));Assert.That(Expired,Is.False);
        Assert.That(Extend(),Is.False);clock.Now=5000;Tick();Assert.That(Number("RemainingSeconds"),Is.EqualTo(600));clock.Now=5600;Tick();Assert.That(Expired,Is.True);
        Assert.That(Extend(),Is.True);Assert.That(wallet.Coins.Value,Is.EqualTo(1200));Assert.That(Number("RemainingSeconds"),Is.EqualTo(600));
    }
    [Test]public void InsufficientCoinsAndLoadingDoNotModifyExpiredRound()
    {
        clock.Now=900;Tick();var wallet=app.GetModel<WalletModel>();wallet.Coins.Value=899;
        Assert.That(Extend(),Is.False);Assert.That(wallet.Coins.Value,Is.EqualTo(899));Assert.That(Expired,Is.True);Assert.That(Number("RemainingSeconds"),Is.Zero);
        wallet.Coins.Value=1000;app.GetModel<MenuModel>().Loading.Value=true;Assert.That(Extend(),Is.False);Assert.That(wallet.Coins.Value,Is.EqualTo(1000));
        app.GetModel<MenuModel>().Loading.Value=false;Assert.That(Extend(),Is.True);Assert.That(wallet.Coins.Value,Is.EqualTo(100));
    }
    [Test]public void ExtendedWinRetainsElapsedStarRuleAndFreezesRemainingTime()
    {
        clock.Now=900;Tick();Assert.That(Extend(),Is.True);Tick();clock.Now=901;
        app.SendCommand(new PickLevelItemCommand(Vector2.zero));Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(model.VictoryStars,Is.EqualTo(1));
        var remaining=Number("RemainingSeconds");clock.Now=9999;Tick();Assert.That(Number("RemainingSeconds"),Is.EqualTo(remaining));
    }
    private bool BeginFreeze()
    {
        var t=typeof(LevelModel).Assembly.GetType("ClutterHunt.BeginLevelTimeFreezeCommand");
        Assert.That(t,Is.Not.Null,"Missing freeze command");
        return app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(t));
    }
    [Test] public void FreezeHoldsImmediatelyAndChargesOnlyTimeAfterItsEnd()
    {
        clock.Now=2;Assert.That(BeginFreeze(),Is.True);Assert.That(model.ElapsedSeconds,Is.EqualTo(2));
        Assert.That(BeginFreeze(),Is.False);clock.Now=62;Tick();
        Assert.That(model.ElapsedSeconds,Is.EqualTo(2));Assert.That(Number("FreezeSecondsRemaining"),Is.EqualTo(1.4).Within(.001));
        clock.Now=65;Tick();Assert.That(model.ElapsedSeconds,Is.EqualTo(3.6).Within(.001));
        Assert.That(Number("FreezeSecondsRemaining"),Is.Zero);
    }
    [Test] public void FreezeSuspendsWithInactiveClockAndResetCancelsIt()
    {
        Assert.That(BeginFreeze(),Is.True);clock.Now=1;Tick(false);var frozen=Number("FreezeSecondsRemaining");
        clock.Now=100;Tick();Assert.That(Number("FreezeSecondsRemaining"),Is.EqualTo(frozen));
        clock.Now=101;Tick();Assert.That(Number("FreezeSecondsRemaining"),Is.EqualTo(frozen-1));
        Start();Assert.That(Number("FreezeSecondsRemaining"),Is.Zero);Assert.That(model.ElapsedSeconds,Is.Zero);
        app.GetModel<MenuModel>().SettingsOpen.Value=true;Tick();Assert.That(BeginFreeze(),Is.False);
    }
    [Test] public void FreezeCannotReviveTimeoutAndWinningClearsIt()
    {
        Assert.That(BeginFreeze(),Is.True);app.SendCommand(new PickLevelItemCommand(Vector2.zero));
        Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(Number("FreezeSecondsRemaining"),Is.Zero);
        Assert.That(BeginFreeze(),Is.False);Start();clock.Now=900;Tick();Assert.That(Expired,Is.True);
        Assert.That(BeginFreeze(),Is.False);Assert.That(Expired,Is.True);
    }

}
