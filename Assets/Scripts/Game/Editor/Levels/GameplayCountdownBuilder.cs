using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class GameplayCountdownBuilder
    {
        public const string HudPath="Assets/Resources/Prefabs/UI/GameplayCountdownHud.prefab";
        public const string PopupPath="Assets/Resources/Prefabs/UI/Popups/OutOfTimePopup.prefab";
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();rect.SetParent(parent,false);rect.sizeDelta=size;rect.anchoredPosition=position;return rect;
        }
        private static Image Picture(string name,Transform parent,string path,Vector2 size,Vector2 position)
        {
            var image=Rect(name,parent,size,position).gameObject.AddComponent<Image>();image.raycastTarget=false;
            if(path!=null){image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(image.sprite==null)throw new InvalidOperationException("Missing countdown art: "+path);image.preserveAspect=true;}
            return image;
        }
        private static Text Label(string name,Transform parent,string text,int size,Vector2 bounds,Vector2 position,Color ink,Color? outline=null)
        {
            var label=Rect(name,parent,bounds,position).gameObject.AddComponent<Text>();label.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            label.text=text;label.fontSize=size;label.alignment=TextAnchor.MiddleCenter;label.color=ink;label.raycastTarget=false;label.verticalOverflow=VerticalWrapMode.Overflow;
            if(outline.HasValue){var edge=label.gameObject.AddComponent<Outline>();edge.effectColor=outline.Value;edge.effectDistance=new Vector2(2,-2);}
            return label;
        }
        private static Button Button(Image image)
        {
            image.raycastTarget=true;var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;b.navigation=new Navigation{mode=Navigation.Mode.None};return b;
        }
        private static void Import(string path,int maximum)
        {
            AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(importer==null)throw new InvalidOperationException(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;
            importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=maximum;importer.SaveAndReimport();
        }
        [MenuItem("Clutter Hunt/Build Gameplay Countdown")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring.");
            Import("Assets/Sprites/UI/GameplayCountdown/Stopwatch.png",256);Import("Assets/Sprites/UI/OutOfTime/LanhuSource.png",2048);
            const string alarmPath="Assets/Sprites/UI/OutOfTime/Alarm.asset";
            if(AssetDatabase.LoadAssetAtPath<Sprite>(alarmPath)==null)
            {
                // Native Sprite rect over the original Lanhu cover. No raster redraw or baked old text.
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Sprites/UI/OutOfTime/LanhuSource.png");
                var sx=texture.width/1320f;var sy=texture.height/2868f;
                var sprite=Sprite.Create(texture,new UnityEngine.Rect(480*sx,1340*sy,390*sx,430*sy),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect);
                sprite.name="Lanhu Alarm";AssetDatabase.CreateAsset(sprite,alarmPath);
            }
            BuildHud();BuildPopup();AssetDatabase.SaveAssets();
        }
        private static void BuildHud()
        {
            var root=Rect("GameplayCountdownHud",null,new Vector2(250,35),new Vector2(-223,761.5f));
            try
            {
                Picture("Timer Panel",root,"Assets/Sprites/UI/MoreLives/TimerSlot.png",new Vector2(198,35),new Vector2(20,0)).preserveAspect=false;
                Picture("Stopwatch",root,"Assets/Sprites/UI/GameplayCountdown/Stopwatch.png",new Vector2(32,35),new Vector2(-106,0));
                Label("Time",root,"15:00",42,new Vector2(190,35),new Vector2(20,0),Color.white);
                PrefabUtility.SaveAsPrefabAsset(root.gameObject,HudPath);
            }
            finally{UnityEngine.Object.DestroyImmediate(root.gameObject);}
        }
        private static void BuildPopup()
        {
            var root=Rect("OutOfTimePopup",null,Vector2.zero,Vector2.zero);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;
            root.gameObject.AddComponent<CanvasGroup>();
            try
            {
                var dim=Picture("DimBackground",root,null,Vector2.zero,Vector2.zero);dim.rectTransform.anchorMin=Vector2.zero;dim.rectTransform.anchorMax=Vector2.one;
                var profile=AssetDatabase.LoadAssetAtPath<GameFoundation.UI.UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
                dim.color=new Color(0,0,0,profile.DimBackgroundAlpha);dim.raycastTarget=true;
                var content=Picture("PopupContent",root,"Assets/Sprites/UI/MainMenu/Settings/Background.png",new Vector2(620,810),Vector2.zero);content.raycastTarget=true;
                var title=Picture("TitleBar",content.transform,"Assets/Sprites/UI/MainMenu/Settings/TitleBar.png",new Vector2(560,207),new Vector2(0,365));
                Label("Title",title.transform,"Out of Time!",54,new Vector2(490,105),new Vector2(0,2),Color.white,new Color32(0,33,105,255));
                var inset=Picture("Inset",content.transform,"Assets/Sprites/UI/LevelQuit/Inset.png",new Vector2(520,430),new Vector2(0,55));inset.preserveAspect=false;
                Picture("Alarm",inset.transform,"Assets/Sprites/UI/OutOfTime/Alarm.asset",new Vector2(200,220),new Vector2(0,70));
                Label("Message",inset.transform,"Get 10 minutes to\nkeep playing!",40,new Vector2(490,104),new Vector2(0,-112),new Color32(157,88,25,255));
                var buy=Picture("Buy",content.transform,"Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/ContinueButton.png",new Vector2(370,167),new Vector2(0,-282));
                Picture("Coin",buy.transform,"Assets/Sprites/UI/MainMenu/Wallet/Coins.png",new Vector2(103,103),new Vector2(-103,1));
                Label("Price",buy.transform,"900",78,new Vector2(209,111),new Vector2(38,3),Color.white,new Color32(0,101,0,255));
                var close=Picture("Close",content.transform,"Assets/Sprites/UI/MainMenu/Settings/Close.png",new Vector2(100,103),new Vector2(288,340));
                var view=root.gameObject.AddComponent<TimeExpiredPopupView>();var data=new SerializedObject(view);
                data.FindProperty("content").objectReferenceValue=content.rectTransform;data.FindProperty("backdrop").objectReferenceValue=dim.rectTransform;
                data.FindProperty("buy").objectReferenceValue=Button(buy);data.FindProperty("close").objectReferenceValue=Button(close);data.ApplyModifiedPropertiesWithoutUndo();
                root.gameObject.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root.gameObject,PopupPath);
            }
            finally{UnityEngine.Object.DestroyImmediate(root.gameObject);}
        }
    }
}
