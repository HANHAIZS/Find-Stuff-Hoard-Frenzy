using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class ShopPurchasePopupBuilder
    {
        public const string PopupPath="Assets/Resources/Prefabs/UI/Popups/ShopPurchasePopup.prefab";
        private static Sprite Art(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Settings/"+name+".png");
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.sizeDelta=size;r.anchoredPosition=position;return r;
        }
        private static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        private static Image Picture(string name,Transform parent,Sprite sprite,Vector2 size,Vector2 position)
        {
            var i=Rect(name,parent,size,position).gameObject.AddComponent<Image>();i.sprite=sprite;i.preserveAspect=true;i.raycastTarget=false;return i;
        }
        private static Text Label(string name,Transform parent,string value,int size,Vector2 dimensions,Vector2 position,Color ink,bool outlined)
        {
            var t=Rect(name,parent,dimensions,position).gameObject.AddComponent<Text>();
            t.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");t.fontStyle=FontStyle.Normal;t.text=value;t.fontSize=size;
            t.color=outlined?Color.white:ink;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.verticalOverflow=VerticalWrapMode.Overflow;
            if(outlined){var edge=t.gameObject.AddComponent<Outline>();edge.effectColor=ink;edge.effectDistance=new Vector2(2.5f,-2.5f);}
            return t;
        }
        private static Button Button(Image image)
        {
            image.raycastTarget=true;var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;
            var colors=b.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.8f,.85f,.7f,1);colors.fadeDuration=.08f;b.colors=colors;
            return b;
        }
        public static Sprite CreamInset()
        {
            const string path="Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/CreamInset.asset";
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(path);if(sprite!=null)return sprite;
            var source=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Wallet/AmountPanel.png");
            if(source==null)throw new InvalidOperationException("Existing cream wallet panel missing.");
            sprite=Sprite.Create(source.texture,source.rect,new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect,new Vector4(64,64,64,64));
            sprite.name="CreamInset";AssetDatabase.CreateAsset(sprite,path);return sprite;
        }
        [MenuItem("Clutter Hunt/Build Shop Purchase Popup")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before popup authoring.");
            if(AssetDatabase.LoadAssetAtPath<GameObject>(PopupPath)!=null)throw new InvalidOperationException("Purchase popup already exists; edit it in place.");
            foreach(var name in new[]{"Error","ContinueButton"})
            {
                var path="Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/"+name+".png";
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var i=AssetImporter.GetAtPath(path) as TextureImporter;
                if(i==null)throw new InvalidOperationException("Missing supplied purchase art: "+path);
                i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.alphaIsTransparency=true;i.mipmapEnabled=false;
                i.npotScale=TextureImporterNPOTScale.None;i.textureCompression=TextureImporterCompression.Uncompressed;i.maxTextureSize=1024;i.SaveAndReimport();
            }
            foreach(var name in new[]{"Background","TitleBar","Inset","Close"})if(Art(name)==null)throw new InvalidOperationException("Existing popup art missing: "+name);
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            if(profile==null)throw new InvalidOperationException("UI convention profile missing.");
            var root=new GameObject("ShopPurchasePopup",typeof(RectTransform),typeof(CanvasGroup));Stretch((RectTransform)root.transform);
            try
            {
                var view=root.AddComponent<ShopPurchasePopupView>();
                var dim=Picture("DimBackground",root.transform,null,Vector2.zero,Vector2.zero);Stretch(dim.rectTransform);
                dim.preserveAspect=false;dim.color=new Color(0,0,0,profile.DimBackgroundAlpha);dim.raycastTarget=true;
                var content=Picture("PopupContent",root.transform,Art("Background"),new Vector2(620,810),new Vector2(0,-12));content.raycastTarget=true;
                var title=Picture("TitleBar",content.transform,Art("TitleBar"),new Vector2(560,197),new Vector2(0,365));
                Label("Title",title.transform,"Setting",56,new Vector2(450,110),Vector2.zero,new Color32(0,40,110,255),true);
                var inset=Picture("Inset",content.transform,CreamInset(),new Vector2(520,390),new Vector2(0,25));inset.preserveAspect=false;inset.type=Image.Type.Sliced;inset.color=new Color(1f,.92f,.78f,1f);
                var error=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/Error.png");
                Picture("Error",inset.transform,error,new Vector2(244,244),new Vector2(0,52));
                Label("Message",inset.transform,"No internet connection!",45,new Vector2(500,74),new Vector2(0,-98),new Color32(157,88,25,255),false);
                var confirmation=Picture("Continue",content.transform,AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/ContinueButton.png"),new Vector2(370,166),new Vector2(0,-285));
                var confirmButton=Button(confirmation);Label("Caption",confirmation.transform,"Continue",65,new Vector2(334,112),new Vector2(0,4),new Color32(0,101,0,255),true);
                var close=Picture("Close",content.transform,Art("Close"),new Vector2(100,100),new Vector2(288,340));
                var serialized=new SerializedObject(view);serialized.FindProperty("content").objectReferenceValue=content.rectTransform;
                serialized.FindProperty("closeButton").objectReferenceValue=Button(close);serialized.FindProperty("continueButton").objectReferenceValue=confirmButton;serialized.ApplyModifiedPropertiesWithoutUndo();
                root.SetActive(false);PrefabUtility.SaveAsPrefabAsset(root,PopupPath);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
            var menu=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var s=new SerializedObject(menu.GetComponent<MainMenuView>());s.FindProperty("shopPurchasePopupResource").stringValue=ShopPurchasePopupView.ResourceKey;
                s.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(menu,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(menu);}
            AssetDatabase.SaveAssets();
            var report=UiPrefabValidator.Validate(PopupPath,profile,UiPrefabKind.Popup);
            if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("SHOP_PURCHASE_POPUP_BUILD_OK "+report.ToMultilineString());
        }
    }
}
