using System;
using ClutterHunt;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
public sealed class Release101ResetTests
{
    private sealed class Clock:IFoundationClock {public DateTimeOffset UtcNow=>DateTimeOffset.UtcNow;public float RealtimeSinceStartup=>0;}
    [Test]public void PreviousProgressResetsOnceAndThenResumes()
    {
        var store=new MemorySaveStore();var serializer=new JsonUtilitySaveSerializer();var clock=new Clock();
        new VersionedSaveService<ProgressSaveData>("clutter-hunt-progress",2,store,serializer,clock,null).Save(new ProgressSaveData{completedThrough=8});
        var repo=new ProgressRepository(store,serializer,clock);Assert.That(repo.Load(),Is.Zero);Assert.That(repo.Save(2),Is.True);
        Assert.That(new ProgressRepository(store,serializer,clock).Load(),Is.EqualTo(2));
    }
    [Test]public void PreviousWalletResetsOnceRetainsPaidTransactionIdsAndSettings()
    {
        var store=new MemorySaveStore();var serializer=new JsonUtilitySaveSerializer();var clock=new Clock();
        store.Write("clutter-hunt-settings","settings-sentinel");
        new VersionedSaveService<WalletSaveData>("clutter-hunt-wallet",1,store,serializer,clock,null).Save(new WalletSaveData{coins=9999,energy=1,nextEnergyAtTicks=123,purchaseTransactions=new[]{"paid-before-release"}});
        var repo=new WalletRepository(store,serializer,clock);var data=repo.Load();
        Assert.That(data.coins,Is.EqualTo(1600));Assert.That(data.energy,Is.EqualTo(5));Assert.That(data.nextEnergyAtTicks,Is.Zero);
        Assert.That(data.purchaseTransactions,Is.EqualTo(new[]{"paid-before-release"}));data.coins=1700;Assert.That(repo.Save(data),Is.True);
        Assert.That(new WalletRepository(store,serializer,clock).Load().coins,Is.EqualTo(1700));store.TryRead("clutter-hunt-settings",out var settings);Assert.That(settings,Is.EqualTo("settings-sentinel"));
    }
}
