using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using static KasayiKir.UiKit;

namespace KasayiKir
{
    public struct WinInfo
    {
        public int stars, ballsAtOpen, target, bricksLeft, converted, gold;
        public bool s2, s3, daily;
    }

    // Bütün ekranlar: ana menü, dünya haritası, bölüm öncesi, oyun içi, duraklatma,
    // kazanma, kaybetme ve ayarlar. Kodla kurulur (uGUI); dil değişince baştan kurulur.
    public sealed partial class GameUi
    {
        enum Modal { None, PreLevel, Pause, Win, Lose, Settings, Shop, Tasks, Achievements, Daily, Consent, Privacy, Language }
        enum View { Menu, Map, Hud }

        readonly GameController gc;
        GameObject canvasGo;
        RectTransform safe;
        GameObject menuScreen, mapScreen, hudScreen, modalGo;
        Modal modal = Modal.None;
        View screen = View.Menu;
        int mapWorld = 1;

        UnityEngine.UI.Text menuCoins, mapCoins, menuPlaySub;
        UnityEngine.UI.Text topT, lostT, leftT, goldT, perfT, hintT, levelT, powersT;
        RectTransform goldFill, goldIcon;
        GameObject devButtons, devGroup;
        readonly List<RectTransform> hudButtons = new List<RectTransform>();
        string goldOverride, hintText, levelLabel = "", powersText = "";
        float acc;
        int frames;

        GameObject toastGo;
        UnityEngine.UI.Text toastT;
        float toastUntil;

        // Hangi modal açıksa yeniden kurulurken geri açmak için
        WinInfo lastWin;
        int lastLosePct;
        bool lastLoseGift;
        int preLevelIndex;
        bool preLevelDaily;

        public bool Blocking => modal != Modal.None || screen != View.Hud;
        public bool InGame => screen == View.Hud;

        public GameUi(GameController gc)
        {
            this.gc = gc;
            UiKit.Init();
            if (EventSystem.current == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }
            Build();
            ShowMenu();
        }

        // CanvasScaler'ın (1080x2400, 0.5) hesabının aynısı: tuval birimi başına piksel.
        static float CanvasScale()
        {
            float lw = Mathf.Log(UnityEngine.Screen.width / 1080f, 2f);
            float lh = Mathf.Log(UnityEngine.Screen.height / 2400f, 2f);
            return Mathf.Pow(2f, Mathf.Lerp(lw, lh, 0.5f));
        }

        static float SafeH => UnityEngine.Screen.safeArea.height / CanvasScale();
        static float SafeW => UnityEngine.Screen.safeArea.width / CanvasScale();

        // Oyun içi üst bilginin ekran yüksekliğine oranı (çentik dahil). Kamera bunu boş bırakır.
        public static float HudFraction()
        {
            float topInset = UnityEngine.Screen.height - UnityEngine.Screen.safeArea.yMax;
            return (topInset + 285f * CanvasScale()) / UnityEngine.Screen.height;
        }

        // ---------- kurulum ----------
        void Build()
        {
            canvasGo = new GameObject("Arayuz", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2400);
            scaler.matchWidthOrHeight = 0.5f;

            safe = UiKit.Rect(canvasGo.transform, "Guvenli");
            var sa = UnityEngine.Screen.safeArea;
            safe.anchorMin = new Vector2(sa.xMin / UnityEngine.Screen.width, sa.yMin / UnityEngine.Screen.height);
            safe.anchorMax = new Vector2(sa.xMax / UnityEngine.Screen.width, sa.yMax / UnityEngine.Screen.height);
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;

            hudButtons.Clear();
            BuildHud();
            BuildMenu();
            mapScreen = null;

            toastGo = Img(safe, "Bildirim", new Color32(22, 29, 62, 235), Round, 0.5f).gameObject;
            Place((RectTransform)toastGo.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 420), new Vector2(760, 110));
            toastT = Txt(toastGo.transform, "Yazi", "", 38, White);
            Fill(toastT.rectTransform);
            toastGo.SetActive(false);
        }

        public void Rebuild()
        {
            var s = screen;
            var m = modal;
            Object.Destroy(canvasGo);
            modal = Modal.None;
            modalGo = null;
            Build();
            if (s == View.Map) ShowMap(mapWorld);
            else if (s == View.Hud) ShowHud();
            else ShowMenu();
            if (m == Modal.Settings) OpenSettings();
            else if (m == Modal.Pause) OpenPause();
            else if (m == Modal.Win) ShowWin(lastWin);
            else if (m == Modal.Lose) ShowLose(lastLosePct, lastLoseGift);
            else if (m == Modal.PreLevel) ShowPreLevel(preLevelIndex, preLevelDaily);
            else if (m == Modal.Shop) OpenShop();
            else if (m == Modal.Tasks) OpenTasks();
            else if (m == Modal.Achievements) OpenAchievements();
            else if (m == Modal.Daily) OpenDaily();
        }

        RectTransform NewScreen(string name, bool background)
        {
            var rt = Fill(UiKit.Rect(safe, name));
            if (background)
            {
                var bg = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
                bg.color = Navy;
                bg.raycastTarget = true;
            }
            return rt;
        }

        // ---------- ana menü ----------
        void BuildMenu()
        {
            var m = NewScreen("AnaMenu", true);
            menuScreen = m.gameObject;

            var settings = Btn(m, "AyarlarDugmesi", Loc.T("settings"), 36, Card, White, OpenSettings, 0.5f);
            Place((RectTransform)settings.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40, -40), new Vector2(260, 100));
            menuCoins = CoinPill(m, new Vector2(-40, -40));

            // İçerik ortada; kısa ekranlarda (tablet) sığacak kadar küçülür.
            var c = UiKit.Rect(m, "Icerik");
            Place(c, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(1080, 1760));
            float fit = Mathf.Min(1f, (SafeH - 280f) / 1760f);
            c.localScale = new Vector3(fit, fit, 1f);

            var l1 = Txt(c, "Logo1", Loc.T("logo1"), 120, White);
            Top(l1.rectTransform, 0, 80, 1000, 160);
            var l2 = Txt(c, "Logo2", Loc.T("logo2"), 250, Gold);
            Top(l2.rectTransform, 0, 220, 1040, 320);
            Shadow(l2, new Color32(165, 106, 0, 255), new Vector2(0, -14));

