// Assets/Scripts/Presentation/Player/CharacterSprite.cs
// Frame animation for every person (player, visitors, staff).
// Works with 8 directions (Kenney placeholder) or 2 directions + flip (your Krita figure: front = SE, back = NE).
using System;
using UnityEngine;

namespace RL.Presentation
{
    [Serializable]
    public class DirectionFrames
    {
        public Sprite[] idle = new Sprite[0];
        public Sprite[] walk = new Sprite[0];
        public Sprite[] carry = new Sprite[0];     // carry walk; empty = use walk
    }

    [RequireComponent(typeof(SpriteRenderer))]
    public class CharacterSprite : MonoBehaviour
    {
        [Tooltip("The player: keeps animating while a lesson pauses the museum (Coach)")] public bool unscaled;
        [Tooltip("8 entries (E, NE, N, NW, W, SW, S, SE) or 2 entries (front SE, back NE)")]
        public DirectionFrames[] directions = new DirectionFrames[0];
        public float fps = 8f;
        [Tooltip("Body bob while walking, in world units (adds life to 4-frame walks)")] public float bob = 0.03f;

        public Vector2 Velocity;      // set by the mover every frame
        public bool Carrying;         // set by CarryStack.Show: holds the tray even when standing still
        [Tooltip("Optional: the same person holding the mop (the player; same directions as above)")]
        public DirectionFrames[] mopDirections = new DirectionFrames[0];
        public bool HoldingMop;       // set by PlayerController: use mopDirections

        /// <summary>For CarryStack: which view is showing, whether it is mirrored, and the bob this frame.</summary>
        public bool TwoWay => directions.Length > 0 && directions.Length < 8;
        public bool FacingBack { get; private set; }
        public bool Flipped => _sr != null && _sr.flipX;
        public float BobOffset { get; private set; }

        SpriteRenderer _sr;
        Vector3 _base;
        float _t;
        int _dir = 6;                 // start facing the camera (S)

        void Awake() { _sr = GetComponent<SpriteRenderer>(); _base = transform.localPosition; }

        void LateUpdate()
        {
            bool moving = Velocity.sqrMagnitude > 0.0004f;
            if (moving)
            {
                float ang = Mathf.Atan2(Velocity.y, Velocity.x) * Mathf.Rad2Deg; // 0 = right, 90 = up
                _dir = ((Mathf.RoundToInt(ang / 45f) % 8) + 8) % 8;              // 0 E, 1 NE, 2 N, 3 NW, 4 W, 5 SW, 6 S, 7 SE
            }
            _t += (unscaled ? Time.unscaledDeltaTime : Time.deltaTime) * fps;
            var (frames, flip) = Pick(moving);
            if (frames != null && frames.Length > 0) _sr.sprite = frames[(int)_t % frames.Length];
            _sr.flipX = flip;
            float y = moving ? Mathf.Abs(Mathf.Sin(_t * Mathf.PI / 2f)) * bob : Mathf.Sin((unscaled ? Time.unscaledTime : Time.time) * 2f) * bob * 0.25f;
            BobOffset = y;
            transform.localPosition = _base + new Vector3(0f, y, 0f);
        }

        readonly Sprite[] _still = new Sprite[1];
        /// <summary>One-frame "animation" without a new array every frame (Day 24: no garbage per frame).</summary>
        Sprite[] Still(Sprite s) { _still[0] = s; return _still; }

        (Sprite[] frames, bool flip) Pick(bool moving)
        {
            var set = HoldingMop && mopDirections != null && mopDirections.Length == directions.Length ? mopDirections : directions;
            if (set.Length == 0) return (null, false);
            DirectionFrames d;
            bool flip = false;
            if (set.Length >= 8) d = set[_dir];
            else
            {
                // 2-direction art: up-ish directions use the back view, left-ish directions flip.
                bool back = _dir == 1 || _dir == 2 || _dir == 3;
                d = set[Mathf.Min(back ? 1 : 0, set.Length - 1)];
                FacingBack = back && set.Length > 1;
                flip = _dir == 3 || _dir == 4 || _dir == 5;
            }
            // Carrying: keep the tray in the hands when standing still too (first carry frame), not the empty-handed idle.
            Sprite[] f = Carrying && d.carry.Length > 0 ? (moving ? d.carry : Still(d.carry[0])) : (moving ? d.walk : d.idle);
            if (f == null || f.Length == 0) f = d.idle;
            return (f, flip);
        }
    }
}
