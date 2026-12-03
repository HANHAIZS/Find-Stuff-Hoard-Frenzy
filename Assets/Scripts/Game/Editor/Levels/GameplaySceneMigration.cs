using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace ClutterHunt.Editor
{
    public static class GameplaySceneMigration
    {
        public const string GameplayPath="Assets/Scenes/Gameplay.unity";
        public const string CatalogPath="Assets/Resources/Levels/LevelPresentationCatalog.asset";
        public static string PresentationPath(int level)=>"Assets/Resources/Levels/Presentations/"+(level==12?"Level12":level<=4?"NewLevel"+level.ToString("00"):"Level"+LevelCatalog.LegacyNumber(level).ToString("00"))+".asset";
        // Legacy per-scene export is complete. Keep the entry point for existing tooling,
        // but validate the current independent presentations instead of reopening retired scenes.
        [MenuItem("Clutter Hunt/Levels/Validate Shared Gameplay Presentations")]
        public static void Export()
        {
            RequireSavedEditor();ValidateExport();
        }
        [MenuItem("Clutter Hunt/Levels/Install Shared Gameplay Scene")]
        public static void InstallSharedScene()
        {
            RequireSavedEditor();ValidateExport();
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayPath)==null)
                    throw new InvalidOperationException("Shared Gameplay scene is missing. Restore Gameplay.unity from version control before maintaining the build list.");
                var scene=EditorSceneManager.OpenScene(GameplayPath,OpenSceneMode.Single);
                var view=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<FirstLevelView>(true)).Single();
                // Native serialization drops retired per-level fields; shared Inspector bindings remain.
                EditorUtility.SetDirty(view);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Startup.unity",true),new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity",true),new EditorBuildSettingsScene(GameplayPath,true)};
                AssetDatabase.SaveAssets();
            }
            finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        }
        public static string ValidateExport()
        {
            var catalog=AssetDatabase.LoadAssetAtPath<LevelPresentationCatalog>(CatalogPath);if(catalog==null)throw new InvalidOperationException("Missing catalog.");catalog.Validate();
            var rows=new List<string>();
            for(var n=1;n<=LevelCatalog.Count;n++)
            {
                var asset=AssetDatabase.LoadAssetAtPath<LevelPresentation>(PresentationPath(n));
                if(asset==null)throw new InvalidOperationException("Missing presentation "+n);
                var definition=asset.Validate(n);
                rows.Add(n+":"+asset.itemSprites.Length+" sprites/"+definition.placements.Length+" items -> "+asset.nextLevel);
            }
            return string.Join("; ",rows);
        }
        public static void RequireSavedEditor()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before migrating scenes.");
            for(var i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save open scenes before migration.");
        }
    }
}
