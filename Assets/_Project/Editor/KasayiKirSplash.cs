using System.IO;
using UnityEditor;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Unity açılış logosunu kapatır (Unity 6'da ücretsiz planda da kapatılabiliyor).
    // Oyunun kendi logosu ana menüde. Bir kez çalışır.
    [InitializeOnLoad]
    static class KasayiKirSplash
    {
        const string Marker = "UserSettings/KasayiKirSplash.done";

        static KasayiKirSplash()
        {
            if (File.Exists(Marker)) return;
            EditorApplication.delayCall += Apply;
        }

        [MenuItem("Kasayı Kır/Unity açılış logosunu kapat")]
        static void Apply()
        {
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.SplashScreen.backgroundColor = new Color32(11, 18, 48, 255);
            Directory.CreateDirectory("UserSettings");
            File.WriteAllText(Marker, "ok");
            File.AppendAllText("Logs/KasayiKirSetup.log",
                System.DateTime.Now.ToString("HH:mm:ss") + " açılış logosu kapatıldı: show=" + PlayerSettings.SplashScreen.show + "\n");
            Debug.Log("[KasayiKir] Unity açılış logosu kapatıldı.");
        }
    }
}
