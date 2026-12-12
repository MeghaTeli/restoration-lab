// Assets/Scripts/Presentation/UI/Hud.cs
// Builds the whole in-game HUD from code and keeps it up to date. Layout follows the Game UI design
// (Restoration Lab - Game UI.pdf, page 1), for a 1920x1080 landscape reference screen (Windows desktop and laptop).
// Visible in edit mode: SceneBuilder calls BuildLayout() so a preview of the HUD (and the case sheet,
// inactive) is saved in the scene. At Play the preview is thrown away and rebuilt, so never hand-edit it.
using System.Collections.Generic;
using System.Linq;
using RL.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace RL.Presentation
{
    public class Hud : MonoBehaviour
    {
        public static Hud I { get; private set; }
        public RectTransform Root { get; private set; }

        Text _coins, _rating, _vpm, _hallCount, _curatorText, _curatorCount, _curatorCoins, _curatorStars, _action, _context, _toast, _badgeText;
        Image _hallBar, _curatorBar, _actionIcon;
        Text _hallTitle;
        GameObject _curatorCard, _badge;
        Button _actionBtn;
        CanvasGroup _toastGroup;
        float _toastTimer;
        RectTransform _joystickArea, _bubbleLayer, _popLayer;
        readonly Dictionary<Station, (RectTransform rt, Image bg, Text text)> _bubbles = new Dictionary<Station, (RectTransform, Image, Text)>();
        (RectTransform rt, Text title, Text caption, Image[] segments) _benchCard;
        (RectTransform rt, Text text) _carryTag;

        public const string CanvasName = "HUD Canvas";

        void Awake()
        {
            I = this;
            BuildLayout();
        }

        /// <summary>Builds the HUD under this object, replacing any earlier copy (the edit-mode preview).
        /// Needs no game state, so the editor can call it to save a preview into the scene.</summary>
        public void BuildLayout()
        {
            var old = transform.Find(CanvasName);
            if (old != null) DestroyImmediate(old.gameObject);
            _bubbles.Clear();
            _topButtons.Clear();
            BuildCanvas();
            BuildStats();
            BuildHallCard();
            BuildCuratorCard();
            BuildSideButtons();
            BuildControls();
            BuildToast();
            BuildGuide();
            BuildWorldTags();
            if (!Application.isPlaying) ShowPreviewValues();
        }

        /// <summary>Sample numbers so the edit-mode preview looks like the running game.</summary>
        void ShowPreviewValues()
        {
            _coins.text = "1,250"; _rating.text = "3.4"; _vpm.text = "12 <size=22>visitors/min</size>";
            _hallCount.text = "2/8"; SetBar(_hallBar, 0.25f);
            _curatorText.text = "Restore 2 alabaster artifacts"; _curatorCount.text = "1/2"; SetBar(_curatorBar, 0.5f);
            _curatorCoins.text = "400"; _curatorStars.text = "+0.3";
            _action.text = "Open case"; _context.text = "At Bench 1 · 4 shards in hand";
            _badgeText.text = "2";
            _toast.text = "+2 shards";
            CaseSheet.Build(Root);
        }

        /// <summary>The on-screen joystick only makes sense with a touchscreen (phones, touch laptops).</summary>
        static bool HasTouch => Application.isMobilePlatform || UnityEngine.InputSystem.Touchscreen.current != null;

        void Start()
        {
            Game.I.Changed += Refresh;
            Game.I.CaseRestored += (c, q, s) => CaseSheet.Reveal(c, () => Panels.ShowCaseRestored(c, q, s));   // the artifact assembles first
            Game.I.Toast += ShowToast;
            Game.I.Pop += SpawnPop;
            Refresh();
            Panels.Init(Root);
            CaseSheet.Init(Root);
            Panels.ShowTitle();
            Coach.Ensure();                 // guided lessons for everything new (pauses the museum while it teaches)
            NameTags.Ensure();              // name badges above staff and collectors
            if (Game.I.OfflineCoinsOnStart > 0) Panels.ShowOffline((long)Game.I.OfflineCoinsOnStart);
        }

        void OnDestroy()
        {
            if (Game.I == null) return;
            Game.I.Changed -= Refresh; Game.I.Toast -= ShowToast; Game.I.Pop -= SpawnPop;
        }

        // ------------------------------------------------------------------ build
        void BuildCanvas()
        {
            var canvasGo = new GameObject(CanvasName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvasGo.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);   // landscape (Windows desktop and laptop)
            // Expand: the whole 1920x1080 layout always fits. 16:10 and 3:2 laptops get extra height, ultrawide gets
            // extra width; nothing is squeezed or cut off (Day 21, adapted from phones to Windows screens).
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            Root = (RectTransform)canvasGo.transform;
            if (FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform, false);
            _bubbleLayer = UIFactory.Rect("Bubbles", Root).Place(0, 0, 1, 1);
            _popLayer = UIFactory.Rect("Pops", Root).Place(0, 0, 1, 1);
        }

        static void SetBar(Image bar, float t) => bar.rectTransform.Place(0, 0, Mathf.Clamp(t, 0.03f, 1f), 1);

        /// <summary>Track + fill bar (pill shapes). Returns the fill.</summary>
        static Image Bar(Transform parent, string name, Color track, Color fill)
        {
            var bg = UIFactory.Panel(parent, name, track, "pill");
            var f = UIFactory.Panel(bg.transform, "Fill", fill, "pill");
            SetBar(f, 0.5f);
            bg.raycastTarget = f.raycastTarget = false;
            return f;
        }

        /// <summary>Dark stat pill: icon + value (top-left row).</summary>
        Text StatPill(string name, string icon, Color iconColor, float x, float w)
        {
            var bg = UIFactory.Panel(Root, name, Palette.Glass, "pill");
            bg.rectTransform.Box(0f, 1f, x, -24, w, 72);
            bg.raycastTarget = false;
            UIFactory.Picture(bg.transform, "Icon", UIFactory.Icon(icon), iconColor).rectTransform.Box(0f, 0.5f, 18, 0, 42, 42);
            var t = UIFactory.Label(bg.transform, "Value", "", 32, Color.white, UIFactory.Heading);
            t.rectTransform.Place(0, 0, 1, 1, 70, 0, 14, 0);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return t;
        }

        void BuildStats()
        {
            _coins = StatPill("Coins", "coin", Palette.Gold, 24, 200);
            _rating = StatPill("Rating", "star", Palette.Gold, 236, 140);
            _vpm = StatPill("Visitors", "visitor", Palette.Hex("A98BE0"), 388, 250);

            var gear = UIFactory.MakeButton(Root, "Settings", "", Palette.Glass, Color.white, Panels.ShowSettings);
            _topButtons.Add(gear);
            gear.GetComponent<Image>().sprite = UIFactory.UISprite("pill");
            gear.GetComponent<RectTransform>().Box(1f, 1f, -24, -24, 80, 80);
            UIFactory.Picture(gear.transform, "Icon", UIFactory.Icon("settings"), Color.white).rectTransform.Place(0.22f, 0.22f, 0.78f, 0.78f);
        }

        void BuildHallCard()
        {
            var card = UIFactory.Panel(Root, "Hall", Palette.Cream);
            card.rectTransform.Box(0.5f, 1f, 0, -20, 460, 104);   // narrow enough to clear the stat pills on 16:10 laptops too
            card.raycastTarget = false;
            var title = UIFactory.Label(card.transform, "Title", "HALL I · ANCIENT EGYPT", 21, Palette.Muted, UIFactory.Heading, TextAnchor.MiddleCenter);
            title.rectTransform.Place(0, 0.55f, 1, 1, 10, 0, 10, 6);
            _hallTitle = title;
            _hallBar = Bar(card.transform, "Bar", Palette.Line, Palette.Teal);
            _hallBar.transform.parent.GetComponent<RectTransform>().Place(0.05f, 0.2f, 0.72f, 0.42f);
            _hallCount = UIFactory.Label(card.transform, "Count", "", 30, Palette.Ink, UIFactory.Heading, TextAnchor.MiddleRight);
            _hallCount.rectTransform.Place(0.72f, 0.08f, 0.89f, 0.54f);
            UIFactory.Picture(card.transform, "Chest", UIFactory.Icon("chest"), Palette.Gold).rectTransform.Place(0.9f, 0.14f, 0.97f, 0.48f);
        }

        void BuildCuratorCard()
        {
            var card = UIFactory.Panel(Root, "Curator", Palette.Cream);
            card.rectTransform.Box(0f, 1f, 24, -112, 440, 196);
            card.raycastTarget = false;
            _curatorCard = card.gameObject;
            var tag = UIFactory.Label(card.transform, "Tag", "CURATOR REQUEST", 21, Palette.Muted, UIFactory.Heading);
            tag.rectTransform.Place(0, 1, 1, 1, 22, -46, 22, 14);
            _curatorCount = UIFactory.Label(card.transform, "Count", "", 21, Palette.Teal, UIFactory.Heading, TextAnchor.MiddleRight);
            _curatorCount.rectTransform.Place(0, 1, 1, 1, 22, -46, 22, 14);
            _curatorText = UIFactory.Label(card.transform, "Text", "", 23, Palette.Ink, UIFactory.Heading);
            _curatorText.lineSpacing = 0.95f;   // two-line requests must stay above the bar
            _curatorText.rectTransform.Place(0, 1, 1, 1, 22, -114, 22, 48);
            _curatorBar = Bar(card.transform, "Bar", Palette.Line, Palette.Teal);
            _curatorBar.transform.parent.GetComponent<RectTransform>().Place(0, 0, 1, 0, 22, 66, 22, -80);
            _curatorCoins = Chip(card.transform, "Coins", "coin", 22, 70);
            _curatorStars = Chip(card.transform, "Stars", "star", 138, 70);
        }

        /// <summary>Small sand chip with an icon and a value (curator rewards).</summary>
        static Text Chip(Transform parent, string name, string icon, float x, float w)
        {
            var bg = UIFactory.Panel(parent, name, Palette.Sand, "pill");
            bg.rectTransform.Box(0f, 0f, x, 14, 104, 42);
            bg.raycastTarget = false;
            UIFactory.Picture(bg.transform, "Icon", UIFactory.Icon(icon), Palette.Gold).rectTransform.Box(0f, 0.5f, 10, 0, 26, 26);
            var t = UIFactory.Label(bg.transform, "Value", "", 21, Palette.Ink, UIFactory.Heading);
            t.rectTransform.Place(0, 0, 1, 1, 42, 0, 6, 0);
            return t;
        }

        void BuildSideButtons()
        {
            // A compact row at the top right, beside the Settings gear: as a tall column down the right edge they
            // covered the hall (the upgrades desk and its bubbles) on laptop screens (playtest).
            var col = UIFactory.Rect("Side", Root).Box(1f, 1f, -118, -24, 3 * 104 + 2 * 10, 80);
            _topButtons.Add(SideButton(col, "Journal", "journal", "Journal", Panels.ShowJournal, 0f, 104f / 332f));
            var up = SideButton(col, "Upgrades", "up", "Upgrades", () => Panels.ShowUpgrades(0), 114f / 332f, 218f / 332f);
            _topButtons.Add(up);
            _topButtons.Add(SideButton(col, "Staff", "staff", "Staff", () => Panels.ShowUpgrades(1), 228f / 332f, 1f));
            var badge = UIFactory.Panel(up.transform, "Badge", Palette.Red, "pill");
            badge.rectTransform.Box(1f, 1f, 8, 8, 34, 34);
            badge.raycastTarget = false;
            _badgeText = UIFactory.Label(badge.transform, "Count", "", 22, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
            _badgeText.rectTransform.Place(0, 0, 1, 1);
            _badge = badge.gameObject;
        }

        /// <summary>One button of the top-right row, from x0 to x1 (fractions of the row's width).</summary>
        static Button SideButton(RectTransform col, string name, string icon, string caption, UnityEngine.Events.UnityAction a, float x0, float x1)
        {
            var b = UIFactory.MakeButton(col, name, "", Palette.Cream, Palette.Ink, a);
            b.GetComponent<RectTransform>().Place(x0, 0, x1, 1);
            UIFactory.Picture(b.transform, "Icon", UIFactory.Icon(icon), Palette.Ink).rectTransform.Place(0.33f, 0.4f, 0.67f, 0.9f);
            UIFactory.Label(b.transform, "Caption", caption, 18, Palette.Ink, UIFactory.Heading, TextAnchor.MiddleCenter).rectTransform.Place(0, 0.04f, 1, 0.4f);
            return b;
        }

        void BuildControls()
        {
            _joystickArea = UIFactory.Rect("JoystickArea", Root).Place(0, 0, 0.5f, 0.42f);
            var areaImg = _joystickArea.gameObject.AddComponent<Image>();
            areaImg.color = new Color(0, 0, 0, 0); // invisible, but catches touches
            _joystickArea.gameObject.AddComponent<VirtualJoystick>();
            _joystickArea.gameObject.SetActive(Application.isPlaying && HasTouch);

            _actionBtn = UIFactory.MakeButton(Root, "Action", "", Palette.Gold, Palette.Ink, InputReader.TapAction, 36);
            _actionBtn.GetComponent<RectTransform>().Box(1f, 0f, -24, 28, 420, 112);
            _action = _actionBtn.GetComponentInChildren<Text>();
            _action.rectTransform.Place(0, 0, 1, 1, 96, 8, 20, 4);
            _actionIcon = UIFactory.Picture(_actionBtn.transform, "Icon", UIFactory.Icon("magnifier"), Palette.Ink);
            _actionIcon.rectTransform.Box(0f, 0.5f, 36, 4, 52, 52);

            var ctx = UIFactory.Panel(Root, "Context", Palette.Glass, "pill");
            ctx.rectTransform.Box(1f, 0f, -24, 152, 420, 52);
            ctx.raycastTarget = false;
            _context = UIFactory.Label(ctx.transform, "Text", "", 22, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
            _context.rectTransform.Place(0, 0, 1, 1, 14, 0, 14, 0);
        }

        void BuildToast()
        {
            var bg = UIFactory.Panel(Root, "Toast", Palette.Glass, "pill");
            bg.rectTransform.Box(0.5f, 1f, 0, -140, 820, 68);
            _toastGroup = bg.gameObject.AddComponent<CanvasGroup>();
            _toastGroup.alpha = 0f; _toastGroup.blocksRaycasts = false;
            _toast = UIFactory.Label(bg.transform, "Text", "", 24, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
            _toast.rectTransform.Place(0, 0, 1, 1, 28, 4, 28, 4);
        }

        // ------------------------------------------------------------------ first three minutes (Day 23)
        GameObject _guide;
        Text _guideText;
        Image[] _guideDots;
        RectTransform _guideCard;
        string _guideFull = "";
        /// <summary>What Dr. Nadia's guide card says right now (null when it is hidden). Name tags show who she means.</summary>
        public static string GuideLine => I != null && I._guide != null && I._guide.activeSelf ? I._guideFull : null;
        float _guideShown, _finaleUntil;
        int _guideHall = 1, _finaleHall = 1;
        GuideStep _lastStep = GuideStep.None;

        /// <summary>Until the first artifact is on display, Dr. Nadia (the curator) talks the player through each
        /// step in a speech card with her portrait, while GuideMarkers lights the way in the hall itself.</summary>
        void BuildGuide()
        {
            var card = UIFactory.Panel(Root, "Curator Speech", Palette.Cream);
            card.rectTransform.Box(0f, 0f, 24, 24, 860, 168);
            card.raycastTarget = false;
            _guide = card.gameObject;
            _guideCard = card.rectTransform;
            // portrait: Dr. Nadia's own sprite from the hall, framed in a teal circle-ish badge
            var frame = UIFactory.Panel(card.transform, "Portrait", Palette.Teal, "pill");
            frame.rectTransform.Box(0f, 0.5f, 20, 0, 128, 128);
            frame.raycastTarget = false;
            var mask = UIFactory.Rect("Mask", frame.transform).Place(0, 0, 1, 1, 6, 6, 6, 6);
            mask.gameObject.AddComponent<RectMask2D>();
            var nadia = GameObject.Find("Dr. Nadia (curator)");
            var sr = nadia != null ? nadia.GetComponentInChildren<SpriteRenderer>() : null;
            // her sprite stands at the bottom of a tall, mostly empty canvas (256 x 512): cut out head and shoulders,
            // or the frame shows only the empty top of the picture (playtest: a blank teal box)
            var face = UIFactory.Picture(mask, "Nadia", sr != null ? Bust(sr.sprite) : null, Color.white);
            face.preserveAspect = true;
            face.rectTransform.Place(0, 0, 1, 1);
            if (sr == null) face.enabled = false;
            var name = UIFactory.Label(card.transform, "Name", "DR. NADIA · CURATOR", 20, Palette.Teal, UIFactory.Heading);
            name.rectTransform.Place(0, 1, 1, 1, 170, -46, 24, 16);
            _guideText = UIFactory.Label(card.transform, "Line", "", 24, Palette.Ink, UIFactory.Body, TextAnchor.UpperLeft);
            _guideText.rectTransform.Place(0, 0, 1, 1, 170, 34, 28, 50);
            // progress: one dot per step
            var dots = UIFactory.Rect("Steps", card.transform).Place(0, 0, 0, 0, 170, 12, -330, -30);
            var hl = dots.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 8; hl.childControlWidth = hl.childControlHeight = false; hl.childForceExpandWidth = false;
            hl.childAlignment = TextAnchor.MiddleLeft;
            _guideDots = new Image[Onboarding.MaxSteps];
            for (int i = 0; i < _guideDots.Length; i++)
            {
                _guideDots[i] = UIFactory.Panel(dots, "Step " + (i + 1), Palette.Line, "pill");
                _guideDots[i].rectTransform.sizeDelta = new Vector2(34, 10);
                _guideDots[i].raycastTarget = false;
            }
            _guide.SetActive(false);
        }

        /// <summary>Head and shoulders of a character sprite: the top half of its visible pixels, as a new sprite.
        /// Reads the pixels through a render texture, so the texture does not need to be readable.</summary>
        static Sprite Bust(Sprite s)
        {
            if (s == null) return null;
            var tex = s.texture; var r = s.textureRect;
            int w = (int)r.width, h = (int)r.height;
            var rt = RenderTexture.GetTemporary(tex.width, tex.height, 0, RenderTextureFormat.ARGB32);
            var prev = RenderTexture.active;
            Graphics.Blit(tex, rt);
            RenderTexture.active = rt;
            var read = new Texture2D(w, h, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(r.x, r.y, w, h), 0, 0);
            read.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels32();
            if (Application.isPlaying) Object.Destroy(read); else Object.DestroyImmediate(read);   // also built in edit mode (scene preview)
            int x0 = w, x1 = -1, y0 = h, y1 = -1;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    if (px[y * w + x].a > 40) { if (x < x0) x0 = x; if (x > x1) x1 = x; if (y < y0) y0 = y; if (y > y1) y1 = y; }
            if (x1 < 0) return s;                                         // nothing visible: keep the sprite as it is
            float top = y1 + 1, tall = top - y0;
            float cropH = Mathf.Max(8f, tall * 0.5f);                      // the upper half: head and shoulders
            float cw = Mathf.Max(x1 - x0 + 1, cropH);                      // at least square, centred on her
            float cx = (x0 + x1 + 1) * 0.5f;
            var crop = new Rect(r.x + Mathf.Clamp(cx - cw / 2, 0, w - cw), r.y + top - cropH, Mathf.Min(cw, w), cropH);
            return Sprite.Create(tex, crop, new Vector2(0.5f, 0.5f), s.pixelsPerUnit);
        }

        /// <summary>The first-case guide's current step (None when it is not running). Coach pauses the museum for it.</summary>
        public static GuideStep OnboardingStep { get; private set; }
        /// <summary>The "Splendid!" line after a hall's first display is still showing.</summary>
        public static bool FinaleShowing => I != null && Time.unscaledTime < I._finaleUntil;

        void UpdateGuide()
        {
            var g = Game.I;
            int hall = g.WorkHall;
            var step = Onboarding.Next(g.Save, g.ShardsRequired, g.Capacity, hall);
            OnboardingStep = step;
            if (_lastStep == GuideStep.DisplayArtifact && step == GuideStep.None) { _finaleUntil = Time.unscaledTime + 9f; _finaleHall = _guideHall; }
            if (step != GuideStep.None) _guideHall = hall;
            _lastStep = step;
            if (Coach.Active)                // a lesson is running: it has its own card; the floor trail follows it
            {
                GuideMarkers.Ensure().Point(Panels.IsOpen || CaseSheet.IsOpen ? null : Coach.WorldTarget);
                _guide.SetActive(false);
                return;
            }
            bool finale = step == GuideStep.None && Time.unscaledTime < _finaleUntil;
            // after the first case: first-time tips for everything new (Tips), on the same card and trail
            string tip = null; Station tipTarget = null;
            // a later hall's first-case guide runs with the museum open, so a closed museum must still be said
            bool closedNow = g.ClosedForCleaning && g.Save.tutorialDone;
            if ((step == GuideStep.None || closedNow) && !finale && TourStation.Active == null) tip = CurrentTip(g, out tipTarget);
            bool panelUp = Panels.IsOpen || CaseSheet.IsOpen;
            bool show = (step != GuideStep.None || finale || tip != null) && !panelUp;
            var target = show ? (tip != null ? tipTarget : finale ? Station.All.OfType<BoothStation>().FirstOrDefault() : GuideTarget(step, hall))
                       : panelUp ? null : TourStation.NextStop;   // the night tour's next display
            GuideMarkers.Ensure().Point(target);
            _guide.SetActive(show);
            if (!show) return;
            bool cabinet = target is PedestalStation ps && ps.cabinet;
            string line = tip ?? (finale ? Onboarding.FinaleFor(_finaleHall) : Onboarding.Text(step, cabinet, !Application.isMobilePlatform, hall));
            if (line != _guideFull) { _guideFull = line; _guideShown = 0f; AudioManager.Play("hint"); }
            // typewriter: about 60 characters a second, so it feels spoken
            _guideShown = Mathf.Min(_guideFull.Length, _guideShown + Time.unscaledDeltaTime * 60f);
            _guideText.text = _guideFull.Substring(0, (int)_guideShown);
            int steps = tip != null ? 0 : Onboarding.StepCount(finale ? _finaleHall : hall);   // tips have no step dots
            int n = finale ? steps + 1 : Onboarding.Number(step, hall);
            for (int i = 0; i < _guideDots.Length; i++)
                _guideDots[i].gameObject.SetActive(i < steps);
            for (int i = 0; i < _guideDots.Length; i++)
                _guideDots[i].color = i < n - 1 ? Palette.Teal : i == n - 1 ? Palette.Gold : Palette.Line;
            // a gentle breathing scale, so the card feels alive without moving around
            float s = 1f + 0.008f * Mathf.Sin(Time.unscaledTime * 2.4f);
            _guideCard.localScale = new Vector3(s, s, 1f);
        }

        /// <summary>The first-time tip to show now (and where the trail points), or null. Marks tips done.</summary>
        static string CurrentTip(Game g, out Station target)
        {
            target = null;
            var s = g.Save;
            string act = Application.isMobilePlatform ? "tap the big button" : "press Space";
            var p = PlayerController.I;
            Vector2 at = p != null ? (Vector2)p.transform.position : Vector2.zero;
            // done conditions first, so a tip never shows after it has been done
            if (s.commissionsSold > 0) Tips.MarkDone(s, Tips.Orders);
            if (g.Has("cleaner1")) Tips.MarkDone(s, Tips.Litter);
            if (g.Has("courier") && g.Has("restorer1")) Tips.MarkDone(s, Tips.Staff);   // the Staff lesson (Coach) teaches the panel
            if (TourStation.Active != null) Tips.MarkDone(s, Tips.Night);

            Station mop = Station.All.OfType<MopStation>().FirstOrDefault();
            if (g.ClosedForCleaning)                                     // urgent, every time
            {
                target = g.HasMop || mop == null ? LitterManager.Nearest(at, null) : mop;
                return Tips.ClosedText(g.Litter, g.HasMop);
            }
            if (g.CarryingArtifact) return null;
            if (!Tips.Done(s, Tips.Orders))
            {
                int h = g.CommissionsAt(1) ? 1 : g.CommissionsAt(2) ? 2 : 0;
                // while a case is being worked on, only speak up when a piece is in hand or a collector is waiting
                bool busy = g.ActiveCase != null && !g.CarryingPiece && Collector.Waiting.Count == 0;
                if (!busy && (h != 0 || g.CarryingPiece || s.storeroom.Count > 0))
                {
                    if (h == 0) h = 1;
                    var w = g.WorkshopAt(h);
                    string carried = s.carriedCommission;
                    string wanted = StoreroomStation.Wanted();
                    var step = Tips.NextOrderStep(w.shards, s.carriedShards, s.carriedDirty, g.Capacity - g.Carried, Workshop.CanWork(w),
                        w.ready.Count, g.CarryingPiece, g.CollectorWants(carried) != null, wanted != null, s.storeroom.Count, Storeroom.Full(s));
                    var bench = Station.In<BenchStation>(h, b => b.benchIndex == 0);
                    var store = Station.All.OfType<StoreroomStation>().FirstOrDefault();
                    switch (step)
                    {
                        case OrderStep.BringShards: target = GuideTarget(GuideStep.TakeShards, h); break;
                        case OrderStep.WashShards: target = Station.In<BasinStation>(h); break;
                        case OrderStep.DeliverShards: case OrderStep.Restore: case OrderStep.TakePiece: target = bench; break;
                        case OrderStep.Store: case OrderStep.FetchFromStore: target = store; break;
                        case OrderStep.Give: target = g.CollectorWants(carried)?.Counter; break;
                    }
                    string piece = step == OrderStep.Give ? carried : step == OrderStep.FetchFromStore ? wanted : null;
                    string name = piece != null && g.Cases.TryGetValue(piece, out var c) ? c.Name : null;
                    if (step != OrderStep.None) return Tips.OrderText(step, h, act, name);
                }
            }
            if (!Tips.Done(s, Tips.Litter) && g.Litter > 0)
            {
                target = g.HasMop || mop == null ? LitterManager.Nearest(at, null) : mop;
                return Tips.LitterText(g.HasMop, act);
            }
            if (g.HasMop && g.Litter == 0 && mop != null)                // clean again: the mop goes home
            {
                target = mop;
                return $"All clean! Put the mop back in the blue bucket ({act}).";
            }
            if (!Tips.Done(s, Tips.Night) && DayCycle.IsNight)
            {
                var lantern = Station.All.OfType<TourStation>().FirstOrDefault(t => t.Ready);
                if (lantern != null) { target = lantern; return Tips.NightText; }
            }
            if (Tips.Done(s, Tips.Orders) && !Tips.Done(s, Tips.Staff))
            {
                target = Station.All.OfType<DeskStation>().FirstOrDefault();
                return Tips.StaffText;
            }
            return null;
        }

        static Station GuideTarget(GuideStep step, int hall)
        {
            switch (step)
            {
                case GuideStep.TakeShards:
                    var p = PlayerController.I;
                    Vector2 at = p != null ? (Vector2)p.transform.position : Vector2.zero;
                    if (Excavation.Dug(hall))   // Roman shards: the nearest pit in the yard
                        return Station.All.OfType<DigStation>().Where(d => d.hall == hall).OrderBy(d => d.CellDistance(at)).FirstOrDefault();
                    return Station.All.OfType<CrateStation>().Where(c => c.hall == hall).OrderBy(c => c.CellDistance(at)).FirstOrDefault();
                case GuideStep.WashShards:
                    return Station.In<BasinStation>(hall);
                case GuideStep.DeliverShards:
                case GuideStep.OpenCase:
                case GuideStep.PickUpArtifact:
                    return Station.In<BenchStation>(hall, b => b.benchIndex == 0);
                case GuideStep.DisplayArtifact:
                    return Station.All.OfType<PedestalStation>().FirstOrDefault(s => s.IsTarget());
                default: return null;
            }
        }

        /// <summary>World-anchored tags: shard counter above the robot and the case card above the bench.</summary>
        void BuildWorldTags()
        {
            var tag = UIFactory.Panel(_bubbleLayer, "Carry Tag", Palette.Glass, "pill");
            tag.raycastTarget = false;
            tag.rectTransform.anchorMin = tag.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            tag.rectTransform.sizeDelta = new Vector2(96, 42);
            var tt = UIFactory.Label(tag.transform, "Text", "", 22, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
            tt.rectTransform.Place(0, 0, 1, 1);
            _carryTag = (tag.rectTransform, tt);
            tag.gameObject.SetActive(false);

            var card = UIFactory.Panel(_bubbleLayer, "Bench Card", Palette.Cream);
            card.raycastTarget = false;
            card.rectTransform.anchorMin = card.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            card.rectTransform.pivot = new Vector2(0.5f, 0f);
            card.rectTransform.sizeDelta = new Vector2(260, 98);
            var title = UIFactory.Label(card.transform, "Title", "", 22, Palette.Ink, UIFactory.Heading);
            title.rectTransform.Place(0, 1, 1, 1, 16, -40, 12, 10);
            var caption = UIFactory.Label(card.transform, "Caption", "", 20, Palette.Muted, UIFactory.Heading);
            caption.rectTransform.Place(0, 0, 1, 0, 16, 8, 12, -32);
            var segs = UIFactory.Rect("Segments", card.transform).Place(0, 0.42f, 1, 0.56f, 16, 0, 16, 0);
            var hl = segs.gameObject.AddComponent<HorizontalLayoutGroup>();
            hl.spacing = 6; hl.childForceExpandWidth = true; hl.childControlWidth = true; hl.childControlHeight = true;
            var list = new Image[8];
            for (int i = 0; i < list.Length; i++) { list[i] = UIFactory.Panel(segs, "Seg", Palette.Line, "pill"); list[i].raycastTarget = false; }
            _benchCard = (card.rectTransform, title, caption, list);
            card.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------------ refresh
        void Refresh()
        {
            var g = Game.I; var s = g.Save;
            _coins.text = UIFactory.Coins(s.coins);
            _rating.text = s.rating.ToString("0.0");
            switch (Balance.CleannessOf(g.Litter, g.ClosedForCleaning))
            {
                case Balance.Cleanness.Closed:     // how far from reopening
                    _vpm.text = $"<color=#E26854>CLOSED</color> <size=22>mop {Balance.PatchesToReopen(g.Litter)} more</size>"; break;
                case Balance.Cleanness.Warning:    // closing soon
                    _vpm.text = $"<color=#F2B640>Dirty {g.Litter}/{Balance.LitterClosed}</color> <size=22>{Mathf.RoundToInt(g.VisitorsPerMinute)}/min</size>"; break;
                default:
                    _vpm.text = Mathf.RoundToInt(g.VisitorsPerMinute) + " <size=22>visitors/min</size>"; break;
            }
            // the hall card follows the newest open hall
            int hall = Progression.CurrentHall(s, g.Cases);
            var (done, total) = Progression.HallCount(hall, s, g.Cases);
            _hallTitle.text = hall >= 2 ? "HALL II · ANCIENT ROME" : "HALL I · ANCIENT EGYPT";
            _hallCount.text = $"{done}/{total}";
            SetBar(_hallBar, total > 0 ? done / (float)total : 1f);
            var req = Curator.Current(g.Requests, s);
            _curatorCard.SetActive(req != null);
            if (req != null)
            {
                int have = Mathf.Min(Curator.Progress(req, s, g.Cases), req.count);
                _curatorText.text = req.text;
                _curatorCount.text = $"{have}/{req.count}";
                SetBar(_curatorBar, have / (float)Mathf.Max(1, req.count));
                _curatorCoins.text = UIFactory.Coins(req.coins);
                _curatorStars.text = "+" + req.rating.ToString("0.0");
            }
            int affordable = Balance.Unlocks.Count(u => g.CanBuy(u));
            _badge.SetActive(affordable > 0);
            _badgeText.text = affordable.ToString();
        }

        // Day 24: the action button and context line are rebuilt when the station in reach changes, and otherwise
        // ten times a second, instead of making new strings every frame.
        Station _actionFor; float _actionNext;
        readonly List<Button> _topButtons = new List<Button>();
        const float TextEvery = 0.1f;

        void Update()
        {
            var p = PlayerController.I;
            var st = p != null ? p.Nearest : null;
            if (st != _actionFor || Time.unscaledTime >= _actionNext)
            {
                _actionFor = st; _actionNext = Time.unscaledTime + TextEvery;
                var verb = st != null ? st.CurrentVerb() : Verb.None;
                _actionBtn.interactable = !verb.IsNone && verb.Enabled;
                _action.text = !verb.IsNone ? verb.Text
                             : GuideFocus.On ? (GuideFocus.Target != null ? "Follow the golden lights" : "Read Dr. Nadia's card")
                             : "Walk to a station";
                _actionIcon.sprite = UIFactory.Icon(ActionIcon(st, verb));
                _context.text = ContextLine(st);
            }
            // while Dr. Nadia guides, the top buttons work only when she asks for that one
            bool focus = GuideFocus.On;
            foreach (var b in _topButtons)
                if (b != null)
                {
                    bool ok = !focus || GuideFocus.AllowsButton((RectTransform)b.transform);
                    if (b.interactable != ok) b.interactable = ok;
                }
            if (_toastTimer > 0f) { _toastTimer -= Time.unscaledDeltaTime; _toastGroup.alpha = Mathf.Clamp01(_toastTimer * 2f); }
        }

        static string ActionIcon(Station st, Verb verb)
        {
            if (verb.IsNone) return "arrow";
            switch (st)
            {
                case BenchStation _ when verb.Text.Contains("case"): return "magnifier";
                case BenchStation _ when verb.Text.Contains("Unlock"): return "unlock";
                case BoothStation _: return "coin";
                case DeskStation _: return "up";
                case PedestalStation _: return "star";
                case CrateStation _: return "bag";
                case DigStation _: return "bag";
                case TourStation _: return "star";
                default: return "check";
            }
        }

        /// <summary>"At Bench 1 · 4 shards in hand": where you are and what you carry.</summary>
        static string ContextLine(Station st)
        {
            var g = Game.I; var s = g.Save;
            string carry = g.CarryingArtifact ? "carrying " + g.Cases[s.carriedArtifact[0]].Name
                         : g.CarryingPiece ? "a finished piece for the storeroom or a collector"
                         : s.carriedDirty > 0 ? $"{g.Carried} shard{(g.Carried == 1 ? "" : "s")} in hand, {s.carriedDirty} muddy"
                         : s.carriedShards > 0 ? $"{s.carriedShards} shard{(s.carriedShards == 1 ? "" : "s")} in hand" : "hands free";
            string where;
            switch (st)
            {
                case BenchStation b: where = "At Bench " + (b.benchIndex + 1); break;
                case CrateStation _: where = "At the crates"; break;
                case DigStation _: where = "At the dig"; break;
                case BasinStation _: where = "At the wash basin"; break;
                case TourStation _: where = "At the tour lantern"; break;
                case DeskStation _: where = "At the desk"; break;
                case BoothStation _: where = "At the ticket booth"; break;
                case PedestalStation ps: where = ps.cabinet ? "At the cabinet" : "At a pedestal"; break;
                default: where = null; break;
            }
            if (where == null) return char.ToUpper(carry[0]) + carry.Substring(1);
            return where + " · " + carry;
        }

        void LateUpdate()
        {
            if (Game.I == null) return;
            UpdateBubbles();
            UpdateWorldTags();
            UpdateGuide();
        }

        // ------------------------------------------------------------------ toast, pops, bubbles
        void ShowToast(string text) { _toast.text = text; _toastTimer = 3.5f; _toastGroup.alpha = 1f; }

        bool ToLocal(Vector3 world, out Vector2 local)
        {
            local = default;
            var cam = Camera.main;
            if (cam == null) return false;
            var sp = cam.WorldToScreenPoint(world);
            return RectTransformUtility.ScreenPointToLocalPointInRectangle(Root, sp, null, out local);
        }

        /// <summary>Coin pops are gold pills ("+340"), everything else is a coloured label; both rise and fade.</summary>
        void SpawnPop(Vector3 world, string text, Color color)
        {
            if (!ToLocal(world, out var local)) return;
            bool coins = color == Palette.Gold;
            var bg = UIFactory.Panel(_popLayer, "Pop", coins ? Palette.Gold : Palette.Glass, "pill");
            bg.raycastTarget = false;
            bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            bg.rectTransform.sizeDelta = new Vector2(Mathf.Max(110, 17 * text.Length + (coins ? 76 : 40)), 54);
            bg.rectTransform.anchoredPosition = local;
            float left = 20;
            if (coins)
            {
                UIFactory.Picture(bg.transform, "Coin", UIFactory.Icon("coin"), Color.white).rectTransform.Box(0f, 0.5f, 14, 0, 34, 34);
                left = 54;
            }
            var t = UIFactory.Label(bg.transform, "Text", text, 26, coins ? Palette.Ink : Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
            t.rectTransform.Place(0, 0, 1, 1, left, 0, 16, 0);
            var group = bg.gameObject.AddComponent<CanvasGroup>();
            StartCoroutine(Rise(bg.rectTransform, group));
        }

        System.Collections.IEnumerator Rise(RectTransform rt, CanvasGroup g)
        {
            for (float k = 0; k < 1.3f; k += Time.unscaledDeltaTime)
            {
                if (rt == null) yield break;
                rt.anchoredPosition += new Vector2(0, 80f * Time.unscaledDeltaTime);
                g.alpha = Mathf.Clamp01((1.3f - k) * 1.5f);
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
        }

        // Day 24: bubble texts are asked for ten times a second (positions still follow the camera every frame),
        // and the station list is copied into one reused list instead of a new one per frame.
        readonly List<Station> _stationsCopy = new List<Station>();
        readonly Dictionary<Station, string> _bubbleText = new Dictionary<Station, string>();
        float _bubbleNext;

        void UpdateBubbles()
        {
            bool refresh = Time.unscaledTime >= _bubbleNext;
            if (refresh)
            {
                _bubbleNext = Time.unscaledTime + TextEvery;
                // stations that are gone (swept litter): drop their bubble
                _stationsCopy.Clear();
                foreach (var key in _bubbles.Keys) if (key == null) _stationsCopy.Add(key);
                foreach (var key in _stationsCopy) { if (_bubbles[key].rt != null) Destroy(_bubbles[key].rt.gameObject); _bubbles.Remove(key); _bubbleText.Remove(key); }
            }
            _stationsCopy.Clear(); _stationsCopy.AddRange(Station.All);
            foreach (var st in _stationsCopy)
            {
                if (refresh || !_bubbleText.ContainsKey(st))
                {
                    string fresh = st.Locked ? null : st.Bubble();   // closed Hall II: silent
                    if (GuideFocus.On && !GuideFocus.Allows(st) && st != GuideFocus.Target) fresh = null;   // guide: only what she shows
                    if (st is BenchStation bs && BenchCardShown(bs)) fresh = null;   // the case card replaces the bubble
                    _bubbleText[st] = fresh;
                }
                string text = _bubbleText[st];
                if (!_bubbles.TryGetValue(st, out var b))
                {
                    var bg = UIFactory.Panel(_bubbleLayer, "Bubble", st.BubbleColor, "pill");
                    bg.raycastTarget = false;
                    bg.rectTransform.anchorMin = bg.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                    var tx = UIFactory.Label(bg.transform, "Text", "", 21, Color.white, UIFactory.Heading, TextAnchor.MiddleCenter);
                    tx.rectTransform.Place(0, 0, 1, 1);
                    b = (bg.rectTransform, bg, tx);
                    _bubbles[st] = b;
                }
                Vector2 local = default;
                bool show = text != null && ToLocal(st.Top, out local);
                b.rt.gameObject.SetActive(show);
                if (!show) continue;
                b.rt.anchoredPosition = local + new Vector2(0, Mathf.Sin(Time.time * 3f) * 3f);
                if (!refresh && b.text.text.Length > 0) continue;   // a new bubble is filled at once
                b.rt.sizeDelta = new Vector2(Mathf.Max(60, 12 * text.Length + 36), 44);
                var bc = st.BubbleColor; b.bg.color = new Color(bc.r, bc.g, bc.b, 0.94f);
                b.text.color = bc == Palette.Gold ? Palette.Ink : Color.white;
                b.text.text = text;
            }
        }

        /// <summary>The case card shows above the bench whose case is open-able or in progress.</summary>
        static bool BenchCardShown(BenchStation b)
        {
            var g = Game.I;
            if (g.ActiveCase == null || g.Save.waiting.Count > 0 || !g.CaseOpenable) return false;
            if (b.benchIndex == 1 && !g.ActiveCase.IsTwin) return false;
            return b.benchIndex == 0 || g.Has("bench2");
        }

        int _carryKey = -1;
        (CaseDef, int, int) _cardKey;

        void UpdateWorldTags()
        {
            var g = Game.I;
            // Shards in hand above the robot ("4 / 10")
            var p = PlayerController.I;
            Vector2 at = default;
            bool carry = p != null && g.Carried > 0 && ToLocal(p.transform.position + new Vector3(0, 0.95f, 0), out at);
            _carryTag.rt.gameObject.SetActive(carry);
            if (carry)
            {
                _carryTag.rt.anchoredPosition = at;
                int key = g.Carried * 1000 + g.Capacity;
                if (key != _carryKey) { _carryKey = key; _carryTag.text.text = $"{g.Carried} / {g.Capacity}"; }   // only when it changes
                _carryTag.text.color = g.Save.carriedDirty > 0 ? new Color(0.93f, 0.78f, 0.6f) : Color.white;   // muddy until washed
            }

            // Case card above the first bench that shows it (a plain loop: this runs every frame)
            BenchStation bench = null;
            foreach (var s in Station.All)
                if (s is BenchStation b && BenchCardShown(b) && (bench == null || b.benchIndex < bench.benchIndex)) bench = b;
            Vector2 bl = default;
            bool card = bench != null && ToLocal(bench.Top + new Vector3(0, 0.15f, 0), out bl);
            _benchCard.rt.gameObject.SetActive(card);
            if (!card) return;
            _benchCard.rt.anchoredPosition = bl;
            var c = g.ActiveCase;
            int total = c.IsTwin ? c.Benches[bench.benchIndex].Slots.Count : c.SlotCount;
            int filled = g.ActiveState.FilledCount;
            if (c.IsTwin) { filled = 0; foreach (var sl in c.Benches[bench.benchIndex].Slots) if (g.ActiveState.IsFilled(bench.benchIndex, sl.Id)) filled++; }
            // the texts only when something changed (Day 24)
            var cardKey = (c, bench.benchIndex, filled);
            if (cardKey.Equals(_cardKey)) return;
            _cardKey = cardKey;
            _benchCard.title.text = c.IsTwin ? c.Benches[bench.benchIndex].Name : c.Name;
            _benchCard.caption.text = $"{filled} of {total} slots filled";
            for (int i = 0; i < _benchCard.segments.Length; i++)
            {
                _benchCard.segments[i].gameObject.SetActive(i < total);
                _benchCard.segments[i].color = i < filled ? Palette.Teal : Palette.Line;
            }
        }
    }
}
