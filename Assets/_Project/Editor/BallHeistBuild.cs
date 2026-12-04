using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Telefonda denemek için geliştirme APK'sı: Builds/BallHeist-dev.apk (git'e girmez).
    // Terminalden (Unity kapalıyken): Unity -batchmode -quit -projectPath . -buildTarget Android
    //   -executeMethod KasayiKir.EditorTools.BallHeistBuild.Cli -logFile Builds/unity-cli.log
    public static class BallHeistBuild
    {
        // Terminal derlemesi: başarısızsa çıkış kodu 1 olur.
        public static void Cli()
        {
            bool ok = BuildDevApk();
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        [MenuItem("Ball Heist/Android test APK'sı üret")]
        static void BuildDevApkMenu() => BuildDevApk();

        public static bool BuildDevApk()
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
            return r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded;
        }
    }
}
