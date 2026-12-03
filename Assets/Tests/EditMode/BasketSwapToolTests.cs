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

public sealed class BasketSwapToolTests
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
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.BeginBasketSwapCommand");
        Assert.That(type,Is.Not.Null,"Missing basket swap begin command.");
        var plan=typeof(LevelModel).Assembly.GetType("ClutterHunt.BasketSwapPlan");
        Assert.That(plan,Is.Not.Null,"Missing immutable basket swap plan.");
        var send=typeof(IArchitecture).GetMethods().Single(m=>m.Name=="SendCommand"&&m.IsGenericMethodDefinition&&m.GetParameters()[0].ParameterType.IsGenericType);
        return send.MakeGenericMethod(plan).Invoke(app,new[]{Activator.CreateInstance(type)});
    }
    private bool Complete(object plan)
    {
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.CompleteBasketSwapCommand");Assert.That(type,Is.Not.Null);
        return app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type,new[]{plan}));
    }
    private void Cancel(object plan)
    {
        var type=typeof(LevelModel).Assembly.GetType("ClutterHunt.CancelBasketSwapCommand");Assert.That(type,Is.Not.Null);
        app.SendCommand((ICommand)Activator.CreateInstance(type,new[]{plan}));
    }
    private static T Value<T>(object target,string name)
    {var p=target.GetType().GetProperty(name);Assert.That(p,Is.Not.Null,name);return (T)p.GetValue(target);}
    private bool Active=>Value<bool>(model,"SwapActive");
    private void Tick()=>app.SendCommand(new UpdateLevelClockCommand(true));
    private void Stash(int item)
    {
        typeof(LevelModel).GetMethod("RemoveItem",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(model,new object[]{item});
        ((List<int>)typeof(LevelModel).GetProperty("MutableStash",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(model)).Add(item);
    }
    private object ForSlot(int slot)
    {
        for(var i=0;i<100;i++) { var p=Begin();if(p==null)return null;if(Value<int>(p,"Slot")==slot)return p;Cancel(p); }
        Assert.Fail("Eligible slot was never selected");return null;
    }
    [Test] public void BeginReservesDifferentPendingOrderWithoutChangingItemsOrProgress()
    {
        var d=Definition(new[]{1,1,2,9},Order(1,2),Order(9),Order(2));Start(d);
        app.SendCommand(new PickLevelItemCommand(Vector2.zero));var p=ForSlot(0);
        Assert.That(p,Is.Not.Null);Assert.That(Value<LevelOrder>(p,"Previous"),Is.SameAs(d.orders[0]));
        Assert.That(Value<LevelOrder>(p,"Replacement"),Is.SameAs(d.orders[2]));Assert.That(Value<int>(p,"PreviousCollected"),Is.EqualTo(1));
        Assert.That(model.OrderAt(0),Is.SameAs(d.orders[0]));Assert.That(model.CollectedAt(0),Is.EqualTo(1));
        Assert.That(model.RemainingCount,Is.EqualTo(3));Assert.That(Active,Is.True);Assert.That(Begin(),Is.Null);
        Assert.That(app.SendCommand(new PickLevelItemCommand(new Vector2(60,0))).Status,Is.EqualTo(PickupStatus.Ignored));
        Assert.That(app.SendCommand<MagnetCollectionPlan>(new BeginMagnetCollectionCommand()),Is.Null);
    }
    [Test] public void PartialBoxReturnsWithProgressAndWholeLevelStillWinsWithoutRecreatingItems()
    {
        var d=Definition(new[]{1,1,2,9},Order(1,2),Order(9),Order(2));Start(d);
        app.SendCommand(new PickLevelItemCommand(Vector2.zero));var p=ForSlot(0);
        Assert.That(Complete(p),Is.True);Assert.That(Complete(p),Is.False);Assert.That(Active,Is.False);
        Assert.That(model.OrderAt(0),Is.SameAs(d.orders[2]));Assert.That(model.CollectedAt(0),Is.Zero);Assert.That(model.RemainingCount,Is.EqualTo(3));
        app.SendCommand(new PickLevelItemCommand(new Vector2(120,0)));
        Assert.That(model.OrderAt(0),Is.SameAs(d.orders[0]));Assert.That(model.CollectedAt(0),Is.EqualTo(1));Assert.That(model.HasItem(0),Is.False);
        app.SendCommand(new PickLevelItemCommand(new Vector2(60,0)));app.SendCommand(new PickLevelItemCommand(new Vector2(180,0)));
        Assert.That(model.Status,Is.EqualTo(LevelStatus.Won));Assert.That(model.RemainingCount,Is.Zero);Assert.That(model.Stash,Is.Empty);
    }
    [Test] public void SwappingBackAlsoRestoresBothPartialCounts()
    {
        var d=Definition(new[]{1,1,2,2},Order(1,2),Order(9),Order(2,2));Start(d);
        app.SendCommand(new PickLevelItemCommand(Vector2.zero));Assert.That(Complete(ForSlot(0)),Is.True);
        app.SendCommand(new PickLevelItemCommand(new Vector2(120,0)));Assert.That(model.CollectedAt(0),Is.EqualTo(1));
        Assert.That(Complete(ForSlot(0)),Is.True);Assert.That(model.OrderAt(0),Is.SameAs(d.orders[0]));Assert.That(model.CollectedAt(0),Is.EqualTo(1));
        Assert.That(Complete(ForSlot(0)),Is.True);Assert.That(model.OrderAt(0),Is.SameAs(d.orders[2]));Assert.That(model.CollectedAt(0),Is.EqualTo(1));
        Assert.That(model.RemainingCount,Is.EqualTo(2));
    }
    [Test] public void PendingDuplicateCategoryOrdersRemainDistinctCandidates()
    {
        var d=Definition(new[]{1,2,2,2},Order(1),Order(9),Order(2),Order(2,2));Start(d);var hits=new int[2];
        for(var i=0;i<250;i++) {var p=ForSlot(0);var next=Value<LevelOrder>(p,"Replacement");hits[ReferenceEquals(next,d.orders[2])?0:1]++;Cancel(p);}
        Assert.That(hits[0],Is.InRange(80,170));Assert.That(hits[1],Is.InRange(80,170));
    }
    [Test] public void ActiveSlotSelectionIsUniformInsteadOfWeightedByPendingCount()
    {
        Start(Definition(new[]{1,2,3},Order(1),Order(2),Order(1),Order(3)));var hits=new int[2];
        for(var i=0;i<400;i++){var p=Begin();hits[Value<int>(p,"Slot")]++;Cancel(p);}
        Assert.That(hits[0],Is.InRange(140,260));Assert.That(hits[1],Is.InRange(140,260));
    }
    [Test] public void NoPendingDifferentCategoryLeavesEverythingUntouched()
    {
        Start(Definition(new[]{1,1,1},Order(1),Order(1),Order(1)));Assert.That(Begin(),Is.Null);Assert.That(Active,Is.False);
        Start(Definition(new[]{1,2},Order(1),Order(2)));Assert.That(Begin(),Is.Null);Assert.That(model.RemainingCount,Is.EqualTo(2));
    }
    [Test] public void StashFillsReplacementAndPreservesDisplacedOrderForLater()
    {
        var d=Definition(new[]{1,2,2},Order(1),Order(9),Order(2,2));Start(d);Stash(1);Stash(2);
        var events=new List<StashToOrderEvent>();var sub=app.RegisterEvent<StashToOrderEvent>(e=>events.Add(e));
        try {Assert.That(Complete(ForSlot(0)),Is.True);Assert.That(events.Count,Is.EqualTo(2));Assert.That(model.Stash,Is.Empty);
            Assert.That(model.OrderAt(0),Is.SameAs(d.orders[0]));Assert.That(model.CollectedAt(0),Is.Zero);Assert.That(model.HasItem(0),Is.True);}
        finally{sub.UnRegister();}
    }
    [Test] public void CancellationReplayAndStalePlanCannotChangeNewRound()
    {
        var d=Definition(new[]{1,2},Order(1),Order(9),Order(2));Start(d);var old=Begin();Cancel(old);var current=Begin();Cancel(old);
        Assert.That(Active,Is.True);Assert.That(Complete(old),Is.False);Start(d);Assert.That(Complete(current),Is.False);Assert.That(Active,Is.False);
        Assert.That(model.OrderAt(0),Is.SameAs(d.orders[0]));Assert.That(model.CollectedAt(0),Is.Zero);Assert.That(model.RemainingCount,Is.EqualTo(2));
    }
    [Test] public void ChangedPendingOrderReferenceOrTargetRejectsWholeSwap()
    {
        var d=Definition(new[]{1,2},Order(1),Order(9),Order(2));Start(d);var p=ForSlot(0);var original=d.orders[2];
        d.orders[2]=Order(2);Assert.That(Complete(p),Is.False);d.orders[2]=original;original.target=2;Assert.That(Complete(p),Is.False);
        Assert.That(model.OrderAt(0),Is.SameAs(d.orders[0]));Assert.That(model.RemainingCount,Is.EqualTo(2));Cancel(p);
    }
    [Test] public void ClockFreezeAndInactiveHostHoldAcrossUnobservedSwap()
    {
        Start(Definition(new[]{1,2},Order(1),Order(9),Order(2)));clock.Now=2;app.SendCommand(new BeginLevelTimeFreezeCommand());var freeze=model.FreezeSecondsRemaining;
        var p=Begin();clock.Now=100;Tick();Assert.That(model.ElapsedSeconds,Is.EqualTo(2));Assert.That(model.FreezeSecondsRemaining,Is.EqualTo(freeze));
        app.SendCommand(new UpdateLevelClockCommand(false));clock.Now=200;Cancel(p);clock.Now=300;Tick();Assert.That(model.ElapsedSeconds,Is.EqualTo(2));
        clock.Now=301;Tick();Assert.That(model.FreezeSecondsRemaining,Is.EqualTo(freeze-1).Within(.001));
    }
    [Test] public void MagnetReservationBlocksSwap()
    {Start(Definition(new[]{1,2},Order(1),Order(9),Order(2)));var p=app.SendCommand<MagnetCollectionPlan>(new BeginMagnetCollectionCommand());Assert.That(p,Is.Not.Null);Assert.That(Begin(),Is.Null);}
    [TestCase("SettingsOpen")] [TestCase("Loading")] [TestCase("LevelQuitOpen")] [TestCase("DeveloperPanelOpen")] [TestCase("DeveloperBusy")]
    public void ModalAndDeveloperGatesRejectSwap(string field)
    {
        Start(Definition(new[]{1,2},Order(1),Order(9),Order(2)));var gate=(BindableProperty<bool>)typeof(MenuModel).GetField(field).GetValue(app.GetModel<MenuModel>());
        gate.Value=true;Assert.That(Begin(),Is.Null);Assert.That(Active,Is.False);
    }
}
