using System;
using System.Linq;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class StartupTransitionBuilder
    {
        public const string StartupPrefab="Assets/Prefabs/UI/StartupPage.prefab";
        public const string StartupScene="Assets/Scenes/Startup.unity";
        public const string LevelArt="Assets/Sprites/UI/MainMenu/Transition/LevelBackground.png";
        private static RectTransform Stretch(string name,Transform parent)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        private static void Bind(SerializedObject data,string field,UnityEngine.Object value){data.FindProperty(field).objectReferenceValue=value;}
        private static void AddSkipControl(GameObject startup)
        {
            var host=startup.transform.Find("Content/Layers/Blockers/Transition");
            var existing=host.Find("Skip");
            Button button;
            if(existing!=null)button=existing.GetComponent<Button>();
            else
            {
                var rect=Stretch("Skip",host);rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one;
                rect.sizeDelta=new Vector2(150,60);rect.anchoredPosition=new Vector2(-24,-16);
                var hit=rect.gameObject.AddComponent<Image>();hit.color=Color.clear;hit.raycastTarget=true;hit.canvasRenderer.cullTransparentMesh=false;
                button=rect.gameObject.AddComponent<Button>();button.targetGraphic=hit;button.transition=Selectable.Transition.None;button.navigation=new Navigation{mode=Navigation.Mode.None};
                var caption=Stretch("Caption",rect).gameObject.AddComponent<Text>();caption.rectTransform.offsetMax=new Vector2(-40,0);
                caption.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");caption.text="Skip";caption.fontSize=38;
                caption.color=Color.white;caption.alignment=TextAnchor.MiddleLeft;caption.raycastTarget=false;
                var icon=Stretch("Next Icon",rect);icon.anchorMin=icon.anchorMax=new Vector2(1,.5f);icon.pivot=new Vector2(.5f,.5f);
                icon.sizeDelta=new Vector2(28,24);icon.anchoredPosition=new Vector2(-18,0);
                var symbol=icon.gameObject.AddComponent<StartupSkipIcon>();symbol.color=Color.white;symbol.raycastTarget=false;
            }
            var data=new SerializedObject(startup.GetComponent<StartupView>());Bind(data,"skipButton",button);data.ApplyModifiedPropertiesWithoutUndo();
        }
        public static void ApplySkipButton()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Stop Play Mode first.");
            var root=PrefabUtility.LoadPrefabContents(StartupPrefab);
            try{AddSkipControl(root);PrefabUtility.SaveAsPrefabAsset(root,StartupPrefab);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Clutter Hunt/Build Startup and Level Transition")]
        public static void Apply()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play Mode before authoring transitions.");
            AssetDatabase.ImportAsset(LevelArt,ImportAssetOptions.ForceSynchronousImport);
            var importer=(TextureImporter)AssetImporter.GetAtPath(LevelArt);
            if(importer==null)throw new InvalidOperationException("Missing level transition artwork: "+LevelArt);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
            importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.alphaIsTransparency=true;importer.SaveAndReimport();
            var art=AssetDatabase.LoadAssetAtPath<Sprite>(LevelArt);
            var menu=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            GameObject startup=null;
            try
            {
                startup=new GameObject("StartupPage",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                startup.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
                var scaler=startup.GetComponent<CanvasScaler>();EditorUtility.CopySerialized(menu.GetComponent<CanvasScaler>(),scaler);
                var view=startup.AddComponent<StartupView>();var content=Stretch("Content",startup.transform);var layers=Stretch("Layers",content);
                Transform host=null;
                foreach(var name in new[]{"Pages","Panels","Popups","Guides","Effects","Toasts","Blockers"})
                {
                    var layer=Stretch(name,layers);var group=layer.gameObject.AddComponent<CanvasGroup>();
                    group.interactable=group.blocksRaycasts=name=="Blockers";if(name=="Blockers")host=layer;
                }
                var transition=UnityEngine.Object.Instantiate(menu.transform.Find("Content/Layers/Blockers/Transition").gameObject,host,false);
                transition.name="Transition";transition.SetActive(true);
                var oldArt=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Transition/Background.png");
                var bg=transition.transform.Find("Background").GetComponent<Image>();bg.sprite=oldArt;
                bg.GetComponent<AspectRatioFitter>().aspectRatio=oldArt.rect.width/oldArt.rect.height;
                var failure=Stretch("FailureMessage",transition.transform).gameObject.AddComponent<Text>();
                failure.rectTransform.anchorMin=new Vector2(.08f,.17f);failure.rectTransform.anchorMax=new Vector2(.92f,.25f);failure.rectTransform.offsetMin=failure.rectTransform.offsetMax=Vector2.zero;
                failure.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");failure.fontSize=30;failure.alignment=TextAnchor.MiddleCenter;failure.color=Color.white;failure.raycastTarget=false;
                var retry=Stretch("Retry",transition.transform);retry.anchorMin=retry.anchorMax=new Vector2(.5f,.3f);retry.sizeDelta=new Vector2(260,72);
                var picture=retry.gameObject.AddComponent<Image>();picture.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Shop/PurchasePopup/ContinueButton.png");picture.preserveAspect=true;
                var button=retry.gameObject.AddComponent<Button>();button.targetGraphic=picture;
                var caption=Stretch("Caption",retry).gameObject.AddComponent<Text>();caption.text="Retry";caption.font=failure.font;caption.fontSize=32;caption.color=Color.white;caption.alignment=TextAnchor.MiddleCenter;caption.raycastTarget=false;
                var data=new SerializedObject(view);
                Bind(data,"transitionLogo",transition.transform.Find("Logo"));Bind(data,"transitionFrame",transition.transform.Find("ProgressFrame"));
                Bind(data,"transitionTrack",transition.transform.Find("ProgressFrame/Track"));Bind(data,"transitionFill",transition.transform.Find("ProgressFrame/Track/Fill").GetComponent<Image>());
                Bind(data,"transitionPercent",transition.transform.Find("ProgressFrame/Percent").GetComponent<Text>());Bind(data,"retryButton",button);Bind(data,"failureMessage",failure);data.ApplyModifiedPropertiesWithoutUndo();
                failure.gameObject.SetActive(false);retry.gameObject.SetActive(false);
                AddSkipControl(startup);
                PrefabUtility.SaveAsPrefabAsset(startup,StartupPrefab);
                var levelBackground=menu.transform.Find("Content/Layers/Blockers/Transition/Background").GetComponent<Image>();levelBackground.sprite=art;
                levelBackground.GetComponent<AspectRatioFitter>().aspectRatio=art.rect.width/art.rect.height;
                PrefabUtility.SaveAsPrefabAsset(menu,MainMenuBuilder.PrefabPath);
            }
            finally{if(startup!=null)UnityEngine.Object.DestroyImmediate(startup);PrefabUtility.UnloadPrefabContents(menu);}
            var previous=SceneManager.GetActiveScene();var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            try
            {
                var instance=PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(StartupPrefab),scene) as GameObject;
                var camera=new GameObject("Main Camera",typeof(Camera));SceneManager.MoveGameObjectToScene(camera,scene);camera.tag="MainCamera";camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;camera.GetComponent<Camera>().backgroundColor=new Color(.02f,.25f,1f);camera.transform.position=new Vector3(0,0,-10);
                var light=new GameObject("Directional Light",typeof(Light));light.GetComponent<Light>().type=LightType.Directional;SceneManager.MoveGameObjectToScene(light,scene);
                var events=new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));SceneManager.MoveGameObjectToScene(events,scene);
                EditorSceneManager.SaveScene(scene,StartupScene);
            }
            finally{EditorSceneManager.CloseScene(scene,true);if(previous.IsValid()&&previous.isLoaded)SceneManager.SetActiveScene(previous);}
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(StartupScene,true)}.Concat(EditorBuildSettings.scenes.Where(s=>s.path!=StartupScene)).ToArray();
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            foreach(var path in new[]{StartupPrefab,MainMenuBuilder.PrefabPath})
            {
                var report=UiPrefabValidator.Validate(path,profile,UiPrefabKind.Page);if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            }
            Debug.Log("STARTUP_AND_LEVEL_TRANSITION_BUILD_OK");
        }
    }
}
