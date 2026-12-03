using UnityEngine;

namespace KasayiKir
{
    // Bölüm PNG'lerindeki renk -> tuğla türü eşlemesi. Şeffaf piksel boş hücredir.
    // Sonraki dünyalar için ayrılan renkler (henüz okunmuyor):
    //   Sert 2-5 vuruş #A0A8BC #8C95AB #78829A #646F89, Patlayan #FF4D4D, Çoğaltan #A855F7,
    //   Anahtar #2DD4BF, Buz #BDE7FF, Tampon #FF7AD9, Elmas #34D399
    public static class LevelPalette
    {
        public static readonly Color32 Normal = new Color32(255, 223, 94, 255);
        public static readonly Color32 Gold = new Color32(255, 176, 0, 255);
        public static readonly Color32 Wall = new Color32(80, 91, 124, 255);
        const int Tolerance = 24;

        public static byte Match(Color32 p, ref int unknown)
        {
            if (p.a < 128) return BrickGrid.Empty;
            if (Near(p, Normal)) return BrickGrid.Normal;
            if (Near(p, Gold)) return BrickGrid.Gold;
            if (Near(p, Wall)) return BrickGrid.Wall;
            unknown++;
            return BrickGrid.Normal;
        }

        static bool Near(Color32 a, Color32 b) =>
            Mathf.Abs(a.r - b.r) <= Tolerance && Mathf.Abs(a.g - b.g) <= Tolerance && Mathf.Abs(a.b - b.b) <= Tolerance;
    }
}
