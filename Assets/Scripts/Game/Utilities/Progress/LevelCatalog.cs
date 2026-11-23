using System;
using System.IO;
namespace ClutterHunt
{
    public static class LevelCatalog
    {
        public const int Count = 7;
        public const string GameplayScene = "Gameplay";
        public static string SceneName(int level) => level >= 1 && level <= Count ? "Level" + level.ToString("00") : null;
        public static int Number(string sceneName)
        {
            sceneName = Path.GetFileNameWithoutExtension(sceneName);
            for (var i = 1; i <= Count; i++)
                if (string.Equals(sceneName, SceneName(i), StringComparison.Ordinal)) return i;
            return 0;
        }
    }
}
