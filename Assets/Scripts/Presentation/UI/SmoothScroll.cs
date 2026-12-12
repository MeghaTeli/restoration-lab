// Assets/Scripts/Presentation/UI/SmoothScroll.cs
// Mouse-wheel scrolling for the panels that glides instead of jumping. Unity's ScrollRect moves the whole step in
// one frame (with our sensitivity, 360 px per wheel notch), which read as jerky in playtest. Here each notch sets a
// target and the content eases towards it on unscaled time, so it also works while a lesson pauses the game.
// Dragging (mouse or touch pad) is still ScrollRect's own, with its inertia.
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RL.Presentation
{
    [RequireComponent(typeof(ScrollRect))]
    public class SmoothScroll : MonoBehaviour, IScrollHandler, IBeginDragHandler
    {
        const float PerNotch = 120f;      // pixels per wheel notch (about one settings row)
        const float Ease = 16f;           // higher = snappier
        const float UnitsPerNotch = 6f;   // InputSystemUIInputModule.scrollDeltaPerTick (its default)

        ScrollRect _rect;
        float _target = -1f;

        void Awake()
        {
            _rect = GetComponent<ScrollRect>();
            _rect.scrollSensitivity = 0f;  // ScrollRect ignores the wheel: this component handles it
        }

        float MaxY => Mathf.Max(0f, _rect.content.rect.height - _rect.viewport.rect.height);

        public void OnScroll(PointerEventData e)
        {
            if (_rect.content == null || MaxY <= 0f) return;
            float notches = e.scrollDelta.y / UnitsPerNotch;
            float from = _target >= 0f ? _target : _rect.content.anchoredPosition.y;
            _target = Mathf.Clamp(from - notches * PerNotch, 0f, MaxY);
            _rect.velocity = Vector2.zero;
        }

        public void OnBeginDrag(PointerEventData e) => _target = -1f;   // grabbing the list stops the glide

        void LateUpdate()
        {
            if (_target < 0f || _rect.content == null) return;
            var p = _rect.content.anchoredPosition;
            p.y = Mathf.Lerp(p.y, Mathf.Min(_target, MaxY), 1f - Mathf.Exp(-Ease * Time.unscaledDeltaTime));
            if (Mathf.Abs(p.y - _target) < 0.5f) { p.y = _target; _target = -1f; }
            _rect.content.anchoredPosition = p;
        }
    }
}
