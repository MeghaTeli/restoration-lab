// Assets/Scripts/Presentation/UI/Clouds.cs
// Thought clouds above people in the hall: a collector's wish (the piece's picture, with a bar for how long they
// will still wait) and visitors' reactions (a heart at a display they love, a frown at litter, an angry face when
// the museum is closed for cleaning). Drawn on the HUD canvas just above the station bubbles, following the
// person's head. Art: Resources/UI/cloud.png and react_*.png (Tools/art/make_bubbles.py).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RL.Presentation
{
    public class Clouds : MonoBehaviour
    {
        public enum Mood { Heart, Happy, Wow, Frown, Angry, Coin }

        static Clouds _i;
        const float Head = 1.25f;                        // world units above the feet

        class Cloud
        {
            public Transform who; public RectTransform rt; public Image icon; public Image bar, barBg;
            public float until; public Func<float> fill; public float born;
        }
        readonly Dictionary<object, Cloud> _held = new Dictionary<object, Cloud>();
        readonly List<Cloud> _timed = new List<Cloud>();
        RectTransform _layer;
        Sprite _cloud;

        static Clouds I
        {
            get
            {
                if (_i == null && Hud.I != null && Hud.I.Root != null) _i = Hud.I.gameObject.AddComponent<Clouds>();
                return _i;
            }
        }

        public static Sprite MoodSprite(Mood m) => UIFactory.UISprite("react_" + m.ToString().ToLowerInvariant());

        /// <summary>A reaction for a few seconds (replaces this person's previous one).</summary>
        public static void Show(Transform who, Mood mood, float seconds = 2.5f)
        {
            var i = I; if (i == null || who == null) return;
            i._timed.RemoveAll(c => { if (c.who != who) return false; if (c.rt != null) Destroy(c.rt.gameObject); return true; });
            var cl = i.Make(who, MoodSprite(mood), null);
            cl.until = Time.time + seconds;
            i._timed.Add(cl);
        }

        /// <summary>A cloud that stays until Release(key): a collector's wish. fill (0..1) draws a patience bar.</summary>
        public static void Hold(object key, Transform who, Sprite icon, Func<float> fill = null)
        {
            var i = I; if (i == null || who == null) return;
            Release(key);
            i._held[key] = i.Make(who, icon, fill);
        }

        public static void Release(object key)
        {
            if (_i == null || key == null || !_i._held.TryGetValue(key, out var c)) return;
            if (c.rt != null) Destroy(c.rt.gameObject);
            _i._held.Remove(key);
        }

        Cloud Make(Transform who, Sprite icon, Func<float> fill)
        {
            if (_layer == null)
            {
                _layer = UIFactory.Rect("Clouds", Hud.I.Root).Place(0, 0, 1, 1);
                var bubbles = Hud.I.Root.Find("Bubbles");
                if (bubbles != null) _layer.SetSiblingIndex(bubbles.GetSiblingIndex() + 1);
                _cloud = UIFactory.UISprite("cloud");
            }
            var bg = UIFactory.Picture(_layer, "Cloud", _cloud, Color.white);
            bg.raycastTarget = false;
            bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bg.rectTransform.pivot = new Vector2(0.25f, 0f);   // the trailing puffs point down at the head
            bg.rectTransform.sizeDelta = new Vector2(118, 103);
            var pic = UIFactory.Picture(bg.transform, "Icon", icon, Color.white);
            pic.raycastTarget = false; pic.preserveAspect = true;
            pic.rectTransform.Place(0.27f, 0.33f, 0.73f, 0.88f);
            var cl = new Cloud { who = who, rt = bg.rectTransform, icon = pic, fill = fill, born = Time.time };
            if (fill != null)
            {
                cl.barBg = UIFactory.Panel(bg.transform, "Patience", new Color(0, 0, 0, 0.25f), "pill");
                cl.barBg.raycastTarget = false;
                cl.barBg.rectTransform.Place(0.24f, 0.22f, 0.76f, 0.30f);
                cl.bar = UIFactory.Panel(cl.barBg.transform, "Left", Palette.Teal, "pill");
                cl.bar.raycastTarget = false;
                cl.bar.rectTransform.Place(0, 0, 1, 1);
            }
            Follow(cl);
            return cl;
        }

        void LateUpdate()
        {
            for (int k = _timed.Count - 1; k >= 0; k--)
            {
                var c = _timed[k];
                if (c.who == null || Time.time >= c.until) { if (c.rt != null) Destroy(c.rt.gameObject); _timed.RemoveAt(k); continue; }
                Follow(c);
            }
            List<object> gone = null;
            foreach (var kv in _held)
            {
                if (kv.Value.who == null) { (gone ??= new List<object>()).Add(kv.Key); continue; }
                Follow(kv.Value);
                if (kv.Value.fill != null && kv.Value.bar != null)
                {
                    float f = Mathf.Clamp01(kv.Value.fill());
                    kv.Value.bar.rectTransform.anchorMax = new Vector2(f, 1f);
                    kv.Value.bar.color = f > 0.5f ? Palette.Teal : f > 0.2f ? Palette.Gold : Palette.Red;
                }
            }
            if (gone != null) foreach (var key in gone) Release(key);
        }

        void Follow(Cloud c)
        {
            var cam = Camera.main;
            if (cam == null || c.rt == null) return;
            var sp = cam.WorldToScreenPoint(c.who.position + new Vector3(0.08f, Head, 0f));
            Vector2 local = default;
            bool show = sp.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(Hud.I.Root, sp, null, out local);
            c.rt.gameObject.SetActive(show && !Panels.IsOpen && !CaseSheet.IsOpen);
            if (!show) return;
            float age = Time.time - c.born;
            float pop = age < 0.18f ? Mathf.Lerp(0.4f, 1.08f, age / 0.18f) : age < 0.28f ? Mathf.Lerp(1.08f, 1f, (age - 0.18f) / 0.1f) : 1f;
            c.rt.localScale = Vector3.one * pop;
            c.rt.anchoredPosition = local + new Vector2(0, Mathf.Sin((Time.time + c.born) * 2.4f) * 2.5f);
        }

        void OnDestroy() { if (_i == this) _i = null; }
    }
}
