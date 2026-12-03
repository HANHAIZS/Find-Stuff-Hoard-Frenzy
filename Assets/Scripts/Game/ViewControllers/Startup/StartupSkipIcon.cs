using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    // Texture-free next/end symbol matching the supplied white Skip reference.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class StartupSkipIcon:MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();var rect=rectTransform.rect;
            mesh.AddVert(new Vector2(rect.xMin,rect.yMin),color,Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin,rect.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMin+rect.width*.68f,rect.center.y),color,Vector2.zero);
            mesh.AddTriangle(0,1,2);
            var left=rect.xMin+rect.width*.8f;
            mesh.AddVert(new Vector2(left,rect.yMin),color,Vector2.zero);
            mesh.AddVert(new Vector2(left,rect.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax,rect.yMax),color,Vector2.zero);
            mesh.AddVert(new Vector2(rect.xMax,rect.yMin),color,Vector2.zero);
            mesh.AddTriangle(3,4,5);mesh.AddTriangle(3,5,6);
        }
    }
}
