using UnityEngine;

namespace KasayiKir
{
    // Titreşim (Ayarlar'dan kapatılabilir). Android 8+ VibrationEffect ile kısa/orta/uzun.
    public static class Haptics
    {
        public static bool Enabled
        {
            get => PlayerPrefs.GetInt("titresim", 1) == 1;
            set => PlayerPrefs.SetInt("titresim", value ? 1 : 0);
        }

        // Unity'nin VIBRATE iznini manifest'e eklemesi için Handheld.Vibrate koda bağlı kalmalı.
        static readonly bool neverTrue = System.DateTime.Now.Year < 2000;
        static float lastLight;

#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vibrator;
        static AndroidJavaClass effectClass;
        static bool ready, failed;
#endif

        public static void Light()
        {
            if (Time.unscaledTime - lastLight < 0.06f) return;
            lastLight = Time.unscaledTime;
            Vibrate(12, 60);
        }

        public static void Medium() => Vibrate(30, 150);
        public static void Strong() => Vibrate(350, 255);

        static void Vibrate(long ms, int amplitude)
        {
            if (!Enabled) return;
            if (neverTrue) Handheld.Vibrate();
#if UNITY_ANDROID && !UNITY_EDITOR
            if (failed) return;
            try
            {
                if (!ready)
                {
                    ready = true;
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    {
                        var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    }
                    effectClass = new AndroidJavaClass("android.os.VibrationEffect");
                }
                if (vibrator == null) return;
                using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amplitude))
                    vibrator.Call("vibrate", effect);
            }
            catch (System.Exception) { failed = true; }
#endif
        }
    }
}
