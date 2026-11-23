using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuFontSetup
    {
        [MenuItem("Clutter Hunt/Apply Shared UI Font")]
        public static void Apply()
        {
            GameplaySceneMigration.RequireSavedEditor();
            var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            if(font==null||AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplaySceneMigration.GameplayPath)==null)
                throw new InvalidOperationException("Shared scene or UI font is missing.");
            // Font maintenance must not rebuild navigation art or replace its authored object references.
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var changed=false;
                foreach(var text in root.GetComponentsInChildren<Text>(true))
                    if(text.font!=font){text.font=font;changed=true;}
                if(changed)PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            ApplyGameplayBindings(font);AssetDatabase.SaveAssets();Debug.Log("SHARED_FONT_SETUP_OK");
        }
        public static void ApplyGameplayBindings(Font font,Sprite homeIcon=null)
        {
            GameplaySceneMigration.RequireSavedEditor();
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var scene=EditorSceneManager.OpenScene(GameplaySceneMigration.GameplayPath);
                var view=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<FirstLevelView>(true)).Single();
                var serialized=new SerializedObject(view);var changed=false;
                var field=serialized.FindProperty("interfaceFont");
                if(field.objectReferenceValue!=font){field.objectReferenceValue=font;changed=true;}
                field=serialized.FindProperty("homeNavigationIcon");
                if(homeIcon!=null&&field.objectReferenceValue!=homeIcon){field.objectReferenceValue=homeIcon;changed=true;}
                if(changed){serialized.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
    }
}
