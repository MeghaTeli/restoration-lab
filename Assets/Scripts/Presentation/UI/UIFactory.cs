// Assets/Scripts/Presentation/UI/UIFactory.cs
// Small helpers that build uGUI objects in code, so no UI prefab has to be wired by hand.
// Fonts: Assets/Resources/Fonts/*.ttf. Sprites: Assets/Resources/UI/*.png (made by Tools/art/make_art.py).
using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace RL.Presentation
{
    public static class UIFactory
    {
        static Font _heading, _body, _serif;
        public static Font Heading => _heading ??= LoadFont("Fonts/Fredoka-SemiBold");
        public static Font Body => _body ??= LoadFont("Fonts/Nunito-Regular");
        public static Font Serif => _serif ??= LoadFont("Fonts/Lora-Regular");

        static Font LoadFont(string path)
        {
            var f = Resources.Load<Font>(path);
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static Sprite UISprite(string name) => Resources.Load<Sprite>("UI/" + name);
        public static Sprite Icon(string name) => UISprite("icon_" + name);

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            go.layer = LayerMask.NameToLayer("UI");
            return (RectTransform)go.transform;
        }

        /// <summary>Anchor helper: anchors (minX, minY, maxX, maxY) in 0..1, then offsets in reference pixels.</summary>
        public static RectTransform Place(this RectTransform rt, float minX, float minY, float maxX, float maxY,
                                          float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            rt.anchorMin = new Vector2(minX, minY); rt.anchorMax = new Vector2(maxX, maxY);
            rt.offsetMin = new Vector2(left, bottom); rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        /// <summary>Fixed size box anchored at one point (pivot = anchor).</summary>
        public static RectTransform Box(this RectTransform rt, float ax, float ay, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(ax, ay);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            return rt;
        }

        public static Image Panel(Transform parent, string name, Color color, string sprite = "panel")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite != null ? UISprite(sprite) : null;
            img.type = Image.Type.Sliced;
            img.color = color;
            return img;
        }

        public static Image Picture(Transform parent, string name, Sprite sprite, Color color)
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite; img.color = color; img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        public static Text Label(Transform parent, string name, string text, int size, Color color, Font font = null,
                                 TextAnchor align = TextAnchor.MiddleLeft)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font ?? Body; t.fontSize = size; t.color = color; t.text = text; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false;
            return t;
        }

        public static Button MakeButton(Transform parent, string name, string label, Color bg, Color fg, UnityAction onClick, int size = 34)
        {
            var img = Panel(parent, name, bg, "button");
            var b = img.gameObject.AddComponent<Button>();
            var colors = b.colors; colors.pressedColor = new Color(0.85f, 0.85f, 0.85f); colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            b.colors = colors;
            b.onClick.AddListener(() => { AudioManager.Play("ui_tap"); onClick?.Invoke(); });
            var t = Label(img.transform, "Label", label, size, fg, Heading, TextAnchor.MiddleCenter);
            t.rectTransform.Place(0, 0, 1, 1, 12, 8, 12, 4);
            return b;
        }

        public static Button IconButton(Transform parent, string name, string icon, string caption, UnityAction onClick)
        {
            var b = MakeButton(parent, name, "", Palette.Cream, Palette.Ink, onClick);
            var pic = Picture(b.transform, "Icon", Icon(icon), Palette.Muted);
            pic.rectTransform.Place(0.2f, 0.36f, 0.8f, 0.9f);
            var t = Label(b.transform, "Caption", caption, 22, Palette.Muted, Heading, TextAnchor.MiddleCenter);
            t.rectTransform.Place(0, 0.04f, 1, 0.36f);
            return b;
        }

        public static void SetText(this Button b, string text)
        {
            var t = b.GetComponentInChildren<Text>();
            if (t != null) t.text = text;
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        public static string Coins(long n) => n.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
