using UnityEditor;
using UnityEditor.PackageManager;
using UnityEditor.PackageManager.Requests;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Reklam paketi (Ads Mediation = LevelPlay) Unity'nin kendi paket deposundan, sürümü Unity'ye seçtirilerek kurulur.
    static class BallHeistPackages
    {
        static AddRequest req;

        [MenuItem("Ball Heist/Reklam paketini kur (Ads Mediation)")]
        static void InstallAds()
        {
            req = Client.Add("com.unity.services.levelplay");
            EditorApplication.update += Poll;
            Debug.Log("[BallHeist] Ads Mediation paketi isteniyor...");
        }

        static void Poll()
        {
            if (req == null || !req.IsCompleted) return;
            EditorApplication.update -= Poll;
            if (req.Status == StatusCode.Success) Debug.Log("[BallHeist] Kuruldu: " + req.Result.packageId);
            else Debug.LogError("[BallHeist] Kurulamadı: " + req.Error?.message);
            req = null;
        }
    }
}
