using System;
using System.Reflection;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEngine;
public sealed class LevelStoragePolicyTests
{
    [Test] public void TargetLevelsStartAndReplayWithThreeOrdersAndSevenSlots()
    {
        var field=typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
        var previous=field.GetValue(null);var patch=ClutterHuntApp.OnRegisterPatch;
        try
        {
            field.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(new MemorySaveStore());
            var app=ClutterHuntApp.Interface;
            var definition=new LevelDefinition{shapes=new LevelShape[0],placements=new LevelPlacement[0],orders=new[]{new LevelOrder{category=1,target=2},new LevelOrder{category=2,target=2},new LevelOrder{category=3,target=2}}};
            for(var level=1;level<=LevelCatalog.Count;level++)for(var replay=0;replay<2;replay++)
            {
                app.SendCommand(new StartLevelCommand(definition,level));var m=app.GetModel<LevelModel>();
                Assert.That(m.OrderSlotCount,Is.EqualTo(3),"Level "+level);Assert.That(m.CurrentStashCapacity,Is.EqualTo(7));
                for(var i=0;i<7;i++)Assert.That(m.IsStashSlotOpen(i),Is.True);
                Assert.That(app.SendCommand(new UnlockLevelStorageCommand()),Is.False);
            }
        }
        finally{field.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
    }
}
