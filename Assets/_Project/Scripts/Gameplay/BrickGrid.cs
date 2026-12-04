using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;

namespace KasayiKir
{
    // 40 x 60 tuğla ızgarası: veri (Cells, can, kullanım) + tek parça mesh. Satır 0 en üstte.
    public sealed class BrickGrid : IDisposable
    {
        public const int Cols = 40, Rows = 60;
        public const float Width = 10f;
        public const float CellSize = Width / Cols;
        public const byte Empty = 0, Normal = 1, Gold = 2, Wall = 3, Hard = 4, Explosive = 5,
                          Multiplier = 6, Key = 7, Door = 8, Diamond = 9, Ice = 10,
                          Mover = 11, Bumper = 12;
        public const int MultiplierUses = 20;
        public const int Slots = 18;   // atlas: 18 kare x 32 piksel
        // Hareketli sıra (7. dünya): bir satırdaki hareketli tuğlalar birlikte kayar, önü kapanınca geri döner.
        public const float MovePeriod = 0.5f;

        public NativeArray<byte> Cells;
        readonly byte[] hp;
        readonly byte[] uses;
        readonly sbyte[] rowDir = new sbyte[Rows];
        readonly short[] rowMovers = new short[Rows];
        int moversLeft;
        float moveAcc;
        public int BricksLeft { get; private set; }
        public int GoldLeft { get; private set; }
        public int GoldTotal { get; private set; }
        public int TypeMask { get; private set; }   // bölümde bulunan türler (bit = tür)
        public float Top { get; private set; }

        readonly Mesh mesh;
        readonly Vector3[] verts;
        readonly Vector2[] uvs;
        readonly Color32[] colors;
        bool dirtyVerts, dirtyLook;

        static readonly Color32 CNormal = new Color32(255, 223, 94, 255);
        static readonly Color32 CGold = new Color32(255, 176, 0, 255);
        static readonly Color32 CWall = new Color32(80, 91, 124, 255);
        static readonly Color32 CExplosive = new Color32(255, 77, 77, 255);
        static readonly Color32 CMultiplier = new Color32(168, 85, 247, 255);
        static readonly Color32 CKey = new Color32(45, 212, 191, 255);
        static readonly Color32 CDoor = new Color32(15, 118, 110, 255);
        static readonly Color32 CDiamond = new Color32(52, 211, 153, 255);
        static readonly Color32 CIce = new Color32(189, 231, 255, 255);
        static readonly Color32 CMover = new Color32(255, 150, 90, 255);
        static readonly Color32 CBumper = new Color32(255, 122, 217, 255);
        static readonly Color32[] CHard =
        {
            new Color32(180, 187, 204, 255), new Color32(180, 187, 204, 255), new Color32(160, 168, 188, 255),
            new Color32(140, 149, 171, 255), new Color32(120, 130, 154, 255), new Color32(100, 111, 137, 255)
        };

        public BrickGrid(Mesh mesh)
        {
            this.mesh = mesh;
            int n = Cols * Rows;
            Cells = new NativeArray<byte>(n, Allocator.Persistent);
            hp = new byte[n];
            uses = new byte[n];
            verts = new Vector3[n * 4];
            uvs = new Vector2[n * 4];
            colors = new Color32[n * 4];
            var idx = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int v = i * 4, t = i * 6;
                idx[t] = v; idx[t + 1] = v + 1; idx[t + 2] = v + 2;
                idx[t + 3] = v; idx[t + 4] = v + 2; idx[t + 5] = v + 3;
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            mesh.SetIndices(idx, MeshTopology.Triangles, 0, false);
        }

        public static bool IsBreakable(byte k) =>
            k == Normal || k == Gold || k == Hard || k == Explosive || k == Key || k == Diamond || k == Ice || k == Mover;

        // Bölüm verisi yokken kullanılan deneme kasası.
        public void LoadTestVault(float top)
        {
            Top = top;
            for (int i = 0; i < Cells.Length; i++) { Cells[i] = Empty; hp[i] = 1; uses[i] = 0; }

            for (int r = 2; r <= 30; r++)
            for (int c = 2; c <= 37; c++)
            {
                byte k;
                if (r == 2 || r == 30 || c == 2 || c == 37)
                {
                    bool open = (r == 30 && c >= 17 && c <= 22) || ((c == 2 || c == 37) && r >= 5 && r <= 7);
                    k = open ? Empty : Wall;
                }
                else
                {
                    float dr = r - 15.5f, dc = c - 19.5f;
                    float d = Mathf.Sqrt(dr * dr + dc * dc);
                    bool gap = Mathf.Abs(dr) < 1f || Mathf.Abs(dc) < 1f;
                    if (d < 1.2f || (d >= 3.6f && d <= 4.5f && !gap)) k = Wall;
                    else if (d <= 6.6f) k = Gold;
                    else k = Normal;
                }
                Cells[r * Cols + c] = k;
            }
            Finish();
        }

