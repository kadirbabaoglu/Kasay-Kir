#if UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;

namespace KasayiKir
{
    // Yalnız editörde: tanıtım videosu için oyunu kare kare JPG olarak kaydeder.
    // Time.captureFramerate sayesinde kayıt yavaş olsa da oyun zamanı her karede tam 1/fps ilerler.
    public class FrameRecorder : MonoBehaviour
    {
        static FrameRecorder current;
        string dir;
        int frame;

        public static bool Recording => current != null;

        public static string Begin(string root, int fps)
        {
            if (current != null) return current.dir;
            Directory.CreateDirectory(root);
            int n = 1;
            while (Directory.Exists(Path.Combine(root, "clip-" + n.ToString("00")))) n++;
            string dir = Path.Combine(root, "clip-" + n.ToString("00"));
            Directory.CreateDirectory(dir);
            var go = new GameObject("KareKaydedici");
            DontDestroyOnLoad(go);
            current = go.AddComponent<FrameRecorder>();
            current.dir = dir;
            Time.captureFramerate = fps;
            current.StartCoroutine(current.Loop());
            return dir;
        }

        public static int End()
        {
            if (current == null) return 0;
            int n = current.frame;
            Time.captureFramerate = 0;
            Destroy(current.gameObject);
            current = null;
            return n;
        }

        IEnumerator Loop()
        {
            var eof = new WaitForEndOfFrame();
            while (true)
            {
                yield return eof;
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, "f" + frame.ToString("00000") + ".jpg"), tex.EncodeToJPG(92));
                Destroy(tex);
                frame++;
            }
        }

        void OnDestroy() { if (current == this) { Time.captureFramerate = 0; current = null; } }
    }
}
#endif
