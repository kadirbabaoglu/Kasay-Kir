using System;
using System.Collections.Generic;
using UnityEngine;

namespace KasayiKir
{
    // Oyuncunun uzun vadeli ilerlemesi: istatistikler, günlük ödül, günlük görevler, başarımlar,
    // Günün Kasası, hazırlık gücü envanteri. Veriler SaveSystem.Data içinde.
    public static class Progress
    {
        public enum Stat { Bricks, Vaults, BigVault, Diamonds, Explosives, Hard, Capsules, TwoStars, DailyVault, Splits, Three, Boss, Peak, WorldsDone, Streak }

        public struct LevelStats
        {
            public int bricks, diamonds, explosives, hard, caps, splits, peak, ballsAtOpen, stars;
            public bool won, boss, dailyVault, worldDone;
        }

        public sealed class TaskDef
        {
            public Stat stat; public int minWorld, target, reward; public string key;
            public TaskDef(Stat s, int w, int t, int r, string k) { stat = s; minWorld = w; target = t; reward = r; key = k; }
        }

        public sealed class AchDef
        {
            public string id; public Stat stat; public int target, reward;
            public AchDef(string i, Stat s, int t, int r) { id = i; stat = s; target = t; reward = r; }
        }

        // Görev hedefleri bir-iki bölümlük oyuna denk gelir (bot ölçümü: bölüm başına ~1.000 tuğla).
        public static readonly TaskDef[] Tasks =
        {
            new TaskDef(Stat.Bricks, 1, 2000, 200, "tBricks"),
            new TaskDef(Stat.Vaults, 1, 3, 250, "tVaults"),
            new TaskDef(Stat.BigVault, 1, 1, 250, "tBigVault"),
            new TaskDef(Stat.Capsules, 1, 6, 200, "tCaps"),
            new TaskDef(Stat.TwoStars, 1, 2, 250, "tTwoStars"),
            new TaskDef(Stat.DailyVault, 1, 1, 250, "tDailyVault"),
            new TaskDef(Stat.Diamonds, 2, 40, 200, "tDiamonds"),
            new TaskDef(Stat.Hard, 2, 150, 200, "tHard"),
            new TaskDef(Stat.Explosives, 3, 25, 200, "tExplosives"),
            new TaskDef(Stat.Splits, 4, 60, 200, "tSplits"),
        };
        public const int BigVaultBalls = 300;

        public static readonly AchDef[] Achievements =
        {
            new AchDef("vault1", Stat.Vaults, 1, 100),
            new AchDef("vault25", Stat.Vaults, 25, 400),
            new AchDef("vault100", Stat.Vaults, 100, 1200),
            new AchDef("three1", Stat.Three, 1, 200),
            new AchDef("three10", Stat.Three, 10, 800),
            new AchDef("boss5", Stat.Boss, 5, 500),
            new AchDef("boss15", Stat.Boss, 15, 1500),
            new AchDef("bricks10k", Stat.Bricks, 10000, 300),
            new AchDef("bricks100k", Stat.Bricks, 100000, 1500),
            new AchDef("peak1000", Stat.Peak, 1000, 500),
            new AchDef("dia500", Stat.Diamonds, 500, 500),
            new AchDef("world1", Stat.WorldsDone, 1, 600),
            new AchDef("world3", Stat.WorldsDone, 3, 1200),
            new AchDef("world5", Stat.WorldsDone, 5, 2000),
            new AchDef("streak7", Stat.Streak, 7, 400),
        };

        static SaveData D => SaveSystem.Data;

