using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        private void RefreshLayout()
        {
            var viewport = ((RectTransform)transform).rect.size;
            var pixels = canvas.pixelRect;
            var safePixels = UnityEngine.Device.Screen.safeArea;
            if (viewport == lastViewport && safePixels == lastSafeArea) return;
            if (pixels.width <= 0 || pixels.height <= 0) return;
            var previousWidth = lastSafeWidth;
            lastViewport = viewport;
            lastSafeArea = safePixels;
            var min = Rect.PointToNormalized(pixels, safePixels.min);
            var max = Rect.PointToNormalized(pixels, safePixels.max);
            if (max.x <= min.x || max.y <= min.y) { min = Vector2.zero; max = Vector2.one; }
            safeArea.anchorMin = Vector2.Max(Vector2.zero, min);
            safeArea.anchorMax = Vector2.Min(Vector2.one, max);
            safeArea.offsetMin = safeArea.offsetMax = Vector2.zero;
            lastSafeWidth = safeArea.rect.width;
            if (highlightPlaced && previousWidth > 0)
            {
                var ratio = safeArea.rect.width / previousWidth;
                highlightX *= ratio;
                highlightVelocity *= ratio;
            }
            RefreshSceneTransitionLayout(viewport,min,max);
            LayoutTabs();
            RefreshShopLayout();
            RefreshRankLayout(viewport,max);
            RefreshTeamLayout(viewport,max);
            RefreshLevelsLayout(viewport,max);
            RefreshShopHeaderLayout(viewport,max);
        }
        private void LayoutNavigationBackdrop()
        {
            var viewport = (RectTransform)transform;
            var screenBottom = viewport.TransformPoint(viewport.rect.min);
            var safeHost = (RectTransform)navigation.parent;
            var position = navigation.anchoredPosition;
            // The visible bar has a fixed height, anchored at the physical screen bottom.
            position.y = safeHost.InverseTransformPoint(screenBottom).y - safeHost.rect.yMin;
            navigation.anchoredPosition = position;
            navigationSafeBottom = Mathf.Max(0f,
                navigation.InverseTransformPoint(safeHost.TransformPoint(safeHost.rect.min)).y);
            var host = (RectTransform)backgroundBar.parent;
            var lower = host.InverseTransformPoint(screenBottom);
            var upper = host.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
            var top = host.InverseTransformPoint(navigation.TransformPoint(new Vector2(0f, barHeight))).y;
            FitNavigationBackground(backgroundBar, lower, upper.x - lower.x, top - lower.y);
            if (navigationUnderlay != null) FitNavigationBackground(navigationUnderlay, lower, upper.x - lower.x, top - lower.y);

            var play = (RectTransform)playButton.transform;
            var playBottom = play.parent.InverseTransformPoint(
                navigation.TransformPoint(new Vector2(0f, selectedHeight + homePlayNavigationGap)));
            var playPosition = play.localPosition;
            playPosition.y = playBottom.y + play.rect.height * play.pivot.y;
            play.localPosition = playPosition;
        }

        private static void FitNavigationBackground(RectTransform rect, Vector3 lower, float width, float height)
        {
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.localPosition = new Vector3(lower.x + rect.pivot.x * width, lower.y + rect.pivot.y * height, 0f);
        }

        private float TargetCenter(float width) =>
            width / (4f + activeWidthRatio) * (selected + activeWidthRatio * 0.5f);

        private void AdvanceSelection(float deltaTime)
        {
            if (deltaTime <= 0f) return;
            var bouncing=AdvanceNavigationBounce(deltaTime);
            var target = TargetCenter(safeArea.rect.width);
            // One critically damped surface keeps its velocity when a click changes the destination.
            var smoothTime = Mathf.Max(0.015f, transitionSeconds / 5f);
            highlightX = Mathf.SmoothDamp(highlightX, target, ref highlightVelocity,
                smoothTime, Mathf.Infinity, deltaTime);
            var settled = Mathf.Abs(highlightX - target) < 0.2f;
            for (var i = 0; i < 5; i++)
            {
                var end = i == selected ? 1f : 0f;
                selection[i] = Mathf.SmoothDamp(selection[i], end, ref selectionVelocity[i],
                    smoothTime, Mathf.Infinity, deltaTime);
                settled &= Mathf.Abs(selection[i] - end) < 0.001f;
            }
            if (settled)
            {
                highlightX = target;
                highlightVelocity = 0f;
                for (var i = 0; i < 5; i++)
                {
                    selection[i] = i == selected ? 1f : 0f;
                    selectionVelocity[i] = 0f;
                }
                animating = bouncing;
            }
            LayoutTabs();
        }
        private void LayoutTabs()
        {
            LayoutNavigationBackdrop();
            var width = safeArea.rect.width;
            var sum = 0f;
            for (var i = 0; i < 5; i++) sum += Mathf.Clamp01(selection[i]);
            var unit = width / (5f + (activeWidthRatio - 1f) * sum);
            var left = 0f;
            for (var i = 0; i < 5; i++)
            {
                var value = Mathf.Clamp01(selection[i]);
                var tab = tabs[i];
                var rect = (RectTransform)tab.button.transform;
                var tabWidth = unit * Mathf.Lerp(1f, activeWidthRatio, value);
                var panelHeight = Mathf.Lerp(barHeight, selectedHeight, value);
                var touchBottom = navigationSafeBottom + 4f;
                rect.sizeDelta = new Vector2(tabWidth, Mathf.Max(0f, panelHeight - touchBottom));
                rect.anchoredPosition = new Vector2(left, touchBottom);
                var iconSize = Mathf.Lerp(inactiveIconSize, activeIconSize, value);
                var iconOffset = Mathf.Lerp(20f, 40f, value);
                // Keep the original responsive size; rim clearance is a position-only adjustment.
                var visualBottom = Mathf.Min(navigationSafeBottom, 24f) + 4f;
                var contentScale = Mathf.Clamp01((panelHeight - visualBottom - 4f) / (iconOffset + iconSize));
                tab.icon.sizeDelta = Vector2.one * (iconSize * contentScale);
                var originalIconY = visualBottom + iconOffset * contentScale - touchBottom;
                var iconDrop = Mathf.Lerp(16f, Mathf.Min(18f, visualBottom + 6f), value);
                iconDrop = Mathf.Min(iconDrop, Mathf.Max(0f, originalIconY + tab.icon.sizeDelta.y * .5f - 1f));
                var iconBounce=iconSprings[i].Position;
                tab.icon.anchoredPosition = new Vector2(0f, originalIconY - iconDrop+6f*iconBounce);
                tab.icon.localScale=Vector3.Scale(iconRestScales[i],new Vector3(1f+.45f*iconBounce,1f+.6f*iconBounce,1f));
                var captionDrop = Mathf.Min(16f, visualBottom);
                var captionBounce=captionSprings[i].Position;
                navigationCaptions[i].anchoredPosition = captionPositions[i] + Vector2.up * (visualBottom - touchBottom - captionDrop+3f*captionBounce);
                var captionScale=contentScale*(1f+.8f*captionBounce);
                navigationCaptions[i].localScale = Vector3.Scale(captionScales[i], new Vector3(captionScale, captionScale, 1f));
                tab.caption.alpha = Mathf.SmoothStep(0f, 1f, value);
                left += tabWidth;
            }
            if (!highlightPlaced)
            {
                highlightX = TargetCenter(width);
                highlightPlaced = true;
            }
            var capWidth = width / (4f + activeWidthRatio) * activeWidthRatio;
            highlightX = Mathf.Clamp(highlightX, capWidth / 2f, width - capWidth / 2f);
            selectionFrame.sizeDelta = new Vector2(capWidth, selectedHeight);
            selectionFrame.anchoredPosition = new Vector2(highlightX, 0f);
            // Source cap shoulders: white center at row 78/358. Keep the crest shoulder aligned with the configured straight strip.
            var leftEnd = Mathf.Clamp(highlightX - capWidth / 2f + 1.5f, 0, width);
            var rightStart = Mathf.Clamp(highlightX + capWidth / 2f - 1.5f, 0, width);
            // The selected PNG has transparent side wings. Its own visible sides form the boundary;
            // suppress logical separators anywhere under/adjacent to the sliding surface.
            var coverMin = highlightX - capWidth / 2f - 1.5f;
            var coverMax = highlightX + capWidth / 2f + 1.5f;
            for (var i = 0; i < tabs.Length; i++)
            {
                var divider = tabs[i].divider;
                if (divider == null) continue;
                var line = divider.rectTransform;
                line.anchoredPosition = new Vector2(line.anchoredPosition.x, -((RectTransform)tabs[i].button.transform).anchoredPosition.y);
                line.sizeDelta = new Vector2(line.sizeDelta.x, Mathf.Max(0f, barHeight - 7f));
                var tabRect = (RectTransform)tabs[i].button.transform;
                var boundary = tabRect.anchoredPosition.x + tabRect.rect.width;
                divider.enabled = boundary < coverMin || boundary > coverMax;
            }
            topEdgeLeft.anchoredPosition = new Vector2(0, topEdgeY);
            topEdgeLeft.sizeDelta = new Vector2(leftEnd, 14.4f);
            topEdgeRight.anchoredPosition = new Vector2(rightStart, topEdgeY);
            topEdgeRight.sizeDelta = new Vector2(width - rightStart, 14.4f);
        }
    }
}
