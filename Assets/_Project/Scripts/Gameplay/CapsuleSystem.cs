using System.Collections.Generic;
using UnityEngine;

namespace KasayiKir
{
    // Kırılan tuğladan düşen kapsüller. Raketle yakalanınca etkisi GameController'da uygulanır.
    public sealed class CapsuleSystem
    {
        public enum Kind { Plus3, Times3 }

        struct Cap
        {
            public Kind kind;
            public Vector2 pos;
            public SpriteRenderer sr;
        }

        public const float Radius = 0.3f;
        const float FallSpeed = 3.2f;
        public const int MaxActive = 6;

        readonly List<Cap> active = new List<Cap>();
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
        readonly Transform parent;
        readonly Material mat;
        readonly Sprite plus3, times3;
        static readonly Color32 Cyan = new Color32(76, 195, 255, 255);
        static readonly Color32 Green = new Color32(124, 227, 155, 255);

        public int ActiveCount => active.Count;

        public CapsuleSystem(Transform parent, Material mat)
        {
            this.parent = parent;
            this.mat = mat;
            plus3 = MakeSprite(ProcTex.Capsule("+3"));
            times3 = MakeSprite(ProcTex.Capsule("x3"));
        }

        static Sprite MakeSprite(Texture2D t) =>
            Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width / (Radius * 2f));

        public void Spawn(Vector2 p, Kind k)
        {
            if (active.Count >= MaxActive) return;
            var sr = pool.Count > 0 ? pool.Pop() : NewRenderer();
            sr.gameObject.SetActive(true);
            sr.sprite = k == Kind.Plus3 ? plus3 : times3;
            sr.color = k == Kind.Plus3 ? Cyan : Green;
            sr.transform.position = p;
            active.Add(new Cap { kind = k, pos = p, sr = sr });
        }

        public void Tick(float dt, float paddleX, float paddleTop, float paddleHalf, System.Action<Kind, Vector2> onCatch)
        {
            for (int i = active.Count - 1; i >= 0; i--)
            {
                var c = active[i];
                c.pos.y -= FallSpeed * dt;
                c.sr.transform.position = c.pos;
                bool caught = c.pos.y - Radius <= paddleTop && c.pos.y + Radius >= paddleTop - 0.35f &&
                              Mathf.Abs(c.pos.x - paddleX) <= paddleHalf + Radius * 0.6f;
                if (caught || c.pos.y < -Radius)
                {
                    Release(c.sr);
                    active.RemoveAt(i);
                    if (caught) onCatch(c.kind, c.pos);
                    continue;
                }
                active[i] = c;
            }
        }

        public void Clear()
        {
            foreach (var c in active) Release(c.sr);
            active.Clear();
        }

        SpriteRenderer NewRenderer()
        {
            var go = new GameObject("Kapsul");
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = mat;
            sr.sortingOrder = 9;
            return sr;
        }

        void Release(SpriteRenderer sr)
        {
            sr.gameObject.SetActive(false);
            pool.Push(sr);
        }
    }
}
