using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;

public sealed class FanReturnToolTests
{
    private sealed class Clock : IFoundationClock
    {
        public float Now;
        public DateTimeOffset UtcNow => new DateTimeOffset(2026,11,30,0,0,0,TimeSpan.Zero);
        public float RealtimeSinceStartup => Now;
    }
    private object previous;
    private Action<ClutterHuntApp> patch;
    private Clock clock;
    private IArchitecture app;
    private LevelModel model;
    private UnityEngine.Random.State randomState;
    private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
    [SetUp] public void Setup()
    {
        previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);
        clock=new Clock();randomState=UnityEngine.Random.state;UnityEngine.Random.InitState(781);
        ClutterHuntApp.OnRegisterPatch=a=>{a.RegisterUtility<ISaveStore>(new MemorySaveStore());a.RegisterUtility<IFoundationClock>(clock);};
        app=ClutterHuntApp.Interface;model=app.GetModel<LevelModel>();
    }
    [TearDown] public void Cleanup()
    {App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;UnityEngine.Random.state=randomState;}
    private static LevelDefinition Definition(int[] categories,params LevelOrder[] orders)
    {
        var square=new[]{new Vector2(-10,-10),new Vector2(10,-10),new Vector2(10,10),new Vector2(-10,10)};
        return new LevelDefinition{orders=orders,
            shapes=categories.Select(c=>new LevelShape{category=c,outline=square}).ToArray(),
            placements=categories.Select((c,i)=>new LevelPlacement{shape=i,position=new Vector2(i*60,0),scale=Vector2.one}).ToArray()};
    }
    private static LevelOrder Order(int category,int target=1)=>new LevelOrder{category=category,target=target};
    private void Start(LevelDefinition definition)=>app.SendCommand(new StartLevelCommand(definition));
    // Reflection keeps the RED suite compilable before the command/plan types exist.
    private object Begin()
    {
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.BeginFanReturnCommand");
        Assert.That(type,Is.Not.Null,"Missing fan return begin command.");
        var plan=typeof(LevelModel).Assembly.GetType("ClutterHunt.FanReturnPlan");
        Assert.That(plan,Is.Not.Null,"Missing immutable fan return plan.");
        var send=typeof(IArchitecture).GetMethods().Single(m=>m.Name=="SendCommand"&&m.IsGenericMethodDefinition&&m.GetParameters()[0].ParameterType.IsGenericType);
        return send.MakeGenericMethod(plan).Invoke(app,new[]{Activator.CreateInstance(type)});
    }
    private bool Complete(object plan)
    {
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.CompleteFanReturnCommand");Assert.That(type,Is.Not.Null);
        return app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type,new[]{plan}));
    }
    private void Cancel(object plan)
    {
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.CancelFanReturnCommand");Assert.That(type,Is.Not.Null);
        app.SendCommand((ICommand)Activator.CreateInstance(type,new[]{plan}));
    }
    private static T Value<T>(object target,string name)
    {var p=target.GetType().GetProperty(name);Assert.That(p,Is.Not.Null,name);return (T)p.GetValue(target);}
    private bool Active=>Value<bool>(model,"FanActive");
    private void Tick()=>app.SendCommand(new UpdateLevelClockCommand(true));
    private void Stash(int item)
    {
        typeof(LevelModel).GetMethod("RemoveItem",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(model,new object[]{item});
        ((List<int>)typeof(LevelModel).GetProperty("MutableStash",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(model)).Add(item);
    }
    [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(5)] [TestCase(7)]
    public void ReturnsNewestUpToThreeIncludingZeroWithoutTouchingOlderItemsOrOrders(int count)
    {
        var d=Definition(Enumerable.Repeat(8,8).ToArray(),Order(9,2),Order(10));Start(d);
        for(var i=0;i<count;i++)Stash(i);var p=Begin();Assert.That(p,Is.Not.Null);Assert.That(Active,Is.True);
        var want=count==0?new int[0]:count==1?new[]{0}:count==2?new[]{1,0}:count==3?new[]{2,1,0}:count==5?new[]{4,3,2}:new[]{6,5,4};
        Assert.That(Value<IReadOnlyList<int>>(p,"Items"),Is.EqualTo(want));Assert.That(model.Stash.Count,Is.EqualTo(count));
        Assert.That(Complete(p),Is.True);Assert.That(Complete(p),Is.False);Assert.That(Active,Is.False);
        var kept=count>3?count-3:0;Assert.That(model.Stash,Is.EqualTo(Enumerable.Range(0,kept)));
        Assert.That(model.RemainingCount,Is.EqualTo(8-kept));
        for(var i=0;i<count;i++)Assert.That(model.HasItem(i),Is.EqualTo(i>=kept));
        Assert.That(model.OrderAt(0),Is.SameAs(d.orders[0]));Assert.That(model.CollectedAt(0),Is.Zero);Assert.That(model.OrderAt(1),Is.SameAs(d.orders[1]));Assert.That(model.Status,Is.EqualTo(LevelStatus.Playing));
    }
    [Test] public void RestoredItemCanBeCollectedAgainAndCoveredItemStaysCovered()
    {
        var d=Definition(new[]{1,8},Order(1),Order(9));d.placements[1].position=Vector2.zero;d.placements[0].scale=new Vector2(-.7f,1.2f);d.placements[0].angle=23;
        Start(d);Stash(0);var p=Begin();Assert.That(Complete(p),Is.True);
        Assert.That(d.placements[0].scale,Is.EqualTo(new Vector2(-.7f,1.2f)));Assert.That(d.placements[0].angle,Is.EqualTo(23));
        var geometry=typeof(LevelSystem).GetField("board",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(app.GetSystem<LevelSystem>());
        Assert.That((bool)geometry.GetType().GetMethod("IsCovered").Invoke(geometry,new object[]{0,new[]{model.HasItem(0),model.HasItem(1)}}),Is.True);
        var top=app.SendCommand(new PickLevelItemCommand(Vector2.zero));Assert.That(top.Item,Is.EqualTo(1));Assert.That(top.Status,Is.EqualTo(PickupStatus.Stash));
        var lower=app.SendCommand(new PickLevelItemCommand(Vector2.zero));Assert.That(lower.Item,Is.EqualTo(0));Assert.That(lower.Status,Is.EqualTo(PickupStatus.Order));
    }
    [Test] public void ReturnThenNormalOrderCollectionDoesNotGrantTwice()
    {
        Start(Definition(new[]{1},Order(1)));Stash(0);Assert.That(Complete(Begin()),Is.True);
        Assert.That(app.SendCommand(new PickLevelItemCommand(Vector2.zero)).Status,Is.EqualTo(PickupStatus.Order));Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(model.RemainingCount,Is.Zero);
        Assert.That(app.SendCommand(new PickLevelItemCommand(Vector2.zero)).Status,Is.EqualTo(PickupStatus.Ignored));
    }
    [Test] public void BeginBlocksPicksOtherToolsAndRepeatedActivation()
    {
        Start(Definition(new[]{1,2},Order(1),Order(9),Order(2)));Stash(1);var p=Begin();
        Assert.That(app.SendCommand(new PickLevelItemCommand(Vector2.zero)).Status,Is.EqualTo(PickupStatus.Ignored));Assert.That(Begin(),Is.Null);
        Assert.That(app.SendCommand<MagnetCollectionPlan>(new BeginMagnetCollectionCommand()),Is.Null);Assert.That(app.SendCommand<BasketSwapPlan>(new BeginBasketSwapCommand()),Is.Null);
        Assert.That(app.SendCommand(new BeginLevelTimeFreezeCommand()),Is.False);Cancel(p);
    }
    [Test] public void ActiveMagnetAndSwapRejectFanEvenWhenStashIsEmpty()
    {
        var d=Definition(new[]{1,2},Order(1),Order(9),Order(2));Start(d);var m=app.SendCommand<MagnetCollectionPlan>(new BeginMagnetCollectionCommand());Assert.That(m,Is.Not.Null);Assert.That(Begin(),Is.Null);
        app.SendCommand(new CancelMagnetCollectionCommand(m));var s=app.SendCommand<BasketSwapPlan>(new BeginBasketSwapCommand());Assert.That(s,Is.Not.Null);Assert.That(Begin(),Is.Null);
    }
    [Test] public void ChangedStashOrSourceRejectsWholeReturnWithoutPartialRestoration()
    {
        Start(Definition(new[]{8,8,8},Order(9)));Stash(0);Stash(1);var p=Begin();Stash(2);
        Assert.That(Complete(p),Is.False);Assert.That(model.RemainingCount,Is.Zero);Cancel(p);
        p=Begin();typeof(LevelModel).GetMethod("RestoreItem",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(model,new object[]{0});
        Assert.That(Complete(p),Is.False);Assert.That(model.HasItem(1),Is.False);Assert.That(model.HasItem(2),Is.False);Assert.That(model.Stash,Is.EqualTo(new[]{0,1,2}));Cancel(p);
    }
    [Test] public void CancelStaleReplayAndRepeatedUsesPreserveEveryInstance()
    {
        var d=Definition(new[]{8,8,8,8,8},Order(9));Start(d);for(var i=0;i<5;i++)Stash(i);var old=Begin();Cancel(old);Assert.That(model.Stash.Count,Is.EqualTo(5));
        var current=Begin();Cancel(old);Assert.That(Active,Is.True);Assert.That(Complete(old),Is.False);Assert.That(Complete(current),Is.True);Assert.That(model.Stash,Is.EqualTo(new[]{0,1}));
        current=Begin();Start(d);Assert.That(Complete(current),Is.False);Assert.That(model.RemainingCount,Is.EqualTo(5));Assert.That(model.Stash,Is.Empty);Assert.That(Active,Is.False);
        Assert.That(Complete(Begin()),Is.True);Assert.That(model.RemainingCount,Is.EqualTo(5));
    }
    [Test] public void FreezeAndCountdownHoldAndInactiveHostDoesNotAccrueTimeOnCancel()
    {
        Start(Definition(new[]{8},Order(9)));clock.Now=2;app.SendCommand(new BeginLevelTimeFreezeCommand());var freeze=model.FreezeSecondsRemaining;
        var p=Begin();clock.Now=100;Tick();Assert.That(model.ElapsedSeconds,Is.EqualTo(2));Assert.That(model.FreezeSecondsRemaining,Is.EqualTo(freeze));
        app.SendCommand(new UpdateLevelClockCommand(false));clock.Now=200;Cancel(p);clock.Now=300;Tick();Assert.That(model.ElapsedSeconds,Is.EqualTo(2));clock.Now=301;Tick();Assert.That(model.FreezeSecondsRemaining,Is.EqualTo(freeze-1).Within(.001));
    }
    [TestCase("SettingsOpen")] [TestCase("Loading")] [TestCase("LevelQuitOpen")] [TestCase("DeveloperPanelOpen")] [TestCase("DeveloperBusy")]
    public void ModalAndDeveloperGatesRejectFan(string field)
    {
        Start(Definition(new[]{8},Order(9)));var gate=(BindableProperty<bool>)typeof(MenuModel).GetField(field).GetValue(app.GetModel<MenuModel>());gate.Value=true;
        Assert.That(Begin(),Is.Null);Assert.That(Active,Is.False);
    }
}
