using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Projeyi bir kez Kasayı Kır ayarlarına getirir. Menüden tekrar çalıştırılabilir.
    [InitializeOnLoad]
    static class KasayiKirSetup
    {
        const string Marker = "UserSettings/KasayiKirSetup.done";
        const string LogPath = "Logs/KasayiKirSetup.log";

        static KasayiKirSetup()
        {
            if (File.Exists(Marker)) return;
            EditorApplication.delayCall += Run;
        }

        [MenuItem("Kasayı Kır/Proje ayarlarını uygula")]
        static void Run()
        {
            var log = new StringBuilder();
            void L(string s) { log.AppendLine(s); Debug.Log("[KasayiKirSetup] " + s); }

            try
            {
                PlayerSettings.companyName = "Kadir";
                PlayerSettings.productName = "Kasayı Kır";
                PlayerSettings.bundleVersion = "0.1.0";
                PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.kadir.kasayikir");
                PlayerSettings.Android.bundleVersionCode = 1;
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
                PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
                PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
                PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
                PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
                AssetDatabase.SaveAssets();
                L("Player ayarları uygulandı.");
            }
            catch (Exception e) { L("HATA (Player ayarları): " + e.Message); }

            try
            {
                Client.AddAndRemove(new[] { "com.unity.burst@2.0.0", "com.unity.collections@6.6.0", "com.unity.mathematics@1.4.0" }, null);
                L("Burst, Collections, Mathematics doğrudan bağımlılık olarak istendi.");
            }
            catch (Exception e) { L("HATA (paketler): " + e.Message); }

            bool androidOk = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            L("Android modülü: " + (androidOk ? "kurulu" : "KURULU DEĞİL"));

            Directory.CreateDirectory("UserSettings");
            File.WriteAllText(Marker, DateTime.Now.ToString("s"));
            File.WriteAllText(LogPath, log.ToString());

            if (androidOk && EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorApplication.delayCall += () =>
                {
                    bool ok = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                    File.AppendAllText(LogPath, "Android'e geçiş: " + (ok ? "tamam" : "başarısız") + "\n");
                };
            }
        }
    }
}
