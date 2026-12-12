// Assets/Tests/PlayMode/ClipRecorder.cs
// Tool, not a test (Explicit: never runs with the others). Plays a new game by following the guide, like the guide
// bot, and films each part of the game the first time it comes up: 30 frames into a 6 x 5 sheet per page of the
// Journal's How to play (Assets/Resources/Clips/<id>.png, see ClipPlayer). The HUD canvas is switched to the camera
// while filming so the clips show the screen as the player sees it.
// Run: Test Runner > PlayMode > ClipRecorder > Run Selected (or batch mode with -testFilter ClipRecorder).
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using RL.Core;
using RL.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace RL.PlayTests
{
    [Explicit("Tool: records the Journal clips")]
    public class ClipRecorder
    {
        const string Key = "rl_cliprecorder_save";
        const float Every = 0.14f;        // seconds of real time between frames
        const float MaxMinutes = 25f;

        class Clip { public Texture2D sheet; public int frames; public float next; }

        static string Topic()
        {
            if (CaseSheet.IsOpen) return "casesheet";
            var panel = Panels.OpenName;
            if (panel == "Upgrades") return "upgrades";
            if (panel == "Storeroom") return "storeroom";
            if (panel != null) return null;
            var g = Game.I;
            if (Coach.Active)
            {
                string id = Coach.LessonId, text = (Coach.StepText ?? "").ToLowerInvariant();
                if (id == "hud") return "screen";
                if (id == "night") return "night";
                if (id == Tips.Litter || id == Tips.Closed) return "mop";
                if (id == "upgrades") return "upgrades";
                if (id == Coach.Tour)
                {
                    if (text.Contains("ticket booth") || text.Contains("ticket")) return "tickets";
                    if (text.Contains("mop") || text.Contains("dirty")) return "mop";
                    if (text.Contains("storeroom") || text.Contains("collector")) return "storeroom";
                    if (text.Contains("lantern")) return "night";
                }
                return null;
            }
            switch (Hud.OnboardingStep)
            {
                case GuideStep.TakeShards: return g.WorkHall >= 2 ? "hall2" : "shards";
                case GuideStep.WashShards: return "hall2";
                case GuideStep.DeliverShards: case GuideStep.OpenCase: return g.WorkHall >= 2 ? "hall2" : "bench";
                case GuideStep.PickUpArtifact: case GuideStep.DisplayArtifact: return g.WorkHall >= 2 ? null : "display";
            }
            if (TourStation.Active != null) return "night";
            return null;
        }

        [UnityTest, Timeout(int.MaxValue)]
        public IEnumerator RecordJournalClips()
        {
            LogAssert.ignoreFailingMessages = true;
            SaveSystem.Key = Key; PlayerPrefs.DeleteKey(Key);
            Autopilot.FollowsGuide = true;
            float volume = AudioListener.volume; AudioListener.volume = 0f;
            var pages = HowToPlay.Pages("press Space").Select(p => p.Id).ToArray();
            var clips = new Dictionary<string, Clip>();
            string dir = Path.Combine(Application.dataPath, "Resources/Clips");
            Directory.CreateDirectory(dir);
            // 2560 x 1440, halved twice to the 640 x 360 frame (one big bilinear step aliases)
            var big = new RenderTexture(2560, 1440, 24, RenderTextureFormat.ARGB32);
            var mid = new RenderTexture(1280, 720, 0, RenderTextureFormat.ARGB32);
            var small = new RenderTexture(ClipPlayer.CellW, ClipPlayer.CellH, 0, RenderTextureFormat.ARGB32);
            Canvas hud = null;
            try
            {
                SceneManager.LoadScene("Hall_Egypt");
                while (Autopilot.I == null || Game.I == null || Hud.I == null) yield return null;
                yield return null;
                Autopilot.I.Toggle();
                Autopilot.I.SetSpeed(1f);
                var cam = Camera.main;
                cam.targetTexture = big;
                hud = Hud.I.GetComponentInChildren<Canvas>();
                hud.renderMode = RenderMode.ScreenSpaceCamera;
                hud.worldCamera = cam; hud.planeDistance = 1f;
                hud.sortingLayerName = "Overlay"; hud.sortingOrder = 1000;
                float start = Time.realtimeSinceStartup;
                while (Time.realtimeSinceStartup - start < MaxMinutes * 60f)
                {
                    yield return null;                       // (WaitForEndOfFrame does not run in batch mode; the camera is rendered by hand below)
                    if (pages.All(id => clips.TryGetValue(id, out var k) && k.frames >= ClipPlayer.Frames)) break;
                    // Hall II is the guide's last part: nothing later can lengthen the short clips, so stop there
                    if (clips.TryGetValue("hall2", out var last) && last.frames >= ClipPlayer.Frames) break;
                    var topic = Topic();
                    // fast between clips, normal speed while a clip that is still missing is on
                    bool filming = topic != null && !(clips.TryGetValue(topic, out var have) && have.frames >= ClipPlayer.Frames);
                    if (Time.timeScale > 0f) Autopilot.I.SetSpeed(filming ? 1f : 5f);   // never while a lesson has paused the museum
                    if (topic == null) continue;
                    // in the hall, film the job itself: start once Maya is near where the guide points (not the long walk)
                    if (!CaseSheet.IsOpen && !Panels.IsOpen && topic != "screen" && !clips.ContainsKey(topic))
                    {
                        var target = Coach.Active ? Coach.WorldTarget : GuideMarkers.Target;
                        if (target != null && target.CellDistance(PlayerController.I.transform.position) > 3.2f) continue;
                    }
                    if (!clips.TryGetValue(topic, out var clip))
                    {
                        clip = clips[topic] = new Clip { sheet = new Texture2D(ClipPlayer.SheetW, ClipPlayer.SheetH, TextureFormat.RGB24, false) };
                        var px = clip.sheet.GetPixels32(); for (int i = 0; i < px.Length; i++) px[i] = new Color32(32, 26, 22, 255);
                        clip.sheet.SetPixels32(px);
                        Debug.Log($"[Clips] {Time.realtimeSinceStartup - start,6:0}s  start '{topic}'");
                    }
                    if (clip.frames >= ClipPlayer.Frames || Time.realtimeSinceStartup < clip.next) continue;
                    clip.next = Time.realtimeSinceStartup + Every;
                    var pill = Hud.I.Root.Find("Autopilot");                  // the clips show the game, not the robot
                    if (pill != null) pill.gameObject.SetActive(false);
                    Canvas.ForceUpdateCanvases();
                    cam.Render();
                    // in the hall: zoom on Maya (the whole hall at clip size made her a speck); panels: the whole screen
                    bool ui = CaseSheet.IsOpen || Panels.IsOpen || topic == "screen";
                    if (ui) Graphics.Blit(big, mid);
                    else
                    {
                        const float zoom = 0.5f;                             // show half the screen's width and height
                        var vp = cam.WorldToViewportPoint(PlayerController.I.transform.position + new Vector3(0, 0.4f, 0));
                        var off = new Vector2(Mathf.Clamp(vp.x - zoom / 2, 0, 1 - zoom), Mathf.Clamp(vp.y - zoom / 2, 0, 1 - zoom));
                        Graphics.Blit(big, mid, new Vector2(zoom, zoom), off);
                    }
                    Graphics.Blit(mid, small);
                    var prev = RenderTexture.active; RenderTexture.active = small;
                    int col = clip.frames % ClipPlayer.Cols, row = clip.frames / ClipPlayer.Cols;
                    clip.sheet.ReadPixels(new Rect(0, 0, ClipPlayer.CellW, ClipPlayer.CellH), col * ClipPlayer.CellW,
                                         ClipPlayer.SheetH - (row + 1) * ClipPlayer.CellH);
                    RenderTexture.active = prev;
                    clip.frames++;
                    if (clip.frames == ClipPlayer.Frames)
                    {
                        clip.sheet.Apply();
                        File.WriteAllBytes(Path.Combine(dir, topic + ".jpg"), clip.sheet.EncodeToJPG(92));
                        Debug.Log($"[Clips] {Time.realtimeSinceStartup - start,6:0}s  saved '{topic}'");
                    }
                }
                // clips that ended early: keep what was filmed, the last frame repeated
                foreach (var kv in clips.Where(k => k.Value.frames > 0 && k.Value.frames < ClipPlayer.Frames))
                {
                    var c = kv.Value; int last = c.frames - 1;
                    var lastPx = c.sheet.GetPixels(last % ClipPlayer.Cols * ClipPlayer.CellW, ClipPlayer.SheetH - (last / ClipPlayer.Cols + 1) * ClipPlayer.CellH, ClipPlayer.CellW, ClipPlayer.CellH);
                    for (int f = c.frames; f < ClipPlayer.Frames; f++)
                        c.sheet.SetPixels(f % ClipPlayer.Cols * ClipPlayer.CellW, ClipPlayer.SheetH - (f / ClipPlayer.Cols + 1) * ClipPlayer.CellH, ClipPlayer.CellW, ClipPlayer.CellH, lastPx);
                    c.sheet.Apply();
                    File.WriteAllBytes(Path.Combine(dir, kv.Key + ".jpg"), c.sheet.EncodeToJPG(92));
                    Debug.Log($"[Clips] saved short '{kv.Key}' ({c.frames} frames)");
                }
                Debug.Log("[Clips] missing: " + string.Join(", ", pages.Where(p => !clips.ContainsKey(p))));
            }
            finally
            {
                if (Camera.main != null) Camera.main.targetTexture = null;
                if (hud != null) hud.renderMode = RenderMode.ScreenSpaceOverlay;
                Autopilot.FollowsGuide = false;
                if (Autopilot.On && Autopilot.I != null) Autopilot.I.Toggle();
                PlayerPrefs.DeleteKey(Key); SaveSystem.Key = SaveSystem.DefaultKey;
                AudioListener.volume = volume;
                Time.timeScale = 1f;
            }
        }
    }
}
