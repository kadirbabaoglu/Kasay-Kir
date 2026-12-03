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

        // 96x32: [0-31] tuğla, [32-63] düz duvar, [64-95] çizgili altın.
        public static Texture2D BrickAtlas()
        {
            const int W = 96, H = 32;
            var t = New(W, H);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                float fx = x + 0.5f, fy = y + 0.5f;
                Color32 col;
                if (x >= 32 && x < 64) col = new Color32(235, 235, 235, 255);
                else
                {
                    int ox = x < 32 ? 0 : 64;
                    float a = RoundAlpha(fx - ox, fy, 1f, 1f, 31f, 31f, 5f);
                    float shade = fy > 25f ? 1f : (fy < 7f ? 0.72f : 0.88f);
                    if (ox == 64 && ((x - ox + y) / 4) % 2 == 0 && shade < 1f) shade += 0.1f;
                    byte v = (byte)(shade * 255f);
                    col = new Color32(v, v, v, (byte)(a * 255f));
                }
                px[y * W + x] = col;
            }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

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
            static string[] Glyph(char ch) => ch == '+' ? GPlus : ch == '3' ? G3 : ch == '1' ? G1 : GX;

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
