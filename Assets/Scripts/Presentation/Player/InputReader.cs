// Assets/Scripts/Presentation/Player/InputReader.cs
// One place that merges keyboard (WASD / arrows, Space / E) and the on-screen joystick + action button.
using UnityEngine;
using UnityEngine.InputSystem;

namespace RL.Presentation
{
    public static class InputReader
    {
        public static Vector2 JoystickValue;   // written by VirtualJoystick
        static bool _actionTapped;              // written by the action button
        public static bool Blocked;             // true while a full-screen panel is open

        public static void TapAction() => _actionTapped = true;

        public static Vector2 Move()
        {
            if (Blocked) return Vector2.zero;
            Vector2 v = JoystickValue;
            var k = Keyboard.current;
            if (k != null)
            {
                if (k.aKey.isPressed || k.leftArrowKey.isPressed) v.x -= 1f;
                if (k.dKey.isPressed || k.rightArrowKey.isPressed) v.x += 1f;
                if (k.wKey.isPressed || k.upArrowKey.isPressed) v.y += 1f;
                if (k.sKey.isPressed || k.downArrowKey.isPressed) v.y -= 1f;
            }
            return Vector2.ClampMagnitude(v, 1f);
        }

        /// <summary>True once per press of Space / E / the action button.</summary>
        public static bool ActionPressed()
        {
            bool tapped = _actionTapped;
            _actionTapped = false;
            if (Blocked) return false;
            var k = Keyboard.current;
            return tapped || (k != null && (k.spaceKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame));
        }

        public static bool CancelPressed()
        {
            var k = Keyboard.current;
            return k != null && k.escapeKey.wasPressedThisFrame;
        }
    }
}
