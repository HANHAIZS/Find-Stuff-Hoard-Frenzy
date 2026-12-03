using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ClutterHunt.Editor
{
    // Delivery data only: no supplier scripts, scenes or SpriteRenderer prefabs are imported.
    public static class ThreeLevelImportBuilder
    {
        public const string SourceRoot = "Assets/Art/DesignImports/ThreeLevels/Data/";
        public const string SpriteRoot = "Assets/Sprites/ImportedThreeLevels/";
        [Serializable] public sealed class Manifest { public ArtItem[] items; }
        [Serializable] public sealed class ArtItem
        {
            public string id;
            public int width, height, displayWidth, displayHeight;
            public float pivotX, pivotY;
            public Vector2[] colliderPoints;
        }
        [Serializable] public sealed class DeliveryLevel
        {
            public int level, timeLimitSeconds;
            public string name, backgroundId;
            public float backgroundScale;
            public DeliveryItem[] items;
            public DeliveryOrder[] order;
            public DeliveryCategory[] categories;
        }
        [Serializable] public sealed class DeliveryItem
        {
            public string id;
            public int storageType, index, sortingOrder;
            public float x, y, angle, scaleX, scaleY;
        }
        [Serializable] public sealed class DeliveryOrder { public int type, count; }
        [Serializable] public sealed class DeliveryCategory { public int id; public string name; }

        public static DeliveryLevel ReadSource(int level) => JsonUtility.FromJson<DeliveryLevel>(
            File.ReadAllText(SourceRoot + "Levels/Level_" + level.ToString("00") + ".json"));

        public static LevelDefinition ConvertSource(DeliveryLevel source, Manifest manifest)
        {
            var expected = new[] { 43, 75, 70 };
            if (source == null || source.level < 1 || source.level > 3 || source.items == null ||
                source.items.Length != expected[source.level - 1] || source.order == null || source.categories == null ||
                source.timeLimitSeconds != (source.level == 1 ? 180 : 240) || source.backgroundScale != (source.level == 3 ? 1.15f : 1f))
                throw new InvalidDataException("Unexpected three-level delivery data.");
            var art = manifest.items.ToDictionary(item => item.id);
            var categories = source.categories.ToDictionary(category => category.id, category => category.name);
            var keys = new Dictionary<string, int>(StringComparer.Ordinal);
            var shapes = new List<LevelShape>();
            var placements = new List<LevelPlacement>();
            for (var i = 0; i < source.items.Length; i++)
            {
                var item = source.items[i];
                if (item.index != i || item.sortingOrder != i || item.scaleX == 0 || item.scaleY == 0 ||
                    !art.TryGetValue(item.id, out var image) || image.colliderPoints == null || image.colliderPoints.Length < 3 ||
                    image.width <= 0 || image.height <= 0 || image.displayWidth <= 0 || image.displayHeight <= 0 ||
                    image.pivotX != .5f || image.pivotY != .5f || !categories.ContainsKey(item.storageType))
                    throw new InvalidDataException("Invalid delivery placement " + i);
                // Several instances intentionally use a category different from the manifest default.
                var key = item.id + ":" + item.storageType;
                if (!keys.TryGetValue(key, out var shape))
                {
                    shape = shapes.Count; keys.Add(key, shape);
                    shapes.Add(new LevelShape { sprite = item.id, category = item.storageType,
                        displaySize = new Vector2(image.displayWidth, image.displayHeight), outline = image.colliderPoints });
                }
                // These five current visual sizes were approved after the original import.
                // Convert their raw-canvas scales into authored display-canvas units so that
                // fixing SpriteSize does not shrink them again, and their click contours align.
                var sizeCorrection = source.level == 1 && (i == 17 || i == 36) ? .22f :
                    source.level == 1 && i == 40 ? .25f :
                    source.level == 2 && (i == 71 || i == 73) ? .25f : 1f;
                var scale = new Vector2(item.scaleX, item.scaleY);
                if(sizeCorrection != 1f)
                    scale = Vector2.Scale(scale * sizeCorrection, new Vector2((float)image.width/image.displayWidth, (float)image.height/image.displayHeight));
                placements.Add(new LevelPlacement { shape = shape, position = new Vector2(item.x, item.y),
                    scale = scale, angle = item.angle });
            }
            var definition = new LevelDefinition {
                title = source.name, timeLimitSeconds = source.timeLimitSeconds, fitArtwork = true,
                artworkSize = new Vector2(1254, 1254), backgroundScale = source.backgroundScale,
                coverageThreshold = .05f, tapToUnlockExtras = false,
                // Select preserves sequence and repeated categories; never GroupBy the orders.
                orders = source.order.Select(order => new LevelOrder { category = order.type,
                    label = LevelCategoryNames.English(categories[order.type]), target = order.count }).ToArray(),
                placements = placements.ToArray(), shapes = shapes.ToArray()
            };
            var actual = definition.placements.GroupBy(item => definition.shapes[item.shape].category).ToDictionary(g => g.Key, g => g.Count());
            var required = definition.orders.GroupBy(order => order.category).ToDictionary(g => g.Key, g => g.Sum(order => order.target));
            if (actual.Count != required.Count || actual.Any(pair => !required.TryGetValue(pair.Key, out var count) || count != pair.Value))
                throw new InvalidDataException("Delivery orders do not match instance storageType quantities.");
            return definition;
        }

        [MenuItem("Clutter Hunt/Levels/Import New Three Levels")]
        public static void BuildMenu() { Debug.Log(Build()); }

        public static string Build()
        {
            GameplaySceneMigration.RequireSavedEditor();
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(SourceRoot + "ArtManifest.json"));
            // Validate the entire conversion and all old identities before mutating any presentation.
            var sources = Enumerable.Range(1, 3).Select(ReadSource).ToArray();
            var definitions = sources.Select(source => ConvertSource(source, manifest)).ToArray();
            var legacy = Enumerable.Range(1, 7).Select(n => AssetDatabase.LoadAssetAtPath<LevelPresentation>(
                "Assets/Resources/Levels/Presentations/Level" + n.ToString("00") + ".asset")).ToArray();
            for (var i = 0; i < legacy.Length; i++)
                if (legacy[i] == null || (legacy[i].levelId != i + 1 && legacy[i].levelId != i + 5))
                    throw new InvalidDataException("Unexpected original presentation identity: " + (i + 1));
            foreach (var image in manifest.items) ImportSprite(SpriteRoot + "Items/" + image.id + ".png");
            foreach (var source in sources) ImportSprite(SpriteRoot + "Backgrounds/" + source.backgroundId + ".png");
            for (var i = 0; i < 3; i++)
            {
                var number = i + 1;
                var path = "Assets/Resources/Levels/NewLevel" + number.ToString("00") + ".bytes";
                var json = JsonUtility.ToJson(definitions[i]);
                if (!File.Exists(path) || JsonUtility.ToJson(EncryptedLevelReader.Read(File.ReadAllBytes(path))) != json)
                    File.WriteAllBytes(path, Encode(definitions[i]));
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var presentationPath = GameplaySceneMigration.PresentationPath(number);
                var presentation = AssetDatabase.LoadAssetAtPath<LevelPresentation>(presentationPath);
                if (presentation == null) { presentation = ScriptableObject.CreateInstance<LevelPresentation>(); AssetDatabase.CreateAsset(presentation, presentationPath); }
                presentation.levelId = number; presentation.nextLevel = number + 1; presentation.horizontalRoom = true;
                presentation.encryptedLevel = AssetDatabase.LoadAssetAtPath<TextAsset>(path);
                presentation.background = AssetDatabase.LoadAssetAtPath<Sprite>(SpriteRoot + "Backgrounds/" + sources[i].backgroundId + ".png");
                presentation.itemSprites = definitions[i].shapes.Select(shape => shape.sprite).Distinct()
                    .Select(id => AssetDatabase.LoadAssetAtPath<Sprite>(SpriteRoot + "Items/" + id + ".png")).ToArray();
                presentation.backgroundExtension = null;
                presentation.Validate(number); EditorUtility.SetDirty(presentation);
            }
            for (var i = 0; i < legacy.Length; i++)
            {
                legacy[i].levelId = i + 5; legacy[i].nextLevel = i + 5 == LevelCatalog.Count ? 0 : i + 6;
                legacy[i].Validate(i + 5); EditorUtility.SetDirty(legacy[i]);
            }
            var catalog = AssetDatabase.LoadAssetAtPath<LevelPresentationCatalog>(GameplaySceneMigration.CatalogPath);
            if (catalog == null) throw new InvalidDataException("Missing original light catalog.");
            catalog.entries = Enumerable.Range(1, LevelCatalog.Count).Select(n => new LevelPresentationCatalog.Entry {
                levelId = n, resourceKey = GameplaySceneMigration.PresentationPath(n).Replace("Assets/Resources/", "").Replace(".asset", "")
            }).ToArray();
            catalog.Validate(); EditorUtility.SetDirty(catalog); AssetDatabase.SaveAssets();
            return GameplaySceneMigration.ValidateExport();
        }

        private static void ImportSprite(string path)
        {
            if (!File.Exists(path)) throw new FileNotFoundException("Delivery Sprite missing", path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = 100; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
            importer.filterMode = FilterMode.Bilinear; importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None; importer.isReadable = false;
            // Supplier platform overrides must not silently shrink these delivered images.
            foreach (var platform in new[] { "iPhone", "Android", "Standalone" }) importer.ClearPlatformTextureSettings(platform);
            importer.SaveAndReimport();
        }

        private static byte[] Encode(LevelDefinition definition)
        {
            var field = typeof(EncryptedLevelReader).GetField("KeyMaterial", BindingFlags.Static | BindingFlags.NonPublic);
            var key = System.Convert.FromBase64String((string)field.GetRawConstantValue());
            var json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(definition));
            try
            {
                using (var aes = Aes.Create())
                {
                    aes.Key = key.Take(32).ToArray(); aes.GenerateIV(); aes.Mode = CipherMode.CBC; aes.Padding = PaddingMode.PKCS7;
                    byte[] encrypted; using (var encryptor = aes.CreateEncryptor()) encrypted = encryptor.TransformFinalBlock(json, 0, json.Length);
                    var signed = new byte[] { (byte)'C', (byte)'H', (byte)'L', 1 }.Concat(aes.IV).Concat(encrypted).ToArray();
                    using (var hmac = new HMACSHA256(key.Skip(32).Take(32).ToArray())) return signed.Concat(hmac.ComputeHash(signed)).ToArray();
                }
            }
            finally { Array.Clear(json, 0, json.Length); Array.Clear(key, 0, key.Length); }
        }
    }
}
