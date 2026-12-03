using UnityEngine;
using UnityEngine.UI;

namespace ClutterHunt
{
    internal sealed partial class PortraitScale : MonoBehaviour
    {
        private Canvas canvas;
        private RawImage background;
        private RectTransform safeArea;
        private RectTransform hud;
        private RectTransform room;
        private RectTransform board;
        private RectTransform backdrop;
        private RectTransform storageToolbar, storageTray;
        private RectTransform countdownHud;
        private float verticalShift;
        private float additionalRoomLift;
        private float lowestItemTop;
        private float highestItemBottom;
        private RectTransform settingsGear;
        private RectTransform settingsRail;
        private RectTransform settingsBackdrop;
        private RectTransform quitContent;
        private RectTransform quitBackdrop;
        private Vector2 designSize;
        private Vector2 artworkSize;
        private Rect lastPixels;
        private Rect lastSafePixels;
        private Rect lastViewport;
        private bool scrolls;
        private float panLimit;

        internal void Initialize(Canvas canvas, RawImage background, RectTransform safeArea,
            RectTransform hud, RectTransform board, bool scrolls)
        {
            this.canvas = canvas;
            this.background = background;
            this.safeArea = safeArea;
            this.hud = hud;
            this.board = board;
            this.scrolls = scrolls;
            room = (RectTransform)board.parent;
            designSize = board.sizeDelta;
            artworkSize = background.texture == null
                ? designSize
                : new Vector2(background.texture.width, background.texture.height);
            Refresh();
        }

        private void LateUpdate(){Refresh();TickZoom(Time.unscaledDeltaTime);}

        private void Refresh()
        {
            var pixels = canvas.pixelRect;
            var safePixels = UnityEngine.Device.Screen.safeArea;
            var viewport = background.rectTransform.rect;
            if (pixels.width <= 0f || pixels.height <= 0f || viewport.width <= 0f || viewport.height <= 0f)
                return;
            if (pixels == lastPixels && safePixels == lastSafePixels && viewport == lastViewport)
                return;

            lastPixels = pixels;
            lastSafePixels = safePixels;
            lastViewport = viewport;

            var anchors = SafeAreaAnchors(pixels, safePixels);
            safeArea.anchorMin = anchors.min;
            safeArea.anchorMax = anchors.max;
            var safeSize = Vector2.Scale(anchors.size, viewport.size);
            var scale = Mathf.Min(safeSize.x / hud.sizeDelta.x, safeSize.y / hud.sizeDelta.y);
            hud.localScale = new Vector3(scale, scale, 1f);
            hud.anchoredPosition = Vector2.up * ((safeSize.y - hud.sizeDelta.y * scale) * 0.5f);

            baseRoomScale = RoomScale(viewport.size, artworkSize, designSize, scrolls);
            var roomScale = baseRoomScale*zoomFactor;
            room.localScale = new Vector3(roomScale.x, roomScale.y, 1f);
            room.anchoredPosition = Vector2.up * verticalShift;
            RecalculatePanLimit();
            board.anchoredPosition = new Vector2(Mathf.Clamp(board.anchoredPosition.x, -panLimit, panLimit),board.anchoredPosition.y);
            UpdateBackground();
            FitBackdrop(backdrop);
            FitSettings();
            if(storageTray!=null)
            {
                var floor=((RectTransform)room.parent).InverseTransformPoint(storageTray.TransformPoint(new Vector3(0,storageTray.rect.yMax,0))).y;
                if(fitArtwork) FitSquareArtwork(floor);
                else
                {
                var clearanceShift=Mathf.Max(80f,floor+24f-lowestItemTop*baseRoomScale.y);
                var topLimit=RoomInputTop()-highestItemBottom*baseRoomScale.y;
                // The requested lift uses available play space; keep every upper item below the order HUD.
                verticalShift=clearanceShift+Mathf.Min(additionalRoomLift,Mathf.Max(0f,topLimit-clearanceShift));
                room.anchoredPosition=Vector2.up*verticalShift;
                UpdateBackground();
                }
            }
            FitQuit();
        }

        internal void PanTo(float position)
        {
            var offset = new Vector2(Mathf.Clamp(position, -panLimit, panLimit), board.anchoredPosition.y);
            if (board.anchoredPosition == offset)
                return;
            board.anchoredPosition = offset;
            UpdateBackground();
        }

        private void UpdateBackground()
        {
            var scale = (Vector2)room.localScale;
            if(fitArtwork) { UpdateSquareArtwork(scale); return; }
            var size = Vector2.Scale(designSize, scale);
            var center = lastViewport.center + room.anchoredPosition + Vector2.Scale(board.anchoredPosition, scale);
            background.uvRect = BackgroundUv(lastViewport, new Rect(center - size * 0.5f, size),
                artworkSize, designSize);
        }

        internal void SetBackdrop(RectTransform dim)
        {
            backdrop = dim;
            FitBackdrop(backdrop);
            FitSettings();
        }

        internal void SetSettingsLayout(RectTransform gear, RectTransform rail = null, RectTransform dim = null)
        {
            settingsGear = gear;
            settingsRail = rail;
            settingsBackdrop = dim;
            FitSettings();
        }

