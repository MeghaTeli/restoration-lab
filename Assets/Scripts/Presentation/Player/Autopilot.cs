// Assets/Scripts/Presentation/Player/Autopilot.cs
// Watch the game play itself. F5 starts or stops the autopilot; F6 changes the speed (1x, 2x, 4x).
// Maya then really plays: she walks the same paths you would, takes shards from the crates, carries them to the
// bench (Roman ones: dug up in the yard and washed at the basin first), opens the case and solves it shard by shard in the case sheet (same rules, same buttons, so you see each
// placement, flag and storage), carries the artifact to its pedestal, collects tickets, buys upgrades
// and gives a night tour after dark.
// Nothing is skipped or faked, so the hall, the lighting and the economy progress exactly as in normal play.
// F7 starts the guide demo instead: a brand-new museum (on its own save slot, yours is kept) where Maya does only
// what Dr. Nadia's lessons show, pausing on each card long enough to read it. F7 again returns to your own museum.
// The keys are developer tools: they work in the editor and in Development builds, never in a Release build.
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RL.Presentation
{
    public class Autopilot : MonoBehaviour
    {
        public static Autopilot I { get; private set; }
        public static bool On => I != null && I._on;
        /// <summary>The autopilot plays on its own (F5), not by following the guide.</summary>
        public static bool FreePlay => On && !FollowsGuide;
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

        /// <summary>F5, F6 and F7 answer only in the editor and in Development builds; players of a Release build
        /// never trigger them by accident. Tests can still call Toggle() and SwitchDemo() directly.</summary>
        public static bool KeysEnabled => Debug.isDebugBuild;

        void Awake() => I = this;

        void Update()
        {
            var k = KeysEnabled ? Keyboard.current : null;
            if (k != null && k.f5Key.wasPressedThisFrame) Toggle();
            if (k != null && k.f6Key.wasPressedThisFrame) { _speed = (_speed + 1) % Speeds.Length; if (_on) Time.timeScale = Speeds[_speed]; }
            if (k != null && k.f7Key.wasPressedThisFrame) { SwitchDemo(); return; }
            if (_startDemo && Game.I != null && Hud.I != null && Time.frameCount > _demoFrame + 2)
            {
                _startDemo = false;
                if (!_on) { _on = true; Time.timeScale = Speeds[_speed]; Move = Vector2.zero; _goal = null; }
                Game.I.Say("Guide demo: a brand-new museum. Maya follows only Dr. Nadia's guide. F5 take over, F6 speed, F7 back to your museum.");
            }
            UpdatePill();
            if (!_on) return;
            Move = Vector2.zero;
            _wait -= Time.unscaledDeltaTime;
            if (_wait > 0f) return;
            if (FollowsGuide && FollowGuide()) return;

            // panels (title, case restored, welcome back) are acknowledged like a player would
            if (Panels.IsOpen) { Panels.CloseForAutopilot(); _wait = 0.6f; return; }
            if (CaseSheet.IsOpen) { CaseSheet.AutoStep(); _wait = 0.45f; return; }

            var g = Game.I;
            if (TryBuyAtDesk(g)) return;
            var goal = ChooseGoal(g);
            BotNote = "free play: " + (goal != null ? goal.name + " (" + (goal.CurrentVerb().Text ?? "no action") + ")" : "nothing to do");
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

        // ------------------------------------------------------------------ guide demo (F7)
        /// <summary>The guide demo is running: a fresh museum on its own save slot, Maya follows the guide.</summary>
        public static bool DemoMode { get; private set; }
        /// <summary>The demo waits on each lesson card so you can read it (the playtest bot does not).</summary>
        static bool ReadingPace => DemoMode;
        static bool _startDemo;
        static int _demoFrame;
        float _readUntil = -1f;
        string _readStep;

        /// <summary>F7: start the guide demo in a fresh museum, or leave it and reload your own museum.</summary>
        public void SwitchDemo()
        {
            var g = Game.I;
            if (g == null) return;
            g.Persist();                                    // the current slot is up to date before we leave it
            SaveSystem.Frozen = true;                       // nothing else this frame writes to the new slot
            DemoMode = !DemoMode;
            FollowsGuide = DemoMode;
            SaveSystem.Key = DemoMode ? SaveSystem.DemoKey : SaveSystem.DefaultKey;
            PlayerPrefs.DeleteKey(SaveSystem.DemoKey);      // the demo always starts brand new
            PlayerPrefs.Save();
            _startDemo = DemoMode; _demoFrame = Time.frameCount;
            InputReader.Blocked = false;
            Time.timeScale = 1f;
            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex); else SceneManager.LoadScene(scene.name);
        }

        /// <summary>Demo only: true while the current lesson card still needs reading time.</summary>
        bool StillReading(string text, float extra)
        {
            if (!ReadingPace) return false;
            string key = Coach.LessonId + Coach.StepIndex;
            if (key != _readStep)
            {
                _readStep = key;
                float words = string.IsNullOrEmpty(text) ? 0 : text.Split(' ').Length;
                _readUntil = Time.unscaledTime + (Mathf.Clamp(words / 3.2f, 2f, 9f) + extra) / Speeds[_speed];
            }
            return Time.unscaledTime < _readUntil;
        }

        public void Toggle()
        {
            _on = !_on;
            Time.timeScale = _on ? Speeds[_speed] : 1f;
            Move = Vector2.zero; _goal = null;
            if (DemoMode) Game.I.Say(_on ? "Maya follows the guide again." : "You have taken over. F5 hands back to Maya, F7 leaves the demo.");
            else Game.I.Say(_on ? "Autopilot on: Maya plays by herself. F5 to stop, F6 for speed." : "Autopilot off. You are in control.");
        }

        void OnDisable() { if (_on) Time.timeScale = 1f; }

        public void SetSpeed(float scale) { if (_on) Time.timeScale = scale; }

        // ------------------------------------------------------------------ the guide bot (automated playtest)
        // With FollowsGuide set (by the GuideBot play-mode test), lessons are NOT switched off: the bot plays only by
        // doing what the guide shows - presses Next, clicks the button the arrow points at, walks where the golden
        // trail leads and presses the action there - and plays freely only when no guide is showing. Anything a
        // real player could not do the same way (no path, the action button picking another station, an arrow on
        // nothing clickable) goes into Issues.
        public static bool FollowsGuide;
        float _approach;
        public static readonly List<string> Issues = new List<string>();
        public static string BotNote { get; private set; }

        static void Issue(string what)
        {
            if (Issues.Contains(what)) return;
            Issues.Add(what);
            Debug.LogWarning("[GuideBot] ISSUE: " + what);
        }

        bool FollowGuide()
        {
            if (Coach.Active)
            {
                string where = $"lesson '{Coach.LessonId}' step {Coach.StepIndex + 1}";
                if (Coach.StepNeedsNext)
                {
                    if (StillReading(Coach.StepText, 0f)) { Move = Vector2.zero; BotNote = "reading"; return true; }
                    Coach.PressNext(); _wait = 0.2f; BotNote = "next"; return true;
                }
                var ui = Coach.StepUi;
                if (ui != null)
                {
                    if (StillReading(Coach.StepText, 0.8f)) { Move = Vector2.zero; BotNote = "reading"; return true; }
                    var b = ClickTarget(ui);
                    if (b != null) { b.onClick.Invoke(); _wait = 0.4f; BotNote = $"{where}: click {b.name}"; }
                    else { BotNote = $"{where}: nothing clickable at {ui.name}"; _wait = 0.5f; }
                    return true;
                }
                var st = Coach.StepWorld;
                if (st != null) { GoAndUse(st, where); return true; }
                Move = Vector2.zero; _wait = 0.25f; BotNote = $"{where}: waiting";
                return true;
            }
            if (Hud.OnboardingStep != GuideStep.None && !Panels.IsOpen && !CaseSheet.IsOpen)
            {
                var t = GuideMarkers.Target;
                if (t != null) { GoAndUse(t, "first-case guide " + Hud.OnboardingStep); return true; }
                Issue($"first-case guide step {Hud.OnboardingStep} shows no golden trail");
            }
            return false;
        }

        /// <summary>The button a player would click for this arrow: the element itself, inside it, or beside it.</summary>
        static Button ClickTarget(RectTransform ui)
        {
            var b = ui.GetComponent<Button>();
            if (b == null) b = ui.GetComponentsInChildren<Button>().FirstOrDefault(x => x.interactable);
            if (b == null && ui.parent != null) b = ui.parent.GetComponentsInChildren<Button>().FirstOrDefault(x => x.interactable);
            return b != null && b.interactable ? b : null;
        }

        void GoAndUse(Station st, string where)
        {
            if (st != _goal)
            {
                _goal = st;
                if (!Plan() && st.CellDistance(transform.position) > st.reach) Issue($"{where}: no walkable path to {st.name}");
            }
            if (Walk()) { BotNote = $"{where}: walk to {st.name}"; return; }
            if (st.CellDistance(transform.position) > st.reach && !(st is LitterStation))
            {
                var p = transform.position;
                var stand = st.StandCell(IsoMath.WorldToCell(p.x, p.y));
                var w = IsoMath.CellCenter(stand.c, stand.r);
                Move = ((Vector2)new Vector3(w.X, w.Y, 0) - (Vector2)p).normalized;   // the last step to the stand cell
                _approach += Time.unscaledDeltaTime;
                if (_approach > 4f) Issue($"{where}: cannot get within reach of {st.name} (stand cell {stand.c},{stand.r})");
                BotNote = $"{where}: last step to {st.name}";
                return;
            }
            _approach = 0f;
            var pc = PlayerController.I;
            if (pc != null && pc.Nearest != null && pc.Nearest != st && !(st is LitterStation) && st.CellDistance(transform.position) <= st.reach)
                Issue($"{where}: standing at {st.name}, but the action button picks {pc.Nearest.name}");
            var v = st.CurrentVerb();
            if (!v.IsNone && v.Enabled) { st.Use(); BotNote = $"{where}: use {st.name} ({v.Text})"; }
            else BotNote = $"{where}: at {st.name} ({v.Text ?? "no action"})";
            _goal = null; _wait = 0.3f;
        }

        // ------------------------------------------------------------------ what to do next
        Station ChooseGoal(Game g)
        {
            var s = g.Save;
            if (TourStation.Active != null) return TourStation.NextStop;     // a tour under way: walk the group round
            if (g.CarryingArtifact) return Station.All.OfType<PedestalStation>().FirstOrDefault(p => p.IsTarget());
            if (g.CarryingPiece)                                             // a collector's piece, else the storeroom
            {
                var who = g.CollectorWants(s.carriedCommission);
                if (who != null) return who.Counter;
                return Storeroom.Full(s) ? Litter() : Station.All.OfType<StoreroomStation>().FirstOrDefault();
            }
            if (g.ClosedForCleaning && Litter() != null) return Litter();   // closed: sweep before anything else
            if (g.HasMop && g.Litter == 0 && !g.TrayFull)                    // clean: put the mop back, like a tidy player
                return Station.All.OfType<MopStation>().FirstOrDefault();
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

        /// <summary>Dirty floor to mop: the mop bucket first if the mop is not in hand.</summary>
        Station Litter()
        {
            var dirt = LitterManager.Nearest(transform.position, this);
            if (dirt == null) return null;
            return Game.I.HasMop ? dirt : (Station)Station.All.OfType<MopStation>().FirstOrDefault() ?? dirt;
        }

        /// <summary>Every hall restored: keep the workshops going (commissions), like a player would.</summary>
        Station Endless(Game g)
        {
            var s = g.Save;
            // a collector waiting for a piece we have: fetch it (storeroom first, then a bench shelf)
            if (!g.TrayFull)
            {
                if (StoreroomStation.Wanted() != null) return Station.All.OfType<StoreroomStation>().FirstOrDefault();
                foreach (int h in new[] { 1, 2 })
                    if (g.WorkshopOpen(h) && g.WorkshopAt(h).ready.Exists(id => g.CollectorWants(id) != null))
                        return Station.In<BenchStation>(h, b => b.benchIndex == 0);
            }
            foreach (int h in new[] { 1, 2 })
            {
                if (!g.CommissionsAt(h)) continue;
                var w = g.WorkshopAt(h);
                var bench = Station.In<BenchStation>(h, b => b.benchIndex == 0);
                if (w.ready.Count > 0 && !g.TrayFull && g.Carried == 0 && !Storeroom.Full(s)) return bench;   // to the storeroom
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
            if (FollowsGuide && !Tips.Done(g.Save, "upgrades")) return false;   // a new player buys the first one with the lesson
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
        bool Plan()
        {
            _path.Clear(); _next = 0;
            var p = transform.position;
            var from = IsoMath.WorldToCell(p.x, p.y);
            var cells = GridPath.Find(Game.I.Layout.Walkable(), from, _goal.StandCell(from));
            if (cells == null) return false;
            foreach (var (c, r) in cells.Skip(1)) { var w = IsoMath.CellCenter(c, r); _path.Add(new Vector3(w.X, w.Y, 0)); }
            return true;
        }

        /// <summary>Sets Move towards the next waypoint. Returns false once the stand cell is reached.</summary>
        bool Walk()
        {
            Vector2 pos = transform.position;
            if (_next >= _path.Count) { Move = Vector2.zero; return false; }
            Vector2 to = (Vector2)_path[_next] - pos;
            // "close enough" grows with the distance covered per frame: at 4x speed and more she would otherwise
            // overshoot the waypoint every frame and never reach it
            float moved = Vector2.Distance(pos, _lastPos);
            if (to.magnitude < Mathf.Clamp(moved * 1.5f, 0.07f, 0.3f)) { _next++; return true; }
            Move = to.normalized;
            // stuck on a corner for a second: plan again; for several seconds: a snag a player would hit too
            if (moved < 0.002f)
            {
                _stuck += Time.unscaledDeltaTime;
                if (_stuck > 4f && FollowsGuide)
                {
                    var c = IsoMath.WorldToCell(pos.x, pos.y);
                    Issue($"Maya cannot move at cell ({c.c},{c.r}) walking to {(_goal != null ? _goal.name : "?")}");
                }
                if (_stuck > 1f) Plan();
            }
            else _stuck = 0f;
            _lastPos = pos;
            return true;
        }

        // ------------------------------------------------------------------ on-screen label
        void UpdatePill()
        {
            if (_pill == null && Hud.I != null && Hud.I.Root != null)
            {
                var bg = UIFactory.Panel(Hud.I.Root, "Autopilot", Palette.Purple, "pill");
                // under the hall card at the top: at the bottom it covered the end of Dr. Nadia's line (playtest)
                bg.rectTransform.Box(0.5f, 1f, 0, -134, 520, 48);
                bg.raycastTarget = false;
                _pillText = UIFactory.Label(bg.transform, "Text", "", 22, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
                _pillText.rectTransform.Place(0, 0, 1, 1);
                _pill = bg.gameObject;
            }
            if (_pill == null) return;
            _pill.SetActive(_on);
            if (_on && _pillSpeed != _speed)
            {
                _pillSpeed = _speed;
                _pillText.text = DemoMode ? $"GUIDE DEMO · {Speeds[_speed]:0}x   ·   F6 speed   ·   F7 exit"
                                          : $"AUTOPILOT · {Speeds[_speed]:0}x   ·   F5 stop   ·   F6 speed";
            }
        }
    }
}
