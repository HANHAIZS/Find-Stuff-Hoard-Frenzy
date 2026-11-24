using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuLevelsBuilder
    {
        private const string ArtRoot="Assets/Sprites/UI/MainMenu/Rank/";
        private static Sprite Art(string name)
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot+name+".png");
            if(sprite==null)throw new InvalidOperationException("Missing shared Levels sprite: "+name);return sprite;
        }
        private static RectTransform Rect(string name,Transform parent,Vector2 size,Vector2 position)
        {
            var r=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();r.SetParent(parent,false);
            r.sizeDelta=size;r.anchoredPosition=position;return r;
        }
        private static Image Picture(string name,Transform parent,Sprite sprite,Vector2 size,Vector2 pos)
        {
            var image=Rect(name,parent,size,pos).gameObject.AddComponent<Image>();image.sprite=sprite;
            image.preserveAspect=true;image.raycastTarget=false;return image;
        }
        private static void Caption(string name,Transform parent,string value,int size,Vector2 dimensions,Vector2 pos)
        {
            var text=Rect(name,parent,dimensions,pos).gameObject.AddComponent<Text>();
            text.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");text.fontStyle=FontStyle.Normal;
            text.text=value;text.fontSize=size;text.color=Color.white;text.alignment=TextAnchor.MiddleCenter;
            text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;
            var outline=text.gameObject.AddComponent<Outline>();outline.effectColor=new Color32(0,19,70,255);outline.effectDistance=new Vector2(3,-3);
        }
        [MenuItem("Clutter Hunt/Build Levels Header")]
        public static void Apply()
        {
            foreach(var name in new[]{"HeaderEdge","TitlePlate"})Art(name);
            var blue=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/NavigationBase.png");
            if(blue==null)throw new InvalidOperationException("Shared blue top-bar Sprite missing.");
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var levels=root.transform.Find("Content/Layers/Pages/SafeArea/PageContent/LevelsContent");
                var background=root.transform.Find("Content/Layers/Pages/Background");
                if(levels==null||background==null)throw new InvalidOperationException("Levels page hosts missing.");
                foreach(var key in new[]{"Heading","TitlePlate"})
                {var old=levels.Find(key);if(old!=null)UnityEngine.Object.DestroyImmediate(old.gameObject);}
                var oldBar=background.Find("LevelsTopBar");if(oldBar!=null)UnityEngine.Object.DestroyImmediate(oldBar.gameObject);
                var bar=Picture("LevelsTopBar",background,blue,new Vector2(0,160),Vector2.zero);
                var br=bar.rectTransform;br.anchorMin=new Vector2(0,1);br.anchorMax=Vector2.one;br.pivot=new Vector2(.5f,1);bar.preserveAspect=false;
                var edge=Picture("BottomEdge",bar.transform,Art("HeaderEdge"),new Vector2(0,14),Vector2.zero);
                edge.rectTransform.anchorMin=Vector2.zero;edge.rectTransform.anchorMax=Vector2.right;edge.preserveAspect=false;
                var plate=Picture("TitlePlate",levels,Art("TitlePlate"),new Vector2(400,130.76f),new Vector2(0,-165));
                plate.rectTransform.anchorMin=plate.rectTransform.anchorMax=new Vector2(.5f,1);
                Caption("Title",plate.transform,"Levels",48,new Vector2(360,76),new Vector2(0,4));
                for(var i=0;i<LevelCatalog.Count;i++)
                {
                    var button=levels.Find("Level"+(i+1).ToString("00")) as RectTransform;
                    if(button==null)throw new InvalidOperationException("Level entry button missing: "+i);
                    button.anchoredPosition=new Vector2(button.anchoredPosition.x,-330-i/2*180);
                }
                var s=new SerializedObject(root.GetComponent<MainMenuView>());
                s.FindProperty("levelsTopBar").objectReferenceValue=br;
                s.ApplyModifiedPropertiesWithoutUndo();bar.gameObject.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);
            Debug.Log(report.ToMultilineString());if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("LEVELS_HEADER_BUILD_OK");
        }
    }
}
