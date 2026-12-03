using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private bool modernStorage;
        private RectTransform storageTray;
        // Authored inner-cell centers in the original 1258 x 233 Tray sprite (bottom-left origin).
        private static readonly float[] StorageCellCentersX = { 123.5f, 292.5f, 460.5f, 628.5f, 796f, 964f, 1133f };
        private Vector2 StorageCellPosition(int index)
        {
            var rect = storageTray.rect;
            var artScale = Mathf.Min(rect.width / 1258f, rect.height / 233f);
            return rect.center + new Vector2(StorageCellCentersX[index] - 629f, 127.5f - 116.5f) * artScale;
        }

        private bool BuildStorageHud()
        {
            var prefab=Resources.Load<GameObject>("Prefabs/UI/LevelStorageHud");
            if(prefab==null){Debug.LogWarning("Missing Prefabs/UI/LevelStorageHud",this);return false;}
            var art=new Dictionary<string,Sprite>();
            foreach(var image in prefab.GetComponentsInChildren<Image>(true))art[image.name]=image.sprite;
            modernStorage=true;
            for(var i=0;i<3;i++)
            {
                var arm=Picture("Basket Arm "+(i+1),hud,art["Arm"],OrderPosition(i)+Vector2.up*110,new Vector2(68,142),Color.white);
                arm.preserveAspect=true;
                var box=Picture("Order "+(i+1),hud,art["Basket"+i],OrderPosition(i),new Vector2(200,138),Color.white);
                box.preserveAspect=true;box.raycastTarget=true;orderBoxes[i]=box.rectTransform;
                orderLabels[i]=Label("Category",box.transform,"",new Vector2(0,-25),new Vector2(180,32),28,CategoryInk);
                ApplyCategoryTypography(orderLabels[i]);
                var badge=Picture("Count Badge",box.transform,counter,new Vector2(0,-60),new Vector2(85,34),Color.white);
                orderCounts[i]=Label("Count",badge.transform,"",Vector2.zero,new Vector2(85,34),25,Ink);
            }
            BuildSpineBaskets();
            var tray=Picture("Stash Tray",hud,art["Tray"],new Vector2(0,-560),new Vector2(640,112),Color.white);
            tray.preserveAspect=true;tray.raycastTarget=true;storageTray=tray.rectTransform;
            for(var i=0;i<7;i++)
            {
                var square=Picture("Slot "+(i+1),tray.transform,null,StorageCellPosition(i),new Vector2(80,84),Color.clear);
                square.raycastTarget=true;square.canvasRenderer.cullTransparentMesh=false;
                stashIcons[i]=Picture("Stored Item",square.transform,null,Vector2.zero,new Vector2(67,67),Color.white);
                stashIcons[i].preserveAspect=true;
            }
            // Opaque blue underlay closes the source Sprite's transparent outer padding at the physical screen edges.
            Picture("Tool Navigation Fill",hud,null,Vector2.zero,Vector2.zero,new Color32(0,71,242,255));
            var bar=Picture("Tool Navigation",hud,art["Toolbar"],new Vector2(0,-708),new Vector2(720,144),Color.white);
            bar.raycastTarget=true;
            Picture("Top Edge",bar.transform,art["Edge"],new Vector2(0,72),new Vector2(720,14),Color.white);
            for(var i=0;i<4;i++)
            {
                var button=Picture("Tool "+(i+1),bar.transform,art["Button"],new Vector2(-280+i*140,8),new Vector2(120,120),Color.white);
                button.preserveAspect=true;button.raycastTarget=true;
                var control=button.gameObject.AddComponent<Button>();control.targetGraphic=button;UiMotion.BindButton(control);control.navigation=new Navigation{mode=Navigation.Mode.None};
                var isFreezeTool = i == 2;
                var isMagnetTool = i == 3;
                var isSwapTool = i == 1;
                control.interactable = true;
                var icon=Picture("Icon",button.transform,art["Tool"+i],Vector2.zero,new Vector2(80,84) * (120f / 112f),Color.white);icon.preserveAspect=true;
                if (i == 0) BindFanTool(control, icon);
                if (isFreezeTool) BindFreezeTool(control, icon);
                if (isMagnetTool) BindMagnetTool(control, icon);
                if (isSwapTool) BindSwapTool(control, icon);
            }
            var lowestBottom=float.PositiveInfinity;var highestTop=float.NegativeInfinity;
            var lowestTop=float.PositiveInfinity;
            var highestBottom=float.NegativeInfinity;
            foreach(var placement in definition.placements)
            {
                var shape=definition.shapes[placement.shape];var vertices=new List<Vector2>();
                if(shape.outline!=null)vertices.AddRange(shape.outline);
                if(shape.rings!=null)foreach(var ring in shape.rings)vertices.AddRange(ring.points);
                var top=float.NegativeInfinity;
                var bottom=float.PositiveInfinity;
                foreach(var vertex in vertices)
                {
                    var y=placement.position.y+(Quaternion.Euler(0,0,placement.angle)*(Vector3)Vector2.Scale(vertex,placement.scale)).y;
                    top=Mathf.Max(top,y);bottom=Mathf.Min(bottom,y);
                }
                lowestBottom=Mathf.Min(lowestBottom,bottom);highestTop=Mathf.Max(highestTop,top);
                lowestTop=Mathf.Min(lowestTop,top);highestBottom=Mathf.Max(highestBottom,bottom);
            }
            portraitScale.SetArtworkVerticalBounds(lowestBottom,highestTop);
            portraitScale.SetStorageLayout(bar.rectTransform,storageTray,lowestTop,highestBottom,levelNumber);
            return true;
        }
    }
}
