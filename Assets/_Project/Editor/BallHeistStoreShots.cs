using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KasayiKir.EditorTools
{
    // Mağaza ekran görüntüleri: Game görünümünü 1080x1920 yapar, test düğmelerini gizler,
    // Play sırasında "Görüntü al" ile Docs/Store/screens/ klasörüne PNG kaydeder.
    static class BallHeistStoreShots
    {
        const string Dir = "Docs/Store/screens";

        [MenuItem("Ball Heist/Mağaza görüntüleri/1. Hazırla (1080x1920, test düğmeleri gizli)")]
        static void Prepare()
        {
            PlayerPrefs.SetInt("bh_storeShots", 1);
            PlayerPrefs.Save();
            SetGameViewSize(1080, 1920);
            Debug.Log("[BallHeist] Mağaza görüntüsü modu açık. Play'e gir, sonra 'Görüntü al'.");
        }

        [MenuItem("Ball Heist/Mağaza görüntüleri/2. Görüntü al")]
        static void Shot()
        {
            Directory.CreateDirectory(Dir);
            int n = 1;
            while (File.Exists($"{Dir}/shot-{n:00}.png")) n++;
            string path = $"{Dir}/shot-{n:00}.png";
            ScreenCapture.CaptureScreenshot(path);
            Debug.Log("[BallHeist] Kaydedildi: " + path);
        }

        [MenuItem("Ball Heist/Mağaza görüntüleri/Oyunda +1000 top")]
        static void Stress()
        {
            var gc = Object.FindFirstObjectByType<KasayiKir.GameController>();
            if (gc != null) gc.StressTest();
        }

        [MenuItem("Ball Heist/Mağaza görüntüleri/Video kaydı başlat")]
        static void RecStart()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[BallHeist] Önce Play'e gir."); return; }
            Debug.Log("[BallHeist] Video kaydı: " + KasayiKir.FrameRecorder.Begin("Builds/Video", 30));
        }

        [MenuItem("Ball Heist/Mağaza görüntüleri/Video kaydı durdur")]
        static void RecStop()
        {
            Debug.Log("[BallHeist] Video kaydı bitti, kare: " + KasayiKir.FrameRecorder.End());
        }

        // Senaryo Builds/Video/senaryo.txt dosyasında durur (yoksa VideoDirector.DefaultScript).
        [MenuItem("Ball Heist/Mağaza görüntüleri/Video senaryosunu çek")]
        static void RunScript()
        {
            if (!Application.isPlaying) { Debug.LogWarning("[BallHeist] Önce Play'e gir."); return; }
            string f = "Builds/Video/senaryo.txt";
            string script = File.Exists(f) ? File.ReadAllText(f).Trim() : KasayiKir.VideoDirector.DefaultScript;
            Debug.Log("[BallHeist] Video senaryosu: " + KasayiKir.VideoDirector.Run(script));
        }

        [MenuItem("Ball Heist/Mağaza görüntüleri/Video senaryosunu durdur")]
        static void StopScript() => KasayiKir.VideoDirector.Stop();

        [MenuItem("Ball Heist/Mağaza görüntüleri/3. Bitir (test düğmeleri geri gelsin)")]
        static void Finish()
        {
            PlayerPrefs.SetInt("bh_storeShots", 0);
            PlayerPrefs.Save();
            Debug.Log("[BallHeist] Mağaza görüntüsü modu kapandı.");
        }

        // Game görünümünün çözünürlük listesine 1080x1920 ekler ve onu seçer (Unity'nin iç API'si, yansıma ile).
        static void SetGameViewSize(int w, int h)
        {
            var asm = typeof(Editor).Assembly;
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            var instance = singleton.GetProperty("instance").GetValue(null);
            var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[] { (int)GameViewSizeGroupType.Android });
            var groupType = group.GetType();
            int total = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null);
            var getSize = groupType.GetMethod("GetGameViewSize");
            int index = -1;
            for (int i = 0; i < total; i++)
            {
                var s = getSize.Invoke(group, new object[] { i });
                var st = s.GetType();
                if ((int)st.GetProperty("width").GetValue(s) == w && (int)st.GetProperty("height").GetValue(s) == h &&
                    st.GetProperty("sizeType").GetValue(s).ToString() == "FixedResolution") { index = i; break; }
            }
            if (index < 0)
            {
                var sizeType = asm.GetType("UnityEditor.GameViewSize");
                var kindType = asm.GetType("UnityEditor.GameViewSizeType");
                var ctor = sizeType.GetConstructor(new[] { kindType, typeof(int), typeof(int), typeof(string) });
                var size = ctor.Invoke(new object[] { Enum.Parse(kindType, "FixedResolution"), w, h, "Mağaza " + w + "x" + h });
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
            }
            var gvType = asm.GetType("UnityEditor.GameView");
            var gv = EditorWindow.GetWindow(gvType);
            var prop = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null) prop.SetValue(gv, index);
            else gvType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                       .Invoke(gv, new object[] { index, null });
            gv.Repaint();
        }
    }
}
