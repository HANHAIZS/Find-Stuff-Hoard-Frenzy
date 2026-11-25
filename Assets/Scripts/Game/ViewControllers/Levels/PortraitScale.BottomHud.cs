using UnityEngine;

namespace ClutterHunt
{
    internal sealed partial class PortraitScale
    {
        private RectTransform toolbarEdge;
        private RectTransform toolbarFill;
        private readonly RectTransform[] toolbarTools = new RectTransform[4];
        private readonly RectTransform[] orderBadges = new RectTransform[3];

        private void CacheBottomHud()
        {
            toolbarEdge = (RectTransform)storageToolbar.Find("Top Edge");
            toolbarFill = (RectTransform)storageToolbar.parent.Find("Tool Navigation Fill");
            for (var i = 0; i < orderBadges.Length; i++)
                orderBadges[i] = (RectTransform)storageToolbar.parent.Find("Order " + (i + 1) + "/Count Badge");
            for (var i = 0; i < toolbarTools.Length; i++)
                toolbarTools[i] = (RectTransform)storageToolbar.Find("Tool " + (i + 1));
        }

        private float RoomInputTop()
        {
            var host = (RectTransform)storageToolbar.parent;
            var bottom = float.PositiveInfinity;
            foreach (var badge in orderBadges)
                if (badge != null)
                    bottom = Mathf.Min(bottom, host.InverseTransformPoint(badge.TransformPoint(new Vector2(0f, badge.rect.yMin))).y);
            // Preserve the existing room lift and use the raised basket row as additional item clearance.
            return float.IsPositiveInfinity(bottom) ? float.PositiveInfinity :
                room.parent.InverseTransformPoint(host.TransformPoint(new Vector3(0f, bottom - 32f - FirstLevelView.OrderHudLift, 0f))).y;
        }

        private Vector3 FitBottomHud()
        {
            var host = (RectTransform)storageToolbar.parent;
            var viewport = background.rectTransform;
            var screenMin = host.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
            var screenMax = host.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
            var safeMin = host.InverseTransformPoint(safeArea.TransformPoint(safeArea.rect.min));
            var safeMax = host.InverseTransformPoint(safeArea.TransformPoint(safeArea.rect.max));
            var buttonHeight = 0f;
            foreach (var tool in toolbarTools)
                buttonHeight = Mathf.Max(buttonHeight, tool.rect.height * tool.localScale.y);
            if (settingsGear != null)
                buttonHeight = Mathf.Max(buttonHeight, settingsGear.rect.height * settingsGear.localScale.y);

            // Lower the shared rim/control row into the bottom inset, keeping its centers usable
            // and the circular artwork above the physical floor on devices without an inset.
            var rowY = Mathf.Max(safeMin.y - 22f + buttonHeight * .5f,
                screenMin.y + 2f + buttonHeight * .5f);
            // The white rim crosses the center of all five controls on every viewport.
            var topY = rowY;
            storageToolbar.sizeDelta = new Vector2(screenMax.x - screenMin.x, topY - screenMin.y);
            storageToolbar.localPosition = new Vector3((screenMin.x + screenMax.x) * .5f, (screenMin.y + topY) * .5f, 0f);
            if (toolbarFill != null)
            {
                toolbarFill.sizeDelta = storageToolbar.sizeDelta;
                toolbarFill.localPosition = storageToolbar.localPosition;
            }
            toolbarEdge.sizeDelta = new Vector2(storageToolbar.rect.width, 14f);
            toolbarEdge.anchoredPosition = new Vector2(0f, storageToolbar.rect.yMax);

            const float sidePadding = 24f;
            var columnWidth = (safeMax.x - safeMin.x - sidePadding * 2f) / 5f;
            for (var i = 0; i < toolbarTools.Length; i++)
            {
                var point = host.TransformPoint(new Vector3(safeMin.x + sidePadding + columnWidth * (i + .5f), rowY, 0f));
                toolbarTools[i].localPosition = storageToolbar.InverseTransformPoint(point);
            }

            // Preserve tray art proportions and derive its bottom from the live row height.
            var width = Mathf.Max(1f, safeMax.x - safeMin.x - 64f);
            storageTray.localScale = Vector3.one * (width / 640f);
            var trayBottom = rowY + buttonHeight * .5f + 16f;
            var trayCenter = new Vector3((safeMin.x + safeMax.x) * .5f,
                trayBottom + storageTray.rect.height * storageTray.localScale.y * .5f, 0f);
            storageTray.localPosition = storageTray.parent.InverseTransformPoint(host.TransformPoint(trayCenter));
            return host.TransformPoint(new Vector3(safeMin.x + sidePadding + columnWidth * 4.5f, rowY, 0f));
        }
    }
}
