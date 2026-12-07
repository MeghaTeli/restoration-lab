// Assets/Scripts/Core/Progression.cs
// Which case comes next, where finished artifacts go, and curator requests.
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace RL.Core
{
    public static class Progression
    {
        /// <summary>First case in catalog order that is not done and whose hall is open. Null when there is nothing
        /// to restore right now (every open hall is finished). Without the case definitions, halls are ignored.</summary>
        public static string NextCase(IList<string> catalog, SaveData s, IDictionary<string, CaseDef> cases = null) =>
            catalog.FirstOrDefault(id => !(s.cases.TryGetValue(id, out var r) && r.done)
                                         && (cases == null || !cases.TryGetValue(id, out var c) || HallOpen(c.Hall, s, cases)));

        /// <summary>Hall I is always open. Every later hall opens once every artifact of the halls before it is on
        /// display (Hall II's rope gate drops when Hall I is fully restored).</summary>
        public static bool HallOpen(int hall, SaveData s, IDictionary<string, CaseDef> cases) =>
            hall <= 1 || cases.Values.Where(c => c.Hall < hall).All(c => s.displayed.Contains(c.Id));

        /// <summary>Every artifact of this hall is on display.</summary>
        public static bool HallComplete(int hall, SaveData s, IDictionary<string, CaseDef> cases) =>
            cases.Values.Where(c => c.Hall == hall).All(c => s.displayed.Contains(c.Id));

        /// <summary>The newest open hall: the one the player is working on.</summary>
        public static int CurrentHall(SaveData s, IDictionary<string, CaseDef> cases)
        {
            int last = cases.Count == 0 ? 1 : cases.Values.Max(c => c.Hall);
            int h = 1;
            while (h < last && HallOpen(h + 1, s, cases)) h++;
            return h;
        }

        /// <summary>Cases of one hall that are finished, and how many the hall has (the HUD's hall card).</summary>
        public static (int done, int total) HallCount(int hall, SaveData s, IDictionary<string, CaseDef> cases)
        {
            var ids = cases.Values.Where(c => c.Hall == hall).Select(c => c.Id).ToList();
            return (ids.Count(id => s.cases.TryGetValue(id, out var r) && r.done), ids.Count);
        }

        /// <summary>A finished case becomes one artifact with the case id. The twin jars (E2) are displayed
        /// together on one pedestal, so Hall I needs exactly 6 pedestals (LDD section 2).</summary>
        public static string ArtifactId(CaseDef c) => c.Id;

        /// <summary>Pedestal artifacts in the order they were displayed; pedestal i shows entry i.</summary>
        public static List<string> PedestalOrder(SaveData s, IDictionary<string, CaseDef> cases) => DisplayOrder(s, cases, "pedestal");

        public static List<string> CabinetOrder(SaveData s, IDictionary<string, CaseDef> cases) => DisplayOrder(s, cases, "cabinet");

        /// <summary>Artifacts shown on one kind of display ("pedestal", "cabinet" in Hall I; "plinth", "showcase" in
        /// Hall II), in the order they were displayed: display i of that kind shows entry i.</summary>
        public static List<string> DisplayOrder(SaveData s, IDictionary<string, CaseDef> cases, string display) =>
            s.displayed.Where(id => cases.TryGetValue(id, out var c) && c.Display == display).ToList();

        /// <summary>The case needs Bench 2 (twin jars) and the player has not bought it yet.</summary>
        public static bool NeedsBench2(CaseDef c, SaveData s) => c.IsTwin && !s.Has("bench2") && !s.settings.reviewerUnlock;

        public static int HallProgress(SaveData s, IList<string> catalog) => catalog.Count(id => s.cases.TryGetValue(id, out var r) && r.done);
    }

    public sealed class CuratorRequest
    {
        public string id, text, kind, value;
        public int count, coins;
        public float rating;
    }

    public static class Curator
    {
#pragma warning disable 0649
        class FileJson { public List<CuratorRequest> requests; }
#pragma warning restore 0649

        public static List<CuratorRequest> Parse(string json) =>
            JsonConvert.DeserializeObject<FileJson>(json)?.requests ?? new List<CuratorRequest>();

        /// <summary>Current progress towards a request, computed from the save (never stored separately).</summary>
        public static int Progress(CuratorRequest r, SaveData s, IDictionary<string, CaseDef> cases)
        {
            switch (r.kind)
            {
                case "display_style":
                    return s.displayed.Count(a => cases.TryGetValue(a, out var c) && c.Benches.Any(b => b.Style == r.value));
                case "flag": return s.forgeriesCaught;
                case "perfect": return s.perfectCases;
                default: return 0;
            }
        }

        public static CuratorRequest Current(IList<CuratorRequest> all, SaveData s) =>
            s.curatorIndex < all.Count ? all[s.curatorIndex] : null;

        /// <summary>Pays every request that is now complete, in order, and moves to the next one. Each request
        /// is paid once: the index moves past it. Several can complete at once (progress counts from the start
        /// of the game), so this loops. Returns the requests paid by this call (QA EC-05).</summary>
        public static List<CuratorRequest> Claim(IList<CuratorRequest> all, SaveData s, IDictionary<string, CaseDef> cases)
        {
            var paid = new List<CuratorRequest>();
            for (var req = Current(all, s); req != null && Progress(req, s, cases) >= req.count; req = Current(all, s))
            {
                s.coins += req.coins;
                s.rating = Balance.ClampRating(s.rating + req.rating);
                s.curatorIndex++;
                paid.Add(req);
            }
            // A case can be finished without flagging its forgery, so a request can become impossible once every
            // case is done and nothing is left to display. Retire it unpaid so the card does not stay stuck.
            if (CanNoLongerProgress(s, cases))
                while (Current(all, s) != null) s.curatorIndex++;
            return paid;
        }

        /// <summary>Every case is finished and every artifact is on display: no counter can still go up.</summary>
        public static bool CanNoLongerProgress(SaveData s, IDictionary<string, CaseDef> cases) =>
            cases.Count > 0 && cases.Keys.All(id => s.cases.TryGetValue(id, out var r) && r.done)
            && s.waiting.Count == 0 && s.carriedArtifact.Count == 0;
    }
}