            // Küçük kasa süsü: altın daire ve çelik halka
            var ring = Img(c, "KasaSusu", new Color32(80, 91, 124, 255), Circle);
            Top(ring.rectTransform, 0, 570, 230, 230);
            var core = Img(ring.transform, "Altin", Gold, Coin);
            Fill(core.rectTransform).offsetMin = new Vector2(30, 30);
            core.rectTransform.offsetMax = new Vector2(-30, -30);

            var play = Btn(c, "Oyna", null, 0, Gold, Ink, () => ShowPreLevel(gc.NextLevelIndex), 0.6f);
            Top((RectTransform)play.transform, 0, 860, 860, 230);
            var pt = Txt(play.transform, "Yazi", Loc.T("play"), 100, Ink);
            Place(pt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 22), new Vector2(800, 120));
            menuPlaySub = Txt(play.transform, "Alt", "", 38, new Color32(92, 67, 0, 255));
            Place(menuPlaySub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -62), new Vector2(800, 60));

            int openWorlds = 1;
            while (openWorlds < 10 && SaveSystem.TotalStars(openWorlds) >= 45) openWorlds++;
            Tile(c, "Dunyalar", Loc.T("worlds"), Loc.F("worldsSub", openWorlds), Cyan, -220, 1150, () => { gc.ContinueTarget(out int w, out _); ShowMap(w); });
            Tile(c, "Magaza", Loc.T("shop"), Loc.T("shopSub"), Gold, 220, 1150, () => OpenShop(gc.MaxWorldReached >= Economy.UpgradesFromWorld ? 0 : 1));
            var tasks = Tile(c, "Gorevler", Loc.T("tasks"), TasksSub(), Green, -220, 1360, OpenTasks);
            Badge(tasks.transform, Progress.ClaimableTasks());
            bool dailyReady = Progress.DailyAvailable(out _);
            var daily = Tile(c, "Gunluk", Loc.T("daily"), dailyReady ? Loc.T("dailyReady") : Loc.T("dailyTomorrowShort"), Coral, 220, 1360, OpenDaily);
            Badge(daily.transform, dailyReady ? 1 : 0);
            string vsub = !Progress.VaultUnlocked ? Loc.F("vaultLocked", Progress.VaultUnlockWins)
                        : Progress.VaultDoneToday ? Loc.T("vaultDone") : Loc.F("vaultSub", Economy.DailyVaultMultiplier);
            var dv = Btn(c, "GununKasasi", null, 0, new Color32(76, 195, 255, 40), White, OpenDailyVault, 0.5f);
            Top((RectTransform)dv.transform, 0, 1570, 860, 150);
            var dvt = Txt(dv.transform, "Yazi", Loc.T("dailyVault") + "\n<size=30><color=#AEB8E0>" + vsub + "</color></size>", 46, White);
            Fill(dvt.rectTransform);
            if (Progress.VaultUnlocked && !Progress.VaultDoneToday) Badge(dv.transform, 1);
        }

        UnityEngine.UI.Button Tile(Transform parent, string name, string title, string sub, Color accent, float x, float y, System.Action onClick)
        {
            var b = Btn(parent, name, null, 0, Card, White, onClick, 0.5f);
            Top((RectTransform)b.transform, x, y, 420, 180);
            var dot = Img(b.transform, "Renk", accent, Circle);
            Place(dot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(28, 0), new Vector2(64, 64));
            var t = Txt(b.transform, "Baslik", title + "\n<size=27><color=#AEB8E0>" + sub + "</color></size>", 40, White, TextAnchor.MiddleLeft);
            Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(106, 0), new Vector2(300, 160));
            return b;
        }

        // ---------- dünya haritası ----------
        public void ShowMap(int world)
        {
            CloseModal();
            mapWorld = Mathf.Clamp(world, 1, 10);
            if (mapScreen != null) Object.Destroy(mapScreen);
            var m = NewScreen("Harita", true);
            mapScreen = m.gameObject;

            var back = Btn(m, "Geri", "<", 60, Card, White, ShowMenu, 0.5f);
            Place((RectTransform)back.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40, -40), new Vector2(120, 120));
            var wn = Txt(m, "DunyaNo", Loc.F("worldN", mapWorld), 32, Muted, TextAnchor.UpperLeft);
            Place(wn.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(190, -44), new Vector2(500, 50));
            var name = Txt(m, "DunyaAdi", Loc.T("w" + mapWorld), 58, White, TextAnchor.UpperLeft);
            Place(name.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(190, -84), new Vector2(600, 80));
            mapCoins = CoinPill(m, new Vector2(-40, -40));

            int stars = SaveSystem.TotalStars(mapWorld);
            var card = Img(m, "YildizKarti", Card, Round, 0.5f);
            Top(card.rectTransform, 0, 200, 1000, 140);
            var st = Img(card.transform, "Yildiz", Gold, Star);
            Place(st.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30, 0), new Vector2(70, 70));
            // Son dünyada açılacak bir sonraki dünya yok: kartta bu dünyanın tüm yıldızları (30 x 3) gösterilir.
            bool lastWorld = !gc.HasWorld(mapWorld + 1);
            int starGoal = lastWorld ? 90 : 45;
            var ct = Txt(card.transform, "Yazi", lastWorld ? Loc.T("worldStars") : Loc.F("nextWorldStars", mapWorld + 1), 34, White, TextAnchor.UpperLeft);
            Place(ct.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(120, -22), new Vector2(560, 50));
            var cv = Txt(card.transform, "Sayi", stars + " / " + starGoal, 34, GoldText, TextAnchor.UpperRight);
            Place(cv.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30, -22), new Vector2(240, 50));
            var barBg = Img(card.transform, "Cubuk", Dim, Round, 2f);
            Place(barBg.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(120, 26), new Vector2(850, 26));
            var fill = Img(barBg.transform, "Dolu", Gold, Round, 2f);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(stars / (float)starGoal), 1f);
            fill.rectTransform.offsetMin = Vector2.zero;
            fill.rectTransform.offsetMax = Vector2.zero;

            bool hasData = gc.HasWorld(mapWorld);
            bool unlocked = gc.IsWorldUnlocked(mapWorld);
            if (hasData && unlocked)
            {
                gc.SelectWorld(mapWorld);
                BuildNodes(m);
            }
            else
            {
                var msg = Txt(m, "Kilit", unlocked ? Loc.T("worldSoon") : Loc.F("worldLocked", 45), 48, Muted);
                Top(msg.rectTransform, 0, 1100, 900, 200);
            }

            var prev = Btn(m, "OncekiDunya", "<", 60, Card, White, () => ShowMap(mapWorld - 1), 0.5f);
            Place((RectTransform)prev.transform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(40, 40), new Vector2(130, 120));
            prev.interactable = mapWorld > 1;
            var next = Btn(m, "SonrakiDunya", ">", 60, Card, White, () => ShowMap(mapWorld + 1), 0.5f);
            Place((RectTransform)next.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40, 40), new Vector2(130, 120));
            next.interactable = mapWorld < 10;
            for (int i = 1; i <= 10; i++)
            {
                var dot = Img(m, "Nokta" + i, i == mapWorld ? (Color)Gold : (Color)new Color32(58, 68, 112, 255), Circle);
                float d = i == mapWorld ? 30f : 22f;
                Place(dot.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2((i - 5.5f) * 48f, 100), new Vector2(d, d));
            }

            menuScreen.SetActive(false);
            hudScreen.SetActive(false);
            screen = View.Map;
            RefreshCoins();
            gc.OnScreenChanged(false);
        }

        void BuildNodes(RectTransform m)
        {
            int n = Mathf.Min(30, gc.LevelCount);
            int baseIdx = (mapWorld - 1) * 30;
            var centers = new Vector2[n];
            // Bölümler alttan yukarı yılan gibi dizilir; aralık ekran boyuna göre ayarlanır.
            float yTop = 400f, yBot = SafeH - 200f;
            float step = Mathf.Min(300f, (yBot - yTop) / 6f);
            float k01 = step / 300f;
            float[] wave = { 0f, -30f, -42f, -30f, 0f };
            for (int i = 0; i < n; i++)
            {
                int row = i / 5, k = i % 5, col = row % 2 == 0 ? k : 4 - k;
                centers[i] = new Vector2(-400 + col * 200, yBot - (row + 0.5f) * step + wave[col] * k01);
            }
            float nodeSize = Mathf.Min(150f, step * 0.58f);
            for (int i = 0; i + 1 < n; i++)
            {
                Vector2 a = centers[i], b = centers[i + 1];
                bool done = SaveSystem.Data.stars[baseIdx + i] > 0;
                var seg = Img(m, "Yol" + i, done ? new Color32(255, 200, 61, 170) : new Color32(255, 255, 255, 40), Solid);
                var rt = seg.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2((a.x + b.x) * 0.5f, -(a.y + b.y) * 0.5f);
                rt.sizeDelta = new Vector2(Vector2.Distance(a, b), 20f);
                rt.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
            }
            for (int i = 0; i < n; i++)
            {
                int idx = baseIdx + i;
                bool boss = gc.IsBoss(i);
                int s = SaveSystem.Data.stars[idx];
                bool open = gc.IsLevelOpen(mapWorld, i);
                bool current = open && s == 0;
                float size = boss ? nodeSize * 1.2f : nodeSize;
                Color bg = !open ? (Color)new Color32(28, 36, 72, 255) : current ? (Color)White : (Color)Gold;
                var img = Img(m, "Bolum" + (i + 1), bg, Circle);
                Top(img.rectTransform, centers[i].x, centers[i].y - size * 0.5f, size, size);
                if (open)
                {
                    img.raycastTarget = true;
                    int captured = i;
                    img.gameObject.AddComponent<UnityEngine.UI.Button>().onClick.AddListener(() => ShowPreLevel(captured));
                }
                var label = Txt(img.transform, "No", (i + 1).ToString(), Mathf.RoundToInt(size * 0.37f), open ? (Color)Ink : (Color)new Color32(120, 130, 170, 255));
                Fill(label.rectTransform);
                if (boss)
                {
                    // Patron yazısı dairenin içinde, numaranın altında (alttaki etiketlerle çakışmasın).
                    label.rectTransform.offsetMin = new Vector2(0f, size * 0.2f);
                    var bt = Txt(img.transform, "Patron", Loc.T("boss"), Mathf.RoundToInt(size * 0.13f), open ? (Color)Ink : (Color)GoldText);
                    Place(bt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, size * 0.16f), new Vector2(size, size * 0.2f));
                }
                if (current)
                {
                    var o = img.gameObject.AddComponent<UnityEngine.UI.Outline>();
                    o.effectColor = Cyan;
                    o.effectDistance = new Vector2(8, -8);
                    var chip = Img(img.transform, "Oyna", Cyan, Round, 0.5f);
                    Place(chip.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0, 14), new Vector2(170, 62));
                    var ctx = Txt(chip.transform, "Yazi", Loc.T("play"), 30, Navy);
                    Fill(ctx.rectTransform);
                }
                if (s > 0)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        var si = Img(img.transform, "Y" + k, k < s ? (Color)Gold : (Color)new Color32(255, 255, 255, 50), Star);
                        Place(si.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2((k - 1) * 46, -4), new Vector2(46, 46));
                    }
                }
            }
        }

        // ---------- ekran geçişleri ----------
        public void ShowMenu()
        {
            CloseModal();
            if (mapScreen != null) mapScreen.SetActive(false);
            hudScreen.SetActive(false);
            if (menuScreen != null) Object.Destroy(menuScreen);
            BuildMenu();
            menuScreen.transform.SetSiblingIndex(hudScreen.transform.GetSiblingIndex() + 1);
            menuScreen.SetActive(true);
            menuPlaySub.text = Loc.F("levelN", gc.ContinueLabel());
            screen = View.Menu;
            RefreshCoins();
            gc.OnScreenChanged(false);
            if (!SaveSystem.Data.consentAsked) { OpenConsent(); return; }
            if (!dailyShownThisRun && Progress.DailyAvailable(out _))
            {
                dailyShownThisRun = true;
                OpenDaily();
            }
        }

        void RefreshDevGroup()
        {
            if (devGroup == null) return;
            var d = SaveSystem.Data;
            bool stats = GameController.DevBuild && d.devStats, tests = GameController.DevBuild && Application.isEditor;
            devGroup.SetActive(stats || tests);
            perfT.gameObject.SetActive(stats);
            devButtons.SetActive(tests);
        }

        public void ShowHud()
        {
            CloseModal();
            menuScreen.SetActive(false);
            if (mapScreen != null) mapScreen.SetActive(false);
            hudScreen.SetActive(true);
            RefreshDevGroup();
            screen = View.Hud;
            gc.OnScreenChanged(true);
        }

        void RefreshCoins()
        {
            string g = Num(SaveSystem.Data.gold);
            if (menuCoins != null) menuCoins.text = g;
            if (mapCoins != null) mapCoins.text = g;
        }

        // ---------- modallar ----------
        RectTransform OpenModal(Modal kind, float w, float h)
        {
            CloseModal();
            modal = kind;
            var dim = Img(safe, "Modal", new Color(0f, 0f, 0.02f, 0.72f));
            Fill(dim.rectTransform);
            dim.raycastTarget = true;
            modalGo = dim.gameObject;
            var panel = Img(dim.transform, "Panel", PanelBg, Round, 0.4f);
            panel.raycastTarget = true;
            Place(panel.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(w, h));
            float fit = Mathf.Min(1f, (SafeH - 60f) / h, (SafeW - 40f) / w);
            panel.rectTransform.localScale = new Vector3(fit, fit, 1f);
            return panel.rectTransform;
        }

        public void CloseModal()
        {
            if (modalGo != null) Object.Destroy(modalGo);
            modalGo = null;
            modal = Modal.None;
        }

        public void ShowPreLevel(int index) => ShowPreLevel(index, false);

        public void ShowPreLevel(int index, bool daily)
        {
            preLevelIndex = index;
            preLevelDaily = daily;
            int global = (gc.WorldNumber - 1) * 30 + index;
            int best = SaveSystem.Data.stars[global];
            var p = OpenModal(Modal.PreLevel, 960, 1420);

            var close = Btn(p, "Kapat", "X", 48, Card, White, ClosePreLevel, 0.5f);
            Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30, -30), new Vector2(110, 110));
            var title = Txt(p, "Baslik", daily ? Loc.T("dailyVault") : Loc.F("levelN", gc.LevelLabel(index)), 76, daily ? (Color)Cyan : (Color)White);
            Top(title.rectTransform, 0, 60, 800, 100);
            if (daily)
            {
                var ds = Txt(p, "Gunluk", Loc.F("levelN", gc.LevelLabel(index)) + "  ·  " + Loc.F("vaultSub", Economy.DailyVaultMultiplier), 34, GoldText);
                Top(ds.rectTransform, 0, 160, 800, 50);
            }
            else if (gc.IsBoss(index))
            {
                var bt = Txt(p, "Patron", Loc.T("boss"), 36, Gold);
                Top(bt.rectTransform, 0, 160, 400, 50);
            }
            var gh = Txt(p, "Hedefler", Loc.T("goals"), 36, Muted);
            Top(gh.rectTransform, 0, 240, 800, 50);
            string[] goals = { Loc.T("goal1"), Loc.F("goal2", gc.TwoStarTarget(index)), Loc.T("goal3") };
            for (int k = 0; k < 3; k++)
            {
                var si = Img(p, "Y" + k, k < best ? (Color)Gold : (Color)new Color32(255, 255, 255, 60), Star);
                Place(si.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(110, -310 - k * 90), new Vector2(70, 70));
                var gt = Txt(p, "H" + k, goals[k], 42, White, TextAnchor.MiddleLeft);
                Place(gt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(210, -310 - k * 90), new Vector2(700, 70));
            }

            var bh = Txt(p, "Gucler", Loc.T("boosters"), 36, Muted);
            Top(bh.rectTransform, 0, 610, 800, 50);
            bool[] sel = new bool[3];
            int[] cost = Economy.BoosterPrice;
            int[] inv = SaveSystem.Data.boosters;
            string[] names = { Loc.T("b5"), Loc.T("bShield") + "\n<size=28>" + Loc.F("seconds", (int)Economy.BoosterShieldSeconds) + "</size>",
                Loc.T("bWide") + "\n<size=28>" + Loc.F("seconds", (int)Economy.BoosterWideSeconds) + "</size>" };
            var cards = new UnityEngine.UI.Image[3];
            var labels = new UnityEngine.UI.Text[3];
            for (int k = 0; k < 3; k++)
            {
                int kk = k;
                var b = Btn(p, "Guc" + k, null, 0, Card, White, null, 0.5f);
                Top((RectTransform)b.transform, -290 + k * 290, 680, 260, 280);
                cards[k] = b.GetComponent<UnityEngine.UI.Image>();
                labels[k] = Txt(b.transform, "Ad", names[k], 40, White);
                Place(labels[k].rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(250, 110));
                if (inv[k] > 0)
                {
                    // envanterde varsa bedava: "x2" gibi adet yazılır
                    var cnt = Txt(b.transform, "Adet", Loc.F("owned", inv[k]), 40, Green);
                    Place(cnt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 40), new Vector2(240, 56));
                }
                else
                {
                    var coin = Img(b.transform, "Altin", Gold, Coin);
                    Place(coin.rectTransform, new Vector2(0.5f, 0f), new Vector2(1f, 0f), new Vector2(-14, 40), new Vector2(56, 56));
                    var ctx = Txt(b.transform, "Fiyat", cost[k].ToString(), 42, GoldText, TextAnchor.MiddleLeft);
                    Place(ctx.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(0, 40), new Vector2(120, 56));
                }
                b.onClick.AddListener(() =>
                {
                    int spent = 0;
                    for (int j = 0; j < 3; j++) if (sel[j] && inv[j] == 0) spent += cost[j];
                    if (!sel[kk] && inv[kk] == 0 && SaveSystem.Data.gold - spent < cost[kk]) { Toast(Loc.T("notEnoughGold")); return; }
                    sel[kk] = !sel[kk];
                    cards[kk].color = sel[kk] ? Gold : Card;
                    labels[kk].color = sel[kk] ? (Color)Ink : (Color)White;
                });
            }

            var start = Btn(p, "Basla", Loc.T("start"), 84, Gold, Ink, () =>
            {
                int spent = 0;
                for (int j = 0; j < 3; j++) if (sel[j] && inv[j] == 0) spent += cost[j];
                if (spent > SaveSystem.Data.gold) { Toast(Loc.T("notEnoughGold")); return; }
                SaveSystem.Data.gold -= spent;
                for (int j = 0; j < 3; j++) if (sel[j] && inv[j] > 0) inv[j]--;
                SaveSystem.Save();
                System.Action go = () => { ShowHud(); gc.PlayLevel(index, sel[0], sel[1], sel[2], daily); };
                if (AdService.I != null) AdService.I.ShowOwedThen(go); else go();
            }, 0.6f);
            Top((RectTransform)start.transform, 0, 1110, 780, 190);
            var gold = Txt(p, "Altinim", Loc.F("yourGold", Num(SaveSystem.Data.gold)), 32, GoldText);
            Top(gold.rectTransform, 0, 1320, 800, 50);
        }

        void ClosePreLevel()
        {
            if (screen == View.Hud) { gc.QuitLevel(); ShowMap(gc.WorldNumber); }
            else CloseModal();
        }

        public void OpenPause()
        {
            var p = OpenModal(Modal.Pause, 860, 1060);
            var t = Txt(p, "Baslik", Loc.T("paused"), 80, White);
            Top(t.rectTransform, 0, 60, 760, 110);
            var r = Btn(p, "Devam", Loc.T("resume"), 60, Gold, Ink, () => { CloseModal(); gc.Resume(); }, 0.6f);
            Top((RectTransform)r.transform, 0, 230, 700, 160);
            ConfirmButton(p, "Yeniden", Loc.T("restart"), 420, () => { CloseModal(); gc.Restart(); });
            var s = Btn(p, "Ayarlar", Loc.T("settings"), 50, Card, White, OpenSettings, 0.5f);
            Top((RectTransform)s.transform, 0, 610, 700, 140);
            ConfirmButton(p, "AnaMenu", Loc.T("mainMenu"), 800, () => { gc.QuitLevel(); ShowMenu(); });
        }

        void ConfirmButton(RectTransform p, string name, string label, float y, System.Action action)
        {
            bool armed = false;
            UnityEngine.UI.Button b = null;
            b = Btn(p, name, label, 50, Card, White, () =>
            {
                if (!armed) { armed = true; Label(b).text = Loc.T("sure"); b.GetComponent<UnityEngine.UI.Image>().color = Coral; return; }
                action();
            }, 0.5f);
            Top((RectTransform)b.transform, 0, y, 700, 140);
        }

        public void ShowWin(WinInfo w)
        {
            lastWin = w;
            var ads = AdService.I;
            bool adOffer = ads != null && ads.Started && gc.CanDoubleWin;
            var p = OpenModal(Modal.Win, 960, adOffer ? 1560 : 1440);
            var t = Txt(p, "Baslik", Loc.T("vaultOpen"), 96, Gold);
            Top(t.rectTransform, 0, 60, 900, 130);
            Shadow(t, new Color32(165, 106, 0, 255), new Vector2(0, -8));
            for (int k = 0; k < 3; k++)
            {
                float size = k == 1 ? 210 : 170;
                var si = Img(p, "Y" + k, k < w.stars ? (Color)Gold : (Color)new Color32(255, 255, 255, 45), Star);
                Top(si.rectTransform, (k - 1) * 230, k == 1 ? 210 : 245, size, size);
            }
            var g = Txt(p, "Altin", Loc.F("goldPlus", Num(w.gold)), 84, GoldText);
            Top(g.rectTransform, 0, 470, 900, 110);
            const string ok = "<color=#7CE39B>", no = "<color=#AEB8E0>", end = "</color>";
            var lines = ok + Loc.T("s1done") + end + "\n" +
                        (w.s2 ? ok : no) + Loc.F("s2line", Num(w.ballsAtOpen), Num(w.target)) + end + "\n" +
                        (w.s3 ? ok + Loc.T("s3done") : no + Loc.F("s3left", Num(w.bricksLeft))) + end + "\n\n" +
                        "<size=30>" + Loc.F("ballsToGold", Num(w.converted)) + "</size>" +
                        (w.daily ? "\n<size=32><color=#4CC3FF>" + Loc.F("vaultSub", Economy.DailyVaultMultiplier) + "</color></size>" : "");
            var d = Txt(p, "Detay", lines, 38, Muted);
            Top(d.rectTransform, 0, 610, 900, 330);
            float y = 1010;
            if (adOffer)
            {
                var ad = Btn(p, "Reklam", Loc.T("adDouble"), 46, Cyan, Ink, () =>
                {
                    if (!ads.ShowRewarded("doubleGold", () =>
                    {
                        int add = gc.DoubleWinGold();
                        if (add <= 0) return;
                        lastWin.gold += add;
                        if (modal == Modal.Win) ShowWin(lastWin);
                        Toast(Loc.F("goldPlus", Num(add)));
                    })) Toast(Loc.T("adNotReady"));
                }, 0.6f);
                Top((RectTransform)ad.transform, 0, 990, 780, 150);
                y = 1170;
            }
            var next = Btn(p, "Sonraki", Loc.T("nextLevel"), 64, Gold, Ink, () => LeaveResult(() => { CloseModal(); gc.NextLevel(); }), 0.6f);
            Top((RectTransform)next.transform, 0, y, 780, 180);
            var map = Btn(p, "Harita", Loc.T("map"), 48, Card, White, () => LeaveResult(() => { gc.QuitLevel(); ShowMap(gc.WorldNumber); }), 0.5f);
            Top((RectTransform)map.transform, 0, y + 210, 780, 130);
            RefreshCoins();
        }

        public void ShowLose(int pct, bool giftNext)
        {
            lastLosePct = pct;
            lastLoseGift = giftNext;
            var p = OpenModal(Modal.Lose, 960, 1080);
            var t = Txt(p, "Baslik", Loc.T("outOfBalls"), 96, White);
            Top(t.rectTransform, 0, 70, 900, 130);
            var v = Txt(p, "Yuzde", Loc.F("vaultPct", pct), 64, GoldText);
            Top(v.rectTransform, 0, 250, 900, 90);
            if (giftNext)
            {
                var g = Txt(p, "Hediye", Loc.T("giftNext"), 34, GoldText);
                Top(g.rectTransform, 0, 370, 880, 60);
            }
            float y = 560;
            var ads = AdService.I;
            if (ads != null && ads.Started && gc.CanContinue)
            {
                // Tasarım: en üstte ve en büyük düğme reklamla devam.
                var ad = Btn(p, "Reklam", Loc.F("adContinue", Economy.ContinueBalls), 46, Cyan, Ink, () =>
                {
                    if (!ads.ShowRewarded("continue", () =>
                    {
                        if (!gc.CanContinue) return;
                        CloseModal();
                        gc.ContinueWithBalls(Economy.ContinueBalls);
                    })) Toast(Loc.T("adNotReady"));
                }, 0.6f);
                Top((RectTransform)ad.transform, 0, 460, 820, 180);
                y = 680;
            }
            var again = Btn(p, "Tekrar", Loc.T("tryAgain"), y > 560 ? 56 : 64, Gold, Ink, () => LeaveResult(() => { CloseModal(); gc.Restart(); }), 0.6f);
            Top((RectTransform)again.transform, 0, y, 780, y > 560 ? 160 : 180);
            var menu = Btn(p, "Harita", Loc.T("map"), 48, Card, White, () => LeaveResult(() => { gc.QuitLevel(); ShowMap(gc.WorldNumber); }), 0.5f);
            Top((RectTransform)menu.transform, 0, y + (y > 560 ? 200 : 220), 780, 130);
        }

        public void OpenSettings()
        {
            float extra = GameController.DevBuild ? 420f : 0f;
            var p = OpenModal(Modal.Settings, 960, 1640 + extra);
            var t = Txt(p, "Baslik", Loc.T("settings"), 80, White);
            Top(t.rectTransform, 0, 50, 800, 110);
            var d = SaveSystem.Data;
            ToggleRow(p, Loc.T("music"), 200, () => d.music, v => { d.music = v; gc.ApplySettings(); });
            ToggleRow(p, Loc.T("sfx"), 340, () => d.sfx, v => { d.sfx = v; gc.ApplySettings(); });
            ToggleRow(p, Loc.T("haptics"), 480, () => d.haptics, v => d.haptics = v);
            ToggleRow(p, Loc.T("personalAds"), 620, () => d.adConsent, v => AdService.I?.SetConsent(v));

            var lt = Txt(p, "Dil", Loc.T("language"), 46, White, TextAnchor.MiddleLeft);
            Place(lt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60, -760), new Vector2(300, 120));
            var lb = Btn(p, "DilSec", Loc.Name(Loc.Current), 40, Card, White, OpenLanguage, 0.5f);
            Place((RectTransform)lb.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-60, -760), new Vector2(520, 110));
            if (GameController.DevBuild)
            {
                ToggleRow(p, Loc.T("devStats"), 900, () => d.devStats, v => { d.devStats = v; RefreshDevGroup(); });
                ToggleRow(p, Loc.T("testUnlock"), 1040, () => d.testUnlockAll, v => d.testUnlockAll = v);
                var ts = Btn(p, "ReklamTesti", Loc.T("adTest"), 36, Card, White, () => AdService.I?.LaunchTestSuite(), 0.5f);
                Top((RectTransform)ts.transform, 0, 1180, 840, 110);
            }

            var pr = Btn(p, "Gizlilik", Loc.T("privacy"), 42, Card, White, OpenPrivacy, 0.5f);
            Top((RectTransform)pr.transform, 0, 930 + extra, 840, 120);
            UnityEngine.UI.Text creditsT = null;
            var cr = Btn(p, "Emek", Loc.T("credits"), 42, Card, White, () => creditsT.gameObject.SetActive(!creditsT.gameObject.activeSelf), 0.5f);
            Top((RectTransform)cr.transform, 0, 1070 + extra, 840, 120);
            creditsT = Txt(p, "EmekYazi", Loc.T("creditsText"), 30, Muted);
            Top(creditsT.rectTransform, 0, 1200 + extra, 880, 150);
            creditsT.gameObject.SetActive(false);
            var ver = Txt(p, "Surum", Loc.F("version", Application.version), 30, Muted);
            Top(ver.rectTransform, 0, 1360 + extra, 800, 50);
            var close = Btn(p, "Kapat", Loc.T("close"), 54, Gold, Ink, () =>
            {
                SaveSystem.Save();
                if (screen == View.Hud && gc.IsPaused) OpenPause(); else CloseModal();
            }, 0.6f);
            Top((RectTransform)close.transform, 0, 1440 + extra, 700, 150);
        }

        void ToggleRow(RectTransform p, string label, float y, System.Func<bool> get, System.Action<bool> set)
        {
            var lt = Txt(p, "Etiket", label, 46, White, TextAnchor.MiddleLeft);
            Place(lt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60, -y), new Vector2(560, 120));
            UnityEngine.UI.Button b = null;
            b = Btn(p, "Anahtar", get() ? Loc.T("on") : Loc.T("off"), 40, get() ? Gold : Card, get() ? Ink : White, () =>
            {
                bool v = !get();
                set(v);
                SaveSystem.Save();
                Label(b).text = v ? Loc.T("on") : Loc.T("off");
                Label(b).color = v ? (Color)Ink : (Color)White;
                b.GetComponent<UnityEngine.UI.Image>().color = v ? Gold : Card;
            }, 0.5f);
            Place((RectTransform)b.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-60, -y), new Vector2(260, 110));
        }

        // Dil seçimi: iki sütunlu liste, her dil kendi adıyla yazılır.
        void OpenLanguage()
        {
            int n = Loc.Names.Length, rows = (n + 1) / 2;
            float h = 230 + rows * 125 + 40;
            var p = OpenModal(Modal.Language, 960, h);
            var t = Txt(p, "Baslik", Loc.T("language"), 72, White);
            Top(t.rectTransform, 0, 50, 760, 100);
            var close = Btn(p, "Kapat", "X", 48, Card, White, OpenSettings, 0.5f);
            Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30, -30), new Vector2(110, 110));
            for (int k = 0; k < n; k++)
            {
                var lang = (Loc.Lang)k;
                bool on = Loc.Current == lang;
                var b = Btn(p, "Dil" + k, Loc.Name(lang), 38, on ? Gold : Card, on ? Ink : White, () =>
                {
                    if (Loc.Current != lang)
                    {
                        Loc.Set(lang);
                        SaveSystem.Data.language = Loc.Code;
                        SaveSystem.Save();
                        Rebuild();
                    }
                    OpenSettings();
                }, 0.5f);
                float x = k % 2 == 0 ? 50 : 490;
                Place((RectTransform)b.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -(200 + (k / 2) * 125)), new Vector2(420, 105));
            }
        }

        // ---------- oyun içi ----------
        void BuildHud()
        {
            var h = NewScreen("OyunIci", false);
            hudScreen = h.gameObject;
            // Üst bar: koyu yarı saydam panel (üst kenarı ekran dışında), üç sayaç kartı, yuvarlak duraklat,
            // altta bölüm etiketi ve kasa ilerleme çubuğu (altın simgesi, içinde yazı).
            var panel = Img(h, "UstBar", new Color32(6, 10, 28, 215), Round, 0.6f);
            Place(panel.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, 80), new Vector2(1080, 352));

            topT = StatChip(h, Loc.T("balls"), 24, 300, Cyan, StatIcon.Ball);
            lostT = StatChip(h, Loc.T("lost"), 336, 250, Coral, StatIcon.Lost);
            leftT = StatChip(h, Loc.T("bricksLeft"), 598, 300, new Color32(255, 223, 94, 255), StatIcon.Brick);

            var pause = Btn(h, "Duraklat", null, 52, new Color32(255, 255, 255, 26), White, () => { gc.Pause(); OpenPause(); }, 0.5f);
            Place((RectTransform)pause.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24, -22), new Vector2(120, 120));
            for (int k = 0; k < 2; k++)
            {
                var bar1 = Img(pause.transform, "Cizgi", White, Round, 4f);
                Place(bar1.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(k == 0 ? -13 : 13, 0), new Vector2(14, 44));
            }
            hudButtons.Add((RectTransform)pause.transform);

            var chip = Img(h, "BolumEtiketi", new Color32(255, 200, 61, 40), Round, 1f);
            Place(chip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24, -166), new Vector2(236, 76));
            levelT = Txt(chip.transform, "Yazi", "", 32, GoldText);
            Fill(levelT.rectTransform);
            levelT.rectTransform.offsetMin = new Vector2(10, 0);
            levelT.rectTransform.offsetMax = new Vector2(-10, 0);
            FitText(levelT, 32, 20);

            var bar = Img(h, "KasaCubugu", new Color32(0, 0, 0, 110), Round, 0.8f);
            Place(bar.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(276, -166), new Vector2(780, 76));
            var fillArea = UiKit.Rect(bar.transform, "DoluAlan");
            Fill(fillArea);
            fillArea.offsetMin = new Vector2(7, 7);
            fillArea.offsetMax = new Vector2(-7, -7);
            var fill = Img(fillArea, "Dolu", new Color32(255, 176, 0, 255), Round, 1.1f);
            goldFill = fill.rectTransform;
            goldFill.anchorMin = Vector2.zero;
            goldFill.anchorMax = new Vector2(0f, 1f);
            goldFill.offsetMin = Vector2.zero;
            goldFill.offsetMax = Vector2.zero;
            var shine = Img(fill.transform, "Parlak", new Color32(255, 255, 255, 60), Round, 2f);
            shine.rectTransform.anchorMin = new Vector2(0f, 0.55f);
            shine.rectTransform.anchorMax = new Vector2(1f, 0.92f);
            shine.rectTransform.offsetMin = new Vector2(8, 0);
            shine.rectTransform.offsetMax = new Vector2(-8, 0);
            var coin = Img(bar.transform, "Altin", Gold, Coin);
            Place(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(40, 0), new Vector2(54, 54));
            goldIcon = coin.rectTransform;
            goldT = Txt(bar.transform, "AltinYazi", "", 32, White, TextAnchor.MiddleCenter);
            Place(goldT.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(72, 0), new Vector2(690, 70));
            FitText(goldT, 32, 20);
            var sh = goldT.gameObject.AddComponent<UnityEngine.UI.Outline>();
            sh.effectColor = new Color(0.05f, 0.04f, 0.1f, 0.85f);
            sh.effectDistance = new Vector2(2f, -2f);

            devGroup = UiKit.Rect(h, "Gelistirici").gameObject;
            Fill((RectTransform)devGroup.transform);
            perfT = Txt(devGroup.transform, "Hiz", "", 28, Muted, TextAnchor.MiddleLeft);
            Place(perfT.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30, -275), new Vector2(700, 44));
            // Test düğmeleri (hız testi, kazan, kaybet) yalnız editörde; telefondaki test sürümünde görünmez.
            devButtons = UiKit.Rect(devGroup.transform, "TestDugmeleri").gameObject;
            Fill((RectTransform)devButtons.transform);
            var stress = Btn(devButtons.transform, "HizTesti", Loc.T("stress"), 24, Gold, Ink, gc.StressTest, 0.5f);
            Place((RectTransform)stress.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24, -275), new Vector2(210, 90));
            hudButtons.Add((RectTransform)stress.transform);
            var win = Btn(devButtons.transform, "Kazan", Loc.T("devWin"), 24, Green, Ink, gc.DebugWin, 0.5f);
            Place((RectTransform)win.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24, -375), new Vector2(210, 90));
            hudButtons.Add((RectTransform)win.transform);
            var lose = Btn(devButtons.transform, "Kaybet", Loc.T("devLose"), 24, Coral, Ink, gc.DebugLose, 0.5f);
            Place((RectTransform)lose.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24, -475), new Vector2(210, 90));
            hudButtons.Add((RectTransform)lose.transform);

            powersT = Txt(h, "Gucler", powersText, 34, GoldText);
            Place(powersT.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 30), new Vector2(1000, 56));

            hintT = Txt(h, "Ipucu", "", 36, new Color32(200, 209, 244, 255));
            // Uzun ipuçları ekrandan taşmasın: satır kaydırılır, sığmazsa yazı küçülür.
            hintT.horizontalOverflow = HorizontalWrapMode.Wrap;
            hintT.verticalOverflow = VerticalWrapMode.Truncate;
            hintT.resizeTextForBestFit = true;
            hintT.resizeTextMaxSize = 36;
            hintT.resizeTextMinSize = 22;
            hintT.lineSpacing = 0.95f;
            Place(hintT.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0, 340), new Vector2(960, 190));
            hintT.gameObject.SetActive(false);
            if (hintText != null) ShowHint(hintText);
            levelT.text = levelLabel;
            hudScreen.SetActive(false);
        }

        enum StatIcon { Ball, Lost, Brick }

        // Üst bardaki sayaç kartı: solda renkli simge, üstte küçük etiket, altta büyük sayı, altta renkli şerit.
        UnityEngine.UI.Text StatChip(RectTransform h, string label, float x, float w, Color32 accent, StatIcon icon)
        {
            var box = Img(h, "Sayac", new Color32(255, 255, 255, 22), Round, 1f);
            Place(box.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -22), new Vector2(w, 120));
            var stripe = Img(box.transform, "Serit", new Color32(accent.r, accent.g, accent.b, 200), Round, 4f);
            Place(stripe.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 7), new Vector2(w - 44, 6));

            var halo = Img(box.transform, "SimgeZemin", new Color32(accent.r, accent.g, accent.b, 48), Circle);
            Place(halo.rectTransform, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(50, 3), new Vector2(66, 66));
            switch (icon)
            {
                case StatIcon.Ball:
                {
                    var b = Img(halo.transform, "Top", White, Circle);
                    Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30));
                    break;
                }
                case StatIcon.Lost:
                {
                    var b = Img(halo.transform, "Top", new Color32(accent.r, accent.g, accent.b, 255), Circle);
                    Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36, 36));
                    var cross = Txt(b.transform, "Carpi", "\u00D7", 34, new Color32(40, 14, 20, 255));
                    Fill(cross.rectTransform);
                    cross.rectTransform.offsetMin = new Vector2(0, 3);
                    break;
                }
                default:
                {
                    var b = Img(halo.transform, "Tugla", new Color32(accent.r, accent.g, accent.b, 255), Round, 4f);
                    Place(b.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 1), new Vector2(38, 24));
                    var line = Img(b.transform, "Golge", new Color32(0, 0, 0, 60), Round, 6f);
                    line.rectTransform.anchorMin = new Vector2(0f, 0f);
                    line.rectTransform.anchorMax = new Vector2(1f, 0.3f);
                    line.rectTransform.offsetMin = Vector2.zero;
                    line.rectTransform.offsetMax = Vector2.zero;
                    break;
                }
            }

            var l = Txt(box.transform, "Etiket", label, 24, Muted, TextAnchor.UpperLeft);
            Place(l.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96, -12), new Vector2(w - 106, 40));
            FitText(l, 24, 16);
            var v = Txt(box.transform, "Deger", "0", 54, White, TextAnchor.UpperLeft);
            Place(v.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(96, -34), new Vector2(w - 106, 86));
            FitText(v, 54, 34);
            return v;
        }

        // Yazı kutusuna sığmazsa küçülür (uzun çeviriler, büyük sayılar).
        static void FitText(UnityEngine.UI.Text t, int max, int min)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMaxSize = max;
            t.resizeTextMinSize = min;
        }

        public bool IsOverHudButton(Vector2 screenPos)
        {
            if (screen != View.Hud) return false;
            foreach (var b in hudButtons)
                if (b != null && b.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(b, screenPos, null)) return true;
            return false;
        }

        public void SetLevel(string label)
        {
            levelLabel = label;
            if (levelT != null) levelT.text = label;
        }

        public void ShowHint(string text)
        {
            hintText = text;
            if (hintT == null) return;
            hintT.gameObject.SetActive(text != null);
            if (text != null) hintT.text = text;
        }

        public void SetPowers(string text)
        {
            powersText = text ?? "";
            if (powersT != null) powersT.text = powersText;
        }

        public void SetGoldOverride(string text)
        {
            goldOverride = text;
            if (text != null && goldT != null) goldT.text = text;
        }

        public Vector2 GoldScreenPos
        {
            get
            {
                var corners = new Vector3[4];
                goldIcon.GetWorldCorners(corners);
                return new Vector2((corners[0].x + corners[2].x) * 0.5f, (corners[0].y + corners[1].y) * 0.5f);
            }
        }

        public void Tick(float dt, int balls, int lost, int left, int goldLeft, int goldTotal, double simMs)
        {
            if (toastGo.activeSelf && Time.unscaledTime > toastUntil) toastGo.SetActive(false);
            if (screen != View.Hud) return;
            frames++;
            acc += dt;
            if (acc < 0.15f) return;
            float fps = frames / acc;
            frames = 0;
            acc = 0f;
            topT.text = Num(balls);
            lostT.text = "<color=#FF8A7A>" + Num(lost) + "</color>";
            leftT.text = "<color=#FFE27A>" + Num(left) + "</color>";
            goldT.text = goldOverride ?? Loc.F("goldLeft", Num(goldLeft));
            goldFill.anchorMax = new Vector2(goldTotal == 0 ? 0f : (goldTotal - goldLeft) / (float)goldTotal, 1f);
            if (devGroup.activeSelf)
                perfT.text = "FPS " + Mathf.RoundToInt(fps) + "  ·  " + simMs.ToString("0.00", CultureInfo.InvariantCulture) + " ms";
        }

        public void Toast(string text)
        {
            toastT.text = text;
            toastGo.SetActive(true);
            toastGo.transform.SetAsLastSibling();
            toastUntil = Time.unscaledTime + 1.8f;
        }

        // Telefonun geri tuşu: açık pencereyi kapatır, oyunda duraklatır.
        public void Back()
        {
            switch (modal)
            {
                case Modal.Pause: CloseModal(); gc.Resume(); return;
                case Modal.Settings:
                    if (screen == View.Hud && gc.IsPaused) OpenPause(); else CloseModal();
                    return;
                case Modal.PreLevel: ClosePreLevel(); return;
                case Modal.Achievements: OpenTasks(); return;
                case Modal.Shop:
                case Modal.Tasks:
                case Modal.Daily: CloseModal(); if (screen == View.Menu) ShowMenu(); return;
                case Modal.Win:
                case Modal.Lose: LeaveResult(() => { gc.QuitLevel(); ShowMap(gc.WorldNumber); }); return;
                case Modal.Consent: return;   // seçim yapılmadan kapanmaz
                case Modal.Language: OpenSettings(); return;
                case Modal.Privacy: if (!SaveSystem.Data.consentAsked) OpenConsent(); else OpenSettings(); return;
            }
            if (screen == View.Hud) { gc.Pause(); OpenPause(); }
            else if (screen == View.Map) ShowMenu();
        }

        public static string Num(int n)
        {
            string s = n.ToString(CultureInfo.InvariantCulture);
            if (s.Length <= 3) return s;
            var sb = new StringBuilder();
            int first = s.Length % 3;
            if (first > 0) sb.Append(s, 0, first);
            for (int i = first; i < s.Length; i += 3)
            {
                if (sb.Length > 0) sb.Append(Loc.ThousandsSep);
                sb.Append(s, i, 3);
            }
            return sb.ToString();
        }
    }
}
