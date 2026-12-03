using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Uygulama ikonunu Art/Icon klasöründeki PNG'lerden ayarlar (varsayılan + Android uyarlanabilir; Unity 6.6'da yuvarlak/eski türleri kalktı).
    static class BallHeistIcon
    {
        const string Dir = "Assets/_Project/Art/Icon/";

        [MenuItem("Ball Heist/Uygulama ikonunu uygula")]
        public static void Apply()
        {
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "icon-1024.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "adaptive-bg-432.png");
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "adaptive-fg-432.png");
            if (full == null || bg == null || fg == null) { Debug.LogError("[BallHeist] İkon dosyaları bulunamadı: " + Dir); return; }

            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);

            var android = NamedBuildTarget.Android;
            var adaptive = PlayerSettings.GetPlatformIcons(android, AndroidPlatformIconKind.Adaptive);
            foreach (var ic in adaptive) { ic.SetTexture(bg, 0); ic.SetTexture(fg, 1); }
            PlayerSettings.SetPlatformIcons(android, AndroidPlatformIconKind.Adaptive, adaptive);
            AssetDatabase.SaveAssets();
            Debug.Log("[BallHeist] Uygulama ikonu ayarlandı.");
        }
    }
}
