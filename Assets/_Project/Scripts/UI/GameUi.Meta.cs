using System.Collections.Generic;
using UnityEngine;
using static KasayiKir.UiKit;

namespace KasayiKir
{
    // Mağaza, günlük görevler, başarımlar, günlük ödül ve Günün Kasası pencereleri.
    public sealed partial class GameUi
    {
        int shopTab;
        bool dailyShownThisRun;
        static readonly string[] BoosterKeys = { "b5", "bShield", "bWide" };
        static readonly string[] PowerKeys = { "pWide", "pFire", "pShield", "pSlow" };
        static readonly float[] PowerBase = { 10f, 6f, 8f, 6f };
        static readonly Color32[] PowerColors =
        {
            new Color32(186, 160, 255, 255), new Color32(255, 140, 60, 255), new Color32(45, 212, 191, 255), new Color32(255, 122, 217, 255)
        };
        static readonly Color32[] FxSwatch =
        {
            new Color32(255, 223, 94, 255), new Color32(255, 122, 217, 255), new Color32(190, 235, 255, 255),
            new Color32(255, 255, 255, 255), new Color32(255, 140, 60, 255)
        };

        RectTransform ModalHeader(Modal kind, string title, float w, float h)
        {
            var p = OpenModal(kind, w, h);
            var t = Txt(p, "Baslik", title, 72, White);
            Top(t.rectTransform, 0, 50, w - 200, 100);
            var close = Btn(p, "Kapat", "X", 48, Card, White, () => { CloseModal(); if (screen == View.Menu) ShowMenu(); }, 0.5f);
            Place((RectTransform)close.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-30, -30), new Vector2(110, 110));
            return p;
        }

