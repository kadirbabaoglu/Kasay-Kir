#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace KasayiKir
{
    // Yalnız editörde: tanıtım videosu senaryosunu kendi kendine oynatıp her sahneyi ayrı klasöre kaydeder.
    // Senaryo: virgülle ayrılmış adımlar. "9-16" bölümü baştan sona oynatır (kaybederse en çok 3 kez dener),
    // "menu" ana menüyü, "map:7" 7. dünyanın haritasını 1,5 sn gösterir. Kayıtlar Builds/Video/clip-NN,
    // her kliğin yanında kare kare top sayısı (frames.csv); özet Builds/Video/senaryo-log.txt.
    public class VideoDirector : MonoBehaviour
    {
        public const string DefaultScript = "menu,9-16,6-15,7-23,8-25,10-19,map:1,map:4,map:7,map:10";
        static VideoDirector current;
        public static bool Running => current != null;

        public static string Run(string script)
        {
            if (current != null) return "zaten çalışıyor";
            var gc = Object.FindFirstObjectByType<GameController>();
            if (gc == null) return "GameController yok (Play'e gir)";
            Application.runInBackground = true;   // editör arka plandayken de kayıt sürsün
            var go = new GameObject("VideoYonetmeni");
            DontDestroyOnLoad(go);
            current = go.AddComponent<VideoDirector>();
            current.StartCoroutine(current.Go(gc, script));
            return "başladı: " + script;
        }

        public static void Stop()
        {
            if (current == null) return;
            FrameRecorder.End();
            Destroy(current.gameObject);
            current = null;
        }

        static void Log(string line)
        {
            Directory.CreateDirectory("Builds/Video");
            File.AppendAllText("Builds/Video/senaryo-log.txt", System.DateTime.Now.ToString("HH:mm:ss") + " " + line + "\n");
            Debug.Log("[Video] " + line);
        }

        IEnumerator Go(GameController gc, string script)
        {
            const int fps = 30;
            Log("senaryo: " + script);
            foreach (var raw in script.Split(','))
            {
                string step = raw.Trim();
                if (step.Length == 0) continue;
                if (step == "menu" || step.StartsWith("map:"))
                {
                    if (step == "menu") gc.VideoMenu(); else gc.VideoMap(int.Parse(step.Substring(4)));
                    yield return null; yield return null;
                    string dir = FrameRecorder.Begin("Builds/Video", fps);
                    for (int f = 0; f < 45; f++) yield return null;
                    Log($"{step} -> {dir} kare {FrameRecorder.End()}");
                    continue;
                }
                var parts = step.Split('-');
                int wn = int.Parse(parts[0]), li = int.Parse(parts[1]) - 1;
                for (int attempt = 1; attempt <= 3; attempt++)
                {
                    gc.VideoMenu();
                    yield return null; yield return null;
                    string dir = FrameRecorder.Begin("Builds/Video", fps);
                    gc.VideoPlay(wn, li);
                    var csv = new StringBuilder("frame,balls,goldLeft,opening,ended\n");
                    int frame = 0, endAt = -1, limit = 240 * fps;
                    while (frame < limit)
                    {
                        yield return null;
                        frame++;
                        csv.Append(frame).Append(',').Append(gc.VideoBalls).Append(',').Append(gc.VideoGoldLeft).Append(',')
                           .Append(gc.VideoOpening ? 1 : 0).Append(',').Append(gc.VideoLevelEnded ? 1 : 0).Append('\n');
                        if (gc.VideoLevelEnded && endAt < 0) endAt = frame;
                        if (endAt >= 0 && frame - endAt >= 3 * fps) break;   // sonuç penceresi 3 sn görünsün
                    }
                    int n = FrameRecorder.End();
                    File.WriteAllText(Path.Combine(dir, "frames.csv"), csv.ToString());
                    bool won = gc.VideoLevelEnded && gc.LastWon;
                    Log($"{step} deneme {attempt} {(won ? "KAZANDI" : "kaybetti")} -> {dir} kare {n}");
                    if (won) break;
                }
            }
            gc.VideoMenu();
            Log("senaryo bitti");
            current = null;
            Destroy(gameObject);
        }
    }
}
#endif
