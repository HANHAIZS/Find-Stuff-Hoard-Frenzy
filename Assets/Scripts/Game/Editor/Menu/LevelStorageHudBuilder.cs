using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
namespace ClutterHunt.Editor
{
    public static class LevelStorageHudBuilder
    {
        private const string Art="Assets/Sprites/UI/LevelStorage/";
        private static Sprite ImportToolLock()
        {
            const string path = Art + "ToolLock.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        [MenuItem("Clutter Hunt/Apply Level Tool Lock")]
        public static void ApplyToolLock()
        {
            if (EditorApplication.isPlaying) throw new Exception("Stop Play Mode first");
            var sprite = ImportToolLock();
            const string path = "Assets/Resources/Prefabs/UI/LevelStorageHud.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var image = root.transform.Find("ToolLock");
                if (image == null) Add(root, "ToolLock", sprite);
                else image.GetComponent<Image>().sprite = sprite;
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }
        private static void Crop(string source,string name,int x,int y,int w,int h)
        {
            var texture=new Texture2D(2,2,TextureFormat.RGBA32,false);texture.LoadImage(File.ReadAllBytes(source));
            var cropped=new Texture2D(w,h,TextureFormat.RGBA32,false);cropped.SetPixels(texture.GetPixels(x,texture.height-y-h,w,h));cropped.Apply();
            File.WriteAllBytes(Art+name+".png",cropped.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(cropped);
        }
        [MenuItem("Clutter Hunt/Build Level Storage HUD")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new Exception("Stop Play Mode first");
            var source="Assets/Art/DesignImports/LevelStorage/";
            Crop(source+"LeftAtlas.png","Basket0",4,4,356,238);
            Crop(source+"MiddleAtlas.png","Basket1",2274,230,356,238);
            Crop(source+"RightAtlas.png","Basket2",4,842,356,238);
            Crop(source+"RightAtlas.png","Arm",4,422,199,416);
            var root=new GameObject("LevelStorageHud",typeof(RectTransform));
            try
            {
                foreach(var name in new[]{"Tray","Toolbar","Edge","Button","Basket0","Basket1","Basket2","Arm"})
                {
                    var path=Art+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;
                    importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
                    importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.SaveAndReimport();
                    Add(root,name,AssetDatabase.LoadAssetAtPath<Sprite>(path));
                }
                Add(root, "ToolLock", ImportToolLock());
                var names=new[]{"Fan","Arrows","Freeze","Magnet"};
                for(var i=0;i<4;i++)Add(root,"Tool"+i,AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Shop/StarterBundle/"+names[i]+".png"));
                Directory.CreateDirectory("Assets/Resources/Prefabs/UI");
                PrefabUtility.SaveAsPrefabAsset(root,"Assets/Resources/Prefabs/UI/LevelStorageHud.prefab");AssetDatabase.SaveAssets();
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("LEVEL_STORAGE_HUD_BUILT");
        }
        private static void Add(GameObject root,string name,Sprite sprite)
        {
            if(sprite==null)throw new Exception("Missing HUD Sprite "+name);
            var go=new GameObject(name,typeof(RectTransform),typeof(Image));go.transform.SetParent(root.transform,false);
            var image=go.GetComponent<Image>();image.sprite=sprite;image.raycastTarget=false;
        }
    }
}
