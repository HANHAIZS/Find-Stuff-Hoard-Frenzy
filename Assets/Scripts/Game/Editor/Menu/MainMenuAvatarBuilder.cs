using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt.Editor
{
    public static class MainMenuAvatarBuilder
    {
        [MenuItem("Clutter Hunt/Build Home Avatar")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode first");
            const string path="Assets/Sprites/UI/MainMenu/Home/Avatar.png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.npotScale=TextureImporterNPOTScale.None;importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var safe=root.transform.Find("Content/Layers/Pages/SafeArea");
                var existing=safe.Find("AvatarButton");
                var go=existing!=null?existing.gameObject:new GameObject("AvatarButton",typeof(RectTransform),typeof(Image),typeof(Button));
                if(existing==null)go.transform.SetParent(safe,false);
                var rect=(RectTransform)go.transform;
                rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(.5f,.5f);
                rect.anchoredPosition=new Vector2(94,-132);rect.sizeDelta=new Vector2(124,124);
                var image=go.GetComponent<Image>();image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
                image.preserveAspect=true;image.type=Image.Type.Simple;image.raycastTarget=true;
                var button=go.GetComponent<Button>();button.targetGraphic=image;button.transition=Selectable.Transition.None;
                button.navigation=new Navigation{mode=Navigation.Mode.None};
                var serialized=new SerializedObject(root.GetComponent<MainMenuView>());
                serialized.FindProperty("homeAvatar").objectReferenceValue=button;serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("HOME_AVATAR_BUILT");
        }
    }
}
