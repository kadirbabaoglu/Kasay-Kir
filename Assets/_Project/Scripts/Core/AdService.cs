using System;
using Unity.Services.LevelPlay;
using UnityEngine;

namespace KasayiKir
{
    // LevelPlay reklamları: izin, başlatma, ödüllü ve geçiş reklamı, sıklık kuralları.
    // Kurallar (Docs/OyunTasarimBelgesi.md → "Ekonomi, mağaza ve reklam"):
    //  - Ödüllü reklam yalnız oyuncu isterse.
    //  - Geçiş reklamı yalnız bölüm sonunda: ilk 10 bölüm geçilene kadar hiç yok, sonra 8 bölümde bir
    //    ve en az 4 dakika arayla; ödüllü reklam izlendiyse sonraki 2 bölüm sonunda yok.
    //  - Sırası gelen reklam kayda yazılır (interOwed) ve yalnız reklam kapanınca silinir. Oyuncu sonuç ekranında
    //    uygulamayı kapatıp açsa da, internet kapalıyken geçse de reklam bir sonraki fırsatta (sonuç ekranından
    //    çıkış ya da bölüm başlatma) gösterilir. Ödüllü reklamın ödülü yalnız OnAdRewarded gelince verilir.
    public class AdService : MonoBehaviour
    {
#if UNITY_IOS
        const string AppKey = "297f6814d";
        const string RewardedId = "8yyl4rpo6e2b3thm";
        const string InterstitialId = "liykzkk1hrgdr7ts";
#else
        const string AppKey = "297f441fd";
        const string RewardedId = "pj39v17054zv5el8";
        const string InterstitialId = "jgrulo669cgrzfft";
#endif
        public const int FreeLevels = 10;            // bu kadar bölüm geçilene kadar geçiş reklamı yok
        public const int InterEveryLevels = 8;       // 8 bölüm sonunda bir (kazanma ya da kaybetme)
        public const int InterMinSeconds = 240;
        public const int QuietAfterRewarded = 3;      // ödüllüden sonraki 2 bölüm sonu sessiz, 3.'de izin var

