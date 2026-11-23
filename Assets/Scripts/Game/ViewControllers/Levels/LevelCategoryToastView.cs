using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    // Transient presentation only; the owning level decides which landings are eligible.
    [RequireComponent(typeof(RectTransform), typeof(CanvasGroup))]
    public sealed class LevelCategoryToastView : ClutterHuntController
    {
        [SerializeField] private Text caption;
        private RectTransform tray;
        private RectTransform itemAnchor;
        private RectTransform safeArea;
        private float desiredWidth;
        private RectTransform host;
        private RectTransform rect;
        private float hideAt;

        public bool IsValid => caption != null;

        public void Initialize(Text text, RectTransform storageTray, RectTransform viewport)
        {
            caption = text;
            caption.resizeTextForBestFit = true;
            caption.resizeTextMinSize = 18;
            caption.resizeTextMaxSize = 24;
            caption.horizontalOverflow = HorizontalWrapMode.Wrap;
            caption.verticalOverflow = VerticalWrapMode.Truncate;
            tray = storageTray;
            safeArea = viewport;
            rect = (RectTransform)transform;
            host = (RectTransform)rect.parent;
            var input = GetComponent<CanvasGroup>();
            input.interactable = false;
            input.blocksRaycasts = false;
        }

        public void Show(string category, RectTransform incomingItem)
        {
            caption.text = category;
            // Compact tag for a single name, never a full-width storage banner.
            desiredWidth = Mathf.Clamp(caption.preferredWidth + 32f, 112f, 240f);
            itemAnchor = incomingItem;
            hideAt = Time.unscaledTime + 2f;
            gameObject.SetActive(true);
            FollowTray();
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void LateUpdate()
        {
            if (Time.unscaledTime >= hideAt) { Hide(); return; }
            FollowTray();
        }

        private void FollowTray()
        {
            if (tray == null || host == null) return;
            var top = host.InverseTransformPoint(tray.TransformPoint(new Vector3(tray.rect.center.x, tray.rect.yMax, 0)));
            var item = itemAnchor == null ? top : host.InverseTransformPoint(itemAnchor.TransformPoint(itemAnchor.rect.center));
            // Keep exact item alignment; fit long names within edge slots rather than shifting the tag sideways.
            var lower = safeArea == null ? host.rect.min : (Vector2)host.InverseTransformPoint(safeArea.TransformPoint(safeArea.rect.min));
            var upper = safeArea == null ? host.rect.max : (Vector2)host.InverseTransformPoint(safeArea.TransformPoint(safeArea.rect.max));
            var room = Mathf.Min(item.x - lower.x, upper.x - item.x);
            var maxWidth = Mathf.Clamp((room - 8f) * 2f, 72f, 240f);
            var width = Mathf.Min(desiredWidth, maxWidth);
            if (!Mathf.Approximately(rect.sizeDelta.x, width) || !Mathf.Approximately(rect.sizeDelta.y, 52f))
                rect.sizeDelta = new Vector2(width, 52f);
            rect.anchoredPosition = new Vector2(item.x, top.y + rect.rect.height * .5f + 12f);
        }

        private void OnDisable() { hideAt = 0; }
    }
}
