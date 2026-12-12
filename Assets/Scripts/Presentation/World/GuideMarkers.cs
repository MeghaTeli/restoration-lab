// Assets/Scripts/Presentation/World/GuideMarkers.cs
// In-world guidance (Day 23): a trail of glowing lights on the floor from the player to the next station, a
// pulsing ring under that station and a gold arrow bobbing above it. Drawn in the world, not on the HUD, so it
// reads as part of the museum. Hud tells it where to point; Autopilot uses the same target.
// The sprites are generated here (soft dot, floor ring, arrow), so nothing needs importing.
using System.Collections.Generic;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class GuideMarkers : MonoBehaviour
    {
        public static GuideMarkers I { get; private set; }
        /// <summary>Where the golden trail leads right now (null: nowhere). The guide bot follows it.</summary>
        public static Station Target => I != null ? I._target : null;
        static readonly Color Glow = new Color(1f, 0.82f, 0.32f);

        const int MaxDots = 40;
        readonly List<SpriteRenderer> _dots = new List<SpriteRenderer>();
        readonly List<Vector3> _path = new List<Vector3>();
        SpriteRenderer _ring, _arrow;
        Station _target;
        float _repath;
        static Sprite _dot, _ringSprite, _arrowSprite;

        public static GuideMarkers Ensure()
        {
            if (I != null) return I;
            I = FindFirstObjectByType<GuideMarkers>();
            if (I == null) I = new GameObject("Guide Markers").AddComponent<GuideMarkers>();
            return I;
        }

        void Awake()
        {
            I = this;
            // Unity's null check, not ??: with domain reload off (Enter Play Mode options) these statics outlive the
            // play session but their textures are destroyed when it ends, and ?? keeps the dead ones - so the golden
            // trail showed only on the first Play after a recompile (playtest: "where is the golden light?")
            if (_dot == null) _dot = MakeDot();
            if (_ringSprite == null) _ringSprite = MakeRing();
            if (_arrowSprite == null) _arrowSprite = MakeArrow();
            var unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            var mat = unlit != null ? new Material(unlit) : null;     // glow ignores the hall lighting
            for (int i = 0; i < MaxDots; i++) _dots.Add(Make("Trail " + i, _dot, "Floor", 30000, mat));
            _ring = Make("Target Ring", _ringSprite, "Floor", 30001, mat);
            _arrow = Make("Target Arrow", _arrowSprite, "World", 32000, mat);
            Point(null);
        }

        SpriteRenderer Make(string n, Sprite s, string layer, int order, Material mat)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s; sr.sortingLayerName = layer; sr.sortingOrder = order;
            if (mat != null) sr.sharedMaterial = mat;
            sr.enabled = false;
            return sr;
        }

        /// <summary>Point at a station, or null to hide everything.</summary>
        public void Point(Station target)
        {
            if (target != _target) _repath = 0f;
            _target = target;
            if (target == null)
            {
                foreach (var d in _dots) d.enabled = false;
                _ring.enabled = _arrow.enabled = false;
            }
        }

        void Update()
        {
            if (_target == null || Game.I == null) return;
            var player = PlayerController.I;
            // trail: re-planned 4 times a second along the same grid the people walk on
            _repath -= Time.unscaledDeltaTime;
            if (_repath <= 0f && player != null)
            {
                _repath = 0.25f;
                _path.Clear();
                var p = player.transform.position;
                var from = IsoMath.WorldToCell(p.x, p.y);
                var stand = _target.StandCell(from);
                var cells = GridPath.Find(Game.I.Layout.Walkable(), from, stand);
                if (cells != null)
                    for (int i = 1; i < cells.Count; i++)
                    {
                        // two lights per cell: one at the centre, one halfway to the next
                        var a = IsoMath.CellCenter(cells[i - 1].c, cells[i - 1].r); var b = IsoMath.CellCenter(cells[i].c, cells[i].r);
                        if (i > 1) _path.Add(new Vector3((a.X + b.X) / 2, (a.Y + b.Y) / 2, 0));
                        _path.Add(new Vector3(b.X, b.Y, 0));
                    }
            }
            float t = Time.unscaledTime;
            for (int i = 0; i < _dots.Count; i++)
            {
                var d = _dots[i];
                d.enabled = i < _path.Count;
                if (!d.enabled) continue;
                d.transform.position = _path[i];
                // a wave of light travels towards the target
                float wave = 0.5f + 0.5f * Mathf.Sin(i * 0.7f - t * 6f);
                float fadeIn = Mathf.Clamp01((i + 1) / 3f);
                d.color = new Color(Glow.r, Glow.g, Glow.b, (0.35f + 0.55f * wave) * fadeIn);
                d.transform.localScale = new Vector3(1f, 0.5f, 1f) * (0.16f + 0.06f * wave);
            }
            // ring on the floor at the station's front, arrow above its top
            var front = IsoMath.CellCenter(_target.c + _target.w - 1, _target.r + _target.h - 1);
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 4f);
            _ring.enabled = true;
            _ring.transform.position = new Vector3(front.X, front.Y, 0);
            _ring.transform.localScale = new Vector3(1f, 0.5f, 1f) * (0.9f + 0.15f * pulse) * Mathf.Max(_target.w, _target.h);
            _ring.color = new Color(Glow.r, Glow.g, Glow.b, 0.55f + 0.4f * pulse);
            _arrow.enabled = true;
            _arrow.transform.position = _target.Top + new Vector3(0, 0.35f + 0.12f * Mathf.Abs(Mathf.Sin(t * 3.2f)), 0);
            _arrow.transform.localScale = Vector3.one * 0.55f;
        }

        // ------------------------------------------------------------------ generated sprites (256 px = 1 unit)
        static Sprite MakeDot()
        {
            const int n = 64; var tex = NewTex(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float a = Mathf.Clamp01(1f - d); a = a * a * (3 - 2 * a);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            return Done(tex, 64);
        }

        static Sprite MakeRing()
        {
            const int n = 256; var tex = NewTex(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f)) / (n / 2f);
                float band = Mathf.Clamp01(1f - Mathf.Abs(d - 0.78f) / 0.12f);
                float inner = Mathf.Clamp01(1f - d / 0.8f) * 0.18f;          // faint fill inside the ring
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Max(band * band, inner)));
            }
            return Done(tex, 256);
        }

        static Sprite MakeArrow()
        {
            // a fat downward chevron with a dark outline, pointing at the station
            const int n = 128; var tex = NewTex(n);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = (x + 0.5f) / n - 0.5f, v = (y + 0.5f) / n;           // v: 0 bottom .. 1 top
                float head = (v < 0.55f) ? (Mathf.Abs(u) < (v * 0.8f) ? 1 : 0) : 0;   // triangle, tip at the bottom
                float shaft = (v >= 0.5f && v < 0.95f && Mathf.Abs(u) < 0.14f) ? 1 : 0;
                float inside = Mathf.Max(head, shaft);
                float headO = (v < 0.6f) ? (Mathf.Abs(u) < (v * 0.8f + 0.06f) && v > -0.02f ? 1 : 0) : 0;
                float shaftO = (v >= 0.45f && v < 1f && Mathf.Abs(u) < 0.2f) ? 1 : 0;
                float outline = Mathf.Max(headO, shaftO);
                var c = inside > 0 ? new Color(1f, 0.82f, 0.3f, 1f) : outline > 0 ? new Color(0.35f, 0.2f, 0.05f, 1f) : new Color(0, 0, 0, 0);
                tex.SetPixel(x, y, c);
            }
            return Done(tex, 256, new Vector2(0.5f, 0f));
        }

        static Texture2D NewTex(int n) => new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };

        static Sprite Done(Texture2D t, float ppu, Vector2? pivot = null)
        {
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot ?? new Vector2(0.5f, 0.5f), ppu);
        }
    }
}
