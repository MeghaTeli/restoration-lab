// Assets/Tests/PlayMode/GuideBotTests.cs
// The automated playtest: a brand-new player who does ONLY what the guide shows (Autopilot.FollowsGuide). It presses
// Next, clicks the button the arrow points at, walks where the golden trail leads and presses the action there; it
// plays freely only while no guide is showing. It must get from a new game to Hall II with every lesson finished
// and a collector piece sold, with no errors, no stuck step and nothing a real player could not do (Issues).
// It uses its own save key, so your real save is never touched.
// Run: Window > General > Test Runner > PlayMode, or in batch mode (see docs/DEVLOG.md "Guide bot").
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using RL.Core;
using RL.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RL.Tests
{
    public class GuideBotTests
    {
        const string BotKey = "rl_guidebot_save";
        const float Speed = 6f;               // game speed while the museum runs (lessons pause it anyway)
        const float StallSeconds = 150f;      // real seconds without any progress = stuck
        const float MaxMinutes = 150f;
        const float MaxStepSeconds = 300f;    // one lesson step longer than this = the player is going round in circles

        readonly List<string> _errors = new List<string>();

        void OnLog(string msg, string stack, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Error || type == LogType.Assert)
                _errors.Add($"{type}: {msg}\n{stack}");
        }

        static readonly string[] MustFinish = { "case", "hud", "tour", "upgrades", Tips.Orders };

        [UnityTest, Timeout(int.MaxValue)]
        public IEnumerator NewPlayer_FollowingOnlyTheGuide_ReachesHallTwo()
        {
            LogAssert.ignoreFailingMessages = true;
            SaveSystem.Key = BotKey;
            PlayerPrefs.DeleteKey(BotKey);
            Application.logMessageReceived += OnLog;
            Autopilot.FollowsGuide = true;
            Autopilot.Issues.Clear();
            float volume = AudioListener.volume;
            AudioListener.volume = 0f;            // silent: it plays in the background while you work
            try
            {
                SceneManager.LoadScene("Hall_Egypt");
                while (Autopilot.I == null || Game.I == null || Hud.I == null) yield return null;
                yield return null;
                Autopilot.I.Toggle();
                Autopilot.I.SetSpeed(Speed);

                float start = Time.realtimeSinceStartup, lastProgress = start;
                string sig = null, lesson = null;
                float stepSince = start;
                var log = new StringBuilder();
                Game.I.Toast += m => { string l = $"[GuideBot] {Time.realtimeSinceStartup - start,6:0}s    says: {m}"; Debug.Log(l); log.AppendLine(l); };
                while (true)
                {
                    var g = Game.I; var s = g.Save;
                    // a new lesson step: write it down (the report shows the whole guided path)
                    string step = Coach.Active ? $"{Coach.LessonId} {Coach.StepIndex + 1}" : Hud.OnboardingStep != GuideStep.None ? "first-case " + Hud.OnboardingStep : null;
                    if (step != lesson) stepSince = Time.realtimeSinceStartup;
                    if (step != null && Coach.Active && Time.realtimeSinceStartup - stepSince > MaxStepSeconds)
                        Assert.Fail($"Lesson step '{step}' has lasted {MaxStepSeconds}s (going round in circles?).\nStep text: {Coach.StepText}\nBot: {Autopilot.BotNote}\n\nPath so far:\n{log}");
                    if (step != null && step != lesson)
                    {
                        lesson = step;
                        string line = $"[GuideBot] {Time.realtimeSinceStartup - start,6:0}s  {step}: {Coach.StepText ?? ""}";
                        Debug.Log(line); log.AppendLine(line);
                    }
                    string now = $"{step}|{s.displayed.Count}|{g.ShardsDelivered}|{g.Carried}|{g.ActiveState?.FilledCount}|{s.waiting.Count}|{g.CarryingArtifact}|{g.CarryingPiece}|{s.commissionsSold}|{s.storeroom.Count}|{s.tips.Count}|{s.unlocks.Count}|{g.Litter}|{TourStation.Active != null}|{Panels.OpenName}|{CaseSheet.IsOpen}";
                    if (now != sig) { sig = now; lastProgress = Time.realtimeSinceStartup; }

                    if (_errors.Count > 0) Assert.Fail("Error in play:\n" + _errors[0] + "\n\nPath so far:\n" + log);
                    if (Done(g)) break;
                    if (Time.realtimeSinceStartup - lastProgress > StallSeconds)
                        Assert.Fail($"Stuck for {StallSeconds}s.\nState: {now}\nBot: {Autopilot.BotNote}\nStep text: {Coach.StepText}\n" +
                                    $"Coins {s.coins}, tickets {s.ticketsWaiting}, case {g.ActiveCase?.Id} (twin {g.ActiveCase?.IsTwin}, needs {g.ShardsRequired}, openable {g.CaseOpenable}), bench2 {g.Has("bench2")}, timeScale {Time.timeScale}, paused {Coach.Holding}, closed {g.ClosedForCleaning}\n" +
                                    $"Nearest verb: {PlayerController.I?.Nearest?.CurrentVerb().Text}\n" +
                                    $"Player at {PlayerController.I?.transform.position}, nearest {PlayerController.I?.Nearest?.name}\nIssues: {string.Join("; ", Autopilot.Issues)}\n\nPath so far:\n{log}");
                    if (Time.realtimeSinceStartup - start > MaxMinutes * 60f)
                        Assert.Fail($"Not finished after {MaxMinutes} minutes. Missing: {Missing(g)}\nState: {now}\n\nPath so far:\n{log}");
                    yield return null;
                }
                Debug.Log($"[GuideBot] DONE in {Time.realtimeSinceStartup - start:0}s. Lessons: {string.Join(", ", Game.I.Save.tips)}");
                Assert.IsEmpty(Autopilot.Issues, "Things a real player could not do:\n" + string.Join("\n", Autopilot.Issues));
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
                AudioListener.volume = volume;
                Autopilot.FollowsGuide = false;
                Time.timeScale = 1f;
                PlayerPrefs.DeleteKey(BotKey);
                SaveSystem.Key = SaveSystem.DefaultKey;
            }
        }

        static bool Done(Game g) => Missing(g).Length == 0;

        static string Missing(Game g)
        {
            var s = g.Save; var m = new List<string>();
            foreach (var id in MustFinish) if (!Tips.Done(s, id)) m.Add("lesson " + id);
            if (!s.tutorialDone) m.Add("first case");
            if (!HallGate.Opened) m.Add("Hall II open");
            if (!s.toured.Contains(2)) m.Add("Hall II first display");
            if (s.commissionsSold == 0) m.Add("a collector sale");
            return string.Join(", ", m);
        }
    }
}
