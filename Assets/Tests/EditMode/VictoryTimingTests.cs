using System;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;

public sealed class VictoryTimingTests
{
    private object previous;
    private Action<ClutterHuntApp> patch;
    private IArchitecture app;
    private LevelModel model;
    private Clock clock;
    private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static|BindingFlags.NonPublic);
    private sealed class Clock : IFoundationClock
    {
        public float Now;
        public DateTimeOffset UtcNow => new DateTimeOffset(2026,11,22,0,0,0,TimeSpan.Zero);
        public float RealtimeSinceStartup => Now;
    }
    [SetUp] public void Setup()
    {
        previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);clock=new Clock();
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<IFoundationClock>(clock);};
        app=ClutterHuntApp.Interface;model=app.GetModel<LevelModel>(); Start();
    }
    [TearDown] public void Cleanup(){App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    private void Start()
    {
        app.SendCommand(new StartLevelCommand(new LevelDefinition{
            shapes=new[]{new LevelShape{category=1,outline=new[]{new Vector2(-10,-10),new Vector2(10,-10),new Vector2(10,10),new Vector2(-10,10)}}},
            orders=new[]{new LevelOrder{category=1,target=1}},
            placements=new[]{new LevelPlacement{shape=0,position=Vector2.zero,scale=Vector2.one}}
        }));
    }
    private void Tick(bool active)
    {
        var t=typeof(LevelModel).Assembly.GetType("ClutterHunt.UpdateLevelClockCommand");
        Assert.That(t,Is.Not.Null,"Active round clock command is missing.");
        app.SendCommand((ICommand)Activator.CreateInstance(t,new object[]{active}));
    }
    private double Seconds => Convert.ToDouble(Property("ElapsedSeconds"));
    private object Property(string name){var p=typeof(LevelModel).GetProperty(name);Assert.That(p,Is.Not.Null,name+" is missing.");return p.GetValue(model,null);}
    [TestCase(0f,3)] [TestCase(300f,3)] [TestCase(300.1f,2)] [TestCase(600f,2)] [TestCase(900f,2)] [TestCase(900.1f,1)]
    public void WinningFreezesTheConfirmedStarBoundaries(float seconds,int stars)
    {
        clock.Now=seconds;Tick(true);app.SendCommand(new PickLevelItemCommand(Vector2.zero));
        Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(Property("VictoryStars"),Is.EqualTo(stars));
        clock.Now+=200;Tick(true);Assert.That(Seconds,Is.EqualTo(seconds).Within(.001));
    }
    [Test] public void ExcludesInactiveIntervalsAndResetsOnReplay()
    {
        clock.Now=20;Tick(false);clock.Now=1000;Tick(true);clock.Now=1030;Tick(true);
        Assert.That(Seconds,Is.EqualTo(50));Start();Assert.That(Seconds,Is.Zero);
        clock.Now=1040;Tick(true);Assert.That(Seconds,Is.EqualTo(10));
    }
    [Test] public void SettingsAndFailedWaitingDoNotAccumulate()
    {
        clock.Now=20;Tick(true);app.GetModel<MenuModel>().SettingsOpen.Value=true;Tick(true);
        clock.Now=200;Tick(true);Assert.That(Seconds,Is.EqualTo(20));
        app.GetModel<MenuModel>().SettingsOpen.Value=false;Tick(true);clock.Now=210;Tick(true);
        typeof(LevelModel).GetProperty("Status").SetValue(model,LevelStatus.Failed);clock.Now=1000;Tick(true);
        Assert.That(Seconds,Is.EqualTo(30));
    }
    [Test] public void PaidRevivalKeepsEarlierActiveTimeButExcludesTheFailedWait()
    {
        var square=new[]{new Vector2(-10,-10),new Vector2(10,-10),new Vector2(10,10),new Vector2(-10,10)};
        var placements=new LevelPlacement[8];for(var i=0;i<8;i++)placements[i]=new LevelPlacement{shape=i==0?0:1,position=new Vector2(i*60,0),scale=Vector2.one};
        app.SendCommand(new StartLevelCommand(new LevelDefinition{shapes=new[]{new LevelShape{category=1,outline=square},new LevelShape{category=2,outline=square}},orders=new[]{new LevelOrder{category=1,target=1}},placements=placements},1));
        clock.Now=20;for(var i=1;i<8;i++)app.SendCommand(new PickLevelItemCommand(new Vector2(i*60,0)));
        Assert.That(model.Status,Is.EqualTo(LevelStatus.Failed));Assert.That(Seconds,Is.EqualTo(20));
        clock.Now=1000;Assert.That(app.SendCommand<bool>(new ReviveFromStorageFullCommand()),Is.True);Tick(true);
        clock.Now=1030;app.SendCommand(new PickLevelItemCommand(Vector2.zero));Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));
        Assert.That(Seconds,Is.EqualTo(50));Assert.That(Property("VictoryStars"),Is.EqualTo(3));
    }
    [Test] public void PickIncludesTheTimeSinceTheLastRenderTick()
    {
        clock.Now=301;app.SendCommand(new PickLevelItemCommand(Vector2.zero));
        Assert.That(Seconds,Is.EqualTo(301));Assert.That(Property("VictoryStars"),Is.EqualTo(2));
    }
}