        public static AdService I { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => I = null;

        public static AdService Create(Transform parent)
        {
            var go = new GameObject("Reklam");
            go.transform.SetParent(parent, false);
            I = go.AddComponent<AdService>();
            return I;
        }

        LevelPlayRewardedAd rewarded;
        LevelPlayInterstitialAd interstitial;
        bool initStarted, adsCreated;
        int rewardedFails, interFails;

        // Ödüllü reklam o an gösteriliyorsa: ödül ve kapanış hangi sırayla gelirse gelsin ödül bir kez verilir.
        Action pendingReward;
        string pendingPlacement;
        bool rewardEarned, rewardedClosed, rewardedShowing;
        Action pendingAfterInter;

        public bool Started => initStarted;
        public bool RewardedReady => rewarded != null && rewarded.IsAdReady();

        void OnDestroy()
        {
            LevelPlay.OnInitSuccess -= OnInitSuccess;
            LevelPlay.OnInitFailed -= OnInitFailed;
            if (rewarded != null)
            {
                rewarded.OnAdLoaded -= OnRewardedLoaded;
                rewarded.OnAdLoadFailed -= OnRewardedLoadFailed;
                rewarded.OnAdDisplayFailed -= OnRewardedDisplayFailed;
                rewarded.OnAdRewarded -= OnRewardedEarned;
                rewarded.OnAdClosed -= OnRewardedClosed;
                rewarded.DestroyAd();
            }
            if (interstitial != null)
            {
                interstitial.OnAdLoaded -= OnInterLoaded;
                interstitial.OnAdLoadFailed -= OnInterLoadFailed;
                interstitial.OnAdDisplayFailed -= OnInterDisplayFailed;
                interstitial.OnAdClosed -= OnInterClosed;
                interstitial.OnAdDisplayed -= OnInterDisplayed;
                interstitial.DestroyAd();
            }
            if (I == this) I = null;
        }

        // ---------- izin ve başlatma ----------
        // İzin penceresi daha önce cevaplandıysa reklamlar hemen başlar; cevaplanmadıysa pencereyi bekler.
        public void StartIfConsentKnown()
        {
            if (SaveSystem.Data.consentAsked) Begin();
        }

        // İzin penceresinden ya da Ayarlar'dan. Başlatmadan önce verilmesi gerekir; sonra değişirse yeni isteklere uygulanır.
        public void SetConsent(bool personalized)
        {
            var d = SaveSystem.Data;
            d.consentAsked = true;
            d.adConsent = personalized;
            SaveSystem.Save();
            if (initStarted) { LevelPlayPrivacySettings.SetGDPRConsent(personalized); Telemetry.Apply(); }
            else Begin();
        }

        void Begin()
        {
            if (initStarted) return;
            initStarted = true;
            LevelPlayPrivacySettings.SetGDPRConsent(SaveSystem.Data.adConsent);
            // Test Suite yalnız geliştirme sürümünde (Ayarlar → REKLAM TESTİ); yayın sürümünde bu satır çalışmaz.
            if (Debug.isDebugBuild && !Application.isEditor) LevelPlay.SetMetaData("is_test_suite", "enable");
            LevelPlay.OnInitSuccess += OnInitSuccess;
            LevelPlay.OnInitFailed += OnInitFailed;
            LevelPlay.Init(AppKey);
            Telemetry.Init();
            // Editörde OnInitSuccess her zaman gelmeyebilir; sahte reklamlar başlatma beklenmeden de çalışır.
            if (Application.isEditor) Invoke(nameof(CreateAds), 1.5f);
        }

        void OnInitSuccess(LevelPlayConfiguration config)
        {
            Debug.Log("[Reklam] LevelPlay SDK initialized successfully");
            CreateAds();
        }

        void OnInitFailed(LevelPlayInitError error)
        {
            // Çoğunlukla internet yok demektir; reklamsız oynanır, bir sonraki açılışta yeniden denenir.
            Debug.LogWarning($"[Reklam] LevelPlay başlatılamadı: {error.ErrorCode} {error.ErrorMessage}");
        }

        void CreateAds()
        {
            if (adsCreated) return;
            adsCreated = true;
            rewarded = new LevelPlayRewardedAd(RewardedId);
            rewarded.OnAdLoaded += OnRewardedLoaded;
            rewarded.OnAdLoadFailed += OnRewardedLoadFailed;
            rewarded.OnAdDisplayFailed += OnRewardedDisplayFailed;
            rewarded.OnAdRewarded += OnRewardedEarned;
            rewarded.OnAdClosed += OnRewardedClosed;

            interstitial = new LevelPlayInterstitialAd(InterstitialId);
            interstitial.OnAdLoaded += OnInterLoaded;
            interstitial.OnAdLoadFailed += OnInterLoadFailed;
            interstitial.OnAdDisplayFailed += OnInterDisplayFailed;
            interstitial.OnAdClosed += OnInterClosed;
            interstitial.OnAdDisplayed += OnInterDisplayed;

            LoadRewarded();
            LoadInterstitial();
        }

        public void LaunchTestSuite()
        {
            if (!Debug.isDebugBuild || Application.isEditor) return;
            LevelPlay.LaunchTestSuite();
        }

        // ---------- ödüllü reklam ----------
        void LoadRewarded() { if (rewarded != null) rewarded.LoadAd(); }

        void OnRewardedLoaded(LevelPlayAdInfo info)
        {
            rewardedFails = 0;
            Debug.Log("[Reklam] Ödüllü reklam hazır");
        }

        void OnRewardedLoadFailed(LevelPlayAdError error)
        {
            // Dolmayan istek ya da ağ hatası: 10, 20, 40 ... en çok 120 saniye sonra yeniden.
            float wait = Mathf.Min(120f, 10f * Mathf.Pow(2f, rewardedFails++));
            Debug.LogWarning($"[Reklam] Ödüllü reklam yüklenemedi ({error.ErrorCode} {error.ErrorMessage}), {wait:0} sn sonra yeniden");
            CancelInvoke(nameof(LoadRewarded));
            Invoke(nameof(LoadRewarded), wait);
        }

        // Ödül yalnız reklam sonuna kadar izlenirse verilir. Hazır değilse false döner (oyun mesaj gösterir).
        public bool ShowRewarded(string placement, Action onReward)
        {
            if (rewardedShowing || !RewardedReady) return false;
            pendingReward = onReward;
            pendingPlacement = placement;
            rewardEarned = rewardedClosed = false;
            rewardedShowing = true;
            AudioListener.pause = true;
            rewarded.ShowAd();
            return true;
        }

        void OnRewardedEarned(LevelPlayAdInfo info, LevelPlayReward reward)
        {
            rewardEarned = true;
            if (rewardedClosed) GrantReward();
        }

        void OnRewardedClosed(LevelPlayAdInfo info)
        {
            rewardedClosed = true;
            AudioListener.pause = false;
            // Bazı ağlarda ödül olayı kapanıştan biraz sonra gelir: bir saniye beklenir.
            if (rewardEarned) GrantReward();
            else Invoke(nameof(GiveUpReward), 1.5f);
            LoadRewarded();
        }

        void GrantReward()
        {
            CancelInvoke(nameof(GiveUpReward));
            var cb = pendingReward;
            pendingReward = null;
            rewardedShowing = false;
            SaveSystem.Data.levelEndsSinceRewarded = 0;
            SaveSystem.Save();
            Telemetry.AdWatched("rewarded", pendingPlacement);
            cb?.Invoke();
        }

        void GiveUpReward()
        {
            pendingReward = null;
            rewardedShowing = false;
        }

        void OnRewardedDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            Debug.LogWarning($"[Reklam] Ödüllü reklam açılamadı: {error.ErrorCode} {error.ErrorMessage}");
            AudioListener.pause = false;
            pendingReward = null;
            rewardedShowing = false;
            LoadRewarded();
        }

