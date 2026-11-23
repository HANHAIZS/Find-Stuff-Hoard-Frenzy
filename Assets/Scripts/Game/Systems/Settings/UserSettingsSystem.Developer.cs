#if UNITY_EDITOR || DEVELOPMENT_BUILD
namespace ClutterHunt
{
    public sealed partial class UserSettingsSystem
    {
        internal void DeveloperReload()
        {
            var data=model.Repository.Load();model.Music.Value=data.music;model.Sound.Value=data.sound;model.Haptics.Value=data.haptics;
            model.SaveNotice.Value=model.Repository.Error;pending=model.Repository.NeedsRepair;
        }
    }
}
#endif
