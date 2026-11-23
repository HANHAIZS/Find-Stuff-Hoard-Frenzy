using System;
using System.IO;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuSettingsBuilder
    {
        public const string PopupPath="Assets/Resources/Prefabs/UI/Popups/SettingsPopup.prefab";
        private static Font font;
        private static Sprite Art(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Settings/"+name+".png");
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.sizeDelta=size;r.anchoredPosition=position;return r;
        }
        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;
        }
        private static Image Image(string name,Transform parent,Sprite sprite,Vector2 size,Vector2 position)
        {
            var image=Rect(name,parent,size,position).gameObject.AddComponent<Image>();image.sprite=sprite;
            image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private static Button Button(Image image)
        {
            image.raycastTarget=true;var b=image.gameObject.AddComponent<Button>();b.targetGraphic=image;
            b.transition=Selectable.Transition.None;return b;
        }
        private static Text Label(string name,Transform parent,string text,int size,Vector2 position,Vector2 dimensions,Color outline)
        {
            var label=Rect(name,parent,dimensions,position).gameObject.AddComponent<Text>();label.font=font;label.fontStyle=FontStyle.Normal;
            label.text=text;label.fontSize=size;label.color=Color.white;label.alignment=TextAnchor.MiddleCenter;
            label.raycastTarget=false;label.verticalOverflow=VerticalWrapMode.Overflow;
            var edge=label.gameObject.AddComponent<Outline>();edge.effectColor=outline;edge.effectDistance=new Vector2(2.5f,-2.5f);
            var shadow=label.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0,0.1f,0.3f,0.45f);shadow.effectDistance=new Vector2(0,-3);
            return label;
        }
        [MenuItem("Clutter Hunt/Build Settings Popup")]
        public static void Apply()
        {
            foreach(var id in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Sprites/UI/MainMenu/Settings"}))
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(id));
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();
            }
            font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var root=new GameObject("SettingsPopup",typeof(RectTransform),typeof(CanvasGroup));Stretch((RectTransform)root.transform);
            var view=root.AddComponent<SettingsPopupView>();var s=new SerializedObject(view);
            var dim=Image("DimBackground",root.transform,null,Vector2.zero,Vector2.zero);Stretch(dim.rectTransform);
            dim.preserveAspect=false;dim.color=new Color(0,0,0,profile.DimBackgroundAlpha);dim.raycastTarget=true;
            var content=Image("PopupContent",root.transform,Art("Background"),new Vector2(620,810),new Vector2(0,-12));
            var title=Image("TitleBar",content.transform,Art("TitleBar"),new Vector2(560,197),new Vector2(0,365));
            var ink=new Color32(0,40,110,255);
            Label("Title",title.transform,"Setting",56,Vector2.zero,new Vector2(450,110),ink);
            var inset=Image("Inset",content.transform,Art("Inset"),new Vector2(520,195),new Vector2(0,175));
            var buttons=s.FindProperty("preferenceButtons");buttons.arraySize=3;
            var off=s.FindProperty("offIndicators");off.arraySize=3;
            var names=new[]{"Music","Sound","Haptics"};
            for(var i=0;i<3;i++)
            {
                var icon=Image(names[i],inset.transform,Art(names[i]),new Vector2(112,112),new Vector2((i-1)*165,15));
                buttons.GetArrayElementAtIndex(i).objectReferenceValue=Button(icon);
                Label("Caption",icon.transform,names[i],34,new Vector2(0,-82),new Vector2(148,60),ink);
                var slash=Rect("Off",icon.transform,new Vector2(96,14),Vector2.zero);
                slash.localRotation=Quaternion.Euler(0,0,45);var graphic=slash.gameObject.AddComponent<SettingsOffSlash>();graphic.raycastTarget=false;
                off.GetArrayElementAtIndex(i).objectReferenceValue=slash.gameObject;slash.gameObject.SetActive(false);
            }
            var contact=Image("Contact",content.transform,Art("ContactButton"),new Vector2(520,153),new Vector2(0,-60));Button(contact);
            Image("Icon",contact.transform,Art("ContactIcon"),new Vector2(86,86),new Vector2(-165,0));
            Label("Caption",contact.transform,"Contact us",56,new Vector2(37,0),new Vector2(410,110),new Color32(0,85,0,255));
            var restore=Image("Restore",content.transform,Art("RestoreButton"),new Vector2(520,153),new Vector2(0,-215));Button(restore);
            var restoreText=Label("Caption",restore.transform,"Restore Purchases",50,Vector2.zero,new Vector2(470,110),ink);
            restoreText.resizeTextForBestFit=true;restoreText.resizeTextMinSize=32;restoreText.resizeTextMaxSize=50;
            var close=Image("Close",content.transform,Art("Close"),new Vector2(100,100),new Vector2(288,340));
            s.FindProperty("closeButton").objectReferenceValue=Button(close);
            s.FindProperty("content").objectReferenceValue=content.rectTransform;s.ApplyModifiedPropertiesWithoutUndo();
            root.SetActive(false);Directory.CreateDirectory("Assets/Resources/Prefabs/UI/Popups");
            PrefabUtility.SaveAsPrefabAsset(root,PopupPath);UnityEngine.Object.DestroyImmediate(root);
            var menu=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var safe=menu.transform.Find("Content/Layers/Pages/SafeArea");
                var old=safe.Find("SettingsButton");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
                var gear=Image("SettingsButton",safe,Art("Gear"),new Vector2(76,76),new Vector2(-60,-132));
                gear.rectTransform.anchorMin=gear.rectTransform.anchorMax=Vector2.one;
                var menuSerialized=new SerializedObject(menu.GetComponent<MainMenuView>());
                menuSerialized.FindProperty("settingsButton").objectReferenceValue=Button(gear);
                menuSerialized.FindProperty("popupHost").objectReferenceValue=menu.transform.Find("Content/Layers/Popups");
                menuSerialized.FindProperty("settingsPopupResource").stringValue=SettingsPopupView.ResourceKey;
                menuSerialized.ApplyModifiedPropertiesWithoutUndo();
                foreach(var name in new[]{"Coins","Energy"})
                {
                    var group=safe.Find("WalletHud/"+name);
                    ((RectTransform)group.Find("Icon")).anchoredPosition=new Vector2(-54,6);
                    ((RectTransform)group.Find("Add")).anchoredPosition=new Vector2(-38,-24);
                    var balance=(RectTransform)group.Find("AmountPanel/Balance");balance.sizeDelta=new Vector2(114,70);balance.anchoredPosition=new Vector2(12,0);
                }
                PrefabUtility.SaveAsPrefabAsset(menu,MainMenuBuilder.PrefabPath);
            }
            finally {PrefabUtility.UnloadPrefabContents(menu);}
            AssetDatabase.SaveAssets();
            foreach(var path in new[]{PopupPath,MainMenuBuilder.PrefabPath})
            {
                var report=UiPrefabValidator.Validate(path,profile,path==PopupPath?UiPrefabKind.Popup:UiPrefabKind.Page);
                Debug.Log(report.ToMultilineString());if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            }
            Debug.Log("SETTINGS_POPUP_BUILD_OK");
        }
    }
}
