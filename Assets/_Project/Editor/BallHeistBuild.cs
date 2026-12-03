using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Telefonda denemek için geliştirme APK'sı: Builds/BallHeist-dev.apk (git'e girmez).
    static class BallHeistBuild
    {
        [MenuItem("Ball Heist/Android test APK'sı üret")]
        static void BuildDevApk()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            Directory.CreateDirectory("Builds");
            EditorUserBuildSettings.buildAppBundle = false;
            var opt = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/BallHeist-dev.apk",
                target = BuildTarget.Android,
                options = BuildOptions.Development
            };
            var r = BuildPipeline.BuildPlayer(opt);
            string msg = $"{System.DateTime.Now:HH:mm:ss} {r.summary.result}  hata: {r.summary.totalErrors}  boyut: {r.summary.totalSize / 1048576f:0.0} MB  süre: {r.summary.totalTime}";
            File.WriteAllText("Builds/build-log.txt", msg);
            Debug.Log("[BallHeist] APK: " + msg);
        }
    }
}
