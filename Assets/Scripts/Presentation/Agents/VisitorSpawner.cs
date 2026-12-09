// Assets/Scripts/Presentation/Agents/VisitorSpawner.cs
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
        public Vector2Int entrance = new Vector2Int(1, 13);
        int _alive;

        IEnumerator Start()
        {
            while (true)
            {
                float vpm = Balance.VisitorsPerMinute(Game.I.Save.rating, Game.I.DisplayedCount);
                int cap = Mathf.Clamp(Mathf.RoundToInt(vpm / 3f), 2, 10);
                if (_alive < cap) Spawn();
                yield return new WaitForSeconds(Mathf.Max(2f, 60f / vpm * 3f));
            }
        }

        void Spawn()
        {
            if (templates == null || templates.Length == 0) return;
            var go = Instantiate(templates[Random.Range(0, templates.Length)], transform);
            go.SetActive(true);
            _alive++;
            StartCoroutine(Visit(go.GetComponent<PathWalker>(), go));
        }

        IEnumerator Visit(PathWalker w, GameObject go)
        {
            w.PlaceAt((entrance.x, entrance.y));
            var targets = Station.All.OfType<PedestalStation>().ToList();
            for (int i = 0; i < 2; i++)
            {
                // anything on show, in either hall (visitors walk through the corridor once Hall II is open)
                var pool = targets.Where(p => p.cabinet || p.Shown() != null).ToList();
                (int c, int r) goal = pool.Count > 0
                    ? pool[Random.Range(0, pool.Count)].StandCell(w.Cell)
                    : (Random.Range(6, 13), Random.Range(8, 13));
                if (w.GoTo(goal)) while (!w.Idle) yield return null;
                yield return new WaitForSeconds(Random.Range(2f, 4f));
                if (Random.value < Balance.LitterChancePerStop) LitterManager.Drop(w.Cell);   // endless play: someone has to sweep
            }
            if (w.GoTo((entrance.x, entrance.y))) while (!w.Idle) yield return null;
            _alive--;
            Destroy(go);
        }
    }
}