        // Bölüm PNG'sinden kurar. Tanınmayan renkli piksel sayısını döner.
        public int LoadFromTexture(Texture2D tex, float top)
        {
            Top = top;
            int unknown = 0;
            var px = tex.GetPixels32();
            int w = tex.width, h = tex.height;
            for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Cols; c++)
            {
                int i = r * Cols + c;
                byte k = Empty, life = 0;
                if (c < w && r < h) k = LevelPalette.Match(px[(h - 1 - r) * w + c], out life, ref unknown);
                Cells[i] = k;
                hp[i] = life;
                uses[i] = (byte)(k == Multiplier ? MultiplierUses : 0);
            }
            Finish();
            return unknown;
        }

        void Finish()
        {
            int bricks = 0, gold = 0, mask = 0;
            moversLeft = 0; moveAcc = 0f;
            for (int r = 0; r < Rows; r++) { rowMovers[r] = 0; rowDir[r] = (sbyte)(r % 2 == 0 ? 1 : -1); }
            for (int i = 0; i < Cells.Length; i++)
            {
                byte k = Cells[i];
                if (k == Mover) { rowMovers[i / Cols]++; moversLeft++; }
                if (IsBreakable(k)) bricks++;
                if (k == Gold) gold++;
                if (k != Empty) mask |= 1 << k;
                if (hp[i] == 0 && IsBreakable(k)) hp[i] = 1;
                WriteQuad(i);
            }
            BricksLeft = bricks; GoldLeft = gold; GoldTotal = gold; TypeMask = mask;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            dirtyVerts = dirtyLook = false;
        }

        // Topun vuruşu. Kırılmayan türlerde Empty döner. Sert/buz tuğla canı bitmeden kırılmaz
        // (ateş topu hepsini tek vuruşta kırar).
        public byte Hit(int i, bool fire, out bool broke)
        {
            broke = false;
            byte k = Cells[i];
            if (!IsBreakable(k)) return Empty;
            if ((k == Hard || k == Ice) && !fire && hp[i] > 1)
            {
                hp[i]--;
                WriteQuad(i);
                dirtyLook = true;
                return k;
            }
            Remove(i);
            broke = true;
            return k;
        }

        // Patlamada çevredeki tuğla canına bakılmadan kırılır.
        public byte ForceBreak(int i)
        {
            byte k = Cells[i];
            if (!IsBreakable(k)) return Empty;
            Remove(i);
            return k;
        }

        void Remove(int i)
        {
            byte k = Cells[i];
            Cells[i] = Empty;
            BricksLeft--;
            if (k == Gold) GoldLeft--;
            if (k == Mover) { rowMovers[i / Cols]--; moversLeft--; }
            WriteQuad(i);
            dirtyVerts = true;
        }

        // Anahtar kırılınca bütün kilitli kapılar açılır.
        public int OpenDoors(List<int> opened)
        {
            opened.Clear();
            for (int i = 0; i < Cells.Length; i++)
            {
                if (Cells[i] != Door) continue;
                Cells[i] = Empty;
                WriteQuad(i);
                opened.Add(i);
            }
            if (opened.Count > 0) dirtyVerts = true;
            return opened.Count;
        }

        // Çoğaltandan bir top geçti. Hakkı bitince söner (true döner).
        public bool UseMultiplier(int i)
        {
            if (Cells[i] != Multiplier || uses[i] == 0) return false;
            uses[i]--;
            if (uses[i] > 0)
            {
                WriteQuad(i);
                dirtyLook = true;
                return false;
            }
            Cells[i] = Empty;
            WriteQuad(i);
            dirtyVerts = true;
            return true;
        }

        public int Uses(int i) => uses[i];

