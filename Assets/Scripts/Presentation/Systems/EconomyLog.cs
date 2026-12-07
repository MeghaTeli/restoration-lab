// Assets/Scripts/Presentation/Systems/EconomyLog.cs
// Guide Day 20, step 1: the timed fresh run. While you play (reviewer mode off), this writes the moment each
// upgrade first becomes affordable, plus finished cases, purchases and curator payouts, to economy_run.txt in
// the save folder. You no longer need a stopwatch: play, then read the file and compare with the targets.
// Delete Save (Settings) starts a new file. Nothing here changes the game.
using System;
using System.Collections.Generic;
using System.IO;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public static class EconomyLog
    {
        static readonly HashSet<string> _logged = new HashSet<string>();
        static float _next;

        public static string FilePath => Path.Combine(Application.persistentDataPath, "economy_run.txt");

        /// <summary>Called when a save is loaded or created. A fresh save starts a new file.</summary>
        public static void Begin(Game g, bool fresh)
        {
            _logged.Clear();
            // Owned, or already affordable when an older save opens (that moment was logged in an earlier session).
            // On a fresh save nothing is skipped, so what the start coins buy is logged at 0:00.
            foreach (var u in Balance.Unlocks)
                if (g.Save.Has(u.Id) || (!fresh && g.Save.coins >= u.Cost)) _logged.Add(u.Id);
            if (!fresh) return;
            Write($"Fresh run {DateTime.Now:yyyy-MM-dd HH:mm}. Targets (guide Day 20): Digger around T3, Satchel 8 around M1, "
                + "Magnifier before M2, Bench 2 before E2, Courier any time after M2, Satchel 10 late.\n", append: false);
        }

        /// <summary>Checks once a second whether a new upgrade has become affordable.</summary>
        public static void Tick(Game g)
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            foreach (var u in Balance.Unlocks)
            {
                if (_logged.Contains(u.Id) || g.Save.coins < u.Cost) continue;
                _logged.Add(u.Id);
                Note(g, $"can afford {u.Name} ({u.Cost})");
            }
        }

        public static void Note(Game g, string what)
        {
            if (g.Save.settings.reviewerUnlock) return;           // reviewer coins would make the run meaningless
            var t = TimeSpan.FromSeconds(g.Save.playSeconds);
            string where = g.ActiveCase != null ? g.ActiveCase.Id : "hall done";
            Write($"{(int)t.TotalMinutes,3}:{t.Seconds:00}  {where,-9}  coins {g.Save.coins,7:N0}  {what}\n", append: true);
        }

        static void Write(string line, bool append)
        {
            try
            {
                if (append) File.AppendAllText(FilePath, line);
                else File.WriteAllText(FilePath, line);
            }
            catch (Exception e) { Debug.LogWarning("Economy log: " + e.Message); }
        }
    }
}
