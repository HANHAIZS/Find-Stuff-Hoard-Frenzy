using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuShopBuilder
    {
        private const string ArtRoot="Assets/Sprites/UI/MainMenu/Shop/";
        private static readonly string[] Quantities={"1000","5000","10000","25000","50000","100000"};
        private static readonly string[] Prices={"$1.99","$8.99","$16.99","$34.99","$64.99","$99.99"};
        [MenuItem("Clutter Hunt/Show Coin Shop Only")]
        public static void ShowCoinsOnly()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring Shop.");
            var root = PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var host = root.transform.Find("Content/Layers/Pages/SafeArea/PageContent/ShopContent/ShopScroll/Viewport/Offers") as RectTransform;
                if (host == null) throw new InvalidOperationException("Shop offers host is missing.");
                var starter = host.Find("StarterBundle");
                var bundles = host.Find("Bundles");
                var coins = host.Find("CoinOffers") as RectTransform;
                if (starter == null || bundles == null || coins == null) throw new InvalidOperationException("Shop sections are incomplete.");
                starter.gameObject.SetActive(false);
                bundles.gameObject.SetActive(false);
                coins.gameObject.SetActive(true);
                coins.anchoredPosition = Vector2.zero;
                host.sizeDelta = new Vector2(host.sizeDelta.x, coins.sizeDelta.y + 20f);
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }

        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 pos)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.sizeDelta=size;r.anchoredPosition=pos;return r;
        }
        private static Sprite Art(string name)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+name+".png");
            if(sprite==null)throw new InvalidOperationException("Missing SHOP sprite: "+name);return sprite;
        }
        private static Image Image(string name,Transform parent,Sprite sprite,Vector2 size,Vector2 pos)
        {
            var i=Rect(name,parent,size,pos).gameObject.AddComponent<Image>();i.sprite=sprite;i.raycastTarget=false;i.preserveAspect=true;return i;
        }
        private static Text Label(string name,Transform parent,string value,int size,Vector2 dimensions,Vector2 pos,Color outline)
        {
            var t=Rect(name,parent,dimensions,pos).gameObject.AddComponent<Text>();
            t.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");t.fontStyle=FontStyle.Normal;
            t.text=value;t.fontSize=size;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;t.raycastTarget=false;
            var o=t.gameObject.AddComponent<Outline>();o.effectColor=outline;o.effectDistance=new Vector2(2,-2);return t;
        }
        [MenuItem("Clutter Hunt/Build Coin Shop")]
        public static void Apply()
        {
            var names=new[]{"Header","PriceButton","Card","Coin1000","Coin5000","Coin10000","Coin25000","Coin50000","Coin100000"};
            foreach(var name in names)
            {
                var path=ArtRoot+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=AssetImporter.GetAtPath(path) as TextureImporter;if(importer==null)throw new InvalidOperationException(path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=name=="Header"?2048:1024;
                importer.SaveAndReimport();Art(name);
            }
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var shop=root.transform.Find("Content/Layers/Pages/SafeArea/PageContent/ShopContent");
                if(shop==null)throw new InvalidOperationException("SHOP page host missing.");
                var old=shop.Find("CoinOffers");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
                var offers=Rect("CoinOffers",shop,new Vector2(720,760),new Vector2(0,-325));
                offers.anchorMin=offers.anchorMax=new Vector2(.5f,1);offers.pivot=new Vector2(.5f,1);
                var header=Image("Header",offers,Art("Header"),new Vector2(720,91),new Vector2(0,-45.5f));
                header.rectTransform.anchorMin=header.rectTransform.anchorMax=new Vector2(.5f,1);
                Label("Title",header.transform,"COINS",48,new Vector2(560,70),new Vector2(0,2),new Color32(0,76,131,255));
                var cards=Rect("Cards",offers,new Vector2(666,584),new Vector2(0,-145));
                cards.anchorMin=cards.anchorMax=new Vector2(.5f,1);cards.pivot=new Vector2(.5f,1);
                var buttons=new Button[6];
                for(var i=0;i<6;i++)
                {
                    var card=Image("Offer"+Quantities[i],cards,Art("Card"),new Vector2(206,280),new Vector2((i%3-1)*230,-140-i/3*304));
                    card.rectTransform.anchorMin=card.rectTransform.anchorMax=new Vector2(.5f,1);
                    Image("Coins",card.transform,Art("Coin"+Quantities[i]),new Vector2(180,174),new Vector2(0,39));
                    var quantity=Label("Quantity",card.transform,Quantities[i],36,new Vector2(178,46),new Vector2(0,-24),new Color32(107,59,22,255));
                    quantity.alignment=TextAnchor.MiddleRight;
                    var price=Image("PriceButton",card.transform,Art("PriceButton"),new Vector2(182,65),new Vector2(0,-97));
                    price.raycastTarget=true;var b=price.gameObject.AddComponent<Button>();b.targetGraphic=price;
                    var colors=b.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.75f,.83f,.65f,1);colors.fadeDuration=.08f;b.colors=colors;
                    Label("Price",price.transform,Prices[i],36,new Vector2(174,56),new Vector2(0,3),new Color32(20,108,0,255));buttons[i]=b;
                }
                var s=new SerializedObject(root.GetComponent<MainMenuView>());s.FindProperty("coinOffers").objectReferenceValue=offers;
                var array=s.FindProperty("coinOfferButtons");array.arraySize=6;for(var i=0;i<6;i++)array.GetArrayElementAtIndex(i).objectReferenceValue=buttons[i];
                s.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            Debug.Log(report.ToMultilineString());if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("COIN_SHOP_BUILD_OK");
        }
    }
}
