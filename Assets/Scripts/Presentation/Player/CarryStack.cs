// Assets/Scripts/Presentation/Player/CarryStack.cs
// Draws carried shards (a stack of chips) or a carried artifact on the tray the character holds.
// The character root has a SortingGroup, so these orders only sort inside that person: above the body (order 0)
// in the front view, behind it in the back view (the tray is then on the far side of the body).
using System.Collections.Generic;
using UnityEngine;

namespace RL.Presentation
{
    public class CarryStack : MonoBehaviour
    {
        public Sprite chip;
        [Tooltip("Placeholder figures without a tray: items float at this height above the feet")]
        public float headHeight = 0.62f;
        public float chipStep = 0.035f;
        [Tooltip("Middle of the tray's top in the front carry frames (cast pack: 256 px per unit, pivot at the feet)")]
        public Vector2 trayFront = new Vector2(0.07f, 0.23f);
        [Tooltip("Same for the back carry frames, where the tray is on the far side of the body")]
        public Vector2 trayBack = new Vector2(0.16f, 0.375f);
        public float artifactScale = 0.4f, chipScale = 0.6f;
        [Tooltip("Artifact sprites stand 64 px (0.25 units) above their pivot (Tools/art/make_art.py); undone so it sits on the tray")]
        public float artifactFoot = 0.25f;

        readonly List<SpriteRenderer> _chips = new List<SpriteRenderer>();
        SpriteRenderer _artifact;
        CharacterSprite _body;
        int _shards; bool _hasArtifact;

        void Awake()
        {
            _artifact = NewRenderer("Artifact");
            _artifact.transform.localScale = Vector3.one * artifactScale;
            var b = transform.parent != null ? transform.parent.Find("Body") : null;
            if (b != null) _body = b.GetComponent<CharacterSprite>();
        }

        SpriteRenderer NewRenderer(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "World";
            return sr;
        }

        static readonly Color Mud = new Color(0.62f, 0.45f, 0.3f);

        /// <summary>Show n shards (the first `dirty` of them muddy, fresh from the dig), or the artifact with this
        /// case id (null = none).</summary>
        public void Show(int shards, string artifactId, int dirty = 0)
        {
            while (_chips.Count < shards)
            {
                var sr = NewRenderer("Chip"); sr.sprite = chip;
                sr.transform.localScale = Vector3.one * chipScale;
                _chips.Add(sr);
            }
            _shards = shards;
            _hasArtifact = !string.IsNullOrEmpty(artifactId);
            for (int i = 0; i < _chips.Count; i++)
            {
                _chips[i].enabled = i < shards;
                _chips[i].color = i < dirty ? Mud : i % 2 == 0 ? Color.white : new Color(0.93f, 0.9f, 0.84f);
            }
            _artifact.enabled = _hasArtifact;
            if (_hasArtifact) _artifact.sprite = ArtifactArt.Get(artifactId);
            if (_body != null) _body.Carrying = shards > 0 || _hasArtifact;
            Place();
        }

        void LateUpdate() { if (_shards > 0 || _hasArtifact) Place(); }

        /// <summary>Follows the tray: front or back view, mirrored with the body, bobbing with the walk.</summary>
        void Place()
        {
            // with the mop in her hands there is no tray: what she carries floats over her head, so it stays visible
            bool tray = _body != null && _body.TwoWay && !_body.HoldingMop;
            bool back = tray && _body.FacingBack;
            Vector2 at = !tray ? new Vector2(0f, headHeight) : back ? trayBack : trayFront;
            if (tray && _body.Flipped) at.x = -at.x;
            if (_body != null) at.y += _body.BobOffset;
            int baseOrder = back ? -40 : 10;   // behind the body in the back view
            for (int i = 0; i < _shards && i < _chips.Count; i++)
            {
                _chips[i].transform.localPosition = new Vector3(at.x + Mathf.Sin(i * 1.7f) * 0.012f, at.y + 0.05f + i * chipStep, 0f);
                _chips[i].sortingOrder = baseOrder + i;
            }
            _artifact.transform.localPosition = new Vector3(at.x, at.y - (tray ? artifactFoot * artifactScale : 0f), 0f);
            _artifact.sortingOrder = baseOrder + 30;
        }
    }
}
