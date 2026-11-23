using System;
using System.IO;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt.Editor
{
    public static class LevelSettingsBuilder
    {
        private const string GearPath = "Assets/Resources/Sprites/UI/LevelSettings/Gear.png";
        private const string ExitPath = "Assets/Sprites/UI/LevelSettings/Exit.png";
        private const string PopupPath = "Assets/Resources/Prefabs/UI/Popups/LevelSettingsPopup.prefab";

        [MenuItem("Clutter Hunt/Build Level Settings")]
        public static void Build()
        {
            foreach (var path in new[] { GearPath, ExitPath })
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }

            var profile = AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>(
                "Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var root = new GameObject("LevelSettingsPopup", typeof(RectTransform), typeof(CanvasGroup));
            try
            {
                ((RectTransform)root.transform).sizeDelta = new Vector2(720, 1560);
                var dim = Picture("DimBackground", root.transform, null, Vector2.zero, new Vector2(720, 1560));
                dim.rectTransform.anchorMin = Vector2.zero;
                dim.rectTransform.anchorMax = Vector2.one;
                dim.rectTransform.offsetMin = dim.rectTransform.offsetMax = Vector2.zero;
                dim.color = new Color(0, 0, 0, profile.DimBackgroundAlpha);
                var rail = Rect("PopupContent", root.transform, Vector2.zero, Vector2.zero);
                var close = Picture("Close", rail, Art(GearPath), Vector2.zero, new Vector2(101, 101));
                var exit = Picture("Exit", rail, Art(ExitPath), new Vector2(-48, 152), new Vector2(126, 126));
                exit.raycastTarget = true;
                var binding = new SerializedObject(root.AddComponent<LevelSettingsPopupView>());
                binding.FindProperty("backdrop").objectReferenceValue = MakeButton(dim);
                binding.FindProperty("rail").objectReferenceValue = rail;
                binding.FindProperty("close").objectReferenceValue = MakeButton(close);
                binding.FindProperty("exit").objectReferenceValue = MakeButton(exit);
                var toggles = binding.FindProperty("toggles");
                var indicators = binding.FindProperty("offIndicators");
                toggles.arraySize = indicators.arraySize = 3;
                var names = new[] { "Music", "Sound", "Haptics" };
                var rows = new[] { 296, 584, 440 };
                for (var i = 0; i < names.Length; i++)
                {
                    var icon = Picture(names[i], rail,
                        Art("Assets/Sprites/UI/MainMenu/Settings/" + names[i] + ".png"),
                        new Vector2(-48, rows[i]), new Vector2(126, 126));
                    toggles.GetArrayElementAtIndex(i).objectReferenceValue = MakeButton(icon);
                    var off = Rect("Off", icon.transform, Vector2.zero, new Vector2(108, 16));
                    off.localRotation = Quaternion.Euler(0, 0, 45);
                    off.gameObject.AddComponent<SettingsOffSlash>().raycastTarget = false;
                    off.gameObject.SetActive(false);
                    indicators.GetArrayElementAtIndex(i).objectReferenceValue = off.gameObject;
                }
                binding.ApplyModifiedPropertiesWithoutUndo();
                root.SetActive(false);
                Directory.CreateDirectory(Path.GetDirectoryName(PopupPath));
                PrefabUtility.SaveAsPrefabAsset(root, PopupPath);
                var report = UiPrefabValidator.Validate(PopupPath, profile, UiPrefabKind.Popup);
                Debug.Log(report.ToMultilineString());
                if (!report.IsValid)
                    throw new InvalidOperationException(report.ToMultilineString());
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static Sprite Art(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

        private static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static Image Picture(string name, Transform parent, Sprite sprite, Vector2 position, Vector2 size)
        {
            var image = Rect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.preserveAspect = sprite != null;
            image.raycastTarget = false;
            return image;
        }

        private static Button MakeButton(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }
    }
}
