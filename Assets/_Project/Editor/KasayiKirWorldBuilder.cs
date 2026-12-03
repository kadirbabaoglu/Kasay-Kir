using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KasayiKir.EditorTools
{
    // Levels/WorldNN klasöründeki PNG'lerden ve levels.json'dan WorldConfig dosyasını kurar,
    // 1. dünyayı Oyun sahnesine bağlar.
    [InitializeOnLoad]
    static class KasayiKirWorldBuilder
    {
        const string Marker = "UserSettings/KasayiKirWorld01.done";
        const string LogPath = "Logs/KasayiKirSetup.log";
        const string ScenePath = "Assets/_Project/Scenes/Oyun.unity";

        [Serializable] class Meta { public string file; public int startBalls = 1; public int twoStarBalls = 30; public float speed; public bool boss; }
        [Serializable] class MetaList { public Meta[] levels; }

        static KasayiKirWorldBuilder()
        {
            if (File.Exists(Marker)) return;
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode) BuildWorld01();
            };
        }

        [MenuItem("Kasayı Kır/1. dünyayı PNG'lerden kur")]
        internal static void BuildWorld01() => Build(1, "Banka kasası");

        static void Build(int number, string name)
        {
            string folder = $"Assets/_Project/Levels/World{number:00}";
            string assetPath = $"Assets/_Project/Data/World{number:00}.asset";
            try
            {
                var json = AssetDatabase.LoadAssetAtPath<TextAsset>(folder + "/levels.json");
                if (json == null) { Log($"HATA: {folder}/levels.json yok."); return; }
                var meta = JsonUtility.FromJson<MetaList>(json.text);

                var world = AssetDatabase.LoadAssetAtPath<WorldConfig>(assetPath);
                if (world == null)
                {
                    world = ScriptableObject.CreateInstance<WorldConfig>();
                    AssetDatabase.CreateAsset(world, assetPath);
                }
                world.worldNumber = number;
                world.worldName = name;

                var list = new System.Collections.Generic.List<LevelEntry>();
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

                if (number == 1) AttachToScene(world);
                Directory.CreateDirectory("UserSettings");
                if (number == 1) File.WriteAllText(Marker, DateTime.Now.ToString("s"));
                Log($"{number}. dünya kuruldu: {world.levels.Length} bölüm.");
            }
            catch (Exception e)
            {
                Log("HATA (dünya): " + e);
            }
        }

        static void AttachToScene(WorldConfig world)
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            bool wasOpen = scene.IsValid() && scene.isLoaded;
            if (!wasOpen) scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            var gc = scene.GetRootGameObjects().Select(g => g.GetComponentInChildren<GameController>()).FirstOrDefault(c => c != null);
            if (gc == null) { Log("HATA: Oyun sahnesinde GameController yok."); return; }
            gc.world = world;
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
