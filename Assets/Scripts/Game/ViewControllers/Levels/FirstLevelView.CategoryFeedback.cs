using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string categoryToastResource = "Prefabs/UI/Toasts/LevelCategoryToast";
        private static readonly Color CategoryInk = new Color32(18, 59, 120, 255);
        private readonly Dictionary<int, string> categoryNames = new Dictionary<int, string>();
        private LevelCategoryToastView categoryToast;
        private int categoryFeedbackVersion;
        private string warnedCategoryToastResource;

        private void InitializeCategoryNames()
        {
            categoryNames.Clear();
            foreach (var order in definition.orders)
                categoryNames[order.category] = LevelCategoryNames.English(order.label);
        }

        private string CategoryName(int category) => categoryNames.TryGetValue(category, out var name) ? name : "Items";

        private void ApplyCategoryTypography(Text label)
        {
            label.font = font;
            label.color = CategoryInk;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 22;
            label.resizeTextMaxSize = label.fontSize;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
        }

        private void ShowStashCategory(Pickup pickup)
        {
            if (!isActiveAndEnabled || pickup.Status != PickupStatus.Stash || pickup.Item < 0 || pickup.Item >= definition.placements.Length) return;
            if (categoryToast == null) BuildCategoryToast();
            var shape = definition.shapes[definition.placements[pickup.Item].shape];
            var destination = pickup.Destination >= 0 && pickup.Destination < stashIcons.Length ? stashIcons[pickup.Destination] : null;
            categoryToast.Show(CategoryName(shape.category), destination == null ? null : destination.rectTransform);
        }

        private void CancelCategoryFeedback()
        {
            categoryFeedbackVersion++;
            categoryToast?.Hide();
        }

        private void BuildCategoryToast()
        {
            var parent = popups.parent.Find("Toasts");
            var prefab = string.IsNullOrEmpty(categoryToastResource) ? null : Resources.Load<GameObject>(categoryToastResource);
            var authored = prefab == null ? null : prefab.GetComponent<LevelCategoryToastView>();
            if (authored != null && authored.IsValid)
            {
                categoryToast = Instantiate(prefab, parent, false).GetComponent<LevelCategoryToastView>();
            }
            else
            {
                if (warnedCategoryToastResource != categoryToastResource)
                {
                    Debug.LogWarning("Missing or invalid category toast: " + categoryToastResource, this);
                    warnedCategoryToastResource = categoryToastResource;
                }
                var fallback = Picture("Level Category Toast", parent, null, Vector2.zero, new Vector2(180, 52), new Color32(200, 237, 255, 255));
                fallback.gameObject.AddComponent<CanvasGroup>();
                categoryToast = fallback.gameObject.AddComponent<LevelCategoryToastView>();
                var text = Label("Category Name", fallback.transform, "", Vector2.zero, new Vector2(148, 40), 24, CategoryInk);
                text.rectTransform.anchorMin = Vector2.zero;
                text.rectTransform.anchorMax = Vector2.one;
                text.rectTransform.sizeDelta = new Vector2(-32, -12);
            }
            categoryToast.name = "Level Category Toast";
            var caption = categoryToast.GetComponentInChildren<Text>(true);
            caption.font = font;
            caption.color = CategoryInk;
            categoryToast.Initialize(caption, storageTray != null ? storageTray : (RectTransform)hud.Find("Stash Tray"), (RectTransform)popups.parent.parent);
        }
    }
}
