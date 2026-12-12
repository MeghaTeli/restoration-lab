// Assets/Scripts/Presentation/Systems/Game.cs
// The one MonoBehaviour that owns the game state. Everything else asks Game.I to do things
// and listens to Game.I.Changed to redraw. Rules are delegated to RL.Core (CaseRules, Balance, Progression).
using System;
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    [DefaultExecutionOrder(-100)]
    public class Game : MonoBehaviour
    {
        public static Game I { get; private set; }

        [Tooltip("Resources path of the hall layout")] public string hallLayout = "Halls/hall_egypt";
        [Tooltip("Resources path of the curator requests")] public string curatorFile = "Halls/curator_egypt";

        public SaveData Save { get; private set; }
        public readonly Dictionary<string, CaseDef> Cases = new Dictionary<string, CaseDef>();
        public List<string> Catalog { get; private set; }
        public List<CuratorRequest> Requests { get; private set; }
        public HallLayout Layout { get; private set; }

        public CaseDef ActiveCase { get; private set; }
        public CaseState ActiveState { get; private set; }

        /// <summary>Raised after any change; views redraw from Game.I. Cheap enough to call often.</summary>
        public event Action Changed;
        /// <summary>One-line message for the toast (text).</summary>
        public event Action<string> Toast;
        /// <summary>World-space coin pop: position, amount.</summary>
        public event Action<Vector3, string, Color> Pop;
        /// <summary>The case sheet should show this feedback line (text, good?).</summary>
        public event Action<string, bool> SheetFeedback;
        /// <summary>A case was just finished: its definition, quality (1-3) and final state (for the restored card).</summary>
        public event Action<CaseDef, int, CaseState> CaseRestored;

        float _ticketTimer, _saveTimer;
        public double OfflineCoinsOnStart { get; private set; }

        // ------------------------------------------------------------------ lifecycle
        void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            Application.targetFrameRate = 60;
            if (GetComponent<PerfOverlay>() == null) gameObject.AddComponent<PerfOverlay>();   // F3 (Day 24)
            LoadContent();
            SaveSystem.Frozen = false;                 // a new scene: saving is safe again (guide demo swap)
            Save = SaveSystem.Load() ?? SaveCodec.Fresh();
            double away = SaveCodec.SecondsAway(Save, DateTime.UtcNow);
            long offline = Balance.OfflineCoins(Save.rating, DisplayedCount, away);
            if (offline > 0 && away > 60) { Save.coins += offline; OfflineCoinsOnStart = offline; }
            EnsureActiveCase();
            CheckCurator();                    // older saves: pay or retire a request that is already settled
            EconomyLog.Begin(this, fresh: Save.playSeconds <= 0);
            if (GetComponent<PlaytestLog>() == null) gameObject.AddComponent<PlaytestLog>();   // -playtest (Day 27)
            if (GetComponent<ScreenshotKey>() == null) gameObject.AddComponent<ScreenshotKey>(); // F12 (Day 29)
        }

        void LoadContent()
        {
            var cat = Resources.Load<TextAsset>("Cases/catalog");
            if (cat == null) throw new Exception("Missing Assets/Resources/Cases/catalog.json");
            Catalog = CaseLoader.ParseCatalog(cat.text);
            foreach (var id in Catalog)
                Cases[id] = CaseLoader.Parse(Resources.Load<TextAsset>("Cases/" + id).text);
            var cur = Resources.Load<TextAsset>(curatorFile);
            Requests = cur != null ? Curator.Parse(cur.text) : new List<CuratorRequest>();
            Layout = HallLayout.Parse(Resources.Load<TextAsset>(hallLayout).text);
        }

        void Update()
        {
            // Tickets: one ticket every 60 / visitors-per-minute seconds, at most 9 waiting.
            if (!ClosedForCleaning) _ticketTimer += Time.deltaTime;        // closed: nobody buys a ticket
            double every = Balance.SecondsPerTicket(Save.rating, DisplayedCount) / Balance.Cleanliness(Litter);
            if (_ticketTimer >= every)
            {
                _ticketTimer = 0f;
                if (Save.ticketsWaiting < Balance.MaxTicketsWaiting) { Save.ticketsWaiting++; Changed?.Invoke(); }
            }
            _saveTimer += Time.unscaledDeltaTime;
            if (_saveTimer > 30f) { _saveTimer = 0f; Persist(); }
            Save.playSeconds += Time.unscaledDeltaTime;
            EconomyLog.Tick(this);
        }

        void OnApplicationPause(bool paused) { if (paused) Persist(); }
        void OnApplicationQuit() => Persist();

        public void Persist()
        {
            if (Save == null) return;
            WriteActiveToSave();
            Save.lastOnlineUtc = DateTime.UtcNow.ToString("o");
            SaveSystem.Write(Save);
        }

        // ------------------------------------------------------------------ queries
        public int DisplayedCount => Save.displayed.Count;
        public int Capacity => Balance.SatchelCapacity(Save.unlocks);
        public bool CarryingArtifact => Save.carriedArtifact.Count > 0;
        /// <summary>A commission piece on the tray, on its way to the booth to be sold.</summary>
        public bool CarryingPiece => !string.IsNullOrEmpty(Save.carriedCommission);
        /// <summary>The tray holds something: an artifact for display or a commission piece to sell.</summary>
        public bool TrayFull => CarryingArtifact || CarryingPiece;
        /// <summary>What the tray shows: the artifact, else the commission piece (both are case ids), else null.</summary>
        public string OnTray => CarryingArtifact ? Save.carriedArtifact[0] : CarryingPiece ? Save.carriedCommission : null;
        /// <summary>Shards in the satchel, clean and dirty (the capacity counts both).</summary>
        public int Carried => Excavation.Carried(Save);
        public bool HandsFree => Carried == 0 && !TrayFull;
        /// <summary>Litter on the floor right now (LitterManager): fewer visitors until it is swept.</summary>
        public int Litter { get; private set; }
        /// <summary>The player carries the mop (MopStation): walking over dirty floor cleans it. Not saved.</summary>
        public bool HasMop { get; set; }
        /// <summary>Too much litter: the museum is closed (no visitors, no tickets) until it is clean enough.</summary>
        public bool ClosedForCleaning { get; private set; }
        public float VisitorsPerMinute => ClosedForCleaning ? 0f : Balance.VisitorsPerMinute(Save.rating, DisplayedCount) * Balance.Cleanliness(Litter);

        /// <summary>LitterManager reports the litter on the floor; this opens and closes the museum.</summary>
        bool _warned;
        public void SetLitter(int litter)
        {
            int before = Litter;
            Litter = litter;
            bool closed = Balance.ClosedForCleaning(litter, ClosedForCleaning);
            // one warning on the way up (5 of 8), again only after it was clean below the line
            if (litter < Balance.LitterWarn) _warned = false;
            else if (!_warned && !closed && litter > before)
            {
                _warned = true;
                AudioManager.Play("hint");
                Say(Tips.WarningText(litter));
            }
            if (closed != ClosedForCleaning)
            {
                ClosedForCleaning = closed;
                AudioManager.Play(closed ? "thud" : "unlock");
                Say(closed ? $"Closed for cleaning! {litter} dirty patches: no visitors come in until you mop it down to {Balance.LitterReopen} (or hire a Cleaner)."
                           : "Clean again: the museum is open and visitors are coming back.");
                EconomyLog.Note(this, closed ? $"closed for cleaning ({litter} dirty patches)" : "open again after cleaning");
            }
            Changed?.Invoke();
        }
        /// <summary>Shards in the satchel that no bench can take right now (the case already has all it needs, or
        /// there is no case): they go back to storage when you pick up an artifact, so they never block you.</summary>
        public bool SpareShards => Carried > 0 && (ActiveCase == null || ShardsDelivered >= ShardsRequired);
        public bool CanTakeArtifact => !TrayFull && (Carried == 0 || SpareShards);
        public int ShardsDelivered => Save.active?.shardsDelivered ?? 0;
        public int ShardsRequired => ActiveCase?.Shards.Count ?? 0;
        public bool CaseOpenable => ActiveCase != null && ShardsDelivered >= ShardsRequired && !Progression.NeedsBench2(ActiveCase, Save);
        public bool Has(string unlock) => Save.Has(unlock) || Save.settings.reviewerUnlock;
        public string NextPedestalArtifactType => CarryingArtifact ? Cases[Save.carriedArtifact[0]].Display : null;
        public int PedestalsFilled => DisplayOrder("pedestal").Count;

        // Day 24: every display asks "what do I show?" every frame. The answer only changes when something is put on
        // display (the list only grows) or the save is reset, so it is worked out once and kept until then.
        readonly Dictionary<string, List<string>> _orders = new Dictionary<string, List<string>>();
        SaveData _ordersSave; int _ordersCount = -1;

        /// <summary>Artifacts on one kind of display, in display order (Progression.DisplayOrder, cached).
        /// Shared list: read it, never change it.</summary>
        public List<string> DisplayOrder(string display)
        {
            if (_ordersSave != Save || _ordersCount != Save.displayed.Count)
            {
                _orders.Clear(); _open.Clear(); _ordersSave = Save; _ordersCount = Save.displayed.Count;
            }
            if (!_orders.TryGetValue(display, out var list)) _orders[display] = list = Progression.DisplayOrder(Save, Cases, display);
            return list;
        }
        /// <summary>Hall of a case or artifact id (1 if unknown).</summary>
        public int HallOf(string caseId) => caseId != null && Cases.TryGetValue(caseId, out var c) ? c.Hall : 1;
        /// <summary>The hall the next thing to do is in: the carried artifact, then one waiting on a bench, then the case.</summary>
        public int WorkHall => CarryingArtifact ? HallOf(Save.carriedArtifact[0])
                             : Save.waiting.Count > 0 ? HallOf(Save.waiting[0])
                             : ActiveCase != null ? ActiveCase.Hall : Progression.CurrentHall(Save, Cases);

        // ------------------------------------------------------------------ shards
        public void TakeShards(Vector3 at)
        {
            if (TrayFull) { Say(CarryingPiece ? "Your hands are full: put the piece in the storeroom or give it to a collector first." : "Your hands are full with an artifact. Take it to the hall first."); return; }
            int room = Capacity - Carried;
            if (room <= 0) { Say("Your satchel is full (" + Capacity + "). Upgrade it at the Upgrades desk."); return; }
            int n = Math.Min(room, Balance.ShardsPerCrateVisit);
            Save.carriedShards += n;
            AudioManager.Play("pickup");
            Pop?.Invoke(at, "+" + n + " shards", Palette.Teal);
            Changed?.Invoke();
        }

        /// <summary>One trowel stroke at a dig pit in the yard (Hall II). strokes is that pit's progress.
        /// Returns the dirty shards found, 0 until the find.</summary>
        public int DigShards(ref int strokes, Vector3 at)
        {
            if (TrayFull) { Say(CarryingPiece ? "Your hands are full: put the piece in the storeroom or give it to a collector first." : "Your hands are full with an artifact. Take it to the hall first."); return 0; }
            if (Carried >= Capacity) { Say("Your satchel is full (" + Capacity + "). Wash the shards at the basin and lay them out."); return 0; }
            int n = Excavation.Dig(Save, ref strokes, Capacity);
            AudioManager.Play("dig");
            if (n > 0)
            {
                AudioManager.Play("pickup");
                Pop?.Invoke(at, "+" + n + " muddy shard" + (n == 1 ? "" : "s"), Palette.Hex("C9955E"));
            }
            Changed?.Invoke();
            return n;
        }

        /// <summary>Wash every dirty shard at the basin. Returns how many.</summary>
        public int WashShards(Vector3 at)
        {
            int n = Excavation.Wash(Save);
            if (n == 0) return 0;
            AudioManager.Play("splash");
            Pop?.Invoke(at, n + " clean", Palette.Teal);
            Changed?.Invoke();
            return n;
        }

        /// <summary>Put carried (clean) shards into the bench pool. Returns how many were delivered.</summary>
        public int DeliverShards(Vector3 at)
        {
            if (ActiveCase == null || Save.carriedShards == 0) return 0;
            int need = ShardsRequired - ShardsDelivered;
            int n = Math.Min(need, Save.carriedShards);
            if (n <= 0) return 0;
            Save.carriedShards -= n;
            Save.active.shardsDelivered += n;
            AudioManager.Play("clink");
            Pop?.Invoke(at, ShardsDelivered + "/" + ShardsRequired, Palette.Teal);
            Changed?.Invoke();
            return n;
        }

        /// <summary>Digger staff: adds one shard straight to the bench pool.</summary>
        public void DiggerDelivers()
        {
            if (ActiveCase == null || ShardsDelivered >= ShardsRequired) return;
            Save.active.shardsDelivered++;
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ case actions
        void EnsureActiveCase()
        {
            string next = Progression.NextCase(Catalog, Save, Cases);
            if (next == null) { ActiveCase = null; ActiveState = null; Save.active = null; return; }
            if (Save.active == null || Save.active.caseId != next) Save.active = new ActiveCaseSave { caseId = next };
            ActiveCase = Cases[next];
            var a = Save.active;
            ActiveState = CaseState.FromSave(a.filled, a.flagged, a.stored, a.mistakes, a.hint);
        }

        void WriteActiveToSave()
        {
            if (ActiveCase == null || ActiveState == null || Save.active == null) return;
            var a = Save.active;
            a.filled = ActiveState.Filled.ToDictionary(kv => kv.Key, kv => kv.Value);
            a.flagged = ActiveState.Flagged.ToList();
            a.stored = ActiveState.Stored.ToList();
            a.mistakes = ActiveState.Mistakes;
            a.hint = ActiveState.HintLevel;
        }

        public ActionResult Act(string shardId, ActionKind kind, int bench = -1, string slot = null)
        {
            var r = CaseRules.TryAction(ActiveCase, ActiveState, shardId, kind, bench, slot);
            ActiveState = r.State;
            var sh = ActiveCase.Shard(shardId);
            var b = ActiveCase.Benches[Mathf.Clamp(bench, 0, ActiveCase.Benches.Count - 1)];
            var values = new Dictionary<string, string>
            {
                ["shard"] = shardId, ["slot"] = slot ?? "", ["tool"] = sh.Tool, ["bounty"] = Balance.ForgeryBounty.ToString(),
                ["mat"] = sh.Material, ["casemat"] = b.Material, ["style"] = Clues.StyleLetter(sh.Style), ["casestyle"] = Clues.StyleLetter(b.Style)
            };
            string text = Feedback.Text(r.FeedbackKey, values);
            if (r.Mistake)
            {
                Save.rating = Balance.ClampRating(Save.rating - Balance.MistakePenalty);
                text += "  Rating -" + Balance.MistakePenalty.ToString("0.00");
                AudioManager.Play("thud");
                Haptics.Buzz();
            }
            else if (r.Accepted)
            {
                switch (r.FeedbackKey)
                {
                    case "placed": AudioManager.Play("slot_snap"); AudioManager.Play("chime", 0.15f); break;
                    case "flagged":
                        AudioManager.Play("stamp");
                        Save.coins += Balance.ForgeryBounty; Save.researchNotes++; Save.forgeriesCaught++;
                        break;
                    default: AudioManager.Play("storage"); break;
                }
            }
            if (r.Clue != Clue.None && (r.Accepted || r.Mistake)) RecordJournal(r.Clue);
            SheetFeedback?.Invoke(text, r.Accepted);
            if (CaseRules.IsComplete(ActiveCase, ActiveState)) CompleteActiveCase();
            CheckCurator();
            Changed?.Invoke();
            return r;
        }

        public void RetrieveStored(string shardId)
        {
            ActiveState = CaseRules.Retrieve(ActiveState, shardId);
            AudioManager.Play("satchel");
            Changed?.Invoke();
        }

        public string RevealHint()
        {
            ActiveState = CaseRules.RevealHint(ActiveState);
            AudioManager.Play("hint");
            Changed?.Invoke();
            return ActiveCase.Hints[ActiveState.HintLevel - 1];
        }

        void CompleteActiveCase()
        {
            int q = CaseRules.Quality(ActiveState);
            Save.cases[ActiveCase.Id] = new CaseRecord { done = true, quality = q };
            if (q == 3) Save.perfectCases++;
            Save.waiting.Add(Progression.ArtifactId(ActiveCase));
            AudioManager.Play("fanfare");
            Say($"{ActiveCase.Name} restored: {new string('*', q)} ({q}/3). Carry it to the hall.");
            EconomyLog.Note(this, $"{ActiveCase.Id} finished, {q} stars");
            CaseRestored?.Invoke(ActiveCase, q, ActiveState);
            Save.active = null;
            EnsureActiveCase();
            Persist();
        }

        public void RecordJournal(Clue clue)
        {
            string key = clue.ToString();
            if (Save.journal.Contains(key)) return;
            Save.journal.Add(key);
            Say("New Journal entry: " + key.ToLowerInvariant() + ". Open the Journal to read it.");
        }

        // ------------------------------------------------------------------ artifacts
        public bool PickUpArtifact()
        {
            if (Save.waiting.Count == 0) return false;
            if (!CanTakeArtifact) { Say(CarryingPiece ? "Put the piece you carry in the storeroom first." : "Put your shards on the bench before carrying an artifact."); return false; }
            if (SpareShards) { Say(Carried + " spare shards go back to storage."); Save.carriedShards = 0; Save.carriedDirty = 0; }
            Save.carriedArtifact.Add(Save.waiting[0]);
            Save.waiting.RemoveAt(0);
            AudioManager.Play("pickup");
            Changed?.Invoke();
            return true;
        }

        /// <summary>Place the carried artifact on display (pedestal or cabinet). Courier calls this too.</summary>
        public bool DisplayArtifact(string artifactId, Vector3 at, bool fromCourier = false)
        {
            if (!Cases.TryGetValue(artifactId, out var c)) return false;
            if (!fromCourier) Save.carriedArtifact.Clear(); else Save.waiting.Remove(artifactId);
            Save.displayed.Add(artifactId);
            Onboarding.MarkToured(Save, c.Hall);   // the first display in a hall ends that hall's guide
            int q = Save.cases.TryGetValue(artifactId, out var rec) ? rec.quality : 1;
            float gain = Balance.RatingForDisplay(q);
            Save.rating = Balance.ClampRating(Save.rating + gain);
            AudioManager.Play("chime");
            Pop?.Invoke(at, "Rating +" + gain.ToString("0.0"), Palette.Teal);
            CheckCurator();
            Changed?.Invoke();
            Persist();
            bool hallDone = Progression.HallComplete(c.Hall, Save, Cases);
            if (ActiveCase == null) EnsureActiveCase();        // finishing a hall opens the next one's cases
            if (hallDone && ActiveCase == null && Save.waiting.Count == 0 && !CarryingArtifact)
                Say("Every hall is restored. Thank you, Conservator: the whole museum is open to the world.");
            else if (hallDone && c.Hall >= 2)
                Say("Hall II is fully restored. Rome lives again!");
            if (hallDone) Changed?.Invoke();
            return true;
        }

        /// <summary>Night tour tips and the end bonus (TourStation does the walking).</summary>
        public void TourPays(int coins, float rating, Vector3 at)
        {
            if (coins <= 0 && rating <= 0f) return;
            Save.coins += coins;
            if (rating > 0f) Save.rating = Balance.ClampRating(Save.rating + rating);
            AudioManager.Play("coin");
            Pop?.Invoke(at, "+" + coins + (rating > 0f ? "  Rating +" + rating.ToString("0.0") : ""), Palette.Gold);
            Changed?.Invoke();
        }

        // ------------------------------------------------------------------ economy
        public void CollectTickets(Vector3 at)
        {
            if (Save.ticketsWaiting <= 0) return;
            int coins = Save.ticketsWaiting * Balance.TicketPrice;
            Save.coins += coins;
            Save.ticketsWaiting = 0;
            AudioManager.Play("register");
            Pop?.Invoke(at, "+" + coins, Palette.Gold);
            Changed?.Invoke();
        }

        public bool CanBuy(UnlockDef u) =>
            !Save.Has(u.Id) && Save.coins >= u.Cost && (u.Requires == null || Save.Has(u.Requires)) && HallReady(u);

        /// <summary>A hall's restorer can only be hired once that hall is fully restored (its workshop is open).</summary>
        public bool HallReady(UnlockDef u) =>
            u.Id == "cleaner2" ? HallGate.Opened                  // the second cleaner works in Hall II: once it is open
                               : u.Hall == 0 || Workshop.Open(u.Hall, Save, Cases);

        public bool Buy(string unlockId)
        {
            var u = Balance.Unlock(unlockId);
            if (u == null || Save.Has(u.Id)) return false;
            if (u.Requires != null && !Save.Has(u.Requires)) { Say("Buy " + Balance.Unlock(u.Requires).Name + " first."); return false; }
            if (!HallReady(u)) { Say($"Opens when Hall {(u.Hall >= 2 ? "II" : "I")} is fully restored."); return false; }
            if (Save.coins < u.Cost) { Say("Not enough coins yet: " + u.Cost + " needed."); AudioManager.Play("thud"); return false; }
            Save.coins -= u.Cost;
            Save.unlocks.Add(u.Id);
            AudioManager.Play("unlock");
            Say(u.Name + ": " + u.Effect + ".");
            EconomyLog.Note(this, $"bought {u.Name} ({u.Cost})");
            Changed?.Invoke();
            Persist();
            return true;
        }

        /// <summary>Train every member of a staff role one level (faster walking and working).</summary>
        public bool TrainStaff(string role)
        {
            int lv = Staffing.Level(Save, role), cost = Balance.TrainCost(role, lv);
            if (!Staffing.Train(Save, role))
            {
                if (cost > 0 && Save.coins < cost) { Say("Not enough coins yet: " + cost + " needed."); AudioManager.Play("thud"); }
                return false;
            }
            AudioManager.Play("unlock");
            Say($"{StaffName(role)} trained to level {lv + 1}: {Balance.StaffSpeed(lv + 1):0.##}x speed.");
            EconomyLog.Note(this, $"trained {role} to level {lv + 1} ({cost})");
            Changed?.Invoke(); Persist();
            return true;
        }

        public static string StaffName(string role) => role switch
        {
            "digger" => "Digger", "courier" => "Courier", "clerk" => "Ticket clerk", "cleaner" => "Cleaners", "restorer" => "Restorers", _ => role
        };

        // ------------------------------------------------------------------ endless play: commissions
        /// <summary>The hall is fully restored, so its bench takes commissions (cached like DisplayOrder).</summary>
        public bool WorkshopOpen(int hall)
        {
            DisplayOrder("pedestal");                       // refreshes the cache when something new is displayed
            if (!_open.TryGetValue(hall, out bool open)) _open[hall] = open = Workshop.Open(hall, Save, Cases);
            return open;
        }
        readonly Dictionary<int, bool> _open = new Dictionary<int, bool>();

        /// <summary>The bench of this hall is doing commission work now (hall finished, no case or artifact of its own).</summary>
        public bool CommissionsAt(int hall) =>
            WorkshopOpen(hall) && (ActiveCase == null || ActiveCase.Hall != hall) && !(Save.waiting.Count > 0 && HallOf(Save.waiting[0]) == hall);
        public WorkshopSave WorkshopAt(int hall) => Workshop.Get(Save, hall);

        /// <summary>Lay clean shards on a finished hall's bench for its commission.</summary>
        public int DeliverToWorkshop(int hall, Vector3 at)
        {
            var w = WorkshopAt(hall);
            int n = Workshop.Deliver(w, Save.carriedShards);
            if (n <= 0) return 0;
            Save.carriedShards -= n;
            AudioManager.Play("clink");
            Pop?.Invoke(at, w.shards + "/" + Balance.CommissionShards, Palette.Teal);
            Changed?.Invoke();
            return n;
        }

        /// <summary>Digger staff: shards straight onto a commission bench.</summary>
        public void DiggerDeliversToWorkshop(int hall, int n)
        {
            if (Workshop.Deliver(WorkshopAt(hall), n) > 0) Changed?.Invoke();
        }

        /// <summary>Restoration work on a commission: a press by you, or a restorer's seconds.</summary>
        public void WorkOnCommission(int hall, float amount, Vector3 at, bool byHand)
        {
            var w = WorkshopAt(hall);
            float before = Workshop.Progress(w);
            string done = Workshop.Work(w, amount, Cases);
            if (byHand) AudioManager.Play("slot_snap");
            if (done != null)
            {
                AudioManager.Play("chime");
                Pop?.Invoke(at, "Piece ready", Palette.Teal);
                if (byHand) Say(CollectorWants(done) != null
                    ? $"Finished: the {Cases[done].Name} piece. A collector is waiting for it at the counter by the ticket booth!"
                    : $"Finished: a piece in the style of the {Cases[done].Name}. Keep it in the storeroom (Hall I workshop shelves) until a collector asks for it.");
                Changed?.Invoke();
            }
            else if (byHand || (int)(before * 10) != (int)(Workshop.Progress(w) * 10)) Changed?.Invoke();   // restorers: every 10%
        }

        /// <summary>Pick a finished commission piece up from a bench.</summary>
        public bool TakeCommission(int hall)
        {
            if (TrayFull) return false;
            var w = WorkshopAt(hall);
            string id = Workshop.Take(w, w.ready.Find(x => CollectorWants(x) != null));   // a collector's piece first
            if (id == null) return false;
            Save.carriedCommission = id;
            AudioManager.Play("pickup");
            Say(CollectorWants(id) != null ? $"The {Cases[id].Name} piece: a collector is waiting for it at the counter by the ticket booth."
                                           : $"The {Cases[id].Name} piece: keep it in the storeroom (the tall shelves in the Hall I workshop).");
            Changed?.Invoke();
            return true;
        }

        /// <summary>Courier staff: takes a piece off a bench, this one if given (null if none).</summary>
        public string CourierTakesCommission(int hall, string want = null)
        {
            string id = Workshop.Take(WorkshopAt(hall), want);
            if (id != null) Changed?.Invoke();
            return id;
        }

        // ------------------------------------------------------------------ the storeroom and collectors
        /// <summary>The collector waiting at a counter who wants this piece, or null.</summary>
        public Collector CollectorWants(string id) =>
            string.IsNullOrEmpty(id) ? null : Collector.Waiting.FirstOrDefault(c => c.Wish == id && c.AtCounter);

        /// <summary>Put the piece in your hands in the storeroom.</summary>
        public bool StorePiece(Vector3 at)
        {
            if (!CarryingPiece) return false;
            if (Storeroom.Full(Save)) { Say($"The storeroom is full ({Balance.StoreroomSize} pieces): wait for collectors to buy some."); return false; }
            string id = Save.carriedCommission;
            Storeroom.Put(Save, id);
            Save.carriedCommission = null;
            AudioManager.Play("storage");
            Pop?.Invoke(at, Save.storeroom.Count + "/" + Balance.StoreroomSize, Palette.Teal);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Take a piece out of the storeroom (the one a waiting collector wants).</summary>
        public bool TakeFromStoreroom(string want)
        {
            if (TrayFull) return false;
            string id = Storeroom.Take(Save, want);
            if (id == null) return false;
            Save.carriedCommission = id;
            AudioManager.Play("pickup");
            Say(CollectorWants(id) != null ? $"The {Cases[id].Name} piece: take it to the collector at the counter."
                                           : $"The {Cases[id].Name} piece. No collector is asking for it yet: put it back on the shelf, or keep it until one comes.");
            Changed?.Invoke();
            return true;
        }

        /// <summary>Courier staff: a piece out of the storeroom (null if it is not there).</summary>
        public string CourierTakesFromStoreroom(string want)
        {
            string id = Storeroom.Take(Save, want);
            if (id != null) Changed?.Invoke();
            return id;
        }

        /// <summary>Courier staff: a piece into the storeroom. False when full (they keep carrying it).</summary>
        public bool CourierStores(string id)
        {
            if (!Storeroom.Put(Save, id)) return false;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Hand a piece to a collector: yours (courierPiece = null) or one the Courier brings. They pay.</summary>
        public bool GiveToCollector(Collector who, Vector3 at, string courierPiece = null)
        {
            string id = courierPiece ?? Save.carriedCommission;
            if (who == null || string.IsNullOrEmpty(id) || id != who.Wish || !Cases.TryGetValue(id, out var c)) return false;
            if (courierPiece == null) Save.carriedCommission = null;
            bool gift = who.Practice && who.GiftPiece;
            int coins = gift && Save.practiceSold ? 0 : Workshop.Price(c.Hall, Save.rating);   // replaying the walkthrough: no free money
            if (gift) Save.practiceSold = true;
            Save.coins += coins;
            if (!who.Practice) Save.commissionsSold++;                // the walkthrough's practice sale is not a real order
            AudioManager.Play("register");
            Pop?.Invoke(at, "+" + coins, Palette.Gold);
            if (courierPiece == null) Say($"Sold to the collector: the {c.Name} piece, {UIFactory.Coins(coins)} coins.");
            EconomyLog.Note(this, $"collector bought: {c.Name} style (+{coins})");
            who.Served();
            Changed?.Invoke();
            return true;
        }

        void CheckCurator()
        {
            var paid = Curator.Claim(Requests, Save, Cases);
            if (paid.Count == 0) return;
            AudioManager.Play("fanfare");
            foreach (var req in paid)
            {
                Say($"Curator request complete: +{req.coins} coins, rating +{req.rating:0.0}.");
                EconomyLog.Note(this, $"curator request paid: {req.text} (+{req.coins})");
            }
            Persist();
        }

        // ------------------------------------------------------------------ misc
        public void Say(string text) => Toast?.Invoke(text);
        public void RaiseChanged() => Changed?.Invoke();

        public void ResetSave()
        {
            SaveSystem.Delete();
            Save = SaveCodec.Fresh();
            EnsureActiveCase();
            EconomyLog.Begin(this, fresh: true);
            Changed?.Invoke();
        }

        public void SetReviewerUnlock(bool on)
        {
            Save.settings.reviewerUnlock = on;
            if (on) Save.coins = Math.Max(Save.coins, 99999);
            Changed?.Invoke();
        }
    }
}
