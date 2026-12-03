using System.IO;
using GameFoundation.Save;
using GameFoundation.Core;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
namespace ClutterHunt.Tests
{
    public sealed class HobbyRoomFourthLevelTests
    {
        private sealed class Clock : IFoundationClock { public System.DateTimeOffset UtcNow=>System.DateTimeOffset.UtcNow; public float RealtimeSinceStartup=>0; }
        [Test] public void ProgressMigrationShiftsCompletedLegacyLevelsOnceAndKeepsOtherSlots()
        {
            foreach(var completed in new[]{0,3,4,10})
            {
                var store=new MemorySaveStore();var serializer=new JsonUtilitySaveSerializer();var clock=new Clock();
                store.Write("clutter-hunt-wallet","wallet-sentinel");store.Write("clutter-hunt-settings","settings-sentinel");
                new VersionedSaveService<ProgressSaveData>("clutter-hunt-progress",3,store,serializer,clock,null).Save(new ProgressSaveData{completedThrough=completed});
                var expected=completed>=4?completed+1:completed;Assert.That(new ProgressRepository(store,serializer,clock).Load(),Is.EqualTo(expected));
                Assert.That(new ProgressRepository(store,serializer,clock).Load(),Is.EqualTo(expected));
                store.TryRead("clutter-hunt-wallet",out var wallet);Assert.That(wallet,Is.EqualTo("wallet-sentinel"));store.TryRead("clutter-hunt-settings",out var settings);Assert.That(settings,Is.EqualTo("settings-sentinel"));
            }
        }
        [Test] public void CatalogInsertsFourthAndPreservesLegacyIdentity()
        {
            Assert.That(LevelCatalog.Count,Is.EqualTo(11));
            Assert.That(LevelCatalog.LegacyNumber(4),Is.EqualTo(0));
            Assert.That(LevelCatalog.LegacyNumber(5),Is.EqualTo(1));
            Assert.That(LevelCatalog.LegacyNumber(11),Is.EqualTo(7));
            var catalog=Resources.Load<LevelPresentationCatalog>(LevelPresentationCatalog.ResourceKey);catalog.Validate();
            Assert.That(catalog.KeyFor(4),Is.EqualTo("Levels/Presentations/NewLevel04"));
            for(var n=5;n<=11;n++) Assert.That(catalog.KeyFor(n),Is.EqualTo("Levels/Presentations/Level"+(n-4).ToString("00")));
        }
        [Test] public void FourthLevelHasEncryptedIndependentItemsAndFiveMinuteBudget()
        {
            var p=Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel04");Assert.That(p,Is.Not.Null);
            var d=p.Validate(4);Assert.That(d.placements.Length,Is.EqualTo(100));Assert.That(d.orders.Length,Is.EqualTo(30));
            Assert.That(d.timeLimitSeconds,Is.EqualTo(300));Assert.That(d.fitArtwork,Is.True);Assert.That(p.nextLevel,Is.EqualTo(5));
            Assert.That(d.orders.All(o=>o.label!="Items"&&!o.label.Any(c=>c>='\u3400'&&c<='\u9fff')),Is.True);
            Assert.That(p.encryptedLevel.bytes.Take(4),Is.EqualTo(new byte[]{67,72,76,1}));
            var damaged=(byte[])p.encryptedLevel.bytes.Clone();damaged[25]^=1;Assert.Throws<InvalidDataException>(()=>EncryptedLevelReader.Read(damaged));
        }
    }
}
