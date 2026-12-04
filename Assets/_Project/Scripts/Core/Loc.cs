using System.Collections.Generic;
using UnityEngine;

namespace KasayiKir
{
    // Metin tablosu. Dil telefonun diline göre seçilir (desteklenmiyorsa İngilizce), Ayarlar'dan değişir.
    // Türkçe ve İngilizce burada, diğer diller LocExtra.cs'te.
    public static partial class Loc
    {
        public enum Lang { Tr, En, Es, Pt, Fr, De, It, Ru, Uk, Pl, Nl, Id, Vi, Ja, Ko, ZhHans, ZhHant }

        public static readonly string[] Codes = { "tr", "en", "es", "pt", "fr", "de", "it", "ru", "uk", "pl", "nl", "id", "vi", "ja", "ko", "zhs", "zht" };
        public static readonly string[] Names = { "Türkçe", "English", "Español", "Português", "Français", "Deutsch", "Italiano", "Русский", "Українська", "Polski", "Nederlands", "Bahasa Indonesia", "Tiếng Việt", "日本語", "한국어", "简体中文", "繁體中文" };

        public static Lang Current { get; private set; } = Lang.Tr;

        static readonly Dictionary<string, string[]> T_ = new Dictionary<string, string[]>
        {
            { "logo1", new[] { "BALL", "BALL" } },
            { "logo2", new[] { "HEIST", "HEIST" } },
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
            { "worldStars", new[] { "Bu dünyanın yıldızları", "Stars in this world" } },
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
            { "bd5", new[] { "Bölüme 5 top fazla başla", "Start with 5 extra balls" } },
            { "bdShield", new[] { "İlk {0} saniye kalkan", "Shield for the first {0} s" } },
            { "bdWide", new[] { "İlk {0} saniye geniş raket", "Wide paddle for the first {0} s" } },
            { "start", new[] { "BAŞLA", "START" } },
            { "hint", new[] { "Basılı tut, nişan al, bırak", "Hold, aim, release" } },
            { "hintGift", new[] { "Hediye: +3 top ve geniş raket!", "Gift: +3 balls and a wide paddle!" } },
            { "balls", new[] { "TOP", "BALLS" } },
            { "lost", new[] { "KAYIP", "LOST" } },
            { "bricksLeft", new[] { "KALAN TUĞLA", "BRICKS LEFT" } },
            { "goldLeft", new[] { "{0} altın tuğla kaldı", "{0} gold bricks left" } },
            { "goldPlus", new[] { "+{0} altın", "+{0} gold" } },
            { "stress", new[] { "HIZ TESTİ\n+1000 top", "SPEED TEST\n+1000 balls" } },
            { "devWin", new[] { "TEST\nKAZAN", "TEST\nWIN" } },
            { "devLose", new[] { "TEST\nKAYBET", "TEST\nLOSE" } },
            { "adDouble", new[] { "Reklam izle: 2 kat altın", "Watch an ad: 2x gold" } },
            { "adContinue", new[] { "Reklam izle: +{0} topla devam", "Watch an ad: go on with +{0} balls" } },
            { "adDaily", new[] { "Reklam izle: 2 kat al", "Watch an ad: claim 2x" } },
            { "adShop", new[] { "Reklam izle: +{0} altın  ({1}/{2})", "Watch an ad: +{0} gold  ({1}/{2})" } },
            { "adShopDone", new[] { "Bugünkü reklam altınları bitti, yarın yenilenir", "No more ad gold today, back tomorrow" } },
            { "adNotReady", new[] { "Reklam henüz hazır değil, birazdan tekrar dene", "The ad isn't ready yet, try again shortly" } },
            { "adTest", new[] { "REKLAM TESTİ", "AD TEST SUITE" } },
            { "personalAds", new[] { "Kişisel reklamlar", "Personalized ads" } },
            { "consentTitle", new[] { "Reklamlar ve gizlilik", "Ads and privacy" } },
            { "consentBody", new[] {
                "Ball Heist ücretsiz; masrafını reklamlar karşılıyor. Ödüllü reklamları yalnız sen istediğinde izlersin, birkaç bölümde bir de bölüm sonunda kısa bir reklam çıkar.\n\nReklam ortaklarımız, ilgini çekebilecek reklamlar göstermek için cihazının reklam kimliğini ve benzeri bilgileri kullanabilir. Biz de oyunu iyileştirmek için anonim oyun istatistikleri toplarız (hangi bölümde zorlanıldığı gibi). Buna izin veriyor musun?\n\nİzin vermezsen de reklamlar gelir ama sana göre seçilmez, istatistik de gönderilmez. Kararını Ayarlar'dan her zaman değiştirebilirsin.",
                "Ball Heist is free; ads pay for it. You watch rewarded ads only when you choose to, and a short ad appears at the end of a level every few levels.\n\nOur ad partners may use your device's advertising ID and similar data to show ads that interest you, and we collect anonymous gameplay statistics to improve the game (such as which levels are hard). Do you allow this?\n\nIf you don't, you will still see ads, just not tailored to you, and no statistics are sent. You can change this any time in Settings." } },
            { "consentYes", new[] { "İzin ver", "Allow" } },
            { "consentNo", new[] { "İzin verme", "Don't allow" } },
            { "privacyText", new[] {
                "<b>Ball Heist gizlilik politikası</b>\n\nBall Heist'i Kadir geliştirdi. Bu metin, oyunun hangi bilgileri kullandığını anlatır.\n\n<b>Oyunun kendisi</b>\nHesap açılmaz, ad, e-posta ya da konum istenmez. İlerlemen (bölümler, yıldızlar, altın, ayarlar) yalnız telefonunda bir kayıt dosyasında tutulur ve bize gönderilmez. Oyunu silince bu dosya da silinir.\n\n<b>Reklamlar</b>\nOyun ücretsizdir ve reklamlarla desteklenir. Reklamları Unity LevelPlay ve ona bağlı reklam ağları (ironSource Ads, Unity Ads) gösterir. Bu şirketler reklam göstermek, aynı reklamı çok sık göstermemek, sahtekârlığı önlemek ve reklamın görüntülendiğini ölçmek için cihazının reklam kimliği, IP adresi, cihaz modeli, işletim sistemi ve dil gibi bilgileri işleyebilir. İzin verdiysen bu bilgiler sana göre reklam seçmek için de kullanılabilir. Unity'nin oyuncular için gizlilik politikası: unity.com/legal/game-player-and-app-user-privacy-policy\n\n<b>Oyun istatistikleri</b>\nOyunu iyileştirmek için Unity Analytics ile anonim oyun istatistikleri toplanabilir (hangi bölümde zorlanıldığı, bölümlerin kaç denemede geçildiği, oturum süresi, oyun sürümü). Bu veriler kimliğini belirlemek için kullanılmaz ve yalnız izin verdiysen gönderilir.\n\n<b>Seçimlerin</b>\nKişisel reklam ve istatistik iznini Ayarlar'dan açıp kapatabilirsin. Android'de reklam kimliğini telefonunun Ayarlar → Google → Reklamlar bölümünden sıfırlayabilir ya da silebilirsin.\n\n<b>Çocuklar</b>\nOyun her yaşa uygundur ama 13 yaş altındaki çocuklara yönelik değildir ve onlardan bilerek bilgi toplanmaz.\n\n<b>İletişim</b>\nSoruların için: kadirbabaoglu@outlook.com Bu politika değişirse yeni hâli oyunda ve mağaza sayfasında yayımlanır.",
                "<b>Ball Heist privacy policy</b>\n\nBall Heist is developed by Kadir. This text explains what information the game uses.\n\n<b>The game itself</b>\nThere is no account and the game does not ask for your name, e-mail or location. Your progress (levels, stars, gold, settings) is kept only in a save file on your phone and is not sent to us. Deleting the game deletes this file.\n\n<b>Ads</b>\nThe game is free and supported by ads, served by Unity LevelPlay and connected ad networks (ironSource Ads, Unity Ads). To show ads, limit how often the same ad appears, prevent fraud and measure ad views, these companies may process your device's advertising ID, IP address, device model, operating system and language. If you allowed it, this data may also be used to choose ads for you. Unity's privacy policy for players: unity.com/legal/game-player-and-app-user-privacy-policy\n\n<b>Game statistics</b>\nTo improve the game, anonymous gameplay statistics may be collected with Unity Analytics (which levels are hard, how many attempts a level takes, session length, game version). This data is not used to identify you and is sent only if you gave consent.\n\n<b>Your choices</b>\nYou can turn personalized ads and statistics on or off in Settings. On Android you can reset or delete your advertising ID in your phone's Settings → Google → Ads.\n\n<b>Children</b>\nThe game is suitable for all ages but is not directed at children under 13, and we do not knowingly collect information from them.\n\n<b>Contact</b>\nQuestions: kadirbabaoglu@outlook.com If this policy changes, the new version is published in the game and on the store page." } },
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
            { "nb11", new[] { "Hareketli sıra: satırında kayar, önü kapanınca geri döner", "Moving bricks: slide along their row and turn back when blocked" } },
            { "nb12", new[] { "Tampon: kırılmaz, topu başka yöne fırlatır", "Bumper: unbreakable, flings the ball in a new direction" } },
            { "shopSub", new[] { "Güç ve görünüm", "Powers, looks" } },
            { "tabPowers", new[] { "Güçler", "Powers" } },
            { "tabBoosters", new[] { "Hazırlık", "Boosters" } },
            { "tabLooks", new[] { "Görünüm", "Looks" } },
            { "powersLocked", new[] { "Güç yükseltmeleri {0}. dünyada açılır", "Power upgrades unlock in world {0}" } },
            { "powersInfo", new[] { "Her seviye gücün süresini 1 saniye uzatır", "Each level adds 1 second to the power" } },
            { "seconds", new[] { "{0} sn", "{0} s" } },
            { "maxed", new[] { "TAM", "MAX" } },
            { "upgCap", new[] { "{0}. dünyada\naçılır", "Unlocks in\nworld {0}" } },
            { "boostersInfo", new[] { "Bölüm öncesi penceresinde kullanılır.\nSendekiler önce harcanır.", "Used in the pre-level window.\nOwned ones are used first." } },
            { "youHave", new[] { "Sende: {0}", "You have: {0}" } },
            { "owned", new[] { "Sende {0}", "Owned {0}" } },
            { "lookPaddle", new[] { "Raket", "Paddle" } },
            { "lookBall", new[] { "Top ve iz", "Ball and trail" } },
            { "lookFx", new[] { "Kırılma efekti", "Break effect" } },
            { "selected", new[] { "Seçili", "Selected" } },
            { "choose", new[] { "Seç", "Select" } },
            { "tasksTitle", new[] { "Günlük görevler", "Daily tasks" } },
            { "claimed", new[] { "Alındı", "Claimed" } },
            { "claim", new[] { "AL", "CLAIM" } },
            { "tasksBonus", new[] { "Üçünü de bitir: +1 hazırlık gücü", "Finish all three: +1 booster" } },
            { "boosterGift", new[] { "Hediye: {0}", "Gift: {0}" } },
            { "rewardsReady", new[] { "{0} ödül hazır", "{0} rewards ready" } },
            { "tasksDone", new[] { "{0} / {1} bitti", "{0} / {1} done" } },
            { "tBricks", new[] { "{0} tuğla kır", "Break {0} bricks" } },
            { "tVaults", new[] { "{0} kasa aç", "Open {0} vaults" } },
            { "tBigVault", new[] { "Bir kasayı en az 300 topla aç", "Open a vault with 300+ balls" } },
            { "tCaps", new[] { "{0} kapsül yakala", "Catch {0} capsules" } },
            { "tTwoStars", new[] { "{0} bölümü en az 2 yıldızla bitir", "Finish {0} levels with 2+ stars" } },
            { "tDailyVault", new[] { "Günün Kasası'nı aç", "Open the Daily Vault" } },
            { "tDiamonds", new[] { "{0} elmas kır", "Break {0} diamonds" } },
            { "tHard", new[] { "{0} sert tuğla kır", "Break {0} hard bricks" } },
            { "tExplosives", new[] { "{0} patlayan tuğla kır", "Break {0} explosive bricks" } },
            { "tSplits", new[] { "Çoğaltan tuğlalardan {0} top geçir", "Split {0} balls with multipliers" } },
            { "achievements", new[] { "Başarımlar", "Achievements" } },
            { "achUnlocked", new[] { "Başarım: {0}  +{1} altın", "Achievement: {0}  +{1} gold" } },
            { "a_vault1", new[] { "İlk kasa", "First vault" } },
            { "a_vault25", new[] { "25 kasa açıldı", "25 vaults opened" } },
            { "a_vault100", new[] { "100 kasa açıldı", "100 vaults opened" } },
            { "a_three1", new[] { "İlk 3 yıldız", "First 3 stars" } },
            { "a_three10", new[] { "10 bölüm 3 yıldızla", "10 levels with 3 stars" } },
            { "a_boss5", new[] { "5 patron kasası", "5 boss vaults" } },
            { "a_boss15", new[] { "15 patron kasası", "15 boss vaults" } },
            { "a_bricks10k", new[] { "10.000 tuğla", "10,000 bricks" } },
            { "a_bricks100k", new[] { "100.000 tuğla", "100,000 bricks" } },
            { "a_peak1000", new[] { "Aynı anda 1.000 top", "1,000 balls at once" } },
            { "a_dia500", new[] { "500 elmas", "500 diamonds" } },
            { "a_world1", new[] { "İlk dünya bitti", "First world done" } },
            { "a_world3", new[] { "Üç dünya bitti", "Three worlds done" } },
            { "a_world5", new[] { "Beş dünya bitti", "Five worlds done" } },
            { "a_streak7", new[] { "7 gün üst üste", "7 days in a row" } },
            { "dailySub", new[] { "Her gün gel, ödül büyüsün. Bir gün kaçarsa seri başa döner.", "Come back daily, rewards grow. Miss a day and it resets." } },
            { "dayN", new[] { "{0}. gün", "Day {0}" } },
            { "plusBooster", new[] { "+1 güç", "+1 booster" } },
            { "dailyTomorrow", new[] { "Bugünkü ödül alındı. Yarın tekrar gel!", "Today's reward claimed. Come back tomorrow!" } },
            { "dailyReady", new[] { "Ödül hazır!", "Reward ready!" } },
            { "dailyTomorrowShort", new[] { "Yarın yenisi", "New one tomorrow" } },
            { "vaultSub", new[] { "{0} kat altın", "{0}x gold" } },
            { "vaultLocked", new[] { "{0} bölüm geçince açılır", "Unlocks after {0} levels" } },
            { "vaultDone", new[] { "Bugün açıldı, yarın yenisi", "Done today, new one tomorrow" } },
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
            int i = System.Array.IndexOf(Codes, saved);
            Current = i >= 0 ? (Lang)i : FromSystem(Application.systemLanguage);
        }

