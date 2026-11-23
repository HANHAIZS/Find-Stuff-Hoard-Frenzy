using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
namespace ClutterHunt.Editor
{
    public static class MainMenuWalletBuilder
    {
        private static readonly Color Ink=new Color32(173,93,45,255);
        private static Sprite Art(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Wallet/"+name+".png");
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);rect.sizeDelta=size;rect.anchoredPosition=position;return rect;
        }
        private static Image Picture(string name,Transform parent,Sprite sprite,Vector2 size,Vector2 position)
        {
            var image=Rect(name,parent,size,position).gameObject.AddComponent<Image>();
            image.sprite=sprite;image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private static void Currency(Transform hud,string name,float x,string icon,string initial,
            Font font,out Text label,out Button button)
        {
            var group=Rect(name,hud,new Vector2(230,112),new Vector2(x,0));
            var panel=Picture("AmountPanel",group,Art("AmountPanel"),new Vector2(164,70),new Vector2(20,0));
            label=Rect("Balance",panel.transform,new Vector2(114,70),new Vector2(12,0)).gameObject.AddComponent<Text>();
            label.text=initial;label.font=font;label.fontStyle=FontStyle.Normal;label.fontSize=38;
            label.color=Ink;label.alignment=TextAnchor.MiddleCenter;label.verticalOverflow=VerticalWrapMode.Overflow;
            label.resizeTextForBestFit=true;label.resizeTextMinSize=12;label.resizeTextMaxSize=38;label.raycastTarget=false;
            Picture("Icon",group,Art(icon),new Vector2(74,74),new Vector2(-54,6));
            var hit=Picture("Add",group,null,new Vector2(48,48),new Vector2(-38,-24));
            hit.color=Color.clear;hit.raycastTarget=true;
            var badge=Picture("Badge",hit.transform,Art("AddBadge"),new Vector2(40,40),Vector2.zero);
            button=hit.gameObject.AddComponent<Button>();button.targetGraphic=badge;button.transition=Selectable.Transition.None;
        }
        [MenuItem("Clutter Hunt/Build Wallet HUD")]
        public static void Apply()
        {
            foreach(var id in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Sprites/UI/MainMenu/Wallet"}))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(id));
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var safe=root.transform.Find("Content/Layers/Pages/SafeArea");
                var old=safe.Find("WalletHud");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
                var hud=Rect("WalletHud",safe,new Vector2(456,112),new Vector2(20,-132));
                hud.anchorMin=hud.anchorMax=new Vector2(0.5f,1);
                var font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
                Currency(hud,"Coins",-114,"Coins","1600",font,out var coins,out var addCoins);
                Currency(hud,"Energy",114,"Energy","FULL",font,out var energy,out var addEnergy);
                var view=new SerializedObject(root.GetComponent<MainMenuView>());
                view.FindProperty("coinsLabel").objectReferenceValue=coins;
                view.FindProperty("energyLabel").objectReferenceValue=energy;
                view.FindProperty("addCoinsButton").objectReferenceValue=addCoins;
                view.FindProperty("addEnergyButton").objectReferenceValue=addEnergy;
                view.ApplyModifiedPropertiesWithoutUndo();
                foreach(var name in new[]{"Shop","Rank","Team","Levels"})
                {
                    var heading=(RectTransform)safe.Find("PageContent/"+name+"Content/Heading");
                    heading.anchoredPosition=new Vector2(heading.anchoredPosition.x,-265);
                }
                for(var i=0;i<LevelCatalog.Count;i++)
                {
                    var level=(RectTransform)safe.Find("PageContent/LevelsContent/Level"+(i+1).ToString("00"));
                    level.anchoredPosition=new Vector2(i%2==0?-170:170,-430-i/2*180);
                }
                MainMenuEnergyDisplayBuilder.Patch(root);
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally {PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("WALLET_HUD_BUILD_OK");
        }
    }
}
