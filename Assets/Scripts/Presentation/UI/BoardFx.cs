// Assets/Scripts/Presentation/UI/BoardFx.cs
// Small pieces of life for the restoration board (CaseSheet): dragging a shard, a gap that glows when the
// selected shard could fit, a piece snapping in, a refused piece shaking, and sparkles when the artifact is whole.
using RL.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace RL.Presentation
{
    /// <summary>A gap in the artifact. Click it (or drop a shard on it) to put the selected shard there.</summary>
    public class PieceTarget : MonoBehaviour, IPointerClickHandler
    {
        public int bench; public string slot;
        public void OnPointerClick(PointerEventData e) => CaseSheet.PlaceOn(bench, slot);
    }

    /// <summary>Drag a shard card from the bench onto the artifact.</summary>
    public class ShardDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public string shardId;
        public Sprite picture; public Color tint = Color.white;
        RectTransform _ghost;

        public void OnBeginDrag(PointerEventData e)
        {
            CaseSheet.BeginDrag(shardId);
            var img = UIFactory.Picture(CaseSheet.Root, "Dragged shard", picture, tint);
            img.preserveAspect = true; img.raycastTarget = false;
            _ghost = img.rectTransform;
            _ghost.anchorMin = _ghost.anchorMax = new Vector2(0.5f, 0.5f);
            _ghost.sizeDelta = new Vector2(150, 150);
            _ghost.localScale = Vector3.one * 1.1f;
            AudioManager.Play("pickup");
            OnDrag(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (_ghost == null) return;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(CaseSheet.Root, e.position, null, out var p))
                _ghost.anchoredPosition = p;
            _ghost.localRotation = Quaternion.Euler(0, 0, Mathf.Clamp(-e.delta.x * 0.6f, -12f, 12f));
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (_ghost != null) Destroy(_ghost.gameObject);
            var hit = e.pointerCurrentRaycast.gameObject;
            var t = hit != null ? hit.GetComponentInParent<PieceTarget>() : null;
            if (t != null) CaseSheet.PlaceOn(t.bench, t.slot);
        }

        void OnDisable() { if (_ghost != null) Destroy(_ghost.gameObject); }
    }

    /// <summary>Colour breathing between two colours (a gap the selected shard could fill).</summary>
    public class UIPulse : MonoBehaviour
    {
        public Color a, b; public float speed = 4f;
        Graphic _g;
        void Awake() => _g = GetComponent<Graphic>();
        void Update() { if (_g != null) _g.color = Color.Lerp(a, b, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed)); }
    }

    /// <summary>A piece clicks into place: a short overshoot and a warm flash fading to its own colours.</summary>
    public class UISnap : MonoBehaviour
    {
        float _t; Graphic _g; Vector3 _s;
        void Awake() { _g = GetComponent<Graphic>(); _s = transform.localScale; }
        void Update()
        {
            _t += Time.unscaledDeltaTime;
            float x = Mathf.Clamp01(_t / 0.35f);
            transform.localScale = _s * (1f + 0.16f * Mathf.Sin(x * Mathf.PI) * (1f - x));
            if (_g != null) _g.color = Color.Lerp(new Color(1f, 0.92f, 0.6f), Color.white, x);
            if (x >= 1f) { transform.localScale = _s; Destroy(this); }
        }
    }

    /// <summary>A refused piece: a quick red shake.</summary>
    public class UIShake : MonoBehaviour
    {
        public Color rest;
        float _t; Graphic _g; Vector2 _p; RectTransform _rt;
        void Awake() { _g = GetComponent<Graphic>(); _rt = (RectTransform)transform; _p = _rt.anchoredPosition; }
        void Update()
        {
            _t += Time.unscaledDeltaTime;
            float x = Mathf.Clamp01(_t / 0.45f);
            _rt.anchoredPosition = _p + new Vector2(Mathf.Sin(_t * 60f) * 10f * (1f - x), 0);
            if (_g != null) _g.color = Color.Lerp(new Color(0.9f, 0.2f, 0.2f, 0.85f), rest, x);
            if (x >= 1f) { _rt.anchoredPosition = _p; Destroy(this); }
        }
    }

    /// <summary>A star that flies out from the restored artifact and fades.</summary>
    public class UISparkle : MonoBehaviour
    {
        public Vector2 velocity; float _t; Graphic _g; RectTransform _rt;
        void Awake() { _g = GetComponent<Graphic>(); _rt = (RectTransform)transform; }
        void Update()
        {
            _t += Time.unscaledDeltaTime;
            _rt.anchoredPosition += velocity * Time.unscaledDeltaTime;
            velocity *= 1f - 1.8f * Time.unscaledDeltaTime;
            _rt.localRotation = Quaternion.Euler(0, 0, _t * 140f);
            if (_g != null) { var c = _g.color; c.a = Mathf.Clamp01(1.4f - _t); _g.color = c; }
            if (_t > 1.5f) Destroy(gameObject);
        }
    }
}
