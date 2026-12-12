// Assets/Scripts/Presentation/World/HallGate.cs
// The rope across the corridor between Hall I and Hall II (the Roman wing). It stays up until Hall I is fully
// restored (all 8 artifacts on display); then the rope drops, the corridor opens for walking and Dr. Nadia says so.
// Walk up to it before then and she tells you how many artifacts are still missing.
// Built by SceneBuilder on the layout's "gate" object; the scene is saved with the rope up.
using System.Collections;
using System.Linq;
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class HallGate : MonoBehaviour
    {
        bool _open;
        float _nextHint;
        Transform _player;

        public static bool IsOpen => Game.I != null && Progression.HallOpen(2, Game.I.Save, Game.I.Cases);
        /// <summary>Hall II is open (cached when the gate changes; true in scenes without a gate). Until then Hall II
        /// is completely closed: its stations have no bubbles, outlines or actions, no staff work there and no visitors
        /// go there (Station.Locked).</summary>
        public static bool Opened { get; private set; } = true;

        void Start()
        {
            Apply(IsOpen, animate: false);
            Game.I.Changed += OnChanged;
            var pc = FindAnyObjectByType<PlayerController>();
            if (pc != null) _player = pc.transform;
        }

        void OnDestroy() { Opened = true; if (Game.I != null) Game.I.Changed -= OnChanged; }

        void OnChanged() { if (!_open && IsOpen) Apply(true, animate: true); }

        void Apply(bool open, bool animate)
        {
            _open = open;
            Opened = open;
            Game.I.Layout.GateOpen = open;           // paths (staff, guide trail, autopilot) may now use the corridor
            foreach (var st in Station.All)          // Hall II's coloured floor outlines appear only when it opens
            {
                if (st.hall < 2) continue;
                var marker = st.transform.Find("Marker");
                if (marker != null) marker.gameObject.SetActive(open);
            }
            foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = !open;
            if (!open) return;
            if (animate) StartCoroutine(Drop());
            else foreach (var sr in GetComponentsInChildren<SpriteRenderer>()) sr.enabled = false;
        }

        IEnumerator Drop()
        {
            yield return new WaitForSecondsRealtime(3f);   // after the "Hall I is fully restored" line (real time: a lesson may pause the museum)
            Game.I.Say("The rope is down: Hall II, the Roman wing, is open! Take the corridor on the right of Hall I.");
            AudioManager.Play("unlock");
            var srs = GetComponentsInChildren<SpriteRenderer>();
            var scales = new Vector3[srs.Length];
            for (int i = 0; i < srs.Length; i++) scales[i] = srs[i].transform.localScale;
            for (float t = 0; t < 0.6f; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < srs.Length; i++) srs[i].transform.localScale = new Vector3(scales[i].x, scales[i].y * (1f - t / 0.6f), 1f);
                yield return null;
            }
            for (int i = 0; i < srs.Length; i++) { srs[i].enabled = false; srs[i].transform.localScale = scales[i]; }
        }

        void Update()
        {
            if (_open || _player == null || Time.time < _nextHint) return;
            if (Vector2.Distance(_player.position, transform.position) > 1.4f) return;
            _nextHint = Time.time + 20f;
            int left = Game.I.Cases.Values.Count(c => c.Hall == 1 && !Game.I.Save.displayed.Contains(c.Id));
            Game.I.Say($"Hall II, the Roman wing, is through here. It opens when Hall I is fully restored: {left} more artifact{(left == 1 ? "" : "s")} to display.");
        }
    }
}
