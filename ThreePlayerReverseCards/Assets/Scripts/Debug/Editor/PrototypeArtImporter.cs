using UnityEditor;
using UnityEngine;

namespace ReverseCards.Debugging
{
    public static class PrototypeArtImporter
    {
        /// <summary>仅将独立导出的原型美术设置为可供后续 Unity 界面使用的透明精灵。</summary>
        [MenuItem("Reverse Cards/Import Prototype Art")]
        public static void Import()
        {
            AssetDatabase.Refresh();
            const string root = "Assets/Art/PrototypeExtracted";
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { root }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) continue;
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            AssetDatabase.SaveAssets();
        }
    }
}
