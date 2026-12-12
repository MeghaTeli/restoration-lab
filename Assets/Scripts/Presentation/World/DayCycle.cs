// Assets/Scripts/Presentation/World/DayCycle.cs
// Morning, day, evening and night. One full day lasts 8 real minutes (faster with the autopilot's speed-up).
// The light goes from a pink-gold dawn to a bright noon, an orange evening and a deep blue night; at night the
// torches, braziers and candles burn brighter and the desert sky turns navy. The game starts in the morning.
// F7 skips to the next part of the day. HallRevival multiplies its own light (how restored the hall is) by this.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace RL.Presentation
{
    public class DayCycle : MonoBehaviour
    {
        public static DayCycle I { get; private set; }
        [Tooltip("Real seconds for a whole day")] public float dayLength = 480f;
        [Range(0, 1)] public float time = 0.18f;       // 0 = dawn, 0.45 = noon, 0.62 = evening, 0.85 = night

        // keyframes: time of day, light colour, brightness
        static readonly (float t, Color c, float b)[] Keys =
        {
            (0.00f, new Color(1.00f, 0.80f, 0.72f), 0.82f),   // dawn
            (0.15f, new Color(1.00f, 0.94f, 0.86f), 1.00f),   // morning
            (0.45f, new Color(1.00f, 1.00f, 0.97f), 1.06f),   // noon
            (0.60f, new Color(1.00f, 0.76f, 0.52f), 0.90f),   // evening
            (0.72f, new Color(0.70f, 0.58f, 0.78f), 0.72f),   // dusk
            (0.82f, new Color(0.45f, 0.52f, 0.82f), 0.58f),   // night: blue, but still playable
            (0.95f, new Color(0.45f, 0.52f, 0.82f), 0.58f),
            (1.00f, new Color(1.00f, 0.80f, 0.72f), 0.82f),
        };
        static readonly (float t, string name)[] Parts = { (0f, "Dawn"), (0.1f, "Morning"), (0.35f, "Midday"), (0.57f, "Evening"), (0.76f, "Night"), (0.97f, "Dawn") };

        public static Color Tint => I != null ? I._tint : Color.white;
        public static float Brightness => I != null ? I._bright : 1f;
        /// <summary>0 by day, 1 in the middle of the night.</summary>
        public static float Night => I != null ? I._night : 0f;
        /// <summary>true from "Night" until dawn: night tours run then (TourStation).</summary>
        public static bool IsNight => I != null && PartName(I.time) == "Night";
        /// <summary>Days since the game started (0 on the first), so things can happen once a night.</summary>
        public static int Day => I != null ? I._day : 0;
        int _day;

        Color _tint = Color.white; float _bright = 1f, _night;
        Camera _cam; Color _dayBg;
        readonly List<(Light2D l, float baseIntensity)> _flames = new List<(Light2D, float)>();
        Text _label; Image _icon; GameObject _pill;

        void Awake() => I = this;

        void Start()
        {
            _cam = Camera.main;
            if (_cam != null) _dayBg = _cam.backgroundColor;
            // every flame and candle in the hall (not the player's own light or the pedestal spotlights)
            foreach (var l in FindObjectsByType<Light2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (l.lightType == Light2D.LightType.Point && l.name == "Candle Light") _flames.Add((l, l.intensity));
        }

        void Update()
        {
            var k = Keyboard.current;
            // F8 is a testing shortcut: Editor and development builds only (#16), so players cannot skip to night
            // (it was F7 until the guide demo took that key)
            if (Debug.isDebugBuild && k != null && k.f8Key.wasPressedThisFrame) SkipToNextPart();
            float t = time + Time.deltaTime / Mathf.Max(10f, dayLength);
            if (t >= 1f) _day++;
            time = Mathf.Repeat(t, 1f);
            Sample(time, out _tint, out _bright);
            _night = Mathf.Clamp01(Mathf.InverseLerp(0.95f, 0.6f, _bright));
            foreach (var (l, b) in _flames) if (l != null) l.intensity = b * (1f + 1.1f * _night);
            if (_cam != null) _cam.backgroundColor = Color.Lerp(_dayBg, new Color(0.11f, 0.14f, 0.24f), _night);
            UpdatePill();
        }

        static void Sample(float t, out Color c, out float b)
        {
            for (int i = 0; i < Keys.Length - 1; i++)
            {
                if (t > Keys[i + 1].t) continue;
                float x = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Keys[i].t, Keys[i + 1].t, t));
                c = Color.Lerp(Keys[i].c, Keys[i + 1].c, x);
                b = Mathf.Lerp(Keys[i].b, Keys[i + 1].b, x);
                return;
            }
            c = Keys[0].c; b = Keys[0].b;
        }

        public static string PartName(float t)
        {
            string name = Parts[0].name;                 // a plain loop: this runs every frame (no LINQ garbage)
            foreach (var p in Parts) if (t >= p.t) name = p.name;
            return name;
        }

        void SkipToNextPart()
        {
            float[] starts = { 0.15f, 0.45f, 0.62f, 0.84f };
            time = starts.FirstOrDefault(s => s > time + 0.01f);
            if (time == 0f) { time = starts[0]; _day++; }
            if (Game.I != null) Game.I.Say(PartName(time) + " in the museum.");
        }

        void UpdatePill()
        {
            if (_pill == null && Hud.I != null && Hud.I.Root != null)
            {
                var bg = UIFactory.Panel(Hud.I.Root, "Time of day", Palette.Glass, "pill");
                bg.rectTransform.Box(1f, 1f, -24, -116, 220, 56);   // under the top-right buttons (Journal, Upgrades, Staff, Settings)
                bg.raycastTarget = false;
                _icon = UIFactory.Picture(bg.transform, "Icon", UIFactory.Icon("star"), Palette.Gold);
                _icon.rectTransform.Box(0f, 0.5f, 18, 0, 30, 30);
                _label = UIFactory.Label(bg.transform, "Text", "", 23, Color.white, UIFactory.Heading, TextAnchor.MiddleLeft);
                _label.rectTransform.Place(0, 0, 1, 1, 58, 0, 12, 0);
                _pill = bg.gameObject;
            }
            if (_pill == null) return;
            bool show = !Panels.IsOpen && !CaseSheet.IsOpen;      // never on top of the case sheet or a panel
            if (_pill.activeSelf != show) _pill.SetActive(show);
            _label.text = PartName(time);
            _icon.color = Color.Lerp(Palette.Gold, new Color(0.75f, 0.82f, 1f), _night);
        }
    }
}
