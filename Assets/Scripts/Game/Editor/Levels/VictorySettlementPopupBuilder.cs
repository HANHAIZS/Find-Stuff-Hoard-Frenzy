using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class VictorySettlementPopupBuilder
    {
        public const string Path = "Assets/Resources/Prefabs/UI/Popups/VictorySettlementPopup.prefab";
        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false); r.sizeDelta = size; r.anchoredPosition = position; return r;
        }
        private static Sprite Art(string path)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (sprite == null) throw new InvalidOperationException("Missing victory Sprite: " + path);
            return sprite;
        }
        private static Image Picture(string name, Transform parent, string path, Vector2 size, Vector2 position)
        {
            var image = Rect(name, parent, size, position).gameObject.AddComponent<Image>();
            image.sprite = path == null ? null : Art(path); image.preserveAspect = path != null; image.raycastTarget = false; return image;
        }
        private static Button Button(Image image)
        {
            image.raycastTarget = true; var b = image.gameObject.AddComponent<Button>(); b.targetGraphic = image;
            b.navigation = new Navigation { mode = Navigation.Mode.None }; b.transition = Selectable.Transition.None; return b;
        }
        private static void Rays(string name, Transform parent, Vector2 size, Vector2 position, Color tint, bool upperHalf = false)
        {
            var r = Rect(name, parent, size, position).gameObject.AddComponent<VictoryRaysGraphic>(); r.color = tint; r.raycastTarget = false;
            var binding = new SerializedObject(r); binding.FindProperty("upperHalf").boolValue = upperHalf; binding.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Path) != null) throw new InvalidOperationException("Victory popup already exists; preserve authored changes.");
            foreach (var name in new[] { "StarLeft", "StarCenter", "StarRight", "StarBase" })
            {
                var path = "Assets/Sprites/UI/Victory/" + name + ".png";
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 2048; importer.SaveAndReimport();
            }
            var root = new GameObject("VictorySettlementPopup", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                var rect = (RectTransform)root.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
                var view = root.AddComponent<VictorySettlementPopupView>();
                var dim = Picture("DimBackground", root.transform, null, new Vector2(720,1560), Vector2.zero); dim.color = new Color(0,0,0,.97f);
                dim.rectTransform.anchorMin = Vector2.zero; dim.rectTransform.anchorMax = Vector2.one; dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
                var advance = Button(dim);
                var content = Rect("PopupContent", root.transform, new Vector2(498,1080), Vector2.zero);
                var logo = Rect("Celebration", content, new Vector2(498,1080), Vector2.zero);
                Picture("Logo", logo, "Assets/Sprites/UI/MainMenu/Transition/Logo.png", new Vector2(322,259), new Vector2(0,70));
                var settlement = Rect("Settlement", content, new Vector2(498,1080), Vector2.zero);
                Rays("StarRays",settlement,new Vector2(360,360),new Vector2(0,155),new Color(1,.84f,.12f,.55f),true);
                Picture("StarBase",settlement,"Assets/Sprites/UI/Victory/StarBase.png",new Vector2(414,207.38f),new Vector2(0,144));
                // Source-alpha contours registered to the three blue socket interiors; preserve PNGs and aspect.
                var left = Picture("StarLeft",settlement,"Assets/Sprites/UI/Victory/StarLeft.png",new Vector2(106.00583f,103.52409f),new Vector2(-130.28618f,136.86113f));
                var center = Picture("StarCenter",settlement,"Assets/Sprites/UI/Victory/StarCenter.png",new Vector2(126.30463f,116.31443f),new Vector2(-0.45314f,165.08540f));
                var right = Picture("StarRight",settlement,"Assets/Sprites/UI/Victory/StarRight.png",new Vector2(106.81200f,105.03180f),new Vector2(129.43145f,136.10954f));
                var timer = Picture("Timer",settlement,"Assets/Sprites/UI/MainMenu/Wallet/AmountPanel.png",new Vector2(106,45),new Vector2(0,43));
                timer.color = Color.white;
                Picture("Clock",timer.transform,"Assets/Sprites/UI/EnergyShortage/Clock.png",new Vector2(35,42),new Vector2(-42,2));
                var time = Rect("Time",timer.transform,new Vector2(80,38),new Vector2(9,0)).gameObject.AddComponent<Text>();
                time.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf"); time.fontSize = 27; time.alignment = TextAnchor.MiddleCenter;
                time.color = new Color32(153,77,42,255); time.text = "1:11"; time.raycastTarget = false; time.horizontalOverflow = HorizontalWrapMode.Overflow;
                Rays("CoinRays",settlement,new Vector2(180,180),new Vector2(0,-65),new Color(1,1,1,.8f));
                Picture("Coins",settlement,"Assets/Sprites/UI/MainMenu/Shop/StarterBundle/Coins.png",new Vector2(98,91),new Vector2(0,-64));
                var button = Picture("Continue",settlement,"Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/ContinueButton.png",new Vector2(250,112),new Vector2(0,-199));
                var caption = Rect("Caption",button.transform,new Vector2(230,85),new Vector2(0,1)).gameObject.AddComponent<Text>();
                caption.font = time.font; caption.text = "Continue"; caption.fontSize = 47; caption.color = Color.white; caption.alignment = TextAnchor.MiddleCenter; caption.raycastTarget = false;
                var outline = caption.gameObject.AddComponent<Outline>(); outline.effectColor = new Color32(0,88,9,255); outline.effectDistance = new Vector2(2,-2);
                var binding = new SerializedObject(view);
                binding.FindProperty("content").objectReferenceValue = content;
                binding.FindProperty("backdrop").objectReferenceValue = dim.rectTransform;
                binding.FindProperty("celebration").objectReferenceValue = logo;
                binding.FindProperty("settlement").objectReferenceValue = settlement;
                binding.FindProperty("time").objectReferenceValue = time;
                binding.FindProperty("advance").objectReferenceValue = advance;
                binding.FindProperty("continueButton").objectReferenceValue = Button(button);
                var stars = binding.FindProperty("stars"); stars.arraySize = 3;
                stars.GetArrayElementAtIndex(0).objectReferenceValue = left; stars.GetArrayElementAtIndex(1).objectReferenceValue = center; stars.GetArrayElementAtIndex(2).objectReferenceValue = right;
                binding.ApplyModifiedPropertiesWithoutUndo(); settlement.gameObject.SetActive(false); root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root,Path);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
            var profile = AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report = UiPrefabValidator.Validate(Path,profile,UiPrefabKind.Popup);
            if (!report.IsValid) throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("VICTORY_POPUP_BUILD_OK " + report.ToMultilineString());
        }
    }
}
