using System;
using GameFoundation.Core;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using System.Reflection;
using System.IO;
using System.Linq;
using UnityEngine;
namespace ClutterHunt.Tests
{
    public sealed class NewThreeLevelTests
    {
        private sealed class Clock : IFoundationClock
        {
            public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
            public float RealtimeSinceStartup => 0;
        }
        private object previous; private Action<ClutterHuntApp> patch;
        private static FieldInfo App => typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
        [SetUp] public void Setup()
        { previous=App.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;App.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore()); }
        [TearDown] public void Cleanup(){App.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
        [Test] public void CatalogContainsElevenPlayableLevels()
        { Assert.That(LevelCatalog.Count, Is.EqualTo(11)); Assert.That(LevelCatalog.Number("Level10"),Is.EqualTo(10)); }
        [Test] public void AuthoredTimeReplacesOnlyTheFallback()
        {
            var definition=JsonUtility.FromJson<LevelDefinition>("{\"timeLimitSeconds\":180,\"placements\":[],\"shapes\":[],\"orders\":[]}");
            var architecture=ClutterHuntApp.Interface;
            var model=((QFramework.IArchitecture)architecture).GetModel<LevelModel>();
            architecture.SendCommand(new StartLevelCommand(definition,1));
            Assert.That(model.TimeLimitSeconds,Is.EqualTo(180));
        }
        [TestCase(1,43,180)] [TestCase(2,75,240)] [TestCase(3,70,240)]
        public void ImportedPresentationsContainSourceInstancesAndBudgets(int number,int instances,int seconds)
        {
            var presentation=Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel"+number.ToString("00"));
            Assert.That(presentation,Is.Not.Null,"Converted delivery presentation missing.");
            var definition=presentation.Validate(number);
            Assert.That(definition.placements.Length,Is.EqualTo(instances));
            Assert.That(definition.timeLimitSeconds,Is.EqualTo(seconds));
        }
        [Serializable] private sealed class SourceLevel
        { public SourceItem[] items; public SourceOrder[] order; public SourceCategory[] categories; }
        [Serializable] private sealed class SourceItem
        { public string id; public int storageType; public float x,y,angle,scaleX,scaleY; }
        [Serializable] private sealed class SourceOrder { public int type,count; }
        [Serializable] private sealed class SourceCategory { public int id; public string name; }
        [Serializable] private sealed class Manifest { public ArtItem[] items; }
        [Serializable] private sealed class ArtItem { public string id; public int width,height,displayWidth,displayHeight; public Vector2[] colliderPoints; }
        [TestCase(1,20)] [TestCase(2,22)] [TestCase(3,23)]
        public void ConvertedDataMatchesEverySourceTransformTypePolygonAndOrder(int number,int orders)
        {
            var source=JsonUtility.FromJson<SourceLevel>(File.ReadAllText("Assets/Art/DesignImports/ThreeLevels/Data/Levels/Level_"+number.ToString("00")+".json"));
            var art=JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/Art/DesignImports/ThreeLevels/Data/ArtManifest.json")).items.ToDictionary(a=>a.id);
            var definition=Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel"+number.ToString("00")).Validate(number);
            Assert.That(definition.orders.Length,Is.EqualTo(orders));
            for(var index=0;index<source.items.Length;index++)
            {
                var input=source.items[index];var output=definition.placements[index];var shape=definition.shapes[output.shape];
                Assert.That(output.position,Is.EqualTo(new Vector2(input.x,input.y)));
                var correction=number==1&&(index==17||index==36)?.22f:number==1&&index==40?.25f:number==2&&(index==71||index==73)?.25f:1f;
                var expectedScale=new Vector2(input.scaleX,input.scaleY);
                if(correction!=1f)expectedScale=Vector2.Scale(expectedScale*correction,new Vector2((float)art[input.id].width/art[input.id].displayWidth,(float)art[input.id].height/art[input.id].displayHeight));
                Assert.That(Vector2.Distance(output.scale,expectedScale),Is.LessThan(.00001f));
                Assert.That(output.angle,Is.EqualTo(input.angle));Assert.That(shape.sprite,Is.EqualTo(input.id));
                Assert.That(shape.category,Is.EqualTo(input.storageType));Assert.That(shape.outline,Is.EqualTo(art[input.id].colliderPoints));
            }
            for(var index=0;index<source.order.Length;index++)
            { Assert.That(definition.orders[index].category,Is.EqualTo(source.order[index].type));Assert.That(definition.orders[index].target,Is.EqualTo(source.order[index].count)); }
            foreach(var category in source.categories)Assert.That(LevelCategoryNames.English(category.name),Is.Not.EqualTo("Items"),category.name);
            Assert.That(definition.placements.Count(item=>item.scale.x<0||item.scale.y<0),Is.EqualTo(2));
            if(number==1)Assert.That(source.items.Count(item=>Mathf.Abs(Mathf.Abs(item.scaleX)-Mathf.Abs(item.scaleY))>.00001f),Is.EqualTo(32));
            Assert.That(definition.artworkSize,Is.EqualTo(new Vector2(1254,1254)));
            Assert.That(definition.backgroundScale,Is.EqualTo(number==3?1.15f:1f));
        }
        [TestCase(17,.22f)] [TestCase(36,.22f)] [TestCase(40,.25f)]
        public void FirstLevelOversizedCupsAndPeelUseApprovedLocalSize(int index,float multiplier)
        {
            var source=JsonUtility.FromJson<SourceLevel>(File.ReadAllText("Assets/Art/DesignImports/ThreeLevels/Data/Levels/Level_01.json"));
            var definition=Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel01").Validate(1);
            var input=source.items[index];var output=definition.placements[index];
            var art=JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/Art/DesignImports/ThreeLevels/Data/ArtManifest.json")).items.Single(a=>a.id==input.id);
            var visual=Vector2.Scale(definition.shapes[output.shape].displaySize,output.scale);
            var approved=Vector2.Scale(new Vector2(art.width,art.height),new Vector2(input.scaleX,input.scaleY)*multiplier);
            Assert.That(Vector2.Distance(visual,approved),Is.LessThan(.001f));
            Assert.That(output.position,Is.EqualTo(new Vector2(input.x,input.y)));
            var shape=definition.shapes[output.shape];var width=(shape.outline.Max(v=>v.x)-shape.outline.Min(v=>v.x))*Mathf.Abs(output.scale.x);
            Assert.That(width,Is.LessThan(120f),"These small props should no longer dominate the table.");
        }
        [TestCase(71)] [TestCase(73)]
        public void SecondLevelOversizedPurpleClothAndPeelUseApprovedLocalSize(int index)
        {
            var source=JsonUtility.FromJson<SourceLevel>(File.ReadAllText("Assets/Art/DesignImports/ThreeLevels/Data/Levels/Level_02.json"));
            var definition=Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel02").Validate(2);
            var input=source.items[index];var output=definition.placements[index];
            var art=JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/Art/DesignImports/ThreeLevels/Data/ArtManifest.json")).items.Single(a=>a.id==input.id);
            var visual=Vector2.Scale(definition.shapes[output.shape].displaySize,output.scale);
            var approved=Vector2.Scale(new Vector2(art.width,art.height),new Vector2(input.scaleX,input.scaleY)*.25f);
            Assert.That(Vector2.Distance(visual,approved),Is.LessThan(.001f));
            Assert.That(output.position,Is.EqualTo(new Vector2(input.x,input.y)));
        }
        [Serializable] private sealed class DisplayProbe { public Vector2 displaySize; }
        [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void ImportedShapesRetainAuthoredDisplaySizesInsteadOfRawPngCanvas(int number)
        {
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText("Assets/Art/DesignImports/ThreeLevels/Data/ArtManifest.json")).items.ToDictionary(a=>a.id);
            var definition=Resources.Load<LevelPresentation>("Levels/Presentations/NewLevel"+number.ToString("00")).Validate(number);
            foreach(var shape in definition.shapes)
            {
                var display=JsonUtility.FromJson<DisplayProbe>(JsonUtility.ToJson(shape));var art=manifest[shape.sprite];
                Assert.That(display.displaySize,Is.EqualTo(new Vector2(art.displayWidth,art.displayHeight)),shape.sprite);
            }
        }
        [Test] public void AllShiftedLegacyLevelsRetainFifteenMinuteFallback()
        {
            var catalog=Resources.Load<LevelPresentationCatalog>(LevelPresentationCatalog.ResourceKey);
            for(var level=5;level<=11;level++)
            {
                var definition=Resources.Load<LevelPresentation>(catalog.KeyFor(level)).Validate(level);
                ClutterHuntApp.Interface.SendCommand(new StartLevelCommand(definition,level));
                Assert.That(ClutterHuntApp.Interface.GetModel<LevelModel>().TimeLimitSeconds,Is.EqualTo(900));
                Assert.That(LevelCatalog.LegacyNumber(level),Is.EqualTo(level-4));
            }
        }
        [Test] public void LegacyProgressResetsOnceAndKeepsOtherSlots()
        {
            var store=new MemorySaveStore();var serializer=new JsonUtilitySaveSerializer();var clock=new Clock();
            store.Write("clutter-hunt-wallet","wallet-sentinel");store.Write("clutter-hunt-energy","energy-sentinel");store.Write("clutter-hunt-settings","settings-sentinel");
            var old=new VersionedSaveService<ProgressSaveData>("clutter-hunt-progress",1,store,serializer,clock,null);
            old.Save(new ProgressSaveData{completedThrough=6});
            var repository=new ProgressRepository(store,serializer,clock);
            Assert.That(repository.Load(),Is.Zero);
            Assert.That(store.TryReadBackup("clutter-hunt-progress",out var backup),Is.True);
            Assert.That(serializer.Deserialize<SaveEnvelope>(backup).Version,Is.EqualTo(1));
            Assert.That(repository.Save(2),Is.True);
            Assert.That(new ProgressRepository(store,serializer,clock).Load(),Is.EqualTo(2));
            foreach(var slot in new[]{"wallet","energy","settings"})
            { store.TryRead("clutter-hunt-"+slot,out var value);Assert.That(value,Is.EqualTo(slot+"-sentinel")); }
        }
    }
}
