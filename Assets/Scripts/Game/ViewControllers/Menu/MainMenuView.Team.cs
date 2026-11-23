using System;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private RectTransform teamTopBar;
        [SerializeField] private RectTransform teamLockedContent;
        private float teamAuthoredBarHeight;
        private Vector3 teamAuthoredBodyScale;
        private void BindTeam()
        {
            if(teamTopBar==null||teamLockedContent==null)
                throw new InvalidOperationException("Team page bindings are incomplete.");
            teamAuthoredBarHeight=teamTopBar.sizeDelta.y;
            teamAuthoredBodyScale=teamLockedContent.localScale;
        }
        private void RefreshTeamLayout(Vector2 viewport,Vector2 safeMax)
        {
            if(teamTopBar==null||teamLockedContent==null)return;
            // The decorative backdrop covers the notch, while the title and controls use SafeArea.
            var topInset=Mathf.Max(0,viewport.y*(1-safeMax.y));
            teamTopBar.sizeDelta=new Vector2(0,teamAuthoredBarHeight+topInset);
            var bodyHeight=teamLockedContent.rect.height;
            var scale=Mathf.Min(1f,safeArea.rect.width/720f,Mathf.Max(.1f,(safeArea.rect.height-540f)/bodyHeight));
            teamLockedContent.localScale=teamAuthoredBodyScale*scale;
        }
    }
}
