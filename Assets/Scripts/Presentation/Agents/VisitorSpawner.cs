// Assets/Scripts/Presentation/Agents/VisitorSpawner.cs
// Visitors come in through the entrance, look at two displays and leave. More rating and more displays bring
// more of them (Game.VisitorsPerMinute). While they look, a thought cloud shows how they feel: a heart, a smile
// or a "wow" at a display, a frown when litter lies next to them. Most visitors are tidy: only about one in four
// (Balance.LitterbugChance) drops a single piece somewhere on the way.
// Closed for cleaning (Balance.LitterClosed dirty patches) is strict: nobody comes in at all, and everyone inside
// stops looking at once, frowns at the dirt and walks out (dropping nothing more). It opens again at LitterReopen.
using System.Collections;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class VisitorSpawner : MonoBehaviour
    {
        [Tooltip("Prefab-like templates (disabled in the scene) with PathWalker + CharacterSprite, one per visitor look")]
        public GameObject[] templates;
        public Vector2Int entrance = new Vector2Int(1, 17);   // the front of Hall I (4 rows deeper since the playtest)
        int _alive;

        IEnumerator Start()
        {
            while (true)
            {
                var g = Game.I;
                float vpm = Balance.VisitorsPerMinute(g.Save.rating, g.DisplayedCount) * Balance.Cleanliness(g.Litter);
                if (g.ClosedForCleaning) { yield return new WaitForSeconds(1f); continue; }   // closed: nobody comes in
                int cap = Mathf.Clamp(Mathf.RoundToInt(vpm / 3f), 2, 10);
                if (_alive < cap) Spawn();
                yield return new WaitForSeconds(Mathf.Max(2f, 60f / vpm * 3f));
            }
        }

        GameObject Make()
        {
            if (templates == null || templates.Length == 0) return null;
            var go = Instantiate(templates[Random.Range(0, templates.Length)], transform);
            go.SetActive(true);
            _alive++;
            return go;
        }

        void Spawn()
        {
            var go = Make();
            if (go != null) StartCoroutine(Visit(go.GetComponent<PathWalker>(), go));
        }

        IEnumerator Visit(PathWalker w, GameObject go)
        {
            w.PlaceAt((entrance.x, entrance.y));
            var targets = Station.All.OfType<PedestalStation>().ToList();
            int litterAt = Random.value < Balance.LitterbugChance ? Random.Range(0, 2) : -1;   // the stop where they drop it, if at all
            bool leaving = false;
            for (int i = 0; i < 2 && !leaving; i++)
            {
                if (Game.I.ClosedForCleaning) break;              // closed meanwhile: head home
                // anything on show, in either hall (visitors walk through the corridor once Hall II is open)
                var pool = targets.Where(p => !p.Locked && (p.cabinet || p.Shown() != null)).ToList();
                (int c, int r) goal = pool.Count > 0
                    ? pool[Random.Range(0, pool.Count)].StandCell(w.Cell)
                    : (Random.Range(5, 13), Random.Range(9, 16));
                if (w.GoTo(goal)) while (!w.Idle && !Game.I.ClosedForCleaning) yield return null;
                if (Game.I.ClosedForCleaning) { leaving = true; break; }   // closed on the way: stop at once
                React(w);
                for (float t = Random.Range(2f, 4f); t > 0f && !Game.I.ClosedForCleaning; t -= Time.deltaTime) yield return null;
                if (Game.I.ClosedForCleaning) { leaving = true; break; }
                if (i == litterAt) LitterManager.Drop(w.Cell);
            }
            if (leaving || Game.I.ClosedForCleaning)
            {
                Clouds.Show(w.transform, Clouds.Mood.Angry, 2f);      // "this place is filthy"
                for (float t = 0.8f; t > 0f; t -= Time.deltaTime) yield return null;
            }
            if (w.GoTo((entrance.x, entrance.y))) while (!w.Idle) yield return null;
            _alive--;
            Destroy(go);
        }

        /// <summary>How they feel about what is in front of them (a cloud for a few seconds, not every time).</summary>
        static void React(PathWalker w)
        {
            var near = LitterManager.Nearest(w.transform.position, null);
            if (near != null && near.CellDistance(w.transform.position) <= 1.6f) { Clouds.Show(w.transform, Clouds.Mood.Frown); return; }
            float r = Random.value;
            if (r < 0.2f) Clouds.Show(w.transform, Clouds.Mood.Heart);
            else if (r < 0.38f) Clouds.Show(w.transform, Clouds.Mood.Happy);
            else if (r < 0.48f) Clouds.Show(w.transform, Clouds.Mood.Wow);
        }
    }
}
