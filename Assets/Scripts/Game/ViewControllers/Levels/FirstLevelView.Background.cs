using UnityEngine;
using UnityEngine.UI;
namespace ClutterHunt
{
    public sealed partial class FirstLevelView
    {
        [SerializeField] private string backgroundExtensionsResourceRoot = "Materials/Levels";
        private void ApplyBackgroundExtension(RawImage image)
        {
            var level = LevelCatalog.Number(gameObject.scene.name);
            if (level < 2 || level > LevelCatalog.Count) return;
            var key = backgroundExtensionsResourceRoot + "/Level" + level.ToString("00") + "BottomExtension";
            var material = Resources.Load<Material>(key);
            if (material == null || material.shader == null || !material.shader.isSupported ||
                !material.HasProperty("_BottomTex") || material.GetTexture("_BottomTex") == null ||
                !material.HasProperty("_SourceHeight") || !material.HasProperty("_ExtensionPixels") || !material.HasProperty("_BottomUvMaxY"))
            {
                Debug.LogWarning("Missing or invalid background extension: " + key, this);
                return;
            }
            // Borrow the authored asset; no material instance or per-frame resource/property updates.
            image.material = material;
        }
    }
}
