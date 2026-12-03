using System.Collections.Generic;
using UnityEngine;

namespace KasayiKir
{
    // Yukarı süzülüp kaybolan "+1" yazıları.
    public sealed class FloatTextPool
    {
        struct Item { public SpriteRenderer sr; public float t; public Vector2 start; }

        const float Life = 0.6f, Rise = 0.55f;
        readonly List<Item> items = new List<Item>();
        int next;

        public FloatTextPool(Transform parent, Material mat, string text, int size)
        {
            var tex = ProcTex.FloatText(text);
            var sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.height / 0.34f);
            for (int i = 0; i < size; i++)
            {
                var go = new GameObject("Arti1");
                go.transform.SetParent(parent, false);
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sharedMaterial = mat;
                sr.sortingOrder = 12;
                go.SetActive(false);
                items.Add(new Item { sr = sr, t = Life });
            }
        }

        public void Spawn(Vector2 at)
        {
            int i = next;
            next = (next + 1) % items.Count;
            var it = items[i];
            it.t = 0f;
            it.start = at;
            it.sr.transform.position = at;
            it.sr.color = Color.white;
            it.sr.gameObject.SetActive(true);
            items[i] = it;
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                if (it.t >= Life) continue;
                it.t += dt;
                if (it.t >= Life) { it.sr.gameObject.SetActive(false); items[i] = it; continue; }
                float k = it.t / Life;
                it.sr.transform.position = it.start + new Vector2(0f, Rise * k);
                it.sr.color = new Color(1f, 1f, 1f, 1f - k * k);
                items[i] = it;
            }
        }

        public void Clear()
        {
            for (int i = 0; i < items.Count; i++)
            {
                var it = items[i];
                it.t = Life;
                it.sr.gameObject.SetActive(false);
                items[i] = it;
            }
        }
    }
}
