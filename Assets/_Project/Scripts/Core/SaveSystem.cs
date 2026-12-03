using System;
using System.IO;
using UnityEngine;

namespace KasayiKir
{
    // Tüm ilerleme tek bir JSON dosyasında. Önce geçici dosyaya yazılır, eski kayıt yedeklenir.
    [Serializable]
    public class SaveData
    {
        public int version = SaveSystem.Version;
        public int gold;
        public int unlockedLevel;            // açık en yüksek bölüm (genel sıra: dünya*30 + bölüm)
        public int[] stars = new int[300];   // bölüm başına en iyi yıldız
        public int[] powerLevels = new int[5];
        public string[] ownedSkins = new string[0];
        public int dailyStreak;
        public string lastDailyDate = "";
        public int[] taskProgress = new int[0];
        public string[] achievements = new string[0];
        public int adCounter;
        public bool music = true, sfx = true, haptics = true, devStats = true;
        public int seenBricks;               // ipucu gösterilmiş tuğla türleri (bit = tür)
        public bool testUnlockAll;           // yalnız editör / geliştirme sürümünde: bütün bölümler açık
        public string language = "";
    }

    public static class SaveSystem
    {
        public const int Version = 1;
        public static SaveData Data { get; private set; }

        static string Dir => Application.persistentDataPath;
        static string MainPath => Path.Combine(Dir, "kayit.json");
        static string TempPath => Path.Combine(Dir, "kayit.tmp");
        static string BackupPath => Path.Combine(Dir, "kayit.bak");

        // Editörde Play'ler arasında statik alan kalabilir; her Play kayıt dosyasından okunur.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Data = null;

        public static void Load()
        {
            if (Data != null) return;
            Data = TryRead(MainPath) ?? TryRead(BackupPath) ?? new SaveData();
            Migrate(Data);
        }

        static SaveData TryRead(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
                return d;
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kayit] okunamadı: " + path + " " + e.Message);
                return null;
            }
        }

        static void Migrate(SaveData d)
        {
            if (d.stars == null || d.stars.Length < 300) Array.Resize(ref d.stars, 300);
            if (d.powerLevels == null || d.powerLevels.Length < 5) Array.Resize(ref d.powerLevels, 5);
            d.version = Version;
        }

        public static void Save()
        {
            if (Data == null) return;
            try
            {
                File.WriteAllText(TempPath, JsonUtility.ToJson(Data));
                if (File.Exists(MainPath)) File.Copy(MainPath, BackupPath, true);
                File.Copy(TempPath, MainPath, true);
                File.Delete(TempPath);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Kayit] yazılamadı: " + e.Message);
            }
        }

        public static int TotalStars(int world)
        {
            int s = 0;
            for (int i = 0; i < 30; i++) s += Data.stars[(world - 1) * 30 + i];
            return s;
        }
    }
}
