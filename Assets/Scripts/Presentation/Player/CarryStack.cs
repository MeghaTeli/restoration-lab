// Assets/Scripts/Presentation/Player/CarryStack.cs
// Draws carried shards (a stack of chips) or a carried artifact above a character's head.
// The character root has a SortingGroup, so these orders only sort inside that person: always above the body (order 0).
using System.Collections.Generic;
using UnityEngine;

namespace RL.Presentation
{
    public class CarryStack : MonoBehaviour
    {
        public Sprite chip;
        public float headHeight = 0.62f;
        public float step = 0.06f;
        readonly List<SpriteRenderer> _chips = new List<SpriteRenderer>();
        SpriteRenderer _artifact;

        void Awake()
        {
            _artifact = NewRenderer("Artifact");
            _artifact.sortingOrder = 50;
            _artifact.transform.localScale = Vector3.one * 0.55f;
        }

        SpriteRenderer NewRenderer(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "World";
            return sr;
        }

        /// <summary>Show n shards, or the artifact with this case id (null = none).</summary>
        public void Show(int shards, string artifactId)
        {
            while (_chips.Count < shards) { var sr = NewRenderer("Chip"); sr.sprite = chip; sr.sortingOrder = 10 + _chips.Count; _chips.Add(sr); }
            for (int i = 0; i < _chips.Count; i++)
            {
                _chips[i].enabled = i < shards;
                _chips[i].transform.localPosition = new Vector3(Mathf.Sin(i * 1.7f) * 0.01f, headHeight + i * step, 0f);
                _chips[i].color = i % 2 == 0 ? Color.white : new Color(0.93f, 0.9f, 0.84f);
            }
            _artifact.enabled = !string.IsNullOrEmpty(artifactId);
            if (_artifact.enabled) { _artifact.sprite = ArtifactArt.Get(artifactId); _artifact.transform.localPosition = new Vector3(0f, headHeight - 0.05f, 0f); }
        }

    }
}
