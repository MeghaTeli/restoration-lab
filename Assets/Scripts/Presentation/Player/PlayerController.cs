// Assets/Scripts/Presentation/Player/PlayerController.cs
// Moves the conservator, finds the nearest usable station and triggers it.
using UnityEngine;

namespace RL.Presentation
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        public CharacterSprite body;
        public CarryStack stack;
        public float speed = RL.Core.Balance.PlayerSpeed;

        public static PlayerController I { get; private set; }
        public Station Nearest { get; private set; }

        Rigidbody2D _rb;
        Vector2 _move;
        float _stepTimer;

        void Awake()
        {
            I = this;
            if (GetComponent<Autopilot>() == null) gameObject.AddComponent<Autopilot>();   // F5: watch the game play itself
            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        void Update()
        {
            _move = Autopilot.On ? Autopilot.I.Move : InputReader.Move();
            if (body != null) { body.Velocity = _move; body.Carrying = Game.I.Carried > 0 || Game.I.TrayFull; }
            if (stack != null) stack.Show(Game.I.Carried, Game.I.OnTray, Game.I.Save.carriedDirty);

            Nearest = FindNearest();
            if (InputReader.ActionPressed() && Nearest != null)
            {
                var v = Nearest.CurrentVerb();
                if (!v.IsNone && v.Enabled) Nearest.Use();
            }

            if (_move.sqrMagnitude > 0.01f)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f) { AudioManager.Play("footstep"); _stepTimer = 0.42f; }
            }
        }

        void FixedUpdate() => _rb.linearVelocity = _move * speed;

        /// <summary>The nearest usable station in reach. Litter only counts when nothing else is in reach, so a
        /// crumpled ticket by the bench never takes the action button away from the bench.</summary>
        Station FindNearest()
        {
            Station best = null, litter = null; float bestD = float.MaxValue, litterD = float.MaxValue;
            Vector2 p = transform.position;
            foreach (var s in Station.All)
            {
                float d = s.CellDistance(p);
                if (d > s.reach) continue;
                if (s is LitterStation) { if (d < litterD) { litter = s; litterD = d; } continue; }
                if (d >= bestD || s.CurrentVerb().IsNone) continue;
                best = s; bestD = d;
            }
            return best ?? litter;
        }
    }
}
