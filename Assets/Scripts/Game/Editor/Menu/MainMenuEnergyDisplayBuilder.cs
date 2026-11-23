using System;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuEnergyDisplayBuilder
    {
        internal static void Patch(GameObject root)
        {
            var energy=root.transform.Find("Content/Layers/Pages/SafeArea/WalletHud/Energy");
            if(energy==null)throw new InvalidOperationException("Energy HUD missing.");
            var icon=energy.Find("Icon");var count=icon.Find("Count");
            if(count==null)
            {
                var r=new GameObject("Count",typeof(RectTransform)).GetComponent<RectTransform>();
                r.SetParent(icon,false);r.sizeDelta=new Vector2(62,62);r.anchoredPosition=new Vector2(0,2);
                count=r;count.gameObject.AddComponent<Text>();
            }
            var text=count.GetComponent<Text>();text.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            text.text="5";text.fontStyle=FontStyle.Normal;text.fontSize=44;text.color=Color.white;text.alignment=TextAnchor.MiddleCenter;
            text.horizontalOverflow=HorizontalWrapMode.Overflow;text.verticalOverflow=VerticalWrapMode.Overflow;text.raycastTarget=false;
            var outline=text.GetComponent<Outline>();if(outline==null)outline=text.gameObject.AddComponent<Outline>();
            outline.effectColor=new Color32(117,12,5,255);outline.effectDistance=new Vector2(2,-2);
            var timer=energy.Find("AmountPanel/Balance").GetComponent<Text>();
            timer.text="FULL";timer.fontSize=36;timer.resizeTextMaxSize=36;timer.color=new Color32(173,93,45,255);
            var so=new SerializedObject(root.GetComponent<MainMenuView>());so.FindProperty("energyCountLabel").objectReferenceValue=text;so.ApplyModifiedPropertiesWithoutUndo();
        }
        [MenuItem("Clutter Hunt/Update Energy Countdown Display")]
        public static void Apply()
        {
            var root=PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try{Patch(root);PrefabUtility.SaveAsPrefabAsset(root,MainMenuBuilder.PrefabPath);}
            finally{PrefabUtility.UnloadPrefabContents(root);}
            AssetDatabase.SaveAssets();
            var profile=AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report=UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath,profile,UiPrefabKind.Page);Debug.Log(report.ToMultilineString());
            if(!report.IsValid)throw new InvalidOperationException(report.ToMultilineString());Debug.Log("ENERGY_COUNTDOWN_BUILD_OK");
        }
    }
}