        internal void SetStorageLayout(RectTransform toolbar, RectTransform tray, float itemTop, float itemBottom, int levelNumber)
        {
            storageToolbar=toolbar;storageTray=tray;lowestItemTop=itemTop;highestItemBottom=itemBottom;
            CacheBottomHud();
            additionalRoomLift=LevelCatalog.LegacyNumber(levelNumber)>1?120f:0f;
            verticalShift=80f+additionalRoomLift;lastPixels=Rect.zero;Refresh();
        }

        internal void SetCountdownLayout(RectTransform timer)
        {
            countdownHud = timer;
            countdownHud.anchorMin = countdownHud.anchorMax = new Vector2(.5f, .5f);
            FitCountdown();
        }

        private void FitCountdown()
        {
            if (countdownHud == null) return;
            var parent = (RectTransform)countdownHud.parent;
            var upperLeft = parent.InverseTransformPoint(safeArea.TransformPoint(new Vector2(safeArea.rect.xMin, safeArea.rect.yMax)));
            countdownHud.localPosition = upperLeft + new Vector3(12f + countdownHud.rect.width * .5f, -1f - countdownHud.rect.height * .5f, 0f);
        }

        private void FitSettings()
        {
            FitCountdown();
            var edge = safeArea.rect;
            var bottomRight = safeArea.TransformPoint(new Vector2(edge.xMax, edge.yMin));
            var settingsAnchor = storageToolbar != null ? FitBottomHud() :
                hud.TransformPoint(hud.InverseTransformPoint(bottomRight) + new Vector3(-72f, 106f, 0f));
            if (settingsGear != null)
                settingsGear.localPosition = settingsGear.parent.InverseTransformPoint(settingsAnchor);
            if (settingsRail != null)
            {
                var railPosition = settingsRail.parent.InverseTransformPoint(settingsAnchor);
                var safeBottom = settingsRail.parent.InverseTransformPoint(bottomRight).y;
                var clearance = settingsGear != null ? settingsGear.rect.height * settingsGear.localScale.y * .5f + 8f : 62f;
                railPosition.y = Mathf.Max(railPosition.y, safeBottom + clearance);
                settingsRail.localPosition = railPosition;
            }
            FitBackdrop(settingsBackdrop);
        }

        internal void SetQuitLayout(RectTransform content, RectTransform dim)
        {
            quitContent = content;
            quitBackdrop = dim;
            FitQuit();
        }

        private void FitQuit()
        {
            FitBackdrop(quitBackdrop);
            if (quitContent == null) return;
            var parent = (RectTransform)quitContent.parent;
            var lower = (Vector2)parent.InverseTransformPoint(safeArea.TransformPoint(safeArea.rect.min));
            var upper = (Vector2)parent.InverseTransformPoint(safeArea.TransformPoint(safeArea.rect.max));
            var size = upper - lower;
            var scale = Mathf.Clamp(Mathf.Min((size.x - 40) / 654f, (size.y - 64) / 900f), .1f, 1f);
            quitContent.localScale = Vector3.one * scale;
            quitContent.localPosition = (Vector3)((lower + upper) * .5f) + Vector3.down * 8f * scale;
        }

        private void FitBackdrop(RectTransform backdrop)
        {
            if (backdrop == null)
                return;
            var viewport = background.rectTransform;
            var parent = (RectTransform)backdrop.parent;
            var lower = (Vector2)parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
            var upper = (Vector2)parent.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
            backdrop.anchoredPosition = (lower + upper) * 0.5f;
            var anchorSpan = backdrop.anchorMax - backdrop.anchorMin;
            backdrop.sizeDelta = upper - lower - Vector2.Scale(parent.rect.size, anchorSpan);
        }

        internal static Rect SafeAreaAnchors(Rect pixels, Rect safePixels)
        {
            var min = Rect.PointToNormalized(pixels, safePixels.min);
            var max = Rect.PointToNormalized(pixels, safePixels.max);
            return max.x > min.x && max.y > min.y ? new Rect(min, max - min) : new Rect(0, 0, 1, 1);
        }

        internal static Vector2 RoomScale(Vector2 viewport, Vector2 art, Vector2 design, bool scrolls)
        {
            var heightScale = viewport.y / art.y;
            var widthScale = scrolls ? heightScale : Mathf.Min(heightScale, viewport.x / design.x);
            return new Vector2(Mathf.Max(widthScale, viewport.x / art.x), heightScale);
        }

        internal static float HorizontalLimit(float artworkWidth, float visibleWidth) =>
            Mathf.Max(0f, (artworkWidth - visibleWidth) * 0.5f);

        internal static Rect BackgroundUv(Rect viewport, Rect board, Vector2 artSize, Vector2 designSize)
        {
            var artworkPerUnit = new Vector2(designSize.x / board.width / artSize.x,
                designSize.y / board.height / artSize.y);
            var origin = Vector2.one * 0.5f + Vector2.Scale(viewport.min - board.center, artworkPerUnit);
            return new Rect(origin, Vector2.Scale(viewport.size, artworkPerUnit));
        }
    }
}
