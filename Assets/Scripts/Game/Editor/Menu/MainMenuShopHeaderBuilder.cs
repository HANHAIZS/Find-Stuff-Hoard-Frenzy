using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuShopHeaderBuilder
    {
        internal static void StyleTitle(Text text)
        {
            const float referenceScale = 720f / 660f;
            var color = new Color32(4, 29, 109, 255);
            var outline = text.GetComponent<Outline>();
            if (outline == null) throw new InvalidOperationException("Shop title outline missing.");
            var radius = 4f + .5f * referenceScale;
            outline.effectColor = color;
            outline.effectDistance = new Vector2(radius, -radius);
            outline.useGraphicAlpha = false;
            Shadow shadow = null;
            foreach (var effect in text.GetComponents<Shadow>())
                if (!(effect is Outline)) { shadow = effect; break; }
            if (shadow == null) shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color;
            shadow.effectDistance = new Vector2(2f * referenceScale, -.5f * referenceScale);
            shadow.useGraphicAlpha = false;
        }

        [MenuItem("Clutter Hunt/Apply Shop Title Shadow Reference")]
        public static void ApplyTitleShadow()
        {
            var root = PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var text = root.transform.Find("Content/Layers/Pages/SafeArea/PageContent/ShopContent/Heading/Title").GetComponent<Text>();
                StyleTitle(text);
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        [MenuItem("Clutter Hunt/Build Shop Awning")]
        public static void Apply()
        {
            const string path="Assets/Sprites/UI/MainMenu/Shop/Awning.png";
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException("Shop awning image is missing.");
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if(sprite==null)throw new InvalidOperationException("Shop awning Sprite is missing.");
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var background=root.transform.Find("Content/Layers/Pages/Background");
                var safe=root.transform.Find("Content/Layers/Pages/SafeArea");
                var heading=safe.Find("PageContent/ShopContent/Heading") as RectTransform;
                var coins=safe.Find("WalletHud/Coins") as RectTransform;
                var energy=safe.Find("WalletHud/Energy") as RectTransform;
                if(background==null||heading==null||coins==null||energy==null)
                    throw new InvalidOperationException("Shop header hosts are incomplete.");
                var text=heading.Find("Title").GetComponent<Text>();var outline=text.GetComponent<Outline>();
                if(outline==null)throw new InvalidOperationException("Shop title outline missing.");
                var old=background.Find("ShopAwning");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
                var bar=new GameObject("ShopAwning",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
                bar.transform.SetParent(background,false);bar.sprite=sprite;bar.raycastTarget=false;bar.preserveAspect=false;
                var r=bar.rectTransform;r.anchorMin=new Vector2(0,1);r.anchorMax=Vector2.one;r.pivot=new Vector2(.5f,1);
                r.sizeDelta=new Vector2(0,234);r.anchoredPosition=Vector2.zero;bar.gameObject.SetActive(false);
                heading.anchoredPosition=new Vector2(0,-132);heading.sizeDelta=new Vector2(220,90);
                text.text="Shop";text.fontSize=64;text.color=Color.white;
                StyleTitle(text);
                var group=heading.GetComponent<CanvasGroup>();if(group==null)group=heading.gameObject.AddComponent<CanvasGroup>();
                group.alpha=0;group.blocksRaycasts=false;group.interactable=false;
                var s=new SerializedObject(root.GetComponent<MainMenuView>());
                s.FindProperty("shopAwning").objectReferenceValue=r;s.FindProperty("shopHeading").objectReferenceValue=group;
                s.FindProperty("walletCoins").objectReferenceValue=coins;s.FindProperty("walletEnergy").objectReferenceValue=energy;
                s.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            Debug.Log(report.ToMultilineString());if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("SHOP_AWNING_BUILD_OK");
        }
    }
}
