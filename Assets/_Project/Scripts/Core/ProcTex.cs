using UnityEngine;

namespace KasayiKir
{
    // Basit şekiller kodla çizilir; dışarıdan görsel gerekmez.
    public static class ProcTex
    {
        static Texture2D New(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            return t;
        }

        static float RoundAlpha(float x, float y, float x0, float y0, float x1, float y1, float rad)
        {
            float cx = Mathf.Clamp(x, x0 + rad, x1 - rad);
            float cy = Mathf.Clamp(y, y0 + rad, y1 - rad);
            float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            return Mathf.Clamp01(rad - d + 0.5f);
        }

        public static Texture2D Circle(int s)
        {
            var t = New(s, s);
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f, r = s * 0.5f - 1f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(r - d + 0.5f) * 255f));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        // 512x32 tuğla atlası, 16 kare (32x32). Gri tonlu çizilir, renk köşe rengiyle verilir.
        //  0 normal, 1 duvar, 2 çizgili altın, 3-7 sert (1-5), 8 patlayan, 9 çoğaltan (x2),
        //  10 anahtar, 11 kilitli kapı, 12 elmas, 13 buz, 14 çatlak buz, 15 hareketli (oklar), 16 tampon, 17 boş.
        public static Texture2D BrickAtlas()
        {
            const int S = 32, N = BrickGrid.Slots, W = S * N;
            var t = New(W, S);
            var px = new Color32[W * S];
            for (int slot = 0; slot < N; slot++)
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
                px[y * W + slot * S + x] = Tile(slot, x, y);
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static Color32 Gray(float v, float a) => new Color32((byte)(Mathf.Clamp01(v) * 255f), (byte)(Mathf.Clamp01(v) * 255f), (byte)(Mathf.Clamp01(v) * 255f), (byte)(Mathf.Clamp01(a) * 255f));

        static Color32 Tile(int slot, int x, int y)
        {
            float fx = x + 0.5f, fy = y + 0.5f;
            float a = RoundAlpha(fx, fy, 1f, 1f, 31f, 31f, 5f);
            float shade = fy > 25f ? 1f : (fy < 7f ? 0.72f : 0.88f);
            switch (slot)
            {
                case 1: return Gray(0.92f, 1f);
                case 2:
                    if (((x + y) / 4) % 2 == 0 && shade < 1f) shade += 0.1f;
                    return Gray(shade, a);
                case 3: case 4: case 5: case 6: case 7:
                    return Gray(GlyphAt(DigitGlyph(slot - 2), x, y, 3) ? 0.2f : shade, a);
                case 8:
                {
                    // bomba + fitil + kıvılcım
                    float d = Mathf.Sqrt((fx - 14f) * (fx - 14f) + (fy - 13f) * (fy - 13f));
                    if (d < 7.5f) return Gray(d < 3f && fx < 13f && fy > 14f ? 0.55f : 0.22f, a);
                    if (Mathf.Abs((fx - 19f) - (fy - 19f)) < 1.4f && fx > 18f && fx < 24f) return Gray(0.3f, a);
                    if (Mathf.Sqrt((fx - 25.5f) * (fx - 25.5f) + (fy - 25.5f) * (fy - 25.5f)) < 2.6f) return Gray(1f, a);
                    return Gray(shade, a);
                }
                case 9:
                    return Gray(GlyphAt(GX, x + 6, y, 2) || GlyphAt(G2, x - 6, y, 2) ? 0.98f : shade * 0.85f, a);
                case 10:
                {
                    // anahtar: halka + sap + diş
                    float d = Mathf.Sqrt((fx - 10f) * (fx - 10f) + (fy - 16f) * (fy - 16f));
                    bool k = (d < 5.5f && d > 2.5f) || (fx > 14f && fx < 27f && fy > 14.5f && fy < 18f) ||
                             (fx > 21f && fx < 23.5f && fy > 10.5f && fy < 15f) || (fx > 25f && fx < 27f && fy > 11.5f && fy < 15f);
                    return Gray(k ? 0.18f : shade, a);
                }
                case 11:
                {
                    bool edge = x < 3 || x > 28 || y < 3 || y > 28;
                    bool bar = (x >= 8 && x <= 10) || (x >= 15 && x <= 17) || (x >= 22 && x <= 24);
                    return Gray(edge ? 0.55f : bar ? 0.6f : 1f, 1f);
                }
                case 12:
                {
                    // elmas: üstte düz, altta sivri
                    bool inGem = fy <= 22f && fy >= 4f && Mathf.Abs(fx - 16f) <= (fy >= 16f ? 13f - (fy - 16f) * 0.5f : (fy - 4f) * 13f / 12f);
                    if (!inGem) return Gray(0f, 0f);
                    bool topBand = fy > 16f;
                    bool facet = !topBand && Mathf.Abs(fx - 16f) < (fy - 4f) * 0.45f;
                    return Gray(topBand ? 1f : facet ? 0.92f : 0.74f, 1f);
                }
                case 13: case 14:
                {
                    float v = 0.95f + (fy > 24f ? 0.05f : 0f);
                    if (Mathf.Abs((fx - fy) - 6f) < 1.2f || Mathf.Abs((fx - fy) + 8f) < 0.8f) v = 1f;
                    if (slot == 14)
                    {
                        // çatlak: kırık bir çizgi
                        float cy = 16f + (fx < 10f ? (fx - 10f) * 0.6f : fx < 20f ? (fx - 10f) * -0.5f : -5f + (fx - 20f) * 0.7f);
                        if (Mathf.Abs(fy - cy) < 1.1f) v = 0.35f;
                    }
                    return Gray(v * 0.92f, a);
                }
                case 15:
                {
                    // hareketli: iki yana bakan oklar
                    float ay = Mathf.Abs(fy - 16f);
                    bool arrowL = fx > 4f && fx < 12f && ay < (fx - 4f) * 0.75f;
                    bool arrowR = fx > 20f && fx < 28f && ay < (28f - fx) * 0.75f;
                    bool bar = fx >= 11f && fx <= 21f && ay < 1.5f;
                    return Gray(arrowL || arrowR || bar ? 0.98f : shade * 0.82f, a);
                }
                case 16:
                {
                    // tampon: yuvarlak, parlak halka
                    float d = Mathf.Sqrt((fx - 16f) * (fx - 16f) + (fy - 16f) * (fy - 16f));
                    if (d > 15f) return Gray(0f, 0f);
                    float v = d > 12f ? 0.75f : d > 8.5f ? 1f : d > 5f ? 0.7f : 0.95f;
                    if (Mathf.Sqrt((fx - 12f) * (fx - 12f) + (fy - 21f) * (fy - 21f)) < 2.5f) v = 1f;
                    return Gray(v, Mathf.Clamp01(15f - d));
                }
                default:
                    return Gray(shade, a);
            }
        }

        // 5x7 harf dokusunda (x,y) noktası dolu mu? Harf karenin ortasına yerleşir.
        static bool GlyphAt(string[] gl, int x, int y, int scale)
        {
            int w = 5 * scale, h = 7 * scale;
            int ox = (32 - w) / 2, oy = (32 - h) / 2;
            int gx = (x - ox) / scale, gy = 6 - (y - oy) / scale;
            if (x < ox || y < oy || gx < 0 || gx > 4 || gy < 0 || gy > 6) return false;
            return gl[gy][gx] == '#';
        }

        static string[] DigitGlyph(int d) => d == 1 ? G1 : d == 2 ? G2 : d == 3 ? G3 : d == 4 ? G4 : G5;

        public static Texture2D RoundRect(int w, int h, float rad)
        {
            var t = New(w, h);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float a = RoundAlpha(x + 0.5f, y + 0.5f, 0f, 0f, w, h, rad);
                byte v = (byte)(y < 5 ? 200 : 255);
                px[y * w + x] = new Color32(v, v, v, (byte)(a * 255f));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static readonly string[] GPlus = { ".....", "..#..", "..#..", "#####", "..#..", "..#..", "....." };
        static readonly string[] G3 = { "####.", "....#", "....#", ".###.", "....#", "....#", "####." };
        static readonly string[] G1 = { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." };
        static readonly string[] GX = { ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "....." };
        static readonly string[] G0 = { ".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###." };
        static readonly string[] G2 = { ".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####" };
        static readonly string[] G4 = { "...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#." };
        static readonly string[] G5 = { "#####", "#....", "####.", "....#", "....#", "#...#", ".###." };
        static readonly string[] GLt = { "...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#." };
        static readonly string[] GGt = { ".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#..." };
        static readonly string[] GFire = { "..#..", ".##..", ".###.", "####.", "#####", "#####", ".###." };
        static readonly string[] GShield = { "#####", "#####", "#####", "#####", ".###.", ".###.", "..#.." };
        static readonly string[] GSlow = { "#####", "#...#", ".#.#.", "..#..", ".###.", "#####", "#####" };

        // Kapsül: daire + koyu yazı ("+3" ya da "x3"). Renk SpriteRenderer.color ile verilir.
        public static Texture2D Capsule(string text)
        {
            const int S = 64, Scale = 4;
            var t = New(S, S);
            var px = new Color32[S * S];
            float c = (S - 1) * 0.5f, r = S * 0.5f - 1f;
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255f);
                byte v = d > r - 4f ? (byte)255 : (byte)225;
                px[y * S + x] = new Color32(v, v, v, a);
            }
            int glyphs = text.Length, w = glyphs * 5 * Scale + (glyphs - 1) * Scale;
            int x0 = (S - w) / 2, y0 = (S - 7 * Scale) / 2;
            for (int gi = 0; gi < glyphs; gi++)
            {
                string[] gl = Glyph(text[gi]);
                for (int row = 0; row < 7; row++)
                for (int col = 0; col < 5; col++)
                {
                    if (gl[row][col] != '#') continue;
                    for (int sy = 0; sy < Scale; sy++)
                    for (int sx = 0; sx < Scale; sx++)
                    {
                        int px0 = x0 + gi * 6 * Scale + col * Scale + sx;
                        int py0 = y0 + (6 - row) * Scale + sy;
                        int i = py0 * S + px0;
                        px[i] = new Color32(30, 30, 40, px[i].a);
                    }
                }
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }
        static string[] Glyph(char ch)
        {
            switch (ch)
            {
                case '+': return GPlus;
                case '0': return G0;
                case '1': return G1;
                case '2': return G2;
                case '3': return G3;
                case '4': return G4;
                case '5': return G5;
                case '<': return GLt;
                case '>': return GGt;
                case 'F': return GFire;
                case 'S': return GShield;
                case 'H': return GSlow;
                default: return GX;
            }
        }

        // "+1" yazısı: beyaz harf, koyu kenar. Renk SpriteRenderer.color ile.
        public static Texture2D FloatText(string text)
        {
            const int Scale = 3, Pad = 2;
            int w = text.Length * 6 * Scale - Scale + Pad * 2, h = 7 * Scale + Pad * 2;
            var t = New(w, h);
            var mask = new bool[w * h];
            for (int gi = 0; gi < text.Length; gi++)
            {
                var gl = Glyph(text[gi]);
                for (int row = 0; row < 7; row++)
                for (int col = 0; col < 5; col++)
                {
                    if (gl[row][col] != '#') continue;
                    for (int sy = 0; sy < Scale; sy++)
                    for (int sx = 0; sx < Scale; sx++)
                        mask[(Pad + (6 - row) * Scale + sy) * w + Pad + gi * 6 * Scale + col * Scale + sx] = true;
                }
            }
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                if (mask[y * w + x]) { px[y * w + x] = new Color32(255, 255, 255, 255); continue; }
                bool edge = false;
                for (int dy = -2; dy <= 2 && !edge; dy++)
                for (int dx = -2; dx <= 2 && !edge; dx++)
                {
                    int xx = x + dx, yy = y + dy;
                    if (xx >= 0 && yy >= 0 && xx < w && yy < h && mask[yy * w + xx]) edge = true;
                }
                px[y * w + x] = edge ? new Color32(11, 18, 48, 200) : new Color32(0, 0, 0, 0);
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        // Top izi: kuyruktan (u=0) başa (u=1) artan saydamlık.
        public static Texture2D Trail()
        {
            const int W = 32, H = 8;
            var t = New(W, H);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float u = x / (W - 1f), v = Mathf.Abs(y / (H - 1f) - 0.5f) * 2f;
                float a = u * u * Mathf.Sqrt(Mathf.Clamp01(1f - v));
                px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        // Altın para: daire + içte koyu halka. Renk köşe rengiyle verilir.
        public static Texture2D Coin(int s)
        {
            var t = New(s, s);
            var px = new Color32[s * s];
            float c = (s - 1) * 0.5f, r = s * 0.5f - 1f;
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255f);
                byte v = (d > r * 0.62f && d < r * 0.78f) ? (byte)190 : (y > c ? (byte)255 : (byte)230);
                px[y * s + x] = new Color32(v, v, v, a);
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        // Arayüz için düz beyaz yuvarlak köşeli kare (9 dilim olarak kullanılır).
        public static Texture2D RoundRectFlat(int s, float rad)
        {
            var t = New(s, s);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float a = RoundAlpha(x + 0.5f, y + 0.5f, 0f, 0f, s, s, rad);
                px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        // Beş köşeli tombul yıldız; kenarlar 4x4 örnekle yumuşatılır.
        public static Texture2D Star(int s)
        {
            var t = New(s, s);
            var px = new Color32[s * s];
            var vx = new float[10];
            var vy = new float[10];
            float c = s * 0.5f, R = s * 0.48f, r = R * 0.5f, shift = -0.095f * R;
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI / 5f;
                float rr = i % 2 == 0 ? R : r;
                vx[i] = c + Mathf.Cos(a) * rr;
                vy[i] = c + Mathf.Sin(a) * rr + shift;
            }
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                int n = 0;
                for (int sy = 0; sy < 4; sy++)
                for (int sx = 0; sx < 4; sx++)
                    if (Inside(x + (sx + 0.5f) * 0.25f, y + (sy + 0.5f) * 0.25f, vx, vy)) n++;
                px[y * s + x] = new Color32(255, 255, 255, (byte)(n * 255 / 16));
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static bool Inside(float x, float y, float[] vx, float[] vy)
        {
            bool inside = false;
            for (int i = 0, j = vx.Length - 1; i < vx.Length; j = i++)
                if ((vy[i] > y) != (vy[j] > y) && x < (vx[j] - vx[i]) * (y - vy[i]) / (vy[j] - vy[i]) + vx[i])
                    inside = !inside;
            return inside;
        }

        public static Texture2D Square(int s)
        {
            var t = New(s, s);
            var px = new Color32[s * s];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 255);
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }
    }
}
