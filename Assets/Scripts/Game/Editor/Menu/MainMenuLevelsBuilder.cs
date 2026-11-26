using System;
using System.IO;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    // Retain the existing entry point so a complete menu rebuild reproduces Map.
    public static class MainMenuLevelsBuilder
    {
        private const string ArtRoot="Assets/Sprites/UI/MainMenu/Map/";
        private static readonly string[] Names={"House and Yard","Garage and Tools","Kitchen and Baking","Living Room and Leisure","Beach and Bay","Patio and Garden"};
        private static readonly string[] Images={"HouseMessy","Garage","Kitchen","LivingRoom","Beach","Patio"};
        private static Sprite Art(string name)
        {
            var s=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+name+".png");
            if(s==null)throw new InvalidOperationException("Missing Map Sprite: "+name);return s;
        }
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 pos)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);r.sizeDelta=size;r.anchoredPosition=pos;return r;
        }
        private static void Stretch(RectTransform r){r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;}
        private static Image Picture(string name,Transform parent,Sprite sprite,Vector2 size,Vector2 pos)
        {
            var image=Rect(name,parent,size,pos).gameObject.AddComponent<Image>();image.sprite=sprite;image.preserveAspect=false;image.raycastTarget=false;return image;
        }
        private static void Top(Image image){image.rectTransform.anchorMin=image.rectTransform.anchorMax=new Vector2(.5f,1);}
        private static Text Caption(string name,Transform parent,string value,int size,Vector2 dimensions,Vector2 pos)
        {
            var t=Rect(name,parent,dimensions,pos).gameObject.AddComponent<Text>();t.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            t.text=value;t.fontSize=size;t.color=Color.white;t.alignment=TextAnchor.MiddleCenter;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Truncate;
            var outline=t.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(112,48,9,255);outline.effectDistance=new Vector2(2,-2);return t;
        }
        private static void StyleRibbonTitle(Text title)
        {
            const float availableWidth = 496f;
            title.rectTransform.sizeDelta = new Vector2(availableWidth, 116f);
            title.rectTransform.anchoredPosition = new Vector2(0f, 38f);
            title.resizeTextForBestFit = false;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.fontSize = 56;
            while (title.fontSize > 1 && title.preferredWidth > availableWidth)
                title.fontSize--;

            StyleRibbonEdge(title);
        }

        private static void StyleRibbonEdge(Text title)
        {
            foreach (var effect in title.GetComponents<Shadow>())
                UnityEngine.Object.DestroyImmediate(effect);
            if (title.GetComponent<MapRibbonTitleCurve>() == null)
                title.gameObject.AddComponent<MapRibbonTitleCurve>();
            var edge = title.GetComponent<MapRibbonTitleOutline>();
            if (edge == null) edge = title.gameObject.AddComponent<MapRibbonTitleOutline>();
            // The curve must transform the original glyph quads before stroke expansion.
            var modifiers = title.GetComponents<BaseMeshEffect>();
            if (System.Array.IndexOf(modifiers, edge) < System.Array.IndexOf(modifiers, title.GetComponent<MapRibbonTitleCurve>()))
                ComponentUtility.MoveComponentDown(edge);
            title.SetVerticesDirty();
        }

        [MenuItem("Clutter Hunt/Apply Map Ribbon Titles")]
        public static void ApplyRibbonTitles() { ApplyRibbonTitles(false); }

        [MenuItem("Clutter Hunt/Apply Map Ribbon Edges")]
        public static void ApplyRibbonEdges() { ApplyRibbonTitles(true); }

        private static void ApplyRibbonTitles(bool edgesOnly)
        {
            var root = PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var content = root.transform.Find("Content/Layers/Pages/SafeArea/PageContent/LevelsContent/MapScroll/Viewport/Content");
                if (content == null || content.childCount != Names.Length)
                    throw new InvalidOperationException("Map cards are missing.");

                foreach (Transform card in content)
                {
                    var title = card.Find("Ribbon/Name")?.GetComponent<Text>();
                    if (title == null)
                        throw new InvalidOperationException("Map ribbon title is missing on " + card.name);
                    if (edgesOnly) StyleRibbonEdge(title);
                    else StyleRibbonTitle(title);
                }

                PrefabUtility.SaveAsPrefabAsset(root, MainMenuBuilder.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void ImportArt()
        {
            foreach(var path in Directory.GetFiles(ArtRoot,"*.png"))
            {
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var t=(TextureImporter)AssetImporter.GetAtPath(path);t.textureType=TextureImporterType.Sprite;t.spriteImportMode=SpriteImportMode.Single;
                t.alphaIsTransparency=true;t.mipmapEnabled=false;t.maxTextureSize=1024;t.filterMode=FilterMode.Bilinear;t.textureCompression=TextureImporterCompression.Uncompressed;t.SaveAndReimport();
            }
            foreach(var name in Images)Art(name);
            foreach(var name in new[]{"RibbonActive","RibbonLocked","FrameActive","FrameLocked","CardBacking","ProgressSlot","ProgressFill","HouseClean"})Art(name);
        }
        [MenuItem("Clutter Hunt/Build Map Page")]
        public static void Apply()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring Map.");
            ImportArt();var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var page=root.transform.Find("Content/Layers/Pages/SafeArea/PageContent/LevelsContent");
                var background=root.transform.Find("Content/Layers/Pages/Background");
                if(page==null||background==null)throw new InvalidOperationException("Existing Map page hosts missing.");
                for(var i=page.childCount-1;i>=0;i--)if(page.GetChild(i).name!="TitlePlate")UnityEngine.Object.DestroyImmediate(page.GetChild(i).gameObject);
                var plate=page.Find("TitlePlate");
                if(plate==null)
                {
                    var p=Picture("TitlePlate",page,AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Rank/TitlePlate.png"),new Vector2(400,130.76f),new Vector2(0,-165));
                    p.rectTransform.anchorMin=p.rectTransform.anchorMax=new Vector2(.5f,1);plate=p.transform;
                    Caption("Title",plate,"Map",48,new Vector2(360,76),new Vector2(0,4));
                }
                plate.Find("Title").GetComponent<Text>().text="Map";
                var bar=background.Find("LevelsTopBar") as RectTransform;
                if(bar==null)
                {
                    var b=Picture("LevelsTopBar",background,AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/NavigationBase.png"),new Vector2(0,160),Vector2.zero);bar=b.rectTransform;
                    bar.anchorMin=new Vector2(0,1);bar.anchorMax=Vector2.one;bar.pivot=new Vector2(.5f,1);
                    var edge=Picture("BottomEdge",bar,AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Rank/HeaderEdge.png"),new Vector2(0,14),Vector2.zero);
                    edge.rectTransform.anchorMin=Vector2.zero;edge.rectTransform.anchorMax=Vector2.right;
                }
                var scrollRoot=Rect("MapScroll",page,Vector2.zero,Vector2.zero);Stretch(scrollRoot);scrollRoot.offsetMin=new Vector2(0,200);scrollRoot.offsetMax=new Vector2(0,-244);
                var scroll=scrollRoot.gameObject.AddComponent<ScrollRect>();scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=42;
                var viewport=Rect("Viewport",scrollRoot,Vector2.zero,Vector2.zero);Stretch(viewport);
                var hit=viewport.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;hit.canvasRenderer.cullTransparentMesh=false;
                viewport.gameObject.AddComponent<RectMask2D>();
                var content=Rect("Content",viewport,new Vector2(0,3516),Vector2.zero);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);
                scroll.viewport=viewport;scroll.content=content;
                var s=new SerializedObject(root.GetComponent<MainMenuView>());
                s.FindProperty("levelsTopBar").objectReferenceValue=bar;s.FindProperty("mapScroll").objectReferenceValue=scroll;
                foreach(var pair in new[]{new[]{"mapRibbonActive","RibbonActive"},new[]{"mapRibbonLocked","RibbonLocked"},new[]{"mapFrameActive","FrameActive"},new[]{"mapFrameLocked","FrameLocked"},new[]{"mapHouseMessy","HouseMessy"},new[]{"mapHouseClean","HouseClean"}})s.FindProperty(pair[0]).objectReferenceValue=Art(pair[1]);
                var cards=s.FindProperty("mapCards");cards.arraySize=Names.Length;
                for(var i=0;i<Names.Length;i++)
                {
                    var card=Rect("Map"+(i+1).ToString("00"),content,new Vector2(696,556),new Vector2(0,-20-(Names.Length-1-i)*584));card.anchorMin=card.anchorMax=new Vector2(.5f,1);card.pivot=new Vector2(.5f,1);
                    var window=Picture("Window",card,Art("CardBacking"),new Vector2(616,430),new Vector2(0,-305));Top(window);window.gameObject.AddComponent<Mask>().showMaskGraphic=true;
                    var art=Picture("Artwork",window.transform,Art(Images[i]),Vector2.zero,Vector2.zero);Stretch(art.rectTransform);
                    var fit=art.gameObject.AddComponent<AspectRatioFitter>();fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;fit.aspectRatio=art.sprite.rect.width/art.sprite.rect.height;
                    var frame=Picture("Frame",card,Art(i==0?"FrameActive":"FrameLocked"),new Vector2(660,474),new Vector2(0,-305));
                    Top(frame);var ribbon=Picture("Ribbon",card,Art(i==0?"RibbonActive":"RibbonLocked"),new Vector2(696,196),new Vector2(0,-98));
                    Top(ribbon);
                    var title = Caption("Name", ribbon.transform, Names[i], 56, new Vector2(500, 116), Vector2.zero);
                    StyleRibbonTitle(title);
                    var progress=Picture("Progress",card,Art("ProgressSlot"),new Vector2(350,44),new Vector2(0,-483));
                    Top(progress);var fill=Picture("Fill",progress.transform,Art("ProgressFill"),new Vector2(342,36),Vector2.zero);fill.type=Image.Type.Filled;fill.fillMethod=Image.FillMethod.Horizontal;fill.fillOrigin=0;fill.fillAmount=0;
                    var count=Caption("Count",progress.transform,"0/20",32,new Vector2(310,64),Vector2.zero);count.verticalOverflow=VerticalWrapMode.Overflow;count.GetComponent<Outline>().effectColor=new Color32(0,88,0,255);
                    progress.gameObject.SetActive(i==0);
                    var entry=cards.GetArrayElementAtIndex(i);
                    foreach(var pair in new[]{new object[]{"root",card},new object[]{"ribbon",ribbon},new object[]{"frame",frame},new object[]{"artwork",art},new object[]{"fill",fill},new object[]{"count",count},new object[]{"progress",progress.gameObject}})entry.FindPropertyRelative((string)pair[0]).objectReferenceValue=(UnityEngine.Object)pair[1];
                }
                var caption=(CanvasGroup)s.FindProperty("tabs").GetArrayElementAtIndex(4).FindPropertyRelative("caption").objectReferenceValue;caption.GetComponentInChildren<Text>(true).text="Map";
                s.ApplyModifiedPropertiesWithoutUndo();plate.SetAsLastSibling();bar.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());Debug.Log("MAP_BUILD_OK "+report.ToMultilineString());
        }
    }
}
