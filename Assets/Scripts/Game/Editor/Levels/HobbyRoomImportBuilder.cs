using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace ClutterHunt.Editor
{
    public static class HobbyRoomImportBuilder
    {
        public const string SourceRoot="Assets/Art/DesignImports/HobbyRoom/Data/";
        [Serializable] private sealed class Manifest { public string revision,backgroundPath; public Image[] items; }
        [Serializable] private sealed class Image { public string id,path,sha256; public bool reused; }
        [MenuItem("Clutter Hunt/Levels/Import Hobby Room As Fourth")]
        public static void BuildMenu() { Debug.Log(Build()); }
        public static string Build()
        {
            GameplaySceneMigration.RequireSavedEditor();
            var definition=JsonUtility.FromJson<LevelDefinition>(File.ReadAllText(SourceRoot+"Definition.json"));
            var manifest=JsonUtility.FromJson<Manifest>(File.ReadAllText(SourceRoot+"SpriteManifest.json"));
            if(definition.placements.Length!=100||definition.orders.Length!=30||definition.timeLimitSeconds!=300) throw new InvalidDataException("Unexpected hobby room source.");
            var encode=typeof(ThreeLevelImportBuilder).GetMethod("Encode",BindingFlags.Static|BindingFlags.NonPublic);
            var bytes=(byte[])encode.Invoke(null,new object[]{definition});
            EncryptedLevelReader.Read(bytes);
            var legacy=Enumerable.Range(1,7).Select(n=>AssetDatabase.LoadAssetAtPath<LevelPresentation>("Assets/Resources/Levels/Presentations/Level"+n.ToString("00")+".asset")).ToArray();
            if(legacy.Any(p=>p==null))throw new InvalidDataException("Missing legacy presentation.");
            foreach(var image in manifest.items)
            {
                if(!File.Exists(image.path)) throw new FileNotFoundException("Missing sprite",image.path);
                if(Hash(File.ReadAllBytes(image.path))!=image.sha256)throw new InvalidDataException("Artwork hash differs: "+image.id);
                if(!image.reused)ImportSprite(image.path);
            }
            ImportSprite(manifest.backgroundPath);
            var sprites=manifest.items.Select(i=>AssetDatabase.LoadAssetAtPath<Sprite>(i.path)).ToArray();
            if(sprites.Any(s=>s==null)||sprites.Select(s=>s.name).Distinct().Count()!=sprites.Length)throw new InvalidDataException("Missing/duplicate sprite.");
            const string dataPath="Assets/Resources/Levels/NewLevel04.bytes";
            if(!File.Exists(dataPath)||JsonUtility.ToJson(EncryptedLevelReader.Read(File.ReadAllBytes(dataPath)))!=JsonUtility.ToJson(definition))File.WriteAllBytes(dataPath,bytes);
            AssetDatabase.ImportAsset(dataPath,ImportAssetOptions.ForceSynchronousImport);
            const string presentationPath="Assets/Resources/Levels/Presentations/NewLevel04.asset";
            var presentation=AssetDatabase.LoadAssetAtPath<LevelPresentation>(presentationPath);
            if(presentation==null){presentation=ScriptableObject.CreateInstance<LevelPresentation>();AssetDatabase.CreateAsset(presentation,presentationPath);}
            presentation.levelId=4;presentation.nextLevel=5;presentation.horizontalRoom=true;presentation.backgroundExtension=null;
            presentation.encryptedLevel=AssetDatabase.LoadAssetAtPath<TextAsset>(dataPath);
            presentation.background=AssetDatabase.LoadAssetAtPath<Sprite>(manifest.backgroundPath);presentation.itemSprites=sprites;
            presentation.Validate(4);EditorUtility.SetDirty(presentation);
            for(var i=0;i<legacy.Length;i++)
            {
                legacy[i].levelId=i+5;legacy[i].nextLevel=i==6?0:i+6;
                legacy[i].Validate(i+5);EditorUtility.SetDirty(legacy[i]);
            }
            var catalog=AssetDatabase.LoadAssetAtPath<LevelPresentationCatalog>(GameplaySceneMigration.CatalogPath);
            catalog.entries=Enumerable.Range(1,LevelCatalog.Count).Select(n=>new LevelPresentationCatalog.Entry{levelId=n,resourceKey=GameplaySceneMigration.PresentationPath(n).Replace("Assets/Resources/","").Replace(".asset","")}).ToArray();
            catalog.Validate();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            return GameplaySceneMigration.ValidateExport();
        }
        private static string Hash(byte[] bytes)
        { using(var hash=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(hash.ComputeHash(bytes)).Replace("-","").ToLowerInvariant(); }
        private static void ImportSprite(string path)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.filterMode=FilterMode.Bilinear;importer.wrapMode=TextureWrapMode.Clamp;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.npotScale=TextureImporterNPOTScale.None;importer.isReadable=false;
            foreach(var platform in new[]{"iPhone","Android","Standalone"})importer.ClearPlatformTextureSettings(platform);
            importer.SaveAndReimport();
        }
    }
}
