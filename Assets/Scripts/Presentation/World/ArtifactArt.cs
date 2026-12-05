// Assets/Scripts/Presentation/World/ArtifactArt.cs
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    /// <summary>Loads artifact art from Resources/Artifacts/&lt;caseId&gt;; falls back to the shard chip.</summary>
    public static class ArtifactArt
    {
        static readonly System.Collections.Generic.Dictionary<string, Sprite> Cache = new System.Collections.Generic.Dictionary<string, Sprite>();
        public static Sprite Get(string id)
        {
            if (Cache.TryGetValue(id, out var s)) return s;
            s = Resources.Load<Sprite>("Artifacts/" + id);
            if (s == null) s = Resources.Load<Sprite>("Artifacts/placeholder");
            Cache[id] = s;
            return s;
        }
    }
}
