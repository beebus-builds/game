using UnityEditor;
using UnityEngine;

namespace FormulaRacer.EditorTools
{
    /// <summary>Sets sane import settings for the downloaded CC0 PBR textures and HDRI.</summary>
    public static class AssetSetup
    {
        [MenuItem("Formula Racer/Configure Imported Assets")]
        public static void Configure()
        {
            string[] guids = AssetDatabase.FindAssets("", new[] { "Assets/Resources/Textures" });
            int changed = 0;
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) continue;

                bool normal = path.Contains("_nor_gl");
                bool sky = path.EndsWith(".hdr", System.StringComparison.OrdinalIgnoreCase);
                bool before = importer.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default)
                              && importer.wrapMode == TextureWrapMode.Repeat
                              && importer.anisoLevel == 8
                              && importer.maxTextureSize == 1024;

                importer.textureShape = TextureImporterShape.Texture2D;
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.wrapMode = sky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.maxTextureSize = 1024;
                importer.mipmapEnabled = !sky;
                importer.sRGBTexture = !normal && !sky;
                importer.textureCompression = sky ? TextureImporterCompression.Uncompressed
                                                  : TextureImporterCompression.CompressedHQ;

                if (!before)
                {
                    importer.SaveAndReimport();
                    changed++;
                }
            }
            Debug.Log("Imported asset settings applied (" + changed + " textures reimported)");
        }
    }
}
