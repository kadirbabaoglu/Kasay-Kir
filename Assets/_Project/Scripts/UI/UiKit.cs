using System;
using UnityEngine;
using UnityEngine.UI;

namespace KasayiKir
{
    // Arayüzü kodla kuran küçük yardımcılar (uGUI). Renkler demo ekranlarla aynı.
    public static class UiKit
    {
        public static readonly Color32 Navy = new Color32(11, 18, 48, 255);
        public static readonly Color32 NavyDeep = new Color32(6, 10, 28, 255);
        public static readonly Color32 PanelBg = new Color32(22, 29, 62, 255);
        public static readonly Color32 Card = new Color32(255, 255, 255, 20);
        public static readonly Color32 Gold = new Color32(255, 200, 61, 255);
        public static readonly Color32 GoldText = new Color32(255, 214, 107, 255);
        public static readonly Color32 Ink = new Color32(36, 24, 0, 255);
        public static readonly Color32 Cyan = new Color32(76, 195, 255, 255);
        public static readonly Color32 Muted = new Color32(174, 184, 224, 255);
        public static readonly Color32 Coral = new Color32(255, 138, 122, 255);
        public static readonly Color32 Green = new Color32(124, 227, 155, 255);
        public static readonly Color32 White = new Color32(255, 255, 255, 255);
        public static readonly Color32 Dim = new Color32(255, 255, 255, 40);

        public static Font Bold, Medium;
        public static Sprite Round, Circle, Coin, Star, Solid;

        // Editörde "alan yeniden yükleme" kapalıyken Play'ler arasında statik alanlar kalır ama
        // kodla yapılan şekiller Play bitince silinir. Her Play başında sıfırlanır.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Bold = Medium = null;
            Round = Circle = Coin = Star = Solid = null;
        }

        public static void Init()
        {
            if (Bold != null && Round != null && Circle != null) return;
            var builtin = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Bold = Resources.Load<Font>("Fonts/Poppins-Bold");
            if (Bold == null) Bold = builtin;
            Medium = Resources.Load<Font>("Fonts/Poppins-Medium");
            if (Medium == null) Medium = Bold;
            Round = Sliced(ProcTex.RoundRectFlat(96, 30f), 32);
            Circle = Plain(ProcTex.Circle(64));
            Coin = Plain(ProcTex.Coin(64));
            Star = Plain(ProcTex.Star(96));
            Solid = Plain(ProcTex.Square(4));
        }

        static Sprite Sliced(Texture2D t, int border) =>
            Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));

        static Sprite Plain(Texture2D t) =>
            Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        public static RectTransform Fill(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        // anchor: (0..1, 0..1); pos ve size referans çözünürlükte (1080 genişlik).
        public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        // Üst ortaya göre yerleştirme: y aşağı doğru pozitif verilir.
        public static RectTransform Top(RectTransform rt, float x, float y, float w, float h) =>
            Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(x, -y), new Vector2(w, h));

        public static UnityEngine.UI.Image Img(Transform parent, string name, Color color, Sprite sprite = null, float corner = 1f)
        {
            var rt = Rect(parent, name);
            var img = rt.gameObject.AddComponent<UnityEngine.UI.Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = false;
            if (sprite == Round)
            {
                img.type = UnityEngine.UI.Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = corner;
            }
            return img;
        }

        public static UnityEngine.UI.Text Txt(Transform parent, string name, string text, int size, Color color,
            TextAnchor align = TextAnchor.MiddleCenter, bool bold = true)
        {
            var rt = Rect(parent, name);
            var t = rt.gameObject.AddComponent<UnityEngine.UI.Text>();
            t.font = bold ? Bold : Medium;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = text;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            if (Loc.Extended && size >= 28)
            {
                // Uzun çevirilerde yazı kutusuna sığsın diye küçülür (en çok %55'ine).
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                t.resizeTextForBestFit = true;
                t.resizeTextMaxSize = size;
                t.resizeTextMinSize = Mathf.Max(18, Mathf.RoundToInt(size * 0.55f));
            }
            return t;
        }

        public static UnityEngine.UI.Button Btn(Transform parent, string name, string label, int fontSize, Color bg, Color fg,
            Action onClick, float corner = 1f)
        {
            var img = Img(parent, name, bg, Round, corner);
            img.raycastTarget = true;
            var b = img.gameObject.AddComponent<UnityEngine.UI.Button>();
            var cb = b.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1f, 1f, 1f, 0.35f);
            b.colors = cb;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            if (label != null)
            {
                var t = Txt(img.transform, "Yazi", label, fontSize, fg);
                Fill(t.rectTransform);
            }
            return b;
        }

        public static UnityEngine.UI.Text Label(UnityEngine.UI.Button b) => b.GetComponentInChildren<UnityEngine.UI.Text>();

        public static void Shadow(Graphic g, Color c, Vector2 offset)
        {
            var s = g.gameObject.AddComponent<UnityEngine.UI.Shadow>();
            s.effectColor = c;
            s.effectDistance = offset;
        }

        // Altın simgesi + miktar (sağ üst köşe).
        public static UnityEngine.UI.Text CoinPill(Transform parent, Vector2 anchoredFromTopRight)
        {
            var bg = Img(parent, "Altin", new Color32(255, 255, 255, 22), Round, 0.5f);
            Place(bg.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), anchoredFromTopRight, new Vector2(300, 100));
            var icon = Img(bg.transform, "Simge", Gold, Coin);
            Place(icon.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(16, 0), new Vector2(68, 68));
            var t = Txt(bg.transform, "Miktar", "0", 46, GoldText, TextAnchor.MiddleLeft);
            Place(t.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(100, 2), new Vector2(190, 90));
            return t;
        }
    }
}
