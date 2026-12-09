// Assets/Scripts/Presentation/Systems/PlaytestLog.cs
// Guide Day 27: the blind playtest. You watch and stay silent; this writes what happened so you do not have to:
// the time of the first shard, first case, first artifact on display (target under 3 minutes), every case with
// its mistakes, hints and minutes, every message the game showed, every refusal, the panels opened, and each
// time the player stood still for 15 seconds (with what was in front of them). At 20 minutes the game says thank
// you. The file is playtest_<date>_<time>.txt in the save folder; a summary is added when the game closes.
// Turn it on: start the build with  RestorationLab.exe -playtest  (docs/Playtest_Day27.md), or in the Editor and
// development builds with Settings > For testing > Playtest log. Nothing here changes the game.
using System;
using System.IO;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class PlaytestLog : MonoBehaviour
    {
        public static PlaytestLog I { get; private set; }
        public static bool On => I != null && I._on;
        public static string FilePath => I != null ? I._path : null;

        const float IdleSeconds = 15f, SheetQuietSeconds = 60f, SessionMinutes = 20f;

        bool _on;
        string _path;
        float _t;                                    // session time, unscaled seconds
        // milestones
        bool _firstShard, _firstOpen, _firstCase, _firstDisplay, _endSaid;
        // per case
        string _caseId; float _caseStart;
        int _cases, _mistakes, _hints, _refusals, _idles;
        string _lastCase = "-";
        // idle and panels
        Vector3 _lastPos; float _still; bool _idleLogged;
        float _sheetQuiet; bool _sheetLogged;
        string _panel; bool _sheetWasOpen;
        int _displayed;

        void Awake()
        {
            I = this;
            foreach (var a in Environment.GetCommandLineArgs())
                if (string.Equals(a, "-playtest", StringComparison.OrdinalIgnoreCase)) { Begin(); break; }
        }

        /// <summary>Settings switch (Editor and development builds).</summary>
        public void Set(bool on)
        {
            if (on && !_on) Begin();
            else if (!on && _on) { End("switched off"); _on = false; }
        }

        void Begin()
        {
            var g = Game.I;
            _on = true; _t = 0f;
            _firstShard = _firstOpen = _firstCase = _firstDisplay = _endSaid = false;
            _cases = _mistakes = _hints = _refusals = _idles = 0;
            _caseId = null; _lastCase = "-";
            _displayed = g != null ? g.DisplayedCount : 0;
            _path = Path.Combine(Application.persistentDataPath, $"playtest_{DateTime.Now:yyyy-MM-dd_HHmm}.txt");
            bool fresh = g == null || (g.Save.playSeconds < 5 && g.DisplayedCount == 0);
            Write($"Playtest {DateTime.Now:yyyy-MM-dd HH:mm}  version {Application.version}  {Screen.width}x{Screen.height}  "
                + (fresh ? "fresh save" : "NOT a fresh save (Settings > Reset progress first)") + "\n"
                + "Player: ____   Age group: ____   Plays PC games: ____\n\n", append: false);
            if (g != null)
            {
                g.Toast -= OnToast; g.Toast += OnToast;
                g.SheetFeedback -= OnFeedback; g.SheetFeedback += OnFeedback;
                g.CaseRestored -= OnRestored; g.CaseRestored += OnRestored;
            }
            if (PlayerController.I != null) _lastPos = PlayerController.I.transform.position;
        }

        void OnDestroy()
        {
            var g = Game.I;
            if (g != null) { g.Toast -= OnToast; g.SheetFeedback -= OnFeedback; g.CaseRestored -= OnRestored; }
        }

        void OnApplicationQuit() { if (_on) End("game closed"); }

        void Update()
        {
            if (!_on || Game.I == null) return;
            var g = Game.I;
            float dt = Time.unscaledDeltaTime;
            _t += dt;

            // milestones
            if (!_firstShard && g.Carried > 0) { _firstShard = true; Note("FIRST shards in hands"); }
            if (g.DisplayedCount > _displayed)
            {
                Note(_firstDisplay ? $"artifact on display ({g.DisplayedCount} in all)" : "FIRST artifact on display (target under 3:00)");
                _firstDisplay = true;
            }
            _displayed = g.DisplayedCount;

            // case changes
            string id = g.ActiveCase != null ? g.ActiveCase.Id : null;
            if (id != _caseId)
            {
                _caseId = id; _caseStart = _t;
                if (id != null) { _lastCase = id; Note($"case {id} ({g.ActiveCase.Name}) is next"); }
            }

            // panels and the case sheet
            string panel = Panels.OpenName;
            if (panel != _panel) { if (panel != null) Note($"opened panel: {panel}"); _panel = panel; }
            bool sheet = CaseSheet.IsOpen;
            if (sheet && !_sheetWasOpen)
            {
                if (!_firstOpen) { _firstOpen = true; Note("FIRST case sheet opened"); }
                else Note("case sheet opened");
                _sheetQuiet = 0f; _sheetLogged = false;
            }
            if (!sheet && _sheetWasOpen) Note("case sheet closed");
            _sheetWasOpen = sheet;
            if (sheet)
            {
                _sheetQuiet += dt;
                if (!_sheetLogged && _sheetQuiet >= SheetQuietSeconds)
                {
                    _sheetLogged = true; _idles++;
                    Note($"HESITATION: case sheet open {SheetQuietSeconds:0} s without trying a shard (hint level {g.ActiveState?.HintLevel ?? 0})");
                }
            }

            // standing still outside panels
            var p = PlayerController.I;
            if (p != null && !sheet && panel == null && !Autopilot.On)
            {
                if ((p.transform.position - _lastPos).sqrMagnitude > 0.0004f) { _still = 0f; _idleLogged = false; }
                else _still += dt;
                if (!_idleLogged && _still >= IdleSeconds)
                {
                    _idleLogged = true; _idles++;
                    var v = p.Nearest != null ? p.Nearest.CurrentVerb() : Verb.None;
                    string near = p.Nearest == null ? "nothing in reach" : $"{p.Nearest.name}: \"{v.Text}\"{(v.Enabled ? "" : " (greyed out)")}";
                    Note($"HESITATION: stood still {IdleSeconds:0} s, carrying {g.Carried}, near {near}");
                }
            }
            if (p != null) _lastPos = p.transform.position;

            // the 20-minute stop rule
            if (!_endSaid && _t >= SessionMinutes * 60f)
            {
                _endSaid = true;
                Note("20 MINUTES: session time is up");
                g.Say("That's 20 minutes: thank you for playing! You can stop here.");
            }
        }

        void OnToast(string text) { if (_on) Note("message: " + Clean(text)); }

        void OnFeedback(string text, bool good)
        {
            if (!_on) return;
            _sheetQuiet = 0f;
            if (good) { Note("sheet ok: " + Clean(text)); return; }
            _refusals++;
            Note("REFUSED: " + Clean(text));
        }

        void OnRestored(CaseDef c, int stars, CaseState s)
        {
            if (!_on) return;
            _cases++; _mistakes += s.Mistakes; _hints += s.HintLevel;
            var m = TimeSpan.FromSeconds(_t - _caseStart);
            Note($"{(_firstCase ? "" : "FIRST ")}case finished: {c.Id} {c.Name}, {stars} stars, {s.Mistakes} mistakes, "
               + $"{s.HintLevel} hints, {(int)m.TotalMinutes}:{m.Seconds:00} on it");
            _firstCase = true;
        }

        void End(string why)
        {
            var t = TimeSpan.FromSeconds(_t);
            Write($"\n--- {why} at {(int)t.TotalMinutes}:{t.Seconds:00}\n"
                + $"Last case reached: {_lastCase}   Cases finished: {_cases}   Mistakes: {_mistakes}   Hints opened: {_hints}\n"
                + $"Refusals: {_refusals}   Hesitations: {_idles}   Coins: {(Game.I != null ? Game.I.Save.coins : 0):N0}\n", append: true);
        }

        void Note(string what)
        {
            var t = TimeSpan.FromSeconds(_t);
            string where = _caseId ?? "no case";
            Write($"{(int)t.TotalMinutes,3}:{t.Seconds:00}  {where,-8}  {what}\n", append: true);
        }

        static string Clean(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "");
            return s.Replace('\n', ' ');
        }

        void Write(string text, bool append)
        {
            if (_path == null) return;
            try { if (append) File.AppendAllText(_path, text); else File.WriteAllText(_path, text); }
            catch (Exception e) { Debug.LogWarning("Playtest log: " + e.Message); }
        }
    }
}
