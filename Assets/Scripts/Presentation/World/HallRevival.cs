// Assets/Scripts/Presentation/World/HallRevival.cs
// The hall comes back to life as you restore it. Its "revival stage" is the number of artifacts on display
// (0-8). At stage 0 the hall is dim and dusty, with rubble on the floor and its furnishings missing; each display
// clears rubble, brings back furnishings (carpets, banners, torches, palms, the sarcophagus, obelisks, urns) with
// a little pop, lights more flames and warms the light, until the finished hall glows at stage 8.
// The scene is saved in its finished state, so the Scene view in edit mode shows the whole hall; this component
// only dresses it down at Play, from the save. Items are tagged by SceneBuilder with RevivalItem.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class HallRevival : MonoBehaviour
    {
        public Light2D globalLight;
        [Tooltip("Global light at stage 0: dim and dusty")] public Color dimColor = new Color(0.88f, 0.88f, 0.9f);
        public float dimIntensity = 0.72f;      // not darker: the desert outside shares this light and must stay bright
        [Tooltip("Global light when the hall is finished: warm and golden")] public Color fullColor = new Color(1f, 0.93f, 0.8f);
        public float fullIntensity = 0.95f;
        public const int MaxStage = 8;

        static readonly string[] StageLines =
        {
            null,
            "The red carpets are back down. The hall is waking up.",
            "Banners raised and the first torches lit!",
            "Palms and benches return: visitors can rest now.",
            "The braziers burn again. Look how the hall glows.",
            "The great sarcophagus is back on show.",
            "The obelisks stand tall once more.",
            "Urns and vases back in place. Nearly there!",
            "Hall I is fully restored. It has never looked better!",
        };

        List<RevivalItem> _items;
        int _stage = -1;
        float _lightT, _lightFrom, _lightTo;

        void Start()
        {
            _items = FindObjectsByType<RevivalItem>(FindObjectsInactive.Include, FindObjectsSortMode.None).ToList();
            if (globalLight == null) globalLight = FindObjectsByType<Light2D>(FindObjectsSortMode.None).FirstOrDefault(l => l.lightType == Light2D.LightType.Global);
            Apply(Stage(), animate: false);
            Game.I.Changed += OnChanged;
            if (DayCycle.I == null) gameObject.AddComponent<DayCycle>();     // morning, day, evening, night
        }

        void OnDestroy() { if (Game.I != null) Game.I.Changed -= OnChanged; }

        static int Stage() => Mathf.Clamp(Game.I.Save.displayed.Count, 0, MaxStage);

        void OnChanged()
        {
            int s = Stage();
            if (s != _stage) Apply(s, animate: s > _stage && _stage >= 0);
        }

        void Apply(int stage, bool animate)
        {
            int before = _stage;
            _stage = stage;
            foreach (var it in _items)
            {
                bool on = stage >= it.stage;
                bool wasOn = before >= it.stage;
                if (animate && on && !wasOn) StartCoroutine(Reveal(it));
                else it.Show(on);
            }
            _lightFrom = _stage < 0 || !animate ? Level(stage) : Level(before);
            _lightTo = Level(stage);
            _lightT = animate ? 0f : 1f;
            if (animate && stage < StageLines.Length && StageLines[stage] != null)
            {
                Game.I.Say(StageLines[stage]);
                AudioManager.Play("unlock");
            }
        }

        static float Level(int stage) => Mathf.Clamp01(stage / (float)MaxStage);

        void Update()
        {
            if (globalLight == null) return;
            _lightT = Mathf.Min(1f, _lightT + Time.unscaledDeltaTime / 2.5f);   // unscaled: also during a lesson pause     // the light warms over 2.5 s
            float k = Mathf.Lerp(_lightFrom, _lightTo, Mathf.SmoothStep(0, 1, _lightT));
            // how restored the hall is, times the time of day
            globalLight.intensity = Mathf.Lerp(dimIntensity, fullIntensity, k) * DayCycle.Brightness;
            globalLight.color = Color.Lerp(dimColor, fullColor, k) * DayCycle.Tint;
        }

        /// <summary>Rubble shrinks away, then the piece pops up in its place.</summary>
        IEnumerator Reveal(RevivalItem it)
        {
            yield return new WaitForSecondsRealtime(Random.Range(0f, 0.6f));
            if (it.kind == RevivalItem.Kind.Clear)
            {
                var s1 = it.BaseScale;
                for (float t = 0; t < 0.4f; t += Time.unscaledDeltaTime) { it.transform.localScale = s1 * (1f - t / 0.4f); yield return null; }
                it.Show(true); it.transform.localScale = s1;
                yield break;
            }
            if (it.kind == RevivalItem.Kind.Light) { it.Show(true); yield break; }
            if (it.standIn != null && it.standIn.activeSelf)
            {
                var s0 = it.standIn.transform.localScale;
                for (float t = 0; t < 0.3f; t += Time.unscaledDeltaTime) { it.standIn.transform.localScale = s0 * (1f - t / 0.3f); yield return null; }
                it.standIn.transform.localScale = s0;
            }
            it.Show(true);
            var tr = it.transform; var full = it.BaseScale;
            for (float t = 0; t < 0.45f; t += Time.unscaledDeltaTime)
            {
                float x = t / 0.45f;
                float pop = x < 0.7f ? Mathf.Lerp(0f, 1.12f, x / 0.7f) : Mathf.Lerp(1.12f, 1f, (x - 0.7f) / 0.3f);
                tr.localScale = full * pop;
                yield return null;
            }
            tr.localScale = full;
        }
    }
}
