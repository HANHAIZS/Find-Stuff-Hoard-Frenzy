using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuTransitionBuilder
    {
        private static Sprite Art(string name)=>AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/Transition/"+name+".png");
        private static RectTransform Rect(string name,Transform parent,Vector2 min,Vector2 max)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.anchorMin=min;r.anchorMax=max;r.offsetMin=r.offsetMax=Vector2.zero;return r;
        }
        private static Image Image(string name,Transform parent,Sprite sprite,Vector2 min,Vector2 max)
        {
            var image=Rect(name,parent,min,max).gameObject.AddComponent<Image>();image.sprite=sprite;image.raycastTarget=false;return image;
        }
        [MenuItem("Clutter Hunt/Build Scene Transition")]
        public static void Apply()
        {
            foreach(var name in new[]{"Background","Logo","ProgressFrame","ProgressFill"})
            {
                var path="Assets/Sprites/UI/MainMenu/Transition/"+name+".png";
                AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;
                importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;
                if(name=="ProgressFill")importer.spriteBorder=new Vector4(29,0,29,0);
                importer.SaveAndReimport();
            }
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var host=root.transform.Find("Content/Layers/Blockers");
                var old=host.Find("Transition");if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);
                var transition=Rect("Transition",host,Vector2.zero,Vector2.one);
                var background=Image("Background",transition,Art("Background"),Vector2.one*0.5f,Vector2.one*0.5f);
                background.preserveAspect=true;background.raycastTarget=true;
                var fitter=background.gameObject.AddComponent<AspectRatioFitter>();fitter.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
                fitter.aspectRatio=1175f/1434f;
                var logo=Image("Logo",transition,Art("Logo"),new Vector2(0.5f,0.785f),new Vector2(0.5f,0.785f));logo.preserveAspect=true;
                logo.rectTransform.sizeDelta=new Vector2(374.4f,301.0981f);
                var frame=Image("ProgressFrame",transition,Art("ProgressFrame"),new Vector2(0.5f,0),new Vector2(0.5f,0));frame.preserveAspect=true;
                frame.rectTransform.sizeDelta=new Vector2(576,52.706f);frame.rectTransform.anchoredPosition=new Vector2(0,132.6f);
                var track=Rect("Track",frame.transform,new Vector2(0.024f,0.22f),new Vector2(0.976f,0.82f));
                var fill=Image("Fill",track,Art("ProgressFill"),Vector2.zero,Vector2.up);fill.type=UnityEngine.UI.Image.Type.Sliced;
                fill.rectTransform.pivot=new Vector2(0,0.5f);fill.rectTransform.sizeDelta=Vector2.zero;fill.rectTransform.anchoredPosition=Vector2.zero;fill.enabled=false;
                var text=Rect("Percent",frame.transform,new Vector2(0.02f,0.20f),new Vector2(0.98f,0.84f)).gameObject.AddComponent<Text>();
                text.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");text.fontStyle=FontStyle.Normal;
                text.text="0%";text.fontSize=34;text.color=Color.white;text.alignment=TextAnchor.MiddleCenter;
                text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;
                var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectColor=new Color(0.22f,0.11f,0,0.25f);shadow.effectDistance=new Vector2(0,-1);
                var s=new SerializedObject(root.GetComponent<MainMenuView>());
                s.FindProperty("sceneTransition").objectReferenceValue=transition;
                s.FindProperty("transitionLogo").objectReferenceValue=logo.rectTransform;
                s.FindProperty("transitionFrame").objectReferenceValue=frame.rectTransform;
                s.FindProperty("transitionTrack").objectReferenceValue=track;
                s.FindProperty("transitionFill").objectReferenceValue=fill;
                s.FindProperty("transitionPercent").objectReferenceValue=text;
                s.ApplyModifiedPropertiesWithoutUndo();transition.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally {PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            Debug.Log(report.ToMultilineString());if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            StartupTransitionBuilder.Apply();
            Debug.Log("SCENE_TRANSITION_BUILD_OK");
        }
    }
}