        // Hareketli sıralar: her MovePeriod'da satırdaki bütün hareketli tuğlalar birlikte bir hücre kayar.
        // Önlerinden biri duvara, başka bir tuğlaya ya da kenara dayanırsa satır o adımda kaymaz, yön değiştirir.
        public void TickMovers(float dt)
        {
            if (moversLeft <= 0) return;
            moveAcc += dt;
            while (moveAcc >= MovePeriod)
            {
                moveAcc -= MovePeriod;
                for (int r = 0; r < Rows; r++) if (rowMovers[r] > 0) StepRow(r);
            }
        }

        void StepRow(int r)
        {
            int d = rowDir[r], b = r * Cols;
            for (int c = 0; c < Cols; c++)
            {
                if (Cells[b + c] != Mover) continue;
                int t = c + d;
                if (t < 0 || t >= Cols || (Cells[b + t] != Empty && Cells[b + t] != Mover)) { rowDir[r] = (sbyte)-d; return; }
            }
            int c0 = d > 0 ? Cols - 1 : 0, c1 = d > 0 ? -1 : Cols;
            for (int c = c0; c != c1; c -= d)
            {
                if (Cells[b + c] != Mover) continue;
                Cells[b + c + d] = Mover; hp[b + c + d] = 1;
                Cells[b + c] = Empty;
                WriteQuad(b + c + d); WriteQuad(b + c);
            }
            dirtyVerts = dirtyLook = true;
        }

        public void Upload()
        {
            if (dirtyVerts) mesh.vertices = verts;
            if (dirtyLook) { mesh.uv = uvs; mesh.colors32 = colors; }
            dirtyVerts = dirtyLook = false;
        }

        void WriteQuad(int i)
        {
            byte k = Cells[i];
            int v = i * 4;
            if (k == Empty)
            {
                verts[v] = verts[v + 1] = verts[v + 2] = verts[v + 3] = Vector3.zero;
                return;
            }
            int col = i % Cols, row = i / Cols;
            float x0 = col * CellSize, x1 = x0 + CellSize;
            float y1 = Top - row * CellSize, y0 = y1 - CellSize;
            Color32 c;
            int slot;
            float inset = 0.07f;
            switch (k)
            {
                case Wall: c = CWall; slot = 1; inset = 0f; break;
                case Door: c = CDoor; slot = 11; inset = 0f; break;
                case Gold: c = CGold; slot = 2; break;
                case Hard: c = CHard[Mathf.Clamp(hp[i], 1, 5)]; slot = 2 + Mathf.Clamp(hp[i], 1, 5); break;
                case Explosive: c = CExplosive; slot = 8; break;
                case Multiplier:
                    c = CMultiplier;
                    c.a = (byte)(130 + 125 * uses[i] / MultiplierUses);
                    slot = 9; break;
                case Key: c = CKey; slot = 10; break;
                case Diamond: c = CDiamond; slot = 12; inset = 0.04f; break;
                case Ice: c = CIce; slot = hp[i] > 1 ? 13 : 14; break;
                case Mover: c = CMover; slot = 15; break;
                case Bumper: c = CBumper; slot = 16; inset = 0.02f; break;
                default: c = CNormal; slot = 0; break;
            }
            if (inset > 0f)
            {
                float g = CellSize * inset;
                x0 += g; x1 -= g; y0 += g; y1 -= g;
            }
            float u0 = (slot * 32 + 1f) / (Slots * 32f), u1 = (slot * 32 + 31f) / (Slots * 32f);
            verts[v] = new Vector3(x0, y0, 0f);
            verts[v + 1] = new Vector3(x0, y1, 0f);
            verts[v + 2] = new Vector3(x1, y1, 0f);
            verts[v + 3] = new Vector3(x1, y0, 0f);
            uvs[v] = new Vector2(u0, 1f / 32f);
            uvs[v + 1] = new Vector2(u0, 31f / 32f);
            uvs[v + 2] = new Vector2(u1, 31f / 32f);
            uvs[v + 3] = new Vector2(u1, 1f / 32f);
            colors[v] = colors[v + 1] = colors[v + 2] = colors[v + 3] = c;
        }

        public static Color32 ColorOf(byte k)
        {
            switch (k)
            {
                case Gold: return CGold;
                case Hard: return CHard[3];
                case Explosive: return CExplosive;
                case Multiplier: return CMultiplier;
                case Key: return CKey;
                case Door: return CDoor;
                case Diamond: return CDiamond;
                case Ice: return CIce;
                case Mover: return CMover;
                case Bumper: return CBumper;
                default: return CNormal;
            }
        }

        public void Dispose()
        {
            if (Cells.IsCreated) Cells.Dispose();
        }
    }
}
