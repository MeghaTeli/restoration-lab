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
            if (body != null) body.unscaled = true;      // Maya keeps moving while a lesson pauses the museum
            // No friction: the hall is a grid of diamond-shaped footprints, and with Unity's default friction (0.4)
            // the round collider gripped every corner it touched. Frictionless, it slides along and around them.
            var col = GetComponent<CircleCollider2D>();
            if (col != null) col.sharedMaterial = new PhysicsMaterial2D("Player (no friction)") { friction = 0f, bounciness = 0f };
        }

        void Update()
        {
            _move = Autopilot.On ? Autopilot.I.Move : InputReader.Move();
            if (body != null) { body.Velocity = _move; body.Carrying = Game.I.Carried > 0 || Game.I.TrayFull; }
            if (stack != null) stack.Show(Game.I.Carried, Game.I.OnTray, Game.I.Save.carriedDirty);

            MopAsYouWalk();
            if (Time.timeScale == 0f) _rb.linearVelocity = _move * speed;   // paused by a lesson: Coach steps the physics
            Nearest = FindNearest();
            if (InputReader.ActionPressed() && Nearest != null)
            {
                var v = Nearest.CurrentVerb();
                if (!v.IsNone && v.Enabled) Nearest.Use();
            }

            if (_move.sqrMagnitude > 0.01f)
            {
                _stepTimer -= Time.unscaledDeltaTime;
                if (_stepTimer <= 0f) { AudioManager.Play("footstep"); _stepTimer = 0.42f; }
            }
        }

        void FixedUpdate() => _rb.linearVelocity = _move * speed;

        // ------------------------------------------------------------------ the mop
        SpriteRenderer _mop;

        /// <summary>With the mop in hand, any dirty patch you walk over is cleaned (no button needed).</summary>
        void MopAsYouWalk()
        {
            bool has = Game.I.HasMop;
            if (body != null && body.mopDirections != null && body.mopDirections.Length > 0)
            {
                body.HoldingMop = has;                    // Maya's own frames with the mop in her hands
                if (_mop != null) _mop.enabled = false;
            }
            else
            {
                if (has && _mop == null) _mop = MakeMop();   // older scenes without the mop frames: a mop beside her
                if (_mop != null) _mop.enabled = has;
            }
            if (!has) return;
            var dirt = LitterManager.Nearest(transform.position, null);
            if (dirt != null && dirt.CellDistance(transform.position) <= 0.55f) dirt.Sweep(byStaff: false);
        }

        SpriteRenderer MakeMop()
        {
            var go = new GameObject("Mop");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0.22f, 0.05f, 0f);
            go.transform.localScale = Vector3.one * 0.42f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>("UI/mop");
            sr.sortingLayerName = "World";
            var bodySr = body != null ? body.GetComponentInChildren<SpriteRenderer>() : null;
            if (bodySr != null) { sr.sortingLayerName = bodySr.sortingLayerName; sr.sortingOrder = bodySr.sortingOrder + 1; }
            return sr;
        }

        /// <summary>The nearest usable station in reach. Litter only counts when nothing else is in reach, so a
        /// crumpled ticket by the bench never takes the action button away from the bench.</summary>
        Station FindNearest()
        {
            Station best = null, litter = null; float bestD = float.MaxValue, litterD = float.MaxValue;
            Vector2 p = transform.position;
            var guided = GuideMarkers.Target;            // where the golden trail leads
            foreach (var s in Station.All)
            {
                if (s.Locked) continue;                  // Hall II before it opens
                if (!GuideFocus.Allows(s)) continue;     // while Dr. Nadia guides, only what she shows works
                float d = s.CellDistance(p);
                if (d > s.reach) continue;
                // two stations in reach (the crates and Bench 1 share a stand cell): the one the guide points at wins,
                // so following the lights always gives the action the guide talks about (guide bot finding)
                if (s == guided) d -= 0.4f;
                if (s is LitterStation) { if (d < litterD) { litter = s; litterD = d; } continue; }
                var v = s.CurrentVerb();
                if (v.IsNone) continue;
                if (!v.Enabled) d += 0.75f;              // something you can do wins over a hint next to it (booth vs counter)
                if (d >= bestD) continue;
                best = s; bestD = d;
            }
            return best ?? litter;
        }
    }
}
