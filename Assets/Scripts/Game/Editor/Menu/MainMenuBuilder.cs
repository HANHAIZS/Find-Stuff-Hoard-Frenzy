using System;
using System.IO;
using System.Linq;
using ClutterHunt;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ClutterHunt.Editor
{
    public static class MainMenuBuilder
    {
        public const string PrefabPath = "Assets/Prefabs/UI/MainMenuPage.prefab";
        private static Font font;
        private static Sprite Art(string name) => AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/" + name + ".png");
        private static RectTransform Rect(string name, Transform parent, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.sizeDelta = size; return rect;
        }
        private static RectTransform Stretch(string name, Transform parent)
        {
            var r = Rect(name, parent, Vector2.zero);
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero; return r;
        }
        private static Image Picture(string name, Transform parent, Sprite sprite, Vector2 size)
        {
            var image = Rect(name, parent, size).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false; image.preserveAspect = true; return image;
        }
        private static void Bottom(RectTransform r, Vector2 pivot, Vector2 position)
        {
            r.anchorMin = r.anchorMax = new Vector2(pivot.x, 0); r.pivot = pivot; r.anchoredPosition = position;
        }
        private static Text Caption(string name, Transform parent, string caption, int size)
        {
            var text = Stretch(name, parent).gameObject.AddComponent<Text>();
            text.text = caption; text.font = font; text.fontSize = size; text.fontStyle = FontStyle.Normal;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = Color.white; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color32(17, 65, 87, 255); outline.effectDistance = new Vector2(1.5f, -1.5f);
            return text;
        }
        private static Button Button(Image image)
        {
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
            return button;
        }
        private static void Bind(SerializedObject s, string field, UnityEngine.Object value) =>
            s.FindProperty(field).objectReferenceValue = value;
        [MenuItem("Clutter Hunt/Build Main Menu")]
        public static void Build()
        {
            foreach (var id in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites/UI/MainMenu" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(id);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 2048; importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            var root = new GameObject("MainMenuPage", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 1560); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var view = root.AddComponent<MainMenuView>(); var s = new SerializedObject(view);
            var content = Stretch("Content", root.transform);
            var layers = Stretch("Layers", content);
            var names = new[] { "Pages", "Panels", "Popups", "Guides", "Effects", "Toasts", "Blockers" };
            var hosts = new RectTransform[7];
            for (var i = 0; i < hosts.Length; i++)
            {
                hosts[i] = Stretch(names[i], layers);
                var group = hosts[i].gameObject.AddComponent<CanvasGroup>();
                group.interactable = group.blocksRaycasts = i != 4 && i != 5;
            }
            Bind(s, "pageInput", hosts[0].GetComponent<CanvasGroup>());
            var background = Stretch("Background", hosts[0]); background.offsetMin = new Vector2(0, s.FindProperty("barHeight").floatValue - 2f);
            var backgrounds = new Image[2];
            for (var i = 0; i < 2; i++)
            {
                var key = i == 0 ? "HomeBackground" : "CommonBackground";
                var im = Picture(key, background, Art(key), Vector2.zero);
                im.rectTransform.anchorMin = im.rectTransform.anchorMax = Vector2.one * 0.5f;
                var fit = im.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = im.sprite.rect.width / im.sprite.rect.height;
                backgrounds[i] = im;
                im.gameObject.SetActive(i == 0);
            }
            Bind(s, "homeBackground", backgrounds[0]); Bind(s, "commonBackground", backgrounds[1]);
            var bar = Picture("BottomBar", hosts[0], Art("TabBackground"), new Vector2(0,144));
            bar.preserveAspect = false; Bottom(bar.rectTransform, new Vector2(0.5f,0), Vector2.zero);
            bar.rectTransform.anchorMin = Vector2.zero; bar.rectTransform.anchorMax = new Vector2(1,0);
            Bind(s, "backgroundBar", bar.rectTransform);
            var safe = Stretch("SafeArea", hosts[0]); Bind(s, "safeArea", safe);
            var pageContainer = Stretch("PageContent", safe);
            var pages = new RectTransform[5]; var captions = new[] { "Shop", "Rank", "Home", "Team", "Levels" };
            for (var i = 0; i < 5; i++)
            {
                pages[i] = Stretch(captions[i] + "Content", pageContainer);
                if (i != 2)
                {
                    var titleRect = Rect("Heading", pages[i], new Vector2(640,90));
                    titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f,1);
                    titleRect.anchoredPosition = new Vector2(0,-130);
                    Caption("Title", titleRect, captions[i], 60);
                }
                pages[i].gameObject.SetActive(i == 2);
            }
            var play = Picture("PlayButton", pages[2], Art("PlayButton"), new Vector2(400,194));
            Bottom(play.rectTransform, new Vector2(0.5f,0), new Vector2(0,185));
            Bind(s, "playButton", Button(play));
            var playText = Caption("ProgressLabel", play.transform, "Level 1", 64);
            MainMenuTypographyBuilder.StylePlayLabel(playText);
            Bind(s, "playLabel", playText);
            var levelButtons = s.FindProperty("levelButtons"); levelButtons.arraySize = LevelCatalog.Count;
            for (var i = 0; i < LevelCatalog.Count; i++)
            {
                var im = Picture("Level" + (i+1).ToString("00"), pages[4], Art("PlayButton"),new Vector2(280,136));
                im.rectTransform.anchorMin = im.rectTransform.anchorMax = new Vector2(0.5f,1);
                im.rectTransform.anchoredPosition = new Vector2(i%2 == 0 ? -170 : 170, -330 - i/2 * 180);
                var button = Button(im);button.interactable = i == 0;
                var colors = button.colors;colors.disabledColor = new Color(0.4f,0.4f,0.4f,0.7f);button.colors=colors;
                var levelText = Caption("Caption", im.transform, "Level " + (i+1), playText.fontSize);
                levelText.color = playText.color;
                levelButtons.GetArrayElementAtIndex(i).objectReferenceValue = button;
            }
            var nav = Rect("Navigation", safe,new Vector2(0,184));
            Bottom(nav,new Vector2(0.5f,0),Vector2.zero);nav.anchorMin=Vector2.zero;nav.anchorMax=new Vector2(1,0);
            Bind(s,"navigation",nav);
            var edge=Picture("TopEdge",nav,Art("TopEdge"),new Vector2(0,14.4f));
            Bottom(edge.rectTransform,new Vector2(0.5f,0),new Vector2(0,137));
            edge.rectTransform.anchorMin=Vector2.zero;edge.rectTransform.anchorMax=new Vector2(1,0);edge.preserveAspect=false;
            var tabs=s.FindProperty("tabs");tabs.arraySize=5;
            var left=0f;
            for(var i=0;i<5;i++)
            {
                var width=i==2?188:133;var height=i==2?184:144;
                var hit=Picture(captions[i]+"Tab",nav,null,new Vector2(width,height));hit.color=Color.clear;
                Bottom(hit.rectTransform,Vector2.zero,new Vector2(left,0));left+=width;
                var button=Button(hit);button.transition=Selectable.Transition.None;
                var inactive=Picture("InactiveBackground",hit.transform,Art("TabBackground"),new Vector2(0,144));
                Bottom(inactive.rectTransform,new Vector2(0.5f,0),Vector2.zero);
                inactive.rectTransform.anchorMin=Vector2.zero;inactive.rectTransform.anchorMax=new Vector2(1,0);inactive.preserveAspect=false;
                var active=Picture("SelectedBackground",hit.transform,Art("SelectedTab"),Vector2.zero);
                active.preserveAspect=false;active.rectTransform.anchorMin=Vector2.zero;active.rectTransform.anchorMax=Vector2.one;
                active.rectTransform.offsetMin=active.rectTransform.offsetMax=Vector2.zero;
                active.color=new Color(1,1,1,i==2?1:0);
                var icon=Picture("Icon",hit.transform,Art(captions[i]),Vector2.one*(i==2?126:102));
                Bottom(icon.rectTransform,new Vector2(0.5f,0),new Vector2(0,i==2?40:20));
                var captionRect=Rect("CaptionGroup",hit.transform,new Vector2(0,38));
                Bottom(captionRect,new Vector2(0.5f,0),Vector2.zero);
                captionRect.anchorMin=Vector2.zero;captionRect.anchorMax=new Vector2(1,0);
                var group=captionRect.gameObject.AddComponent<CanvasGroup>();group.alpha=i==2?1:0;
                group.interactable=group.blocksRaycasts=false;Caption("Caption",captionRect,captions[i],30);
                var tab=tabs.GetArrayElementAtIndex(i);
                tab.FindPropertyRelative("button").objectReferenceValue=button;
                tab.FindPropertyRelative("icon").objectReferenceValue=icon.rectTransform;
                tab.FindPropertyRelative("caption").objectReferenceValue=group;
                tab.FindPropertyRelative("page").objectReferenceValue=pages[i].gameObject;
            }
            var toast = Picture("Notice",hosts[5],null,new Vector2(640,100));toast.color=new Color(0,0,0,0.75f);
            toast.rectTransform.anchoredPosition=new Vector2(0,400);
            Bind(s,"notice",Caption("Message",toast.transform,"",25));toast.gameObject.SetActive(false);
            var blocking=Picture("LoadingShield",hosts[6],null,Vector2.zero);
            blocking.color=new Color(0,0.05f,0.2f,0.5f);blocking.raycastTarget=true;
            blocking.rectTransform.anchorMin=Vector2.zero;blocking.rectTransform.anchorMax=Vector2.one;
            blocking.rectTransform.offsetMin=blocking.rectTransform.offsetMax=Vector2.zero;
            var loadText=Rect("LoadingLabel",blocking.transform,new Vector2(400,70));Caption("Text",loadText,"Loading…",38);
            Bind(s,"blocker",hosts[6].GetComponent<CanvasGroup>());hosts[6].gameObject.SetActive(false);
            s.ApplyModifiedPropertiesWithoutUndo();
            Directory.CreateDirectory("Assets/Prefabs/UI");
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);UnityEngine.Object.DestroyImmediate(root);
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var camera=new GameObject("Main Camera",typeof(Camera));camera.tag="MainCamera";
            camera.GetComponent<Camera>().orthographic=true;camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            camera.GetComponent<Camera>().backgroundColor=new Color32(0,30,110,255);camera.transform.position=new Vector3(0,0,-10);
            var light=new GameObject("Main Light",typeof(Light)).GetComponent<Light>();light.type=LightType.Directional;
            new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/MainMenu.unity");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity",true)}
                .Concat(EditorBuildSettings.scenes.Where(x=>x.path!="Assets/Scenes/MainMenu.unity")).ToArray();
            for(var i=1;i<=LevelCatalog.Count;i++)
            {
                var levelScene=EditorSceneManager.OpenScene("Assets/Scenes/"+LevelCatalog.SceneName(i)+".unity");
                var levelView=UnityEngine.Object.FindObjectOfType<FirstLevelView>();
                var levelSerialized=new SerializedObject(levelView);
                levelSerialized.FindProperty("homeNavigationIcon").objectReferenceValue=Art("Home");
                levelSerialized.FindProperty("interfaceFont").objectReferenceValue=font;
                levelSerialized.ApplyModifiedPropertiesWithoutUndo();EditorSceneManager.SaveScene(levelScene);
            }
            EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
            AssetDatabase.SaveAssets();
            MainMenuPolish.Apply();
            MainMenuWalletBuilder.Apply();
            MainMenuSettingsBuilder.Apply();
            MainMenuTransitionBuilder.Apply();
            MainMenuShopBuilder.Apply();
            MainMenuRankBuilder.Apply();
            MainMenuTeamBuilder.Apply();
            MainMenuLevelsBuilder.Apply();
            MainMenuShopHeaderBuilder.Apply();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(PrefabPath,profile,UiPrefabKind.Page);
            Debug.Log(report.ToMultilineString());
            if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("MAIN_MENU_BUILD_OK");
        }
    }
}
