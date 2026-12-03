using UnityEngine;
using UnityEngine.Rendering;

namespace KasayiKir
{
    // Tek mesh'le çizilen basit parçacıklar: tuğla kırıntıları, fışkıran paralar,
    // sayaca uçan paralar (mode 1: eğri üzerinde hedefe gider).
    public sealed class ParticleLayer
    {
        readonly int max;
        int count, prevCount, homing;
        readonly Vector2[] p, v, p0, p1, p2;
        readonly float[] life, maxLife, size;
        readonly Color32[] col;
        readonly byte[] mode;
        readonly Vector3[] verts;
        readonly Color32[] vcols;
        readonly Mesh mesh;

        public float Gravity = 14f;
        public System.Action OnArrive;
        public int Count => count;
        public int HomingCount => homing;

        public ParticleLayer(string name, Transform parent, Material mat, int max, int sortingOrder)
        {
            this.max = max;
            p = new Vector2[max]; v = new Vector2[max];
            p0 = new Vector2[max]; p1 = new Vector2[max]; p2 = new Vector2[max];
            life = new float[max]; maxLife = new float[max]; size = new float[max];
            col = new Color32[max]; mode = new byte[max];
            verts = new Vector3[max * 4];
            vcols = new Color32[max * 4];
            var uvs = new Vector2[max * 4];
            var idx = new int[max * 6];
            for (int i = 0; i < max; i++)
            {
                int q = i * 4, t = i * 6;
                uvs[q] = new Vector2(0f, 0f); uvs[q + 1] = new Vector2(0f, 1f);
                uvs[q + 2] = new Vector2(1f, 1f); uvs[q + 3] = new Vector2(1f, 0f);
                idx[t] = q; idx[t + 1] = q + 1; idx[t + 2] = q + 2;
                idx[t + 3] = q; idx[t + 4] = q + 2; idx[t + 5] = q + 3;
            }
            mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.colors32 = vcols;
            mesh.SetIndices(idx, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(new Vector3(5f, 50f, 0f), new Vector3(200f, 200f, 10f));

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.sortingOrder = sortingOrder;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        public void Burst(Vector2 at, Vector2 velocity, float sz, float lifeTime, Color32 c)
        {
            if (count >= max) return;
            int i = count++;
            p[i] = at; v[i] = velocity; size[i] = sz;
            life[i] = maxLife[i] = lifeTime; col[i] = c; mode[i] = 0;
        }

        public void Home(Vector2 from, Vector2 ctrl, Vector2 to, float sz, float duration, Color32 c)
        {
            if (count >= max) return;
            int i = count++;
            p[i] = from; p0[i] = from; p1[i] = ctrl; p2[i] = to; size[i] = sz;
            life[i] = maxLife[i] = duration; col[i] = c; mode[i] = 1;
            homing++;
        }

        public void Clear()
        {
            count = 0;
            homing = 0;
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < count;)
            {
                life[i] -= dt;
                if (life[i] <= 0f)
                {
                    if (mode[i] == 1) { homing--; OnArrive?.Invoke(); }
                    count--;
                    p[i] = p[count]; v[i] = v[count]; p0[i] = p0[count]; p1[i] = p1[count]; p2[i] = p2[count];
                    life[i] = life[count]; maxLife[i] = maxLife[count]; size[i] = size[count];
                    col[i] = col[count]; mode[i] = mode[count];
                    continue;
                }
                if (mode[i] == 0)
                {
                    v[i].y -= Gravity * dt;
                    p[i] += v[i] * dt;
                }
                else
                {
                    float t = 1f - life[i] / maxLife[i];
                    t = t * t;
                    float u = 1f - t;
                    p[i] = u * u * p0[i] + 2f * u * t * p1[i] + t * t * p2[i];
                }
                i++;
            }

            if (count == 0 && prevCount == 0) return;
            for (int i = 0; i < count; i++)
            {
                float h = size[i] * 0.5f;
                float a = mode[i] == 1 ? 1f : Mathf.Clamp01(life[i] / maxLife[i] * 1.6f);
                var c = col[i];
                c.a = (byte)(c.a * a);
                int q = i * 4;
                float x = p[i].x, y = p[i].y;
                verts[q] = new Vector3(x - h, y - h, 0f);
                verts[q + 1] = new Vector3(x - h, y + h, 0f);
                verts[q + 2] = new Vector3(x + h, y + h, 0f);
                verts[q + 3] = new Vector3(x + h, y - h, 0f);
                vcols[q] = vcols[q + 1] = vcols[q + 2] = vcols[q + 3] = c;
            }
            for (int i = count; i < prevCount; i++)
            {
                int q = i * 4;
                verts[q] = verts[q + 1] = verts[q + 2] = verts[q + 3] = Vector3.zero;
            }
            prevCount = count;
            mesh.vertices = verts;
            mesh.colors32 = vcols;
        }
    }
}
