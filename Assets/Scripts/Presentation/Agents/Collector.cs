// Assets/Scripts/Presentation/Agents/Collector.cs
// Collectors buy finished commission pieces. Once a hall takes commissions, one walks in every so often
// (Balance.CollectorEverySeconds, at most two at a time), goes to a free counter spot by the ticket booth and
// waits there with a thought cloud showing the piece they want and a bar for their patience. Bring them that
// piece (from the storeroom, a bench, or straight from restoring it) and they pay; if you do not have it, the
// bench makes it next. If they wait too long (Balance.CollectorPatience) they leave, cross, and nothing is lost.
// They never come while the museum is closed for cleaning. CollectorManager sends them; CounterStation is where
// they wait (and where you hand the piece over).
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class Collector : MonoBehaviour
    {
        public static readonly List<Collector> Waiting = new List<Collector>();

        public string Wish { get; private set; }
        public CounterStation Counter { get; private set; }
        public bool AtCounter { get; private set; }
        public bool Practice;          // the walkthrough's collector: patient, not a real sale
        public bool GiftPiece;         // ... buying the piece the walkthrough handed out (paid only the first time)
        public bool WasServed { get; private set; }
        public float PatienceLeft => AtCounter && !Practice ? Mathf.Clamp01(1f - (Time.time - _arrived) / Balance.CollectorPatience) : 1f;

        PathWalker _walker;
        float _arrived;
        bool _done;
        (int c, int r) _exit;

        public void Begin(string wish, CounterStation counter, (int c, int r) entrance)
        {
            Wish = wish; Counter = counter; _exit = entrance;
            counter.Current = this;
            Waiting.Add(this);
            _walker = GetComponent<PathWalker>();
            Collectors.Order(Game.I.Save, wish, Game.I.Cases);     // not in stock: the bench makes it next
            var art = Resources.Load<Sprite>("Artifacts/" + wish);
            Clouds.Hold(this, transform, art, () => PatienceLeft);
            StartCoroutine(Visit());
        }

        IEnumerator Visit()
        {
            _walker.PlaceAt(_exit);
            if (_walker.GoTo((Counter.c, Counter.r))) { float until = Time.time + 60f; while (!_walker.Idle && Time.time < until) yield return null; }
            AtCounter = true; _arrived = Time.time;
            var g = Game.I;
            string name = g.Cases.TryGetValue(Wish, out var c) ? c.Name : Wish;
            g.Say(Collectors.Have(g.Save, Wish)
                ? $"A collector wants the {name} piece, and you have one! Bring it to the counter by the ticket booth."
                : $"A collector wants the {name} piece. The Hall {(c != null && c.Hall >= 2 ? "II" : "I")} bench will make it next.");
            AudioManager.Play("hint");
            while (!_done && (Practice || Time.time - _arrived < Balance.CollectorPatience)) yield return null;
            if (!_done)
            {
                g.Say($"The collector gave up waiting for the {name} piece and left.");
                Leave(Clouds.Mood.Angry);
            }
        }

        /// <summary>They got their piece (Game.GiveToCollector).</summary>
        public void Served() { if (!_done) { WasServed = true; Leave(Clouds.Mood.Coin); } }

        void Leave(Clouds.Mood mood)
        {
            _done = true; AtCounter = false;
            Clouds.Release(this);
            Clouds.Show(transform, mood, 2.5f);
            Waiting.Remove(this);
            if (Counter != null && Counter.Current == this) Counter.Current = null;
            StopAllCoroutines();
            StartCoroutine(GoHome());
        }

        IEnumerator GoHome()
        {
            yield return new WaitForSeconds(1.2f);
            if (_walker.GoTo(_exit)) { float until = Time.time + 60f; while (!_walker.Idle && Time.time < until) yield return null; }
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            Waiting.Remove(this);
            Clouds.Release(this);
            if (Counter != null && Counter.Current == this) Counter.Current = null;
        }
    }
}
