using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace ClutterHunt.Editor
{
    public static class MainMenuFontSetup
    {
        [MenuItem("Clutter Hunt/Apply Shared UI Font")]
        public static void Apply()
        {
            MainMenuPolish.Apply();
            var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                for(var i=1;i<=LevelCatalog.Count;i++)
                {
                    var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+LevelCatalog.SceneName(i)+".unity");
                    var view=Object.FindObjectOfType<FirstLevelView>();
                    var s=new SerializedObject(view);s.FindProperty("interfaceFont").objectReferenceValue=font;
                    s.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(scene);
                }
            }
            finally
            {
                var hasActiveLoadedScene=false;
                foreach(var entry in setup)
                    if(entry.isLoaded&&entry.isActive&&!string.IsNullOrEmpty(entry.path))hasActiveLoadedScene=true;
                if(hasActiveLoadedScene)EditorSceneManager.RestoreSceneManagerSetup(setup);
                else EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            }
            AssetDatabase.SaveAssets();Debug.Log("DIVIDER_FONT_SETUP_OK");
        }
    }
}
