using System;
using Unity.Services.Analytics;
using Unity.Services.Core;
using UnityEngine;
#if ENABLE_UNITY_CONSENT
using UnityEngine.UnityConsent;
#endif

namespace KasayiKir
{
    // Unity Analytics: zorluğu gerçek oyuncu verisiyle düzeltmek için bölüm ve reklam olayları.
    // Yalnız ilk açılıştaki izin verildiyse gönderilir; Ayarlar'dan kapatılınca toplama durur.
    // Olayların ve parametrelerin Unity Cloud → Analytics → Event Manager'da tanımlı olması gerekir
    // (liste: Docs/OyunTasarimBelgesi.md → "İstatistik").
    public static class Telemetry
    {
        static bool initStarted, ready, collecting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { initStarted = ready = collecting = false; }

        public static async void Init()
        {
            if (initStarted) return;
            initStarted = true;
            try
            {
                if (UnityServices.State == ServicesInitializationState.Uninitialized)
                    await UnityServices.InitializeAsync();
                ready = true;
                Apply();
            }
            catch (Exception e)
            {
                // İnternet yoksa ya da proje bağlı değilse oyun istatistiksiz sürer.
                Debug.LogWarning("[İstatistik] Unity Services başlatılamadı: " + e.Message);
            }
        }

        // İzin değişince (ilk pencere ya da Ayarlar) çağrılır.
        public static void Apply()
        {
            if (!ready || SaveSystem.Data == null) return;
            bool want = SaveSystem.Data.adConsent;
            try
            {
#if ENABLE_UNITY_CONSENT
                // Unity 6'nın izin çerçevesi: analitik izni motor düzeyinde verilir ya da geri alınır.
                var state = EndUserConsent.GetConsentState();
                state.AnalyticsIntent = want ? ConsentStatus.Granted : ConsentStatus.Denied;
                EndUserConsent.SetConsentState(state);
                collecting = want;
#else
                if (want && !collecting) { AnalyticsService.Instance.StartDataCollection(); collecting = true; }
                else if (!want && collecting) { AnalyticsService.Instance.StopDataCollection(); collecting = false; }
#endif
            }
            catch (Exception e) { Debug.LogWarning("[İstatistik] " + e.Message); }
        }

        static void Send(CustomEvent e)
        {
            if (!collecting) return;
            try { AnalyticsService.Instance.RecordEvent(e); }
            catch (Exception ex) { Debug.LogWarning("[İstatistik] " + ex.Message); }
        }

        public static void LevelStart(int world, int level, int attempt, int boosterMask, bool gift, bool daily)
        {
            Send(new CustomEvent("levelStart")
            {
                { "worldNumber", world }, { "levelNumber", level }, { "attemptNumber", attempt },
                { "boosterMask", boosterMask }, { "giftRun", gift }, { "dailyVault", daily }
            });
        }

        // result: "win", "lose" ya da "quit"
        public static void LevelEnd(int world, int level, int attempt, string result, int stars, int ballsAtOpen,
            int seconds, int bricks, int gold, bool continued)
        {
            Send(new CustomEvent("levelEnd")
            {
                { "worldNumber", world }, { "levelNumber", level }, { "attemptNumber", attempt },
                { "levelResult", result }, { "starCount", stars }, { "ballsAtOpen", ballsAtOpen },
                { "durationSeconds", seconds }, { "bricksBroken", bricks }, { "goldEarned", gold },
                { "continuedAfterLoss", continued }
            });
        }

        // format: "rewarded" ya da "interstitial"; placement: "continue", "doubleGold", "daily", "shop", "levelEnd"
        public static void AdWatched(string format, string placement)
        {
            Send(new CustomEvent("adWatched") { { "adFormat", format }, { "adPlacement", placement } });
        }
    }
}
