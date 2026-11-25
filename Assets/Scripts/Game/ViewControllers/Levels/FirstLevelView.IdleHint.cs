using System.Collections.Generic;
using QFramework;
using UnityEngine;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private const float IdleHintDelay=15f;
        private LevelSystem idleHintSystem;
        private Canvas idleHintCanvas;
        private readonly List<Vector2> idleHintPoints=new List<Vector2>(512);
        private IdleCollectionHintGraphic idleHintHalo;
        private int idleHintItem=-1;
        private Vector2 idleHintPoint;
        private float idleHintElapsed,idleHintPulse,idleHintRetry;
        private bool idleHintWasActive;
        private void InitializeIdleHint()
        {
            idleHintSystem=this.GetSystem<LevelSystem>();idleHintCanvas=GetComponent<Canvas>();
        }
        private void TickIdleHint(float deltaTime)
        {
            var active=isActiveAndEnabled&&IsReady&&ReferenceEquals(definition,model.Definition)&&model.Status==LevelStatus.Playing&&
                !busy&&!FirstLevelTutorialActive&&!zoomTutorialRunning&&!GameplayModalOpen&&!applicationPaused&&(Application.isEditor||applicationFocused)&&!dragPointer.HasValue&&!viewportHudBlocked&&!portraitScale.IsZooming;
            if(!active){SuspendIdleHint();return;}
            if(!idleHintWasActive){idleHintWasActive=true;return;}
            idleHintElapsed=Mathf.Min(IdleHintDelay,idleHintElapsed+Mathf.Max(0,deltaTime));
            if(idleHintItem>=0)
            {
                var screen=RectTransformUtility.WorldToScreenPoint(null,board.TransformPoint(idleHintPoint));
                if(!model.HasItem(idleHintItem)||!HintPointVisible(screen)){HideIdleHint();idleHintRetry=0;}
                else
                {
                    idleHintPulse+=deltaTime;var wave=.5f+.5f*Mathf.Sin(idleHintPulse*Mathf.PI*2/1.2f);
                    idleHintHalo.color=new Color(1f,.89f,.3f,Mathf.Lerp(.45f,.95f,wave));idleHintHalo.rectTransform.localScale=Vector3.one*Mathf.Lerp(1f,1.035f,wave);return;
                }
            }
            if(idleHintElapsed<IdleHintDelay)return;
            idleHintRetry-=deltaTime;if(idleHintRetry>0)return;
            idleHintPoints.Clear();
            for(var item=boardItems.Length-1;item>=0;item--)
            {
                var image=boardItems[item];if(image==null||!image.gameObject.activeInHierarchy||!model.HasItem(item))continue;
                var rect=image.rectTransform.rect;
                for(var y=1;y<8;y++)for(var x=1;x<8;x++)
                {
                    var world=image.rectTransform.TransformPoint(rect.min+Vector2.Scale(rect.size,new Vector2(x/8f,y/8f)));
                    var screen=RectTransformUtility.WorldToScreenPoint(null,world);
                    if(HintPointVisible(screen))idleHintPoints.Add(board.InverseTransformPoint(world));
                }
            }
            var hint=idleHintSystem.FindCollectableHint(idleHintPoints);
            if(hint.Item<0){idleHintRetry=1f;return;}
            idleHintItem=hint.Item;idleHintPoint=hint.Position;idleHintPulse=0;
            if(idleHintHalo==null)
            {
                idleHintHalo=new GameObject("Idle Collection Hint",typeof(RectTransform),typeof(CanvasRenderer),typeof(IdleCollectionHintGraphic)).GetComponent<IdleCollectionHintGraphic>();
                idleHintHalo.raycastTarget=false;
            }
            var source=boardItems[hint.Item].rectTransform;var halo=idleHintHalo.rectTransform;
            halo.SetParent(source,false);halo.anchoredPosition=source.rect.center;halo.sizeDelta=source.rect.size+Vector2.one*16;halo.localRotation=Quaternion.identity;halo.localScale=Vector3.one;
            idleHintHalo.color=new Color(1f,.89f,.3f,.75f);idleHintHalo.gameObject.SetActive(true);
        }
        private bool HintPointVisible(Vector2 screen)=>idleHintCanvas.pixelRect.Contains(screen)&&CanUseBoard(screen,null);
        private void HideIdleHint(){if(idleHintHalo!=null)idleHintHalo.gameObject.SetActive(false);idleHintItem=-1;}
        private void SuspendIdleHint(){idleHintWasActive=false;HideIdleHint();idleHintRetry=0;}
        private void ResetIdleHint(){SuspendIdleHint();idleHintElapsed=0;}
    }
}
