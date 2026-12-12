// Assets/Scripts/Presentation/Player/CameraFollow.cs
// Smooth orthographic follow with pinch / scroll zoom. Portrait phones get a closer view than landscape screens.
using UnityEngine;
using UnityEngine.InputSystem;

namespace RL.Presentation
{
    [RequireComponent(typeof(Camera))]
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float smoothTime = 0.3f;
        public float portraitSize = 5.5f, landscapeSize = 4.2f;
        public float minZoom = 0.8f, maxZoom = 1.3f;
        public Vector2 offset = new Vector2(0f, 0.6f);

        Camera _cam; Vector3 _vel; float _zoom = 1f; float _lastPinch;

        void Awake() { _cam = GetComponent<Camera>(); _cam.orthographic = true; }

        void LateUpdate()
        {
            if (target == null) return;
            var goal = new Vector3(target.position.x + offset.x, target.position.y + offset.y, transform.position.z);
            // unscaled: the camera keeps following Maya while a lesson pauses the museum (Time.timeScale = 0)
            transform.position = Vector3.SmoothDamp(transform.position, goal, ref _vel, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);

            var mouse = Mouse.current;
            if (mouse != null && !InputReader.Blocked) _zoom -= mouse.scroll.ReadValue().y * 0.0008f;
            var ts = Touchscreen.current;
            if (ts != null && ts.touches.Count >= 2 && ts.touches[0].isInProgress && ts.touches[1].isInProgress)
            {
                float d = Vector2.Distance(ts.touches[0].position.ReadValue(), ts.touches[1].position.ReadValue());
                if (_lastPinch > 0f) _zoom -= (d - _lastPinch) * 0.002f;
                _lastPinch = d;
            }
            else _lastPinch = 0f;
            _zoom = Mathf.Clamp(_zoom, minZoom, maxZoom);
            float baseSize = _cam.aspect < 1f ? portraitSize : landscapeSize;
            _cam.orthographicSize = baseSize * _zoom;
        }
    }
}
