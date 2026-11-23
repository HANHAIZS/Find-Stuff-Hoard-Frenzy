#if UNITY_EDITOR
using System;
using System.Reflection;
using System.Linq;
using ClutterHunt;
using GameFoundation.Save;
using NUnit.Framework;
using QFramework;
using UnityEditor;
using UnityEngine;
namespace ClutterHunt.Tests
{
    public sealed class VictoryRewardTests
    {
        private object previous;private Action<ClutterHuntApp> patch;private Store store;
        private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
        private static IArchitecture App=>ClutterHuntApp.Interface;
        private static LevelModel Level=>App.GetModel<LevelModel>();
        [SetUp]public void Setup(){previous=AppField.GetValue(null);patch=ClutterHuntApp.OnRegisterPatch;AppField.SetValue(null,null);store=new Store();ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(store);Start();}
        [TearDown]public void Cleanup(){AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=patch;}
        private static void Start(){var data=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Levels/Level01.bytes");App.SendCommand(new StartLevelCommand(EncryptedLevelReader.Read(data.bytes),1));}
        private static void Won(int stars=3){typeof(LevelModel).GetProperty("Status").SetValue(Level,LevelStatus.Won);typeof(LevelModel).GetProperty("VictoryStars").SetValue(Level,stars);}
        private static object Claim()
        {
            var type=typeof(ClutterHuntApp).Assembly.GetType("ClutterHunt.ClaimVictoryRewardCommand");Assert.That(type,Is.Not.Null,"Missing victory-reward command.");
            var command=Activator.CreateInstance(type);var send=App.GetType().GetMethods().Single(m=>m.Name=="SendCommand"&&m.IsGenericMethodDefinition&&m.ReturnType.IsGenericParameter);return send.MakeGenericMethod(type.BaseType.GetGenericArguments()[0]).Invoke(App,new[]{command});
        }
        private static T Read<T>(object result,string field)=>(T)result.GetType().GetField(field).GetValue(result);
        [Test]public void OnlyWonRoundClaimsThirtyCoinsOnceAndPersists()
        {
            Assert.That(Read<bool>(Claim(),"Succeeded"),Is.False);Won();var result=Claim();Assert.That(Read<bool>(result,"Succeeded"),Is.True);Assert.That(Read<int>(result,"Amount"),Is.EqualTo(30));
            Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1630));store.TryRead("clutter-hunt-wallet",out var raw);Assert.That(raw,Does.Contain("1630"));
            Assert.That(Read<int>(Claim(),"Amount"),Is.Zero);Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1630));
        }
        [Test]public void FailedSaveDoesNotPublishBalanceOrConsumeClaimAndRetrySucceeds()
        {
            Won();store.FailWallet=true;Assert.That(Read<bool>(Claim(),"Succeeded"),Is.False);Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1600));
            Assert.That(Read<int>(Claim(),"Amount"),Is.EqualTo(30));Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1630));
        }
        [Test]public void EveryStarRatingGetsThirtyAndNewRoundResetsTheClaim()
        {
            for(var stars=1;stars<=3;stars++){Start();Won(stars);Assert.That(Read<int>(Claim(),"Amount"),Is.EqualTo(30));Assert.That(Read<int>(Claim(),"Amount"),Is.Zero);}
            Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1690));
        }
        [Test]public void OverflowSaturatesWithoutBlockingTheRound()
        {
            Won();App.GetModel<WalletModel>().Coins.Value=int.MaxValue-10;Assert.That(Read<int>(Claim(),"Amount"),Is.EqualTo(10));Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(int.MaxValue));
            Start();Won();var result=Claim();Assert.That(Read<bool>(result,"Succeeded"),Is.True);Assert.That(Read<int>(result,"Amount"),Is.Zero);
        }
        [Test]public void BalanceObserverCannotReenterAndLoadingBlocksClaim()
        {
            Won();var menu=App.GetModel<MenuModel>();menu.Loading.Value=true;Assert.That(Read<bool>(Claim(),"Succeeded"),Is.False);menu.Loading.Value=false;
            object nested=null;var subscription=App.GetModel<WalletModel>().Coins.Register(_=>nested=Claim());
            try{Assert.That(Read<int>(Claim(),"Amount"),Is.EqualTo(30));Assert.That(Read<bool>(nested,"Succeeded"),Is.False);Assert.That(App.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1630));}finally{subscription.UnRegister();}
        }
        private sealed class Store:ISaveStore
        {
            private readonly MemorySaveStore inner=new MemorySaveStore();public bool FailWallet;
            public bool TryRead(string key,out string value)=>inner.TryRead(key,out value);public bool TryReadBackup(string key,out string value)=>inner.TryReadBackup(key,out value);
            public void Write(string key,string value){if(FailWallet&&key=="clutter-hunt-wallet"){FailWallet=false;throw new InvalidOperationException("injected");}inner.Write(key,value);}
            public void Restore(string key,string value)=>inner.Restore(key,value);public void Delete(string key)=>inner.Delete(key);
        }
    }
}
#endif
