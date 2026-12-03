using System.Collections.Generic;
using UnityEngine;

namespace KasayiKir
{
    // Kırılan tuğladan düşen kapsüller. Raketle yakalanınca etkisi GameController'da uygulanır.
    public sealed class CapsuleSystem
    {
        // +3 ve x3 her dünyada; diğer güçler 2. dünyadan itibaren düşer.
        public enum Kind { Plus3, Times3, Multi, Wide, Fire, Shield, Slow }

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
        static readonly string[] Labels = { "+3", "x3", "20", "<>", "F", "S", "H" };
        static readonly Color32[] Colors =
        {
            new Color32(76, 195, 255, 255),   // +3 mavi
            new Color32(124, 227, 155, 255),  // x3 yeşil
            new Color32(255, 223, 94, 255),   // çoklu atış sarı
            new Color32(186, 160, 255, 255),  // geniş raket lila
            new Color32(255, 140, 60, 255),   // ateş topu turuncu
            new Color32(45, 212, 191, 255),   // kalkan turkuaz
            new Color32(255, 122, 217, 255),  // yavaş zaman pembe
        };
        readonly Sprite[] sprites;

        public int ActiveCount => active.Count;

        public CapsuleSystem(Transform parent, Material mat)
        {
            this.parent = parent;
            this.mat = mat;
            sprites = new Sprite[Labels.Length];
            for (int i = 0; i < Labels.Length; i++) sprites[i] = MakeSprite(ProcTex.Capsule(Labels[i]));
        }

        static Sprite MakeSprite(Texture2D t) =>
            Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width / (Radius * 2f), 0, SpriteMeshType.FullRect);

        public void Spawn(Vector2 p, Kind k)
        {
            if (active.Count >= MaxActive) return;
            var sr = pool.Count > 0 ? pool.Pop() : NewRenderer();
            sr.gameObject.SetActive(true);
            sr.sprite = sprites[(int)k];
            sr.color = Colors[(int)k];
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
