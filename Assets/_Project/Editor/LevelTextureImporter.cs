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

        // levels.json değişince dünya dosyası kendiliğinden yeniden kurulur.
        static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var p in imported)
            {
                if (p.StartsWith(Root + "World01/") && p.EndsWith("levels.json"))
                {
                    EditorApplication.delayCall += () =>
                    {
                        if (!EditorApplication.isPlayingOrWillChangePlaymode) KasayiKirWorldBuilder.BuildWorld01();
                    };
                    return;
                }
            }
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
