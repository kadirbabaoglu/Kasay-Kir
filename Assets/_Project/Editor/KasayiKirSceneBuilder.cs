using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KasayiKir.EditorTools
{
    // Oyun sahnesini (kamera + GameController) ve malzemeyi kurar, Build Profiles'a ekler.
    [InitializeOnLoad]
    static class KasayiKirSceneBuilder
    {
        const string Marker = "UserSettings/KasayiKirScene.done";
        const string LogPath = "Logs/KasayiKirSetup.log";
        const string MatFolder = "Assets/_Project/Art/Materials";
        const string MatPath = MatFolder + "/Unlit.mat";
        const string ScenePath = "Assets/_Project/Scenes/Oyun.unity";

        static KasayiKirSceneBuilder()
        {
            if (File.Exists(Marker)) return;
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) Build();
            };
        }

        [MenuItem("Ball Heist/Oyun sahnesini kur")]
        static void Build()
        {
            try
            {
                if (!AssetDatabase.IsValidFolder(MatFolder))
                    AssetDatabase.CreateFolder("Assets/_Project/Art", "Materials");
                var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
                if (mat == null)
                {
                    var sh = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (sh == null) { Log("HATA: Sprite-Unlit-Default shader bulunamadı."); return; }
                    mat = new Material(sh);
                    AssetDatabase.CreateAsset(mat, MatPath);
                }

                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color32(11, 18, 48, 255);
                camGo.transform.position = new Vector3(5f, 10f, -10f);
                camGo.AddComponent<AudioListener>();

                var game = new GameObject("Oyun");
                game.AddComponent<KasayiKir.GameController>().unlitMaterial = mat;

                EditorSceneManager.SaveScene(scene, ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
                AssetDatabase.SaveAssets();
                Directory.CreateDirectory("UserSettings");
                File.WriteAllText(Marker, DateTime.Now.ToString("s"));
                Log("Oyun sahnesi kuruldu: " + ScenePath);
            }
            catch (Exception e)
            {
                Log("HATA (sahne): " + e);
            }
        }

        static void Log(string s)
        {
            Debug.Log("[KasayiKirSetup] " + s);
            File.AppendAllText(LogPath, s + "\n");
        }
    }
}
