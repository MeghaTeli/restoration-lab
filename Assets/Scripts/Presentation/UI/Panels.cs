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
        /// <summary>The title of the open panel, or null (the playtest log notes which panels testers open).</summary>
        public static string OpenName => _current != null ? _current.name.Substring("Panel ".Length) : null;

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
            scroll.scrollSensitivity = 60f;                // Unity's default (1) moves ~1 px per wheel notch: far too slow
            scroll.movementType = ScrollRect.MovementType.Clamped;   // no rubber-band bounce at the ends with the wheel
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
            float h = (_canvas.rect.height > 10 ? _canvas.rect.height : 1080f) * 0.8f - 276f;
            if (tab == 0)
            {
                gl.cellSize = new Vector2((w - 2 * 24f) / 3f, 330); gl.spacing = new Vector2(24, 24);
                foreach (var id in LabTab) UpgradeCard(grid, Balance.Unlock(id), tab);
                return;
            }
            // Staff: five roles, two rows of three; each card hires and trains
            gl.cellSize = new Vector2((w - 2 * 20f) / 3f, Mathf.Max(250f, (h - 20f) / 2f)); gl.spacing = new Vector2(20, 20);
            foreach (var role in StaffRoles) StaffCard(grid, role);
            var note = UIFactory.Panel(grid, "Note", Palette.Sand);
            var nt = UIFactory.Label(note.transform, "Text",
                "<b>How staff work</b>\nHired staff work on their own, all the time, in every hall that needs them. " +
                "Train a role to make everyone in it faster (up to level 5). Staff are limited: one of each, two cleaners, " +
                "one restorer per finished hall.", 22, Palette.Ink, null, TextAnchor.UpperLeft);
            nt.supportRichText = true;
            nt.rectTransform.Place(0, 0, 1, 1, 22, 18, 22, 18);
        }

        static readonly string[] StaffRoles = { "digger", "courier", "clerk", "cleaner", "restorer" };

        static (string icon, Color color, string what) StaffLook(string role)
        {
            switch (role)
            {
                case "digger":   return ("shovel", Palette.Brown, "Brings shards from the crates and the dig yard to the benches, for cases and commissions.");
                case "courier":  return ("box", Palette.Red, "Carries finished artifacts to their display, then commission pieces to the booth to sell.");
                case "clerk":    return ("coin", Palette.Gold, "Sam collects the ticket money at the booth, so the queue never fills up.");
                case "cleaner":  return ("storage", Palette.Teal, "Sweeps up the litter visitors drop. Litter costs you visitors.");
                default:         return ("magnifier", Palette.Purple, "Restores collectors' commissions at the bench of a fully restored hall.");
            }
        }

        static void StaffCard(RectTransform grid, string role)
        {
            var g = Game.I; var s = g.Save;
            var look = StaffLook(role);
            var hires = Staffing.Hires(role);
            int hired = Staffing.Hired(s, role), level = Staffing.Level(s, role);
            var card = UIFactory.Panel(grid, role, Color.white);
            var sq = UIFactory.Panel(card.transform, "Icon", look.color);
            sq.rectTransform.Box(0f, 1f, 20, -20, 76, 76);
            UIFactory.Picture(sq.transform, "Glyph", UIFactory.Icon(look.icon), Color.white).rectTransform.Place(0.2f, 0.2f, 0.8f, 0.8f);
            UIFactory.Label(card.transform, "Name", Game.StaffName(role), 30, Palette.Ink, UIFactory.Heading).rectTransform.Place(0, 1, 1, 1, 112, -62, 16, 20);
            string state = hired == 0 ? "Not hired" : hires.Length > 1 ? $"{hired} of {hires.Length} hired" : "Hired";
            UIFactory.Label(card.transform, "State", state, 21, hired > 0 ? Palette.Teal : Palette.Muted, UIFactory.Heading).rectTransform.Place(0, 1, 1, 1, 112, -96, 16, 62);
            UIFactory.Label(card.transform, "What", look.what, 20, Palette.Muted, null, TextAnchor.UpperLeft).rectTransform.Place(0, 0, 1, 1, 20, 128, 18, 108);

            // level pips and speed
            var pips = UIFactory.Rect("Level", card.transform).Place(0, 0, 1, 0, 20, 94, 18, -122);
            for (int i = 0; i < Balance.StaffMaxLevel; i++)
            {
                var pip = UIFactory.Panel(pips, "Pip", i < level ? Palette.Teal : Palette.Line, "pill");
                pip.rectTransform.Box(0f, 0.5f, i * 34, 0, 28, 14);
            }
            UIFactory.Label(pips, "Speed", $"Lv {level} · {Balance.StaffSpeed(level):0.##}x speed", 21, Palette.Ink, UIFactory.Heading, TextAnchor.MiddleRight).rectTransform.Place(0, 0, 1, 1);

            // hire (left) and train (right)
            string next = hires.FirstOrDefault(id => !s.Has(id));
            var u = next != null ? Balance.Unlock(next) : null;
            string hireLabel; bool hireOk;
            if (u == null) { hireLabel = "All hired"; hireOk = false; }
            else if (u.Requires != null && !s.Has(u.Requires)) { hireLabel = "Hire the first one"; hireOk = false; }
            else if (!g.HallReady(u)) { hireLabel = $"After Hall {(u.Hall >= 2 ? "II" : "I")}"; hireOk = false; }
            else { hireLabel = "Hire " + UIFactory.Coins(u.Cost); hireOk = g.CanBuy(u); }
            var hire = UIFactory.MakeButton(card.transform, "Hire", hireLabel, hireOk ? Palette.Gold : Palette.Line, hireOk ? Palette.Ink : Palette.Muted,
                                            () => { if (u != null && g.Buy(u.Id)) ShowUpgrades(1); }, 24);
            hire.GetComponent<RectTransform>().Place(0, 0, 0.5f, 0, 16, 16, 6, -78);
            hire.interactable = hireOk;

            int cost = Balance.TrainCost(role, level);
            string trainLabel = hired == 0 ? "Train" : cost == 0 ? "Top level" : $"Lv {level + 1} · {UIFactory.Coins(cost)}";
            bool trainOk = hired > 0 && cost > 0 && s.coins >= cost;
            var train = UIFactory.MakeButton(card.transform, "Train", trainLabel, trainOk ? Palette.Teal : Palette.Line, trainOk ? Color.white : Palette.Muted,
                                             () => { if (g.TrainStaff(role)) ShowUpgrades(1); }, 24);
            train.GetComponent<RectTransform>().Place(0.5f, 0, 1, 0, 6, 16, 16, -78);
            train.interactable = trainOk;
            foreach (var b in new[] { hire, train }) { var cols = b.colors; cols.disabledColor = Color.white; b.colors = cols; }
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
        // Grouped like a desktop game's options: Sound, Display, Play, Help, then the testing tools (Editor and
        // development builds only) and Reset at the bottom. Every row says what it does; switches show On/Off.
        public static void ShowSettings()
        {
            var g = Game.I; var c = Modal("Settings");
            Section(c, "Sound");
            SliderRow(c, "music", "Music", g.Save.settings.music, v => { g.Save.settings.music = v; AudioManager.ApplyVolumes(); });
            SliderRow(c, "sound", "Sound effects", g.Save.settings.sfx, v => { g.Save.settings.sfx = v; AudioManager.ApplyVolumes(); AudioManager.Play("ui_tap"); });
            if (Application.isMobilePlatform)   // Windows has no vibration
                SwitchRow(c, "vibration", "Vibration", "Buzz on a mistake", g.Save.settings.vibration, v => g.Save.settings.vibration = v);

            Section(c, "Display");
            if (!Application.isEditor)
                SwitchRow(c, "map", "Full screen", "Off: play in a window you can resize", Screen.fullScreen,
                          v => Screen.fullScreenMode = v ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            SwitchRow(c, "info", "Performance panel  (F3)", "Frames per second and memory, bottom left", PerfOverlay.On,
                      v => { if (PerfOverlay.I != null && PerfOverlay.On != v) PerfOverlay.I.Toggle(); });

            Section(c, "Play");
            SwitchRow(c, "play", "Autopilot  (F5)", "Maya plays by herself; F6 changes the speed", Autopilot.On,
                      v => { if (Autopilot.I != null && Autopilot.On != v) { Autopilot.I.Toggle(); CloseCurrent(); } });
            InfoRow(c, "staff", "Staff and upgrades", "Hire people to keep every hall working", "Open", () => ShowUpgrades(1));

            Section(c, "Help");
            var help = ButtonStrip(c);
            StripButton(help, "How to play", ShowTitle);
            StripButton(help, "Controls", ShowControls);
            StripButton(help, "Credits", ShowCredits);

            if (Debug.isDebugBuild)   // Editor and development builds only: tools for testing and the timed runs
            {
                Section(c, "For testing");
                SwitchRow(c, "unlock", "Reviewer mode", "Every upgrade unlocked and lots of coins", g.Save.settings.reviewerUnlock, v => g.SetReviewerUnlock(v));
                SwitchRow(c, "journal", "Playtest log", "Writes a blind playtest's session to the save folder (Day 27)", PlaytestLog.On,
                          v => { if (PlaytestLog.I != null) PlaytestLog.I.Set(v); });
                var logs = ButtonStrip(c);
                if (System.IO.File.Exists(EconomyLog.FilePath))
                    StripButton(logs, "Economy log", () => Application.OpenURL("file:///" + EconomyLog.FilePath.Replace('\\', '/')));
                if (System.IO.File.Exists(PerfOverlay.FilePath))
                    StripButton(logs, "Performance log", () => Application.OpenURL("file:///" + PerfOverlay.FilePath.Replace('\\', '/')));
                if (PlaytestLog.On && System.IO.File.Exists(PlaytestLog.FilePath))
                    StripButton(logs, "Playtest log", () => Application.OpenURL("file:///" + PlaytestLog.FilePath.Replace('\\', '/')));
                StripButton(logs, "Save folder", () => Application.OpenURL("file:///" + Application.persistentDataPath.Replace('\\', '/')));
            }

            Section(c, "Progress");
            InfoRow(c, "cross", "Reset progress", "Start the museum again from nothing", "Reset", ConfirmReset, Palette.Red);
            Para(c, $"Restoration Lab {Application.version}{(Debug.isDebugBuild ? " (development)" : "")}", 24, null, Palette.Muted);
        }

        public static void ShowControls()
        {
            var c = Modal("Controls");
            var keys = new System.Collections.Generic.List<(string key, string what)>
            {
                ("WASD / arrow keys", "Walk"), ("Space or E", "Use the station in front of you"),
                ("Mouse wheel", "Zoom in and out"), ("F3", "Performance panel"), ("F5", "Autopilot on / off"),
                ("F6", "Autopilot speed: 1x, 2x, 4x"), ("F12", "Screenshot (saved to Pictures\\Restoration Lab)"),
                ("Case sheet", "Drag a shard onto a gap, or click the shard and then the gap"),
            };
            if (Debug.isDebugBuild) keys.Insert(6, ("F7", "Skip to the next time of day (testing only)"));   // #16
            foreach (var (key, what) in keys) InfoRow(c, null, key, what, null, null);
            Row(c, "Back to settings", Palette.Sand, Palette.Ink, ShowSettings, 76);
        }

        static void ConfirmReset()
        {
            var c = Modal("Reset progress?");
            Para(c, "This deletes your museum, coins and cases. It cannot be undone.", 32);
            Row(c, "Yes, start again", Palette.Red, Color.white, () => { Game.I.ResetSave(); CloseCurrent(); ShowTitle(); });
            Row(c, "Keep my museum", Palette.Sand, Palette.Ink, ShowSettings);
        }

        static void Section(RectTransform c, string title)
        {
            var t = UIFactory.Label(c, "Section " + title, title.ToUpperInvariant(), 22, Palette.Muted, UIFactory.Heading, TextAnchor.LowerLeft);
            t.gameObject.AddComponent<LayoutElement>().preferredHeight = 46;
        }

        /// <summary>A white row: icon, title and a short line under it on the left; the control goes on the right.</summary>
        static RectTransform SettingRow(RectTransform c, string icon, string title, string sub, float height = 92)
        {
            var row = UIFactory.Panel(c, "Row " + title, Color.white);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;
            float left = 24;
            if (icon != null)
            {
                var sq = UIFactory.Panel(row.transform, "Icon", Palette.Sand);
                sq.rectTransform.Box(0f, 0.5f, 18, 0, 56, 56);
                UIFactory.Picture(sq.transform, "Glyph", UIFactory.Icon(icon), Palette.Muted).rectTransform.Place(0.18f, 0.18f, 0.82f, 0.82f);
                left = 92;
            }
            bool two = !string.IsNullOrEmpty(sub);
            UIFactory.Label(row.transform, "Title", title, 28, Palette.Ink, UIFactory.Heading).rectTransform.Place(0, two ? 0.5f : 0, 0.62f, 1, left, 0, 0, two ? 6 : 0);
            if (two) UIFactory.Label(row.transform, "Sub", sub, 20, Palette.Muted).rectTransform.Place(0, 0, 0.62f, 0.5f, left, 8, 0, 0);
            return row.rectTransform;
        }

        static void InfoRow(RectTransform c, string icon, string title, string sub, string button, UnityEngine.Events.UnityAction a, Color? color = null)
        {
            var row = SettingRow(c, icon, title, sub);
            if (button == null) return;
            var col = color ?? Palette.Sand;
            var b = UIFactory.MakeButton(row, "Button", button, col, color.HasValue ? Color.white : Palette.Ink, a, 26);
            b.GetComponent<RectTransform>().Box(1f, 0.5f, -18, 0, 180, 64);
        }

        static void SwitchRow(RectTransform c, string icon, string title, string sub, bool value, System.Action<bool> set)
        {
            var row = SettingRow(c, icon, title, sub);
            bool state = value;
            var track = UIFactory.Panel(row, "Switch", state ? Palette.Teal : Palette.Line, "pill");
            track.rectTransform.Box(1f, 0.5f, -18, 0, 132, 54);
            var knob = UIFactory.Panel(track.transform, "Knob", Color.white, "pill");
            var label = UIFactory.Label(track.transform, "State", "", 20, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
            void Draw()
            {
                track.color = state ? Palette.Teal : Palette.Line;
                knob.rectTransform.Box(state ? 1f : 0f, 0.5f, state ? -6 : 6, 0, 42, 42);
                label.text = state ? "ON" : "OFF";
                label.color = state ? Color.white : Palette.Muted;
                label.rectTransform.Place(state ? 0f : 0.36f, 0, state ? 0.64f : 1f, 1);
            }
            Draw();
            var btn = track.gameObject.AddComponent<Button>();
            btn.onClick.AddListener(() => { state = !state; AudioManager.Play("ui_tap"); set(state); Draw(); });
        }

        static void SliderRow(RectTransform c, string icon, string title, float value, System.Action<float> set)
        {
            var row = SettingRow(c, icon, title, null);
            var pct = UIFactory.Label(row, "Percent", Mathf.RoundToInt(value * 100) + "%", 24, Palette.Ink, UIFactory.Heading, TextAnchor.MiddleRight);
            pct.rectTransform.Box(1f, 0.5f, -18, 0, 76, 50);
            var rt = UIFactory.Rect("Slider", row).Place(0f, 0.5f, 1f, 0.5f, 310, -22, 108, -22);   // right of the title
            var bg = UIFactory.Panel(rt, "Track", Palette.Line, "pill"); bg.rectTransform.Place(0, 0.3f, 1, 0.7f);
            var fillArea = UIFactory.Rect("Fill Area", rt).Place(0, 0.3f, 1, 0.7f);
            var fill = UIFactory.Panel(fillArea, "Fill", Palette.Teal, "pill");
            fill.rectTransform.sizeDelta = Vector2.zero;         // the Slider sets the anchors; no extra size (the old bug)
            var handleArea = UIFactory.Rect("Handle Area", rt).Place(0, 0, 1, 1, 18, 0, 18, 0);
            var handle = UIFactory.Panel(handleArea, "Handle", Color.white, "pill");
            handle.rectTransform.sizeDelta = new Vector2(36, 0);
            var ring = UIFactory.Panel(handle.transform, "Dot", Palette.Teal, "pill");
            ring.rectTransform.Place(0.3f, 0.3f, 0.7f, 0.7f);
            var s = rt.gameObject.AddComponent<UnityEngine.UI.Slider>();
            s.fillRect = fill.rectTransform; s.handleRect = handle.rectTransform; s.targetGraphic = handle;
            s.minValue = 0; s.maxValue = 1; s.value = value;
            s.onValueChanged.AddListener(v => { set(v); pct.text = Mathf.RoundToInt(v * 100) + "%"; });
        }

        static RectTransform ButtonStrip(RectTransform c)
        {
            var strip = UIFactory.Rect("Buttons", c);
            strip.gameObject.AddComponent<LayoutElement>().preferredHeight = 76;
            var hl = strip.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 14; hl.childControlWidth = hl.childControlHeight = true; hl.childForceExpandWidth = true; hl.childForceExpandHeight = true;
            return strip;
        }

        static void StripButton(RectTransform strip, string label, UnityEngine.Events.UnityAction a) =>
            UIFactory.MakeButton(strip, label, label, Palette.Sand, Palette.Ink, a, 26);

        // ------------------------------------------------------------------ credits
        public static void ShowCredits()
        {
            var c = Modal("Credits");
            var text = Resources.Load<TextAsset>("credits");
            Para(c, text != null ? text.text : "Restoration Lab", 28);
        }
    }
}
