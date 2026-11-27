using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class StorageFullPopupBuilder
    {
        public const string Path="Assets/Resources/Prefabs/UI/Popups/StorageFullFailurePopup.prefab";
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.sizeDelta=size;r.anchoredPosition=position;return r;}
        private static Image Picture(string name,Transform parent,string path,Vector2 size,Vector2 position)
        {var image=Rect(name,parent,size,position).gameObject.AddComponent<Image>();image.sprite=path==null?null:AssetDatabase.LoadAssetAtPath<Sprite>(path);if(path!=null&&image.sprite==null)throw new InvalidOperationException(path);image.preserveAspect=path!=null;image.raycastTarget=false;return image;}
        private static Text Label(string name,Transform parent,string text,int points,Vector2 size,Vector2 position,Color ink,Color? outline=null)
        {var t=Rect(name,parent,size,position).gameObject.AddComponent<Text>();t.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");t.fontSize=points;t.text=text;t.alignment=TextAnchor.MiddleCenter;t.color=ink;t.verticalOverflow=VerticalWrapMode.Overflow;t.raycastTarget=false;if(outline.HasValue){var o=t.gameObject.AddComponent<Outline>();o.effectColor=outline.Value;o.effectDistance=new Vector2(2, -2);}return t;}
        private static Button Button(Image image)
        {image.raycastTarget=true;var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;b.navigation=new Navigation{mode=Navigation.Mode.None};var colors=b.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.82f,.82f,.82f,1);b.colors=colors;return b;}
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before building.");
            const string broom="Assets/Sprites/UI/StorageFull/Broom.png";
            AssetDatabase.ImportAsset(broom,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(broom);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=1024;importer.SaveAndReimport();
            var root=Rect("StorageFullFailurePopup",null,Vector2.zero,Vector2.zero);root.anchorMin=Vector2.zero;root.anchorMax=Vector2.one;root.gameObject.AddComponent<CanvasGroup>();
            try
            {
                var dim=Picture("DimBackground",root,null,Vector2.zero,Vector2.zero);dim.rectTransform.anchorMin=Vector2.zero;dim.rectTransform.anchorMax=Vector2.one;dim.color=new Color(0,0,0,AssetDatabase.LoadAssetAtPath<GameFoundation.UI.UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset").DimBackgroundAlpha);dim.raycastTarget=true;
                const string common="Assets/Sprites/UI/MainMenu/Settings/";
                var content=Picture("PopupContent",root,common+"Background.png",new Vector2(620,810),Vector2.zero);
                var title=Picture("TitleBar",content.transform,common+"TitleBar.png",new Vector2(560,207),new Vector2(0,365));
                Label("Title",title.transform,"Out of Space!",54,new Vector2(500,105),new Vector2(0,2),Color.white,new Color32(0,33,105,255));
                var inset=Picture("Inset",content.transform,"Assets/Sprites/UI/LevelQuit/Inset.png",new Vector2(520,430),new Vector2(0,55));inset.preserveAspect=false;
                Picture("Broom",inset.transform,broom,new Vector2(220,230),new Vector2(0,65));
                Label("Message",inset.transform,"Clear 3 items to\nkeep playing",40,new Vector2(490,104),new Vector2(0,-127),new Color32(157,88,25,255));
                var clear=Picture("Clear",content.transform,"Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/ContinueButton.png",new Vector2(370,167),new Vector2(0,-282));
                Picture("Coin",clear.transform,"Assets/Sprites/UI/MainMenu/Wallet/Coins.png",new Vector2(103,103),new Vector2(-103,1));
                PopupPurchasePriceStyling.Apply(Label("Price",clear.transform,"900",78,new Vector2(209,111),new Vector2(38,3),Color.white,new Color32(0,101,0,255)));
                var close=Picture("Close",content.transform,common+"Close.png",new Vector2(100,103),new Vector2(288,340));
                var view=root.gameObject.AddComponent<StorageFullFailurePopupView>();var so=new SerializedObject(view);
                so.FindProperty("content").objectReferenceValue=content.rectTransform;so.FindProperty("backdrop").objectReferenceValue=dim.rectTransform;
                so.FindProperty("clear").objectReferenceValue=Button(clear);so.FindProperty("close").objectReferenceValue=Button(close);so.ApplyModifiedPropertiesWithoutUndo();
                root.gameObject.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root.gameObject,Path);AssetDatabase.SaveAssets();
            }
            finally{UnityEngine.Object.DestroyImmediate(root.gameObject);}
        }
    }
}
