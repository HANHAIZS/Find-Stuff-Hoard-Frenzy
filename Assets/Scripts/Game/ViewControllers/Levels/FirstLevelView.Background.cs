using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        private void ApplyBackgroundExtension(RawImage image)
        {
            if(levelNumber>1)image.material=backgroundExtension;
        }
    }
}
