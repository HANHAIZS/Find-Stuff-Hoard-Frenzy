using System;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
namespace ClutterHunt.Tests
{
    public sealed class MenuCommandTests
    {
        private object previous;
        private Action<ClutterHuntApp> previousPatch;
        private MemorySaveStore store;
        private static FieldInfo ArchitectureField => typeof(Architecture<ClutterHuntApp>)
            .GetField("mArchitecture", BindingFlags.Static | BindingFlags.NonPublic);
        [SetUp] public void SetUp()
        {
            previous = ArchitectureField.GetValue(null);
            previousPatch = ClutterHuntApp.OnRegisterPatch;
            ArchitectureField.SetValue(null, null);
            store = new MemorySaveStore();
            ClutterHuntApp.OnRegisterPatch = app => app.RegisterUtility<ISaveStore>(store);
        }
        [TearDown] public void TearDown()
        {
            ArchitectureField.SetValue(null, previous);
            ClutterHuntApp.OnRegisterPatch = previousPatch;
        }
        [Test] public void NewProgressRecommendsFirstInstalledLevel()
        {
            var p = ClutterHuntApp.Interface.GetModel<ProgressModel>();
            Assert.That(p.CompletedThrough.Value, Is.Zero);
            Assert.That(p.PlayableLevel, Is.EqualTo(1));
            Assert.That(LevelCatalog.SceneName(LevelCatalog.Count+1), Is.Null);
        }
        [Test] public void VictoryAdvancesOnceAndReplayCannotRegressProgress()
        {
            var app = ClutterHuntApp.Interface;
            var p = app.GetModel<ProgressModel>();
            var definition = MiniLevel();
            app.SendCommand(new StartLevelCommand(definition, 1));
            app.SendCommand<Pickup>(new PickLevelItemCommand(Vector2.zero));
            Assert.That(app.GetModel<LevelModel>().Status, Is.EqualTo(LevelStatus.Won));
            Assert.That(p.CompletedThrough.Value, Is.EqualTo(1));
            Assert.That(p.PlayableLevel, Is.EqualTo(2));
            app.SendCommand(new StartLevelCommand(definition, 1));
            Assert.That(p.PlayableLevel, Is.EqualTo(2));
            app.SendCommand<Pickup>(new PickLevelItemCommand(Vector2.zero));
            Assert.That(p.PlayableLevel, Is.EqualTo(2));
            var repo = new ProgressRepository(store, new JsonUtilitySaveSerializer(),
                app.GetUtility<GameFoundation.Core.IFoundationClock>());
            Assert.That(repo.Load(), Is.EqualTo(1));
        }
        [Test] public void LastInstalledLevelDoesNotExposeMissingEleventhLevel()
        {
            var app=ClutterHuntApp.Interface;
            app.SendCommand(new StartLevelCommand(MiniLevel(), LevelCatalog.Count));
            app.SendCommand<Pickup>(new PickLevelItemCommand(Vector2.zero));
            Assert.That(app.GetModel<ProgressModel>().PlayableLevel, Is.EqualTo(LevelCatalog.Count));
        }
        [Test] public void InvalidOrLockedSceneKeepsSelectionAndInputAvailable()
        {
            var app=ClutterHuntApp.Interface;
            app.SendCommand(new SelectMenuTabCommand(MenuTab.Team));
            Assert.That(app.SendCommand<bool>(new OpenGameSceneCommand(7)), Is.False);
            var m=app.GetModel<MenuModel>();
            Assert.That(m.Selected.Value, Is.EqualTo(MenuTab.Team));
            Assert.That(m.Loading.Value, Is.False);
            Assert.That(m.Notice.Value, Is.Not.Empty);
            app.SendCommand(new SelectMenuTabCommand((MenuTab)99));
            Assert.That(m.Selected.Value, Is.EqualTo(MenuTab.Team));
        }
        [TestCase("Level02")]
        [TestCase("Assets/Scenes/Level02.unity")]
        public void CatalogRecognizesExistingSceneReferences(string scene)
        {
            Assert.That(LevelCatalog.Number(scene), Is.EqualTo(2));
        }
        private static LevelDefinition MiniLevel()
        {
            return new LevelDefinition {
                title="Test", shapes=new[]{new LevelShape {category=1,outline=new[]{new Vector2(-20,-20),new Vector2(20,-20),new Vector2(20,20),new Vector2(-20,20)}}},
                placements=new[]{new LevelPlacement {shape=0,position=Vector2.zero,scale=Vector2.one}},
                orders=new[]{new LevelOrder {category=1,label="A",target=1}}
            };
        }
    }
}
