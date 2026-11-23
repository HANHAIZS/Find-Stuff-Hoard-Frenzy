using System;
using System.IO;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuRankBuilder
    {
        private const string ArtRoot="Assets/Sprites/UI/MainMenu/Rank/";
        private static Sprite Art(string name)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+name+".png");
            if(sprite==null)throw new InvalidOperationException("Missing Rank sprite: "+name);return sprite;
        }
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.sizeDelta=size;r.anchoredPosition=position;return r;
        }
        private static Image Picture(string name,Transform parent,Sprite sprite,Vector2 size,Vector2 pos)
        {
            var image=Rect(name,parent,size,pos).gameObject.AddComponent<Image>();image.sprite=sprite;
            image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private static void Caption(string name,Transform parent,string value,int size,Vector2 dimensions,Vector2 pos)
        {
            var text=Rect(name,parent,dimensions,pos).gameObject.AddComponent<Text>();
            text.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");text.fontStyle=FontStyle.Normal;
            text.text=value;text.fontSize=size;text.color=Color.white;text.alignment=TextAnchor.MiddleCenter;
            text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;
            var outline=text.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(0,19,70,255);outline.effectDistance=new Vector2(3,-3);
        }
        private static void PrepareArt()
        {
            // A small white rounded alpha shape clips the supplied illustration; no generated replacement art.
            var texture=new Texture2D(128,128,TextureFormat.RGBA32,false);
            try
            {
                var pixels=new Color32[128*128];
                for(var y=0;y<128;y++)for(var x=0;x<128;x++)
                {
                    var dx=Mathf.Max(0,Mathf.Abs(x+.5f-64)-40);var dy=Mathf.Max(0,Mathf.Abs(y+.5f-64)-40);
                    var alpha=Mathf.Clamp01(24.5f-Mathf.Sqrt(dx*dx+dy*dy));
                    pixels[y*128+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(alpha*255));
                }
                texture.SetPixels32(pixels);texture.Apply();File.WriteAllBytes(ArtRoot+"RoundedMask.png",texture.EncodeToPNG());
            }
            finally{UnityEngine.Object.DestroyImmediate(texture);}
            foreach(var name in new[]{"HeaderEdge","TitlePlate","LockedArtwork","ArtworkFrame","RoundedMask"})
            {
                var path=ArtRoot+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                if(importer==null)throw new InvalidOperationException(path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
                if(name=="RoundedMask")importer.spriteBorder=new Vector4(32,32,32,32);
                importer.SaveAndReimport();Art(name);
            }
        }
        [MenuItem("Clutter Hunt/Build Rank Page")]
        public static void Apply()
        {
            PrepareArt();var blue=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/NavigationBase.png");
            if(blue==null)throw new InvalidOperationException("Shared blue top-bar Sprite missing.");
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var rank=root.transform.Find("Content/Layers/Pages/SafeArea/PageContent/RankContent");
                var background=root.transform.Find("Content/Layers/Pages/Background");
                if(rank==null||background==null)throw new InvalidOperationException("Rank page hosts missing.");
                foreach(var key in new[]{"Heading","TitlePlate","LockedContent"})
                {var old=rank.Find(key);if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);}
                var oldBar=background.Find("RankTopBar");if(oldBar!=null)UnityEngine.Object.DestroyImmediate(oldBar.gameObject);
                var bar=Picture("RankTopBar",background,blue,new Vector2(0,260),Vector2.zero);
                var br=bar.rectTransform;br.anchorMin=new Vector2(0,1);br.anchorMax=Vector2.one;br.pivot=new Vector2(.5f,1);bar.preserveAspect=false;
                var edge=Picture("BottomEdge",bar.transform,Art("HeaderEdge"),new Vector2(0,14),Vector2.zero);
                edge.rectTransform.anchorMin=Vector2.zero;edge.rectTransform.anchorMax=Vector2.right;edge.preserveAspect=false;
                var plate=Picture("TitlePlate",rank,Art("TitlePlate"),new Vector2(400,130.76f),new Vector2(0,-265));
                plate.rectTransform.anchorMin=plate.rectTransform.anchorMax=new Vector2(.5f,1);
                Caption("Title",plate.transform,"Leaderboard",48,new Vector2(360,76),new Vector2(0,4));
                var body=Rect("LockedContent",rank,new Vector2(576,760),new Vector2(0,-40));
                var maskImage=Picture("ArtworkMask",body,Art("RoundedMask"),new Vector2(536,581),new Vector2(0,-310));
                maskImage.rectTransform.anchorMin=maskImage.rectTransform.anchorMax=new Vector2(.5f,1);
                maskImage.type=Image.Type.Sliced;maskImage.preserveAspect=false;
                var mask=maskImage.gameObject.AddComponent<Mask>();mask.showMaskGraphic=false;
                var art=Picture("Artwork",maskImage.transform,Art("LockedArtwork"),Vector2.zero,Vector2.zero);
                var fit=art.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio=art.sprite.rect.width/art.sprite.rect.height;
                var frame=Picture("ArtworkFrame",body,Art("ArtworkFrame"),new Vector2(576,620.39f),new Vector2(0,-310));
                frame.rectTransform.anchorMin=frame.rectTransform.anchorMax=new Vector2(.5f,1);
                Caption("UnlockCaption",body,"Unlocks at level 30",44,new Vector2(680,78),new Vector2(0,-320));
                // Keep the caption directly addressable under LockedContent, anchored to its top.
                var label=(RectTransform)body.Find("UnlockCaption");label.anchorMin=label.anchorMax=new Vector2(.5f,1);label.anchoredPosition=new Vector2(0,-700);
                var s=new SerializedObject(root.GetComponent<MainMenuView>());
                s.FindProperty("rankTopBar").objectReferenceValue=br;s.FindProperty("rankLockedContent").objectReferenceValue=body;
                s.ApplyModifiedPropertiesWithoutUndo();bar.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            Debug.Log(report.ToMultilineString());if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("RANK_PAGE_BUILD_OK");
        }
    }
}
