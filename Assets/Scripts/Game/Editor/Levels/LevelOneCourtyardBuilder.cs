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
        private static Item Pose(int category, string name, float u, float v, float width, float angle = 0f)
            => new Item(category, "Assets/Sprites/Level01/CourtyardItems/" + name + ".png", u, v, width, angle);
        // u/v anchor the lower opaque bounds. Validate the real lower contour against its support plane.
        private static Item On(int category, int level, string id, float x, float y, float width, float angle=0f)
            => Existing(category,level,id,x/910f,y/1728f,width,angle);
        private static Item OnPose(int category, string name, float x, float y, float width, float angle=0f)
            => Pose(category,name,x/910f,y/1728f,width,angle);
        private static Item[] Recipe() => new[]
        {
            // Bench seat only. Every opaque lower edge stays above its front lip.
            On(200,6,"200-9",250,715,135,-8),
            On(200,6,"200-8",335,710,170,10),
            new Item(200,CushionPath,210f/910f,787f/1728f,145f,12f),
            // Floor pile. Keep silhouettes left of the chest's vertical sides.
            On(200,6,"200-8",410,1110,240,-18),
            new Item(200,CushionPath,500f/910f,1180f/1728f,165f,-10f),
            On(200,6,"200-8",390,1195,225,25),
            On(4,4,"4-6",280,775,75,-12), // bench
            On(4,6,"4-2",360,1160,100,20),
            On(4,4,"4-3",470,1300,98,-16),
            On(4,4,"4-4",430,1040,85,20),
            On(4,3,"4-7",370,1240,92,-18),
            On(11,4,"11-2",280,755,125,-5), // bench
            On(11,4,"11-3",390,710,105,10), // bench
            // Actual ellipse of the tabletop, clear of its hanging cloth.
            On(4,4,"4-3",810,553,64,-13),
            OnPose(5,"RedCanLying",730,557,90,-8),
            On(5,3,"5-5",800,540,48,2),
            On(59,6,"59-11",650,548,56,3),
            OnPose(5,"BlueCanLying",285,930,100,10),
            OnPose(5,"RedCanLying",455,1240,105,25),
            OnPose(5,"GreenCanLying",335,1245,105,-25),
            OnPose(5,"BrownCanLying",725,1105,105,18), // chest lid only
            On(11,2,"11-4",625,1000,130,7),
            On(11,4,"11-2",210,1160,100,-10),
            On(11,4,"11-1",490,1290,150,-10),
            On(11,4,"11-5",345,1390,125,-6),
            On(59,6,"59-14",415,970,95,12),
            On(59,6,"59-11",350,1080,65,-8),
            On(59,6,"59-11",425,1270,70,-5),
            OnPose(59,"WhiteCupLying",400,1210,95,-22),
            On(59,6,"59-10",530,1380,65,5),
            // Balls: three on paving and one on the chest; all remain on top for the guide.
            On(236,7,"236-1",215,1020,110,-5),
            On(236,7,"236-4",235,1390,85,13),
            On(236,7,"236-5",795,1125,95,-9),
            On(236,7,"236-6",615,1395,90,-12)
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
            foreach (var path in items.Select(item => item.path).Distinct().Where(path => path.Contains("/Level01/CourtyardItems/")))
                ImportOwnedSprite(path);
            var sprites = items.Select(item => AssetDatabase.LoadAssetAtPath<Sprite>(item.path)).ToArray();
            if (sprites.Any(sprite => sprite == null)) throw new InvalidOperationException("Missing courtyard Sprite reference.");
            var definition = new LevelDefinition
            {
                title = "Courtyard Cleanup", coverageThreshold = 0f, tapToUnlockExtras = false,
                orders = new[] {
                    new LevelOrder { category=59,label="Paper Cups",target=6 },
                    new LevelOrder { category=11,label="Hats",target=6 },
                    new LevelOrder { category=236,label="Balls",target=4 },
                    new LevelOrder { category=5,label="Drink Cans",target=6 },
                    new LevelOrder { category=4,label="Snack Bags",target=6 },
                    new LevelOrder { category=200,label="Cushions",target=6 }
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
            if (verified.placements.Length != 34 || verified.orders.Length != 6 || verified.orders.Any(order=>order.target!=(order.category==236?4:6)))
                throw new InvalidOperationException("Invalid courtyard counts.");
            if(!File.Exists(LevelPath)||JsonUtility.ToJson(EncryptedLevelReader.Read(File.ReadAllBytes(LevelPath)))!=JsonUtility.ToJson(verified))
                File.WriteAllBytes(LevelPath,bytes);
            AssetDatabase.ImportAsset(LevelPath,ImportAssetOptions.ForceSynchronousImport);
            var presentation=AssetDatabase.LoadAssetAtPath<LevelPresentation>(GameplaySceneMigration.PresentationPath(1));
            if(presentation==null)throw new InvalidOperationException("Export level presentations before rebuilding the courtyard.");
            presentation.levelId=1;presentation.background=background;presentation.horizontalRoom=false;presentation.nextLevel=2;
            presentation.encryptedLevel=AssetDatabase.LoadAssetAtPath<TextAsset>(LevelPath);presentation.itemSprites=sprites.Distinct().ToArray();
            presentation.Validate(1);EditorUtility.SetDirty(presentation);
            AssetDatabase.SaveAssets();
            Debug.Log("COURTYARD_LEVEL01_BUILT items=34 categories=6 opening=Paper Cups,Hats,Balls");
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
