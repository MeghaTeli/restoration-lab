// Assets/Scripts/Presentation/Systems/AudioManager.cs
// Plays effects from Assets/Resources/Audio/Sfx/<name>.wav and loops music from Resources/Audio/Music.
// Day 22 mix: every sound's level lives in the Mix table below (one place to tune). Effects play on a small pool
// of sources, so the random pitch of one sound never bends another that is still ringing. Sounds that repeat a
// lot get +-8 % pitch, and the same sound is not started twice within 60 ms (three calls in one frame = one sound).
// Music: the title loop plays under the title card, the hall loop after Begin / Continue, with a short crossfade.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace RL.Presentation
{
    public class AudioManager : MonoBehaviour
    {
        static AudioManager _i;

        /// <summary>Relative level of each effect (1 = as recorded). Lower the ones heard most often.</summary>
        static readonly Dictionary<string, float> Mix = new Dictionary<string, float>
        {
            ["footstep"] = 0.55f,     // about 2.5 per second while walking: quiet so it fades into the background
            ["chime"] = 0.6f,         // every placed shard and display: bright, would tire first
            ["register"] = 0.7f,      // every ticket collection
            ["ui_tap"] = 0.6f,
            ["panel_open"] = 0.7f, ["panel_close"] = 0.7f,
            ["clink"] = 0.75f, ["pickup"] = 0.8f, ["slot_snap"] = 0.85f, ["storage"] = 0.85f,
            ["thud"] = 0.75f,         // mistakes: clear but not punishing
            ["stamp"] = 0.85f,
            ["coin"] = 0.8f, ["hint"] = 0.8f, ["satchel"] = 1f, ["unlock"] = 0.9f, ["fanfare"] = 0.9f,
            ["dig"] = 0.7f, ["splash"] = 0.7f,          // Hall II stage 3: the yard and the wash basin
        };

        /// <summary>Sounds heard many times in a row get a random pitch so they never sound machine-gunned.</summary>
        static readonly HashSet<string> Varied = new HashSet<string>
            { "footstep", "clink", "coin", "pickup", "register", "slot_snap", "ui_tap", "storage", "chime", "dig", "splash" };

        const float PitchRange = 0.08f, MinGap = 0.06f, MusicFade = 0.8f;

        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        readonly List<AudioSource> _pool = new List<AudioSource>();
        int _next;
        AudioSource _music;
        float _musicLevel = 1f;          // 0..1 during a crossfade, times the music slider
        Coroutine _fade;

        public string titleMusic = "title_loop";
        public string musicClip = "hall_egypt_loop";

        void Awake()
        {
            _i = this;
            for (int k = 0; k < 6; k++) { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; _pool.Add(s); }
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true; _music.playOnAwake = false;
            foreach (var c in Resources.LoadAll<AudioClip>("Audio/Sfx")) _clips[c.name] = c;
        }

        void Start()
        {
            ApplyVolumes();
            Music(titleMusic);           // the title card opens at start (Hud.Start)
        }

        public static void ApplyVolumes()
        {
            if (_i == null || Game.I == null) return;
            _i._music.volume = Game.I.Save.settings.music * _i._musicLevel;
        }

        static float Sfx => Game.I != null ? Game.I.Save.settings.sfx : 0.8f;

        /// <summary>Switch the music loop (no-op if it is already playing).</summary>
        public static void Music(string name)
        {
            if (_i == null) return;
            if (_i._music.clip != null && _i._music.clip.name == name && _i._music.isPlaying) return;
            var clip = Resources.Load<AudioClip>("Audio/Music/" + name);
            if (clip == null) return;
            if (_i._fade != null) _i.StopCoroutine(_i._fade);
            _i._fade = _i.StartCoroutine(_i.Crossfade(clip));
        }

        /// <summary>The hall loop: called when the player leaves the title card.</summary>
        public static void HallMusic() { if (_i != null) Music(_i.musicClip); }

        IEnumerator Crossfade(AudioClip clip)
        {
            if (_music.isPlaying)
                for (float t = 0; t < MusicFade; t += Time.unscaledDeltaTime) { _musicLevel = 1f - t / MusicFade; ApplyVolumes(); yield return null; }
            _music.clip = clip;
            _music.Play();
            for (float t = 0; t < MusicFade; t += Time.unscaledDeltaTime) { _musicLevel = t / MusicFade; ApplyVolumes(); yield return null; }
            _musicLevel = 1f; ApplyVolumes();
            _fade = null;
        }

        public static void Play(string name, float delay = 0f)
        {
            if (_i == null || !_i._clips.TryGetValue(name, out var clip)) return;
            if (delay > 0f) { _i.StartCoroutine(_i.Later(clip, delay)); return; }
            _i.PlayNow(clip);
        }

        IEnumerator Later(AudioClip c, float d)
        {
            yield return new WaitForSeconds(d);
            PlayNow(c);
        }

        void PlayNow(AudioClip c)
        {
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(c.name, out var last) && now - last < MinGap) return;
            _lastPlayed[c.name] = now;
            // A free source if there is one, so a ringing fanfare is never re-pitched; otherwise the oldest.
            AudioSource src = null;
            for (int k = 0; k < _pool.Count && src == null; k++)
                if (!_pool[(_next + k) % _pool.Count].isPlaying) { src = _pool[(_next + k) % _pool.Count]; _next = (_next + k) % _pool.Count; }
            if (src == null) src = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            src.pitch = Varied.Contains(c.name) ? Random.Range(1f - PitchRange, 1f + PitchRange) : 1f;
            src.PlayOneShot(c, (Mix.TryGetValue(c.name, out var v) ? v : 1f) * Sfx);
        }
    }
}
