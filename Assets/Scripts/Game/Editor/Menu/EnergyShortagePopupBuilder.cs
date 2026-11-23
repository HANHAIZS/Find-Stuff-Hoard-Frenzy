using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class EnergyShortagePopupBuilder
    {
        public const string PopupPath = "Assets/Resources/Prefabs/UI/Popups/EnergyShortagePopup.prefab";
        private const string ArtRoot = "Assets/Sprites/UI/EnergyShortage/";
        private static Sprite Shared(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Settings/" + name + ".png");
        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);r.sizeDelta = size;r.anchoredPosition = position;return r;
        }
        private static void Stretch(RectTransform r)
        { r.anchorMin = Vector2.zero;r.anchorMax = Vector2.one;r.offsetMin = r.offsetMax = Vector2.zero; }
        private static Image Picture(string name, Transform parent, Sprite art, Vector2 size, Vector2 position)
        {
            if (art == null && name != "DimBackground") throw new InvalidOperationException("Missing energy popup Sprite: " + name);
            var image = Rect(name, parent, size, position).gameObject.AddComponent<Image>();
            image.sprite = art;image.preserveAspect = art != null;image.raycastTarget = false;return image;
        }
        private static Text Label(string name, Transform parent, string caption, int fontSize, Vector2 size, Vector2 position, Color ink, Color? outline = null)
        {
            var t = Rect(name, parent, size, position).gameObject.AddComponent<Text>();
            t.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            t.text = caption;t.fontSize = fontSize;t.alignment = TextAnchor.MiddleCenter;t.color = ink;
            t.raycastTarget = false;t.verticalOverflow = VerticalWrapMode.Overflow;
            if (outline.HasValue)
            {
                var edge = t.gameObject.AddComponent<Outline>();edge.effectColor = outline.Value;edge.effectDistance = new Vector2(2.5f,-2.5f);
            }
            return t;
        }
        private static Button Button(Image image)
        {
            image.raycastTarget = true;var button = image.gameObject.AddComponent<Button>();button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;colors.highlightedColor = Color.white;colors.pressedColor = new Color(.82f,.88f,.72f,1f);
            button.colors = colors;return button;
        }
        [MenuItem("Clutter Hunt/Build Energy Shortage Popup")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PopupPath) != null)
                throw new InvalidOperationException("Energy popup already exists; edit it in place.");
            foreach (var name in new[] { "ZeroHeart", "Clock", "TimerSlot" })
            {
                var path = ArtRoot + name + ".png";AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing supplied energy art: " + path);
                importer.textureType = TextureImporterType.Sprite;importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;importer.mipmapEnabled = false;importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;importer.maxTextureSize = 1024;importer.SaveAndReimport();
            }
            var profile = AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            if (profile == null) throw new InvalidOperationException("UI convention profile missing.");
            var root = new GameObject("EnergyShortagePopup", typeof(RectTransform), typeof(CanvasGroup));Stretch((RectTransform)root.transform);
            try
            {
                var view = root.AddComponent<EnergyShortagePopupView>();
                var dim = Picture("DimBackground", root.transform, null, Vector2.zero, Vector2.zero);Stretch(dim.rectTransform);
                dim.color = new Color(0,0,0,profile.DimBackgroundAlpha);dim.raycastTarget = true;
                var content = Picture("PopupContent", root.transform, Shared("Background"), new Vector2(620,810), Vector2.down * 12);content.raycastTarget = true;
                var title = Picture("TitleBar", content.transform, Shared("TitleBar"), new Vector2(560,207), new Vector2(0,365));
                Label("Title", title.transform, "Setting", 58, new Vector2(490,105), new Vector2(0,2), Color.white, new Color32(0,33,105,255));
                var inset = Picture("Inset", content.transform, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/LevelQuit/Inset.png"), new Vector2(520,390), new Vector2(0,5));
                inset.preserveAspect = false;
                Picture("ZeroHeart", inset.transform, AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "ZeroHeart.png"), new Vector2(280,251), new Vector2(0,53));
                Label("Message", inset.transform, "Time to next life!", 45, new Vector2(495,68), new Vector2(0,-95), new Color32(157,88,25,255));
                var timer = Picture("Timer", inset.transform, AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "TimerSlot.png"), new Vector2(210,66), new Vector2(8,-151));
                Label("Value", timer.transform, "15:00", 39, new Vector2(154,58), new Vector2(19,0), Color.white);
                Picture("Clock", inset.transform, AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + "Clock.png"), new Vector2(69,82), new Vector2(-82,-151));
                var buy = Picture("Buy", content.transform, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/ContinueButton.png"), new Vector2(370,167), new Vector2(0,-282));
                Picture("Coin", buy.transform, AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Wallet/Coins.png"), new Vector2(103,103), new Vector2(-103,1));
                Label("Price", buy.transform, "900", 78, new Vector2(209,111), new Vector2(38,3), Color.white, new Color32(0,101,0,255));
                var close = Picture("Close", content.transform, Shared("Close"), new Vector2(100,103), new Vector2(288,340));
                var binding = new SerializedObject(view);binding.FindProperty("content").objectReferenceValue = content.rectTransform;
                binding.FindProperty("backdrop").objectReferenceValue = dim.rectTransform;binding.FindProperty("close").objectReferenceValue = Button(close);
                binding.FindProperty("buy").objectReferenceValue = Button(buy);binding.ApplyModifiedPropertiesWithoutUndo();
                root.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root,PopupPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
            var report = UiPrefabValidator.Validate(PopupPath,profile,UiPrefabKind.Popup);
            if (!report.IsValid) throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("ENERGY_SHORTAGE_POPUP_BUILD_OK " + report.ToMultilineString());
        }
    }
}
