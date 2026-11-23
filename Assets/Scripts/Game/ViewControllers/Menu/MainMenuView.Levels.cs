using System;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private RectTransform levelsTopBar;
        private float levelsAuthoredBarHeight;
        private void BindLevels()
        {
            if(levelsTopBar==null)throw new InvalidOperationException("Levels header binding is missing.");
            levelsAuthoredBarHeight=levelsTopBar.sizeDelta.y;
        }
        private void RefreshLevelsLayout(Vector2 viewport,Vector2 safeMax)
        {
            var topInset=Mathf.Max(0,viewport.y*(1-safeMax.y));
            levelsTopBar.sizeDelta=new Vector2(0,levelsAuthoredBarHeight+topInset);
        }
    }
}
