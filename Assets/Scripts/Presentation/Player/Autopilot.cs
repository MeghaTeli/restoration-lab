// Assets/Scripts/Presentation/Player/Autopilot.cs
// Watch the game play itself. F5 starts or stops the autopilot; F6 changes the speed (1x, 2x, 4x).
// Maya then really plays: she walks the same paths you would, takes shards from the crates, carries them to the
// bench (Roman ones: dug up in the yard and washed at the basin first), opens the case and solves it shard by shard in the case sheet (same rules, same buttons, so you see each
// placement, flag and storage), carries the artifact to its pedestal, collects tickets, buys upgrades
// and gives a night tour after dark.
// Nothing is skipped or faked, so the hall, the lighting and the economy progress exactly as in normal play.
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RL.Presentation
{
    public class Autopilot : MonoBehaviour
    {
        public static Autopilot I { get; private set; }
        public static bool On => I != null && I._on;
        public Vector2 Move { get; private set; }

        static readonly float[] Speeds = { 1f, 2f, 4f };
        bool _on;
        int _speed;
        float _wait;
        Station _goal;
        List<Vector3> _path = new List<Vector3>();
        int _next;
        Vector3 _lastPos; float _stuck;
        GameObject _pill; Text _pillText; int _pillSpeed = -1;

        void Awake() => I = this;

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.f5Key.wasPressedThisFrame) Toggle();
            if (k != null && k.f6Key.wasPressedThisFrame) { _speed = (_speed + 1) % Speeds.Length; if (_on) Time.timeScale = Speeds[_speed]; }
            UpdatePill();
            if (!_on) return;
            Move = Vector2.zero;
            _wait -= Time.unscaledDeltaTime;
            if (_wait > 0f) return;

            // panels (title, case restored, welcome back) are acknowledged like a player would
            if (Panels.IsOpen) { Panels.CloseForAutopilot(); _wait = 0.6f; return; }
            if (CaseSheet.IsOpen) { CaseSheet.AutoStep(); _wait = 0.45f; return; }

            var g = Game.I;
            if (TryBuyAtDesk(g)) return;
            var goal = ChooseGoal(g);
            if (goal == null) { _wait = 0.5f; return; }
            if (goal != _goal) { _goal = goal; Plan(); }
            if (Walk()) return;
            // arrived: use it if it has something to do
            var v = goal.CurrentVerb();
            if (!v.IsNone && v.Enabled) goal.Use();
            if (goal is DeskStation) BuyBest(g);
            _goal = null;
            _wait = 0.35f;
        }

        public void Toggle()
        {
            _on = !_on;
            Time.timeScale = _on ? Speeds[_speed] : 1f;
            Move = Vector2.zero; _goal = null;
            Game.I.Say(_on ? "Autopilot on: Maya plays by herself. F5 to stop, F6 for speed." : "Autopilot off. You are in control.");
        }

        void OnDisable() { if (_on) Time.timeScale = 1f; }

        // ------------------------------------------------------------------ what to do next
        Station ChooseGoal(Game g)
        {
            var s = g.Save;
            if (TourStation.Active != null) return TourStation.NextStop;     // a tour under way: walk the group round
            if (g.CarryingArtifact) return Station.All.OfType<PedestalStation>().FirstOrDefault(p => p.IsTarget());
            if (g.CarryingPiece) return Station.All.OfType<BoothStation>().FirstOrDefault();   // sell the commission
            var lantern = Station.All.OfType<TourStation>().FirstOrDefault(t => t.Ready);
            if (lantern != null) return lantern;                             // after dark, once a night
            // work happens in the hall the case (or the finished artifact) belongs to
            var bench1 = Station.In<BenchStation>(g.WorkHall, b => b.benchIndex == 0);
            if (s.waiting.Count > 0 && g.CanTakeArtifact) return bench1;
            // shards in the satchel that the bench still needs: lay them out first (they never block anything else);
            // muddy ones are washed first, once there are enough of them
            if (g.ActiveCase != null && g.ShardsDelivered < g.ShardsRequired)
            {
                int still = g.ShardsRequired - g.ShardsDelivered;
                if (s.carriedDirty > 0 && (g.Carried >= still || g.Carried >= g.Capacity)) return Basin(g);
                if (s.carriedShards > 0 && s.carriedDirty == 0) return bench1;
            }
            if (g.ActiveCase != null && Progression.NeedsBench2(g.ActiveCase, s))
            {
                // buying Bench 2 does not need free hands; until it is affordable, collect tickets
                if (s.coins >= Balance.Unlock("bench2").Cost)
                    return Station.All.OfType<BenchStation>().FirstOrDefault(b => b.benchIndex == 1);
                return Booth(g);
            }
            if (s.ticketsWaiting >= 6 && g.HandsFree) return Booth(g);
            if (g.ActiveCase == null) return Endless(g) ?? Booth(g) ?? Litter();
            if (g.CaseOpenable) return bench1;
            int need = g.ShardsRequired - g.ShardsDelivered;
            if (g.Carried >= need || g.Carried >= g.Capacity) return s.carriedDirty > 0 ? Basin(g) : bench1;
            var p0 = (Vector2)transform.position;
            int hall = g.ActiveCase.Hall;
            if (Excavation.Dug(hall))
                return Station.All.OfType<DigStation>().Where(d => d.hall == hall).OrderBy(d => d.CellDistance(p0)).FirstOrDefault();
            return Station.All.OfType<CrateStation>().Where(c => c.hall == hall).OrderBy(c => c.CellDistance(p0)).FirstOrDefault();
        }

        static Station Basin(Game g) => Station.In<BasinStation>(g.ActiveCase != null ? g.ActiveCase.Hall : 2) ?? Station.All.OfType<BasinStation>().FirstOrDefault();

        static Station Booth(Game g) => g.Save.ticketsWaiting > 0 ? Station.All.OfType<BoothStation>().FirstOrDefault() : null;

        Station Litter() => LitterManager.Nearest(transform.position, this);

        /// <summary>Every hall restored: keep the workshops going (commissions), like a player would.</summary>
        Station Endless(Game g)
        {
            var s = g.Save;
            foreach (int h in new[] { 1, 2 })
            {
                if (!g.CommissionsAt(h)) continue;
                var w = g.WorkshopAt(h);
                var bench = Station.In<BenchStation>(h, b => b.benchIndex == 0);
                if (w.ready.Count > 0 && !g.TrayFull && g.Carried == 0) return bench;
                if (!Workshop.NeedsShards(w) && !Workshop.CanWork(w)) continue;      // shelf full: wait for the Courier
                int still = Balance.CommissionShards - w.shards;
                if (Workshop.NeedsShards(w))
                {
                    if (s.carriedDirty > 0 && (g.Carried >= still || g.Carried >= g.Capacity)) return Station.In<BasinStation>(h);
                    if (s.carriedShards > 0 && s.carriedDirty == 0) return bench;
                    var p0 = (Vector2)transform.position;
                    if (Excavation.Dug(h)) return Station.All.OfType<DigStation>().Where(d => d.hall == h).OrderBy(d => d.CellDistance(p0)).FirstOrDefault();
                    return Station.All.OfType<CrateStation>().Where(c => c.hall == h).OrderBy(c => c.CellDistance(p0)).FirstOrDefault();
                }
                if (!g.Has("restorer" + h)) return bench;                          // restore it by hand
            }
            return null;
        }

        /// <summary>When an upgrade is affordable and the hands are free, walk to the desk and buy it.</summary>
        bool TryBuyAtDesk(Game g)
        {
            if (!g.HandsFree || (NextUpgrade(g) == null && NextTraining(g) == null)) return false;
            var desk = Station.All.OfType<DeskStation>().FirstOrDefault();
            if (desk == null) return false;
            if (desk != _goal) { _goal = desk; Plan(); }
            if (Walk()) return true;
            BuyBest(g);
            _goal = null; _wait = 0.5f;
            return true;
        }

        static UnlockDef NextUpgrade(Game g) =>
            Balance.Unlocks.Where(u => u.Id != "bench2" || (g.ActiveCase != null && g.ActiveCase.IsTwin)).FirstOrDefault(g.CanBuy);

        static void BuyBest(Game g)
        {
            var u = NextUpgrade(g);
            if (u != null) { g.Buy(u.Id); return; }
            var role = NextTraining(g);
            if (role != null) g.TrainStaff(role);
        }

        /// <summary>Once everything is hired, train the cheapest role (keeping a reserve of coins).</summary>
        static string NextTraining(Game g)
        {
            if (Balance.Unlocks.Any(u => !g.Save.Has(u.Id) && g.HallReady(u))) return null;
            string best = null; int bestCost = int.MaxValue;
            foreach (var role in new[] { "digger", "courier", "clerk", "cleaner", "restorer" })
            {
                if (Staffing.Hired(g.Save, role) == 0) continue;
                int cost = Balance.TrainCost(role, Staffing.Level(g.Save, role));
                if (cost > 0 && cost < bestCost) { best = role; bestCost = cost; }
            }
            return best != null && g.Save.coins >= bestCost * 2 ? best : null;
        }

        // ------------------------------------------------------------------ walking the grid
        void Plan()
        {
            _path.Clear(); _next = 0; _stuck = 0f;
            var p = transform.position;
            var from = IsoMath.WorldToCell(p.x, p.y);
            var cells = GridPath.Find(Game.I.Layout.Walkable(), from, _goal.StandCell(from));
            if (cells == null) return;
            foreach (var (c, r) in cells.Skip(1)) { var w = IsoMath.CellCenter(c, r); _path.Add(new Vector3(w.X, w.Y, 0)); }
        }

        /// <summary>Sets Move towards the next waypoint. Returns false once the stand cell is reached.</summary>
        bool Walk()
        {
            Vector2 pos = transform.position;
            if (_next >= _path.Count) { Move = Vector2.zero; return false; }
            Vector2 to = (Vector2)_path[_next] - pos;
            if (to.magnitude < 0.07f) { _next++; return true; }
            Move = to.normalized;
            // stuck on a corner for a second: plan again
            if (Vector2.Distance(pos, _lastPos) < 0.002f) { _stuck += Time.deltaTime; if (_stuck > 1f) Plan(); } else _stuck = 0f;
            _lastPos = pos;
            return true;
        }

        // ------------------------------------------------------------------ on-screen label
        void UpdatePill()
        {
            if (_pill == null && Hud.I != null && Hud.I.Root != null)
            {
                var bg = UIFactory.Panel(Hud.I.Root, "Autopilot", Palette.Purple, "pill");
                bg.rectTransform.Box(0.5f, 0f, 0, 24, 520, 56);
                bg.raycastTarget = false;
                _pillText = UIFactory.Label(bg.transform, "Text", "", 22, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
                _pillText.rectTransform.Place(0, 0, 1, 1);
                _pill = bg.gameObject;
            }
            if (_pill == null) return;
            _pill.SetActive(_on);
            if (_on && _pillSpeed != _speed) { _pillSpeed = _speed; _pillText.text = $"AUTOPILOT · {Speeds[_speed]:0}x   ·   F5 stop   ·   F6 speed"; }
        }
    }
}
