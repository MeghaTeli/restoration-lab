// Assets/Scripts/Presentation/World/TourStation.cs
// The night-tour lantern by the entrance (Hall II stage 3). After dark, with at least three artifacts on display,
// press it to start a guided tour: three visitors follow in your footsteps while you walk them to a few displays
// (the next one glows and the golden trail points to it). Each stop earns tips; seeing every stop earns a bonus
// and a little rating. One tour a night; at dawn the group goes home and you keep the tips so far.
// Rules and numbers: Core/NightTour.cs and Balance. The autopilot runs tours too.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class TourStation : Station
    {
        public static TourStation Active { get; private set; }
        /// <summary>The display the tour walks to next, or null when no tour is under way.</summary>
        public static PedestalStation NextStop => Active != null && Active._at < Active._stops.Count ? Active._stops[Active._at] : null;
        public static int StopNumber => Active != null ? Active._at + 1 : 0;
        public static int StopTotal => Active != null ? Active._stops.Count : 0;

        const int GroupSize = 3;
        const float ArriveCells = 1.4f;      // close enough to a display for the group to look
        const float CrumbEvery = 0.1f, GroupSpeed = 1.9f;
        const int CrumbsApart = 4;           // how far back along your path each follower walks

        readonly List<PedestalStation> _stops = new List<PedestalStation>();
        readonly List<string> _ids = new List<string>();
        readonly List<(Transform t, CharacterSprite body)> _group = new List<(Transform, CharacterSprite)>();
        readonly List<Vector3> _trail = new List<Vector3>();
        int _at, _lastNight = -1, _tips;
        float _crumbTimer;

        public override Verb CurrentVerb()
        {
            if (Active == this) return new Verb($"Tour: stop {_at + 1} of {_stops.Count}", false);
            if (!DayCycle.IsNight) return new Verb("Night tours start after dark", false);
            if (_lastNight == DayCycle.Day) return new Verb("Tonight's tour is done", false);
            if (!NightTour.Available(G.DisplayedCount)) return new Verb($"Night tour: {Balance.TourMinDisplayed} displays needed", false);
            return new Verb("Start night tour");
        }

        public override void Use()
        {
            if (Active != null || !DayCycle.IsNight || _lastNight == DayCycle.Day || !NightTour.Available(G.DisplayedCount)) return;
            Begin();
        }

        public override string Bubble() => Active == null && DayCycle.IsNight && _lastNight != DayCycle.Day && NightTour.Available(G.DisplayedCount) ? "Night tour" : null;
        public override Color BubbleColor => Palette.Purple;

        /// <summary>true if a tour could start right now (the autopilot asks).</summary>
        public bool Ready => Active == null && !Locked && CurrentVerb().Enabled;   // never a lantern in closed Hall II

        // ------------------------------------------------------------------ the tour
        void Begin()
        {
            _stops.Clear(); _ids.Clear();
            var displays = Station.All.OfType<PedestalStation>().ToList();
            foreach (var id in NightTour.PickStops(G.Save.displayed))
            {
                var p = displays.FirstOrDefault(d => d.Shown() == id);
                if (p != null && !_stops.Contains(p)) { _stops.Add(p); _ids.Add(id); }
            }
            if (_stops.Count == 0) return;
            // nearest first, from the lantern, so the walk never doubles back much
            var order = new List<int>();
            Vector2 from = transform.position;
            var left = Enumerable.Range(0, _stops.Count).ToList();
            while (left.Count > 0)
            {
                int best = left.OrderBy(i => _stops[i].CellDistance(from)).First();
                order.Add(best); left.Remove(best); from = _stops[best].Top;
            }
            var stops = order.Select(i => _stops[i]).ToList(); var ids = order.Select(i => _ids[i]).ToList();
            _stops.Clear(); _stops.AddRange(stops); _ids.Clear(); _ids.AddRange(ids);

            Active = this; _at = 0; _tips = 0; _lastNight = DayCycle.Day;
            _trail.Clear(); _trail.Add(transform.position);
            SpawnGroup();
            AudioManager.Play("hint");
            G.Say($"Night tour! {GroupSize} visitors with lanterns follow you. Walk them to the {_stops.Count} glowing displays.");
            G.RaiseChanged();
        }

        void SpawnGroup()
        {
            var spawner = FindAnyObjectByType<VisitorSpawner>();
            if (spawner == null || spawner.templates == null || spawner.templates.Length == 0) return;
            var stand = StandCell((c, r + 1));
            for (int i = 0; i < GroupSize; i++)
            {
                var go = Instantiate(spawner.templates[i % spawner.templates.Length]);
                go.name = "Tour visitor " + (i + 1);
                go.SetActive(true);
                var w = go.GetComponent<PathWalker>();
                w.PlaceAt(stand);
                w.enabled = false;                     // they follow your footsteps instead of a grid path
                go.transform.position += new Vector3((i - 1) * 0.12f, 0f, 0f);
                _group.Add((go.transform, w.body));
            }
        }

        void Update()
        {
            if (Active != this) return;
            var player = PlayerController.I;
            if (player == null) return;
            // the group follows the path you walked, a few steps apart
            _crumbTimer -= Time.deltaTime;
            if (_crumbTimer <= 0f)
            {
                _crumbTimer = CrumbEvery;
                if (Vector3.Distance(_trail[_trail.Count - 1], player.transform.position) > 0.05f) _trail.Add(player.transform.position);
                if (_trail.Count > 400) _trail.RemoveRange(0, 100);
            }
            for (int i = 0; i < _group.Count; i++)
            {
                var (t, body) = _group[i];
                if (t == null) continue;
                var goal = _trail[Mathf.Max(0, _trail.Count - 1 - (i + 1) * CrumbsApart)];
                var d = goal - t.position;
                float step = GroupSpeed * Time.deltaTime;
                Vector2 v = Vector2.zero;
                if (d.magnitude > step) { t.position += d.normalized * step; v = d.normalized; }
                else t.position = goal;
                if (body != null) body.Velocity = v;
            }

            if (!DayCycle.IsNight) { End(); return; }          // dawn: the group goes home
            var stop = NextStop;
            if (stop != null && stop.CellDistance(player.transform.position) <= ArriveCells) Arrive(stop);
        }

        void Arrive(PedestalStation stop)
        {
            var c = G.Cases[_ids[_at]];
            var b = c.Benches[0];
            string style = Clues.StyleName(b.Style).Split(',')[0];
            _at++;
            _tips += NightTour.StopPay;
            G.TourPays(NightTour.StopPay, 0f, stop.Top);
            G.Say($"Stop {_at} of {_stops.Count}: the {c.Name}. {char.ToUpper(b.Material[0]) + b.Material.Substring(1)}, {style}. The lanterns lean in.");
            if (_at >= _stops.Count) End();
        }

        void End()
        {
            int bonus = NightTour.EndBonus(_at, _stops.Count);
            float rating = NightTour.EndRating(_at, _stops.Count);
            var at = PlayerController.I != null ? PlayerController.I.transform.position + new Vector3(0, 0.9f, 0) : Top;
            if (bonus > 0)
            {
                G.TourPays(bonus, rating, at);
                AudioManager.Play("fanfare");
                G.Say($"The group applauds: tour complete! {_tips + bonus} coins in tips and thanks, and word gets around (rating +{rating:0.0}).");
            }
            else G.Say($"Dawn is breaking, so the tour group heads home: {_tips} coins in tips for {_at} of {_stops.Count} stops.");
            EconomyLog.Note(G, $"night tour: {_at}/{_stops.Count} stops, +{_tips + bonus}");
            Active = null;
            foreach (var (t, _) in _group) if (t != null) StartCoroutine(GoHome(t.gameObject));
            _group.Clear();
            G.RaiseChanged();
        }

        static IEnumerator GoHome(GameObject go)
        {
            var w = go.GetComponent<PathWalker>();
            w.enabled = true;
            var spawner = FindAnyObjectByType<VisitorSpawner>();
            var exit = spawner != null ? (spawner.entrance.x, spawner.entrance.y) : (1, 17);
            if (w.GoTo(exit)) { float until = Time.time + 60f; while (!w.Idle && Time.time < until) yield return null; }
            Destroy(go);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            if (Active == this) Active = null;
        }
    }
}
