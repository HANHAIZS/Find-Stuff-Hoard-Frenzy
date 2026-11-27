using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt.Editor
{
    public static class PopupPurchasePriceStyling
    {
        public static void Apply(Text price)
        {
            if(price==null)throw new InvalidOperationException("Purchase Price text is missing.");
            foreach(var effect in price.GetComponents<BaseMeshEffect>())
                if(effect is Shadow || effect is RoundedTextOutline)UnityEngine.Object.DestroyImmediate(effect);
            price.font=AssetDatabase.LoadAssetAtPath<Font>("Assets/Art/Fonts/MikadoBlack.otf");
            price.color=new Color32(255,254,242,255);
            price.gameObject.AddComponent<PurchasePriceOutline>();
        }

        [MenuItem("Clutter Hunt/Style Popup Purchase Prices")]
        public static void ApplyAll()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play Mode before authoring.");
            foreach(var name in new[]{"EnergyShortagePopup","OutOfTimePopup","StorageFullFailurePopup","VictorySettlementPopup"})
            {
                var path="Assets/Resources/Prefabs/UI/Popups/"+name+".prefab";
                var root=PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var target=root.transform.Find(name=="VictorySettlementPopup"?"PopupContent/Settlement/Continue/Caption":
                        "PopupContent/"+(name=="StorageFullFailurePopup"?"Clear":"Buy")+"/Price");
                    if(target==null)throw new InvalidOperationException("Missing purchase Price: "+path);
                    Apply(target.GetComponent<Text>());PrefabUtility.SaveAsPrefabAsset(root,path);
                }
                finally{PrefabUtility.UnloadPrefabContents(root);}
            }
        }
    }
}
