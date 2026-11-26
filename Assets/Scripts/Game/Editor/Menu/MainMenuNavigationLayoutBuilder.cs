using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt.Editor
{
    public static class MainMenuNavigationLayoutBuilder
    {
        private const string EdgeFreePath="Assets/Sprites/UI/MainMenu/NavigationBaseEdgeFree.asset";
        private static Sprite EdgeFreeBackground()
        {
            var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(EdgeFreePath);
            if(sprite!=null)return sprite;
            var source=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Sprites/UI/MainMenu/NavigationBase.png");
            if(source==null)throw new InvalidOperationException("Missing navigation background Sprite.");
            var rect=source.rect;var trim=Mathf.Ceil(rect.width*.02f);
            sprite=Sprite.Create(source.texture,new Rect(rect.x+trim,rect.y,rect.width-2*trim,rect.height),new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
            sprite.name="Navigation Base Edge Free";AssetDatabase.CreateAsset(sprite,EdgeFreePath);return sprite;
        }
        public static void RemoveOuterRims()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring navigation.");
            var sprite=EdgeFreeBackground();var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                root.transform.Find("Content/Layers/Pages/BottomBar").GetComponent<Image>().sprite=sprite;
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);AssetDatabase.SaveAssets();
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
        }
        [MenuItem("Clutter Hunt/Adapt Main Menu Navigation")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring navigation.");
            const string art = "Assets/Sprites/UI/MainMenu/SelectedTab.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(art);
            // Preserve the raised crest and outer rim; keep the authored fixed-height selected surface.
            importer.spriteBorder = new Vector4(32f, 16f, 32f, 282f);
            importer.SaveAndReimport();
            var root = PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<MainMenuView>(); var serialized = new SerializedObject(view);
                var pages = root.transform.Find("Content/Layers/Pages");
                var bar = (RectTransform)serialized.FindProperty("backgroundBar").objectReferenceValue;
                bar.GetComponent<Image>().sprite=EdgeFreeBackground();
                var frame = (RectTransform)serialized.FindProperty("selectionFrame").objectReferenceValue;
                var nav = (RectTransform)serialized.FindProperty("navigation").objectReferenceValue;
                var play = (RectTransform)((Button)serialized.FindProperty("playButton").objectReferenceValue).transform;
                var playGap = play.anchoredPosition.y - serialized.FindProperty("selectedHeight").floatValue;
                const float normalHeight = 128f, selectedHeight = 168f;
                // Extend the page artwork behind the top rim to avoid an exposed camera strip.
                var background = (RectTransform)pages.Find("Background");
                background.offsetMin = new Vector2(background.offsetMin.x, normalHeight - 2f);
                serialized.FindProperty("barHeight").floatValue = normalHeight;
                serialized.FindProperty("selectedHeight").floatValue = selectedHeight;
                serialized.FindProperty("topEdgeY").floatValue = normalHeight - 6.2f;
                nav.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, selectedHeight);
                bar.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, normalHeight);
                frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, selectedHeight);
                play.anchoredPosition = new Vector2(play.anchoredPosition.x, selectedHeight + playGap);
                foreach (var edgeName in new[] { "TopEdgeLeft", "TopEdgeRight" })
                {
                    var edge = (RectTransform)nav.Find(edgeName);
                    edge.anchoredPosition = new Vector2(edge.anchoredPosition.x, normalHeight - 6.2f);
                }
                nav.Find("GlossBackground").gameObject.SetActive(false);
                var image = frame.GetComponent<Image>(); image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 78f / (selectedHeight - normalHeight);
                var fill = (RectTransform)pages.Find("NavigationUnderlay");
                if (fill == null)
                {
                    fill = new GameObject("NavigationUnderlay", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                    fill.SetParent(pages, false);
                }
                fill.anchorMin = bar.anchorMin; fill.anchorMax = bar.anchorMax; fill.pivot = bar.pivot;
                fill.sizeDelta = bar.sizeDelta; fill.anchoredPosition = bar.anchoredPosition;
                fill.SetAsFirstSibling();
                fill.SetSiblingIndex(bar.GetSiblingIndex() - 1);
                var backdrop = fill.GetComponent<Image>(); backdrop.color = new Color32(0, 104, 247, 255); backdrop.raycastTarget = false;
                serialized.FindProperty("navigationUnderlay").objectReferenceValue = fill;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }
    }
}
