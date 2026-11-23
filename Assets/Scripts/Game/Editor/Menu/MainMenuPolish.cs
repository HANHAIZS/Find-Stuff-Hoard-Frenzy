using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuPolish
    {
        private static RectTransform Rect(string name,Transform parent,Vector2 size)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);rect.anchorMin=rect.anchorMax=Vector2.zero;
            rect.pivot=Vector2.zero;rect.sizeDelta=size;return rect;
        }
        private static void Remove(Transform parent,string name)
        {
            var child=parent.Find(name);if(child!=null)UnityEngine.Object.DestroyImmediate(child.gameObject);
        }
        private static RawImage Edge(string name,Transform parent)
        {
            var image=Rect(name,parent,new Vector2(267.5f,14.4f)).gameObject.AddComponent<RawImage>();
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/TopEdge.png");
            image.texture=sprite.texture;image.uvRect=new Rect(0.02f,0,0.96f,1);
            image.raycastTarget=false;return image;
        }
        [MenuItem("Clutter Hunt/Polish Main Menu")]
        public static void Apply()
        {
            const string fontPath="Assets/Art/Fonts/MikadoBlack.otf";
            var fontImporter=(TrueTypeFontImporter)AssetImporter.GetAtPath(fontPath);
            fontImporter.fontTextureCase=FontTextureCase.Dynamic;
            fontImporter.includeFontData=true;
            fontImporter.SaveAndReimport();
            var uiFont=AssetDatabase.LoadAssetAtPath<Font>(fontPath);
            const string asset="Assets/Sprites/UI/MainMenu/NavigationBase.png";
            var importer=(TextureImporter)AssetImporter.GetAtPath(asset);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.alphaIsTransparency=true;importer.mipmapEnabled=false;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.npotScale=TextureImporterNPOTScale.None;
            importer.maxTextureSize=2048;importer.SaveAndReimport();
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var pages=root.transform.Find("Content/Layers/Pages");
                var safe=pages.Find("SafeArea");var nav=safe.Find("Navigation");
                Remove(nav,"TopEdge");Remove(nav,"TopEdgeLeft");Remove(nav,"TopEdgeRight");Remove(nav,"SelectionFrame");Remove(nav,"GlossBackground");
                var underlay=pages.Find("BottomBar").GetComponent<Image>();
                underlay.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(asset);underlay.preserveAspect=false;
                var gloss=Rect("GlossBackground",nav,new Vector2(0,144));
                gloss.anchorMax=new Vector2(1,0);
                var glossImage=gloss.gameObject.AddComponent<Image>();glossImage.sprite=underlay.sprite;
                glossImage.preserveAspect=false;glossImage.raycastTarget=false;gloss.SetSiblingIndex(0);
                var left=Edge("TopEdgeLeft",nav);left.rectTransform.anchoredPosition=new Vector2(0,137.8f);left.transform.SetSiblingIndex(1);
                var right=Edge("TopEdgeRight",nav);right.rectTransform.anchoredPosition=new Vector2(452.5f,137.8f);right.transform.SetSiblingIndex(2);
                var frame=Rect("SelectionFrame",nav,new Vector2(188,184));frame.pivot=new Vector2(0.5f,0);frame.anchoredPosition=new Vector2(360,0);
                var selected=frame.gameObject.AddComponent<Image>();selected.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/SelectedTab.png");
                selected.preserveAspect=false;selected.raycastTarget=false;frame.SetSiblingIndex(3);
                foreach(var name in new[]{"Shop","Rank","Home","Team","Levels"})
                {
                    var tab=nav.Find(name+"Tab");Remove(tab,"InactiveBackground");Remove(tab,"SelectedBackground");Remove(tab,"Divider");
                    if(name!="Levels")
                    {
                        var divider=Rect("Divider",tab,new Vector2(1.2f,137));divider.anchorMin=divider.anchorMax=new Vector2(1,0);
                        var image=divider.gameObject.AddComponent<Image>();image.color=new Color(0,0.16f,0.55f,0.32f);image.raycastTarget=false;
                        divider.SetSiblingIndex(0);
                    }
                }
                foreach(var name in new[]{"Shop","Rank","Home","Team","Levels"})
                {
                    var caption=(RectTransform)nav.Find(name+"Tab/CaptionGroup");
                    caption.sizeDelta=new Vector2(caption.sizeDelta.x,46);
                }
                var view=root.GetComponent<MainMenuView>();var s=new SerializedObject(view);
                var tabBindings=s.FindProperty("tabs");
                for(var i=0;i<tabBindings.arraySize;i++)
                {
                    var button=tabBindings.GetArrayElementAtIndex(i).FindPropertyRelative("button").objectReferenceValue as Button;
                    var divider=button.transform.Find("Divider");
                    tabBindings.GetArrayElementAtIndex(i).FindPropertyRelative("divider").objectReferenceValue=
                        divider==null?null:divider.GetComponent<Image>();
                    if(divider!=null)divider.GetComponent<Image>().enabled=i!=1&&i!=2;
                }
                foreach(var label in root.GetComponentsInChildren<Text>(true))
                {
                    label.font=uiFont;
                    label.fontStyle=FontStyle.Normal;
                    label.verticalOverflow=VerticalWrapMode.Overflow;
                }
                s.FindProperty("selectionFrame").objectReferenceValue=frame;
                s.FindProperty("topEdgeLeft").objectReferenceValue=left.rectTransform;
                s.FindProperty("topEdgeRight").objectReferenceValue=right.rectTransform;
                s.FindProperty("topEdgeY").floatValue=137.8f;
                s.FindProperty("transitionSeconds").floatValue=0.22f;
                s.ApplyModifiedPropertiesWithoutUndo();
                var play=(RectTransform)safe.Find("PageContent/HomeContent/PlayButton");
                play.sizeDelta=new Vector2(380,184);play.anchoredPosition=new Vector2(0,s.FindProperty("selectedHeight").floatValue+21f);
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally {PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            MainMenuNavigationLayoutBuilder.Apply();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            Debug.Log(report.ToMultilineString());if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("MAIN_MENU_POLISH_OK");
        }
    }
}
