using System;
namespace ClutterHunt
{
    public enum UserSetting { Music, Sound, Haptics }
    [Serializable] public sealed class UserSettingsData
    {
        public bool music=true;
        public bool sound=true;
        public bool haptics=true;
    }
}
