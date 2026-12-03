using UnityEngine;

namespace KasayiKir
{
    // Bütün fiyatlar ve ödüller tek yerde. Sayılar bot ölçümünden hesaplandı
    // (Docs/OyunTasarimBelgesi.md → "Zorluk ve ilerleme modeli"). Ayar gerekirse yalnız burası değişir.
    public static class Economy
    {
        // Ölçülen ortalama bölüm geliri (orta oyuncu, kazanılan bölüm başına altın). Fiyatların birimi.
        public const int LevelIncome = 560;   // 2.-5. dünya medyanı (562); bir deneme ortalama 427 altın

        public const int StarGold = 10;
        public const int DiamondGold = 5;
        public const int DailyVaultMultiplier = 2;

        // Hazırlık güçleri (tek bölüm): +5 top, kalkan, geniş raket
        // Fiyat = zor bölümde (orta oyuncu p<0,6) kazandırdığı denemenin altın değerinin ~%70'i:
        // zor bölümde iyi alım, kolay bölümde kötü alım; oyuncu kendiliğinden doğru yerde kullanır.
        // Ölçüm (50 bölüm × 40 tohum): +5 top Δp +0,06 (zorda +0,14), kalkan 15 sn +0,10 (+0,14), geniş 25 sn +0,09 (+0,19).
        public static readonly int[] BoosterPrice = { 130, 120, 150 };
        public const float BoosterShieldSeconds = 15f;   // bölüm başında kalkan
        public const float BoosterWideSeconds = 25f;     // bölüm başında geniş raket (bütün bölüm boyu değil: o p'yi +0,24 artırıyordu)

        // Bölüm içi güç süreleri: 0 geniş raket, 1 ateş topu, 2 kalkan, 3 yavaş zaman. Seviye başına +1 sn.
        // Ölçüm: bütün güçlere +5 sn, orta oyuncunun kazanma olasılığını değiştirmiyor (0,652 → 0,651; 48 tohum × 40 bölüm).
        // Bu yüzden yükseltmeler "his" alımıdır, ucuz tutulur ve zorluk eğrisi yükseltmeden bağımsızdır.
        public static readonly int[] UpgradePrice = { 300, 550, 850, 1150, 1500 };   // bir güç tam: 4.350, dördü 17.400
        public const int MaxUpgrade = 5;
        public const int UpgradesFromWorld = 2;   // bu güçler 2. dünyada düşmeye başlar
        // İlerleme aşaması: N. dünyaya ulaşan oyuncu her gücü en çok N. seviyeye çıkarabilir (2. dünya 2, ... 5. dünya 5).
        public static int UpgradeCap(int maxWorld) => Mathf.Clamp(maxWorld, 0, MaxUpgrade);

        // Görünümler (0. görünüm hep var)
        public static readonly Color32[] PaddleColors =
        {
            new Color32(234, 241, 255, 255), new Color32(255, 200, 61, 255), new Color32(76, 195, 255, 255),
            new Color32(255, 122, 217, 255), new Color32(124, 227, 155, 255), new Color32(186, 160, 255, 255)
        };
        public static readonly int[] PaddlePrice = { 0, 2200, 3400, 5000, 6800, 9500 };

        public static readonly Color32[] BallColors =
        {
            new Color32(255, 255, 255, 255), new Color32(255, 214, 107, 255), new Color32(120, 220, 255, 255),
            new Color32(255, 150, 220, 255), new Color32(150, 240, 170, 255), new Color32(255, 160, 90, 255)
        };
        public static readonly int[] BallPrice = { 0, 1800, 2800, 4000, 5500, 7500 };

        // Kırılma efekti: 0 tuğla rengi, 1 konfeti, 2 cam, 3 piksel, 4 alev
        public static readonly int[] FxPrice = { 0, 4500, 6500, 9500, 13500 };
        // Görünümler toplam 82.500. Model (Tools/sim/econ.py): hiç hazırlık gücü almayan orta oyuncu en ucuzunu 1-2'de,
        // sonuncusunu 5-11'de alır; 5. dünya sonunda ~18.000 altın artar (hazırlık gücü ya da 6. dünya görünümleri için).

        // 7 günlük seri (7. gün ayrıca 1 hazırlık gücü)
        public static readonly int[] DailyReward = { 100, 150, 200, 250, 300, 400, 800 };   // haftada 2.200 ≈ 3,9 bölüm geliri

        // Ödüllü reklamlar. Değerler: devam = bir hazırlık gücünden güçlü kurtarma (Δp ≈ +0,3);
        // mağaza = bölüm gelirinin ~%27'si, günde 3 kez (günde ≈450, haftalık günlük ödülün ≈1,4 katı).
        public const int ContinueBalls = 10;
        public const int ShopAdGold = 150;
        public const int ShopAdPerDay = 3;

        // Günlük görev tamamlanınca; üçü bitince ayrıca 1 hazırlık gücü
        public const int AllTasksBoosters = 1;

        public static int Price(int[] table, int i) => i >= 0 && i < table.Length ? table[i] : int.MaxValue;
    }
}
