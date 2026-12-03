using System.Collections.Generic;
using UnityEngine;

namespace KasayiKir
{
    // Türkçe / İngilizce metin tablosu. Dil telefonun diline göre seçilir, Ayarlar'dan değişir.
    public static class Loc
    {
        public enum Lang { Tr, En }

        public static Lang Current { get; private set; } = Lang.Tr;

        static readonly Dictionary<string, string[]> T_ = new Dictionary<string, string[]>
        {
            { "logo1", new[] { "KASAYI", "BREAK THE" } },
            { "logo2", new[] { "KIR", "VAULT" } },
            { "play", new[] { "OYNA", "PLAY" } },
            { "levelN", new[] { "Bölüm {0}", "Level {0}" } },
            { "worlds", new[] { "Dünyalar", "Worlds" } },
            { "worldsSub", new[] { "{0} / 10 açık", "{0} / 10 open" } },
            { "shop", new[] { "Mağaza", "Shop" } },
            { "tasks", new[] { "Görevler", "Tasks" } },
            { "daily", new[] { "Günlük ödül", "Daily reward" } },
            { "dailyVault", new[] { "Günün Kasası", "Daily Vault" } },
            { "soon", new[] { "Yakında", "Coming soon" } },
            { "settings", new[] { "Ayarlar", "Settings" } },
            { "worldN", new[] { "DÜNYA {0}", "WORLD {0}" } },
            { "w1", new[] { "Banka kasası", "Bank vault" } },
            { "w2", new[] { "Korsan sandığı", "Pirate chest" } },
            { "w3", new[] { "Firavun mezarı", "Pharaoh's tomb" } },
            { "w4", new[] { "Ejderha ini", "Dragon's lair" } },
            { "w5", new[] { "Ninja dojosu", "Ninja dojo" } },
            { "w6", new[] { "Buz kalesi", "Ice castle" } },
            { "w7", new[] { "Şeker fabrikası", "Candy factory" } },
            { "w8", new[] { "Langirt salonu", "Pinball hall" } },
            { "w9", new[] { "Robot laboratuvarı", "Robot lab" } },
            { "w10", new[] { "Altın şehir", "City of gold" } },
            { "nextWorldStars", new[] { "{0}. dünya için", "To unlock world {0}" } },
            { "worldLocked", new[] { "{0} yıldızla açılır", "Unlocks with {0} stars" } },
            { "worldSoon", new[] { "Bu dünya yakında geliyor", "This world is coming soon" } },
            { "boss", new[] { "PATRON", "BOSS" } },
            { "goals", new[] { "Yıldız hedefleri", "Star goals" } },
            { "goal1", new[] { "Kasayı aç", "Open the vault" } },
            { "goal2", new[] { "En az {0} topla aç", "Open it with {0}+ balls" } },
            { "goal3", new[] { "Bütün tuğlaları kır", "Break every brick" } },
            { "boosters", new[] { "Hazırlık gücü", "Boosters" } },
            { "b5", new[] { "+5 top", "+5 balls" } },
            { "bShield", new[] { "Kalkan", "Shield" } },
            { "bWide", new[] { "Geniş raket", "Wide paddle" } },
            { "start", new[] { "BAŞLA", "START" } },
            { "hint", new[] { "Basılı tut, nişan al, bırak", "Hold, aim, release" } },
            { "hintGift", new[] { "Hediye: +3 top ve geniş raket!", "Gift: +3 balls and a wide paddle!" } },
            { "balls", new[] { "TOP", "BALLS" } },
            { "lost", new[] { "KAYIP", "LOST" } },
            { "bricksLeft", new[] { "KALAN TUĞLA", "BRICKS LEFT" } },
            { "goldLeft", new[] { "{0} altın tuğla kaldı", "{0} gold bricks left" } },
            { "goldPlus", new[] { "+{0} altın", "+{0} gold" } },
            { "stress", new[] { "HIZ TESTİ\n+1000 top", "SPEED TEST\n+1000 balls" } },
            { "paused", new[] { "Duraklatıldı", "Paused" } },
            { "resume", new[] { "Devam", "Resume" } },
            { "restart", new[] { "Yeniden başla", "Restart" } },
            { "mainMenu", new[] { "Ana menü", "Main menu" } },
            { "sure", new[] { "Emin misin?", "Are you sure?" } },
            { "vaultOpen", new[] { "KASA AÇILDI!", "VAULT OPEN!" } },
            { "starsOf", new[] { "{0} / 3 yıldız", "{0} / 3 stars" } },
            { "s1done", new[] { "Kasa açıldı", "Vault opened" } },
            { "s2line", new[] { "{0} / {1} top", "{0} / {1} balls" } },
            { "s3done", new[] { "Bütün tuğlalar kırıldı", "Every brick broken" } },
            { "s3left", new[] { "{0} tuğla kaldı", "{0} bricks left" } },
            { "ballsToGold", new[] { "{0} top altına döndü · yıldız başına 10 altın", "{0} balls turned to gold · 10 gold per star" } },
            { "nextLevel", new[] { "Sonraki bölüm", "Next level" } },
            { "map", new[] { "Harita", "Map" } },
            { "outOfBalls", new[] { "Toplar bitti", "Out of balls" } },
            { "vaultPct", new[] { "Kasa %{0} açıldı", "Vault {0}% open" } },
            { "giftNext", new[] { "Sonraki denemede hediye: +3 top ve geniş raket", "Next try gift: +3 balls and a wide paddle" } },
            { "tryAgain", new[] { "Tekrar dene", "Try again" } },
            { "music", new[] { "Müzik", "Music" } },
            { "sfx", new[] { "Efekt sesleri", "Sound effects" } },
            { "haptics", new[] { "Titreşim", "Vibration" } },
            { "language", new[] { "Dil", "Language" } },
            { "devStats", new[] { "Hız göstergesi", "Speed meter" } },
            { "on", new[] { "AÇIK", "ON" } },
            { "off", new[] { "KAPALI", "OFF" } },
            { "privacy", new[] { "Gizlilik politikası", "Privacy policy" } },
            { "credits", new[] { "Emek verenler", "Credits" } },
            { "creditsText", new[] { "Oyun: Kadir\nKod, bölümler, görseller ve sesler: Kadir ve Claude\nYazı tipi: Poppins (SIL Open Font License 1.1)", "Game: Kadir\nCode, levels, art and sound: Kadir and Claude\nFont: Poppins (SIL Open Font License 1.1)" } },
            { "version", new[] { "Sürüm {0}", "Version {0}" } },
            { "close", new[] { "Kapat", "Close" } },
            { "notEnoughGold", new[] { "Yeterli altın yok", "Not enough gold" } },
            { "yourGold", new[] { "Altının: {0}", "Your gold: {0}" } },
            { "needStars", new[] { "Sonraki dünya için {0} yıldız gerekli", "{0} stars needed for the next world" } },
            { "newTag", new[] { "YENİ", "NEW" } },
            { "nb4", new[] { "Sert tuğla: üstündeki sayı kadar vurulunca kırılır", "Hard brick: takes as many hits as its number" } },
            { "nb5", new[] { "Patlayan tuğla: çevresindeki tuğlaları da kırar", "Explosive brick: also breaks the bricks around it" } },
            { "nb6", new[] { "Çoğaltan: içinden geçen top ikiye bölünür", "Multiplier: balls passing through split in two" } },
            { "nb7", new[] { "Anahtar: kırınca kilitli kapılar açılır", "Key: break it to open the locked doors" } },
            { "nb9", new[] { "Elmas: kırınca 5 altın", "Diamond: 5 gold when broken" } },
            { "nb10", new[] { "Buz: ilk vuruşta çatlar, ikincide kırılır", "Ice: cracks on the first hit, breaks on the second" } },
            { "testUnlock", new[] { "Test: tüm bölümler", "Test: all levels" } },
            { "doorsOpen", new[] { "Kapılar açıldı!", "Doors open!" } },
            { "pWide", new[] { "Geniş raket", "Wide paddle" } },
            { "pFire", new[] { "Ateş topu", "Fireball" } },
            { "pSlow", new[] { "Yavaş zaman", "Slow time" } },
            { "pShield", new[] { "Kalkan", "Shield" } },
            { "worldDone", new[] { "Dünya bitti! Yeni dünyalar yakında.", "World complete! New worlds coming soon." } },
        };

        public static void Init(string saved)
        {
            if (saved == "tr") Current = Lang.Tr;
            else if (saved == "en") Current = Lang.En;
            else Current = Application.systemLanguage == SystemLanguage.Turkish ? Lang.Tr : Lang.En;
        }

        public static void Set(Lang lang) => Current = lang;
        public static string Code => Current == Lang.Tr ? "tr" : "en";

        public static string T(string key)
        {
            if (T_.TryGetValue(key, out var v)) return v[(int)Current];
            return key;
        }

        public static string F(string key, params object[] args) => string.Format(T(key), args);
    }
}
