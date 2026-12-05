// Assets/Scripts/Presentation/UI/VirtualJoystick.cs
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RL.Presentation
{
    /// <summary>Floating joystick: touch anywhere in the lower-left area, drag to move.</summary>
    public class VirtualJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        RectTransform _area, _base, _knob;
        const float Radius = 110f;

        void Awake()
        {
            _area = (RectTransform)transform;
            _base = UIFactory.Picture(transform, "Base", UIFactory.UISprite("joy_base"), Color.white).rectTransform;
            _base.anchorMin = _base.anchorMax = new Vector2(0.5f, 0.5f);
            _base.sizeDelta = new Vector2(Radius * 2.2f, Radius * 2.2f);
            _knob = UIFactory.Picture(_base, "Knob", UIFactory.UISprite("joy_knob"), Color.white).rectTransform;
            _knob.sizeDelta = new Vector2(120, 120);
            _base.anchoredPosition = new Vector2(0, -_area.rect.height * 0.15f);
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out var p))
                _base.anchoredPosition = p;
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(_base, e.position, e.pressEventCamera, out var p)) return;
            var v = Vector2.ClampMagnitude(p, Radius);
            _knob.anchoredPosition = v;
            InputReader.JoystickValue = v / Radius;
        }

        public void OnPointerUp(PointerEventData e)
        {
            _knob.anchoredPosition = Vector2.zero;
            InputReader.JoystickValue = Vector2.zero;
        }
    }
}
