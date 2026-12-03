using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;

namespace KasayiKir
{
    // Bir karede bütün topları ilerletir. Izgara yalnız okunur; çarpılan hücreler Hits'e yazılır,
    // kırma işi ana iş parçacığında yapılır. Her top 2-4 küçük adımda ilerler, tuğladan kaçmaz.
    [BurstCompile]
    public struct BallStepJob : IJobParallelFor
    {
        public NativeArray<float2> Pos;
        public NativeArray<float2> Vel;
        public NativeArray<byte> Lost;
        [ReadOnly] public NativeArray<byte> Cells;
        public NativeQueue<int>.ParallelWriter Hits;

        public float Dt, Speed, Radius, Cell, GridTop, Width, CeilingY;
        public float PaddleX, PaddleTop, PaddleHalf, LoseY, MaxBounce;
        public float ShieldY;   // kalkan kapalıyken ekranın çok altında
        public int Cols, Rows, Substeps;

        int CellAt(float x, float y)
        {
            int cx = (int)math.floor(x / Cell);
            int r = (int)math.floor((GridTop - y) / Cell);
            if (cx < 0 || cx >= Cols || r < 0 || r >= Rows) return -1;
            return r * Cols + cx;
        }

        public void Execute(int i)
        {
            float2 p = Pos[i];
            float2 v = math.normalizesafe(Vel[i], new float2(0f, 1f)) * Speed;
            float h = Dt / Substeps;

            for (int s = 0; s < Substeps; s++)
            {
                // Yatay
                float nx = p.x + v.x * h;
                int c = CellAt(nx + math.sign(v.x) * Radius, p.y);
                if (c >= 0 && Cells[c] != 0) { v.x = -v.x; Hits.Enqueue(c); }
                else p.x = nx;
                if (p.x < Radius) { p.x = Radius; v.x = math.abs(v.x); }
                else if (p.x > Width - Radius) { p.x = Width - Radius; v.x = -math.abs(v.x); }

                // Dikey
                float ny = p.y + v.y * h;
                c = CellAt(p.x, ny + math.sign(v.y) * Radius);
                if (c >= 0 && Cells[c] != 0) { v.y = -v.y; Hits.Enqueue(c); }
                else if (v.y < 0f && p.y - Radius >= PaddleTop && ny - Radius < PaddleTop &&
                         math.abs(p.x - PaddleX) <= PaddleHalf + Radius)
                {
                    // Raketin neresine çarptıysa o açıyla geri gider.
                    float t = math.clamp((p.x - PaddleX) / PaddleHalf, -1f, 1f);
                    float a = t * MaxBounce;
                    v = new float2(math.sin(a), math.cos(a)) * Speed;
                    p.y = PaddleTop + Radius;
                }
                else if (v.y < 0f && p.y - Radius >= ShieldY && ny - Radius < ShieldY)
                {
                    v.y = -v.y;
                    p.y = ShieldY + Radius;
                }
                else p.y = ny;

                if (p.y > CeilingY - Radius) { p.y = CeilingY - Radius; v.y = -math.abs(v.y); }
                if (p.y < LoseY) { Lost[i] = 1; break; }
            }

            // Yatay sekip duran top olmasın.
            float minVy = Speed * 0.2f;
            if (math.abs(v.y) < minVy)
            {
                v.y = v.y < 0f ? -minVy : minVy;
                v = math.normalize(v) * Speed;
            }
            Pos[i] = p;
            Vel[i] = v;
        }
    }

    // Topları tek mesh'e yazar (tek çizim komutu).
    [BurstCompile]
    public struct BallMeshJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float2> Pos;
        [NativeDisableParallelForRestriction] public NativeArray<float3> Verts;
        public int Count;
        public float Half;

        public void Execute(int i)
        {
            int v = i * 4;
            if (i < Count)
            {
                float2 p = Pos[i];
                Verts[v] = new float3(p.x - Half, p.y - Half, 0f);
                Verts[v + 1] = new float3(p.x - Half, p.y + Half, 0f);
                Verts[v + 2] = new float3(p.x + Half, p.y + Half, 0f);
                Verts[v + 3] = new float3(p.x + Half, p.y - Half, 0f);
            }
            else
            {
                Verts[v] = float3.zero; Verts[v + 1] = float3.zero;
                Verts[v + 2] = float3.zero; Verts[v + 3] = float3.zero;
            }
        }
    }

    // Topların arkasındaki kısa, soluk iz: hız yönünde uzanan bir dörtgen.
    [BurstCompile]
    public struct TrailMeshJob : IJobParallelFor
    {
        [ReadOnly] public NativeArray<float2> Pos;
        [ReadOnly] public NativeArray<float2> Vel;
        [NativeDisableParallelForRestriction] public NativeArray<float3> Verts;
        public int Count;
        public float HalfWidth, MaxLength, LengthPerSpeed;

        public void Execute(int i)
        {
            int v = i * 4;
            if (i >= Count)
            {
                Verts[v] = float3.zero; Verts[v + 1] = float3.zero;
                Verts[v + 2] = float3.zero; Verts[v + 3] = float3.zero;
                return;
            }
            float2 vel = Vel[i];
            float sp = math.length(vel);
            float2 dir = sp > 1e-4f ? vel / sp : new float2(0f, 1f);
            float len = math.min(MaxLength, sp * LengthPerSpeed);
            float2 head = Pos[i];
            float2 tail = head - dir * len;
            float2 n = new float2(-dir.y, dir.x) * HalfWidth;
            Verts[v] = new float3(tail - n, 0f);
            Verts[v + 1] = new float3(tail + n, 0f);
            Verts[v + 2] = new float3(head + n, 0f);
            Verts[v + 3] = new float3(head - n, 0f);
        }
    }
}
