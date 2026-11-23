using System;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private RectTransform rankTopBar;
        [SerializeField] private RectTransform rankLockedContent;
        private float rankAuthoredBarHeight;
        private Vector3 rankAuthoredBodyScale;
        private void BindRank()
        {
            if(rankTopBar==null||rankLockedContent==null)
                throw new InvalidOperationException("Rank page bindings are incomplete.");
            rankAuthoredBarHeight=rankTopBar.sizeDelta.y;
            rankAuthoredBodyScale=rankLockedContent.localScale;
        }
        private void RefreshRankLayout(Vector2 viewport,Vector2 safeMax)
        {
            if(rankTopBar==null||rankLockedContent==null)return;
            // The decorative backdrop covers the notch, while the title and controls use SafeArea.
            var topInset=Mathf.Max(0,viewport.y*(1-safeMax.y));
            rankTopBar.sizeDelta=new Vector2(0,rankAuthoredBarHeight+topInset);
            var bodyHeight=rankLockedContent.rect.height;
            var scale=Mathf.Min(1f,safeArea.rect.width/720f,Mathf.Max(.1f,(safeArea.rect.height-540f)/bodyHeight));
            rankLockedContent.localScale=rankAuthoredBodyScale*scale;
        }
    }
}
