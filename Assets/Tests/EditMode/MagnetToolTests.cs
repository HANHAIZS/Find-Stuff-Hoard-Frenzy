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

public sealed class MagnetToolTests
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
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.BeginMagnetCollectionCommand");
        Assert.That(type,Is.Not.Null,"Missing magnet begin command.");
        var plan=typeof(LevelModel).Assembly.GetType("ClutterHunt.MagnetCollectionPlan");
        Assert.That(plan,Is.Not.Null,"Missing immutable magnet plan.");
        var send=typeof(IArchitecture).GetMethods().Single(m=>m.Name=="SendCommand"&&m.IsGenericMethodDefinition&&m.GetParameters()[0].ParameterType.IsGenericType);
        return send.MakeGenericMethod(plan).Invoke(app,new[]{Activator.CreateInstance(type)});
    }
    private bool Complete(object plan)
    {
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.CompleteMagnetCollectionCommand");Assert.That(type,Is.Not.Null);
        return app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type,new[]{plan}));
    }
    private void Cancel(object plan)
    {
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.CancelMagnetCollectionCommand");Assert.That(type,Is.Not.Null);
        app.SendCommand((ICommand)Activator.CreateInstance(type,new[]{plan}));
    }
    private static T Value<T>(object target,string name)
    {var p=target.GetType().GetProperty(name);Assert.That(p,Is.Not.Null,name);return (T)p.GetValue(target);}
    private bool Active=>Value<bool>(model,"MagnetActive");
    private void Tick()=>app.SendCommand(new UpdateLevelClockCommand(true));
    private void Stash(int item)
    {
        typeof(LevelModel).GetMethod("RemoveItem",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(model,new object[]{item});
        ((List<int>)typeof(LevelModel).GetProperty("MutableStash",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(model)).Add(item);
    }
    [Test] public void BeginReservesRealMissingItemsWithoutCreditAndBlocksPicks()
    {
        var d=Definition(new[]{1,1,2},Order(1,2),Order(9));Start(d);
        app.SendCommand(new PickLevelItemCommand(Vector2.zero));
        var plan=Begin();Assert.That(plan,Is.Not.Null);Assert.That(Value<int>(plan,"InitialCollected"),Is.EqualTo(1));
        Assert.That(Value<IReadOnlyList<int>>(plan,"Items"),Is.EqualTo(new[]{1}));Assert.That(Active,Is.True);
        Assert.That(model.RemainingCount,Is.EqualTo(2));Assert.That(model.CollectedAt(0),Is.EqualTo(1));
        Assert.That(app.SendCommand(new PickLevelItemCommand(new Vector2(120,0))).Status,Is.EqualTo(PickupStatus.Ignored));
        Assert.That(Begin(),Is.Null);
    }
    [Test] public void SelectionUsesStashBeforeCoveredAndOffscreenBoardInstances()
    {
        var d=Definition(new[]{1,1,1,8},Order(1,3),Order(9));
        d.placements[1].position=Vector2.zero;d.placements[3].position=Vector2.zero;d.placements[2].position=new Vector2(100000,100000);Start(d);Stash(0);
        var plan=Begin();Assert.That(Value<IReadOnlyList<int>>(plan,"Items"),Is.EqualTo(new[]{0,1,2}));
        Assert.That(Value<IReadOnlyList<bool>>(plan,"FromStash"),Is.EqualTo(new[]{true,false,false}));
        Assert.That(Complete(plan),Is.True);Assert.That(model.Stash,Is.Empty);Assert.That(model.RemainingCount,Is.EqualTo(1));
        Assert.That(model.HasItem(0),Is.False);Assert.That(model.HasItem(1),Is.False);Assert.That(model.HasItem(2),Is.False);
    }
    [Test] public void DuplicateCategoriesRemainDistinctUniformCandidates()
    {
        var d=Definition(new[]{1,1,1},Order(1,1),Order(1,3));Start(d);var hits=new int[2];
        for(var i=0;i<400;i++)
        {
            var plan=Begin();var slot=Value<int>(plan,"Slot");hits[slot]++;
            Assert.That(Value<LevelOrder>(plan,"Order"),Is.SameAs(d.orders[slot]));
            Assert.That(Value<IReadOnlyList<int>>(plan,"Items").Count,Is.EqualTo(slot==0?1:3));Cancel(plan);
        }
        Assert.That(hits[0],Is.InRange(140,260));Assert.That(hits[1],Is.InRange(140,260));
    }
    [Test] public void NoEligibleOrderDoesNotReserveOrInventItems()
    {Start(Definition(new[]{1},Order(1,2),Order(9)));Assert.That(Begin(),Is.Null);Assert.That(Active,Is.False);Assert.That(model.RemainingCount,Is.EqualTo(1));}
    [Test] public void CancellationAndStaleCommandsCannotMutateLaterReservationOrReplay()
    {
        var d=Definition(new[]{1,1},Order(1),Order(9));Start(d);var old=Begin();Cancel(old);
        Assert.That(Active,Is.False);Assert.That(model.RemainingCount,Is.EqualTo(2));Assert.That(model.CollectedAt(0),Is.Zero);
        var current=Begin();Cancel(old);Cancel(null);Assert.That(Active,Is.True);Assert.That(Complete(old),Is.False);
        Start(d);Assert.That(Active,Is.False);Assert.That(Complete(current),Is.False);Assert.That(model.RemainingCount,Is.EqualTo(2));
    }
    [Test] public void CompletionValidatesAllSourcesBeforeAnyMutation()
    {
        Start(Definition(new[]{1,1},Order(1,2),Order(9)));var plan=Begin();Stash(1);
        Assert.That(Complete(plan),Is.False);Assert.That(model.HasItem(0),Is.True);Assert.That(model.CollectedAt(0),Is.Zero);Cancel(plan);
    }
    [Test] public void ChangedOrderIdentityOrTargetCannotReceiveReservedCredit()
    {
        var d=Definition(new[]{1,1},Order(1,2),Order(9));Start(d);var order=d.orders[0];var plan=Begin();
        d.orders[0]=Order(1,2);Assert.That(Complete(plan),Is.False);
        d.orders[0]=order;order.target=3;Assert.That(Complete(plan),Is.False);
        Assert.That(model.RemainingCount,Is.EqualTo(2));Assert.That(model.CollectedAt(0),Is.Zero);
        order.target=2;Assert.That(Complete(plan),Is.True);
    }
    [Test] public void CompletionRunsExistingChainedStashRefillExactlyOnce()
    {
        Start(Definition(new[]{1,2,2,8},Order(1),Order(9),Order(2),Order(2)));Stash(1);Stash(2);
        var transfers=0;var subscription=app.RegisterEvent<StashToOrderEvent>(_=>transfers++);
        try
        {
            var plan=Begin();Assert.That(Complete(plan),Is.True);Assert.That(Complete(plan),Is.False);
            Assert.That(transfers,Is.EqualTo(2));Assert.That(model.Stash,Is.Empty);Assert.That(model.OrderAt(0),Is.Null);
            Assert.That(model.RemainingCount,Is.EqualTo(1));Assert.That(model.HasItem(3),Is.True);
        }
        finally {subscription.UnRegister();}
    }
    [Test] public void StashOnlyCompletionDoesNotRemoveBoardItemsTwice()
    {
        Start(Definition(new[]{1,2},Order(1),Order(9)));Stash(0);var plan=Begin();
        Assert.That(Complete(plan),Is.True);Assert.That(model.RemainingCount,Is.EqualTo(1));Assert.That(model.HasItem(1),Is.True);Assert.That(model.Stash,Is.Empty);
    }
    [Test] public void FinalCompletionWinsOnceAndPreservesVictoryClock()
    {
        Start(Definition(new[]{1,1},Order(1,2)));clock.Now=10;var plan=Begin();clock.Now=1000;
        Assert.That(Complete(plan),Is.True);Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(model.RemainingCount,Is.Zero);
        Assert.That(model.ElapsedSeconds,Is.EqualTo(10));Assert.That(model.VictoryStars,Is.EqualTo(3));Assert.That(Active,Is.False);Assert.That(Complete(plan),Is.False);
    }
    [Test] public void ClockAndExistingFreezeHoldPauseAcrossUnsampledMagnetAndResume()
    {
        Start(Definition(new[]{1},Order(1),Order(9)));clock.Now=2;Assert.That(app.SendCommand(new BeginLevelTimeFreezeCommand()),Is.True);
        var freeze=model.FreezeSecondsRemaining;var plan=Begin();clock.Now=100;Tick();
        Assert.That(model.ElapsedSeconds,Is.EqualTo(2));Assert.That(model.FreezeSecondsRemaining,Is.EqualTo(freeze));
        clock.Now=200;Cancel(plan);Tick();clock.Now=201;Tick();
        Assert.That(model.ElapsedSeconds,Is.EqualTo(2));Assert.That(model.FreezeSecondsRemaining,Is.EqualTo(freeze-1).Within(.001));
    }
    [Test] public void CancellationKeepsHostClockInactiveUntilHostResumes()
    {
        Start(Definition(new[]{1},Order(1),Order(9)));clock.Now=2;var plan=Begin();
        clock.Now=10;app.SendCommand(new UpdateLevelClockCommand(false));clock.Now=20;Cancel(plan);
        clock.Now=100;Tick();Assert.That(model.ElapsedSeconds,Is.EqualTo(2));
        clock.Now=101;Tick();Assert.That(model.ElapsedSeconds,Is.EqualTo(3));
    }
    [TestCase("SettingsOpen")] [TestCase("Loading")] [TestCase("LevelQuitOpen")] [TestCase("DeveloperPanelOpen")] [TestCase("DeveloperBusy")]
    public void ModalAndDeveloperGatesRejectBegin(string field)
    {
        Start(Definition(new[]{1},Order(1)));var gate=(BindableProperty<bool>)typeof(MenuModel).GetField(field).GetValue(app.GetModel<MenuModel>());
        gate.Value=true;Assert.That(Begin(),Is.Null);Assert.That(Active,Is.False);Assert.That(model.RemainingCount,Is.EqualTo(1));
    }
}
