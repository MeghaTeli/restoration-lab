// Assets/Scripts/Presentation/Systems/AudioManager.cs
// Plays effects from Assets/Resources/Audio/Sfx/<name>.wav and loops music from Resources/Audio/Music.
// Repeated sounds get a small random pitch so they never sound machine-gunned.
using System.Collections.Generic;
using UnityEngine;

namespace RL.Presentation
{
    public class AudioManager : MonoBehaviour
    {
        static AudioManager _i;
        readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        AudioSource _sfx, _music;
        public string musicClip = "hall_egypt_loop";

        void Awake()
        {
            _i = this;
            _sfx = gameObject.AddComponent<AudioSource>();
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            foreach (var c in Resources.LoadAll<AudioClip>("Audio/Sfx")) _clips[c.name] = c;
        }

        void Start()
        {
            var m = Resources.Load<AudioClip>("Audio/Music/" + musicClip);
            if (m != null) { _music.clip = m; _music.Play(); }
            ApplyVolumes();
        }

        public static void ApplyVolumes()
        {
            if (_i == null || Game.I == null) return;
            _i._music.volume = Game.I.Save.settings.music;
            _i._sfx.volume = Game.I.Save.settings.sfx;
        }

        public static void Play(string name, float delay = 0f)
        {
            if (_i == null || !_i._clips.TryGetValue(name, out var clip)) return;
            if (delay > 0f) { _i.StartCoroutine(_i.Later(clip, delay)); return; }
            _i.PlayNow(clip);
        }

        System.Collections.IEnumerator Later(AudioClip c, float d)
        {
            yield return new WaitForSeconds(d);
            PlayNow(c);
        }

        void PlayNow(AudioClip c)
        {
            _sfx.pitch = c.name == "footstep" || c.name == "clink" || c.name == "coin" ? Random.Range(0.92f, 1.08f) : 1f;
            _sfx.PlayOneShot(c);
        }
    }
}
