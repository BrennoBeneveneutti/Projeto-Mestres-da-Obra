using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace MestreDaObra.Core
{
    /// <summary>Cria elementos de UI e sprites (quadrado, círculo, estrela) por código.</summary>
    public static class UIFactory
    {
        public static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        public static readonly Vector2 Top = new Vector2(0.5f, 1f);
        public static readonly Vector2 TopRight = new Vector2(1f, 1f);
        public static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        private static Sprite white, circle, star;
        private static Font font;

        public static Sprite White  => white  != null ? white  : (white  = Make(4,   (u, v) => true));
        public static Sprite Circle => circle != null ? circle : (circle = Make(128, (u, v) => (u - .5f) * (u - .5f) + (v - .5f) * (v - .5f) <= .25f));
        public static Sprite Star   => star   != null ? star   : (star   = MakeStar());

        public static Font Font
        {
            get
            {
                if (font == null)
                    font = Font.CreateDynamicFontFromOSFont(new[] { "Arial", "Roboto", "Helvetica", "sans-serif" }, 16);
                return font;
            }
        }

        public static RectTransform Rect(Transform parent, string name, Vector2 pos, Vector2 size,
                                         Vector2? anchor = null, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            Vector2 a = anchor ?? Center;
            rt.anchorMin = a; rt.anchorMax = a;
            rt.pivot = pivot ?? Center;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Img(Transform parent, string name, Color color, Vector2 pos, Vector2 size,
                                Sprite sprite = null, Vector2? anchor = null, Vector2? pivot = null)
        {
            var rt = Rect(parent, name, pos, size, anchor, pivot);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? sprite : White;
            img.color = color;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color,
                                 Vector2 pos, Vector2 box, Vector2? anchor = null,
                                 TextAnchor align = TextAnchor.MiddleCenter)
        {
            var rt = Rect(parent, name, pos, box, anchor);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.alignment = align;
            t.color = color;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0, 0, 0, 0.8f);
            o.effectDistance = new Vector2(3, -3);
            return t;
        }

        public static Button MakeButton(Transform parent, string name, string label, Vector2 pos, Vector2 size,
                                        Color color, UnityAction onClick, int fontSize = 48)
        {
            var img = Img(parent, name, color, pos, size);
            img.raycastTarget = true;
            Img(img.transform, "Shine", new Color(1, 1, 1, .2f), new Vector2(0, size.y * .22f), new Vector2(size.x - 16, size.y * .4f));
            var sh = img.gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0, 0, 0, .45f); sh.effectDistance = new Vector2(0, -8);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var cb = btn.colors; cb.pressedColor = new Color(.75f, .75f, .75f); btn.colors = cb;
            btn.onClick.AddListener(onClick);
            Label(img.transform, "Label", label, fontSize, Color.white, Vector2.zero, size);
            return btn;
        }

        public static Sprite VerticalGradient(Color top, Color bottom)
        {
            var tex = new Texture2D(2, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < 64; y++)
            {
                Color c = Color.Lerp(bottom, top, y / 63f);
                tex.SetPixel(0, y, c); tex.SetPixel(1, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 2, 64), new Vector2(.5f, .5f), 100f);
        }

        // ---------- sprites procedurais ----------
        private static Sprite Make(int n, Func<float, float, bool> inside)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = inside((x + .5f) / n, (y + .5f) / n)
                        ? new Color32(255, 255, 255, 255) : new Color32(255, 255, 255, 0);
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100f);
        }

        private static Sprite MakeStar()
        {
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI / 2f + i * Mathf.PI / 5f;
                float r = (i % 2 == 0) ? 0.48f : 0.19f;
                pts[i] = new Vector2(.5f + r * Mathf.Cos(a), .5f + r * Mathf.Sin(a));
            }
            return Make(128, (u, v) => InPoly(pts, u, v));
        }

        private static bool InPoly(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) &&
                    x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                    c = !c;
            return c;
        }
    }
}
