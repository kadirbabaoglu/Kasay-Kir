using UnityEditor;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Levels klasöründeki PNG'ler bölüm verisidir: renkler bozulmadan, okunabilir şekilde içeri alınır.
    class LevelTextureImporter : AssetPostprocessor
    {
        public const string Root = "Assets/_Project/Levels/";

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Root)) return;
            Apply((TextureImporter)assetImporter);
        }

        public static bool Apply(TextureImporter ti)
        {
            bool changed = ti.textureType != TextureImporterType.Default || !ti.isReadable || ti.mipmapEnabled ||
                           ti.filterMode != FilterMode.Point || ti.textureCompression != TextureImporterCompression.Uncompressed ||
                           ti.npotScale != TextureImporterNPOTScale.None || ti.alphaIsTransparency;
            ti.textureType = TextureImporterType.Default;
            ti.isReadable = true;
            ti.mipmapEnabled = false;
            ti.filterMode = FilterMode.Point;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.npotScale = TextureImporterNPOTScale.None;
            ti.alphaIsTransparency = false;
            return changed;
        }
    }
}
