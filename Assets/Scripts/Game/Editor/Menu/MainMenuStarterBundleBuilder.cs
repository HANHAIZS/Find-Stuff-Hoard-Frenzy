using System;
using System.IO;
using System.Text;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuStarterBundleBuilder
    {
        private const string ArtRoot="Assets/Sprites/UI/MainMenu/Shop/StarterBundle/";
        private const string ShopPath="Content/Layers/Pages/SafeArea/PageContent/ShopContent";
        private static readonly string[] Names={"Background","Coins","PriceButton","Inset","Fan","Arrows","Freeze","Magnet","InfiniteEnergy","Header","DiscountBadge"};
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            r.SetParent(parent,false);r.sizeDelta=size;r.anchoredPosition=position;return r;
        }
        private static void Top(RectTransform r,Vector2 position)
        {
            r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.pivot=new Vector2(.5f,1);r.anchoredPosition=position;
        }
        private static Sprite Art(string name)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+name+".png");
            if(sprite==null)throw new InvalidOperationException("Missing Starter Bundle Sprite: "+name);return sprite;
        }
        private static Image Picture(string name,Transform parent,string sprite,Vector2 size,Vector2 position)
        {
            var i=Rect(name,parent,size,position).gameObject.AddComponent<Image>();
            i.sprite=Art(sprite);i.preserveAspect=true;i.raycastTarget=false;return i;
        }
        private static Text Label(string name,Transform parent,string value,int fontSize,Vector2 size,Vector2 position,Color outline)
        {
            var t=Rect(name,parent,size,position).gameObject.AddComponent<Text>();
            t.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            if(t.font==null)throw new InvalidOperationException("Shop font missing.");
            t.text=value;t.fontSize=fontSize;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;
            t.horizontalOverflow=HorizontalWrapMode.Overflow;t.verticalOverflow=VerticalWrapMode.Overflow;
            var o=t.gameObject.AddComponent<Outline>();o.effectColor=outline;o.effectDistance=new Vector2(2,-2);return t;
        }
        private static void LowerRight(Text label,Vector2 position)
        {
            var r=label.rectTransform;r.anchorMin=r.anchorMax=new Vector2(1,0);r.pivot=new Vector2(1,0);r.anchoredPosition=position;
            label.alignment=TextAnchor.LowerRight;
        }
        // Compare authored properties on all original menu objects. Only their ancestor position may change.
        private static string ProtectedSnapshot(GameObject root)
        {
            var b=new StringBuilder();
            foreach(var c in root.GetComponentsInChildren<Component>(true))
            {
                if(c==null||c is Transform||c is MainMenuView)continue;
                var p=AnimationUtility.CalculateTransformPath(c.transform,root.transform);
                if(p.Contains("/ShopScroll/Viewport/Offers/StarterBundle")||p.EndsWith("/ShopScroll")||p.EndsWith("/ShopScroll/Viewport"))continue;
                p=p.Replace("/ShopScroll/Viewport/Offers/CoinOffers","/CoinOffers");
                b.Append(p).Append('|').Append(c.GetType().FullName).Append('|').Append(EditorJsonUtility.ToJson(c)).AppendLine();
            }
            return b.ToString();
        }
        [MenuItem("Clutter Hunt/Build Starter Bundle")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring Shop.");
            foreach(var name in Names)
            {
                var path=ArtRoot+name+".png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var i=AssetImporter.GetAtPath(path) as TextureImporter;if(i==null)throw new InvalidOperationException(path);
                i.textureType=TextureImporterType.Sprite;i.spriteImportMode=SpriteImportMode.Single;i.alphaIsTransparency=true;
                i.mipmapEnabled=false;i.npotScale=TextureImporterNPOTScale.None;i.textureCompression=TextureImporterCompression.Uncompressed;
                i.maxTextureSize=2048;i.SaveAndReimport();Art(name);
            }
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var shop=root.transform.Find(ShopPath);
                if(shop==null)throw new InvalidOperationException("Existing Shop host missing.");
                if(shop.Find("ShopScroll")!=null)throw new InvalidOperationException("Starter Bundle already authored; edit it in place.");
                var coins=shop.Find("CoinOffers") as RectTransform;
                if(coins==null||coins.Find("Cards").childCount!=6)throw new InvalidOperationException("Original six coin offers missing.");
                var before=ProtectedSnapshot(root);
                var scrollRect=Rect("ShopScroll",shop,Vector2.zero,Vector2.zero);
                scrollRect.anchorMin=Vector2.zero;scrollRect.anchorMax=Vector2.one;
                scrollRect.offsetMin=new Vector2(0,198);scrollRect.offsetMax=new Vector2(0,-254);
                var scroll=scrollRect.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;
                scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=35;scroll.decelerationRate=.135f;
                var viewport=Rect("Viewport",scrollRect,Vector2.zero,Vector2.zero);viewport.anchorMin=Vector2.zero;viewport.anchorMax=Vector2.one;viewport.offsetMin=viewport.offsetMax=Vector2.zero;
                var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;viewport.gameObject.AddComponent<RectMask2D>();
                var offers=Rect("Offers",viewport,new Vector2(720,1306),Vector2.zero);Top(offers,Vector2.zero);
                scroll.viewport=viewport;scroll.content=offers;
                var bundle=Rect("StarterBundle",offers,new Vector2(720,500),Vector2.zero);Top(bundle,Vector2.zero);
                var header=Picture("Header",bundle,"Header",new Vector2(720,98),new Vector2(0,-49));header.rectTransform.anchorMin=header.rectTransform.anchorMax=new Vector2(.5f,1);
                Label("Title",header.transform,"Special Offers",46,new Vector2(600,72),new Vector2(0,2),new Color32(135,57,5,255));
                var card=Picture("Card",bundle,"Background",new Vector2(684,356),new Vector2(0,-300));card.rectTransform.anchorMin=card.rectTransform.anchorMax=new Vector2(.5f,1);
                var pile=Picture("Coins",card.transform,"Coins",new Vector2(205,200),new Vector2(-225,39));
                LowerRight(Label("Quantity",pile.transform,"4000",42,new Vector2(138,52),Vector2.zero,new Color32(123,64,18,255)),new Vector2(0,-3));
                var tools=Picture("ToolsInset",card.transform,"Inset",new Vector2(192,200),new Vector2(7,55));
                var toolNames=new[]{"Fan","Arrows","Freeze","Magnet"};
                for(var n=0;n<4;n++)
                {
                    var tool=Picture(toolNames[n],tools.transform,toolNames[n],new Vector2(78,82),new Vector2(n%2==0?-44:44,n/2==0?47:-43));
                    LowerRight(Label("Quantity",tool.transform,"×2",32,new Vector2(56,40),Vector2.zero,new Color32(117,71,40,255)),new Vector2(10,-4));
                }
                var energy=Picture("EnergyInset",card.transform,"Inset",new Vector2(192,200),new Vector2(216,55));
                var heart=Picture("InfiniteEnergy",energy.transform,"InfiniteEnergy",new Vector2(153,136),new Vector2(0,5));
                LowerRight(Label("Duration",heart.transform,"15m",36,new Vector2(100,46),Vector2.zero,new Color32(117,71,40,255)),new Vector2(6,-26));
                Label("Title",card.transform,"Starter Bundle",43,new Vector2(380,74),new Vector2(-124,-118),new Color32(139,62,11,255));
                var price=Picture("PriceButton",card.transform,"PriceButton",new Vector2(240,80),new Vector2(193,-118));price.raycastTarget=true;
                var button=price.gameObject.AddComponent<Button>();button.targetGraphic=price;
                var colors=button.colors;colors.highlightedColor=Color.white;colors.pressedColor=new Color(.75f,.83f,.65f,1);colors.fadeDuration=.08f;button.colors=colors;
                Label("Price",price.transform,"$7.99",48,new Vector2(224,68),new Vector2(0,2),new Color32(20,108,0,255));
                var badge=Picture("DiscountBadge",card.transform,"DiscountBadge",new Vector2(130,130),new Vector2(-290,126));
                var discount=Label("Label",badge.transform,"80%\nOFF",30,new Vector2(108,86),Vector2.zero,new Color32(129,17,22,255));discount.lineSpacing=.8f;
                coins.SetParent(offers,false);Top(coins,new Vector2(0,-526));coins.localScale=Vector3.one;
                var serialized=new SerializedObject(root.GetComponent<MainMenuView>());
                serialized.FindProperty("shopScroll").objectReferenceValue=scroll;serialized.FindProperty("starterBundleButton").objectReferenceValue=button;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var after=ProtectedSnapshot(root);
                if(before!=after)throw new InvalidOperationException("Protected menu components changed; prefab was not saved.");
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
                Debug.Log("STARTER_BUNDLE_PROTECTED_COMPONENTS_UNCHANGED");
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("STARTER_BUNDLE_BUILD_OK "+report.ToMultilineString());
        }
    }
}
