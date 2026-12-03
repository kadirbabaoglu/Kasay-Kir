using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KasayiKir.EditorTools
{
    // Levels/WorldNN klasörlerindeki PNG'lerden ve levels.json'dan WorldConfig dosyalarını kurar,
    // hepsini sırayla Oyun sahnesindeki GameController'a bağlar.
    [InitializeOnLoad]
    static class KasayiKirWorldBuilder
    {
        const string Marker = "UserSettings/KasayiKirWorlds2.done";
        const string LogPath = "Logs/KasayiKirSetup.log";
        const string ScenePath = "Assets/_Project/Scenes/Oyun.unity";
        static readonly string[] Names =
        {
            "Banka kasası", "Korsan sandığı", "Firavun mezarı", "Ejderha ini", "Ninja dojosu",
            "Buz kalesi", "Şeker fabrikası", "Langirt salonu", "Robot laboratuvarı", "Altın şehir"
        };

        [Serializable] class Meta { public string file; public int startBalls = 1; public int twoStarBalls = 30; public float speed; public bool boss; }
        [Serializable] class MetaList { public string name; public float paddle; public Meta[] levels; }

        static KasayiKirWorldBuilder()
        {
            if (File.Exists(Marker)) return;
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) BuildAll();
            };
        }

        [MenuItem("Kasayı Kır/Dünyaları PNG'lerden kur")]
        internal static void BuildAll()
        {
            var built = new List<WorldConfig>();
            for (int n = 1; n <= 10; n++)
            {
                if (!File.Exists($"Assets/_Project/Levels/World{n:00}/levels.json")) continue;
                var w = Build(n);
                if (w != null) built.Add(w);
            }
            if (built.Count == 0) { Log("HATA: hiç dünya bulunamadı."); return; }
            AttachToScene(built.ToArray());
            Directory.CreateDirectory("UserSettings");
            File.WriteAllText(Marker, DateTime.Now.ToString("s"));
            Log($"{DateTime.Now:HH:mm:ss} dünyalar kuruldu: " + string.Join(", ", built.Select(w => $"{w.worldNumber} ({w.levels.Length})")));
        }

        // Eski menü adı: levels.json değişince içe aktarıcı bunu çağırır.
        internal static void BuildWorld01() => BuildAll();

        static WorldConfig Build(int number)
        {
            string folder = $"Assets/_Project/Levels/World{number:00}";
            string assetPath = $"Assets/_Project/Data/World{number:00}.asset";
            try
            {
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "/levels.json");
                if (json == null) { Log($"HATA: {folder}/levels.json içe aktarılmamış."); return null; }
                var meta = JsonUtility.FromJson<MetaList>(json.text);

                var world = AssetDatabase.LoadAssetAtPath<WorldConfig>(assetPath);
                if (world == null)
                {
                    world = ScriptableObject.CreateInstance<WorldConfig>();
                    AssetDatabase.CreateAsset(world, assetPath);
                }
                world.worldNumber = number;
                world.worldName = !string.IsNullOrEmpty(meta.name) ? meta.name : Names[number - 1];
                world.paddleWidthPercent = meta.paddle > 0f ? meta.paddle : 30f;

                var list = new List<LevelEntry>();
                foreach (var m in meta.levels)
                {
                    string path = folder + "/" + m.file;
                    if (AssetImporter.GetAtPath(path) is TextureImporter ti && LevelTextureImporter.Apply(ti))
                        ti.SaveAndReimport();
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    if (tex == null) { Log("HATA: bulunamadı " + path); continue; }
                    list.Add(new LevelEntry { map = tex, startBalls = m.startBalls, twoStarBalls = m.twoStarBalls, ballSpeed = m.speed, boss = m.boss });
                }
                world.levels = list.ToArray();
                EditorUtility.SetDirty(world);
                AssetDatabase.SaveAssets();
                return world;
            }
            catch (Exception e)
            {
                Log("HATA (dünya " + number + "): " + e);
                return null;
            }
        }

        static void AttachToScene(WorldConfig[] worlds)
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var gc = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<GameController>()).FirstOrDefault(c => c != null);
            if (gc == null) { Log("HATA: Oyun sahnesinde GameController yok."); return; }
            gc.worlds = worlds;
            gc.world = worlds[0];
            EditorUtility.SetDirty(gc);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!wasOpen) EditorSceneManager.CloseScene(scene, true);
        }

        static void Log(string s)
        {
            Debug.Log("[KasayiKirSetup] " + s);
            File.AppendAllText(LogPath, s + "\n");
        }
    }
}
