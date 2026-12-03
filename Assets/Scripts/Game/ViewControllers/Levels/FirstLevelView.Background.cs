using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private void ApplyBackgroundExtension(RawImage image)
        {
            if(backgroundExtension!=null)image.material=backgroundExtension;
        }
    }
}
