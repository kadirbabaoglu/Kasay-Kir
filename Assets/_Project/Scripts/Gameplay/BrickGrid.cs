using System;
using Unity.Collections;
using UnityEngine;

namespace KasayiKir
{
    // 40 x 60 tuğla ızgarası: veri (Cells) + tek parça mesh. Satır 0 en üstte.
    public sealed class BrickGrid : IDisposable
    {
        public const int Cols = 40, Rows = 60;
        public const float Width = 10f;
        public const float CellSize = Width / Cols;
        public const byte Empty = 0, Normal = 1, Gold = 2, Wall = 3;

        public NativeArray<byte> Cells;
        public int BricksLeft { get; private set; }
        public int GoldLeft { get; private set; }
        public int GoldTotal { get; private set; }
        public float Top { get; private set; }

        readonly Mesh mesh;
        readonly Vector3[] verts;
        readonly Vector2[] uvs;
        readonly Color32[] colors;
        bool dirty;

        static readonly Color32 CNormal = new Color32(255, 223, 94, 255);
        static readonly Color32 CGold = new Color32(255, 176, 0, 255);
        static readonly Color32 CWall = new Color32(80, 91, 124, 255);

        public BrickGrid(Mesh mesh)
        {
            this.mesh = mesh;
            int n = Cols * Rows;
            Cells = new NativeArray<byte>(n, Allocator.Persistent);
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

        // 2. adım için kodla kurulan deneme kasası (3. adımda PNG'den okunacak).
        public void LoadTestVault(float top)
        {
            Top = top;
            for (int i = 0; i < Cells.Length; i++) Cells[i] = Empty;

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

            for (int s = 0; s <= 12; s++)
            {
                int row = (31 + s) * Cols;
                Cells[row + 16 - s] = Wall; Cells[row + 15 - s] = Wall;
                Cells[row + 23 + s] = Wall; Cells[row + 24 + s] = Wall;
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
                byte k = Empty;
                if (c < w && r < h) k = LevelPalette.Match(px[(h - 1 - r) * w + c], ref unknown);
                Cells[r * Cols + c] = k;
            }
            Finish();
            return unknown;
        }

        void Finish()
        {
            int bricks = 0, gold = 0;
            for (int i = 0; i < Cells.Length; i++)
            {
                byte k = Cells[i];
                if (k == Normal || k == Gold) bricks++;
                if (k == Gold) gold++;
                WriteQuad(i, k);
            }
            BricksLeft = bricks; GoldLeft = gold; GoldTotal = gold;
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors32 = colors;
            dirty = false;
        }

        // Kırılırsa kırılan türü, kırılmazsa Empty döner.
        public byte Break(int i)
        {
            byte k = Cells[i];
            if (k != Normal && k != Gold) return Empty;
            Cells[i] = Empty;
            BricksLeft--;
            if (k == Gold) GoldLeft--;
            WriteQuad(i, Empty);
            dirty = true;
            return k;
        }

        public void Upload()
        {
            if (!dirty) return;
            mesh.vertices = verts;
            dirty = false;
        }

        void WriteQuad(int i, byte k)
        {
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
            float u0, u1;
            if (k == Wall) { c = CWall; u0 = 33f / 96f; u1 = 63f / 96f; }
            else
            {
                float g = CellSize * 0.07f;
                x0 += g; x1 -= g; y0 += g; y1 -= g;
                if (k == Gold) { c = CGold; u0 = 65f / 96f; u1 = 95f / 96f; }
                else { c = CNormal; u0 = 1f / 96f; u1 = 31f / 96f; }
            }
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

        public void Dispose()
        {
            if (Cells.IsCreated) Cells.Dispose();
        }
    }
}
