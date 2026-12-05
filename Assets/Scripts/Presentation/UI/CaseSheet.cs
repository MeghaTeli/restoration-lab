// Assets/Scripts/Presentation/UI/CaseSheet.cs
// The restoration puzzle screen (bottom sheet). Shows the case file, the slots of one bench,
// the shard tray, the selected shard's clues and the Flag / Storage buttons. All rules go through Game.Act.
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RL.Presentation
{
    public static class CaseSheet
    {
        static RectTransform _root, _slots, _tray, _storage, _benchTabs;
        static Text _title, _facts, _detail, _feedback, _hint;
        static Image _toolView;
        static int _bench;
        static string _selected;
        public static bool IsOpen => _root != null && _root.gameObject.activeSelf;

        public static void Init(RectTransform canvas)
        {
            var dim = UIFactory.Panel(canvas, "CaseSheet", Palette.Dim, null);
            dim.rectTransform.Place(0, 0, 1, 1);
            _root = dim.rectTransform;
            var card = UIFactory.Panel(_root, "Card", Palette.Cream);
            card.rectTransform.Place(0, 0, 1, 0.86f, 0, -40, 0, 0);
            var c = card.transform;

            var tag = UIFactory.Label(c, "Tag", "CASE FILE · RESTORATION", 22, Palette.Muted, UIFactory.Heading);
            tag.rectTransform.Place(0, 0.955f, 1, 0.99f, 40, 0, 200, 0);
            _title = UIFactory.Label(c, "Title", "", 40, Palette.Ink, UIFactory.Serif);
            _title.rectTransform.Place(0, 0.905f, 1, 0.96f, 40, 0, 200, 0);
            var close = UIFactory.MakeButton(c, "Close", "", Palette.Line, Palette.Ink, Close);
            close.GetComponent<RectTransform>().Box(1f, 1f, -30, -24, 96, 96);
            UIFactory.Picture(close.transform, "X", UIFactory.Icon("close"), Palette.Ink).rectTransform.Place(0.25f, 0.25f, 0.75f, 0.75f);
            var hint = UIFactory.MakeButton(c, "Hint", "", Palette.Line, Palette.Ink, ShowHint);
            hint.GetComponent<RectTransform>().Box(1f, 1f, -140, -24, 96, 96);
            UIFactory.Picture(hint.transform, "Bulb", UIFactory.Icon("hint"), Palette.Muted).rectTransform.Place(0.25f, 0.22f, 0.75f, 0.78f);

            _benchTabs = UIFactory.Rect("BenchTabs", c).Place(0, 0.86f, 0.5f, 0.9f, 40, 0, 0, 0);

            var slotBg = UIFactory.Panel(c, "SlotPanel", Palette.Sand);
            slotBg.rectTransform.Place(0, 0.5f, 0.48f, 0.86f, 40, 0, 0, 0);
            _slots = UIFactory.Rect("Slots", slotBg.transform).Place(0, 0, 1, 1, 16, 16, 16, 16);
            var vl = _slots.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 10; vl.childForceExpandHeight = false; vl.childControlHeight = true; vl.childControlWidth = true;

            _facts = UIFactory.Label(c, "Facts", "", 28, Palette.Ink, UIFactory.Serif, TextAnchor.UpperLeft);
            _facts.rectTransform.Place(0.5f, 0.5f, 1, 0.86f, 24, 0, 40, 0);

            _tray = UIFactory.Rect("Tray", c).Place(0, 0.34f, 1, 0.49f, 40, 0, 40, 0);
            var gl = _tray.gameObject.AddComponent<GridLayoutGroup>();
            gl.cellSize = new Vector2(170, 150); gl.spacing = new Vector2(12, 12);

            var detailBg = UIFactory.Panel(c, "Detail", Palette.Sand);
            detailBg.rectTransform.Place(0, 0.15f, 1, 0.33f, 40, 0, 40, 0);
            _detail = UIFactory.Label(detailBg.transform, "Text", "", 28, Palette.Ink, null, TextAnchor.UpperLeft);
            _detail.rectTransform.Place(0, 0, 0.7f, 1, 24, 12, 0, 16);
            _toolView = UIFactory.Picture(detailBg.transform, "ToolMarks", null, Color.white);
            _toolView.rectTransform.Place(0.72f, 0.06f, 0.98f, 0.94f);

            var flag = UIFactory.MakeButton(c, "Flag", "Flag forgery", Palette.Red, Color.white, () => Do(ActionKind.Flag), 34);
            flag.GetComponent<RectTransform>().Place(0, 0.07f, 0.5f, 0.14f, 40, 0, 12, 0);
            var store = UIFactory.MakeButton(c, "Store", "Send to storage", Palette.Line, Palette.Ink, () => Do(ActionKind.Store), 34);
            store.GetComponent<RectTransform>().Place(0.5f, 0.07f, 1, 0.14f, 12, 0, 40, 0);

            _storage = UIFactory.Rect("Storage", c).Place(0, 0.005f, 0.62f, 0.065f, 40, 0, 0, 0);
            var hl = _storage.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 8; hl.childForceExpandWidth = false; hl.childControlWidth = false;
            _feedback = UIFactory.Label(c, "Feedback", "", 26, Palette.Ink, null, TextAnchor.MiddleLeft);
            _feedback.rectTransform.Place(0.62f, 0.0f, 1, 0.07f, 8, 0, 40, 0);
            _hint = _feedback;

            _root.gameObject.SetActive(false);
            Game.I.Changed += () => { if (IsOpen) Redraw(); };
            Game.I.SheetFeedback += (text, good) => { if (IsOpen) { _feedback.text = text; _feedback.color = good ? Palette.Teal : Palette.Red; } };
        }

        public static void Open(int bench)
        {
            var g = Game.I;
            if (g.ActiveCase == null) return;
            _bench = Mathf.Clamp(bench, 0, g.ActiveCase.Benches.Count - 1);
            _selected = null;
            _feedback.text = g.ActiveState.FilledCount == 0 ? "Select a shard, then tap a slot. One shard may be a forgery." : "";
            _root.gameObject.SetActive(true);
            InputReader.Blocked = true;
            AudioManager.Play("panel_open");
            Redraw();
        }

        public static void Close()
        {
            _root.gameObject.SetActive(false);
            InputReader.Blocked = false;
            AudioManager.Play("panel_close");
        }

        static void ShowHint()
        {
            var g = Game.I;
            if (g.ActiveState.HintLevel >= 3) { _feedback.text = g.ActiveCase.Hints[2]; return; }
            _feedback.text = "Hint: " + g.RevealHint();
            _feedback.color = Palette.Muted;
        }

        static void Do(ActionKind kind)
        {
            if (_selected == null) { _feedback.text = Feedback.Text("select_first"); _feedback.color = Palette.Red; return; }
            string before = Game.I.ActiveCase.Id;
            var r = Game.I.Act(_selected, kind);
            if (r.Accepted) _selected = null;
            AfterAction(before);
        }

        static void Place(string slot)
        {
            if (_selected == null) { _feedback.text = Feedback.Text("select_first"); _feedback.color = Palette.Red; return; }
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
            _title.text = c.IsTwin ? c.Name + " · " + b.Name : c.Name;
            _facts.text = $"<b>Material</b>\n{b.Material}\n<b>Era</b>\n{Clues.StyleName(b.Style)}\n<b>Workshop tools</b>\n{string.Join(", ", b.Tools)}\n<b>Mistakes</b> {s.Mistakes}   <b>Hints</b> {s.HintLevel}/3";
            _facts.supportRichText = true;

            UIFactory.Clear(_benchTabs);
            if (c.IsTwin)
                for (int i = 0; i < c.Benches.Count; i++)
                {
                    int k = i;
                    var tab = UIFactory.MakeButton(_benchTabs, "Tab", c.Benches[i].Name, k == _bench ? Palette.Teal : Palette.Line,
                                                   k == _bench ? Color.white : Palette.Ink, () => { _bench = k; Redraw(); }, 24);
                    tab.GetComponent<RectTransform>().Place(k * 0.5f, 0, k * 0.5f + 0.49f, 1);
                }

            UIFactory.Clear(_slots);
            foreach (var slot in b.Slots)
            {
                string filled = s.ShardIn(_bench, slot.Id);
                var color = filled != null ? Palette.Material(b.Material) : (_selected != null ? new Color(0.85f, 0.95f, 0.93f) : Color.white);
                string label = filled != null ? $"Slot {slot.Id} · {slot.Shape} · shard {filled}" : $"Slot {slot.Id} · {slot.Shape} · {slot.Mark}";
                string id = slot.Id;
                var btn = UIFactory.MakeButton(_slots, "Slot" + id, label, color, Palette.Ink, () => Place(id), 26);
                btn.interactable = filled == null;
                var le = btn.gameObject.AddComponent<LayoutElement>(); le.preferredHeight = 76;
            }

            UIFactory.Clear(_tray);
            foreach (var sh in c.Shards.Where(x => !s.IsResolved(x.Id)))
                ShardCard(_tray, sh, sh.Id == _selected);

            UIFactory.Clear(_storage);
            foreach (var id in s.Stored)
            {
                string k = id;
                var bt = UIFactory.MakeButton(_storage, "Stored", "Take back " + id, Palette.Line, Palette.Ink, () => Game.I.RetrieveStored(k), 22);
                bt.GetComponent<RectTransform>().sizeDelta = new Vector2(190, 60);
            }

            if (_selected != null)
            {
                var sh = c.Shard(_selected);
                _detail.text = $"<b>Shard {sh.Id}</b>\nMaterial: {sh.Material}\nEra style: {Clues.StyleName(sh.Style)}\nMarkings: {sh.Mark}\nTool marks: {sh.Tool}\nShape: {sh.Shape}";
                _detail.supportRichText = true;
                _toolView.enabled = g.Has("magnifier");
                _toolView.sprite = Resources.Load<Sprite>("Shards/tool_" + sh.Tool.Replace(' ', '_'));
            }
            else
            {
                _detail.text = c.Teaches.Length > 0 ? "Select a shard to examine its clues." : "";
                _toolView.enabled = false;
            }
        }

        static void ShardCard(Transform parent, ShardDef sh, bool selected)
        {
            var card = UIFactory.MakeButton(parent, "Shard " + sh.Id, "", selected ? Palette.Teal : Palette.Sand, Palette.Ink,
                                            () => { _selected = _selected == sh.Id ? null : sh.Id; AudioManager.Play("ui_tap"); Redraw(); });
            var pic = UIFactory.Picture(card.transform, "Shard", Resources.Load<Sprite>("Shards/shard_" + sh.Shape), Palette.Material(sh.Material));
            pic.rectTransform.Place(0.12f, 0.3f, 0.88f, 0.95f);
            if (sh.Mark != "plain")
                UIFactory.Picture(card.transform, "Mark", Resources.Load<Sprite>("Shards/mark_" + sh.Mark), Color.white).rectTransform.Place(0.12f, 0.3f, 0.88f, 0.95f);
            var t = UIFactory.Label(card.transform, "Id", "Shard " + sh.Id, 24, selected ? Color.white : Palette.Ink, UIFactory.Heading, TextAnchor.MiddleCenter);
            t.rectTransform.Place(0, 0.02f, 1, 0.3f);
        }
    }
}
