// Assets/Scripts/Presentation/Agents/VisitorSpawner.cs
using System.Collections;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class VisitorSpawner : MonoBehaviour
    {
        [Tooltip("Prefab-like template (disabled in the scene) with PathWalker + CharacterSprite")]
        public GameObject template;
        public Vector2Int entrance = new Vector2Int(1, 13);
        public Color[] outfits = { Palette.Hex("D1495B"), Palette.Hex("7B5EA7"), Palette.Hex("3C8DBC"), Palette.Hex("E07A2F"), Palette.Hex("6D8F5E"), Palette.Hex("B56576") };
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
            var go = Instantiate(template, transform);
            go.SetActive(true);
            var sr = go.GetComponentInChildren<SpriteRenderer>();
            if (sr != null) sr.color = outfits[Random.Range(0, outfits.Length)];
            _alive++;
            StartCoroutine(Visit(go.GetComponent<PathWalker>(), go));
        }

        IEnumerator Visit(PathWalker w, GameObject go)
        {
            w.PlaceAt((entrance.x, entrance.y));
            var targets = Station.All.OfType<PedestalStation>().ToList();
            var displayed = Progression.PedestalOrder(Game.I.Save, Game.I.Cases).Count;
            for (int i = 0; i < 2; i++)
            {
                var pool = targets.Where(p => p.cabinet || p.index < displayed).ToList();
                (int c, int r) goal = pool.Count > 0
                    ? pool[Random.Range(0, pool.Count)].StandCell(w.Cell)
                    : (Random.Range(6, 13), Random.Range(8, 13));
                if (w.GoTo(goal)) while (!w.Idle) yield return null;
                yield return new WaitForSeconds(Random.Range(2f, 4f));
            }
            if (w.GoTo((entrance.x, entrance.y))) while (!w.Idle) yield return null;
            _alive--;
            Destroy(go);
        }
    }
}
