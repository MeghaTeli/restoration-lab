// Assets/Scripts/Presentation/Systems/PerfOverlay.cs
// Guide Day 24 (adapted for Windows): measure before fixing. F3 shows a small panel with frames per second, the
// worst frame of the last two seconds, garbage allocated per frame, draw batches and memory. While it is on, a
// line is added to perf_run.txt in the save folder every 10 seconds, so a long autopilot run can be read afterwards.
// GC, batch and memory counters come from Unity's ProfilerRecorder: they work in the Editor and in Development
// builds; a release build shows "n/a" for them (frame times always work).
using System;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RL.Presentation
{
    public class PerfOverlay : MonoBehaviour
    {
        public static string FilePath => Path.Combine(Application.persistentDataPath, "perf_run.txt");
        public static PerfOverlay I { get; private set; }
        public static bool On => I != null && I._on;

        const float Window = 2f, LogEvery = 10f;
        bool _on;
        ProfilerRecorder _gc, _batches, _setPass, _mem;
        GameObject _panel; Text _text;
        readonly StringBuilder _sb = new StringBuilder(256);

        // current 2-second window
        int _frames; float _time, _worst; long _gcSum, _gcMax;
        // the 10-second log window
        int _logFrames; float _logTime, _logWorst; long _logGc, _logGcMax; float _logNext;

        void Awake() => I = this;

        void OnEnable()
        {
            _gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            _setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            _mem = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
        }

        void OnDisable() { _gc.Dispose(); _batches.Dispose(); _setPass.Dispose(); _mem.Dispose(); }

        void Update()
        {
            var k = Keyboard.current;
            if (k != null && k.f3Key.wasPressedThisFrame) Toggle();
            if (!_on) return;

            float dt = Time.unscaledDeltaTime;
            long gc = _gc.Valid ? _gc.LastValue : 0;
            _frames++; _time += dt; _worst = Mathf.Max(_worst, dt); _gcSum += gc; _gcMax = Math.Max(_gcMax, gc);
            _logFrames++; _logTime += dt; _logWorst = Mathf.Max(_logWorst, dt); _logGc += gc; _logGcMax = Math.Max(_logGcMax, gc);

            if (_time >= Window)
            {
                Show();
                _frames = 0; _time = 0f; _worst = 0f; _gcSum = 0; _gcMax = 0;
            }
            if (Time.unscaledTime >= _logNext)
            {
                Log();
                _logNext = Time.unscaledTime + LogEvery;
                _logFrames = 0; _logTime = 0f; _logWorst = 0f; _logGc = 0; _logGcMax = 0;
            }
        }

        public void Toggle()
        {
            _on = !_on;
            EnsurePanel();
            if (_panel != null) _panel.SetActive(_on);
            if (_on)
            {
                _frames = _logFrames = 0; _time = _logTime = _worst = _logWorst = 0f; _gcSum = _gcMax = _logGc = _logGcMax = 0;
                _logNext = Time.unscaledTime + LogEvery;
                if (_text != null) _text.text = "measuring...";
                Write($"--- {DateTime.Now:yyyy-MM-dd HH:mm:ss}  {Screen.width}x{Screen.height}  {SystemInfo.graphicsDeviceName}  "
                      + $"{(Debug.isDebugBuild ? "development" : "release")} {(Application.isEditor ? "(Editor)" : "build")}\n");
                Write("time    fps  worst ms  GC/frame avg  GC/frame max  batches  setpass  memory MB  displayed  visitors\n");
            }
            if (Game.I != null) Game.I.Say(_on ? "Performance panel on (F3). Writing perf_run.txt every 10 s." : "Performance panel off.");
        }

        void Show()
        {
            if (_text == null) return;
            float fps = _frames / Mathf.Max(0.001f, _time);
            _sb.Clear();
            _sb.Append(fps.ToString("0")).Append(" fps   worst ").Append((_worst * 1000f).ToString("0.0")).Append(" ms\n");
            _sb.Append("GC/frame ").Append(Bytes(_frames > 0 ? _gcSum / _frames : 0)).Append("  max ").Append(Bytes(_gcMax)).Append('\n');
            _sb.Append("batches ").Append(_batches.Valid ? _batches.LastValue.ToString() : "n/a")
               .Append("  setpass ").Append(_setPass.Valid ? _setPass.LastValue.ToString() : "n/a").Append('\n');
            _sb.Append("memory ").Append(_mem.Valid ? (_mem.LastValue / (1024 * 1024)).ToString() + " MB" : "n/a");
            _text.text = _sb.ToString();
        }

        string Bytes(long b) => !_gc.Valid ? "n/a" : b < 1024 ? b + " B" : (b / 1024f).ToString("0.0") + " KB";

        void Log()
        {
            if (_logFrames == 0) return;
            var g = Game.I;
            var t = TimeSpan.FromSeconds(Time.unscaledTime);
            float fps = _logFrames / Mathf.Max(0.001f, _logTime);
            int visitors = 0;
            foreach (var w in FindObjectsByType<PathWalker>(FindObjectsSortMode.None)) if (w.isActiveAndEnabled) visitors++;
            Write($"{(int)t.TotalMinutes,3}:{t.Seconds:00}  {fps,4:0}  {_logWorst * 1000f,8:0.0}  {Bytes(_logGc / _logFrames),12}  {Bytes(_logGcMax),12}  "
                  + $"{(_batches.Valid ? _batches.LastValue.ToString() : "n/a"),7}  {(_setPass.Valid ? _setPass.LastValue.ToString() : "n/a"),7}  "
                  + $"{(_mem.Valid ? (_mem.LastValue / (1024 * 1024)).ToString() : "n/a"),9}  {(g != null ? g.DisplayedCount : 0),9}  {visitors,8}\n");
        }

        static void Write(string s)
        {
            try { File.AppendAllText(FilePath, s); }
            catch (Exception e) { Debug.LogWarning("Perf log: " + e.Message); }
        }

        void EnsurePanel()
        {
            if (_panel != null || Hud.I == null || Hud.I.Root == null) return;
            var bg = UIFactory.Panel(Hud.I.Root, "Performance", Palette.Glass, "pill");
            bg.rectTransform.Box(0f, 0f, 190, 130, 340, 150);
            bg.raycastTarget = false;
            _text = UIFactory.Label(bg.transform, "Text", "", 20, Color.white, UIFactory.Heading, TextAnchor.MiddleLeft);
            _text.rectTransform.Place(0, 0, 1, 1, 18, 8, 12, 8);
            _panel = bg.gameObject;
        }
    }
}
