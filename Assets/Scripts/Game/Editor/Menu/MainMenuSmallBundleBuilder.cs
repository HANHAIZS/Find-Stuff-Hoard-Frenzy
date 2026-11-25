using System;
using System.Text;
using GameFoundation.UI;
using GameFoundation.UI.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt.Editor
{
    public static class MainMenuSmallBundleBuilder
    {
        private const string ArtRoot = "Assets/Sprites/UI/MainMenu/Shop/Bundles/";
        private const string OffersPath = "Content/Layers/Pages/SafeArea/PageContent/ShopContent/ShopScroll/Viewport/Offers";
        private static Sprite Art(string name)
        {
            var value = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + name + ".png");
            if (value == null) throw new InvalidOperationException("Missing Small Bundle Sprite: " + name);
            return value;
        }
        private static string ProtectedSnapshot(GameObject root)
        {
            var result = new StringBuilder();
            foreach (var component in root.GetComponentsInChildren<Component>(true))
            {
                if (component == null || component is Transform || component is MainMenuView) continue;
                var path = AnimationUtility.CalculateTransformPath(component.transform, root.transform);
                if (path.StartsWith(OffersPath + "/Bundles")) continue;
                result.Append(path).Append('|').Append(component.GetType().FullName).Append('|').Append(EditorJsonUtility.ToJson(component)).AppendLine();
            }
            return result.ToString();
        }
        [MenuItem("Clutter Hunt/Build Small Bundle")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring Shop.");
            foreach (var name in new[] { "Header", "Background", "Coins" }) Art(name);
            var root = PrefabUtility.LoadPrefabContents(MainMenuBuilder.PrefabPath);
            try
            {
                var offers = root.transform.Find(OffersPath) as RectTransform;
                if (offers == null) throw new InvalidOperationException("Shop offers host is missing.");
                if (offers.Find("Bundles") != null) throw new InvalidOperationException("Small Bundle already authored; edit it in place.");
                var starter = offers.Find("StarterBundle") as RectTransform;
                var coins = offers.Find("CoinOffers") as RectTransform;
                if (starter == null || coins == null) throw new InvalidOperationException("Original Shop sections are missing.");
                var before = ProtectedSnapshot(root);
                var bundle = UnityEngine.Object.Instantiate(starter.gameObject, offers, false).GetComponent<RectTransform>();
                bundle.name = "Bundles"; bundle.SetSiblingIndex(starter.GetSiblingIndex() + 1);
                bundle.anchoredPosition = starter.anchoredPosition + Vector2.down * starter.sizeDelta.y;
                var header = bundle.Find("Header").GetComponent<Image>(); header.sprite = Art("Header");
                var headerText = header.transform.Find("Title").GetComponent<Text>(); headerText.text = "Bundles";
                headerText.GetComponent<Outline>().effectColor = new Color32(82, 0, 121, 255);
                var card = bundle.Find("Card"); card.name = "SmallBundle"; card.GetComponent<Image>().sprite = Art("Background");
                card.Find("Coins").GetComponent<Image>().sprite = Art("Coins");
                var quantity = card.Find("Coins/Quantity").GetComponent<Text>(); quantity.text = "2000";
                quantity.rectTransform.anchoredPosition = new Vector2(0, 6);
                foreach (Transform tool in card.Find("ToolsInset")) tool.Find("Quantity").GetComponent<Text>().text = "×1";
                card.Find("EnergyInset/InfiniteEnergy/Duration").GetComponent<Text>().text = "1h";
                var title = card.Find("Title").GetComponent<Text>(); title.text = "Small Bundle";
                title.GetComponent<Outline>().effectColor = new Color32(98, 10, 133, 255);
                card.Find("PriceButton/Price").GetComponent<Text>().text = "$4.99";
                UnityEngine.Object.DestroyImmediate(card.Find("DiscountBadge").gameObject);
                coins.anchoredPosition += Vector2.down * bundle.sizeDelta.y;
                offers.sizeDelta += Vector2.up * bundle.sizeDelta.y;
                var binding = new SerializedObject(root.GetComponent<MainMenuView>());
                binding.FindProperty("smallBundleButton").objectReferenceValue = card.Find("PriceButton").GetComponent<Button>();
                binding.ApplyModifiedPropertiesWithoutUndo();
                if (before != ProtectedSnapshot(root)) throw new InvalidOperationException("Protected Shop/menu components changed; prefab not saved.");
                PrefabUtility.SaveAsPrefabAsset(root, MainMenuBuilder.PrefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
            AssetDatabase.SaveAssets();
            var profile = AssetDatabase.LoadAssetAtPath<UiPrefabConventionProfile>("Assets/Settings/GameFoundation/ClutterHuntUiPrefabConvention.asset");
            var report = UiPrefabValidator.Validate(MainMenuBuilder.PrefabPath, profile, UiPrefabKind.Page);
            if (!report.IsValid) throw new InvalidOperationException(report.ToMultilineString());
            Debug.Log("SMALL_BUNDLE_BUILD_OK " + report.ToMultilineString());
        }
    }
}
