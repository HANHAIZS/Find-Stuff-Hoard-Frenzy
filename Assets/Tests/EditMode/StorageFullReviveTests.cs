using System;
using System.Linq;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;

public sealed class StorageFullReviveTests
{
    private object previous;
    private Action<ClutterHuntApp> patch;
    private MemorySaveStore store;
    private IArchitecture app;
    private LevelModel model;
    private WalletModel wallet;
    private readonly Clock clock = new Clock();
    private static FieldInfo AppField => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
    private sealed class Clock : IFoundationClock
    {
        public DateTimeOffset UtcNow => new DateTimeOffset(2026, 11, 21, 0, 0, 0, TimeSpan.Zero);
        public float RealtimeSinceStartup => 0;
    }
    [SetUp] public void SetUp()
    {
        previous = AppField.GetValue(null); patch = ClutterHuntApp.OnRegisterPatch;
        store = new MemorySaveStore();
        AppField.SetValue(null, null);
        ClutterHuntApp.OnRegisterPatch = a => { a.RegisterUtility<ISaveStore>(store); a.RegisterUtility<IFoundationClock>(clock); };
    }
    [TearDown] public void TearDown() { AppField.SetValue(null, previous); ClutterHuntApp.OnRegisterPatch = patch; }
    private void Start(int coins = 1600, bool fill = true)
    {
        var repo = new WalletRepository(store, new JsonUtilitySaveSerializer(), clock);
        repo.Load(); Assert.That(repo.Save(new WalletSaveData { coins = coins, energy = 4, nextEnergyAtTicks = clock.UtcNow.AddMinutes(10).UtcDateTime.Ticks }), Is.True);
        app = ClutterHuntApp.Interface;
        var outline = new[] { new Vector2(-10, -10), new Vector2(10, -10), new Vector2(10, 10), new Vector2(-10, 10) };
        var definition = new LevelDefinition {
            shapes = new[] { new LevelShape { category = 1, outline = outline }, new LevelShape { category = 2, outline = outline }, new LevelShape { category = 4, outline = outline } },
            orders = new[] { new LevelOrder { category = 1, target = 10 }, new LevelOrder { category = 2, target = 10 }, new LevelOrder { category = 3, target = 10 } },
            placements = Enumerable.Range(0, 9).Select(i => new LevelPlacement { shape = Math.Min(i, 2), position = new Vector2(i * 60, 0), scale = Vector2.one }).ToArray()
        };
        app.SendCommand(new StartLevelCommand(definition, 1));
        model = app.GetModel<LevelModel>(); wallet = app.GetModel<WalletModel>();
        Assert.That(app.SendCommand(new PickLevelItemCommand(Vector2.zero)).Status, Is.EqualTo(PickupStatus.Order));
        if (fill) for (var i = 2; i < 9; i++) Assert.That(app.SendCommand(new PickLevelItemCommand(new Vector2(i * 60, 0))).Status, Is.EqualTo(PickupStatus.Stash));
    }
    private bool Revive()
    {
        var type = typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt.ReviveFromStorageFullCommand");
        Assert.That(type, Is.Not.Null, "The paid storage-full revive command has not been implemented.");
        return app.SendCommand<bool>((ICommand<bool>)Activator.CreateInstance(type));
    }
    [Test] public void PaysOnceRestoresFirstThreeAndPreservesTheRoundAndPersistentWallet()
    {
        Start(); var definition = model.Definition;
        Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed));
        Assert.That(Revive(), Is.True);
        Assert.That(wallet.Coins.Value, Is.EqualTo(700)); Assert.That(wallet.Energy.Value, Is.EqualTo(4));
        Assert.That(model.Status, Is.EqualTo(LevelStatus.Playing)); Assert.That(model.Definition, Is.SameAs(definition));
        Assert.That(model.Stash, Is.EqualTo(new[] { 5, 6, 7, 8 })); Assert.That(model.RemainingCount, Is.EqualTo(4));
        Assert.That(model.CollectedAt(0), Is.EqualTo(1)); Assert.That(model.OrderAt(0), Is.SameAs(definition.orders[0]));
        for (var i = 2; i < 5; i++) { Assert.That(model.HasItem(i), Is.True); Assert.That(definition.placements[i].position, Is.EqualTo(new Vector2(i * 60, 0))); }
        Assert.That(model.HasItem(0), Is.False); for (var i = 5; i < 9; i++) Assert.That(model.HasItem(i), Is.False);
        Assert.That(Revive(), Is.False); Assert.That(wallet.Coins.Value, Is.EqualTo(700));
        var saved = new WalletRepository(store, new JsonUtilitySaveSerializer(), clock).Load();
        Assert.That(saved.coins, Is.EqualTo(700)); Assert.That(saved.energy, Is.EqualTo(4));
        Assert.That(app.SendCommand(new PickLevelItemCommand(new Vector2(120, 0))).Status, Is.EqualTo(PickupStatus.Stash));
        Assert.That(model.Stash, Is.EqualTo(new[] { 5, 6, 7, 8, 2 }));
    }
    [TestCase(899, false, 899)] [TestCase(900, true, 0)]
    public void EnforcesTheExact900CoinBoundary(int coins, bool success, int balance)
    {
        Start(coins); Assert.That(Revive(), Is.EqualTo(success)); Assert.That(wallet.Coins.Value, Is.EqualTo(balance));
        if (!success) { Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed)); Assert.That(model.Stash, Is.EqualTo(new[] { 2, 3, 4, 5, 6, 7, 8 })); Assert.That(model.RemainingCount, Is.EqualTo(1)); }
    }
    [TestCase(LevelStatus.Playing)] [TestCase(LevelStatus.Won)] [TestCase(LevelStatus.Failed)]
    public void RejectsAnyNonFullRoundWithoutSpending(LevelStatus status)
    {
        Start(fill: false); typeof(LevelModel).GetProperty("Status").SetValue(model, status);
        Assert.That(Revive(), Is.False); Assert.That(wallet.Coins.Value, Is.EqualTo(1600)); Assert.That(model.RemainingCount, Is.EqualTo(8));
    }
    [Test] public void LoadingRejectsReviveWithoutChangingTheFailedRound()
    {
        Start(); app.GetModel<MenuModel>().Loading.Value = true;
        Assert.That(Revive(), Is.False); Assert.That(wallet.Coins.Value, Is.EqualTo(1600)); Assert.That(model.Stash.Count, Is.EqualTo(7)); Assert.That(model.Status, Is.EqualTo(LevelStatus.Failed));
    }
    [Test] public void CoinObserversCannotReenterAndSpendOrReturnAnotherThree()
    {
        Start(3000); bool? nested = null;
        var subscription = wallet.Coins.Register(_ => nested = Revive());
        try { Assert.That(Revive(), Is.True); } finally { subscription.UnRegister(); }
        Assert.That(nested, Is.False); Assert.That(wallet.Coins.Value, Is.EqualTo(2100)); Assert.That(model.Stash, Is.EqualTo(new[] { 5, 6, 7, 8 }));
    }
}
