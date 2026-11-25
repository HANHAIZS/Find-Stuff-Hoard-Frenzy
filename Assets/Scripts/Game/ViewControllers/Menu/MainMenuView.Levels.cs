using System;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [Serializable] public sealed class MapCardBinding
        {
            public RectTransform root;
            public Image ribbon, frame, artwork, fill;
            public Text count;
            public GameObject progress;
        }
        [SerializeField] private RectTransform levelsTopBar;
        [SerializeField] private ScrollRect mapScroll;
        [SerializeField] private MapCardBinding[] mapCards;
        [SerializeField] private Sprite mapRibbonActive,mapRibbonLocked,mapFrameActive,mapFrameLocked,mapHouseMessy,mapHouseClean;
        private const float MapCardGap = 28f;
        private float levelsAuthoredBarHeight,mapCardHeight,mapStride,mapContentHeight;
        private int focusedMap=-1;
        private bool mapFocusPending;
        private void BindLevels()
        {
            if(levelsTopBar==null||mapScroll==null||mapCards==null||mapCards.Length!=6||
                mapRibbonActive==null||mapRibbonLocked==null||mapFrameActive==null||mapFrameLocked==null||mapHouseMessy==null||mapHouseClean==null)
                throw new InvalidOperationException("Map page bindings are incomplete.");
            foreach(var card in mapCards)
                if(card.root==null||card.ribbon==null||card.frame==null||card.artwork==null||card.fill==null||card.count==null||card.progress==null)
                    throw new InvalidOperationException("Map card bindings are incomplete.");
            levelsAuthoredBarHeight=levelsTopBar.sizeDelta.y;
        }
        private int CurrentMap=>Mathf.Clamp(Mathf.Max(0,progress.CompletedThrough.Value)/20,0,mapCards.Length-1);
        private void RefreshMapProgress()
        {
            var total=Mathf.Max(0,progress.CompletedThrough.Value);
            for(var i=0;i<mapCards.Length;i++)
            {
                var card=mapCards[i];var unlocked=total>=i*20;var count=Mathf.Clamp(total-i*20,0,20);
                card.ribbon.sprite=unlocked?mapRibbonActive:mapRibbonLocked;
                card.frame.sprite=unlocked?mapFrameActive:mapFrameLocked;
                card.progress.SetActive(unlocked);card.fill.fillAmount=count/20f;card.count.text=count+"/20";
            }
            mapCards[0].artwork.sprite=total>=20?mapHouseClean:mapHouseMessy;
            if(focusedMap!=CurrentMap){mapFocusPending=true;FocusCurrentMap();}
        }
        private void RequestMapFocus(){mapFocusPending=true;FocusCurrentMap();}
        private void FocusCurrentMap()
        {
            if(!mapFocusPending||mapScroll==null||!mapScroll.gameObject.activeInHierarchy||mapCardHeight<=0)return;
            Canvas.ForceUpdateCanvases();mapScroll.StopMovement();focusedMap=CurrentMap;
            var range=Mathf.Max(0,mapContentHeight-mapScroll.viewport.rect.height);
            var bottom=20+(mapCards.Length-1-focusedMap)*mapStride+mapCardHeight+20;
            var offset=Mathf.Clamp(bottom-mapScroll.viewport.rect.height,0,range);
            mapScroll.verticalNormalizedPosition=range>0?1-offset/range:0;mapFocusPending=false;
        }
        private void RefreshLevelsLayout(Vector2 viewport,Vector2 safeMax)
        {
            var topInset=Mathf.Max(0,viewport.y*(1-safeMax.y));
            levelsTopBar.sizeDelta=new Vector2(0,levelsAuthoredBarHeight+topInset);
            var scroll=(RectTransform)mapScroll.transform;var parent=(RectTransform)scroll.parent;
            var navTop=parent.InverseTransformPoint(navigation.TransformPoint(new Vector2(0,selectedHeight+16))).y;
            scroll.offsetMin=new Vector2(0,Mathf.Max(0,navTop-parent.rect.yMin));scroll.offsetMax=new Vector2(0,-244);
            var scale=Mathf.Max(.1f,(scroll.rect.width-20)/696f);mapCardHeight=556*scale;var gap=MapCardGap*scale;mapStride=mapCardHeight+gap;
            mapContentHeight=40+mapCards.Length*mapCardHeight+(mapCards.Length-1)*gap;
            mapScroll.content.sizeDelta=new Vector2(0,mapContentHeight);
            for(var i=0;i<mapCards.Length;i++)
            {
                var card=mapCards[i].root;card.localScale=Vector3.one*scale;
                card.anchoredPosition=new Vector2(0,-20-(mapCards.Length-1-i)*mapStride);
            }
            mapFocusPending=true;FocusCurrentMap();
        }
    }
}
