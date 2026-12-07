// Assets/Scripts/Presentation/World/RevivalItem.cs
// Marks a piece of the hall that returns at a revival stage (see HallRevival). Two kinds:
//   Appear : hidden (and replaced by its dusty stand-in, if it has one) until the stage, then pops in.
//   Light  : always there, but its flames and lights stay out until the stage.
//   Clear  : rubble that is there from the start and is cleared away at the stage.
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RL.Presentation
{
    public class RevivalItem : MonoBehaviour
    {
        public enum Kind { Appear, Light, Clear }
        public Kind kind = Kind.Appear;
        [Range(1, HallRevival.MaxStage)] public int stage = 1;
        [Tooltip("Dusty rubble standing in this spot until the piece returns (optional)")] public GameObject standIn;

        Vector3 _base; bool _baseSet;
        public Vector3 BaseScale { get { if (!_baseSet) { _base = transform.localScale; _baseSet = true; } return _base; } }

        /// <summary>on = the hall has reached this item's stage.</summary>
        public void Show(bool on)
        {
            _ = BaseScale;
            switch (kind)
            {
                case Kind.Appear:
                    foreach (var r in GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = on;
                    foreach (var l in GetComponentsInChildren<Light2D>(true)) l.enabled = on;
                    if (standIn != null) standIn.SetActive(!on);
                    break;
                case Kind.Light:
                    foreach (var l in GetComponentsInChildren<Light2D>(true)) l.enabled = on;
                    foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
                        r.color = on ? Color.white : new Color(0.62f, 0.6f, 0.58f);   // a cold, unlit torch
                    break;
                case Kind.Clear:
                    gameObject.SetActive(!on);
                    break;
            }
        }
    }
}
