using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Google Play'e yüklenecek imzalı AAB'yi üretir: Builds/BallHeist-<sürüm>-<kod>.aab
    // İmza anahtarı Keys/ klasöründe durur ve git'e girmez. Anahtarı ve şifresini mutlaka yedekle.
    // Şifreler projeye yazılmaz; her üretimde bu pencereye girilir.
    class BallHeistRelease : EditorWindow
    {
        const string KeyDir = "Keys";
        const string DefaultKeystore = "Keys/ballheist-upload.keystore";
        const string Alias = "ballheist";

        string version = "1.0.0";
        int versionCode = 1;
        string keystorePass = "", keyPass = "", ownerName = "Kadir";
        string log = "";

        [MenuItem("Ball Heist/Google Play paketi (AAB) üret")]
        static void Open()
        {
            var w = GetWindow<BallHeistRelease>(true, "Ball Heist yayın paketi");
            w.minSize = new Vector2(460, 420);
            w.version = PlayerSettings.bundleVersion == "0.1.0" ? "1.0.0" : PlayerSettings.bundleVersion;
            w.versionCode = Mathf.Max(1, PlayerSettings.Android.bundleVersionCode);
        }

        // İmza anahtarı olmadan yayın ayarlarıyla deneme derlemesi (hata ayıklama anahtarıyla imzalanır, Play'e yüklenmez).
        [MenuItem("Ball Heist/Yayın derlemesini dene (imzasız AAB)")]
        static void TryBuild()
        {
            var w = CreateInstance<BallHeistRelease>();
            w.version = "1.0.0"; w.versionCode = 1;
            w.Build(trial: true);
            DestroyImmediate(w);
        }

        void OnGUI()
        {
            EditorGUILayout.LabelField("Sürüm", EditorStyles.boldLabel);
            version = EditorGUILayout.TextField("Sürüm adı", version);
            versionCode = EditorGUILayout.IntField("Sürüm kodu", versionCode);
            EditorGUILayout.HelpBox("Her yüklemede sürüm kodu bir öncekinden büyük olmalı (1, 2, 3...).", MessageType.None);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("İmza anahtarı", EditorStyles.boldLabel);
            bool exists = File.Exists(DefaultKeystore);
            EditorGUILayout.LabelField("Dosya", exists ? DefaultKeystore : DefaultKeystore + "  (henüz yok)");
            keystorePass = EditorGUILayout.PasswordField("Anahtar deposu şifresi", keystorePass);
            keyPass = EditorGUILayout.PasswordField("Anahtar şifresi", keyPass);
            if (!exists)
            {
                ownerName = EditorGUILayout.TextField("Ad (sertifikada)", ownerName);
                EditorGUILayout.HelpBox("İlk kez: iki şifreyi belirle (en az 6 karakter, aynı olabilir), 'Anahtar oluştur'a bas. " +
                    "Keys klasörünü ve şifreleri güvenli bir yere yedekle; kaybolursa Google Play'den yükleme anahtarı sıfırlaması istemek gerekir.", MessageType.Info);
                GUI.enabled = keystorePass.Length >= 6 && keyPass.Length >= 6;
                if (GUILayout.Button("Anahtar oluştur")) CreateKeystore();
                GUI.enabled = true;
            }

            EditorGUILayout.Space();
            GUI.enabled = exists && keystorePass.Length > 0 && keyPass.Length > 0;
            if (GUILayout.Button("AAB üret", GUILayout.Height(36))) Build();
            GUI.enabled = true;

            if (log.Length > 0) EditorGUILayout.HelpBox(log, MessageType.None);
        }

        void CreateKeystore()
        {
            Directory.CreateDirectory(KeyDir);
            string jdk = AndroidExternalToolsSettings.jdkRootPath;
            string keytool = Path.Combine(jdk, "bin", Application.platform == RuntimePlatform.WindowsEditor ? "keytool.exe" : "keytool");
            if (!File.Exists(keytool)) { log = "keytool bulunamadı: " + keytool; return; }
            string dname = "CN=" + ownerName.Replace(",", " ") + ", O=Ball Heist, C=TR";
            var psi = new ProcessStartInfo(keytool,
                $"-genkeypair -v -keystore \"{Path.GetFullPath(DefaultKeystore)}\" -alias {Alias} -keyalg RSA -keysize 2048 -validity 10000 " +
                $"-storepass \"{keystorePass}\" -keypass \"{keyPass}\" -dname \"{dname}\"")
            { UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true, CreateNoWindow = true };
            using (var p = Process.Start(psi))
            {
                p.WaitForExit(60000);
                log = p.ExitCode == 0 ? "Anahtar oluşturuldu. Keys klasörünü yedekle." : "Anahtar oluşturulamadı:\n" + p.StandardError.ReadToEnd();
            }
        }

        void Build(bool trial = false)
        {
            BallHeistIcon.Apply();
            PlayerSettings.bundleVersion = version;
            PlayerSettings.Android.bundleVersionCode = versionCode;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;
            PlayerSettings.Android.useCustomKeystore = !trial;
            if (!trial)
            {
                PlayerSettings.Android.keystoreName = Path.GetFullPath(DefaultKeystore);
                PlayerSettings.Android.keystorePass = keystorePass;
                PlayerSettings.Android.keyaliasName = Alias;
                PlayerSettings.Android.keyaliasPass = keyPass;
            }
            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;
            AssetDatabase.SaveAssets();

            Directory.CreateDirectory("Builds");
            string path = trial ? "Builds/BallHeist-deneme.aab" : $"Builds/BallHeist-{version}-{versionCode}.aab";
            var opt = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = path,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            var r = BuildPipeline.BuildPlayer(opt);
            // Şifreler oturumda kalmasın; APK test menüsü imzasız (hata ayıklama anahtarı) devam etsin.
            PlayerSettings.Android.keystorePass = "";
            PlayerSettings.Android.keyaliasPass = "";
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;

            string size = File.Exists(path) ? (new FileInfo(path).Length / 1048576f).ToString("0.0") + " MB" : "-";
            log = $"{System.DateTime.Now:HH:mm:ss} {r.summary.result}  hata: {r.summary.totalErrors}  dosya: {path}  boyut: {size}";
            File.WriteAllText("Builds/release-log.txt", log);
            UnityEngine.Debug.Log("[BallHeist] AAB: " + log);
            if (!trial && r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded) EditorUtility.RevealInFinder(path);
        }
    }
}
