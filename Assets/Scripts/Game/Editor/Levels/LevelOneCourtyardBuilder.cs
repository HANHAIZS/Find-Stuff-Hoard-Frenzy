using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClutterHunt.Editor
{
    // Project-owned authoring recipe. Runtime still consumes only the authenticated level asset.
    public static class LevelOneCourtyardBuilder
    {
        public const string BackgroundPath = "Assets/Sprites/Level01/Courtyard.png";
        public const string CushionPath = "Assets/Sprites/Level01/CourtyardItems/CourtyardCushion.png";
        private const string LevelPath = "Assets/Levels/Level01.bytes";
        private const string ScenePath = "Assets/Scenes/Level01.unity";
        private struct Item
        {
            public int category; public string path; public float u, v, width, angle;
            public Item(int category, string path, float u, float v, float width, float angle = 0f)
            { this.category = category; this.path = path; this.u = u; this.v = v; this.width = width; this.angle = angle; }
        }
        private static Item Existing(int category, int level, string id, float u, float v, float width, float angle = 0f)
            => new Item(category, "Assets/Sprites/Level" + level.ToString("00") + "/Items/" + id + ".png", u, v, width, angle);
        private static Item[] Recipe() => new[]
        {
            // Back cushions are painted before the straw hat in front of them.
            Existing(200,6,"200-7", .16f,.355f,100f,-5f),
            Existing(200,6,"200-9", .26f,.351f,92f),
            Existing(11,4,"11-2", .17f,.40f,128f,-3f),
            Existing(59,6,"59-11", .815f,.267f,55f),
            Existing(5,4,"5-2", .74f,.263f,42f),
            Existing(4,4,"4-3", .87f,.265f,60f,-7f),
            Existing(59,6,"59-10", .373f,.294f,56f,-3f),
            Existing(236,7,"236-1", .54f,.345f,112f),
            Existing(200,6,"200-8", .685f,.403f,125f,-8f),
            Existing(5,3,"5-5", .844f,.407f,48f,2f),
            Existing(5,4,"5-1", .17f,.479f,49f,-4f),
            Existing(236,7,"236-4", .387f,.468f,60f,8f),
            Existing(11,4,"11-1", .585f,.467f,114f,-12f),
            Existing(4,6,"4-2", .235f,.535f,88f,12f),
            Existing(236,7,"236-5", .665f,.535f,85f,-10f),
            Existing(4,4,"4-6", .825f,.527f,79f,-8f),
            Existing(59,6,"59-14", .405f,.568f,76f,-8f),
            Existing(5,4,"5-4", .572f,.601f,47f,3f),
            Existing(59,6,"59-13", .81f,.62f,52f,8f),
            Existing(11,4,"11-3", .18f,.652f,119f,5f),
            Existing(4,3,"4-7", .422f,.66f,83f,-12f),
            new Item(200,CushionPath,.18f,.737f,129f,-8f),
            Existing(11,2,"11-4", .615f,.723f,146f,7f),
            Existing(236,7,"236-6", .855f,.707f,79f,-12f)
        };

        [MenuItem("Clutter Hunt/Build Courtyard First Level")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before building the courtyard.");
            if (Enumerable.Range(0,UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i=>UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save existing scene changes before building the courtyard.");
            ImportOwnedSprite(BackgroundPath);
            ImportOwnedSprite(CushionPath);
            var background = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            var items = Recipe();
            var sprites = items.Select(item => AssetDatabase.LoadAssetAtPath<Sprite>(item.path)).ToArray();
            if (sprites.Any(sprite => sprite == null)) throw new InvalidOperationException("Missing courtyard Sprite reference.");
            var definition = new LevelDefinition
            {
                title = "Courtyard Cleanup", coverageThreshold = 0f, tapToUnlockExtras = false,
                orders = new[] {
                    new LevelOrder { category=59,label="Paper Cups",target=4 },
                    new LevelOrder { category=11,label="Hats",target=4 },
                    new LevelOrder { category=236,label="Balls",target=4 },
                    new LevelOrder { category=5,label="Drink Cans",target=4 },
                    new LevelOrder { category=4,label="Snack Bags",target=4 },
                    new LevelOrder { category=200,label="Cushions",target=4 }
                },
                shapes = new LevelShape[items.Length], placements = new LevelPlacement[items.Length]
            };
            var spriteUtility = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.Sprites.SpriteUtility");
            var generate = spriteUtility.GetMethod("GenerateOutline", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (var i = 0; i < items.Length; i++)
            {
                var item = items[i]; var sprite = sprites[i];
                // Decode separate readable pixels in memory; never modify shared import settings.
                var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                try
                {
                    if (!ImageConversion.LoadImage(texture, File.ReadAllBytes(item.path))) throw new InvalidDataException(item.path);
                    var args = new object[] { texture, new Rect(0,0,texture.width,texture.height), .5f, (byte)32, true, null };
                    generate.Invoke(null,args);
                    var outlines = (Vector2[][])args[5];
                    if (outlines == null || outlines.Length == 0 || outlines.Any(p => p.Length < 3)) throw new InvalidDataException("Invalid alpha outline: " + item.path);
                    var pixels=texture.GetPixels32();var minX=texture.width;var maxX=-1;
                    for(var y=0;y<texture.height;y++)for(var x=0;x<texture.width;x++)if(pixels[y*texture.width+x].a>=32){minX=Math.Min(minX,x);maxX=Math.Max(maxX,x);}
                    var scale=item.width/(maxX-minX+1f);
                    definition.shapes[i] = new LevelShape { sprite=sprite.name,category=item.category,rings=outlines.Select(p=>new LevelRing{points=p}).ToArray() };
                    definition.placements[i] = new LevelPlacement {
                        shape=i,position=new Vector2((item.u-.5f)*background.rect.width,(.5f-item.v)*background.rect.height),
                        scale=Vector2.one*scale,angle=item.angle
                    };
                }
                finally { UnityEngine.Object.DestroyImmediate(texture); }
            }
            var bytes = Encode(definition);
            var verified = EncryptedLevelReader.Read(bytes);
            if (verified.placements.Length != 24 || verified.orders.Length != 6 || verified.orders.Any(order=>order.target!=4))
                throw new InvalidOperationException("Invalid courtyard counts.");
            File.WriteAllBytes(LevelPath,bytes);
            AssetDatabase.ImportAsset(LevelPath,ImportAssetOptions.ForceSynchronousImport);
            var scene=EditorSceneManager.OpenScene(ScenePath);
            var view=scene.GetRootGameObjects().SelectMany(root=>root.GetComponentsInChildren<FirstLevelView>(true)).Single();
            var serialized=new SerializedObject(view);
            serialized.FindProperty("study").objectReferenceValue=background;
            serialized.FindProperty("horizontalRoom").boolValue=false;
            serialized.FindProperty("encryptedLevel").objectReferenceValue=AssetDatabase.LoadAssetAtPath<TextAsset>(LevelPath);
            var references=serialized.FindProperty("itemSprites");references.arraySize=sprites.Length;
            for(var i=0;i<sprites.Length;i++)references.GetArrayElementAtIndex(i).objectReferenceValue=sprites[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("COURTYARD_LEVEL01_BUILT items=24 categories=6 opening=Paper Cups,Hats,Balls");
        }

        private static void ImportOwnedSprite(string path)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.spritePixelsPerUnit=100f;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
            importer.npotScale=TextureImporterNPOTScale.None;importer.isReadable=false;importer.SaveAndReimport();
        }
        private static byte[] Encode(LevelDefinition definition)
        {
            var field=typeof(EncryptedLevelReader).GetField("KeyMaterial",BindingFlags.Static|BindingFlags.NonPublic);
            var key=Convert.FromBase64String((string)field.GetRawConstantValue());
            var json=Encoding.UTF8.GetBytes(JsonUtility.ToJson(definition));
            try
            {
                using(var aes=Aes.Create())
                {
                    aes.Key=key.Take(32).ToArray();aes.GenerateIV();aes.Mode=CipherMode.CBC;aes.Padding=PaddingMode.PKCS7;
                    byte[] encrypted;using(var encryptor=aes.CreateEncryptor())encrypted=encryptor.TransformFinalBlock(json,0,json.Length);
                    var signed=new byte[]{(byte)'C',(byte)'H',(byte)'L',1}.Concat(aes.IV).Concat(encrypted).ToArray();
                    using(var hmac=new HMACSHA256(key.Skip(32).Take(32).ToArray()))return signed.Concat(hmac.ComputeHash(signed)).ToArray();
                }
            }
            finally { Array.Clear(json,0,json.Length);Array.Clear(key,0,key.Length); }
        }
    }
}
