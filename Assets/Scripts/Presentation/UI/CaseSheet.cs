// Assets/Scripts/Presentation/UI/CaseSheet.cs
// The restoration puzzle screen, laid out like the Game UI design (page 2): case file on the left, the artifact's
// slots in the middle, shards on the bench and the selected shard's clues on the right. All rules go through Game.Act.
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RL.Presentation
{
    public static class CaseSheet
    {
        static RectTransform _root, _facts, _slots, _chips, _tray, _clues, _benchTabs;
        static Text _tier, _title, _slotHeader, _mistakes, _detailTitle, _feedback;
        static Image _detailFrame, _toolView;
        static Button _place, _store, _flag;
        static GridLayoutGroup _grid;
        static int _bench;
        static string _selected;
        public static bool IsOpen => _root != null && _root.gameObject.activeSelf;

        /// <summary>Builds the sheet and connects it to the game (called by Hud at Play).</summary>
        public static void Init(RectTransform canvas)
        {
            Build(canvas);
            Game.I.Changed += () => { if (IsOpen) Redraw(); };
            Game.I.SheetFeedback += (text, good) => { if (IsOpen) SetFeedback(text, good ? Palette.Teal : Palette.Red); };
        }

        static void SetFeedback(string text, Color color) { _feedback.text = text; _feedback.color = color; }

        /// <summary>Builds the empty sheet (hidden) under the canvas. Needs no game state, so the editor
        /// can save it into the scene as a preview.</summary>
        public static void Build(RectTransform canvas)
        {
            var bg = UIFactory.Panel(canvas, "CaseSheet", Palette.Night, null);
            bg.rectTransform.Place(0, 0, 1, 1);
            _root = bg.rectTransform;
            var c = _root;

            // Header: tier tag, title, Hint, close
            var tag = UIFactory.Panel(c, "Tier", Palette.Purple, "pill");
            tag.rectTransform.Box(0f, 1f, 40, -36, 250, 54);
            _tier = UIFactory.Label(tag.transform, "Text", "MASTERY · M2", 21, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
            _tier.rectTransform.Place(0, 0, 1, 1);
            _title = UIFactory.Label(c, "Title", "Case title", 46, Color.white, UIFactory.Heading);
            _title.rectTransform.Box(0f, 1f, 310, -26, 1150, 74);
            _title.horizontalOverflow = HorizontalWrapMode.Overflow;

            var hint = UIFactory.MakeButton(c, "Hint", "Hint", Palette.Night, Color.white, ShowHint, 28);
            hint.GetComponent<Image>().sprite = UIFactory.UISprite("outline");
            hint.GetComponent<Image>().color = new Color(1, 1, 1, 0.35f);
            hint.GetComponent<RectTransform>().Box(1f, 1f, -140, -26, 190, 76);
            hint.GetComponentInChildren<Text>().rectTransform.Place(0, 0, 1, 1, 56, 4, 12, 4);
            UIFactory.Picture(hint.transform, "Bulb", UIFactory.Icon("hint"), Palette.Gold).rectTransform.Box(0f, 0.5f, 26, 0, 34, 34);
            var close = UIFactory.MakeButton(c, "Close", "", Palette.Night, Color.white, Close);
            close.GetComponent<Image>().sprite = UIFactory.UISprite("outline");
            close.GetComponent<Image>().color = new Color(1, 1, 1, 0.35f);
            close.GetComponent<RectTransform>().Box(1f, 1f, -40, -26, 76, 76);
            UIFactory.Picture(close.transform, "X", UIFactory.Icon("close"), Color.white).rectTransform.Place(0.28f, 0.28f, 0.72f, 0.72f);

            // Left: case file
            var file = UIFactory.Panel(c, "CaseFile", Palette.Cream);
            file.rectTransform.Place(0.016f, 0.03f, 0.228f, 0.885f);
            UIFactory.Label(file.transform, "Tag", "CASE FILE", 22, Palette.Muted, UIFactory.Heading).rectTransform.Place(0, 1, 1, 1, 26, -62, 20, 24);
            _facts = UIFactory.Rect("Facts", file.transform).Place(0, 0, 1, 1, 22, 90, 22, 72);
            var fv = _facts.gameObject.AddComponent<VerticalLayoutGroup>();
            fv.spacing = 14; fv.childControlHeight = true; fv.childControlWidth = true; fv.childForceExpandHeight = false;
            UIFactory.Label(file.transform, "MistakesTag", "Mistakes", 24, Palette.Muted, UIFactory.Heading).rectTransform.Place(0, 0, 1, 0, 26, 24, 20, -64);
            _mistakes = UIFactory.Label(file.transform, "Mistakes", "0 / 3", 26, Palette.Ink, UIFactory.Heading, TextAnchor.MiddleRight);
            _mistakes.rectTransform.Place(0, 0, 1, 0, 26, 24, 26, -64);

            // Middle: the artifact's slots
            var mid = UIFactory.Panel(c, "Artifact", Palette.Panel);
            mid.rectTransform.Place(0.24f, 0.03f, 0.605f, 0.885f);
            _slotHeader = UIFactory.Label(mid.transform, "Header", "ARTIFACT · 3 OF 5 SLOTS", 22, Palette.Hex("D8C6AE"), UIFactory.Heading, TextAnchor.MiddleCenter);
            _slotHeader.rectTransform.Place(0, 1, 1, 1, 20, -66, 20, 22);
            _benchTabs = UIFactory.Rect("BenchTabs", mid.transform).Place(0.1f, 1, 0.9f, 1, 0, -128, 0, 74);
            _slots = UIFactory.Rect("Slots", mid.transform).Place(0, 0, 1, 1, 30, 96, 30, 140);
            var sv = _slots.gameObject.AddComponent<VerticalLayoutGroup>();
            sv.spacing = 12; sv.childAlignment = TextAnchor.MiddleCenter; sv.childControlHeight = true; sv.childControlWidth = false;
            sv.childForceExpandHeight = false; sv.childForceExpandWidth = false;
            _chips = UIFactory.Rect("Chips", mid.transform).Place(0, 0, 1, 0, 20, 24, 20, -76);
            var ch = _chips.gameObject.AddComponent<HorizontalLayoutGroup>();
            ch.spacing = 12; ch.childAlignment = TextAnchor.MiddleCenter; ch.childControlWidth = false; ch.childControlHeight = false;
            ch.childForceExpandWidth = false;

            // Right top: shards on the bench
            var tray = UIFactory.Panel(c, "Shards", Palette.Cream);
            tray.rectTransform.Place(0.62f, 0.5f, 0.984f, 0.885f);
            UIFactory.Label(tray.transform, "Tag", "SHARDS ON THE BENCH", 22, Palette.Muted, UIFactory.Heading).rectTransform.Place(0, 1, 1, 1, 26, -60, 20, 22);
            _tray = UIFactory.Rect("Tray", tray.transform).Place(0, 0, 1, 1, 22, 20, 22, 70);
            _grid = _tray.gameObject.AddComponent<GridLayoutGroup>();
            _grid.cellSize = new Vector2(152, 118); _grid.spacing = new Vector2(12, 12);

            // Right bottom: the selected shard, its clues and the three actions
            _detailFrame = UIFactory.Panel(c, "Detail", Palette.Cream);
            _detailFrame.rectTransform.Place(0.62f, 0.03f, 0.984f, 0.48f);
            var ring = UIFactory.Panel(_detailFrame.transform, "Ring", Palette.Gold, "outline");
            ring.rectTransform.Place(0, 0, 1, 1); ring.raycastTarget = false;
            UIFactory.Picture(_detailFrame.transform, "Loupe", UIFactory.Icon("magnifier"), Palette.Ink).rectTransform.Box(0f, 1f, 26, -26, 34, 34);
            _detailTitle = UIFactory.Label(_detailFrame.transform, "Title", "Select a shard", 28, Palette.Ink, UIFactory.Heading);
            _detailTitle.rectTransform.Place(0, 1, 1, 1, 72, -70, 20, 18);
            _clues = UIFactory.Rect("Clues", _detailFrame.transform).Place(0, 1, 1, 1, 22, -184, 22, 80);
            var cl = _clues.gameObject.AddComponent<HorizontalLayoutGroup>();
            cl.spacing = 12; cl.childControlWidth = true; cl.childControlHeight = true; cl.childForceExpandWidth = true;
            _toolView = UIFactory.Picture(_detailFrame.transform, "ToolMarks", null, Color.white);
            _toolView.rectTransform.Place(1, 0, 1, 1, -150, 130, 22, 196);
            _toolView.enabled = false;
            _feedback = UIFactory.Label(_detailFrame.transform, "Feedback", "", 22, Palette.Ink, null, TextAnchor.UpperLeft);
            _feedback.rectTransform.Place(0, 0, 1, 1, 26, 128, 26, 196);
            _feedback.supportRichText = true;

            _place = ActionButton("Place", Palette.Teal, PlaceSelected, 0f);
            _store = ActionButton("Storage", Palette.Brown, () => Do(ActionKind.Store), 1f / 3f);
            _flag = ActionButton("Flag forgery", Palette.Red, () => Do(ActionKind.Flag), 2f / 3f);

            _root.gameObject.SetActive(false);
        }

        static Button ActionButton(string label, Color color, UnityEngine.Events.UnityAction a, float x0)
        {
            var b = UIFactory.MakeButton(_detailFrame.transform, label, label, color, Color.white, a, 28);
            b.GetComponent<RectTransform>().Place(x0, 0, x0 + 1f / 3f, 0, x0 == 0 ? 22 : 7, 22, x0 > 0.6f ? 22 : 7, -110);
            return b;
        }

        public static void Open(int bench)
        {
            var g = Game.I;
            if (g.ActiveCase == null) return;
            _bench = Mathf.Clamp(bench, 0, g.ActiveCase.Benches.Count - 1);
            _selected = null;
            SetFeedback(g.ActiveState.FilledCount == 0 ? "Select a shard, read its clues, then Place, Storage or Flag forgery. You can also tap a slot." : "", Palette.Muted);
            _root.gameObject.SetActive(true);
            InputReader.Blocked = true;
            AudioManager.Play("panel_open");
            Redraw();
        }

        public static void Close()
        {
            if (_root == null || !_root.gameObject.activeSelf) return;
            _root.gameObject.SetActive(false);
            InputReader.Blocked = Panels.IsOpen;
            AudioManager.Play("panel_close");
        }

        static void ShowHint()
        {
            var g = Game.I;
            if (g.ActiveState.HintLevel >= 3) { SetFeedback(g.ActiveCase.Hints[2], Palette.Muted); return; }
            SetFeedback("Hint: " + g.RevealHint(), Palette.Muted);
        }

        static void Do(ActionKind kind)
        {
            if (_selected == null) { SetFeedback(Feedback.Text("select_first"), Palette.Red); return; }
            string before = Game.I.ActiveCase.Id;
            var r = Game.I.Act(_selected, kind);
            if (r.Accepted) _selected = null;
            AfterAction(before);
        }

        /// <summary>Place button: the first empty slot on this bench with the shard's shape.</summary>
        static void PlaceSelected()
        {
            if (_selected == null) { SetFeedback(Feedback.Text("select_first"), Palette.Red); return; }
            var g = Game.I; var b = g.ActiveCase.Benches[_bench]; var sh = g.ActiveCase.Shard(_selected);
            var slot = b.Slots.FirstOrDefault(s => s.Shape == sh.Shape && !g.ActiveState.IsFilled(_bench, s.Id))
                    ?? b.Slots.FirstOrDefault(s => !g.ActiveState.IsFilled(_bench, s.Id));
            if (slot == null) { SetFeedback("Every slot on this bench is filled.", Palette.Red); return; }
            Place(slot.Id);
        }

        static void Place(string slot)
        {
            if (_selected == null) { SetFeedback(Feedback.Text("select_first"), Palette.Red); return; }
            string before = Game.I.ActiveCase.Id;
            var r = Game.I.Act(_selected, ActionKind.Place, _bench, slot);
            if (r.Accepted) _selected = null;
            AfterAction(before);
        }

        static void AfterAction(string caseBefore)
        {
            // When the last slot is filled, Game finishes the case and moves on to the next one: close the sheet.
            if (Game.I.ActiveCase == null || Game.I.ActiveCase.Id != caseBefore) { Close(); return; }
            Redraw();
        }

        // ------------------------------------------------------------------ drawing
        static void Redraw()
        {
            var g = Game.I; var c = g.ActiveCase; var s = g.ActiveState;
            if (c == null) { Close(); return; }
            var b = c.Benches[_bench];
            _tier.text = (c.Tier ?? "Case").ToUpperInvariant() + " · " + c.Id;
            _title.text = c.IsTwin ? c.Name + " · " + b.Name : c.Name;
            _mistakes.text = $"{s.Mistakes} / 3";
            _mistakes.color = s.Mistakes > 0 ? Palette.Red : Palette.Ink;

            DrawFacts(b);
            DrawTabs(c);
            DrawSlots(b, s);
            DrawChips(s);
            DrawTray(c, s);
            DrawDetail(g, c, b);
        }

        static void DrawFacts(BenchDef b)
        {
            UIFactory.Clear(_facts);
            FactCard("Material", Cap(b.Material));
            FactCard("Era · cartouche style", Clues.StyleName(b.Style));
            FactCard("Allowed tool marks", Cap(string.Join(", ", b.Tools)));
            var warn = UIFactory.Panel(_facts, "Warning", Palette.Pink);
            warn.gameObject.AddComponent<LayoutElement>().preferredHeight = 104;
            UIFactory.Picture(warn.transform, "Icon", UIFactory.Icon("info"), Palette.Red).rectTransform.Box(0f, 1f, 18, -20, 30, 30);
            var t = UIFactory.Label(warn.transform, "Text", Cap(string.Join(" or ", Clues.ModernTools)) + " marks always mean a forgery.", 21, Palette.Hex("A3283A"), UIFactory.Heading, TextAnchor.UpperLeft);
            t.rectTransform.Place(0, 0, 1, 1, 58, 12, 14, 16);
        }

        static void FactCard(string label, string value)
        {
            var card = UIFactory.Panel(_facts, label, Color.white);
            card.gameObject.AddComponent<LayoutElement>().preferredHeight = 96;
            UIFactory.Label(card.transform, "Label", label, 21, Palette.Muted, UIFactory.Heading).rectTransform.Place(0, 0.52f, 1, 1, 18, 0, 12, 10);
            var v = UIFactory.Label(card.transform, "Value", value, 27, Palette.Ink, UIFactory.Heading);
            v.rectTransform.Place(0, 0, 1, 0.56f, 18, 10, 12, 0);
        }

        static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1);

        static void DrawTabs(CaseDef c)
        {
            UIFactory.Clear(_benchTabs);
            if (!c.IsTwin) return;
            for (int i = 0; i < c.Benches.Count; i++)
            {
                int k = i;
                var tab = UIFactory.MakeButton(_benchTabs, "Tab", c.Benches[i].Name, k == _bench ? Palette.Teal : Palette.Brown,
                                               Color.white, () => { _bench = k; _selected = null; Redraw(); }, 22);
                tab.GetComponent<RectTransform>().Place(k * 0.5f, 0, k * 0.5f + 0.49f, 1);
            }
        }

        /// <summary>Relative width of each slot, so the stack reads as the object's silhouette.</summary>
        static float SlotWidth(string shape)
        {
            switch (shape)
            {
                case "lid": case "neck": case "crown": return 0.42f;
                case "rim": case "foot": case "legs": case "arm": return 0.52f;
                case "base": case "plinth": case "face": case "well": case "arch": case "handle": return 0.6f;
                case "shoulder": case "collar": case "back": case "cartouche": return 0.72f;
                default: return 0.8f;   // wall, belly, body, chest, panel, edge, frame
            }
        }

        static void DrawSlots(BenchDef b, CaseState s)
        {
            UIFactory.Clear(_slots);
            int filledHere = b.Slots.Count(sl => s.IsFilled(_bench, sl.Id));
            _slotHeader.text = $"ARTIFACT · {filledHere} OF {b.Slots.Count} SLOTS";
            float panelW = _slots.rect.width > 10 ? _slots.rect.width : 640f;
            float h = Mathf.Min(118f, (_slots.rect.height > 10 ? _slots.rect.height : 700f) / b.Slots.Count - 12f);
            var sel = _selected != null ? Game.I.ActiveCase.Shard(_selected) : null;
            foreach (var slot in b.Slots)
            {
                string filled = s.ShardIn(_bench, slot.Id);
                bool target = filled == null && sel != null && sel.Shape == slot.Shape;
                var fill = filled != null ? Palette.Material(b.Material) : target ? Palette.Hex("4A3A22") : new Color(1, 1, 1, 0.04f);
                string id = slot.Id;
                var btn = UIFactory.MakeButton(_slots, "Slot " + id, "", fill, Palette.Ink, () => Place(id), 26);
                btn.interactable = filled == null;
                var cols = btn.colors; cols.disabledColor = Color.white; btn.colors = cols;
                btn.GetComponent<RectTransform>().sizeDelta = new Vector2(panelW * SlotWidth(slot.Shape), h);
                var le = btn.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = h;
                var ring = UIFactory.Panel(btn.transform, "Ring", filled != null ? Palette.Teal : target ? Palette.Gold : Palette.Hex("8C7461"), "outline");
                ring.rectTransform.Place(0, 0, 1, 1); ring.raycastTarget = false;
                string text = $"{slot.Shape} · {slot.Mark}" + (filled != null ? $"  <size=18>(shard {filled})</size>" : "");
                var t = UIFactory.Label(btn.transform, "Text", text, 26, filled != null ? Palette.Ink : target ? Palette.Gold : Palette.Hex("D8C6AE"), UIFactory.Heading, TextAnchor.MiddleCenter);
                t.rectTransform.Place(0, 0, 1, 1, 8, 0, 8, 0);
                t.supportRichText = true;
            }
        }

        static void DrawChips(CaseState s)
        {
            UIFactory.Clear(_chips);
            Chip($"{s.FilledCount} placed", Palette.Teal);
            Chip($"{s.Stored.Count()} in storage", Palette.Brown);
            Chip($"{s.Flagged.Count()} flagged", s.Flagged.Any() ? Palette.Red : Palette.Brown);
        }

        static void Chip(string text, Color color)
        {
            var bg = UIFactory.Panel(_chips, "Chip", color, "pill");
            bg.rectTransform.sizeDelta = new Vector2(16 * text.Length + 40, 52);
            UIFactory.Label(bg.transform, "Text", text, 22, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter).rectTransform.Place(0, 0, 1, 1);
        }

        static void DrawTray(CaseDef c, CaseState s)
        {
            UIFactory.Clear(_tray);
            // Open shards first, then stored, placed and flagged ones (greyed); all fit without scrolling.
            var order = c.Shards.OrderBy(x => s.IsResolved(x.Id) ? (s.IsStored(x.Id) ? 1 : 2) : 0).ToList();
            float w = _tray.rect.width > 10 ? _tray.rect.width : 660f, hgt = _tray.rect.height > 10 ? _tray.rect.height : 340f;
            int cols = order.Count > 12 ? 5 : 4, rows = Mathf.Max(1, Mathf.CeilToInt(order.Count / (float)cols));
            _grid.cellSize = new Vector2((w - (cols - 1) * 12f) / cols, Mathf.Min(118f, (hgt - (rows - 1) * 12f) / rows));
            foreach (var sh in order) ShardCard(sh, s);
        }

        static void ShardCard(ShardDef sh, CaseState s)
        {
            bool placed = s.IsPlaced(sh.Id), flagged = s.IsFlagged(sh.Id), stored = s.IsStored(sh.Id);
            bool open = !placed && !flagged && !stored, selected = sh.Id == _selected;
            var bg = selected ? Palette.Hex("FCEFC7") : open ? Color.white : Palette.Sand;
            var card = UIFactory.MakeButton(_tray, "Shard " + sh.Id, "", bg, Palette.Ink, () =>
            {
                if (stored) { Game.I.RetrieveStored(sh.Id); SetFeedback($"Shard {sh.Id} is back on the bench.", Palette.Muted); return; }
                if (!open) return;
                _selected = _selected == sh.Id ? null : sh.Id;
                Redraw();
            });
            if (selected) { var ring = UIFactory.Panel(card.transform, "Ring", Palette.Gold, "outline"); ring.rectTransform.Place(0, 0, 1, 1); ring.raycastTarget = false; }
            float alpha = open ? 1f : 0.55f;
            var mat = Palette.Material(sh.Material);
            var pic = UIFactory.Picture(card.transform, "Shard", Resources.Load<Sprite>("Shards/shard_" + sh.Shape), new Color(mat.r, mat.g, mat.b, alpha));
            pic.rectTransform.Place(0.2f, 0.5f, 0.8f, 0.97f);
            // the shard's marking, drawn over it (Resources/Shards/mark_<mark>, made by Tools/art/make_shards.py)
            var mark = Resources.Load<Sprite>("Shards/mark_" + sh.Mark);
            if (mark != null && sh.Mark != "plain")
                UIFactory.Picture(card.transform, "Mark", mark, new Color(1, 1, 1, alpha)).rectTransform.Place(0.2f, 0.5f, 0.8f, 0.97f);
            var name = UIFactory.Label(card.transform, "Name", $"{sh.Id} · {sh.Shape}", 22, new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, open ? 1f : 0.6f), UIFactory.Heading, TextAnchor.MiddleCenter);
            name.rectTransform.Place(0, 0.27f, 1, 0.5f, 4, 0, 4, 0);
            string sub = placed ? "placed" : flagged ? "flagged" : stored ? "in storage · tap" : sh.Mark;
            UIFactory.Label(card.transform, "Sub", sub, 18, flagged ? Palette.Red : Palette.Muted, UIFactory.Heading, TextAnchor.MiddleCenter).rectTransform.Place(0, 0.04f, 1, 0.3f);
        }

        static void DrawDetail(Game g, CaseDef c, BenchDef b)
        {
            UIFactory.Clear(_clues);
            bool any = _selected != null;
            _detailFrame.transform.Find("Ring").gameObject.SetActive(any);
            _place.interactable = _store.interactable = _flag.interactable = any;
            if (!any)
            {
                _detailTitle.text = "Select a shard to examine it";
                _toolView.enabled = false;
                return;
            }
            var sh = c.Shard(_selected);
            _detailTitle.text = $"Shard {sh.Id} · {sh.Shape}, {sh.Mark}";
            bool matOk = sh.Material == b.Material, styleOk = sh.Style == b.Style;
            bool modern = Clues.IsModern(sh.Tool), toolOk = b.Tools.Contains(sh.Tool);
            ClueTile("Material", Cap(sh.Material) + (matOk ? " ✓" : " ✗"), matOk ? 0 : 1);
            ClueTile("Style", Clues.StyleLetter(sh.Style) + (styleOk ? " ✓" : " ✗"), styleOk ? 0 : 1);
            ClueTile("Tool marks", Cap(sh.Tool) + (toolOk ? " ✓" : ""), toolOk ? 0 : modern ? 2 : 1);
            _toolView.enabled = g.Has("magnifier");
            _toolView.sprite = Resources.Load<Sprite>("Shards/tool_" + sh.Tool.Replace(' ', '_'));
        }

        /// <summary>state 0 = matches the case (white, teal tick), 1 = does not match (sand), 2 = forgery sign (pink).</summary>
        static void ClueTile(string label, string value, int state)
        {
            var tile = UIFactory.Panel(_clues, label, state == 2 ? Palette.Pink : state == 1 ? Palette.Sand : Color.white);
            UIFactory.Label(tile.transform, "Label", label, 19, state == 2 ? Palette.Red : Palette.Muted, UIFactory.Heading).rectTransform.Place(0, 0.5f, 1, 1, 16, 0, 10, 8);
            UIFactory.Label(tile.transform, "Value", value, 23, state == 2 ? Palette.Red : state == 0 ? Palette.Teal : Palette.Ink, UIFactory.Heading).rectTransform.Place(0, 0, 1, 0.55f, 16, 8, 10, 0);
        }
    }
}