        static Lang FromSystem(SystemLanguage s)
        {
            switch (s)
            {
                case SystemLanguage.Turkish: return Lang.Tr;
                case SystemLanguage.Spanish: return Lang.Es;
                case SystemLanguage.Portuguese: return Lang.Pt;
                case SystemLanguage.French: return Lang.Fr;
                case SystemLanguage.German: return Lang.De;
                case SystemLanguage.Italian: return Lang.It;
                case SystemLanguage.Russian:
                case SystemLanguage.Belarusian: return Lang.Ru;
                case SystemLanguage.Ukrainian: return Lang.Uk;
                case SystemLanguage.Polish: return Lang.Pl;
                case SystemLanguage.Dutch: return Lang.Nl;
                case SystemLanguage.Indonesian: return Lang.Id;
                case SystemLanguage.Vietnamese: return Lang.Vi;
                case SystemLanguage.Japanese: return Lang.Ja;
                case SystemLanguage.Korean: return Lang.Ko;
                case SystemLanguage.Chinese:
                case SystemLanguage.ChineseSimplified: return Lang.ZhHans;
                case SystemLanguage.ChineseTraditional: return Lang.ZhHant;
                default: return Lang.En;
            }
        }

        public static void Set(Lang lang) => Current = lang;
        public static string Code => Codes[(int)Current];
        public static string Name(Lang lang) => Names[(int)lang];
        // Binlik ayırıcı: 1.000 (tr, es, de...), 1,000 (en, ja, ko, zh), 1 000 (fr, ru, uk, pl).
        public static char ThousandsSep
        {
            get
            {
                switch (Current)
                {
                    case Lang.En: case Lang.Ja: case Lang.Ko: case Lang.ZhHans: case Lang.ZhHant: return ',';
                    case Lang.Fr: case Lang.Ru: case Lang.Uk: case Lang.Pl: return '\u00A0';
                    default: return '.';
                }
            }
        }
        // Türkçe ve İngilizce dışındaki dillerde metinler kutusuna sığmazsa küçülür.
        public static bool Extended => Current > Lang.En;

        public static string T(string key)
        {
            if (Current > Lang.En)
            {
                var x = Extra(Current, key);
                if (x != null) return x;
            }
            if (T_.TryGetValue(key, out var v)) return v[Current == Lang.Tr ? 0 : 1];
            return key;
        }

        public static string F(string key, params object[] args) => string.Format(T(key), args);
    }
}
