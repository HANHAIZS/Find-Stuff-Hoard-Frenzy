using GameFoundation.Core;
using GameFoundation.Save;
using QFramework;
namespace ClutterHunt
{
    public sealed class UserSettingsModel : AbstractModel
    {
        public readonly BindableProperty<bool> Music=new BindableProperty<bool>(true);
        public readonly BindableProperty<bool> Sound=new BindableProperty<bool>(true);
        public readonly BindableProperty<bool> Haptics=new BindableProperty<bool>(true);
        public readonly BindableProperty<string> SaveNotice=new BindableProperty<string>(null);
        internal UserSettingsRepository Repository {get;private set;}
        protected override void OnInit()
        {
            var store=this.GetUtility<ISaveStore>();var serializer=this.GetUtility<ISaveSerializer>();var clock=this.GetUtility<IFoundationClock>();
            Repository=new UserSettingsRepository(store,serializer,clock);var data=Repository.Load();
            Music.Value=data.music;Sound.Value=data.sound;Haptics.Value=data.haptics;SaveNotice.Value=Repository.Error;
        }
    }
}
