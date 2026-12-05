// Assets/Scripts/Presentation/UI/Panels.cs
// Full-screen panels built in code: Title, Offline earnings, Journal, Upgrades, Settings, Credits.
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.UI;

namespace RL.Presentation
{
    public static class Panels
    {
        static RectTransform _canvas, _current;

        public static void Init(RectTransform canvas) => _canvas = canvas;

        static void CloseCurrent()
        {
            if (_current != null) Object.Destroy(_current.gameObject);
            _current = null;
            InputReader.Blocked = CaseSheet.IsOpen;
        }

        /// <summary>Dimmed overlay + cream card with a title, close button and a scrolling content column.</summary>
        static RectTransform Modal(string title, bool closable = true)
        {
            CloseCurrent();
            AudioManager.Play("panel_open");
            var dim = UIFactory.Panel(_canvas, "Panel " + title, Palette.Dim, null);
            dim.rectTransform.Place(0, 0, 1, 1);
            _current = dim.rectTransform;
            InputReader.Blocked = true;
            var card = UIFactory.Panel(dim.transform, "Card", Palette.Cream);
            card.rectTransform.Place(0.06f, 0.12f, 0.94f, 0.88f);
            var t = UIFactory.Label(card.transform, "Title", title, 48, Palette.Ink, UIFactory.Serif);
            t.rectTransform.Place(0, 0.9f, 1, 1, 48, 0, 150, 0);
            if (closable)
            {
                var close = UIFactory.MakeButton(card.transform, "Close", "", Palette.Line, Palette.Ink, () => { AudioManager.Play("panel_close"); CloseCurrent(); });
                close.GetComponent<RectTransform>().Box(1f, 1f, -32, -32, 96, 96);
                UIFactory.Picture(close.transform, "X", UIFactory.Icon("close"), Palette.Ink).rectTransform.Place(0.25f, 0.25f, 0.75f, 0.75f);
            }
            var view = UIFactory.Rect("Scroll", card.transform).Place(0, 0, 1, 0.9f, 48, 40, 48, 0);
            view.gameObject.AddComponent<RectMask2D>();
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            var content = UIFactory.Rect("Content", view);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 18; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = content; scroll.viewport = view;
            return content;
        }

        static Text Para(RectTransform content, string text, int size = 30, Font font = null, Color? color = null)
        {
            var t = UIFactory.Label(content, "Text", text, size, color ?? Palette.Ink, font, TextAnchor.UpperLeft);
            t.supportRichText = true;
            t.gameObject.AddComponent<LayoutElement>();
            return t;
        }

        static Button Row(RectTransform content, string label, Color bg, Color fg, UnityEngine.Events.UnityAction a, float h = 100)
        {
            var b = UIFactory.MakeButton(content, "Row", label, bg, fg, a, 32);
            b.gameObject.AddComponent<LayoutElement>().preferredHeight = h;
            return b;
        }

        // ------------------------------------------------------------------ title
        public static void ShowTitle()
        {
            var c = Modal("Restoration Lab", closable: false);
            Para(c, "Rebuild ancient artifacts, spot the forgeries, run a world-class museum.", 34, UIFactory.Serif);
            Para(c, "<b>How to play</b>\n• Pick up shards at the Dig Intake.\n• Carry them to the bench and open the case.\n• Read the clues: place genuine shards, flag forgeries, store the rest.\n• Carry the finished artifact to the glowing pedestal.\n• Collect ticket money at the entrance and unlock upgrades.", 30);
            Para(c, Application.isMobilePlatform ? "Drag on the left to move. Tap the big button to act." : "Move with WASD or the arrow keys. Act with Space or E.", 28, null, Palette.Muted);
            Row(c, Game.I.Save.cases.Count > 0 ? "Continue" : "Begin", Palette.Teal, Color.white, () => { AudioManager.Play("panel_close"); CloseCurrent(); }, 130);
            Row(c, "Credits", Palette.Line, Palette.Ink, ShowCredits);
        }

        public static void ShowOffline(long coins)
        {
            var c = Modal("Welcome back");
            Para(c, $"Visitors kept coming while you were away.\n\n<b>+{UIFactory.Coins(coins)} coins</b> from tickets (half rate, up to 4 hours).", 34);
            Row(c, "Collect", Palette.Gold, Palette.Ink, () => { AudioManager.Play("register"); CloseCurrent(); }, 120);
        }

