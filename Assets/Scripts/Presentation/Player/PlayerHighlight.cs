// Assets/Scripts/Presentation/Player/PlayerHighlight.cs
// Makes the player easy to spot and shows what you can use right now:
// a softly pulsing teal ring under the player, and a gold ring under the nearest usable station
// (the one the action button talks about). Both rings are built and saved by SceneBuilder.
using RL.Core;
using UnityEngine;

namespace RL.Presentation
{
    public class PlayerHighlight : MonoBehaviour
    {
        public SpriteRenderer ring;    // under the player's feet
        public SpriteRenderer focus;   // under the station in reach

        static readonly Vector2 RingSize = new Vector2(0.42f, 0.21f);

        void LateUpdate()
        {
            float t = Time.unscaledTime;   // keeps pulsing while a lesson pauses the museum
            if (ring != null)
            {
                ring.transform.position = transform.position;
                float s = 1f + 0.07f * Mathf.Sin(t * 4f);
                ring.transform.localScale = new Vector3(RingSize.x * s, RingSize.y * s, 1f);
            }

            if (focus == null) return;
            var p = PlayerController.I;
            var st = p != null ? p.Nearest : null;
            focus.enabled = st != null;
            if (st == null) return;
            var c = IsoMath.CellCenter(st.c + (st.w - 1) * 0.5f, st.r + (st.h - 1) * 0.5f);
            focus.transform.position = new Vector3(c.X, c.Y, 0f);
            float size = (0.75f + 0.55f * Mathf.Max(st.w, st.h)) * (1f + 0.05f * Mathf.Sin(t * 5f));
            focus.transform.localScale = new Vector3(RingSize.x * size, RingSize.y * size, 1f);
        }
    }
}
