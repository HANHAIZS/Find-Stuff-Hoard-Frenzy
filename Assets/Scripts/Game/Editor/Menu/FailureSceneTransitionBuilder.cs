using System;
using UnityEditor;
using UnityEngine;
namespace ClutterHunt.Editor
{
    public static class FailureSceneTransitionBuilder
    {
        public const string Path="Assets/Resources/Prefabs/UI/FailureSceneTransition.prefab";
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring.");
            var source=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            GameObject copy=null;
            try
            {
                var transition=source.transform.Find("Content/Layers/Blockers/Transition");
                if(transition==null)throw new InvalidOperationException("Missing authored MainMenu transition.");
                copy=UnityEngine.Object.Instantiate(transition.gameObject);copy.name="FailureSceneTransition";
                copy.SetActive(false);PrefabUtility.SaveAsPrefabAsset(copy,Path);AssetDatabase.SaveAssets();
            }
            finally
            {
                if(copy!=null)UnityEngine.Object.DestroyImmediate(copy);
                PrefabUtility.UnloadPrefabContents(source);
            }
        }
    }
}
