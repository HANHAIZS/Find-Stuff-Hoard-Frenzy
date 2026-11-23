using System;
using QFramework;
using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class MainMenuView
    {
        [SerializeField] private RectTransform sceneTransition;
        [SerializeField] private RectTransform transitionLogo;
        [SerializeField] private RectTransform transitionFrame;
        [SerializeField] private RectTransform transitionTrack;
        [SerializeField] private Image transitionFill;
        [SerializeField] private Text transitionPercent;
        private float displayedLoadingProgress;
        private void BindSceneTransition()
        {
            if(sceneTransition==null||transitionLogo==null||transitionFrame==null||transitionTrack==null||transitionFill==null||transitionPercent==null)
                throw new InvalidOperationException("Main-menu transition bindings are incomplete.");
            subscriptions.Add(model.LoadingProgress.Register(RenderSceneTransitionProgress));
            subscriptions.Add(model.TransitionVisible.Register(_=>RenderLoading(model.Loading.Value)));
            RenderSceneTransitionProgress(model.LoadingProgress.Value);
        }
        private void RenderSceneTransitionProgress(float value)
        {
            displayedLoadingProgress=Mathf.Clamp01(value);
            transitionFill.enabled=displayedLoadingProgress>0;
            transitionFill.rectTransform.sizeDelta=new Vector2(transitionTrack.rect.width*displayedLoadingProgress,0);
            transitionPercent.text=(displayedLoadingProgress>=1?100:Mathf.FloorToInt(displayedLoadingProgress*100))+"%";
        }
        private void RefreshSceneTransitionLayout(Vector2 viewport,Vector2 safeMin,Vector2 safeMax)
        {
            var logoWidth=viewport.x*0.52f;
            transitionLogo.sizeDelta=new Vector2(logoWidth,logoWidth*682f/848f);
            var frameWidth=viewport.x*0.80f;var frameHeight=frameWidth*98f/1071f;
            transitionFrame.sizeDelta=new Vector2(frameWidth,frameHeight);
            // Keep the progress bar clear of the bottom safe-area inset while matching the supplied layout.
            transitionFrame.anchoredPosition=new Vector2(0,Mathf.Max(viewport.y*0.085f,viewport.y*safeMin.y+frameHeight*0.5f+12));
            transitionFill.pixelsPerUnitMultiplier=58f/Mathf.Max(1,transitionTrack.rect.height);
            transitionPercent.fontSize=Mathf.RoundToInt(frameHeight*0.65f);
            RenderSceneTransitionProgress(displayedLoadingProgress);
        }
        private void TickSceneTransition()
        {
            if(model.Loading.Value)
                this.SendCommand(new AdvanceSceneTransitionCommand(Time.unscaledDeltaTime,Application.isEditor||Application.isFocused));
        }
    }
}
