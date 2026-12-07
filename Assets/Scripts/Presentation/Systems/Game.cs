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
            LoadContent();
            Save = SaveSystem.Load() ?? SaveCodec.Fresh();
            double away = SaveCodec.SecondsAway(Save, DateTime.UtcNow);
            long offline = Balance.OfflineCoins(Save.rating, DisplayedCount, away);
            if (offline > 0 && away > 60) { Save.coins += offline; OfflineCoinsOnStart = offline; }
            EnsureActiveCase();
            CheckCurator();                    // older saves: pay or retire a request that is already settled
            EconomyLog.Begin(this, fresh: Save.playSeconds <= 0);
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
            _ticketTimer += Time.deltaTime;
            double every = Balance.SecondsPerTicket(Save.rating, DisplayedCount);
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
        /// <summary>Shards in the satchel, clean and dirty (the capacity counts both).</summary>
        public int Carried => Excavation.Carried(Save);
        public bool HandsFree => Carried == 0 && !CarryingArtifact;
        /// <summary>Shards in the satchel that no bench can take right now (the case already has all it needs, or
        /// there is no case): they go back to storage when you pick up an artifact, so they never block you.</summary>
        public bool SpareShards => Carried > 0 && (ActiveCase == null || ShardsDelivered >= ShardsRequired);
        public bool CanTakeArtifact => !CarryingArtifact && (Carried == 0 || SpareShards);
        public int ShardsDelivered => Save.active?.shardsDelivered ?? 0;
        public int ShardsRequired => ActiveCase?.Shards.Count ?? 0;
        public bool CaseOpenable => ActiveCase != null && ShardsDelivered >= ShardsRequired && !Progression.NeedsBench2(ActiveCase, Save);
        public bool Has(string unlock) => Save.Has(unlock) || Save.settings.reviewerUnlock;
        public string NextPedestalArtifactType => CarryingArtifact ? Cases[Save.carriedArtifact[0]].Display : null;
        public int PedestalsFilled => Progression.PedestalOrder(Save, Cases).Count;
        /// <summary>Hall of a case or artifact id (1 if unknown).</summary>
        public int HallOf(string caseId) => caseId != null && Cases.TryGetValue(caseId, out var c) ? c.Hall : 1;
        /// <summary>The hall the next thing to do is in: the carried artifact, then one waiting on a bench, then the case.</summary>
        public int WorkHall => CarryingArtifact ? HallOf(Save.carriedArtifact[0])
                             : Save.waiting.Count > 0 ? HallOf(Save.waiting[0])
                             : ActiveCase != null ? ActiveCase.Hall : Progression.CurrentHall(Save, Cases);

        // ------------------------------------------------------------------ shards
        public void TakeShards(Vector3 at)
        {
            if (CarryingArtifact) { Say("Your hands are full with an artifact. Take it to the hall first."); return; }
            int room = Capacity - Carried;
            if (room <= 0) { Say("Your satchel is full (" + Capacity + "). Upgrade it in Staff & Upgrades."); return; }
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
            if (CarryingArtifact) { Say("Your hands are full with an artifact. Take it to the hall first."); return 0; }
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
            if (!CanTakeArtifact) { Say("Put your shards on the bench before carrying an artifact."); return false; }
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
            !Save.Has(u.Id) && Save.coins >= u.Cost && (u.Requires == null || Save.Has(u.Requires));

        public bool Buy(string unlockId)
        {
            var u = Balance.Unlock(unlockId);
            if (u == null || Save.Has(u.Id)) return false;
            if (u.Requires != null && !Save.Has(u.Requires)) { Say("Buy " + Balance.Unlock(u.Requires).Name + " first."); return false; }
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
