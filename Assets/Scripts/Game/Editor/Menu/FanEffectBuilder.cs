using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt.Editor
{
    public static class FanEffectBuilder
    {
        public const string PrefabPath = "Assets/Resources/Prefabs/UI/Effects/Fan.prefab";
        public static void Build()
        {
            var root = new GameObject("Fan", typeof(RectTransform));
            try
            {
                foreach (var name in new[] { "Wind", "Swirl", "FanBody", "Blade", "Ring" })
                {
                    var path = "Assets/Sprites/UI/Fan/" + name + ".png";
                    AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    var settings = new TextureImporterSettings();
                    importer.ReadTextureSettings(settings);
                    settings.spriteMeshType = SpriteMeshType.FullRect;
                    importer.SetTextureSettings(settings);
                    importer.alphaIsTransparency = true;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.npotScale = TextureImporterNPOTScale.None;
                    importer.maxTextureSize = name == "Swirl" ? 256 : 512;
                    importer.SaveAndReimport();
                    var child = new GameObject(name, typeof(RectTransform), typeof(Image));
                    child.transform.SetParent(root.transform, false);
                    var image = child.GetComponent<Image>();
                    image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                    image.raycastTarget = false;
                    image.preserveAspect = true;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
            AssetDatabase.SaveAssets();
        }
    }
}
