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
        // Günlük görevler
        public string taskDay = "";
        public int[] taskIds = new int[0];
        public bool[] taskClaimed = new bool[0];
        public bool taskBonus;
        // Günün Kasası
        public string vaultDay = "";
        public bool vaultDone;
        // Hazırlık gücü envanteri: +5 top, kalkan, geniş raket
        public int[] boosters = new int[3];
        // Görünümler: sahip olunanlar bit maskesi (0. hep var), seçili olanlar
        public int ownedPaddle = 1, ownedBall = 1, ownedFx = 1;
        public int selPaddle, selBall, selFx;
        // İstatistikler (görev ve başarımlar için)
        public int statBricks, statVaults, statDiamonds, statExplosives, statHard, statCaps, statSplits;
        public int statThree, statBoss, statPeak, statWorldsDone;
        public int adCounter;
        // Reklam: izin penceresi cevabı, geçiş reklamı sayaçları, mağazadaki ödüllü reklam hakkı
        public bool consentAsked, adConsent;
        public int levelEndsSinceInter, levelEndsSinceRewarded = 99;
        public long lastInterUnix;
        public bool interOwed;                 // sırası gelmiş ama henüz gösterilmemiş geçiş reklamı
        public string shopAdDay = "";
        public int shopAdCount;
        public int[] attempts = new int[300];   // bölüm başına deneme sayısı (istatistik için)
        public bool music = true, sfx = true, haptics = true, devStats = false;
        public int seenBricks;               // ipucu gösterilmiş tuğla türleri (bit = tür)
        public bool testUnlockAll;           // yalnız editör / geliştirme sürümünde: bütün bölümler açık
        public string language = "";
    }

    public static class SaveSystem
    {
        public const int Version = 2;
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
            if (d.boosters == null || d.boosters.Length < 3) Array.Resize(ref d.boosters, 3);
            if (d.attempts == null || d.attempts.Length < 300) Array.Resize(ref d.attempts, 300);
            if (d.taskIds == null) d.taskIds = new int[0];
            if (d.taskProgress == null || d.taskProgress.Length != d.taskIds.Length) d.taskProgress = new int[d.taskIds.Length];
            if (d.taskClaimed == null || d.taskClaimed.Length != d.taskIds.Length) d.taskClaimed = new bool[d.taskIds.Length];
            if (d.achievements == null) d.achievements = new string[0];
            d.ownedPaddle |= 1; d.ownedBall |= 1; d.ownedFx |= 1;
            if (d.version < 2)
            {
                // 7. adımdan önceki kayıtlar: sayaçlar yıldız dizisinden tohumlanır (patronlar her dünyanın 10., 20., 30. bölümü).
                int beaten = 0, boss = 0;
                for (int i = 0; i < d.stars.Length; i++)
                {
                    if (d.stars[i] <= 0) continue;
                    beaten++;
                    if (i % 10 == 9) boss++;
                }
                d.statVaults = Math.Max(d.statVaults, beaten);
                d.statBoss = Math.Max(d.statBoss, boss);
            }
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
