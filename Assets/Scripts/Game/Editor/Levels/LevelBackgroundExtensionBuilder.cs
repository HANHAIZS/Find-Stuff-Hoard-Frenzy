using System;
using UnityEditor;
using UnityEngine;
namespace ClutterHunt.Editor
{
    public static class LevelBackgroundExtensionBuilder
    {
        private static readonly string[] Sources = {
            "Assets/Sprites/Level02/BedroomWide.png", "Assets/Sprites/Level03/BedroomWide.jpg",
            "Assets/Sprites/Level04/Terrace.png", "Assets/Sprites/Level05/Bakery.png",
            "Assets/Sprites/Level06/FitnessStudio.png", "Assets/Sprites/Level07/PetCorner.png"
        };
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode before authoring.");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/Art/Shaders/ExtendedLevelBackground.shader");
            if (shader == null || ShaderUtil.ShaderHasError(shader)) throw new InvalidOperationException("Background extension shader failed to compile.");
            System.IO.Directory.CreateDirectory("Assets/Resources/Materials/Levels"); AssetDatabase.Refresh();
            for (var i = 0; i < Sources.Length; i++)
            {
                var name = "Level" + (i + 2).ToString("00") + "BottomExtension";
                var texturePath = "Assets/Art/Textures/Levels/BackgroundExtensions/" + name + ".png";
                AssetDatabase.ImportAsset(texturePath, ImportAssetOptions.ForceSynchronousImport);
                var importer = AssetImporter.GetAtPath(texturePath) as TextureImporter;
                if (importer == null) throw new InvalidOperationException("Missing generated continuation: " + texturePath);
                importer.textureType = TextureImporterType.Default; importer.sRGBTexture = true;
                importer.alphaIsTransparency = false; importer.mipmapEnabled = false; importer.npotScale = TextureImporterNPOTScale.None;
                importer.maxTextureSize = 4096; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.wrapMode = TextureWrapMode.Clamp; importer.filterMode = FilterMode.Bilinear; importer.SaveAndReimport();
                var original = AssetDatabase.LoadAssetAtPath<Texture2D>(Sources[i]);
                var bottom = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
                if (original == null || bottom == null) throw new InvalidOperationException("Missing source/continuation for " + name);
                var materialPath = "Assets/Resources/Materials/Levels/" + name + ".mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
                if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, materialPath); }
                else material.shader = shader;
                material.SetTexture("_MainTex", original); material.SetTexture("_BottomTex", bottom);
                material.SetFloat("_SourceHeight", original.height);
                var cropTop = i == 3 ? 4f / 7f : 1f;
                material.SetFloat("_BottomUvMaxY", cropTop);
                material.SetFloat("_ExtensionPixels", original.width * (float)bottom.height / bottom.width * cropTop);
                material.SetFloat("_SeamPixels", 24); material.SetColor("_Color", Color.white);
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