        // ---------- geçiş reklamı ----------
        void LoadInterstitial() { if (interstitial != null) interstitial.LoadAd(); }

        void OnInterLoaded(LevelPlayAdInfo info)
        {
            interFails = 0;
            Debug.Log("[Reklam] Geçiş reklamı hazır");
        }

        void OnInterLoadFailed(LevelPlayAdError error)
        {
            float wait = Mathf.Min(120f, 10f * Mathf.Pow(2f, interFails++));
            CancelInvoke(nameof(LoadInterstitial));
            Invoke(nameof(LoadInterstitial), wait);
        }

        // Her bölüm bitişinde (kazanma ya da kaybetme) bir kez.
        // Sıra geçiş reklamına geldiyse bu hemen kayda yazılır ("borç"): oyuncu sonuç ekranında oyunu kapatıp açsa,
        // reklam açıkken uygulamayı öldürse ya da internetini kesse de borç kalır ve bir sonraki fırsatta
        // (sonuç ekranından çıkış ya da yeni bölümün BAŞLA'sı) reklam gösterilir. Borç yalnız reklam kapanınca silinir.
        public static void OnLevelEnd()
        {
            var d = SaveSystem.Data;
            if (d == null) return;
            d.levelEndsSinceInter++;
            d.levelEndsSinceRewarded++;
            if (!d.interOwed && Progress.BeatenLevels() >= FreeLevels
                && d.levelEndsSinceInter >= InterEveryLevels
                && d.levelEndsSinceRewarded >= QuietAfterRewarded
                && Now - d.lastInterUnix >= InterMinSeconds)
            {
                d.interOwed = true;
                Debug.Log("[Reklam] Geçiş reklamı sırası geldi (kaydedildi)");
            }
            Debug.Log($"[Reklam] Bölüm sonu: {d.levelEndsSinceInter}/{InterEveryLevels}, borç {(d.interOwed ? "var" : "yok")}, son reklamdan {Now - d.lastInterUnix} sn");
            SaveSystem.Save();
        }

        static long Now => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public bool InterstitialAllowed() => SaveSystem.Data != null && SaveSystem.Data.interOwed;

        // Sonuç penceresinden çıkarken ve bölüm başlarken: borçlu bir reklam varsa ve hazırsa önce reklam, sonra devam.
        // Reklam hazır değilse (internet yok vb.) oyun bekletilmez; borç bir sonraki fırsata kalır.
        public void AfterLevelEnd(Action next) => ShowOwedThen(next);

        public void ShowOwedThen(Action next)
        {
            if (pendingAfterInter != null) return;   // reklam açılırken ikinci dokunuş
            // Son geçiş reklamından 4 dakika geçmeden ikincisi asla gösterilmez (bir hata borcu silemese bile).
            bool recent = SaveSystem.Data != null && Now - SaveSystem.Data.lastInterUnix < InterMinSeconds;
            if (interstitial == null || !InterstitialAllowed() || recent || !interstitial.IsAdReady())
            {
                next?.Invoke();
                return;
            }
            pendingAfterInter = next;
            AudioListener.pause = true;
            interstitial.ShowAd();
        }

        // Reklam ekranda göründüğü an borç ödenmiş sayılır. Bazı ağlar kapanış bildirimini geç ya da hiç
        // göndermeyebiliyor; borç yalnız kapanışta silinseydi her bölüm sonunda yeniden reklam çıkardı.
        void OnInterDisplayed(LevelPlayAdInfo info)
        {
            MarkInterPaid();
            Debug.Log("[Reklam] Geçiş reklamı gösterildi, sayaç sıfırlandı");
        }

        void MarkInterPaid()
        {
            var d = SaveSystem.Data;
            if (d == null || !d.interOwed) return;
            d.levelEndsSinceInter = 0;
            d.lastInterUnix = Now;
            d.interOwed = false;
            SaveSystem.Save();
            Telemetry.AdWatched("interstitial", "levelEnd");
        }

        void OnInterClosed(LevelPlayAdInfo info)
        {
            MarkInterPaid();
            Debug.Log("[Reklam] Geçiş reklamı kapandı");
            FinishInter();
        }

        void OnInterDisplayFailed(LevelPlayAdInfo info, LevelPlayAdError error)
        {
            Debug.LogWarning($"[Reklam] Geçiş reklamı açılamadı: {error.ErrorCode} {error.ErrorMessage}");
            FinishInter();
        }

        void FinishInter()
        {
            AudioListener.pause = false;
            var next = pendingAfterInter;
            pendingAfterInter = null;
            LoadInterstitial();
            next?.Invoke();
        }
    }
}
