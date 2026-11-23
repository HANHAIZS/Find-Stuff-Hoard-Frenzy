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
            label.fontSize=64;label.color=new Color32(252,254,251,255);
            label.rectTransform.localScale=new Vector3(.94f,1,1);
            label.rectTransform.anchoredPosition=new Vector2(0,6);
            var outline=label.GetComponent<Outline>();outline.effectColor=new Color32(0,125,0,255);outline.effectDistance=new Vector2(2.5f,-2.5f);
            Shadow shadow=null;
            foreach(var effect in label.GetComponents<Shadow>())if(!(effect is Outline)){shadow=effect;break;}
            if(shadow==null)shadow=label.gameObject.AddComponent<Shadow>();
            shadow.effectColor=new Color32(0,102,0,255);shadow.effectDistance=new Vector2(0,-3);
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
