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
        private struct Item
        {
            public int category; public string path; public float u, v, width, angle;
            public Item(int category, string path, float u, float v, float width, float angle = 0f)
            { this.category = category; this.path = path; this.u = u; this.v = v; this.width = width; this.angle = angle; }
        }
        private static Item Existing(int category, int level, string id, float u, float v, float width, float angle = 0f)
            => new Item(category, "Assets/Sprites/Level" + level.ToString("00") + "/Items/" + id + ".png", u, v, width, angle);
        // Approved lower alpha-bound contacts in 965×1630 background pixels (top-left origin).
        private static Item On(int category, int level, string id, float x, float y, float width, float angle=0f)
            => Existing(category,level,id,x/965f,y/1630f,width,angle);
        private static Item[] Recipe() => new[]
        {
            On(103,3,"24-4",384,953,310,8), // table
            On(103,1,"103-2",456,845,275,-22), // table
            On(103,1,"103-6",630,803,265,16), // table
            On(103,3,"24-1",348,899,250,-10), // table
            On(103,1,"103-3",575,1188,160,0), // chair
            On(100,1,"100-1",210,917,145,-10), // table
            On(100,1,"100-2",702,761,140,10), // table
            On(100,1,"100-3",498,821,145,-12), // table
            On(100,4,"4-3",576,611,140,8), // table
            On(100,1,"100-6",641,1116,105,8), // chair
            On(102,1,"102-1",660,743,320,-6), // table
            On(102,1,"102-2",708,773,185,8), // table
            On(102,1,"102-3",546,683,110,-12), // table
            On(102,1,"102-5",318,1001,165,-5), // table
            On(102,1,"102-6",588,845,210,-10), // table
            On(422,1,"422-3",402,863,270,8), // table
            On(422,1,"422-4",312,953,250,-8), // table
            On(422,1,"422-5",708,791,200,4), // table
            On(422,1,"422-2",264,899,220,-15), // table
            On(422,3,"17-1",366,1031,210,-5), // table
            On(236,7,"236-4",300,779,110,13), // table
            On(236,7,"236-5",738,725,125,-9), // table
            On(236,7,"236-1",380,1270,140,-5), // floor
            On(236,7,"236-6",385,1410,115,-12), // floor
        };

        [MenuItem("Clutter Hunt/Build Courtyard First Level")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before building the courtyard.");
            if (Enumerable.Range(0,UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i=>UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save existing scene changes before building the courtyard.");
            ImportOwnedSprite(BackgroundPath);
            var background = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
            var items = Recipe();
            foreach (var path in items.Select(item => item.path).Distinct().Where(path => path.Contains("/Level01/CourtyardItems/")))
                ImportOwnedSprite(path);
            var sprites = items.Select(item => AssetDatabase.LoadAssetAtPath<Sprite>(item.path)).ToArray();
            if (sprites.Any(sprite => sprite == null)) throw new InvalidOperationException("Missing courtyard Sprite reference.");
            var definition = new LevelDefinition
            {
                title = "Courtyard Cleanup", coverageThreshold = 0f, tapToUnlockExtras = false,
                orders = new[] {
                    new LevelOrder { category=422,label="Books",target=5 },
                    new LevelOrder { category=103,label="Clothes",target=5 },
                    new LevelOrder { category=236,label="Balls",target=4 },
                    new LevelOrder { category=102,label="Electronics",target=5 },
                    new LevelOrder { category=100,label="Snacks",target=5 }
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
                    // Match the approved native preview's alpha-outline width, not the texture canvas.
                    var points=outlines.SelectMany(r=>r).ToArray();
                    var scale=item.width/(points.Max(p=>p.x)-points.Min(p=>p.x)+1f);
                    definition.shapes[i] = new LevelShape { sprite=sprite.name,category=item.category,rings=outlines.Select(p=>new LevelRing{points=p}).ToArray() };
                    var minimum=Vector2.positiveInfinity;var maximum=Vector2.negativeInfinity;
                    var rotation=Quaternion.Euler(0,0,item.angle);
                    foreach(var ring in outlines)foreach(var point in ring)
                    {
                        var transformed=(Vector2)(rotation*(point*scale));
                        minimum=Vector2.Min(minimum,transformed);maximum=Vector2.Max(maximum,transformed);
                    }
                    var contact=new Vector2((item.u-.5f)*background.rect.width,(.5f-item.v)*background.rect.height);
                    definition.placements[i] = new LevelPlacement {
                        shape=i,position=contact-new Vector2((minimum.x+maximum.x)*.5f,minimum.y),
                        scale=Vector2.one*scale,angle=item.angle
                    };
                }
                finally { UnityEngine.Object.DestroyImmediate(texture); }
            }
            var bytes = Encode(definition);
            var verified = EncryptedLevelReader.Read(bytes);
            if (verified.placements.Length != 24 || verified.orders.Length != 5 || verified.orders.Any(order=>order.target!=(order.category==236?4:5)))
                throw new InvalidOperationException("Invalid courtyard counts.");
            if(!File.Exists(LevelPath)||JsonUtility.ToJson(EncryptedLevelReader.Read(File.ReadAllBytes(LevelPath)))!=JsonUtility.ToJson(verified))
                File.WriteAllBytes(LevelPath,bytes);
            AssetDatabase.ImportAsset(LevelPath,ImportAssetOptions.ForceSynchronousImport);
            var presentation=AssetDatabase.LoadAssetAtPath<LevelPresentation>(GameplaySceneMigration.PresentationPath(5));
            if(presentation==null)throw new InvalidOperationException("Export level presentations before rebuilding the courtyard.");
            presentation.levelId=5;presentation.background=background;presentation.horizontalRoom=false;presentation.nextLevel=6;
            presentation.encryptedLevel=AssetDatabase.LoadAssetAtPath<TextAsset>(LevelPath);presentation.itemSprites=sprites.Distinct().ToArray();
            presentation.Validate(5);EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssets();
            Debug.Log("COURTYARD_LEVEL01_BUILT items=24 categories=5 opening=Books,Clothes,Balls");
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
