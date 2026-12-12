// Assets/Scripts/Core/SaveData.cs
// Everything that survives closing the game. Plain fields so Newtonsoft can (de)serialise it.
// SaveSystem.cs (Presentation) stores the JSON in PlayerPrefs, which works on Android, Windows and WebGL.
using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace RL.Core
{
    [Serializable]
    public sealed class CaseRecord
    {
        public bool done;
        public int quality;
    }

    [Serializable]
    public sealed class ActiveCaseSave
    {
        public string caseId;
        public int shardsDelivered;                       // shards carried to the bench so far
        public Dictionary<string, string> filled = new Dictionary<string, string>();
        public List<string> flagged = new List<string>();
        public List<string> stored = new List<string>();
        public int mistakes;
        public int hint;
    }

    [Serializable]
    public sealed class SettingsSave
    {
        public float music = 0.6f;
        public float sfx = 0.8f;
        public bool vibration = true;
        public bool reviewerUnlock;                       // "unlock everything" for reviewers
    }

    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;
        public int version = CurrentVersion;
        public long coins = Balance.StartCoins;
        public float rating = Balance.StartRating;
        public int researchNotes;
        public int forgeriesCaught;
        public int perfectCases;
        public string lastOnlineUtc;
        public Dictionary<string, CaseRecord> cases = new Dictionary<string, CaseRecord>();
        public ActiveCaseSave active;
        public List<string> displayed = new List<string>();        // case ids on display, in the order they were placed
        public List<string> waiting = new List<string>();          // finished artifacts still on the bench
        public List<string> carriedArtifact = new List<string>();  // 0 or 1 entry
        public int carriedShards;                                    // clean shards: the bench takes these
        public int carriedDirty;                                     // dug up in the yard, not washed yet (Hall II)
        public int ticketsWaiting;
        public List<string> unlocks = new List<string>();
        public List<string> journal = new List<string>();          // clue names already explained
        public int curatorIndex;
        public bool tutorialDone;                                    // Hall I's first-case guide is finished
        public List<int> toured = new List<int>();                   // later halls whose first-case guide is finished
        public List<string> tips = new List<string>();               // first-time tips already done (Tips)
        public double playSeconds;                                   // time played on this save (economy run log)
        public SettingsSave settings = new SettingsSave();
        // endless play
        public List<WorkshopSave> workshops = new List<WorkshopSave>();   // one per fully restored hall
        public string carriedCommission;                             // case id of a commission piece in your hands
        public Dictionary<string, int> staffLevels = new Dictionary<string, int>();   // role -> level (1 if missing)
        public long commissionsSold;
        public bool practiceSold;                                    // the walkthrough's practice sale paid once (replays pay nothing)
        public List<string> storeroom = new List<string>();          // finished pieces kept for collectors (case ids)

        public bool Has(string unlock) => unlocks.Contains(unlock);
    }

    public static class SaveCodec
    {
        public static SaveData Fresh() => new SaveData { lastOnlineUtc = DateTime.UtcNow.ToString("o") };

        public static string ToJson(SaveData s) => JsonConvert.SerializeObject(s, Formatting.None);

        /// <summary>Returns null for empty or corrupt text, so the caller can start a fresh save (QA SV-02).</summary>
        public static SaveData FromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            try
            {
                var s = JsonConvert.DeserializeObject<SaveData>(json);
                if (s == null) return null;
                Migrate(s);
                return s;
            }
            catch (JsonException) { return null; }
        }

        static void Migrate(SaveData s)
        {
            // Version 1 is the first release. Future versions add steps here, oldest first.
            s.cases ??= new Dictionary<string, CaseRecord>();
            s.displayed ??= new List<string>();
            s.waiting ??= new List<string>();
            s.carriedArtifact ??= new List<string>();
            s.unlocks ??= new List<string>();
            s.journal ??= new List<string>();
            s.toured ??= new List<int>();
            s.tips ??= new List<string>();
            s.settings ??= new SettingsSave();
            s.workshops ??= new List<WorkshopSave>();
            s.staffLevels ??= new Dictionary<string, int>();
            foreach (var w in s.workshops) w.ready ??= new List<string>();
            s.storeroom ??= new List<string>();
            s.version = SaveData.CurrentVersion;
        }

        /// <summary>Seconds since the last save; 0 if the clock went backwards or the stamp is unreadable (QA EC-07).</summary>
        public static double SecondsAway(SaveData s, DateTime nowUtc)
        {
            if (string.IsNullOrEmpty(s.lastOnlineUtc)) return 0;
            if (!DateTime.TryParse(s.lastOnlineUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var then)) return 0;
            double secs = (nowUtc - then.ToUniversalTime()).TotalSeconds;
            return secs > 0 ? secs : 0;
        }
    }
}
