using System;
using System.IO;
using Spine.Unity;
using UnityEditor;
using UnityEngine;

namespace ClutterHunt.Editor
{
    public static class SpineOrderBasketBuilder
    {
        [MenuItem("Clutter Hunt/Build Spine Order Baskets")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play Mode first");
            var shader = Shader.Find("Spine/SkeletonGraphic");
            if (shader == null) throw new InvalidOperationException("Missing SkeletonGraphic shader");
            var root = new GameObject("SpineOrderBaskets", typeof(RectTransform));
            try
            {
                foreach (var side in new[] { "Left", "Middle", "Right" })
                {
                    var folder = "Assets/Art/Spine/OrderBaskets/" + side + "/";
                    foreach (var file in Directory.GetFiles(folder, "*.png"))
                    {
                        AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceSynchronousImport);
                        var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                        importer.textureType = TextureImporterType.Default;
                        importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
                        importer.npotScale = TextureImporterNPOTScale.None; importer.maxTextureSize = 4096;
                        importer.textureCompression = TextureImporterCompression.Uncompressed;
                        importer.SaveAndReimport();
                    }
                    AssetDatabase.ImportAsset(folder + "Skeleton.json.txt", ImportAssetOptions.ForceSynchronousImport);
                    AssetDatabase.ImportAsset(folder + "Export.atlas.txt", ImportAssetOptions.ForceSynchronousImport);
                    var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Directory.GetFiles(folder, "*.png")[0]);
                    var material = new Material(shader) { name = side + " UI", mainTexture = texture };
                    material.SetFloat("_StraightAlphaInput", 1); material.EnableKeyword("_STRAIGHT_ALPHA_INPUT");
                    material.SetFloat("_CanvasGroupCompatible", 1); material.EnableKeyword("_CANVAS_GROUP_COMPATIBLE");
                    material = Save(material, folder + "BasketUI.mat");
                    var atlas = SpineAtlasAsset.CreateRuntimeInstance(AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "Export.atlas.txt"), new[] { material }, true);
                    atlas = Save(atlas, folder + "BasketAtlas.asset");
                    var data = SkeletonDataAsset.CreateRuntimeInstance(AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "Skeleton.json.txt"), atlas, true, 1f);
                    if (data.GetSkeletonData(false) == null) throw new InvalidOperationException("Cannot read " + side);
                    data = Save(data, folder + "BasketSkeleton.asset");
                    var go = new GameObject(side, typeof(RectTransform)); go.transform.SetParent(root.transform, false);
                    var graphic = go.AddComponent<SkeletonGraphic>();
                    graphic.skeletonDataAsset = data; graphic.material = material;
                    graphic.initialSkinName = "蓝"; graphic.raycastTarget = false;
                }
                root.SetActive(false);
                PrefabUtility.SaveAsPrefabAsset(root, "Assets/Resources/Prefabs/UI/SpineOrderBaskets.prefab");
                AssetDatabase.SaveAssets();
                Debug.Log("SPINE_ORDER_BASKETS_BUILT");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static T Save<T>(T value, string path) where T : UnityEngine.Object
        {
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null) { AssetDatabase.CreateAsset(value, path); return value; }
            else
            {
                EditorUtility.CopySerialized(value, existing);
                UnityEngine.Object.DestroyImmediate(value);
                EditorUtility.SetDirty(existing);
                return existing;
            }
        }
    }
}
