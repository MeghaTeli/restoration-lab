// Assets/Scripts/Presentation/UI/NameTags.cs
// A small name badge above staff ("Cleaner", "Courier · Leo", ...), collectors and the storeroom shelf.
// Playtest: shown on everyone all the time they cluttered the hall and covered the station bubbles. Now a badge
// shows only when it helps:
//  - Maya walks up close to that person or place;
//  - for a few seconds when someone new appears (a new hire, a collector walking in);
//  - while Dr. Nadia's card or lesson talks about them ("the Courier", "the storeroom");
//  - the storeroom sign also while Maya carries a collector piece (that is where it goes).
// A badge never sits on top of a station bubble or another badge: the one farther from Maya steps aside.
// Badges fade in and out. Drawn on the HUD canvas under the thought clouds; hidden while a panel or case sheet is open.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RL.Presentation
{
    public class NameTags : MonoBehaviour
    {
        readonly List<Tag> _shown = new List<Tag>();
        readonly Vector3[] _corners = new Vector3[4];
        const float Head = 1.02f;          // world units above the feet: just over the hair, under a thought cloud

        const float Near = 1.6f;           // world units from Maya: close enough to want to know who that is
        const float Intro = 4f;            // seconds a newcomer's badge shows
        const float FadeSpeed = 6f;

        class Tag
        {
            public Transform who; public SpriteRenderer body; public RectTransform rt; public Text text; public CanvasGroup group;
            public Vector3 offset = new Vector3(0f, Head, 0f);
            public string[] words;          // words in Dr. Nadia's lines that mean this one
            public float until;             // shown regardless until then (newcomer)
            public bool place;              // the storeroom sign
            public float alpha;
            public bool want;
            public float dist;
        }
        readonly Dictionary<Object, Tag> _tags = new Dictionary<Object, Tag>();
        RectTransform _layer;
        float _scan;

        public static void Ensure()
        {
            if (Hud.I != null && Hud.I.GetComponent<NameTags>() == null) Hud.I.gameObject.AddComponent<NameTags>();
        }

        static string[] Words(Staff s)
        {
            switch (s.role)
            {
                case Staff.Role.Cleaner: return new[] { "cleaner" };
                case Staff.Role.Courier: return new[] { "courier" };
                case Staff.Role.Digger: return new[] { "digger" };
                case Staff.Role.Restorer: return new[] { "restorer" };
                default: return new[] { "ticket clerk", "clerk" };
            }
        }

        static string Name(Staff s)
        {
            switch (s.role)
            {
                case Staff.Role.Cleaner: return "Cleaner";
                case Staff.Role.Courier: return "Courier · Leo";
                case Staff.Role.Digger: return "Digger · Omar";
                case Staff.Role.Restorer: return s.hall >= 2 ? "Restorer · Hall II" : "Restorer · Hall I";
                default: return "Ticket clerk · Sam";
            }
        }

        void LateUpdate()
        {
            if (Hud.I == null || Hud.I.Root == null) return;
            if (_layer == null)
            {
                _layer = UIFactory.Rect("Name Tags", Hud.I.Root).Place(0, 0, 1, 1);
                var bubbles = Hud.I.Root.Find("Bubbles");
                _layer.SetSiblingIndex(bubbles != null ? bubbles.GetSiblingIndex() : 0);   // under bubbles and clouds
            }
            // look for people now and then (staff are hired, collectors come and go)
            _scan -= Time.unscaledDeltaTime;
            if (_scan <= 0f)
            {
                _scan = 0.5f;
                foreach (var s in FindObjectsByType<Staff>(FindObjectsSortMode.None))
                    if (!_tags.ContainsKey(s)) _tags[s] = Make(s.transform, Name(s), new Color(0.12f, 0.36f, 0.48f, 0.92f), Words(s), _started);
                foreach (var st in Station.All)
                    if (st is StoreroomStation && !_tags.ContainsKey(st))
                    {
                        var tag = Make(st.transform, "Storeroom", new Color(0.09f, 0.45f, 0.42f, 0.94f), new[] { "storeroom", "store it", "shelves" }, false);
                        tag.body = null; tag.place = true;
                        // at the foot of the shelf's footprint (its middle cell), like a sign
                        tag.offset = st.Top - new Vector3(0f, 0.63f, 0f) - st.transform.position;
                        _tags[st] = tag;
                    }
                foreach (var c in Collector.Waiting)
                    if (c != null && !_tags.ContainsKey(c)) _tags[c] = Make(c.transform, "Collector", new Color(0.45f, 0.27f, 0.55f, 0.92f), new[] { "collector" }, true);
                _started = true;   // people already there when the hall loads are not "new"
            }
            bool panel = Panels.IsOpen || CaseSheet.IsOpen;
            string said = ((Coach.Active ? Coach.StepText : null) ?? Hud.GuideLine ?? "").ToLowerInvariant();
            var g = Game.I;
            var p = PlayerController.I;
            Vector2 maya = p != null ? (Vector2)p.transform.position : Vector2.zero;
            float now = Time.unscaledTime;
            List<Object> gone = null;
            _shown.Clear();
            foreach (var kv in _tags)
            {
                var t = kv.Value;
                if (kv.Key == null || t.who == null) { (gone ??= new List<Object>()).Add(kv.Key); continue; }
                bool can = !panel && t.who.gameObject.activeInHierarchy && (t.body == null || t.body.enabled)
                           && !(kv.Key is Station s && s.Locked) && Follow(t);
                t.dist = Vector2.Distance(maya, t.who.position + (t.place ? t.offset : Vector3.zero));
                bool mentioned = said.Length > 0 && System.Array.Exists(t.words, w => said.Contains(w));
                bool carryingPiece = t.place && g != null && g.CarryingPiece;
                t.want = can && (t.dist < Near || now < t.until || mentioned || carryingPiece);
                if (GuideFocus.On) t.want = can && mentioned;            // while she guides: only who she talks about
                if (t.want) _shown.Add(t);
                else if (!can) { t.alpha = 0f; }
            }
            // no badge on top of a station bubble or of a nearer badge
            _shown.Sort((x, y) => x.dist.CompareTo(y.dist));
            var bubbleLayer = Hud.I.Root.Find("Bubbles");
            for (int i = 0; i < _shown.Count; i++)
            {
                var r = ScreenRect(_shown[i].rt);
                bool covered = false;
                for (int j = 0; j < i && !covered; j++) if (_shown[j].want && r.Overlaps(ScreenRect(_shown[j].rt))) covered = true;
                if (!covered && bubbleLayer != null)
                    foreach (RectTransform b in bubbleLayer)
                    {
                        if (!b.gameObject.activeInHierarchy) continue;
                        var br = ScreenRect(b);
                        if (!r.Overlaps(br)) continue;
                        // Maya is right next to them: lift the badge just over the bubble instead of hiding it
                        if (_shown[i].dist < Near)
                        {
                            float scale = _shown[i].rt.lossyScale.y;
                            _shown[i].rt.anchoredPosition += new Vector2(0f, (br.yMax - r.yMin) / Mathf.Max(0.0001f, scale) + 4f);
                            r = ScreenRect(_shown[i].rt);
                            continue;
                        }
                        covered = true; break;
                    }
                if (!covered)   // after a lift, it must still clear the nearer badges
                    for (int j = 0; j < i && !covered; j++) if (_shown[j].want && r.Overlaps(ScreenRect(_shown[j].rt))) covered = true;
                if (covered) _shown[i].want = false;
            }
            foreach (var t in _tags.Values)
            {
                if (t.rt == null) continue;
                t.alpha = Mathf.MoveTowards(t.alpha, t.want ? 1f : 0f, Time.unscaledDeltaTime * FadeSpeed);
                t.group.alpha = t.alpha;
                t.rt.gameObject.SetActive(t.alpha > 0.01f);
            }
            if (gone != null) foreach (var k in gone) { if (_tags[k].rt != null) Destroy(_tags[k].rt.gameObject); _tags.Remove(k); }
        }

        bool _started;

        Rect ScreenRect(RectTransform rt)
        {
            rt.GetWorldCorners(_corners);
            return new Rect(_corners[0].x, _corners[0].y, _corners[2].x - _corners[0].x, _corners[2].y - _corners[0].y);
        }

        Tag Make(Transform who, string name, Color color, string[] words, bool introduce)
        {
            var bg = UIFactory.Panel(_layer, "Tag " + name, color, "pill");
            bg.raycastTarget = false;
            var text = UIFactory.Label(bg.transform, "Name", name, 19, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
            text.raycastTarget = false;
            text.rectTransform.Place(0, 0, 1, 1, 12, 0, 12, 0);
            float w = text.preferredWidth + 30f;
            bg.rectTransform.sizeDelta = new Vector2(Mathf.Max(90f, w), 32f);
            bg.rectTransform.pivot = new Vector2(0.5f, 0f);
            bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            var group = bg.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f; group.blocksRaycasts = false; group.interactable = false;
            bg.gameObject.SetActive(false);
            var body = who.GetComponentInChildren<SpriteRenderer>(true);
            return new Tag { who = who, body = body, rt = bg.rectTransform, text = text, group = group, words = words,
                             until = introduce ? Time.unscaledTime + Intro : 0f };
        }

        static bool Follow(Tag t)
        {
            var cam = Camera.main;
            if (cam == null) return false;
            var sp = cam.WorldToScreenPoint(t.who.position + t.offset);
            if (sp.z <= 0) return false;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)t.rt.parent, sp, null, out var local)) return false;
            t.rt.anchoredPosition = local;
            return true;
        }
    }
}
