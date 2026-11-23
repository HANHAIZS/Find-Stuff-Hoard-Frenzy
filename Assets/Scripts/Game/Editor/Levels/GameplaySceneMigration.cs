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
        public static string PresentationPath(int level)=>"Assets/Resources/Levels/Presentations/Level"+level.ToString("00")+".asset";
        private static readonly HashSet<string> PerLevel=new HashSet<string>{"encryptedLevel","study","itemSprites","horizontalRoom","nextScene"};
        [MenuItem("Clutter Hunt/Levels/Export Shared Gameplay Presentations")]
        public static void Export()
        {
            RequireSavedEditor();
            if(typeof(FirstLevelView).GetField("encryptedLevel",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic)==null)
            {ValidateExport();return;}
            var setup=EditorSceneManager.GetSceneManagerSetup();
            var staged=new List<LevelPresentation>();
            try
            {
                string shared=null;
                for(var n=1;n<=LevelCatalog.Count;n++)
                {
                    var scene=EditorSceneManager.OpenScene("Assets/Scenes/Level"+n.ToString("00")+".unity",OpenSceneMode.Single);
                    var views=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<FirstLevelView>(true)).ToArray();
                    if(views.Length!=1)throw new InvalidOperationException("Expected exactly one view in "+scene.path);
                    var source=new SerializedObject(views[0]);
                    if(source.FindProperty("encryptedLevel")==null)throw new InvalidOperationException("Legacy fields already removed; use ValidateExport on existing presentations.");
                    var fingerprint=SharedFingerprint(source);
                    if(shared!=null && shared!=fingerprint)throw new InvalidOperationException("Shared view bindings differ in "+scene.path);
                    shared=fingerprint;
                    var target=ScriptableObject.CreateInstance<LevelPresentation>();target.hideFlags=HideFlags.HideAndDontSave;staged.Add(target);
                    target.levelId=n;target.encryptedLevel=(TextAsset)source.FindProperty("encryptedLevel").objectReferenceValue;
                    target.background=(Sprite)source.FindProperty("study").objectReferenceValue;
                    target.horizontalRoom=source.FindProperty("horizontalRoom").boolValue;
                    var next=source.FindProperty("nextScene").stringValue;
                    target.nextLevel=string.IsNullOrEmpty(next)?0:LevelCatalog.Number(next);
                    if(!string.IsNullOrEmpty(next)&&target.nextLevel==0)throw new InvalidOperationException("Unknown nextScene "+next);
                    var items=source.FindProperty("itemSprites");target.itemSprites=new Sprite[items.arraySize];
                    for(var i=0;i<items.arraySize;i++)target.itemSprites[i]=(Sprite)items.GetArrayElementAtIndex(i).objectReferenceValue;
                    if(n>1)target.backgroundExtension=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Materials/Levels/Level"+n.ToString("00")+"BottomExtension.mat");
                    target.Validate(n);
                }
                EnsureFolder("Assets/Resources/Levels/Presentations");
                for(var i=0;i<staged.Count;i++)
                {
                    staged[i].hideFlags=HideFlags.None;
                    var path=PresentationPath(i+1);var existing=AssetDatabase.LoadAssetAtPath<LevelPresentation>(path);
                    if(existing==null){AssetDatabase.CreateAsset(staged[i],path);staged[i]=null;}
                    else {EditorUtility.CopySerialized(staged[i],existing);EditorUtility.SetDirty(existing);}
                }
                var catalog=AssetDatabase.LoadAssetAtPath<LevelPresentationCatalog>(CatalogPath);
                if(catalog==null){catalog=ScriptableObject.CreateInstance<LevelPresentationCatalog>();AssetDatabase.CreateAsset(catalog,CatalogPath);}
                catalog.entries=Enumerable.Range(1,LevelCatalog.Count).Select(n=>new LevelPresentationCatalog.Entry{levelId=n,resourceKey="Levels/Presentations/Level"+n.ToString("00")}).ToArray();
                catalog.Validate();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();ValidateExport();
            }
            finally
            {
                foreach(var asset in staged)if(asset!=null)UnityEngine.Object.DestroyImmediate(asset);
                EditorSceneManager.RestoreSceneManagerSetup(setup);
            }
        }
        [MenuItem("Clutter Hunt/Levels/Install Shared Gameplay Scene")]
        public static void InstallSharedScene()
        {
            RequireSavedEditor();ValidateExport();
            var setup=EditorSceneManager.GetSceneManagerSetup();
            try
            {
                if(AssetDatabase.LoadAssetAtPath<SceneAsset>(GameplayPath)==null&&!AssetDatabase.CopyAsset("Assets/Scenes/Level01.unity",GameplayPath))
                    throw new InvalidOperationException("Unable to copy shared scene shell.");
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
        private static string SharedFingerprint(SerializedObject source)
        {
            var lines=new List<string>();var it=source.GetIterator();
            if(it.NextVisible(true))do
            {
                if(it.depth!=0 || it.name=="m_Script" || PerLevel.Contains(it.name))continue;
                lines.Add(it.propertyPath+":"+(it.propertyType==SerializedPropertyType.ObjectReference?AssetDatabase.GetAssetPath(it.objectReferenceValue):it.propertyType==SerializedPropertyType.String?it.stringValue:it.propertyType==SerializedPropertyType.Boolean?it.boolValue.ToString():it.type));
            }while(it.NextVisible(false));
            return string.Join("\n",lines);
        }
        public static void RequireSavedEditor()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play Mode before migrating scenes.");
            for(var i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save open scenes before migration.");
        }
        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            var slash=path.LastIndexOf('/');var parent=path.Substring(0,slash);EnsureFolder(parent);AssetDatabase.CreateFolder(parent,path.Substring(slash+1));
        }
    }
}
