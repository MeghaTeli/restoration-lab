// Assets/Scripts/Presentation/UI/Coach.cs
// Guided lessons (playtest: "every new thing, the game should pause and guide the player through it once").
// The first time something new comes up, the museum pauses (visitors, collectors, staff, the clock and the
// ticket money all stop; Maya can still walk and use things) and Dr. Nadia walks you through it step by step:
// a card says exactly what to do ("Step 2 of 5: click the gold button"), a bobbing gold arrow and a glowing
// frame point at the button to click, and the golden floor trail leads to the place to walk to. A step ends
// when you have really done it (or pressed Next on a step that only explains something). When the lesson is
// done the museum carries on. Each lesson runs once; Tips keeps which are done (SaveData.tips).
// Lessons: the case sheet, your HUD and Settings, the first upgrade, dirty floor and the mop, collector orders
// and the storeroom, hiring staff, the night tour. The first case's walking steps (Onboarding, shown by Hud)
// also pause the museum. The autopilot never gets lessons.
using System;
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RL.Presentation
{
    public class Coach : MonoBehaviour
    {
        public static Coach I { get; private set; }
        /// <summary>A lesson is running.</summary>
        public static bool Active => I != null && I._lesson != null;
        /// <summary>Where the floor trail should lead in the current step (null: nowhere).</summary>
        public static Station WorldTarget => Active ? I._target : null;
        // ---- read by the guide bot (Autopilot.FollowsGuide), which plays only by doing what the lesson shows
        public static string LessonId => Active ? I._lesson.Id : null;
        public static int StepIndex => Active ? I._i : -1;
        public static string StepText => Active && I._i < I._steps.Count ? SafeText(I._steps[I._i]) : null;
        public static bool StepNeedsNext => Active && I._i < I._steps.Count && I._steps[I._i].Next;
        public static Station StepWorld => Active && I._i < I._steps.Count ? I._steps[I._i].World?.Invoke() : null;
        public static RectTransform StepUi
        {
            get
            {
                if (!Active || I._i >= I._steps.Count) return null;
                var ui = I._steps[I._i].Ui?.Invoke();
                return ui != null && ui.gameObject.activeInHierarchy ? ui : null;
            }
        }
        /// <summary>The Next button, as if clicked.</summary>
        public static void PressNext() { if (Active) I._nextClicked = true; }
        static string SafeText(Step s) { try { return s.Text(); } catch (Exception e) { return "(text failed: " + e.Message + ")"; } }

        /// <summary>The museum is paused for a lesson or the first-case guide.</summary>
        public static bool Holding { get; private set; }

        class Step
        {
            public Func<string> Text;
            public Func<Station> World;          // walk here (floor trail)
            public Func<RectTransform> Ui;       // click this (arrow and frame)
            public Func<bool> Done;              // the player did it
            public bool Next;                    // only explains: a Next button ends it
            public Func<bool> RunWorld;          // the museum keeps running in this step (e.g. waiting for a collector)
            public Action OnStart;               // sets up the situation to practise (a dirty patch, a piece, a collector)
        }

        class Lesson
        {
            public string Id, Title, Done;       // Done: said when it ends
            public Func<bool> When;
            public Func<List<Step>> Steps;
        }

        readonly List<Lesson> _lessons = new List<Lesson>();
        Lesson _lesson;
        List<Step> _steps;
        int _i;
        bool _nextClicked, _paused;
        float _savedScale = 1f, _stepShown;
        Station _target;
        long _coinsAtStart;
        int _countAtStart, _unlocksAtLesson;

        // UI
        Canvas _canvas;
        RectTransform _root, _card, _arrow, _shadow, _border;
        Image _cardImg;
        const float CardWidth = 1240f;
        Text _title, _text;
        Button _next;
        readonly Image[] _edges = new Image[4];
        string _full;

        public static void Ensure()
        {
            if (I == null && Hud.I != null) Hud.I.gameObject.AddComponent<Coach>();
        }

        void Awake()
        {
            I = this;
            BuildUi();
            DefineLessons();
        }

        void OnDestroy()
        {
            if (I == this) I = null;
            Resume();
        }

        // ------------------------------------------------------------------ lessons
        static Game G => Game.I;
        static string Act => Application.isMobilePlatform ? "tap the big button" : "press Space (or E)";
        static string ActStart => char.ToUpper(Act[0]) + Act.Substring(1);   // at the start of a sentence
        static Station First<T>() where T : Station => Station.All.OfType<T>().FirstOrDefault();

        static Step Explain(string text, Func<RectTransform> ui = null, Func<Station> world = null) =>
            new Step { Text = () => text, Ui = ui, World = world, Next = true };

        void DefineLessons()
        {
            // 1. the case sheet: the first time it opens
            _lessons.Add(new Lesson
            {
                Id = "case", Title = "The case sheet", Done = "That is how every case works. Fill every slot to restore the artifact!",
                // once an artifact has been restored the player knows the sheet: never again (playtest: it came back for
                // every new artifact on saves where it had been left unfinished)
                When = () => CaseSheet.IsOpen && G.ActiveCase != null && !G.Save.cases.Values.Any(r => r.done),
                Steps = () => new List<Step>
                {
                    // one idea per step, plain words, and the arrow on the exact thing being talked about
                    Explain("This is the case sheet. Your job: put the broken artifact back together, one shard at a time.",
                            () => UI("Artifact")),
                    Explain("This is the CASE FILE. It describes the real artifact: its material, its style and the tools that made it. Keep it in mind.",
                            () => UI("CaseFile", "Tag") ?? UI("CaseFile")),
                    new Step { Text = () => "These are your shards (broken pieces). Click one shard.",
                               Ui = () => UI("Shards", "Tag") ?? UI("Shards"), Done = () => CaseSheet.Selected != null },
                    Explain("These are the shard's clues. Compare each clue with the CASE FILE on the left. Do they match?",
                            () => UI("Detail", "Title") ?? UI("Detail")),
                    Explain("Now you choose one of three buttons. PLACE means: the shard is real AND it is part of this artifact. It goes on the board.",
                            () => UI("Detail", "Place")),
                    Explain("FLAG FORGERY means: the shard is FAKE. One of its clues does not match the case file.",
                            () => UI("Detail", "Flag forgery")),
                    Explain("STORAGE means: the shard is real, but it belongs to a DIFFERENT artifact. Keep it for later.",
                            () => UI("Detail", "Storage")),
                    new Step { Text = () => FirstChoice(out _), Ui = () => { FirstChoice(out var button); return button; },
                               Done = () => CaseSheet.Accepted > _countAtStart },
                    Explain("Well done! Do the same for every shard: click it, compare its clues with the case file, choose a button. A wrong choice costs one star. Stuck? Click Hint.",
                            () => UI("Hint")),
                }
            });

            // 2a. the first time the museum closes for cleaning: stop everything and walk the player through reopening
            _lessons.Add(new Lesson
            {
                Id = Tips.Closed, Title = "Closed for cleaning", Done = "Open again! Visitors are coming back. Mop as you pass so it never gets that dirty.",
                When = () => G.ClosedForCleaning,
                Steps = () => new List<Step>
                {
                    Explain($"The museum is CLOSED: {Balance.LitterClosed} dirty patches is too much. While it is closed nobody comes in: no visitors, no collectors, no ticket money. Everyone inside has left.",
                            world: () => First<BoothStation>()),
                    Explain($"The visitors pill at the top left shows how many patches you still have to mop. At {Balance.LitterReopen} or fewer the doors open again.",
                            () => UI("Visitors") ?? UI("Vpm")),
                    new Step { Text = () => $"Walk to the blue mop bucket by the ticket booth (follow the golden lights) and {Act} to take the mop.",
                               World = () => First<MopStation>(), Done = () => G.HasMop },
                    new Step { Text = () => $"Walk over the dirty patches (follow the lights). {Balance.PatchesToReopen(G.Litter)} more to go.",
                               World = () => LitterManager.Nearest(Player, null), Done = () => !G.ClosedForCleaning },
                    new Step { Text = () => G.Litter > 0 ? $"Open again! Mop the last {G.Litter} patch{(G.Litter == 1 ? "" : "es")} too (follow the lights)." : "Spotless!",
                               World = () => LitterManager.Nearest(Player, null), Done = () => G.Litter == 0, RunWorld = () => true },
                    PutMopBack(),
                    Explain("Tip: a Cleaner (Staff) mops for you, and keeping the mop in hand cleans as you walk. The floor turns yellow on the visitors pill before it closes: that is your warning."),
                }
            });

            // 3. the HUD and Settings: right after the first artifact is on display
            _lessons.Add(new Lesson
            {
                Id = "hud", Title = "Your museum", Done = "You know your way around. Restore more artifacts to bring the hall back to life!",
                // straight after the first display, while the hands are empty (waiting for the 9-second "Splendid!" line
                // let the player pick up the next shards first, and then it waited a whole case)
                // (a leftover shard in the satchel is fine: playtest bot, one spare shard kept this lesson away a whole case)
                When = () => G.Save.tutorialDone && Hud.OnboardingStep == GuideStep.None && !G.TrayFull && G.Save.waiting.Count == 0
                             && !Panels.IsOpen && !CaseSheet.IsOpen,
                Steps = () => new List<Step>
                {
                    Explain(Onboarding.Finale + " Now let me show you around your screen."),
                    Explain("Your coins. Visitors' tickets and collectors pay into this.", () => UI("Coins")),
                    Explain("Your museum's rating. Every artifact on display and a clean floor raise it, and a higher rating brings more visitors.", () => UI("Rating")),
                    Explain("How many visitors come each minute. It says Closed if the floor gets too dirty.", () => UI("Visitors")),
                    Explain("The hall you are restoring and how much of it is done.", () => UI("Hall")),
                    new Step { Text = () => $"Visitors are buying tickets now. Walk to the ticket booth (follow the lights) and {Act} to collect the money.",
                               World = () => First<BoothStation>(), RunWorld = () => G.Save.ticketsWaiting == 0,
                               Done = () => G.Save.coins > _coinsAtStart && G.Save.ticketsWaiting == 0 },
                    Explain("These buttons open your Journal (every clue you have learned), the Upgrades and your Staff.", () => UI("Upgrades")),
                    new Step { Text = () => "The gear opens Settings. Click it.", Ui = () => UI("Settings"), Done = () => Panels.OpenName == "Settings" },
                    Explain("Here you set the music and sound volume, full screen and the autopilot. Scroll down for How to play, Controls and Credits.",
                            () => UI("Panel Settings", "Row Music")),
                    new Step { Text = () => "Close Settings with the X button in the corner.", Ui = () => UI("Panel Settings", "Close"),
                               Done = () => Panels.OpenName != "Settings" },
                }
            });

            // 3b. the walkthrough: right after the HUD lesson, the first time. Every corner of the museum, one by one,
            // with a practice job set up at each (not waiting for it to happen): walk there, hear what it is, do it.
            _lessons.Add(TourLesson());

            // 4a. dirty floor and the mop: the first dirty patch, after the welcome and the walkthrough (playtest bot: the
            // first visitor's mud came before the "Splendid!" line). The walkthrough usually teaches it already.
            _lessons.Add(new Lesson
            {
                Id = Tips.Litter, Title = "Dirty floor", Done = "Spotless! Whenever dirt appears, take the mop, clean, and put it back.",
                When = () => G.Litter > 0 && Tips.Done(G.Save, "hud") && Tips.Done(G.Save, Tour) && !Panels.IsOpen && !CaseSheet.IsOpen,
                Steps = () => new List<Step>
                {
                    Explain($"A visitor walked mud in! Dirty floor puts visitors off, and at {Balance.LitterClosed} dirty patches the museum closes. The museum is paused while I show you how to clean.",
                            world: () => LitterManager.Nearest(Player, null)),
                    new Step { Text = () => $"Walk to the blue mop bucket by the ticket booth (follow the golden lights) and {Act} to take the mop.",
                               World = () => First<MopStation>(), Done = () => G.HasMop },
                    new Step { Text = () => "You have the mop. Now just walk over the dirty patch: the mop cleans it as you pass.",
                               World = () => LitterManager.Nearest(Player, null), Done = () => LitterStation.MoppedByPlayer > _countAtStart || G.Litter == 0 },
                    PutMopBack(),
                }
            });

            // 4. the first upgrade: as soon as one is affordable
            _lessons.Add(new Lesson
            {
                Id = "upgrades", Title = "Upgrades", Done = "Upgraded! Come back whenever you have saved enough coins.",
                When = () => Tips.Done(G.Save, "hud") && Tips.Done(G.Save, Tour) && AffordableUpgrade() != null && Calm(),
                Steps = () => new List<Step>
                {
                    new Step { Text = () => $"You can afford your first upgrade! Walk to the Upgrades desk beside Dr. Nadia (follow the lights) and {Act}. The Upgrades button at the top right opens it too.",
                               World = () => First<DeskStation>(), Done = () => Panels.OpenName == "Upgrades" },
                    Explain("Each card shows what it changes (before → after) and its price. Your coins are at the top right.", () => UI("Panel Upgrades", "Coins")),
                    new Step { Text = () => $"This one is ready: click its gold button to buy the {Balance.Unlock(AffordableUpgrade() ?? "satchel8").Name}.",
                               Ui = () => { var id = AffordableUpgrade(); return id == null ? null : UI("Panel Upgrades", id, "Buy"); },
                               Done = () => G.Save.unlocks.Count > _unlocksAtLesson || AffordableUpgrade() == null },
                    new Step { Text = () => "Staff work for you. Click the Staff tab to see them.", Ui = () => UI("Panel Upgrades", "Tab Staff"),
                               Done = () => Panels.OpenName == "Upgrades" && Panels.UpgradeTab == 1 },
                    Explain("Hire someone with the gold button when you can afford them. Train makes everyone in that job faster. Each card says what they do.",
                            () => UI("Panel Upgrades", "Grid")),
                    new Step { Text = () => "Close Upgrades with the X button.", Ui = () => UI("Panel Upgrades", "Close"), Done = () => Panels.OpenName != "Upgrades" },
                }
            });

            // 5. collector orders and the storeroom: once a hall is fully restored
            _lessons.Add(new Lesson
            {
                Id = Tips.Orders, Title = "Collector orders", Done = "Your first sale! Collectors will keep coming: keep a few pieces in the storeroom.",
                When = () => (G.CommissionsAt(1) || G.CommissionsAt(2)) && !Hud.FinaleShowing && !Panels.IsOpen && !CaseSheet.IsOpen && !G.CarryingArtifact && G.Save.waiting.Count == 0,
                Steps = () => new List<Step>
                {
                    Explain("The hall is complete! From now on its bench takes orders: collectors come in and buy copies of its pieces. I will show you the whole job once."),
                    new Step { Text = () => OrderNow(out _).step == OrderStep.FetchFromStore && Panels.OpenName == "Storeroom"
                                   ? "The collector's piece is marked in gold: click Take beside it." : OrderNow(out _).text,
                               World = () => OrderNow(out var t).target, Done = () => G.Save.commissionsSold > 0,
                               Ui = () => OrderNow(out _).step == OrderStep.FetchFromStore ? StoreTake(StoreroomStation.Wanted()) : null,
                               RunWorld = () => { var s = OrderNow(out _).step; return s == OrderStep.WaitForCollector || s == OrderStep.Restore && G.Has("restorer1"); } },
                }
            });

            // 6. staff: after the first sale
            _lessons.Add(new Lesson
            {
                Id = Tips.Staff, Title = "Staff", Done = "Staff work on their own all the time. Their name badges show who is who.",
                When = () => G.Save.commissionsSold > 0 && Calm(),
                Steps = () => new List<Step>
                {
                    new Step { Text = () => "Staff can run all of this for you. Click the Staff button.", Ui = () => UI("Staff"),
                               Done = () => Panels.OpenName == "Upgrades" && Panels.UpgradeTab == 1 },
                    Explain("The Restorer works the bench, the Courier brings collectors their pieces and fills the storeroom, the Cleaner mops, the Digger brings shards and Sam collects tickets.",
                            () => UI("Panel Upgrades", "Grid")),
                    new Step { Text = () => "Hire with the gold button when you have the coins. Close this with the X button for now.",
                               Ui = () => UI("Panel Upgrades", "Close"), Done = () => Panels.OpenName != "Upgrades" },
                }
            });

            // 7. the night tour: the first night a tour can start
            _lessons.Add(new Lesson
            {
                Id = Tips.Night, Title = "Night tour", Done = "Lead the group to each glowing display and tell them about it.",
                When = () => DayCycle.IsNight && Station.All.OfType<TourStation>().Any(t => t.Ready) && !Panels.IsOpen && !CaseSheet.IsOpen,
                Steps = () => new List<Step>
                {
                    Explain("Night has fallen. At night you can take a group of visitors on a lantern tour for extra coins and rating."),
                    new Step { Text = () => $"Walk to the lantern by the entrance (follow the lights) and {Act} to start the tour.",
                               World = () => Station.All.OfType<TourStation>().FirstOrDefault(t => t.Ready), Done = () => TourStation.Active != null },
                }
            });
        }

        static Vector2 Player => PlayerController.I != null ? (Vector2)PlayerController.I.transform.position : Vector2.zero;

        static string AffordableUpgrade() => Panels.LabTab.FirstOrDefault(id => G.CanBuy(Balance.Unlock(id)));

        /// <summary>The next step of a collector order right now: what to say and where to lead.</summary>
        /// <summary>All clean: the mop goes back in the blue bucket (playtest: Maya kept it forever).</summary>
        static Step PutMopBack() => new Step
        {
            Text = () => $"All clean! Take the mop back to the blue bucket (follow the golden lights) and {Act} to put it away.",
            World = () => First<MopStation>(), Done = () => !G.HasMop,
        };

        /// <summary>The Take button of this piece while the storeroom is open (else null: walk there first).</summary>
        static RectTransform StoreTake(string id) =>
            id != null && Panels.OpenName == "Storeroom" ? UI("Panel Storeroom", "Row " + id, "Take") : null;

        static (OrderStep step, string text, Station target) OrderNow(out Station target)
        {
            var g = G; var s = g.Save;
            int h = g.CommissionsAt(1) ? 1 : g.CommissionsAt(2) ? 2 : 1;
            var w = g.WorkshopAt(h);
            string carried = s.carriedCommission, wanted = StoreroomStation.Wanted();
            var step = Tips.NextOrderStep(w.shards, s.carriedShards, s.carriedDirty, g.Capacity - g.Carried, Workshop.CanWork(w),
                w.ready.Count, g.CarryingPiece, g.CollectorWants(carried) != null, wanted != null, s.storeroom.Count, Storeroom.Full(s));
            var bench = Station.In<BenchStation>(h, b => b.benchIndex == 0);
            target = null;
            switch (step)
            {
                case OrderStep.BringShards:
                    target = Excavation.Dug(h) ? (Station)Station.All.OfType<DigStation>().Where(d => d.hall == h).OrderBy(d => d.CellDistance(Player)).FirstOrDefault()
                                               : Station.All.OfType<CrateStation>().Where(c => c.hall == h).OrderBy(c => c.CellDistance(Player)).FirstOrDefault();
                    break;
                case OrderStep.WashShards: target = Station.In<BasinStation>(h); break;
                case OrderStep.DeliverShards: case OrderStep.Restore: case OrderStep.TakePiece: target = bench; break;
                case OrderStep.Store: case OrderStep.FetchFromStore: target = First<StoreroomStation>(); break;
                case OrderStep.Give: target = g.CollectorWants(carried)?.Counter; break;
            }
            string piece = step == OrderStep.Give ? carried : step == OrderStep.FetchFromStore ? wanted : null;
            string name = piece != null && g.Cases.TryGetValue(piece, out var c) ? c.Name : null;
            string text = step == OrderStep.None ? "Keep restoring: collectors will come." : Tips.OrderText(step, h, Act, name);
            if (step == OrderStep.WaitForCollector) text += " (The museum runs again while you wait.)";
            return (step, text, target);
        }

        /// <summary>The first decision, shown with the answer: what this shard is, and the arrow on the right button.</summary>
        static string FirstChoice(out RectTransform button)
        {
            var g = G;
            button = null;
            if (g.ActiveCase == null || CaseSheet.Selected == null)
            {
                button = UI("Shards", "Tag") ?? UI("Shards");
                return "Click a shard first.";
            }
            var d = CaseRules.Decide(g.ActiveCase, CaseSheet.Selected);
            switch (d.Kind)
            {
                case ActionKind.Flag:
                    button = UI("Detail", "Flag forgery");
                    return "This one is FAKE: one of its clues does not match the case file. Click FLAG FORGERY.";
                case ActionKind.Store:
                    button = UI("Detail", "Storage");
                    return "This one is real, but it belongs to another artifact. Click STORAGE.";
                default:
                    button = UI("Detail", "Place");
                    return "This one is real and it is part of this artifact. Click PLACE.";
            }
        }

        // ------------------------------------------------------------------ the walkthrough
        public const string Tour = "tour";
        Collector _practice;
        string _practicePiece;
        bool _handedPiece;
        int _moppedAtTour;

        /// <summary>A quiet moment between jobs: nothing in your hands (no shards, artifact or piece), no case
        /// half-done on the bench, no finished artifact waiting, no panel open. Long lessons only start then, so they
        /// never cut into the job you are doing (playtest: the walkthrough began with 6 shards in hand).</summary>
        static bool Calm()
        {
            var g = G;
            return g.Carried == 0 && !g.TrayFull && g.ShardsDelivered == 0 && g.Save.waiting.Count == 0
                && !Panels.IsOpen && !CaseSheet.IsOpen && Hud.OnboardingStep == GuideStep.None;
        }

        /// <summary>Close enough to a station to use it.</summary>
        static bool Near(Station s) => s != null && s.CellDistance(Player) <= s.reach + 0.4f;

        /// <summary>Walk to a station, then hear what it is for (two steps: the explanation waits for Next).</summary>
        static IEnumerable<Step> Visit(Func<Station> where, string walk, string about)
        {
            yield return new Step { Text = () => walk + " (follow the golden lights).", World = where, Done = () => Near(where()) };
            yield return new Step { Text = () => about, World = where, Next = true };
        }

        /// <summary>A walkable Hall I floor cell a few steps from the player, for the practice dirt.</summary>
        static (int c, int r)? CellNearPlayer()
        {
            var w = G.Layout.Walkable();
            var at = IsoMath.WorldToCell(Player.x, Player.y);
            (int c, int r)? best = null; float bestScore = float.MaxValue;
            for (int c = 0; c < 14; c++)
                for (int r = 5; r < 18; r++)
                {
                    if (!G.Layout.InBounds(c, r) || !w[c, r]) continue;
                    float d = Mathf.Sqrt((c - at.c) * (c - at.c) + (r - at.r) * (r - at.r));
                    float score = Mathf.Abs(d - 3f);                 // about three steps away: easy to see, a short walk
                    if (score < bestScore) { bestScore = score; best = (c, r); }
                }
            return best;
        }

        Lesson TourLesson() => new Lesson
        {
            Id = Tour, Title = "Museum walkthrough",
            Done = "That is the whole museum! Everything you just did works the same in Hall II. Replay this from Settings > Guided lessons.",
            // straight after the HUD lesson, or later at a quiet moment
            When = () => Tips.Done(G.Save, "hud") && G.Save.displayed.Count > 0 && !G.ClosedForCleaning
                         && (Calm() || (_justFinished == "hud" && Time.unscaledTime - _finishedAt < 3f && !G.TrayFull && !Panels.IsOpen && !CaseSheet.IsOpen)),
            Steps = () =>
            {
                var s = new List<Step>();
                s.Add(Explain("Let me walk you through every corner of the museum, once. At each place I will set up a small practice job so you try it yourself. The museum waits while we go."));

                // the work: crates, bench, displays
                s.AddRange(Visit(() => Station.In<CrateStation>(1), "First, walk to the shard crates",
                    $"The shard crates. When a case is open, its broken shards arrive here: {Act} to fill your satchel. The satchel holds a few at a time (an upgrade makes it bigger)."));
                s.AddRange(Visit(() => Station.In<BenchStation>(1, b => b.benchIndex == 0), "Now walk to the workbench",
                    $"The workbench. Put your shards on it, then {Act} to open the case sheet and rebuild the artifact. A finished artifact waits here for you to carry to the hall."));
                s.AddRange(Visit(() => Station.All.OfType<PedestalStation>().Where(p => p.hall == 1 && !p.cabinet).OrderBy(p => p.CellDistance(Player)).FirstOrDefault(),
                    "Walk to a display pedestal in the hall",
                    "A display pedestal. Carry a finished artifact here to put it on show: visitors come to see it and your rating goes up. Small artifacts go in the glass cabinet instead."));
                s.AddRange(Visit(() => First<BoothStation>(), "Walk to the ticket booth",
                    $"The ticket booth. Visitors pay here; when coins pile up on the counter, {Act} to collect them. Sam, the ticket clerk, can do it for you."));

                // cleaning: a practice dirty patch (unless the dirty-floor lesson already taught it)
                if (!Tips.Done(G.Save, Tips.Litter) && !Tips.Done(G.Save, Tips.Closed)) s.Add(new Step
                {
                    Text = () => "Watch out: a visitor just walked mud in! Dirt puts visitors off, and too much closes the museum. Let us clean it.",
                    World = () => LitterManager.Nearest(Player, null), Next = true,
                    OnStart = () => { _moppedAtTour = LitterStation.MoppedByPlayer; var cell = CellNearPlayer(); if (cell != null && G.Litter == 0) LitterManager.Drop(cell.Value); },
                });
                if (!Tips.Done(G.Save, Tips.Litter) && !Tips.Done(G.Save, Tips.Closed))
                {
                    s.Add(new Step { Text = () => $"Walk to the blue mop bucket (follow the golden lights) and {Act} to take the mop.",
                                     World = () => First<MopStation>(), Done = () => G.HasMop });
                    s.Add(new Step { Text = () => "Now walk over the dirty patch: the mop cleans it as you pass.",
                                     World = () => LitterManager.Nearest(Player, null), Done = () => LitterStation.MoppedByPlayer > _moppedAtTour || G.Litter == 0 });
                    s.Add(PutMopBack());
                }
                else s.AddRange(Visit(() => First<MopStation>(), "Walk to the blue mop bucket",
                    $"The mop bucket. {ActStart} to take the mop; with it in hand, any dirt you walk over is cleaned. When the floor is clean, bring it back here and {Act} to put it away."));

                // the storeroom and a collector: a practice piece, stored, taken out and sold
                s.AddRange(Visit(() => First<StoreroomStation>(), "Walk to the Storeroom: the tall shelf in the workshop with the teal sign",
                    "The Storeroom. Once a hall is complete, its bench makes copy pieces that collectors buy. You keep those pieces here until a collector asks for one. (Artifacts on display stay in the hall: the storeroom is only for these copies.)"));
                s.Add(new Step
                {
                    Text = () => $"Here is a practice piece: a copy of the {PieceName()}. It is in your hands now. {ActStart} at the Storeroom to put it on the shelf.",
                    World = () => First<StoreroomStation>(),
                    OnStart = () =>
                    {
                        _practicePiece = G.Save.displayed.FirstOrDefault();
                        _handedPiece = false;
                        if (_practicePiece != null && !G.TrayFull && !G.Save.storeroom.Contains(_practicePiece))
                        { G.Save.carriedCommission = _practicePiece; _handedPiece = true; G.Persist(); }
                    },
                    Done = () => _practicePiece == null || (!G.CarryingPiece && G.Save.storeroom.Contains(_practicePiece)),
                });
                s.Add(new Step
                {
                    Text = () => "Stored! Now a collector is coming in. Watch their thought cloud: the picture is the piece they want.",
                    World = () => _practice != null ? _practice.Counter : First<CounterStation>(),
                    OnStart = () =>
                    {
                        if (_practicePiece == null) return;
                        if (_practice == null || _practice.WasServed || !Collector.Waiting.Contains(_practice))
                        {
                            _practice = CollectorManager.Send(_practicePiece, practice: true);
                            if (_practice != null) _practice.GiftPiece = _handedPiece;
                        }
                    },
                    RunWorld = () => true,                                     // they have to walk in
                    Done = () => _practice == null || _practice.AtCounter,
                });
                s.Add(new Step { Text = () => Panels.OpenName == "Storeroom"
                                     ? $"This is everything on your shelves. The collector wants the {PieceName()}: click Take beside it."
                                     : $"They want the {PieceName()}, and it is in your Storeroom. Walk back to the Storeroom and {Act} to open it.",
                                 World = () => First<StoreroomStation>(), Ui = () => StoreTake(_practicePiece),
                                 Done = () => _practice == null || G.CarryingPiece });
                s.Add(new Step { Text = () => $"Now take it to the collector at the counter beside the ticket booth and {Act} to hand it over.",
                                 World = () => _practice != null ? _practice.Counter : null, Done = () => _practice == null || _practice.WasServed });
                s.Add(new Step { Next = true, Text = () => _practice != null && _practice.WasServed
                    ? "Sold! That is how every collector order works: the bench makes the piece, you store it or hand it straight over, and they pay. A Courier (Staff) can carry pieces for you."
                    : "Collectors come once a hall is complete: they wait at the counter by the ticket booth, and you bring them the piece from the Storeroom." });

                // the Upgrades desk and the Staff
                s.Add(new Step { Text = () => $"Walk to the Upgrades desk beside Dr. Nadia (follow the golden lights) and {Act} to open it.",
                                 World = () => First<DeskStation>(), Done = () => Panels.OpenName == "Upgrades" });
                s.Add(Explain("Upgrades make you faster and your museum better. Each card shows what it changes and its price; buy with the gold button when you have the coins.",
                              () => UI("Panel Upgrades", "Grid")));
                s.Add(new Step { Text = () => "Click the Staff tab.", Ui = () => UI("Panel Upgrades", "Tab Staff"),
                                 Done = () => Panels.OpenName == "Upgrades" && Panels.UpgradeTab == 1 });
                s.Add(Explain("Your staff: the Restorer works the bench, the Courier carries collector pieces, the Cleaner mops, the Digger brings shards and Sam sells tickets. Hire them as you grow.",
                              () => UI("Panel Upgrades", "Grid")));
                s.Add(new Step { Text = () => "Close Upgrades with the X button.", Ui = () => UI("Panel Upgrades", "Close"), Done = () => Panels.OpenName != "Upgrades" });

                // the Journal
                s.Add(new Step { Text = () => "Click the Journal button at the top right.", Ui = () => UI("Journal"), Done = () => Panels.OpenName == "Journal" });
                s.Add(Explain("The Journal has a page with a short clip for every part of the game, the clues for spotting forgeries, and all your cases. Open it whenever you forget something.",
                              () => UI("Panel Journal", "Scroll")));
                s.Add(new Step { Text = () => "Close the Journal with the X button.", Ui = () => UI("Panel Journal", "Close"), Done = () => Panels.OpenName != "Journal" });

                // night tours and Hall II
                s.AddRange(Visit(() => Station.In<TourStation>(1), "Walk to the lantern by the entrance",
                    "The lantern. At night, start a lantern tour here: lead the group to the glowing displays and they leave tips."));
                s.Add(Explain("Last thing: the rope on the right of the hall closes the corridor to Hall II, the Roman wing. Put all 8 Hall I artifacts on display and it opens, with a dig yard and new cases."));
                return s;
            }
        };

        string PieceName() => _practicePiece != null && G.Cases.TryGetValue(_practicePiece, out var c) ? c.Name : "first artifact";

        // ------------------------------------------------------------------ running
        void Update()
        {
            var g = G;
            if (g == null) return;
            if (Autopilot.On && !Autopilot.FollowsGuide)         // the autopilot plays on its own: no lessons, no pause
            {
                if (_lesson != null) { _lesson = null; Hide(); }
                Resume();
                return;
            }
            if (_lesson == null)
            {
                foreach (var l in _lessons)
                {
                    if (Tips.Done(g.Save, l.Id) || !SafeWhen(l)) continue;
                    // the first case's walk comes first (closing for cleaning is urgent: it may happen during Hall II's)
                    if (l.Id != "case" && l.Id != Tips.Closed && Hud.OnboardingStep != GuideStep.None) continue;
                    // never interrupt someone carrying an artifact or a finished piece: let them put it down first
                    // (the orders lesson is about carrying pieces, so it may start)
                    // (the orders lesson is about carrying pieces; closing is urgent and the mop works with full hands)
                    if (l.Id != "case" && l.Id != Tips.Orders && l.Id != Tips.Closed && (g.CarryingArtifact || g.CarryingPiece)) continue;
                    Begin(l);
                    break;
                }
            }
            if (_lesson != null && _lesson.Id == "case" && !CaseSheet.IsOpen)
            {
                // the player made the first choice and only the closing "Well done" card was left: that counts as done
                // (playtest: the guide came back for every new artifact when the sheet closed before Next was clicked)
                if (_i >= _steps.Count - 1 || CaseSheet.Accepted > _acceptedAtBegin) Finish();
                else
                {
                    _lesson = null; _steps = null; _target = null;  // left before the first choice: it starts again next time
                    Hide();
                }
            }
            if (_lesson != null)
            {
                while (_i < _steps.Count && (_nextClicked || SafeDone(_steps[_i])))
                {
                    _nextClicked = false;
                    _i++;
                    StepStarted();
                }
                if (_i >= _steps.Count) Finish();
            }
            bool runWorld = _lesson != null && _steps[_i].RunWorld != null && _steps[_i].RunWorld();
            // the first case's guide pauses the museum only in Hall I (the very first minutes); a later hall's
            // first-case guide (Hall II: dig, wash, restore) lets the museum run (playtest decision)
            bool hold = (_lesson != null && !runWorld) || Hud.OnboardingStep != GuideStep.None && !g.Save.tutorialDone && !Panels.IsOpen;
            if (hold) Pause(); else Resume();
            if (_lesson != null) Draw(); else Hide();
        }

        static bool SafeWhen(Lesson l) { try { return l.When(); } catch (Exception) { return false; } }
        static bool SafeDone(Step s) { try { return s.Done != null && s.Done(); } catch (Exception) { return false; } }

        int _acceptedAtBegin;                                   // CaseSheet.Accepted counts for the whole session

        void Begin(Lesson l)
        {
            _lesson = l;
            _acceptedAtBegin = CaseSheet.Accepted;
            _unlocksAtLesson = G.Save.unlocks.Count;
            _steps = l.Steps();
            _i = 0;
            _nextClicked = false;
            StepStarted();
            AudioManager.Play("hint");
        }

        void StepStarted()
        {
            _coinsAtStart = G.Save.coins;
            _countAtStart = _lesson == null ? 0
                          : _lesson.Id == "case" ? CaseSheet.Accepted
                          : _lesson.Id == Tips.Litter ? LitterStation.MoppedByPlayer
                          : G.Save.unlocks.Count;
            _stepShown = 0f;
            _full = null;
            if (_lesson != null && _steps != null && _i < _steps.Count && _steps[_i].OnStart != null)
            {
                try { _steps[_i].OnStart(); } catch (Exception e) { Debug.LogException(e); }
            }
            if (_i > 0 && _i < (_steps?.Count ?? 0)) AudioManager.Play("ui_tap");
        }

        string _justFinished;
        float _finishedAt;

        void Finish()
        {
            _justFinished = _lesson.Id; _finishedAt = Time.unscaledTime;
            Tips.MarkDone(G.Save, _lesson.Id);
            if (_lesson.Id == Tips.Closed) Tips.MarkDone(G.Save, Tips.Litter);   // it taught the mop as well
            if (_lesson.Id == Tour)                                             // the walkthrough covered these too
            {
                Tips.MarkDone(G.Save, Tips.Litter);
                Tips.MarkDone(G.Save, Tips.Staff);
            }
            G.Say(_lesson.Done);
            AudioManager.Play("unlock");
            G.Persist();
            _lesson = null;
            _steps = null;
            _target = null;
            Hide();
        }

        void Pause()
        {
            if (_paused) { Physics2D.Simulate(Mathf.Min(Time.unscaledDeltaTime, 0.05f)); return; }
            _paused = true;
            _savedScale = Time.timeScale > 0f ? Time.timeScale : 1f;
            Time.timeScale = 0f;                                         // visitors, staff, collectors and the clock stop
            Physics2D.simulationMode = SimulationMode2D.Script;          // ...but Maya still walks (stepped here)
            Holding = true;
        }

        void Resume()
        {
            if (!_paused) return;
            _paused = false;
            if (Time.timeScale == 0f) Time.timeScale = _savedScale;      // the autopilot may have set its own speed meanwhile
            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
            Holding = false;
        }

        // ------------------------------------------------------------------ drawing
        void BuildUi()
        {
            var go = new GameObject("Coach Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(transform, false);
            go.layer = LayerMask.NameToLayer("UI");
            _canvas = go.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 30;                                   // above the HUD, panels and the case sheet
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            _root = (RectTransform)go.transform;

            for (int k = 0; k < 4; k++)
            {
                _edges[k] = UIFactory.Panel(_root, "Frame " + k, new Color(1f, 0.8f, 0.25f, 1f), null);
                _edges[k].raycastTarget = false;
            }
            _arrow = UIFactory.Picture(_root, "Arrow", UIFactory.UISprite("coach_arrow"), Color.white).rectTransform;
            _arrow.GetComponent<Image>().raycastTarget = false;
            _arrow.sizeDelta = new Vector2(96, 96);
            _arrow.anchorMin = _arrow.anchorMax = new Vector2(0.5f, 0.5f);

            // Dark card, gold title, white text: it stands out on the cream panels, the case sheet and the hall alike.
            var shadow = UIFactory.Panel(_root, "Lesson Shadow", new Color(0f, 0f, 0f, 0.28f), "pill");
            shadow.raycastTarget = false;
            _shadow = shadow.rectTransform;
            var border = UIFactory.Panel(_root, "Lesson Border", Palette.Gold, "pill");   // a gold rim: visible on any background
            border.raycastTarget = false;
            _border = border.rectTransform;
            var card = UIFactory.Panel(_root, "Lesson Card", new Color(0.17f, 0.13f, 0.1f, 0.97f), "pill");
            _card = card.rectTransform;
            _cardImg = card;
            _title = UIFactory.Label(_card, "Title", "", 19, Palette.Gold, UIFactory.Heading);
            _title.rectTransform.Place(0, 1, 1, 1, 36, -46, 36, 16);
            _title.raycastTarget = false;
            _text = UIFactory.Label(_card, "Text", "", 25, Color.white, UIFactory.Body, TextAnchor.UpperLeft);
            _text.supportRichText = true;
            _text.raycastTarget = false;
            _next = UIFactory.MakeButton(_card, "Next", "Next  ›", Palette.Gold, Palette.Ink, () => { _nextClicked = true; AudioManager.Play("ui_tap"); }, 28);
            _next.GetComponent<RectTransform>().Box(1f, 0.5f, -26, 0, 150, 64);
            Hide();
        }

        void Hide()
        {
            if (_root == null) return;
            _card.gameObject.SetActive(false);
            _shadow.gameObject.SetActive(false);
            _border.gameObject.SetActive(false);
            _arrow.gameObject.SetActive(false);
            foreach (var e in _edges) e.gameObject.SetActive(false);
            _target = null;
        }

        void Draw()
        {
            var step = _steps[_i];
            _target = step.World?.Invoke();
            var ui = step.Ui?.Invoke();
            if (ui != null && !ui.gameObject.activeInHierarchy) ui = null;

            // text: typed out, like the first-case guide
            string line = step.Text();
            if (line != _full) { _full = line; _stepShown = 0f; }
            _stepShown = Mathf.Min(line.Length, _stepShown + Time.unscaledDeltaTime * 70f);
            _text.text = line.Substring(0, (int)_stepShown);
            string pause = (step.RunWorld != null && step.RunWorld()) ? "" : "   ·   museum paused";
            _title.text = $"DR. NADIA  ·  {_lesson.Title.ToUpperInvariant()}  ·  STEP {_i + 1} OF {_steps.Count}{pause}";
            _next.gameObject.SetActive(step.Next);
            _card.gameObject.SetActive(true);
            _shadow.gameObject.SetActive(true);
            _border.gameObject.SetActive(true);

            // The case sheet only leaves a slim strip at the top (between its title and the Hint button): a compact
            // card there, smaller type, so it never spills over the case file, the board or the shards.
            bool compact = CaseSheet.IsOpen;
            // colours that stand out from what is behind: the case sheet is dark, so a light card there; a dark
            // card over the cream panels and the hall
            _cardImg.color = compact ? Palette.Cream : new Color(0.17f, 0.13f, 0.1f, 0.97f);
            _text.color = compact ? Palette.Ink : Color.white;
            _title.color = compact ? Palette.Hex("B07A1E") : Palette.Gold;
            float cardW = compact ? 1060f : CardWidth;
            _text.fontSize = compact ? 22 : 25;
            _title.fontSize = compact ? 16 : 19;
            _title.rectTransform.Place(0, 1, 1, 1, 30, compact ? -34 : -46, 30, compact ? 10 : 16);
            var nextRt = _next.GetComponent<RectTransform>();
            nextRt.sizeDelta = compact ? new Vector2(128f, 52f) : new Vector2(150f, 64f);
            // size: as tall as the whole line needs (measured once, so the card does not grow while it types)
            float textW = cardW - 60f - (step.Next ? (compact ? 150f : 190f) : 0f);
            var settings = _text.GetGenerationSettings(new Vector2(textW, 0f));
            float textH = _text.cachedTextGeneratorForLayout.GetPreferredHeight(line, settings) / _text.pixelsPerUnit;
            float h = compact ? Mathf.Max(84f, 38f + textH + 10f) : Mathf.Max(step.Next ? 112f : 96f, 56f + textH + 20f);
            _card.sizeDelta = new Vector2(cardW, h);
            _text.rectTransform.anchorMin = new Vector2(0f, 1f); _text.rectTransform.anchorMax = new Vector2(0f, 1f);
            _text.rectTransform.pivot = new Vector2(0f, 1f);
            _text.rectTransform.anchoredPosition = new Vector2(30f, compact ? -38f : -52f);
            _text.rectTransform.sizeDelta = new Vector2(textW, textH + 6f);

            // where: away from the thing it points at, and never over a panel's buttons
            Rect r = default;
            bool hasUi = ui != null && ToLocal(ui, out r);
            float half = _root.rect.height * 0.5f;
            bool panelUp = CaseSheet.IsOpen || Panels.IsOpen;
            bool top;
            if (panelUp) top = !(hasUi && r.center.y > half * 0.64f);   // panels leave a strip free at the very top
            else top = hasUi && r.center.y < 0f;                        // in the hall: away from the target, else at the bottom
            _card.anchorMin = _card.anchorMax = new Vector2(0.5f, top ? 1f : 0f);
            _card.pivot = new Vector2(0.5f, top ? 1f : 0f);
            if (compact) top = true;
            float y = compact ? -4f : panelUp ? (top ? -8f : 8f) : (top ? -132f : 150f);
            float x = compact ? -40f : panelUp || top ? 0f : -170f;                    // hall, bottom: clear of the action button
            _card.anchoredPosition = new Vector2(x, y);
            _shadow.anchorMin = _card.anchorMin; _shadow.anchorMax = _card.anchorMax; _shadow.pivot = _card.pivot;
            _shadow.sizeDelta = _card.sizeDelta;
            _shadow.anchoredPosition = _card.anchoredPosition + new Vector2(6f, -8f);
            _border.anchorMin = _card.anchorMin; _border.anchorMax = _card.anchorMax; _border.pivot = new Vector2(0.5f, 0.5f);
            _border.sizeDelta = _card.sizeDelta + new Vector2(8f, 8f);
            _border.anchoredPosition = _card.anchoredPosition + new Vector2(0f, (top ? -1f : 1f) * _card.sizeDelta.y * 0.5f);
            float pulse = 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 5f);

            // big areas (the board, the shard tray, a whole panel) get the glowing frame only: an arrow above them
            // would sit on their heading
            _arrow.gameObject.SetActive(hasUi && r.width < 520f && r.height < 300f);
            foreach (var e in _edges) e.gameObject.SetActive(hasUi);
            if (!hasUi) return;
            const float pad = 10f, th = 6f;
            var c = new Color(1f, 0.8f, 0.25f, pulse);
            Edge(0, r.xMin - pad - th, r.yMax + pad, r.width + 2 * (pad + th), th, c);   // top
            Edge(1, r.xMin - pad - th, r.yMin - pad - th, r.width + 2 * (pad + th), th, c);   // bottom
            Edge(2, r.xMin - pad - th, r.yMin - pad, th, r.height + 2 * pad, c);   // left
            Edge(3, r.xMax + pad, r.yMin - pad, th, r.height + 2 * pad, c);   // right
            float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) * 14f;
            bool below = r.yMax + 120f > half;                                     // no room above: point up from below
            _arrow.localRotation = Quaternion.Euler(0, 0, below ? 180f : 0f);
            _arrow.anchoredPosition = new Vector2(r.center.x, below ? r.yMin - pad - 56f - bob : r.yMax + pad + 56f + bob);
        }

        void Edge(int k, float x, float y, float w, float h, Color c)
        {
            var rt = _edges[k].rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            _edges[k].color = c;
        }

        /// <summary>A UI element's rectangle in this canvas' local space (origin at the centre).</summary>
        bool ToLocal(RectTransform target, out Rect r)
        {
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);     // the HUD is a screen-space overlay: world corners are screen pixels
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, corners[0], null, out var a);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, corners[2], null, out var b);
            r = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            return r.width > 1f && r.height > 1f;
        }

        /// <summary>Finds an active UI element by names along its path (each name anywhere below the previous one).</summary>
        static RectTransform UI(params string[] path)
        {
            if (Hud.I == null || Hud.I.Root == null) return null;
            Transform at = Hud.I.Root;
            foreach (var name in path)
            {
                at = FindActive(at, name);
                if (at == null) return null;
            }
            return at as RectTransform;
        }

        static Transform FindActive(Transform root, string name)
        {
            for (int k = 0; k < root.childCount; k++)
            {
                var ch = root.GetChild(k);
                if (!ch.gameObject.activeSelf) continue;
                if (ch.name == name) return ch;
            }
            for (int k = 0; k < root.childCount; k++)
            {
                var ch = root.GetChild(k);
                if (!ch.gameObject.activeSelf) continue;
                var found = FindActive(ch, name);
                if (found != null) return found;
            }
            return null;
        }
    }
}
