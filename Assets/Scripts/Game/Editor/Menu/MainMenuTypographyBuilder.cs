using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuTypographyBuilder
    {
        internal static void StylePlayLabel(Text label)
        {
            const float referenceScale = 720f / 660f;
            const string referenceText = "Level 199";
            const int fontSize = 76;
            if (label.font == null) throw new InvalidOperationException("Start caption font is missing.");
            label.font.RequestCharactersInTexture(referenceText, fontSize, label.fontStyle);
            float cursor = 0, minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var character in referenceText)
            {
                CharacterInfo glyph;
                if (!label.font.GetCharacterInfo(character, out glyph, fontSize, label.fontStyle))
                    throw new InvalidOperationException("Missing start caption glyph: " + character);
                if (!char.IsWhiteSpace(character))
                {
                    minX = Mathf.Min(minX, cursor + glyph.minX);
                    maxX = Mathf.Max(maxX, cursor + glyph.maxX);
                    minY = Mathf.Min(minY, glyph.minY);
                    maxY = Mathf.Max(maxY, glyph.maxY);
                }
                cursor += glyph.advance;
            }
            var scale = new Vector3(232f * referenceScale / (maxX - minX),
                58.5f * referenceScale / (maxY - minY), 1);
            label.fontSize = fontSize;
            var textColor = (Color)new Color32(252, 254, 251, 255);
            textColor.a = .98f;
            label.color = textColor;
            label.rectTransform.localScale = scale;
            label.rectTransform.anchoredPosition = new Vector2(0, 6);
            var edgeColor = new Color32(4, 108, 2, 255);
            var outline = label.GetComponent<Outline>();
            if (outline == null) outline = label.gameObject.AddComponent<Outline>();
            outline.effectColor = edgeColor;
            outline.effectDistance = new Vector2(2.5f / scale.x, -2.5f / scale.y);
            outline.useGraphicAlpha = false;
            Shadow shadow = null;
            foreach (var effect in label.GetComponents<Shadow>())
                if (!(effect is Outline)) { shadow = effect; break; }
            if (shadow == null) shadow = label.gameObject.AddComponent<Shadow>();
            shadow.effectColor = edgeColor;
            shadow.effectDistance = new Vector2(2f * referenceScale / scale.x, 0);
            shadow.useGraphicAlpha = false;
        }

        [MenuItem("Clutter Hunt/Apply Start Button Caption Reference")]
        public static void ApplyPlayLabel()
        {
            var root = PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var label = root.transform.Find("Content/Layers/Pages/SafeArea/PageContent/HomeContent/PlayButton/ProgressLabel").GetComponent<Text>();
                StylePlayLabel(label);
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
        }
        [MenuItem("Clutter Hunt/Apply Reference Menu Typography")]
        public static void Apply()
        {
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var safe=root.transform.Find("Content/Layers/Pages/SafeArea");
                var energy=safe.Find("WalletHud/Energy/AmountPanel/Balance").GetComponent<Text>();
                energy.color=new Color32(173,93,45,255);
                var label=safe.Find("PageContent/HomeContent/PlayButton/ProgressLabel").GetComponent<Text>();
                StylePlayLabel(label);
                PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);Debug.Log(report.ToMultilineString());
            if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("MENU_TYPOGRAPHY_BUILD_OK");
        }
    }
}
