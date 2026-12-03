using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace KasayiKir
{
    // Geçici oyun içi arayüz (5. adımda asıl arayüzle değişecek): sayaçlar, kasa çubuğu, hız ölçümü.
    public sealed class Hud
    {
        readonly Font font;
        readonly Text topT, lostT, leftT, goldT, perfT, msgT, hintT;
        readonly RectTransform goldFill, btnRect;
        readonly GameObject msgPanel;
        float acc;
        int frames;

        public Hud(System.Action onStress)
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (EventSystem.current == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 2400);
            scaler.matchWidthOrHeight = 0.5f;

            var safe = NewRect("Guvenli", canvasGo.transform);
            Rect sa = Screen.safeArea;
            safe.anchorMin = new Vector2(sa.xMin / Screen.width, sa.yMin / Screen.height);
            safe.anchorMax = new Vector2(sa.xMax / Screen.width, sa.yMax / Screen.height);
            safe.offsetMin = Vector2.zero;
            safe.offsetMax = Vector2.zero;

            var white = Color.white;
            var tl = new Vector2(0f, 1f);
            topT = Label(safe, "Top", tl, new Vector2(40, -30), new Vector2(220, 140), 60, TextAnchor.UpperLeft, white);
            lostT = Label(safe, "Kayip", tl, new Vector2(270, -30), new Vector2(220, 140), 60, TextAnchor.UpperLeft, white);
            leftT = Label(safe, "KalanTugla", tl, new Vector2(500, -30), new Vector2(300, 140), 60, TextAnchor.UpperLeft, white);

            var btn = Box(safe, "HizTesti", new Vector2(1f, 1f), new Vector2(-30, -35), new Vector2(230, 120), new Color32(255, 200, 61, 255));
            btn.raycastTarget = true;
            btnRect = btn.rectTransform;
            btn.gameObject.AddComponent<Button>().onClick.AddListener(() => onStress());
            var bt = Label(btnRect, "Yazi", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(230, 120), 30, TextAnchor.MiddleCenter, new Color32(11, 18, 48, 255));
            bt.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            bt.text = "HIZ TESTİ\n+1000 top";

            var bar = Box(safe, "KasaCubugu", tl, new Vector2(40, -190), new Vector2(620, 26), new Color(1f, 1f, 1f, 0.09f));
            var fill = Box(bar.rectTransform, "Dolu", Vector2.zero, Vector2.zero, Vector2.zero, new Color32(255, 176, 0, 255));
            goldFill = fill.rectTransform;
            goldFill.anchorMin = Vector2.zero;
            goldFill.anchorMax = new Vector2(0f, 1f);
            goldFill.offsetMin = Vector2.zero;
            goldFill.offsetMax = Vector2.zero;
            goldT = Label(safe, "Altin", tl, new Vector2(680, -180), new Vector2(380, 50), 30, TextAnchor.UpperLeft, new Color32(255, 214, 107, 255));
            perfT = Label(safe, "Hiz", tl, new Vector2(40, -232), new Vector2(1000, 40), 28, TextAnchor.UpperLeft, new Color32(174, 184, 224, 255));

            hintT = Label(safe, "Ipucu", new Vector2(0.5f, 0f), new Vector2(0, 330), new Vector2(1000, 60), 36, TextAnchor.MiddleCenter, new Color32(200, 209, 244, 255));
            hintT.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            hintT.text = "Basılı tut, nişan al, bırak";

            var panel = Box(safe, "Mesaj", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(900, 520), new Color(0.02f, 0.04f, 0.11f, 0.9f));
            panel.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            msgPanel = panel.gameObject;
            msgT = Label(panel.rectTransform, "Yazi", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880, 500), 60, TextAnchor.MiddleCenter, white);
            msgT.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            msgPanel.SetActive(false);
        }

        public bool IsOverButton(Vector2 screenPos) =>
            RectTransformUtility.RectangleContainsScreenPoint(btnRect, screenPos, null);

        public void ShowMessage(string m)
        {
            msgPanel.SetActive(m != null);
            if (m != null) msgT.text = m;
        }

        public void ShowHint(bool on) => hintT.gameObject.SetActive(on);

        public void Tick(float dt, int balls, int lost, int left, int goldLeft, int goldTotal, double simMs)
        {
            frames++;
            acc += dt;
            if (acc < 0.25f) return;
            float fps = frames / acc;
            frames = 0;
            acc = 0f;
            topT.text = Counter("TOP", balls, "#FFFFFF");
            lostT.text = Counter("KAYIP", lost, "#FF8A7A");
            leftT.text = Counter("KALAN TUĞLA", left, "#FFE27A");
            goldT.text = Num(goldLeft) + " altın tuğla kaldı";
            goldFill.anchorMax = new Vector2(goldTotal == 0 ? 0f : (goldTotal - goldLeft) / (float)goldTotal, 1f);
            perfT.text = "FPS " + Mathf.RoundToInt(fps) + "   ·   top hesabı " +
                         simMs.ToString("0.00", CultureInfo.InvariantCulture) + " ms";
        }

        static string Counter(string label, int n, string color) =>
            "<size=28><color=#AEB8E0>" + label + "</color></size>\n<color=" + color + ">" + Num(n) + "</color>";

        public static string Num(int n)
        {
            string s = n.ToString(CultureInfo.InvariantCulture);
            if (s.Length <= 3) return s;
            var sb = new StringBuilder();
            int first = s.Length % 3;
            if (first > 0) sb.Append(s, 0, first);
            for (int i = first; i < s.Length; i += 3)
            {
                if (sb.Length > 0) sb.Append('.');
                sb.Append(s, i, 3);
            }
            return sb.ToString();
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        Text Label(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, int fontSize, TextAnchor align, Color color)
        {
            var rt = NewRect(name, parent);
            Place(rt, anchor, pos, size);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = fontSize;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = color;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static Image Box(Transform parent, string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color)
        {
            var rt = NewRect(name, parent);
            Place(rt, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
        }
    }
}
