using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt.Editor
{
    public static class LevelQuitPopupBuilder
    {
        public const string PopupPath = "Assets/Resources/Prefabs/UI/Popups/LevelQuitPopup.prefab";
        private const string ArtRoot = "Assets/Sprites/UI/LevelQuit/";
        private static Sprite Shared(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Settings/" + name + ".png");
        private static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 position)
        {
            var r = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent, false);r.sizeDelta = size;r.anchoredPosition = position;return r;
        }
        private static Image Picture(string name, Transform parent, Sprite sprite, Vector2 size, Vector2 position)
        {
            var image = Rect(name, parent, size, position).gameObject.AddComponent<Image>();
            image.sprite = sprite;image.preserveAspect = sprite != null;image.raycastTarget = false;return image;
        }
        private static Text Label(string name, Transform parent, string caption, int fontSize, Vector2 size, Vector2 position, Color ink)
        {
            var t = Rect(name, parent, size, position).gameObject.AddComponent<Text>();
            t.font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            t.text = caption;t.fontSize = fontSize;t.alignment = TextAnchor.MiddleCenter;
            t.color = ink;t.raycastTarget = false;t.verticalOverflow = VerticalWrapMode.Overflow;
            var outline = t.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(0, 33, 105, 255);outline.effectDistance = new Vector2(2.2f, -2.2f);return t;
        }
        private static Button Button(Image image)
        {
            image.raycastTarget = true;var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;colors.highlightedColor = Color.white;colors.pressedColor = new Color(.82f,.82f,.82f,1);
            button.colors = colors;return button;
        }
        [MenuItem("Clutter Hunt/Build Level Quit Popup")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PopupPath) != null)
            {
                PatchRail();AssetDatabase.SaveAssets();return;
            }
            foreach (var name in new[] { "Character", "Heart", "Inset", "QuitButton" })
            {
                var path = ArtRoot + name + ".png";AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing supplied quit art: " + path);
                importer.textureType = TextureImporterType.Sprite;importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;importer.mipmapEnabled = false;importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;importer.maxTextureSize = 2048;importer.SaveAndReimport();
            }
            var profile = AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var root = new GameObject("LevelQuitPopup", typeof(RectTransform), typeof(CanvasGroup));
            ((RectTransform)root.transform).sizeDelta = new Vector2(720, 1560);
            try
            {
                var view = root.AddComponent<LevelQuitPopupView>();
                var dim = Picture("DimBackground", root.transform, null, new Vector2(720,1560), Vector2.zero);
                dim.rectTransform.anchorMin = Vector2.zero;dim.rectTransform.anchorMax = Vector2.one;
                dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
                dim.color = new Color(0,0,0,profile.DimBackgroundAlpha);dim.raycastTarget = true;
                var content = Picture("PopupContent", root.transform, Shared("Background"), new Vector2(620,810), Vector2.zero);
                content.raycastTarget = true;
                var title = Picture("TitleBar", content.transform, Shared("TitleBar"), new Vector2(560,207), new Vector2(0,365));
                Label("Title", title.transform, "Are You Sure?", 58, new Vector2(500,100), new Vector2(0,2), Color.white);
                Label("Message", content.transform, "You will lose :", 46, new Vector2(530,70), new Vector2(0,210), Color.white);
                var inset = Picture("Inset", content.transform, AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+"Inset.png"), new Vector2(520,337), new Vector2(0,-5));
                Picture("Character", inset.transform, AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+"Character.png"), new Vector2(275,310), new Vector2(-116,-5));
                Picture("Heart", inset.transform, AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+"Heart.png"), new Vector2(205,210), new Vector2(108,-18));
                var quit = Picture("Quit", content.transform, AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+"QuitButton.png"), new Vector2(370,164), new Vector2(0,-278));
                var caption = Label("Caption", quit.transform, "Quit", 76, new Vector2(320,108), new Vector2(0,3), new Color32(255,239,194,255));
                caption.GetComponent<Outline>().effectColor = new Color32(109,13,0,255);
                var close = Picture("Close", content.transform, Shared("Close"), new Vector2(100,103), new Vector2(288,340));
                var binding = new SerializedObject(view);
                binding.FindProperty("content").objectReferenceValue = content.rectTransform;
                binding.FindProperty("backdrop").objectReferenceValue = dim.rectTransform;
                binding.FindProperty("close").objectReferenceValue = Button(close);
                binding.FindProperty("quit").objectReferenceValue = Button(quit);
                binding.ApplyModifiedPropertiesWithoutUndo();root.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root, PopupPath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            PatchRail();AssetDatabase.SaveAssets();
            var report = UiPrefabValidator.Validate(PopupPath,profile,UiPrefabKind.Popup);
            if (!report.IsValid) throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("LEVEL_QUIT_POPUP_BUILD_OK "+report.ToMultilineString());
        }
        private static void PatchRail()
        {
            const string path = "Assets/Resources/Prefabs/UI/Popups/LevelSettingsPopup.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var image = root.transform.Find("PopupContent/Exit").GetComponent<Image>();
                var button = image.GetComponent<Button>();if (button == null) button = Button(image);
                var binding = new SerializedObject(root.GetComponent<LevelSettingsPopupView>());
                binding.FindProperty("exit").objectReferenceValue = button;binding.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root,path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }
}
