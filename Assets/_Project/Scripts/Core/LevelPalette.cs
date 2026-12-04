using UnityEngine;

namespace KasayiKir
{
    // Bölüm PNG'lerindeki renk -> tuğla türü eşlemesi. Şeffaf piksel boş hücredir.
    // En yakın renk seçilir (±24 tolerans); sert 5 ile çelik duvar gibi yakın renkler karışmaz.
    public static class LevelPalette
    {
        public static readonly Color32 Normal = new Color32(255, 223, 94, 255);
        public static readonly Color32 Gold = new Color32(255, 176, 0, 255);
        public static readonly Color32 Wall = new Color32(80, 91, 124, 255);
        const int Tolerance = 24;

        struct Entry
        {
            public byte r, g, b, type, hp;
            public Entry(byte r, byte g, byte b, byte type, byte hp) { this.r = r; this.g = g; this.b = b; this.type = type; this.hp = hp; }
        }

        static readonly Entry[] Table =
        {
            new Entry(255, 223, 94, BrickGrid.Normal, 1),
            new Entry(255, 176, 0, BrickGrid.Gold, 1),
            new Entry(80, 91, 124, BrickGrid.Wall, 0),
            new Entry(160, 168, 188, BrickGrid.Hard, 2),
            new Entry(140, 149, 171, BrickGrid.Hard, 3),
            new Entry(120, 130, 154, BrickGrid.Hard, 4),
            new Entry(100, 111, 137, BrickGrid.Hard, 5),
            new Entry(255, 77, 77, BrickGrid.Explosive, 1),
            new Entry(168, 85, 247, BrickGrid.Multiplier, 0),
            new Entry(45, 212, 191, BrickGrid.Key, 1),
            new Entry(15, 118, 110, BrickGrid.Door, 0),
            new Entry(189, 231, 255, BrickGrid.Ice, 2),
            new Entry(52, 211, 153, BrickGrid.Diamond, 1),
            new Entry(255, 150, 90, BrickGrid.Mover, 1),
            new Entry(255, 122, 217, BrickGrid.Bumper, 0),
        };

        public static byte Match(Color32 p, out byte hp, ref int unknown)
        {
            hp = 0;
            if (p.a < 128) return BrickGrid.Empty;
            int best = -1, bestD = int.MaxValue;
            for (int i = 0; i < Table.Length; i++)
            {
                var e = Table[i];
                int d = Mathf.Max(Mathf.Abs(p.r - e.r), Mathf.Max(Mathf.Abs(p.g - e.g), Mathf.Abs(p.b - e.b)));
                if (d < bestD) { bestD = d; best = i; }
            }
            if (bestD <= Tolerance) { hp = Table[best].hp; return Table[best].type; }
            unknown++;
            hp = 1;
            return BrickGrid.Normal;
        }
    }
}
