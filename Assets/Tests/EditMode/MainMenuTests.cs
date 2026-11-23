using System;
using System.Reflection;
using GameFoundation.Save;
using GameFoundation.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace ClutterHunt.Tests
{
    public sealed class MainMenuTests
    {
        private sealed class Clock : IFoundationClock
        {
            public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
            public float RealtimeSinceStartup => 0;
        }
        private static Type RepoType()
        {
            var type = typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt.ProgressRepository");
            Assert.That(type, Is.Not.Null, "Player progression needs a project-owned repository.");
            return type;
        }
        private static object Repo(ISaveStore store) => Activator.CreateInstance(RepoType(), store,
            new JsonUtilitySaveSerializer(), new Clock());
        private static int Load(object repo) => (int)RepoType().GetMethod("Load").Invoke(repo, null);
        private static bool Save(object repo, int level) =>
            (bool)RepoType().GetMethod("Save").Invoke(repo, new object[] { level });
        [Test]
        public void MissingProgressStartsAtZeroCompletedAndRoundTrips()
        {
            var store = new MemorySaveStore();
            var repo = Repo(store);
            Assert.That(Load(repo), Is.Zero);
            Assert.That(Save(repo, 3), Is.True);
            Assert.That(Load(Repo(store)), Is.EqualTo(3));
        }
        [Test]
        public void CorruptPrimaryRecoversPreviousValidProgress()
        {
            var store = new MemorySaveStore();
            var repo = Repo(store);
            Load(repo); Save(repo, 2); Save(repo, 3);
            store.TryReadBackup("clutter-hunt-progress", out var validBackup);
            store.Write("clutter-hunt-progress", "broken");
            // Restore keeps the last valid backup. Write rotated primary, so restore that backup explicitly.
            store.Write("clutter-hunt-progress", validBackup);
            store.Write("clutter-hunt-progress", "broken");
            Assert.That(Load(Repo(store)), Is.EqualTo(2));
            Assert.That(store.TryRead("clutter-hunt-progress", out var restored), Is.True);
            Assert.That(restored, Is.Not.EqualTo("broken"));
            Assert.That(Load(Repo(store)), Is.EqualTo(2));
        }
        [Test]
        public void UnrecoverableSaveIsPreservedWhileSessionCanContinue()
        {
            var store = new MemorySaveStore(); store.Write("clutter-hunt-progress", "broken");
            var repo = Repo(store);
            Assert.That(Load(repo), Is.Zero);
            Assert.That(Save(repo, 1), Is.False);
            store.TryRead("clutter-hunt-progress", out var raw);
            Assert.That(raw, Is.EqualTo("broken"));
        }
        [Test]
        public void FutureSaveVersionCannotBeOverwritten()
        {
            var store = new MemorySaveStore();
            // Same schema fields but future envelope version.
            var serializer = new JsonUtilitySaveSerializer();
            var dataType = typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt.ProgressSaveData");
            Assert.That(dataType, Is.Not.Null);
            var data = Activator.CreateInstance(dataType);
            var oldRepo = Repo(store); Load(oldRepo); Save(oldRepo, 2);
            var generic = typeof(VersionedSaveService<>).MakeGenericType(dataType);
            var service = Activator.CreateInstance(generic, "clutter-hunt-progress", 99, store,
                serializer, new Clock(), null, null);
            generic.GetMethod("Save").Invoke(service, new[] { data });
            store.TryRead("clutter-hunt-progress", out var before);
            var repo = Repo(store); Load(repo);
            Assert.That(Save(repo, 1), Is.False);
            store.TryRead("clutter-hunt-progress", out var after);
            Assert.That(after, Is.EqualTo(before));
        }
        [Test]
        public void MainMenuPrefabAndStartupSceneAreAuthored()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/MainMenuPage.prefab");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(prefab.transform.Find("Content/Layers/Pages/SafeArea/Navigation"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/UI/StartupPage.prefab"), Is.Not.Null);
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo("Assets/Scenes/Startup.unity"));
            Assert.That(EditorBuildSettings.scenes[1].path, Is.EqualTo("Assets/Scenes/MainMenu.unity"));
            Assert.That(EditorBuildSettings.scenes[1].enabled, Is.True);
            Assert.That(EditorBuildSettings.scenes[0].enabled, Is.True);
        }
    }
}
