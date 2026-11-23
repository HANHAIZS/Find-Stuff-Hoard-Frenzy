using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt.Editor
{
    public static class LevelCategoryToastBuilder
    {
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            const string art = "Assets/Sprites/UI/LevelStorage/CategoryToastPanel.png";
            const string path = "Assets/Resources/Prefabs/UI/Toasts/LevelCategoryToast.prefab";
            AssetDatabase.ImportAsset(art, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(art);
            var source = new Texture2D(2, 2);
            ImageConversion.LoadImage(source, System.IO.File.ReadAllBytes(art));
            // Import a tight Sprite rect without rewriting generated pixels. Ignore stray alpha outside the main frame.
            var pixels = source.GetPixels32(); var bottom = source.height; var top = 0;
            for (var y = 0; y < source.height; y++)
            {
                var opaque = 0;
                for (var x = 0; x < source.width; x++) if (pixels[y * source.width + x].a > 128) opaque++;
                if (opaque < source.width * .15f) continue;
                bottom = Mathf.Min(bottom, y); top = Mathf.Max(top, y);
            }
            bottom = Mathf.Max(0, bottom - 6); top = Mathf.Min(source.height, top + 7);
            var spriteRect = new Rect(0, bottom, source.width, top - bottom);
            UnityEngine.Object.DestroyImmediate(source);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 4096;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.spritesheet = new[] { new SpriteMetaData { name = "CategoryToastPanel", rect = spriteRect,
                alignment = (int)SpriteAlignment.Center, pivot = new Vector2(.5f, .5f), border = new Vector4(180, 180, 180, 180) } };
            importer.SaveAndReimport();
            var sprite = AssetDatabase.LoadAllAssetsAtPath(art).OfType<Sprite>().Single();
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            if (font == null) throw new InvalidOperationException("MikadoBlack font is missing.");
            var root = new GameObject("Level Category Toast", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(LevelCategoryToastView));
            try
            {
                var rect = (RectTransform)root.transform; rect.sizeDelta = new Vector2(180, 52);
                var group = root.GetComponent<CanvasGroup>(); group.interactable = false; group.blocksRaycasts = false;
                var panel = root.GetComponent<Image>(); panel.sprite = sprite; panel.type = Image.Type.Sliced;
                panel.pixelsPerUnitMultiplier = spriteRect.height / 52f; panel.raycastTarget = false;
                var label = new GameObject("Category Name", typeof(RectTransform), typeof(Text)); label.transform.SetParent(root.transform, false);
                var caption = label.GetComponent<Text>(); var textRect = caption.rectTransform;
                textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.sizeDelta = new Vector2(-32, -12);
                caption.font = font; caption.fontSize = 24; caption.color = new Color32(18, 59, 120, 255);
                caption.alignment = TextAnchor.MiddleCenter; caption.raycastTarget = false;
                caption.resizeTextForBestFit = true; caption.resizeTextMinSize = 18; caption.resizeTextMaxSize = 24;
                caption.horizontalOverflow = HorizontalWrapMode.Wrap; caption.verticalOverflow = VerticalWrapMode.Truncate;
                caption.supportRichText = false;
                var serialized = new SerializedObject(root.GetComponent<LevelCategoryToastView>());
                serialized.FindProperty("caption").objectReferenceValue = caption; serialized.ApplyModifiedPropertiesWithoutUndo();
                root.SetActive(false);
                System.IO.Directory.CreateDirectory("Assets/Resources/Prefabs/UI/Toasts");
                PrefabUtility.SaveAsPrefabAsset(root, path);
                AssetDatabase.SaveAssets();
                Debug.Log("Built compact category toast: " + path + " (112–240 x 52 at runtime)");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
