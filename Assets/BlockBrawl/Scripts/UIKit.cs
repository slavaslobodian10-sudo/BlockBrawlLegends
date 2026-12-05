using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockBrawl
{
    /// <summary>Small helpers to build uGUI from code: rounded panels, text, buttons, bars.</summary>
    public static class UIKit
    {
        public static Font font;
        public static Sprite round, white;

        public static void Init()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            round = MakeRound(64, 18);
            var t = new Texture2D(4, 4); var px = new Color[16]; for (int i = 0; i < 16; i++) px[i] = Color.white; t.SetPixels(px); t.Apply();
            white = Sprite.Create(t, new Rect(0, 0, 4, 4), new Vector2(.5f, .5f), 100);
        }

        static Sprite MakeRound(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radius, size - radius), cy = Mathf.Clamp(y + 0.5f, radius, size - radius);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    float a = Mathf.Clamp01(radius - d + 0.5f);
                    px[y * size + x] = new Color(1, 1, 1, a);
                }
            tex.SetPixels(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }

        public static RectTransform Node(Transform parent, string name = "UI")
        {
            var g = new GameObject(name, typeof(RectTransform));
            g.transform.SetParent(parent, false);
            return (RectTransform)g.transform;
        }

        public static RectTransform Stretch(RectTransform r, float l = 0, float b = 0, float rt = 0, float t = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(l, b); r.offsetMax = new Vector2(-rt, -t);
            return r;
        }

        /// <summary>Anchor + pivot at (ax, ay) of the parent, then position and size.</summary>
        public static RectTransform Place(RectTransform r, float ax, float ay, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(ax, ay);
            r.anchoredPosition = new Vector2(x, y);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        public static Image Panel(Transform parent, Color c, bool rounded = true, string name = "Panel")
        {
            var r = Node(parent, name);
            var img = r.gameObject.AddComponent<Image>();
            img.sprite = rounded ? round : white;
            img.type = rounded ? Image.Type.Sliced : Image.Type.Simple;
            img.color = c;
            return img;
        }

        public static Text Txt(Transform parent, string s, int size, Color c, TextAnchor anchor = TextAnchor.MiddleCenter, bool outline = true, FontStyle style = FontStyle.Bold)
        {
            var r = Node(parent, "Text");
            Stretch(r);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = anchor; t.fontStyle = style;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            t.supportRichText = true;
            if (outline)
            {
                var o = r.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.75f); o.effectDistance = new Vector2(2, -2);
                var sh = r.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.45f); sh.effectDistance = new Vector2(0, -4);
            }
            return t;
        }

        public static Button Btn(Transform parent, string label, Color c, Action onClick, int fontSize = 34)
        {
            var img = Panel(parent, c, true, "Button_" + label);
            var b = img.gameObject.AddComponent<Button>();
            var cb = b.colors;
            cb.normalColor = Color.white; cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f); cb.pressedColor = new Color(.8f, .8f, .8f);
            cb.selectedColor = Color.white; cb.disabledColor = new Color(.5f, .5f, .5f, .8f); cb.colorMultiplier = 1.2f;
            b.colors = cb;
            // darker bottom lip for a chunky 3D look
            var lip = Panel(img.transform, new Color(0, 0, 0, 0.25f), true, "Lip");
            lip.raycastTarget = false;
            var lr = lip.rectTransform; lr.anchorMin = new Vector2(0, 0); lr.anchorMax = new Vector2(1, 0); lr.pivot = new Vector2(.5f, 0); lr.sizeDelta = new Vector2(0, 10); lr.anchoredPosition = Vector2.zero;
            var t = Txt(img.transform, label, fontSize, Color.white);
            t.rectTransform.offsetMin = new Vector2(8, 4);
            t.rectTransform.offsetMax = new Vector2(-8, 0);
            b.onClick.AddListener(() => { AudioFx.Play("ui"); onClick?.Invoke(); });
            img.gameObject.AddComponent<UIHover>();
            return b;
        }

        public static Text Label(this Button b) => b.GetComponentInChildren<Text>();

        public static Bar MakeBar(Transform parent, Color bg, Color fill, bool vertical = false, bool trail = false)
        {
            var back = Panel(parent, bg, true, "Bar");
            var bar = back.gameObject.AddComponent<Bar>();
            bar.vertical = vertical;
            if (trail)
            {
                bar.trail = Panel(back.transform, new Color(1f, 1f, 1f, 0.85f), true, "Trail").rectTransform;
                Inset(bar.trail);
            }
            var f = Panel(back.transform, fill, true, "Fill");
            bar.fillImg = f;
            bar.fill = f.rectTransform;
            Inset(bar.fill);
            return bar;
        }

        static void Inset(RectTransform r) { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(4, 4); r.offsetMax = new Vector2(-4, -4); }
    }

    public class Bar : MonoBehaviour
    {
        public RectTransform fill, trail; public Image fillImg; public bool vertical;
        float value = 1f, trailValue = 1f;
        public void Set(float v)
        {
            v = Mathf.Clamp01(v);
            value = v;
            Apply(fill, v);
        }
        void Apply(RectTransform r, float v)
        {
            if (r == null) return;
            r.anchorMax = vertical ? new Vector2(1, v) : new Vector2(v, 1);
            r.gameObject.SetActive(v > 0.005f);
        }
        void Update()
        {
            if (trail == null) return;
            trailValue = trailValue < value ? value : Mathf.MoveTowards(trailValue, value, Time.unscaledDeltaTime * 0.6f);
            Apply(trail, trailValue);
        }
    }

    public class UIHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        float target = 1f; bool over;
        public float pulse; // >0 = pulse to attract attention
        public void OnPointerEnter(PointerEventData e) { over = true; target = 1.06f; AudioFx.Play("hover", 1f, 0.35f); }
        public void OnPointerExit(PointerEventData e) { over = false; target = 1f; }
        public void OnPointerDown(PointerEventData e) { target = 0.94f; }
        public void OnPointerUp(PointerEventData e) { target = over ? 1.06f : 1f; }
        void OnDisable() { target = 1f; transform.localScale = Vector3.one; }
        void Update()
        {
            float t = target + (pulse > 0 ? Mathf.Sin(Time.unscaledTime * 5f) * 0.04f * pulse : 0f);
            float s = Mathf.Lerp(transform.localScale.x, t, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
            transform.localScale = new Vector3(s, s, 1);
        }
    }
}
