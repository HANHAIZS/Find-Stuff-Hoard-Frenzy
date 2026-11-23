using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ClutterHunt.Editor
{
    public static class LevelOneArtworkBake
    {
        public static void Bake()
        {
            const string levelPath = "Assets/Levels/Level01.bytes";
            var level = EncryptedLevelReader.Read(File.ReadAllBytes(levelPath));
            var placements = JsonUtility.ToJson(new Placements { values = level.placements });
            var utility = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("UnityEditor.Sprites.SpriteUtility"))
                .First(type => type != null);
            var generate = utility.GetMethod("GenerateOutline", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (generate == null)
                throw new InvalidOperationException("Unity sprite outline generator is unavailable.");
            foreach (var shape in level.shapes)
            {
                var path = "Assets/Sprites/Level01/Items/" + shape.sprite + ".png";
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                var readable = importer.isReadable;
                try
                {
                    importer.isReadable = true;
                    importer.SaveAndReimport();
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    var args = new object[] { texture, new Rect(0, 0, texture.width, texture.height), 0.5f, (byte)32, true, null };
                    generate.Invoke(null, args);
                    var paths = (Vector2[][])args[5];
                    if (paths == null || paths.Length == 0 || paths.Any(points => points.Length < 3))
                        throw new InvalidOperationException("Invalid outline for " + shape.sprite);
                    shape.outline = null;
                    shape.rings = paths.Select(points => new LevelRing { points = points }).ToArray();
                    Debug.Log("ART_OUTLINE " + shape.sprite + " " + texture.width + "x" + texture.height + " rings=" + paths.Length);
                }
                finally
                {
                    importer.isReadable = readable;
                    importer.SaveAndReimport();
                }
            }
            var field = typeof(EncryptedLevelReader).GetField("KeyMaterial", BindingFlags.Static | BindingFlags.NonPublic);
            var key = Convert.FromBase64String((string)field.GetRawConstantValue());
            byte[] envelope;
            using (var aes = Aes.Create())
            {
                aes.Key = key.Take(32).ToArray();
                aes.GenerateIV();
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                var json = Encoding.UTF8.GetBytes(JsonUtility.ToJson(level));
                byte[] encrypted;
                using (var encryptor = aes.CreateEncryptor())
                    encrypted = encryptor.TransformFinalBlock(json, 0, json.Length);
                var signed = new byte[] { (byte)'C', (byte)'H', (byte)'L', 1 }
                    .Concat(aes.IV).Concat(encrypted).ToArray();
                using (var hmac = new HMACSHA256(key.Skip(32).Take(32).ToArray()))
                    envelope = signed.Concat(hmac.ComputeHash(signed)).ToArray();
            }
            var verified = EncryptedLevelReader.Read(envelope);
            if (placements != JsonUtility.ToJson(new Placements { values = verified.placements }))
                throw new InvalidOperationException("Item placements changed.");
            File.WriteAllBytes(levelPath, envelope);
            AssetDatabase.ImportAsset(levelPath, ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("ARTWORK_BAKE_OK shapes=" + level.shapes.Length + " placements=" + level.placements.Length);
        }

        [Serializable]
        private sealed class Placements { public LevelPlacement[] values; }
    }
}