        // Platformdan bağımsız sabit karma (string.GetHashCode her sürümde aynı olmayabilir).
        static int Hash(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s) { h ^= ch; h *= 16777619; }
                return (int)(h & 0x7FFFFFFF);
            }
        }
        public static string Today => DateTime.Now.ToString("yyyy-MM-dd");
        static string Yesterday => DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");

        // ---------- istatistik ----------
        public static int Total(Stat s)
        {
            switch (s)
            {
                case Stat.Bricks: return D.statBricks;
                case Stat.Vaults: return D.statVaults;
                case Stat.Diamonds: return D.statDiamonds;
                case Stat.Explosives: return D.statExplosives;
                case Stat.Hard: return D.statHard;
                case Stat.Capsules: return D.statCaps;
                case Stat.Splits: return D.statSplits;
                case Stat.Three: { int n = 0; foreach (var st in D.stars) if (st >= 3) n++; return n; }
                case Stat.Boss: return D.statBoss;
                case Stat.Peak: return D.statPeak;
                case Stat.WorldsDone: return D.statWorldsDone;
                case Stat.Streak: return D.dailyStreak;
                default: return 0;
            }
        }

        // Bölüm bitince (kazanma, kaybetme ya da çıkış) bir kez çağrılır. Yeni açılan başarımları döner.
        public static List<AchDef> AddLevel(LevelStats s, int maxWorld)
        {
            EnsureTasks(maxWorld);
            D.statBricks += s.bricks; D.statDiamonds += s.diamonds; D.statExplosives += s.explosives;
            D.statHard += s.hard; D.statCaps += s.caps; D.statSplits += s.splits;
            D.statPeak = Mathf.Max(D.statPeak, s.peak);
            if (s.won)
            {
                D.statVaults++;
                if (s.stars >= 3) D.statThree++;
                if (s.boss) D.statBoss++;
                if (s.worldDone) D.statWorldsDone++;
            }
            for (int k = 0; k < D.taskIds.Length; k++)
            {
                var t = Tasks[D.taskIds[k]];
                int add = 0;
                switch (t.stat)
                {
                    case Stat.Bricks: add = s.bricks; break;
                    case Stat.Vaults: add = s.won ? 1 : 0; break;
                    case Stat.BigVault: add = s.won && s.ballsAtOpen >= BigVaultBalls ? 1 : 0; break;
                    case Stat.Diamonds: add = s.diamonds; break;
                    case Stat.Explosives: add = s.explosives; break;
                    case Stat.Hard: add = s.hard; break;
                    case Stat.Capsules: add = s.caps; break;
                    case Stat.TwoStars: add = s.won && s.stars >= 2 ? 1 : 0; break;
                    case Stat.DailyVault: add = s.won && s.dailyVault ? 1 : 0; break;
                    case Stat.Splits: add = s.splits; break;
                }
                D.taskProgress[k] = Mathf.Min(t.target, D.taskProgress[k] + add);
            }
            return CheckAchievements();
        }

        // ---------- başarımlar (açılınca ödül hemen verilir) ----------
        public static bool IsUnlocked(string id) => Array.IndexOf(D.achievements, id) >= 0;

        public static List<AchDef> CheckAchievements()
        {
            var fresh = new List<AchDef>();
            foreach (var a in Achievements)
            {
                if (IsUnlocked(a.id) || Total(a.stat) < a.target) continue;
                var list = new List<string>(D.achievements) { a.id };
                D.achievements = list.ToArray();
                D.gold += a.reward;
                fresh.Add(a);
            }
            return fresh;
        }

        // ---------- günlük görevler ----------
        public static void EnsureTasks(int maxWorld)
        {
            if (D.taskDay == Today && D.taskIds.Length == 3) return;
            var pool = new List<int>();
            for (int i = 0; i < Tasks.Length; i++) if (Tasks[i].minWorld <= maxWorld) pool.Add(i);
            var rng = new System.Random(Hash("gorev" + Today));
            var pick = new List<int>();
            while (pick.Count < 3 && pool.Count > 0)
            {
                int j = rng.Next(pool.Count);
                pick.Add(pool[j]);
                pool.RemoveAt(j);
            }
            D.taskDay = Today;
            D.taskIds = pick.ToArray();
            D.taskProgress = new int[pick.Count];
            D.taskClaimed = new bool[pick.Count];
            D.taskBonus = false;
            SaveSystem.Save();
        }

        public static bool TaskDone(int k) => D.taskProgress[k] >= Tasks[D.taskIds[k]].target;

        public static int ClaimableTasks()
        {
            int n = 0;
            for (int k = 0; k < D.taskIds.Length; k++) if (TaskDone(k) && !D.taskClaimed[k]) n++;
            if (AllTasksClaimed() && !D.taskBonus) n++;
            return n;
        }

        public static bool AllTasksClaimed()
        {
            if (D.taskClaimed.Length == 0) return false;
            foreach (bool c in D.taskClaimed) if (!c) return false;
            return true;
        }

        public static int ClaimTask(int k)
        {
            if (!TaskDone(k) || D.taskClaimed[k]) return 0;
            D.taskClaimed[k] = true;
            int g = Tasks[D.taskIds[k]].reward;
            D.gold += g;
            SaveSystem.Save();
            return g;
        }

        // Üç görev de alınınca rastgele bir hazırlık gücü
        public static int ClaimTaskBonus()
        {
            if (!AllTasksClaimed() || D.taskBonus) return -1;
            D.taskBonus = true;
            int b = Hash("bonus" + Today) % 3;
            D.boosters[b] += Economy.AllTasksBoosters;
            SaveSystem.Save();
            return b;
        }

        // ---------- günlük ödül ----------
        public static bool DailyAvailable(out int day)
        {
            day = D.lastDailyDate == Yesterday ? D.dailyStreak % 7 + 1 : 1;
            return D.lastDailyDate != Today;
        }

        public static int ClaimDaily(out bool booster)
        {
            booster = false;
            if (!DailyAvailable(out int day)) return 0;
            D.dailyStreak = day;
            D.lastDailyDate = Today;
            int g = Economy.DailyReward[day - 1];
            D.gold += g;
            if (day == 7) { D.boosters[Hash("hafta" + Today) % 3]++; booster = true; }
            CheckAchievements();
            SaveSystem.Save();
            return g;
        }

        // ---------- Günün Kasası: her gün açık bölümlerden biri, 2 kat altın ----------
        public const int VaultUnlockWins = 5;
        public static bool VaultUnlocked => BeatenLevels() >= VaultUnlockWins;

        // Eski kayıtlarda sayaç yok: kazanılmış bölüm sayısı yıldız dizisinden okunur.
        public static int BeatenLevels()
        {
            int n = 0;
            foreach (var s in D.stars) if (s > 0) n++;
            return n;
        }
        public static bool VaultDoneToday => D.vaultDay == Today && D.vaultDone;

        // Mağazadaki "reklam izle: altın" hakkı (günde Economy.ShopAdPerDay kez)
        public static int ShopAdsLeft => D.shopAdDay == Today ? Mathf.Max(0, Economy.ShopAdPerDay - D.shopAdCount) : Economy.ShopAdPerDay;

        public static void UseShopAd()
        {
            if (D.shopAdDay != Today) { D.shopAdDay = Today; D.shopAdCount = 0; }
            D.shopAdCount++;
            D.gold += Economy.ShopAdGold;
            SaveSystem.Save();
        }

        public static void MarkVaultDone()
        {
            D.vaultDay = Today;
            D.vaultDone = true;
        }

        public static bool PickDailyVault(GameController gc, out int world, out int index)
        {
            var open = new List<int>();
            for (int w = 1; w <= 10; w++)
            {
                if (!gc.HasWorld(w) || !gc.IsWorldUnlocked(w)) continue;
                for (int i = 0; i < 30; i++)
                    if (gc.IsLevelOpen(w, i) && SaveSystem.Data.stars[(w - 1) * 30 + i] > 0) open.Add(w * 100 + i);
            }
            world = 1; index = 0;
            if (open.Count == 0) return false;
            int h = Hash("kasa" + Today);
            int pick = open[h % open.Count];
            world = pick / 100; index = pick % 100;
            return true;
        }
    }
}
