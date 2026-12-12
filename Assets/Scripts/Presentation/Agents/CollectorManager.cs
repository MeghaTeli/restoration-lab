// Assets/Scripts/Presentation/Agents/CollectorManager.cs
// Sends collectors (Collector.cs) once a hall takes collector orders. Its own file: Unity needs a component's
// file to carry its class name.
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    /// <summary>Sends collectors while a hall takes commissions and the museum is open.</summary>
    public class CollectorManager : MonoBehaviour
    {
        static CollectorManager _i;
        void Awake() => _i = this;

        /// <summary>A collector who wants this piece walks in now (null if no counter is free). A practice collector
        /// (the first-play walkthrough) waits as long as it takes and does not count as a sale.</summary>
        public static Collector Send(string wish, bool practice)
        {
            var counter = Station.All.OfType<CounterStation>().FirstOrDefault(c => c.Current == null);
            var spawner = FindAnyObjectByType<VisitorSpawner>();
            if (counter == null || spawner == null || spawner.templates == null || spawner.templates.Length == 0) return null;
            var go = Instantiate(spawner.templates[Random.Range(0, spawner.templates.Length)], _i != null ? _i.transform : null);
            go.name = practice ? "Collector (practice)" : "Collector";
            go.SetActive(true);
            // a collector dresses differently from the visitors: a deep plum tint
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>()) sr.color = new Color(0.78f, 0.62f, 0.86f);
            var who = go.AddComponent<Collector>();
            who.Practice = practice;
            who.Begin(wish, counter, (spawner.entrance.x, spawner.entrance.y));
            return who;
        }
        const float FirstAfter = 15f;                    // the first one comes soon after a hall opens its workshop
        float _next = -1f;

        IEnumerator Start()
        {
            while (true)
            {
                yield return new WaitForSeconds(1f);
                var g = Game.I;
                if (g == null) continue;
                var halls = new List<int>();
                foreach (int h in new[] { 1, 2 }) if (g.WorkshopOpen(h)) halls.Add(h);
                if (halls.Count == 0) { _next = -1f; continue; }
                if (_next < 0f) _next = Time.time + FirstAfter;
                if (Time.time < _next || g.ClosedForCleaning || Collector.Waiting.Count >= Balance.MaxCollectors) continue;
                // not during a hall's first-case guide (Hall II's runs with the museum open): the collector-orders
                // lesson comes right after it, so the first collector never arrives unexplained
                if (Hud.OnboardingStep != GuideStep.None && Coach.LessonId != Tips.Orders) { _next = Time.time + FirstAfter; continue; }   // ...unless that lesson is waiting for one
                string wish = Collectors.Wish(g.Save, g.Cases, halls, Random.value, Random.value);
                if (wish == null) continue;
                if (Send(wish, practice: false) != null) _next = Time.time + Balance.CollectorEverySeconds;
            }
        }
    }
}
