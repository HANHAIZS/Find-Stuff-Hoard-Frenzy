using System;
using System.Reflection;
using GameFoundation.Save;
using GameFoundation.Core;
using NUnit.Framework;
using QFramework;
namespace ClutterHunt.Tests
{
    public sealed class UserSettingsTests
    {
        private object previous;private Action<ClutterHuntApp> previousPatch;private MemorySaveStore store;
        private static FieldInfo AppField=>typeof(Architecture<ClutterHuntApp>).GetField("mArchitecture",BindingFlags.Static|BindingFlags.NonPublic);
        [SetUp]public void SetUp(){previous=AppField.GetValue(null);previousPatch=ClutterHuntApp.OnRegisterPatch;store=new MemorySaveStore();Reset();}
        private void Reset(){AppField.SetValue(null,null);ClutterHuntApp.OnRegisterPatch=a=>a.RegisterUtility<ISaveStore>(store);}
        [TearDown]public void TearDown(){AppField.SetValue(null,previous);ClutterHuntApp.OnRegisterPatch=previousPatch;}
        [Test]public void PreferencesDefaultOnAndPersistIndependentlyOfWallet()
        {
            var app=ClutterHuntApp.Interface;var model=app.GetModel<UserSettingsModel>();
            Assert.That(model.Music.Value&&model.Sound.Value&&model.Haptics.Value,Is.True);
            app.SendCommand(new ToggleUserSettingCommand(UserSetting.Music));Assert.That(model.Music.Value,Is.True);
            app.SendCommand(new SetSettingsOpenCommand(true));app.SendCommand(new ToggleUserSettingCommand(UserSetting.Music));
            app.SendCommand(new ToggleUserSettingCommand(UserSetting.Sound));app.SendCommand(new SetSettingsOpenCommand(false));
            Assert.That(app.GetModel<WalletModel>().Coins.Value,Is.EqualTo(1600));Reset();
            model=ClutterHuntApp.Interface.GetModel<UserSettingsModel>();
            Assert.That(model.Music.Value,Is.False);Assert.That(model.Sound.Value,Is.False);Assert.That(model.Haptics.Value,Is.True);
            Assert.That(ClutterHuntApp.Interface.GetModel<MenuModel>().SettingsOpen.Value,Is.False);
        }
        [Test]public void LoadingRemainsAuthoritativeWhenModalGateIsReleased()
        {
            var app=ClutterHuntApp.Interface;var menu=app.GetModel<MenuModel>();
            app.SendCommand(new SetSettingsOpenCommand(true));menu.Loading.Value=true;
            app.SendCommand(new ToggleUserSettingCommand(UserSetting.Music));Assert.That(app.GetModel<UserSettingsModel>().Music.Value,Is.True);
            app.SendCommand(new SetSettingsOpenCommand(false));Assert.That(menu.Loading.Value,Is.True);
            app.SendCommand(new SetSettingsOpenCommand(true));Assert.That(menu.SettingsOpen.Value,Is.False);
        }
        [Test]public void CorruptSettingsRecoverTheirOwnBackup()
        {
            var app=ClutterHuntApp.Interface;app.SendCommand(new SetSettingsOpenCommand(true));
            app.SendCommand(new ToggleUserSettingCommand(UserSetting.Haptics));store.Write("clutter-hunt-settings","broken");Reset();
            Assert.That(ClutterHuntApp.Interface.GetModel<UserSettingsModel>().Haptics.Value,Is.False);
        }
        [Test]public void FutureSettingsSaveAndValidBackupArePreserved()
        {
            var app=ClutterHuntApp.Interface;app.SendCommand(new SetSettingsOpenCommand(true));app.SendCommand(new ToggleUserSettingCommand(UserSetting.Music));
            var service=new VersionedSaveService<UserSettingsData>("clutter-hunt-settings",99,store,new JsonUtilitySaveSerializer(),app.GetUtility<IFoundationClock>(),null);
            service.Save(new UserSettingsData());store.TryRead("clutter-hunt-settings",out var before);Reset();
            app=ClutterHuntApp.Interface;app.SendCommand(new SetSettingsOpenCommand(true));app.SendCommand(new ToggleUserSettingCommand(UserSetting.Sound));
            store.TryRead("clutter-hunt-settings",out var after);Assert.That(after,Is.EqualTo(before));
        }
    }
}
