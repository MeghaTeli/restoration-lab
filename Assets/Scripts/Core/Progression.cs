// Assets/Scripts/Core/Progression.cs
// Which case comes next, where finished artifacts go, and curator requests.
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;

namespace RL.Core
{
    public static class Progression
    {
        /// <summary>First case in catalog order that is not done. Null when the hall is complete.</summary>
        public static string NextCase(IList<string> catalog, SaveData s) =>
            catalog.FirstOrDefault(id => !(s.cases.TryGetValue(id, out var r) && r.done));

        /// <summary>A finished case becomes one artifact with the case id. The twin jars (E2) are displayed
        /// together on one pedestal, so Hall I needs exactly 6 pedestals (LDD section 2).</summary>
        public static string ArtifactId(CaseDef c) => c.Id;

        /// <summary>Pedestal artifacts in the order they were displayed; pedestal i shows entry i.</summary>
        public static List<string> PedestalOrder(SaveData s, IDictionary<string, CaseDef> cases) =>
            s.displayed.Where(id => cases.TryGetValue(id, out var c) && c.Display == "pedestal").ToList();

        public static List<string> CabinetOrder(SaveData s, IDictionary<string, CaseDef> cases) =>
            s.displayed.Where(id => cases.TryGetValue(id, out var c) && c.Display == "cabinet").ToList();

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
    }
}