        // ------------------------------------------------------------------ journal
        public static void ShowJournal()
        {
            var g = Game.I; var c = Modal("Journal");
            Para(c, "<b>Clues learned</b>", 34, UIFactory.Heading);
            if (g.Save.journal.Count == 0) Para(c, "Nothing yet. Each clue is explained here the first time it decides a shard.", 28, null, Palette.Muted);
            foreach (var key in g.Save.journal)
                if (System.Enum.TryParse<Clue>(key, out var clue)) Para(c, Feedback.JournalEntry(clue), 28);
            Para(c, "<b>Cases</b>", 34, UIFactory.Heading);
            foreach (var id in g.Catalog)
            {
                var def = g.Cases[id];
                string state = g.Save.cases.TryGetValue(id, out var rec) && rec.done ? new string('*', rec.quality) + new string('-', 3 - rec.quality)
                             : g.ActiveCase != null && g.ActiveCase.Id == id ? "in progress" : "locked";
                Para(c, $"{id}  {def.Name}  <color=#8A6A4A>{def.Tier} · {state}</color>", 28);
            }
            Para(c, $"<b>Record</b>\nForgeries caught: {g.Save.forgeriesCaught}   Research notes: {g.Save.researchNotes}   Perfect cases: {g.Save.perfectCases}", 28);
        }

        // ------------------------------------------------------------------ upgrades
        public static void ShowUpgrades()
        {
            var g = Game.I; var c = Modal("Staff & Upgrades");
            Para(c, $"Coins: <b>{UIFactory.Coins(g.Save.coins)}</b>", 32);
            foreach (var u in Balance.Unlocks)
            {
                bool owned = g.Save.Has(u.Id);
                string label = owned ? $"{u.Name} · owned" : $"{u.Name} · {UIFactory.Coins(u.Cost)}";
                var b = Row(c, label, owned ? Palette.Line : g.CanBuy(u) ? Palette.Gold : Palette.Sand, Palette.Ink,
                            () => { if (g.Buy(u.Id)) ShowUpgrades(); });
                b.interactable = !owned;
                Para(c, u.Effect, 26, null, Palette.Muted);
            }
        }

        // ------------------------------------------------------------------ settings
        public static void ShowSettings()
        {
            var g = Game.I; var c = Modal("Settings");
            Slider(c, "Music", g.Save.settings.music, v => { g.Save.settings.music = v; AudioManager.ApplyVolumes(); });
            Slider(c, "Effects", g.Save.settings.sfx, v => { g.Save.settings.sfx = v; AudioManager.ApplyVolumes(); });
            Toggle(c, "Vibration", g.Save.settings.vibration, v => g.Save.settings.vibration = v);
            Toggle(c, "Reviewer mode (unlock everything, lots of coins)", g.Save.settings.reviewerUnlock, v => g.SetReviewerUnlock(v));
            Row(c, "How to play", Palette.Line, Palette.Ink, ShowTitle);
            Row(c, "Credits", Palette.Line, Palette.Ink, ShowCredits);
            Row(c, "Reset progress", Palette.Red, Color.white, ConfirmReset);
        }

        static void ConfirmReset()
        {
            var c = Modal("Reset progress?");
            Para(c, "This deletes your museum, coins and cases. It cannot be undone.", 32);
            Row(c, "Yes, start again", Palette.Red, Color.white, () => { Game.I.ResetSave(); CloseCurrent(); ShowTitle(); });
            Row(c, "Keep my museum", Palette.Line, Palette.Ink, CloseCurrent);
        }

        static void Slider(RectTransform c, string label, float value, System.Action<float> set)
        {
            Para(c, label, 30, UIFactory.Heading);
            var rt = UIFactory.Rect("Slider", c);
            rt.gameObject.AddComponent<LayoutElement>().preferredHeight = 70;
            var bg = UIFactory.Panel(rt, "Bg", Palette.Line, "pill"); bg.rectTransform.Place(0, 0.35f, 1, 0.65f);
            var fillArea = UIFactory.Rect("Fill Area", rt).Place(0, 0.35f, 1, 0.65f);
            var fill = UIFactory.Panel(fillArea, "Fill", Palette.Teal, "pill");
            var handleArea = UIFactory.Rect("Handle Area", rt).Place(0, 0, 1, 1, 30, 0, 30, 0);
            var handle = UIFactory.Panel(handleArea, "Handle", Palette.Ink, "pill");
            handle.rectTransform.sizeDelta = new Vector2(60, 0);
            var s = rt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.minValue = 0; s.maxValue = 1; s.value = value;
            s.onValueChanged.AddListener(v => set(v));
        }

        static void Toggle(RectTransform c, string label, bool value, System.Action<bool> set)
        {
            bool state = value;
            Button b = null;
            b = Row(c, (state ? "On  · " : "Off · ") + label, state ? Palette.Teal : Palette.Line, state ? Color.white : Palette.Ink, () =>
            {
                state = !state; set(state);
                b.SetText((state ? "On  · " : "Off · ") + label);
                b.GetComponent<Image>().color = state ? Palette.Teal : Palette.Line;
                b.GetComponentInChildren<Text>().color = state ? Color.white : Palette.Ink;
            }, 90);
        }

        // ------------------------------------------------------------------ credits
        public static void ShowCredits()
        {
            var c = Modal("Credits");
            var text = Resources.Load<TextAsset>("credits");
            Para(c, text != null ? text.text : "Restoration Lab", 28);
        }
    }
}