        UnityEngine.UI.Button PriceButton(RectTransform parent, string name, int price, bool enabled, System.Action onClick)
        {
            var b = Btn(parent, name, null, 0, enabled ? Gold : Card, Ink, onClick, 0.5f);
            var coin = Img(b.transform, "Altin", enabled ? (Color)new Color32(165, 106, 0, 255) : (Color)Muted, Coin);
            Place(coin.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18, 0), new Vector2(52, 52));
            var t = Txt(b.transform, "Fiyat", Num(price), 40, enabled ? (Color)Ink : (Color)Muted, TextAnchor.MiddleLeft);
            Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(80, 0), new Vector2(170, 80));
            b.interactable = true;
            return b;
        }

        bool Spend(int price)
        {
            if (SaveSystem.Data.gold < price) { Toast(Loc.T("notEnoughGold")); return false; }
            SaveSystem.Data.gold -= price;
            SaveSystem.Save();
            RefreshCoins();
            return true;
        }

        // ---------- Mağaza ----------
        public void OpenShop() => OpenShop(-1);

        public void OpenShop(int tab)
        {
            if (tab >= 0) shopTab = tab;
            var ads = AdService.I;
            bool adRow = ads != null && ads.Started;
            var p = ModalHeader(Modal.Shop, Loc.T("shop"), 980, adRow ? 1900 : 1760);
            if (adRow)
            {
                int left = Progress.ShopAdsLeft;
                var ab = Btn(p, "Reklam", Loc.F("adShop", Economy.ShopAdGold, left, Economy.ShopAdPerDay), 40, left > 0 ? Cyan : Card, left > 0 ? Ink : Muted, () =>
                {
                    if (Progress.ShopAdsLeft <= 0) { Toast(Loc.T("adShopDone")); return; }
                    if (!ads.ShowRewarded("shop", () =>
                    {
                        if (Progress.ShopAdsLeft <= 0) return;
                        Progress.UseShopAd();
                        Toast(Loc.F("goldPlus", Num(Economy.ShopAdGold)));
                        RefreshCoins();
                        if (modal == Modal.Shop) OpenShop();
                    })) Toast(Loc.T("adNotReady"));
                }, 0.5f);
                Top((RectTransform)ab.transform, 0, 1740, 900, 120);
            }
            var gold = Txt(p, "Altinim", Loc.F("yourGold", Num(SaveSystem.Data.gold)), 36, GoldText);
            Top(gold.rectTransform, 0, 150, 800, 50);
            string[] tabs = { Loc.T("tabPowers"), Loc.T("tabBoosters"), Loc.T("tabLooks") };
            for (int k = 0; k < 3; k++)
            {
                int kk = k;
                bool on = k == shopTab;
                var b = Btn(p, "Sekme" + k, tabs[k], 36, on ? Gold : Card, on ? Ink : White, () => OpenShop(kk), 0.5f);
                Top((RectTransform)b.transform, (k - 1) * 300, 220, 280, 100);
            }
            if (shopTab == 0) PowersTab(p);
            else if (shopTab == 1) BoostersTab(p);
            else LooksTab(p);
        }

        void PowersTab(RectTransform p)
        {
            if (gc.MaxWorldReached < Economy.UpgradesFromWorld)
            {
                var m = Txt(p, "Kilit", Loc.F("powersLocked", Economy.UpgradesFromWorld), 40, Muted);
                Top(m.rectTransform, 0, 600, 860, 200);
                return;
            }
            var info = Txt(p, "Bilgi", Loc.T("powersInfo"), 30, Muted);
            Top(info.rectTransform, 0, 345, 880, 50);
            for (int k = 0; k < 4; k++)
            {
                int kk = k;
                int lvl = SaveSystem.Data.powerLevels[k];
                float y = 410 + k * 300;
                var card = Img(p, "Guc" + k, Card, Round, 0.5f);
                Top(card.rectTransform, 0, y, 900, 270);
                var dot = Img(card.transform, "Renk", PowerColors[k], Circle);
                Place(dot.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(30, 0), new Vector2(90, 90));
                var n = Txt(card.transform, "Ad", Loc.T(PowerKeys[k]), 44, White, TextAnchor.UpperLeft);
                Place(n.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150, -40), new Vector2(420, 60));
                string dur = Loc.F("seconds", PowerBase[k] + lvl);
                if (lvl < Economy.MaxUpgrade) dur += "  →  " + Loc.F("seconds", PowerBase[k] + lvl + 1);
                var d = Txt(card.transform, "Sure", dur, 32, Muted, TextAnchor.UpperLeft);
                Place(d.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150, -110), new Vector2(420, 50));
                for (int j = 0; j < Economy.MaxUpgrade; j++)
                {
                    var pip = Img(card.transform, "Seviye" + j, j < lvl ? (Color)Gold : (Color)Dim, Circle);
                    Place(pip.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(150 + j * 46, -180), new Vector2(32, 32));
                }
                if (lvl >= Economy.MaxUpgrade)
                {
                    var full = Txt(card.transform, "Tam", Loc.T("maxed"), 40, GoldText);
                    Place(full.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40, 0), new Vector2(260, 100));
                }
                else if (lvl >= Economy.UpgradeCap(gc.MaxWorldReached))
                {
                    var cap = Txt(card.transform, "Tavan", Loc.F("upgCap", lvl + 1), 32, Muted);
                    Place(cap.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(260, 110));
                }
                else
                {
                    int price = Economy.UpgradePrice[lvl];
                    var b = PriceButton((RectTransform)card.transform, "Al", price, SaveSystem.Data.gold >= price, () =>
                    {
                        if (!Spend(price)) return;
                        SaveSystem.Data.powerLevels[kk]++;
                        SaveSystem.Save();
                        OpenShop(0);
                    });
                    Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(260, 110));
                }
            }
        }

        void BoostersTab(RectTransform p)
        {
            var info = Txt(p, "Bilgi", Loc.T("boostersInfo"), 30, Muted);
            Top(info.rectTransform, 0, 345, 880, 90);
            for (int k = 0; k < 3; k++)
            {
                int kk = k;
                float y = 450 + k * 280;
                var card = Img(p, "Hazirlik" + k, Card, Round, 0.5f);
                Top(card.rectTransform, 0, y, 900, 250);
                var n = Txt(card.transform, "Ad", Loc.T(BoosterKeys[k]), 46, White, TextAnchor.MiddleLeft);
                Place(n.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40, 50), new Vector2(520, 70));
                string desc = k == 0 ? Loc.T("bd5") : Loc.F(k == 1 ? "bdShield" : "bdWide", (int)(k == 1 ? Economy.BoosterShieldSeconds : Economy.BoosterWideSeconds));
                var dt = Txt(card.transform, "Aciklama", desc, 30, White, TextAnchor.MiddleLeft);
                Place(dt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40, -5), new Vector2(560, 50));
                var have = Txt(card.transform, "Sende", Loc.F("youHave", SaveSystem.Data.boosters[k]), 28, Muted, TextAnchor.MiddleLeft);
                Place(have.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40, -55), new Vector2(460, 44));
                int price = Economy.BoosterPrice[k];
                var b = PriceButton((RectTransform)card.transform, "Al", price, SaveSystem.Data.gold >= price, () =>
                {
                    if (!Spend(price)) return;
                    SaveSystem.Data.boosters[kk]++;
                    SaveSystem.Save();
                    OpenShop(1);
                });
                Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(260, 110));
            }
        }

        void LooksTab(RectTransform p)
        {
            var d = SaveSystem.Data;
            LookRow(p, Loc.T("lookPaddle"), 360, Economy.PaddleColors, Economy.PaddlePrice, () => d.ownedPaddle, v => d.ownedPaddle = v, () => d.selPaddle, v => d.selPaddle = v);
            LookRow(p, Loc.T("lookBall"), 820, Economy.BallColors, Economy.BallPrice, () => d.ownedBall, v => d.ownedBall = v, () => d.selBall, v => d.selBall = v);
            LookRow(p, Loc.T("lookFx"), 1280, FxSwatch, Economy.FxPrice, () => d.ownedFx, v => d.ownedFx = v, () => d.selFx, v => d.selFx = v);
        }

        void LookRow(RectTransform p, string title, float y, Color32[] colors, int[] prices,
            System.Func<int> owned, System.Action<int> setOwned, System.Func<int> sel, System.Action<int> setSel)
        {
            var t = Txt(p, "Baslik", title, 40, White, TextAnchor.MiddleLeft);
            Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(60, -y), new Vector2(600, 60));
            int n = Mathf.Min(colors.Length, prices.Length);
            float step = 150f;
            for (int j = 0; j < n; j++)
            {
                int jj = j;
                bool have = (owned() & (1 << j)) != 0, chosen = sel() == j;
                float x = (j - (n - 1) * 0.5f) * step;
                var ring = Img(p, "Cerceve" + j, chosen ? (Color)Cyan : (Color)new Color32(255, 255, 255, 30), Circle);
                Top(ring.rectTransform, x, y + 80, 130, 130);
                var sw = Img(ring.transform, "Renk", colors[j], Circle);
                Fill(sw.rectTransform).offsetMin = new Vector2(12, 12);
                sw.rectTransform.offsetMax = new Vector2(-12, -12);
                if (n == 5 && j == 1)
                {
                    // konfeti: üç renk nokta
                    for (int q = 0; q < 3; q++)
                    {
                        var c = Img(sw.transform, "Nokta" + q, q == 0 ? (Color)Cyan : q == 1 ? (Color)Gold : (Color)Green, Circle);
                        Place(c.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2((q - 1) * 26, (q % 2) * 18 - 9), new Vector2(26, 26));
                    }
                }
                string label = chosen ? Loc.T("selected") : have ? Loc.T("choose") : Num(prices[j]);
                var lt = Txt(p, "Etiket" + j, label, 28, chosen ? (Color)Cyan : have ? (Color)White : (Color)GoldText);
                Top(lt.rectTransform, x, y + 220, 150, 44);
                bool armed = false;
                var btn = ring.gameObject.AddComponent<UnityEngine.UI.Button>();
                ring.raycastTarget = true;
                btn.onClick.AddListener(() =>
                {
                    if ((owned() & (1 << jj)) != 0) { setSel(jj); SaveSystem.Save(); OpenShop(2); gc.ApplyLooks(); return; }
                    if (SaveSystem.Data.gold < prices[jj]) { Toast(Loc.T("notEnoughGold")); return; }
                    if (!armed) { armed = true; lt.text = Loc.T("sure"); lt.color = Coral; return; }
                    if (!Spend(prices[jj])) return;
                    setOwned(owned() | (1 << jj));
                    setSel(jj);
                    SaveSystem.Save();
                    gc.ApplyLooks();
                    OpenShop(2);
                });
            }
        }

        // ---------- Günlük görevler ----------
        public void OpenTasks()
        {
            Progress.EnsureTasks(gc.MaxWorldReached);
            var d = SaveSystem.Data;
            var p = ModalHeader(Modal.Tasks, Loc.T("tasksTitle"), 960, 1520);
            for (int k = 0; k < d.taskIds.Length; k++)
            {
                int kk = k;
                var def = Progress.Tasks[d.taskIds[k]];
                int prog = d.taskProgress[k];
                bool done = Progress.TaskDone(k), claimed = d.taskClaimed[k];
                float y = 190 + k * 300;
                var card = Img(p, "Gorev" + k, Card, Round, 0.5f);
                Top(card.rectTransform, 0, y, 880, 270);
                var t = Txt(card.transform, "Ad", Loc.F(def.key, Num(def.target)), 38, White, TextAnchor.UpperLeft);
                Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -34), new Vector2(560, 100));
                var bar = Img(card.transform, "Cubuk", Dim, Round, 2f);
                Place(bar.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36, 50), new Vector2(520, 30));
                var fill = Img(bar.transform, "Dolu", done ? (Color)Green : (Color)Gold, Round, 2f);
                fill.rectTransform.anchorMin = Vector2.zero;
                fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(prog / (float)def.target), 1f);
                fill.rectTransform.offsetMin = fill.rectTransform.offsetMax = Vector2.zero;
                var pt = Txt(card.transform, "Sayi", Num(prog) + " / " + Num(def.target), 28, Muted, TextAnchor.MiddleLeft);
                Place(pt.rectTransform, new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(36, 86), new Vector2(400, 40));
                if (claimed)
                {
                    var c = Txt(card.transform, "Alindi", Loc.T("claimed"), 36, Green);
                    Place(c.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(250, 100));
                }
                else
                {
                    var b = Btn(card.transform, "Al", "+" + Num(def.reward), 40, done ? Gold : Card, done ? Ink : Muted, () =>
                    {
                        int g = Progress.ClaimTask(kk);
                        if (g > 0) { Toast(Loc.F("goldPlus", Num(g))); RefreshCoins(); OpenTasks(); }
                    }, 0.5f);
                    b.interactable = done;
                    Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(250, 110));
                }
            }
            var bonus = Img(p, "Bonus", new Color32(76, 195, 255, 40), Round, 0.5f);
            Top(bonus.rectTransform, 0, 1110, 880, 150);
            var bt = Txt(bonus.transform, "Yazi", Loc.T("tasksBonus"), 34, White, TextAnchor.MiddleLeft);
            Place(bt.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(36, 0), new Vector2(560, 120));
            if (d.taskBonus)
            {
                var c = Txt(bonus.transform, "Alindi", Loc.T("claimed"), 36, Green);
                Place(c.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(250, 100));
            }
            else
            {
                bool ok = Progress.AllTasksClaimed();
                var b = Btn(bonus.transform, "Al", Loc.T("claim"), 40, ok ? Gold : Card, ok ? Ink : Muted, () =>
                {
                    int k = Progress.ClaimTaskBonus();
                    if (k >= 0) { Toast(Loc.F("boosterGift", Loc.T(BoosterKeys[k]))); OpenTasks(); }
                }, 0.5f);
                b.interactable = ok;
                Place((RectTransform)b.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(250, 100));
            }
            var ach = Btn(p, "Basarimlar", Loc.T("achievements"), 44, Card, White, OpenAchievements, 0.5f);
            Top((RectTransform)ach.transform, 0, 1310, 700, 140);
        }

        // ---------- Başarımlar ----------
        public void OpenAchievements()
        {
            var p = ModalHeader(Modal.Achievements, Loc.T("achievements"), 960, 1700);
            var view = UiKit.Rect(p, "Liste");
            Top(view, 0, 180, 900, 1480);
            var hit = view.gameObject.AddComponent<UnityEngine.UI.Image>();
            hit.color = new Color(0f, 0f, 0f, 0.01f);
            view.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var sr = view.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            sr.horizontal = false;
            sr.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30f;
            var content = UiKit.Rect(view, "Icerik");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            const float rowH = 190f;
            content.sizeDelta = new Vector2(0f, Progress.Achievements.Length * rowH);
            content.anchoredPosition = Vector2.zero;
            sr.content = content;
            sr.viewport = view;
            for (int k = 0; k < Progress.Achievements.Length; k++)
            {
                var a = Progress.Achievements[k];
                bool done = Progress.IsUnlocked(a.id);
                int cur = Mathf.Min(a.target, Progress.Total(a.stat));
                var card = Img(content, "Basarim" + k, done ? (Color)new Color32(255, 200, 61, 40) : (Color)Card, Round, 0.5f);
                card.raycastTarget = true;
                Top(card.rectTransform, 0, k * rowH, 880, rowH - 16);
                var t = Txt(card.transform, "Ad", Loc.T("a_" + a.id), 38, done ? (Color)GoldText : (Color)White, TextAnchor.UpperLeft);
                Place(t.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -28), new Vector2(600, 60));
                var pr = Txt(card.transform, "Ilerleme", done ? Loc.T("claimed") : Num(cur) + " / " + Num(a.target), 30, done ? (Color)Green : (Color)Muted, TextAnchor.UpperLeft);
                Place(pr.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(36, -100), new Vector2(600, 50));
                var rw = Txt(card.transform, "Odul", "+" + Num(a.reward), 40, GoldText, TextAnchor.MiddleRight);
                Place(rw.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-36, 0), new Vector2(220, 80));
            }
        }

        // ---------- Günlük ödül ----------
        public void OpenDaily()
        {
            bool avail = Progress.DailyAvailable(out int today);
            var d = SaveSystem.Data;
            int shownDay = avail ? today : Mathf.Max(1, d.dailyStreak);
            var ads = AdService.I;
            bool adOffer = avail && ads != null && ads.Started;
            var p = ModalHeader(Modal.Daily, Loc.T("daily"), 960, adOffer ? 1170 : 1010);
            var sub = Txt(p, "Alt", Loc.T("dailySub"), 28, Muted);
            Top(sub.rectTransform, 0, 150, 820, 50);
            for (int k = 0; k < 7; k++)
            {
                int day = k + 1;
                bool past = avail ? day < today : day <= shownDay;
                bool cur = avail && day == today;
                float x, y, w = 200, h = 240;
                if (k < 4) { x = (k - 1.5f) * 215; y = 230; }
                else { x = (k - 5) * 215; y = 500; }
                var tile = Img(p, "Gun" + day, past ? (Color)new Color32(255, 200, 61, 60) : cur ? (Color)Gold : (Color)Card, Round, 0.5f);
                Top(tile.rectTransform, x, y, w, h);
                var dt = Txt(tile.transform, "Gun", Loc.F("dayN", day), 30, cur ? (Color)Ink : (Color)Muted);
                Place(dt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0, -20), new Vector2(w, 44));
                var coin = Img(tile.transform, "Altin", cur ? (Color)new Color32(165, 106, 0, 255) : (Color)Gold, Coin);
                Place(coin.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 5), new Vector2(70, 70));
                string amount = "+" + Num(Economy.DailyReward[k]) + (day == 7 ? "\n<size=22>" + Loc.T("plusBooster") + "</size>" : "");
                var at = Txt(tile.transform, "Miktar", amount, 34, cur ? (Color)Ink : (Color)White);
                Place(at.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0, 18), new Vector2(w, 70));
            }
            if (avail)
            {
                var b = Btn(p, "Al", Loc.T("claim"), 64, Gold, Ink, () =>
                {
                    int g = Progress.ClaimDaily(out bool booster);
                    Toast(Loc.F("goldPlus", Num(g)) + (booster ? "  ·  " + Loc.T("plusBooster") : ""));
                    RefreshCoins();
                    CloseModal();
                    if (screen == View.Menu) ShowMenu();
                }, 0.6f);
                Top((RectTransform)b.transform, 0, 800, 700, 150);
                if (adOffer)
                {
                    var ad = Btn(p, "Reklam", Loc.T("adDaily"), 42, Cyan, Ink, () =>
                    {
                        if (!ads.ShowRewarded("daily", () =>
                        {
                            if (!Progress.DailyAvailable(out _)) return;
                            int g = Progress.ClaimDaily(out bool booster);
                            SaveSystem.Data.gold += g;
                            SaveSystem.Save();
                            Toast(Loc.F("goldPlus", Num(g * 2)) + (booster ? "  ·  " + Loc.T("plusBooster") : ""));
                            RefreshCoins();
                            CloseModal();
                            if (screen == View.Menu) ShowMenu();
                        })) Toast(Loc.T("adNotReady"));
                    }, 0.5f);
                    Top((RectTransform)ad.transform, 0, 980, 700, 130);
                }
            }
            else
            {
                var t = Txt(p, "Yarin", Loc.T("dailyTomorrow"), 40, Muted);
                Top(t.rectTransform, 0, 830, 860, 80);
            }
        }

        // ---------- Günün Kasası ----------
        public void OpenDailyVault()
        {
            if (!Progress.VaultUnlocked) { Toast(Loc.F("vaultLocked", Progress.VaultUnlockWins)); return; }
            if (Progress.VaultDoneToday) { Toast(Loc.T("vaultDone")); return; }
            if (!Progress.PickDailyVault(gc, out int w, out int i)) { Toast(Loc.F("vaultLocked", Progress.VaultUnlockWins)); return; }
            gc.SelectWorld(w);
            ShowPreLevel(i, true);
        }

        // ---------- İzin ve gizlilik ----------
        // İlk açılışta bir kez: kişisel reklam izni. İki seçenek aynı büyüklükte; reddetmek kabul etmek kadar kolay.
        void OpenConsent()
        {
            var p = OpenModal(Modal.Consent, 960, 1400);
            var t = Txt(p, "Baslik", Loc.T("consentTitle"), 64, White);
            Top(t.rectTransform, 0, 50, 880, 100);
            var body = Txt(p, "Metin", Loc.T("consentBody"), 34, Muted, TextAnchor.UpperLeft, false);
            body.horizontalOverflow = HorizontalWrapMode.Wrap;
            Top(body.rectTransform, 0, 180, 840, 760);
            var yes = Btn(p, "Evet", Loc.T("consentYes"), 48, Gold, Ink, () => ChooseConsent(true), 0.5f);
            Top((RectTransform)yes.transform, -215, 980, 400, 150);
            var no = Btn(p, "Hayir", Loc.T("consentNo"), 48, Gold, Ink, () => ChooseConsent(false), 0.5f);
            Top((RectTransform)no.transform, 215, 980, 400, 150);
            var pol = Btn(p, "Politika", Loc.T("privacy"), 36, Card, White, () => OpenPrivacy(), 0.5f);
            Top((RectTransform)pol.transform, 0, 1190, 600, 110);
        }

        void ChooseConsent(bool personalized)
        {
            if (AdService.I != null) AdService.I.SetConsent(personalized);
            else { SaveSystem.Data.consentAsked = true; SaveSystem.Data.adConsent = personalized; SaveSystem.Save(); }
            CloseModal();
            if (screen == View.Menu) ShowMenu();
        }

        void OpenPrivacy()
        {
            var p = ModalHeader(Modal.Privacy, Loc.T("privacy"), 960, 1760);
            var view = UiKit.Rect(p, "Metin");
            Top(view, 0, 180, 880, 1540);
            var hit = view.gameObject.AddComponent<UnityEngine.UI.Image>();
            hit.color = new Color(0f, 0f, 0f, 0.01f);
            view.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var sr = view.gameObject.AddComponent<UnityEngine.UI.ScrollRect>();
            sr.horizontal = false;
            sr.movementType = UnityEngine.UI.ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30f;
            var content = UiKit.Rect(view, "Icerik");
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(0.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            var txt = Txt(content, "Yazi", Loc.T("privacyText"), 32, Muted, TextAnchor.UpperLeft, false);
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.rectTransform.anchorMin = new Vector2(0f, 1f);
            txt.rectTransform.anchorMax = new Vector2(1f, 1f);
            txt.rectTransform.pivot = new Vector2(0.5f, 1f);
            txt.rectTransform.offsetMin = new Vector2(10f, 0f);
            txt.rectTransform.offsetMax = new Vector2(-10f, 0f);
            float h = txt.preferredHeight + 40f;
            txt.rectTransform.sizeDelta = new Vector2(txt.rectTransform.sizeDelta.x, h);
            content.sizeDelta = new Vector2(0f, h);
            sr.content = content;
            sr.viewport = view;
        }

        // Sonuç penceresinden çıkış: kurallar izin verirse önce geçiş reklamı, sonra istenen ekran.
        void LeaveResult(System.Action next)
        {
            if (AdService.I != null) AdService.I.AfterLevelEnd(next);
            else next();
        }

        string TasksSub()
        {
            Progress.EnsureTasks(gc.MaxWorldReached);
            int n = Progress.ClaimableTasks();
            if (n > 0) return Loc.F("rewardsReady", n);
            int done = 0;
            for (int k = 0; k < SaveSystem.Data.taskIds.Length; k++) if (Progress.TaskDone(k)) done++;
            return Loc.F("tasksDone", done, SaveSystem.Data.taskIds.Length);
        }

        static void Badge(Transform tile, int count)
        {
            if (count <= 0) return;
            var b = Img(tile, "Rozet", Coral, Circle);
            Place(b.rectTransform, new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-14, -14), new Vector2(56, 56));
            var t = Txt(b.transform, "Sayi", count.ToString(), 30, White);
            Fill(t.rectTransform);
        }
    }
}
