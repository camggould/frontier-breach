#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace IdhHarness
{
    /// <summary>
    /// Automatically configures downloaded Poly Haven 4K HDRI skybox and 2K PBR normal maps
    /// on import so Unity renders true tangent-space normal mapping and crisp 4K panoramic skyboxes
    /// with zero manual Inspector clicks!
    /// </summary>
    [InitializeOnLoad]
    public class IdhPbrTextureImporter : AssetPostprocessor
    {
        static IdhPbrTextureImporter()
        {
            EditorApplication.delayCall += EnsurePbrTexturesConfigured;
        }

        private static void EnsurePbrTexturesConfigured()
        {
            var folders = new System.Collections.Generic.List<string>();
            if (AssetDatabase.IsValidFolder("Assets/Resources/PBR")) folders.Add("Assets/Resources/PBR");
            if (AssetDatabase.IsValidFolder("Assets/Resources/PolyHaven")) folders.Add("Assets/Resources/PolyHaven");
            if (folders.Count == 0) return;

            string[] guids = AssetDatabase.FindAssets("t:Texture", folders.ToArray());
            foreach (string guid in guids)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                if (importer == null) continue;
                if (ConfigureImporter(importer, assetPath))
                {
                    importer.SaveAndReimport();
                }
            }
        }

        private void OnPreprocessTexture()
        {
            ConfigureImporter((TextureImporter)assetImporter, assetPath);
        }

        private static bool ConfigureImporter(TextureImporter importer, string rawPath)
        {
            string path = rawPath.ToLowerInvariant();
            if (!path.Contains("/resources/pbr/") && !path.Contains("/resources/polyhaven/")) return false;

            bool dirty = false;
            if (path.Contains("_normal") || path.Contains("_nor_gl"))
            {
                if (importer.textureType != TextureImporterType.NormalMap) { importer.textureType = TextureImporterType.NormalMap; dirty = true; }
                if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
                if (importer.anisoLevel != 16) { importer.anisoLevel = 16; dirty = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            }
            else if (path.Contains("frontier_skybox") || path.Contains("space_skybox") || path.Contains("planet_gasgiant_4k") || path.Contains("moon_surface_4k"))
            {
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (importer.textureShape != TextureImporterShape.Texture2D) { importer.textureShape = TextureImporterShape.Texture2D; dirty = true; }
                if (importer.maxTextureSize != 4096) { importer.maxTextureSize = 4096; dirty = true; }
                if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }
                if (importer.wrapMode != TextureWrapMode.Clamp) { importer.wrapMode = TextureWrapMode.Clamp; dirty = true; }
                if (importer.filterMode != FilterMode.Bilinear) { importer.filterMode = FilterMode.Bilinear; dirty = true; }
            }
            else if (path.Contains("_albedo") || path.Contains("_diff_"))
            {
                if (importer.textureType != TextureImporterType.Default) { importer.textureType = TextureImporterType.Default; dirty = true; }
                if (importer.maxTextureSize != 2048) { importer.maxTextureSize = 2048; dirty = true; }
                if (importer.anisoLevel != 16) { importer.anisoLevel = 16; dirty = true; }
                if (!importer.mipmapEnabled) { importer.mipmapEnabled = true; dirty = true; }
            }
            return dirty;
        }
    }
}
#endif
