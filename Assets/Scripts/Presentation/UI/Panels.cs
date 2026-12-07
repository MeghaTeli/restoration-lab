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
            if (Game.I != null) Game.I.Persist();      // settings sliders survive a crash or a forced close (QA AU-03)
        }

        public static bool IsOpen => _current != null;

        /// <summary>Autopilot acknowledges whatever panel is open (title, case restored, welcome back).</summary>
        public static void CloseForAutopilot() { AudioManager.Play("panel_close"); AudioManager.HallMusic(); CloseCurrent(); }

        static void CloseButton(Transform card)
        {
            var close = UIFactory.MakeButton(card, "Close", "", Palette.Sand, Palette.Ink, () => { AudioManager.Play("panel_close"); CloseCurrent(); });
            close.GetComponent<RectTransform>().Box(1f, 1f, -28, -28, 76, 76);
            UIFactory.Picture(close.transform, "X", UIFactory.Icon("close"), Palette.Ink).rectTransform.Place(0.28f, 0.28f, 0.72f, 0.72f);
        }

        /// <summary>Dimmed overlay + a cream card (x from minX to maxX of the screen). Returns the card.</summary>
        static RectTransform Card(string name, float minX, float minY, float maxX, float maxY)
        {
            CloseCurrent();
            AudioManager.Play("panel_open");
            var dim = UIFactory.Panel(_canvas, "Panel " + name, Palette.Dim, null);
            dim.rectTransform.Place(0, 0, 1, 1);
            _current = dim.rectTransform;
            InputReader.Blocked = true;
            var card = UIFactory.Panel(dim.transform, "Card", Palette.Cream);
            return card.rectTransform.Place(minX, minY, maxX, maxY);
        }

        /// <summary>Dimmed overlay + cream card with a title, close button and a scrolling content column.</summary>
        static RectTransform Modal(string title, bool closable = true)
        {
            var card = Card(title, 0.25f, 0.07f, 0.75f, 0.93f);   // landscape: a centred column, not full width
            var t = UIFactory.Label(card, "Title", title, 46, Palette.Ink, UIFactory.Heading);
            t.rectTransform.Place(0, 1, 1, 1, 44, -122, 130, 28);
            if (closable) CloseButton(card);
            var view = UIFactory.Rect("Scroll", card).Place(0, 0, 1, 1, 44, 36, 44, 140);
            view.gameObject.AddComponent<RectMask2D>();
            var scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            var content = UIFactory.Rect("Content", view);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(0.5f, 1);
            content.sizeDelta = Vector2.zero;
            var vl = content.gameObject.AddComponent<VerticalLayoutGroup>();
            vl.spacing = 16; vl.childControlHeight = true; vl.childControlWidth = true; vl.childForceExpandHeight = false;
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

        static Button Row(RectTransform content, string label, Color bg, Color fg, UnityEngine.Events.UnityAction a, float h = 88)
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
            Para(c, Application.isMobilePlatform ? "Drag on the left to move. Tap the big button to act." : "Move with WASD or the arrow keys. Act with Space or E. Scroll the mouse wheel to zoom.\nF5: autopilot, watch the game play itself. F6: play faster. F7: next time of day.", 28, null, Palette.Muted);
            Row(c, Game.I.Save.cases.Count > 0 ? "Continue" : "Begin", Palette.Teal, Color.white, () => { AudioManager.Play("panel_close"); AudioManager.HallMusic(); CloseCurrent(); }, 130);
            Row(c, "Credits", Palette.Sand, Palette.Ink, ShowCredits);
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
                Para(c, $"{id}  {def.Name}  <color=#8A6A4A>{(def.Hall >= 2 ? "Rome" : "Egypt")} · {def.Tier} · {state}</color>", 28);
            }
            Para(c, $"<b>Record</b>\nForgeries caught: {g.Save.forgeriesCaught}   Research notes: {g.Save.researchNotes}   Perfect cases: {g.Save.perfectCases}", 28);
        }

        // ------------------------------------------------------------------ upgrades
        static readonly string[] LabTab = { "satchel8", "satchel10", "magnifier", "bench2" };
        static readonly string[] StaffTab = { "digger", "courier" };

        public static void ShowUpgrades() => ShowUpgrades(0);

        /// <summary>Upgrades panel (Game UI page 4): tab 0 = robot and lab, tab 1 = staff. Cards in three columns.</summary>
        public static void ShowUpgrades(int tab)
        {
            var g = Game.I;
            var card = Card("Upgrades", 0.1f, 0.1f, 0.9f, 0.9f);
            UIFactory.Label(card, "Title", "Upgrades", 46, Palette.Ink, UIFactory.Heading).rectTransform.Place(0, 1, 0.5f, 1, 44, -122, 0, 28);
            CloseButton(card);
            var coins = UIFactory.Panel(card, "Coins", Palette.Sand, "pill");
            coins.rectTransform.Box(1f, 1f, -124, -34, 270, 64);
            UIFactory.Picture(coins.transform, "Coin", UIFactory.Icon("coin"), Palette.Gold).rectTransform.Box(0f, 0.5f, 18, 0, 40, 40);
            UIFactory.Label(coins.transform, "Text", UIFactory.Coins(g.Save.coins), 30, Palette.Ink, UIFactory.Heading).rectTransform.Place(0, 0, 1, 1, 70, 0, 16, 0);

            string[] names = { "Robot & lab", "Staff" };
            for (int i = 0; i < 2; i++)
            {
                int k = i;
                var t = UIFactory.MakeButton(card, "Tab " + names[i], names[i], k == tab ? Palette.Ink : Palette.Sand,
                                             k == tab ? Color.white : Palette.Ink, () => ShowUpgrades(k), 26);
                t.GetComponent<Image>().sprite = UIFactory.UISprite("pill");
                t.GetComponent<RectTransform>().Box(0f, 1f, 44 + i * 236, -140, 220, 62);
            }

            var grid = UIFactory.Rect("Grid", card).Place(0, 0, 1, 1, 44, 44, 44, 232);
            var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
            float w = (_canvas.rect.width > 10 ? _canvas.rect.width : 1920f) * 0.8f - 88f;
            gl.cellSize = new Vector2((w - 2 * 24f) / 3f, 330); gl.spacing = new Vector2(24, 24);
            foreach (var id in tab == 0 ? LabTab : StaffTab) UpgradeCard(grid, Balance.Unlock(id), tab);
        }

        static (string icon, Color color, string before, string after) UpgradeLook(string id)
        {
            switch (id)
            {
                case "satchel8":  return ("bag", Palette.Teal, Balance.BaseSatchel.ToString(), "8");
                case "satchel10": return ("bag", Palette.Teal, "8", "10");
                case "magnifier": return ("magnifier", Palette.Purple, "Table", "On shard");
                case "bench2":    return ("bench", Palette.Gold, "1", "2");
                case "digger":    return ("shovel", Palette.Brown, "0", "1");
                default:          return ("box", Palette.Red, "0", "1");     // courier
            }
        }

        static void UpgradeCard(RectTransform grid, UnlockDef u, int tab)
        {
            var g = Game.I;
            bool owned = g.Save.Has(u.Id), afford = g.CanBuy(u);
            bool blocked = !owned && u.Requires != null && !g.Save.Has(u.Requires);
            var look = UpgradeLook(u.Id);
            var card = UIFactory.Panel(grid, u.Id, Color.white);
            var sq = UIFactory.Panel(card.transform, "Icon", look.color);
            sq.rectTransform.Box(0f, 1f, 24, -24, 84, 84);
            UIFactory.Picture(sq.transform, "Glyph", UIFactory.Icon(look.icon), Color.white).rectTransform.Place(0.2f, 0.2f, 0.8f, 0.8f);
            UIFactory.Label(card.transform, "Name", u.Name, 30, Palette.Ink, UIFactory.Heading).rectTransform.Place(0, 1, 1, 1, 126, -70, 16, 22);
            string state = owned ? "Owned" : blocked ? "Locked" : afford ? "Ready to buy" : "Not enough coins";
            UIFactory.Label(card.transform, "State", state, 21, owned ? Palette.Teal : Palette.Muted, UIFactory.Heading).rectTransform.Place(0, 1, 1, 1, 126, -108, 16, 70);
            var eff = UIFactory.Label(card.transform, "Effect", u.Effect, 22, Palette.Muted, null, TextAnchor.UpperLeft);
            eff.rectTransform.Place(0, 0, 1, 1, 24, 150, 20, 128);
            var change = UIFactory.Label(card.transform, "Change", $"{look.before}  →  <color=#2A9D8F>{look.after}</color>", 30, Palette.Ink, UIFactory.Heading);
            change.supportRichText = true;
            change.rectTransform.Place(0, 0, 1, 0, 24, 100, 20, -150);
            string label = owned ? "Owned" : blocked ? "Needs " + Balance.Unlock(u.Requires).Name : UIFactory.Coins(u.Cost);
            var buy = UIFactory.MakeButton(card.transform, "Buy", label, owned ? Palette.Sand : afford ? Palette.Gold : Palette.Line,
                                           owned || !afford ? Palette.Muted : Palette.Ink,
                                           () => { if (g.Buy(u.Id)) { AudioManager.Play("register"); ShowUpgrades(tab); } }, 28);
            buy.GetComponent<RectTransform>().Place(0, 0, 1, 0, 20, 20, 20, -88);
            buy.interactable = !owned && afford;
            var cols = buy.colors; cols.disabledColor = Color.white; buy.colors = cols;
            if (!owned && !blocked)
                UIFactory.Picture(buy.transform, "Coin", UIFactory.Icon("coin"), afford ? Palette.Ink : Palette.Muted).rectTransform.Box(0f, 0.5f, 22, 0, 34, 34);
        }

        // ------------------------------------------------------------------ case restored
        /// <summary>The card shown when the last slot is filled (Game UI page 5). Shows only what the game really gives.</summary>
        public static void ShowCaseRestored(CaseDef c, int quality, CaseState s)
        {
            var g = Game.I;
            var card = Card("Case restored", 0.3f, 0.08f, 0.7f, 0.92f);
            var tag = UIFactory.Panel(card, "Tag", Palette.Teal, "pill");
            tag.rectTransform.Box(0.5f, 1f, 0, -36, 280, 52);
            UIFactory.Label(tag.transform, "Text", "CASE RESTORED", 22, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter).rectTransform.Place(0, 0, 1, 1);
            UIFactory.Label(card, "Title", c.Name, 44, Palette.Ink, UIFactory.Heading, TextAnchor.MiddleCenter).rectTransform.Place(0, 1, 1, 1, 30, -160, 30, 100);

            var stars = UIFactory.Rect("Stars", card).Place(0.5f, 1, 0.5f, 1, -120, -240, -120, 166);
            for (int i = 0; i < 3; i++)
                UIFactory.Picture(stars, "Star", UIFactory.Icon("star"), i < quality ? Palette.Gold : Palette.Line)
                         .rectTransform.Place(i / 3f, 0, (i + 1) / 3f, 1, 6, 0, 6, 0);

            int flagged = s.Flagged.Count();
            string summary = (s.Mistakes == 0 ? "No mistakes" : s.Mistakes == 1 ? "1 mistake" : s.Mistakes + " mistakes")
                           + (flagged > 0 ? $" · {flagged} forger{(flagged == 1 ? "y" : "ies")} caught" : "")
                           + (s.HintLevel > 0 ? $" · {s.HintLevel} hint{(s.HintLevel == 1 ? "" : "s")}" : "");
            UIFactory.Label(card, "Summary", summary, 26, Palette.Muted, UIFactory.Heading, TextAnchor.MiddleCenter).rectTransform.Place(0, 1, 1, 1, 30, -292, 30, 246);

            var art = UIFactory.Panel(card, "Art", Palette.Sand);
            art.rectTransform.Place(0.12f, 0.36f, 0.88f, 1f, 0, 0, 0, 310);
            UIFactory.Picture(art.transform, "Artifact", ArtifactArt.Get(Progression.ArtifactId(c)), Color.white).rectTransform.Place(0, 0, 1, 1, 20, 20, 20, 20);

            var stats = UIFactory.Rect("Stats", card).Place(0, 0.2f, 1, 0.34f, 30, 0, 30, 0);
            float rating = Balance.RatingForDisplay(quality);
            StatTile(stats, 0, "coin", Palette.Gold, "+" + UIFactory.Coins(flagged * Balance.ForgeryBounty), "forgery bounty");
            StatTile(stats, 1, "star", Palette.Gold, "+" + rating.ToString("0.0"), "rating on display");
            StatTile(stats, 2, "visitor", Palette.Teal, "+" + (rating * 4f + 0.5f).ToString("0.#"), "visitors / min");

            var go = UIFactory.MakeButton(card, "Collect", "Collect and put on display", Palette.Teal, Color.white,
                                          () => { AudioManager.Play("panel_close"); CloseCurrent(); }, 30);
            go.GetComponent<RectTransform>().Place(0, 0, 1, 0, 30, 84, 30, -188);
            string next = g.Catalog.FirstOrDefault(id => id != c.Id && !(g.Save.cases.TryGetValue(id, out var r) && r.done));
            string nextText = next == null ? "Every case is restored. Carry it to the glowing display."
                : g.Cases[next].Hall > c.Hall ? $"Display every Hall {(c.Hall == 1 ? "I" : "II")} artifact to open the next hall. Carry this one to the glowing display."
                : "Next: " + g.Cases[next].Name + " · carry this one to the glowing display";
            UIFactory.Label(card, "Next", nextText, 22, Palette.Muted, null, TextAnchor.MiddleCenter).rectTransform.Place(0, 0, 1, 0, 30, 24, 30, -72);
        }

        static void StatTile(RectTransform parent, int i, string icon, Color color, string value, string label)
        {
            var tile = UIFactory.Panel(parent, label, Color.white);
            tile.rectTransform.Place(i / 3f, 0, (i + 1) / 3f, 1, 8, 0, 8, 0);
            UIFactory.Picture(tile.transform, "Icon", UIFactory.Icon(icon), color).rectTransform.Box(0.5f, 1f, 0, -14, 40, 40);
            UIFactory.Label(tile.transform, "Value", value, 32, Palette.Ink, UIFactory.Heading, TextAnchor.MiddleCenter).rectTransform.Place(0, 0.3f, 1, 0.68f);
            UIFactory.Label(tile.transform, "Label", label, 21, Palette.Muted, UIFactory.Heading, TextAnchor.MiddleCenter).rectTransform.Place(0, 0.04f, 1, 0.32f);
        }

        // ------------------------------------------------------------------ settings
        public static void ShowSettings()
        {
            var g = Game.I; var c = Modal("Settings");
            Slider(c, "Music", g.Save.settings.music, v => { g.Save.settings.music = v; AudioManager.ApplyVolumes(); });
            Slider(c, "Effects", g.Save.settings.sfx, v => { g.Save.settings.sfx = v; AudioManager.ApplyVolumes(); });
            if (Application.isMobilePlatform)   // Windows has no vibration
                Toggle(c, "Vibration", g.Save.settings.vibration, v => g.Save.settings.vibration = v);
            Toggle(c, "Reviewer mode (unlock everything, lots of coins)", g.Save.settings.reviewerUnlock, v => g.SetReviewerUnlock(v));
            Row(c, "How to play", Palette.Sand, Palette.Ink, ShowTitle);
            Row(c, "Credits", Palette.Sand, Palette.Ink, ShowCredits);
            if (Debug.isDebugBuild && System.IO.File.Exists(EconomyLog.FilePath))   // Editor and dev builds only (Day 20 timed run)
                Row(c, "Open economy run log", Palette.Sand, Palette.Ink, () => Application.OpenURL("file:///" + EconomyLog.FilePath.Replace('\\', '/')));
            Row(c, "Reset progress", Palette.Red, Color.white, ConfirmReset);
        }

        static void ConfirmReset()
        {
            var c = Modal("Reset progress?");
            Para(c, "This deletes your museum, coins and cases. It cannot be undone.", 32);
            Row(c, "Yes, start again", Palette.Red, Color.white, () => { Game.I.ResetSave(); CloseCurrent(); ShowTitle(); });
            Row(c, "Keep my museum", Palette.Sand, Palette.Ink, CloseCurrent);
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
