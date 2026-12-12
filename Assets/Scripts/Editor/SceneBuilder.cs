// Assets/Scripts/Editor/SceneBuilder.cs
// Builds Assets/Scenes/Hall_Egypt.unity from Assets/Resources/Halls/hall_egypt.txt:
// floor, back walls, every prop and station, colliders, lights, the player, staff, visitors,
// camera and the systems object. Re-run it any time you change the layout or add art: it rebuilds
// the scene from scratch, so never hand-edit objects inside "Hall" (your changes would be lost).
using System.Collections.Generic;
using System.IO;
using System.Linq;
using RL.Core;
using RL.Presentation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace RL.EditorTools
{
    public static class SceneBuilder
    {
        const string Kenney = "Assets/Art/Kenney";
        const string OwnProps = "Assets/Art/Sprites/Props";
        const string RenderedProps = "Assets/Art/Sprites/Rendered";   // Tools/art/render_props.py output
        const string OwnChars = "Assets/Art/Sprites/Characters";
        // Kenney placeholder person: our direction index (E, NE, N, NW, W, SW, S, SE) -> Kenney file index.
        // If the person faces the wrong way while walking, swap numbers here and rebuild the scene.
        static readonly int[] KenneyDir = { 5, 6, 7, 0, 1, 2, 3, 4 };
        const float KenneyFeet = -0.215f; // Kenney's person stands 55 px above the image bottom

        public static void Build(string scenePath)
        {
            var layoutAsset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Halls/hall_egypt.txt");
            if (layoutAsset == null) { Debug.LogError("Missing Assets/Resources/Halls/hall_egypt.txt"); return; }
            var L = HallLayout.Parse(layoutAsset.text);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var hall = new GameObject("Hall").transform;

            // Global light: URP 2D draws sprites black without one.
            var gl = new GameObject("Global Light 2D").AddComponent<Light2D>();
            // Slightly warm and a little dimmed, so torches and braziers read as light sources without turning the hall orange.
            gl.lightType = Light2D.LightType.Global; gl.intensity = 0.88f; gl.color = new Color(1f, 0.95f, 0.88f);
            gl.transform.SetParent(hall);
            hall.gameObject.AddComponent<HallRevival>().globalLight = gl;   // dim and dusty at first, warmer with each display
            AddPostFx(hall);

            BuildFloor(L, hall);
            BuildWalls(L, hall);
            BuildOutside(hall);
            var built = BuildObjects(L, hall);
            AddBoundary(L, hall);

            var systems = new GameObject("Systems");
            systems.AddComponent<Game>();
            systems.AddComponent<AudioManager>();
            // Save a preview of the HUD (and the hidden case sheet) into the scene so the UI is visible
            // in edit mode. Hud.Awake throws it away and rebuilds it at Play.
            systems.AddComponent<Hud>().BuildLayout();

            var player = MakePerson("Player", (3, 6), out var body, out var stack, "maya");
            var rb = player.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            var col = player.AddComponent<CircleCollider2D>(); col.radius = 0.12f;
            var pc = player.AddComponent<PlayerController>(); pc.body = body; pc.stack = stack;
            const string mopSet = OwnChars + "/maya_mop/maya_mop";            // Maya holding the mop (make_people.py)
            if (File.Exists(mopSet + "_front_walk_0.png")) body.mopDirections = new[] { OwnSet(mopSet, "front"), OwnSet(mopSet, "back") };
            AddHighlights(player);

            var cam = new GameObject("Main Camera");
            cam.tag = "MainCamera";
            var c = cam.AddComponent<Camera>();
            var follow = cam.AddComponent<CameraFollow>();
            follow.target = player.transform;
            // Same view in the editor as in play on a landscape screen (CameraFollow.landscapeSize).
            c.orthographic = true; c.orthographicSize = follow.landscapeSize; c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = Palette.Hex("E9D3A6");   // desert haze past the edge of the sand
            c.GetUniversalAdditionalCameraData().renderPostProcessing = true;   // colour grading, bloom, vignette
            cam.transform.position = new Vector3(player.transform.position.x + follow.offset.x, player.transform.position.y + follow.offset.y, -10f);
            cam.AddComponent<AudioListener>();

            // Staff (hidden until hired) and the visitor template.
            // Each person has their own sprite set (Assets/Art/Sprites/Characters/<who>/), so no colour tint.
            // Endless play adds the restorers (one per hall, at its bench) and two cleaners; all hidden until hired.
            var staffList = new[]
            {
                ("Digger", Staff.Role.Digger, (3, 3), "omar", "", 1, Color.white),
                ("Courier", Staff.Role.Courier, (7, 6), "leo", "", 1, Color.white),
                ("Restorer (Hall I)", Staff.Role.Restorer, (7, 2), "base", "restorer1", 1, new Color(1f, 0.96f, 0.88f)),
                ("Restorer (Hall II)", Staff.Role.Restorer, (27, 2), "base", "restorer2", 2, new Color(1f, 0.96f, 0.88f)),
                ("Cleaner 1", Staff.Role.Cleaner, (5, 15), "cleaner", "cleaner1", 1, Color.white),   // own sprites: overalls, cap, mop
                ("Cleaner 2", Staff.Role.Cleaner, (20, 9), "cleaner", "cleaner2", 2, Color.white),
            };
            foreach (var (name, role, cell, who, hire, hallNo, tint) in staffList)
            {
                var go = MakePerson(name, cell, out var b2, out var s2, who);
                b2.GetComponent<SpriteRenderer>().color = tint;      // the shared base figure, told apart by colour
                var w = go.AddComponent<PathWalker>(); w.body = b2; w.speed = 1.5f;
                var st = go.AddComponent<Staff>(); st.role = role; st.walker = w; st.stack = s2; st.hireId = hire; st.hall = hallNo;
            }
            // Sam behind the ticket booth and Dr. Nadia (the curator) beside the upgrades desk: they stand and face the hall.
            // Hire Sam (Staff panel) and he collects the ticket money himself.
            var sam = MakePerson("Sam (ticket clerk)", (1, 6), out _, out _, "sam");
            sam.AddComponent<Staff>().role = Staff.Role.Clerk;
            var litter = new GameObject("Litter").AddComponent<LitterManager>();
            litter.sprites = new[] { "litter_a", "litter_b" }.Select(n => AssetDatabase.LoadAssetAtPath<Sprite>($"{RenderedProps}/{n}.png")).Where(s => s != null).ToArray();
            MakePerson("Dr. Nadia (curator)", (13, 2), out _, out _, "nadia");

            new GameObject("Collectors").AddComponent<CollectorManager>();   // collectors come for finished pieces
            var spawner = new GameObject("Visitors").AddComponent<VisitorSpawner>();
            var looks = new[] { "visitor_a", "visitor_b", "visitor_c", "visitor_d" };
            spawner.templates = new GameObject[looks.Length];
            for (int i = 0; i < looks.Length; i++)
            {
                var template = MakePerson("Visitor Template " + looks[i], (1, 17), out var vb, out _, looks[i]);
                template.AddComponent<PathWalker>().body = vb;
                template.transform.SetParent(spawner.transform);
                template.SetActive(false);
                spawner.templates[i] = template;
            }

            Directory.CreateDirectory(Path.GetDirectoryName(scenePath));
            EditorSceneManager.SaveScene(scene, scenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != scenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log($"Built {scenePath}: {built} objects. Own art not painted yet uses Kenney stand-ins.");
        }

        // ------------------------------------------------------------------ sprites
        /// <summary>Floor and wall sprites: Art:name from the rendered folder, otherwise a Kenney sprite.</summary>
        static Sprite LayoutSprite(string pack, string name, string facing) => pack == "Art"
            ? AssetDatabase.LoadAssetAtPath<Sprite>($"{RenderedProps}/{name}.png") : KenneySprite(pack, name, facing);

        static Sprite KenneySprite(string pack, string name, string facing) =>
            AssetDatabase.LoadAssetAtPath<Sprite>($"{Kenney}/{pack}/Isometric/{name}_{facing}.png");

        // Kenney stand-ins for Own: props you have not painted yet, so the hall never shows orange blocks.
        // Same table as STAND_INS in Tools/art/preview_hall.py. top = height of the prop's top surface
        // in world units at scale 1 (where a pedestal shows its artifact).
        static readonly Dictionary<string, (string pack, string name, string facing, float scale, float top)> StandIns =
            new Dictionary<string, (string, string, string, float, float)>
            {
                ["pedestal"] = ("Dungeon", "stoneColumn", "S", 1f, 0.92f),
                ["ticket_booth"] = ("Library", "longTableDecorated", "S", 1.6f, 0f),
                ["cash_pile"] = ("Dungeon", "chestOpen", "S", 1f, 0f),
                ["palm"] = ("Library", "candleStandDouble", "S", 1f, 0f),
                ["mound"] = ("Dungeon", "woodenPile", "S", 1.2f, 0f),
            };

        /// <summary>The sprite for a legend entry: Kenney sprite, your own art, a Kenney stand-in, or (last resort)
        /// an orange Prototype slab. scale and top are only set for stand-ins.</summary>
        static Sprite PropSprite(LegendEntry e, out bool placeholder, out float scale, out float top)
        {
            placeholder = false; scale = 1f; top = -1f;
            Sprite s = !e.IsOwn ? KenneySprite(e.Pack, e.Sprite, e.Facing)
                : AssetDatabase.LoadAssetAtPath<Sprite>($"{(e.Pack == "Art" ? RenderedProps : OwnProps)}/{e.Sprite}.png");
            if (s != null && e.Pack == "Art" && RenderedTops.TryGetValue(e.Sprite, out var rt)) top = rt;
            if (s != null) return s;
            if (e.IsOwn && StandIns.TryGetValue(e.Sprite, out var si))
            {
                s = KenneySprite(si.pack, si.name, si.facing);
                if (s != null) { scale = si.scale; top = si.top * si.scale; return s; }
            }
            placeholder = true;
            return KenneySprite("Prototype", "slab", "N");
        }

        // Rendered props with a surface an artifact stands on: height of that surface above the pivot, in world units.
        static readonly Dictionary<string, float> RenderedTops = new Dictionary<string, float> { ["plinth"] = 0.73f, ["showcase"] = 0.63f };

        // Props that give off light, and how high above the pivot the flame is (world units).
        static readonly Dictionary<string, float> LightHeights = new Dictionary<string, float>
        {
            ["candleStandDouble"] = 0.6f, ["candleStand"] = 0.6f, ["lamp"] = 1.3f,
            ["candle_stand"] = 0.85f, ["wall_torch"] = 0.8f, ["brazier"] = 0.75f,   // Baked pack (v3)
            ["tour_lantern"] = 1.07f,                                                // the night-tour lantern (stage 3)
        };

        /// <summary>Sprite name without its facing suffix: "wall_torch_N" -> "wall_torch".</summary>
        static string BaseName(Sprite s)
        {
            var n = s.name;
            return n.Length > 2 && n[n.Length - 2] == '_' && "NESW".IndexOf(n[n.Length - 1]) >= 0 ? n.Substring(0, n.Length - 2) : n;
        }

        static bool IsCandle(Sprite s) => s != null && LightHeights.ContainsKey(BaseName(s));

        static SpriteRenderer Renderer(string name, Transform parent, Sprite sprite, string layer, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite; sr.sortingLayerName = layer; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            return sr;
        }

        static Vector3 Bottom(float c, float r) { var p = IsoMath.CellBottom(c, r); return new Vector3(p.X, p.Y, 0f); }
        static Vector3 Center(float c, float r) { var p = IsoMath.CellCenter(c, r); return new Vector3(p.X, p.Y, 0f); }

        // ------------------------------------------------------------------ floor and walls
        static void BuildFloor(HallLayout L, Transform hall)
        {
            var root = new GameObject("Floor").transform; root.SetParent(hall);
            for (int r = 0; r < L.Height; r++)
                for (int c = 0; c < L.Width; c++)
                {
                    if (!L.HasFloor(c, r)) continue;     // the desert between the halls
                    var (pack, name, tint) = L.Tiles[L.Floor[c, r]];
                    var sr = Renderer($"floor_{c}_{r}", root, LayoutSprite(pack, name, "N"), "Floor", Bottom(c, r));
                    sr.color = Palette.Hex(tint);
                    sr.sortingOrder = -(c + r); // back tiles first
                }
        }

        static void BuildWalls(HallLayout L, Transform hall)
        {
            var root = new GameObject("Walls").transform; root.SetParent(hall);
            var (rp, rn, rf) = L.Walls["right"];
            var (lp, ln, lf) = L.Walls["left"];
            // back-right wall behind both halls (row -1); back-left wall only along Hall I (Hall II has a colonnade)
            for (int c = 0; c < L.Width; c++)
                if (L.HasFloor(c, 0)) Renderer($"wall_right_{c}", root, LayoutSprite(rp, rn, rf), "World", Bottom(c, -1));
            for (int r = 0; r < L.Height; r++)
                if (L.HasFloor(0, r)) Renderer($"wall_left_{r}", root, LayoutSprite(lp, ln, lf), "World", Bottom(-1, r));
        }

        /// <summary>The desert around the museum (Assets/Resources/Halls/outside_egypt.txt, written by
        /// Tools/art/make_outside.py): sand, a path out of the entrance, oasis grass, palms, cacti and rocks.
        /// Scenery only: the hall's edge collider keeps everyone inside.</summary>
        static void BuildOutside(Transform hall)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Resources/Halls/outside_egypt.txt");
            if (asset == null) return;
            var root = new GameObject("Outside").transform; root.SetParent(hall);
            var ground = new GameObject("Ground").transform; ground.SetParent(root);
            var props = new GameObject("Plants and rocks").transform; props.SetParent(root);
            var cache = new Dictionary<string, Sprite>();
            Sprite Get(string n) => cache.TryGetValue(n, out var sp) ? sp : cache[n] = AssetDatabase.LoadAssetAtPath<Sprite>($"{RenderedProps}/{n}.png");
            string section = null;
            foreach (var raw in asset.text.Split('\n'))
            {
                var line = raw.Split('#')[0].Trim();
                if (line.Length == 0) continue;
                if (line.StartsWith("[")) { section = line.Trim('[', ']'); continue; }
                var p = line.Split(' ');
                if (p.Length < 3 || !int.TryParse(p[0], out int c) || !int.TryParse(p[1], out int r)) continue;
                var sprite = Get(p[2]);
                if (sprite == null) continue;
                if (section == "ground")
                {
                    var sr = Renderer($"{p[2]}_{c}_{r}", ground, sprite, "Floor", Bottom(c, r));
                    sr.sortingOrder = -1000 - (c + r);   // below every hall floor tile, so the hall reads as a raised slab
                }
                else Renderer($"{p[2]}_{c}_{r}", props, sprite, "World", Bottom(c, r));
            }
        }

        /// <summary>One closed edge collider around every cell that has floor (both halls and the corridor), traced
        /// cell side by cell side and then straightened, so nobody walks out into the desert.</summary>
        static void AddBoundary(HallLayout L, Transform hall)
        {
            // corner (x, y) = the top-left corner of cell (x, y); each outer cell side, going clockwise round the floor
            var next = new Dictionary<(int, int), (int, int)>();
            for (int r = 0; r < L.Height; r++)
                for (int c = 0; c < L.Width; c++)
                {
                    if (!L.HasFloor(c, r)) continue;
                    if (!L.HasFloor(c, r - 1)) next[(c, r)] = (c + 1, r);
                    if (!L.HasFloor(c + 1, r)) next[(c + 1, r)] = (c + 1, r + 1);
                    if (!L.HasFloor(c, r + 1)) next[(c + 1, r + 1)] = (c, r + 1);
                    if (!L.HasFloor(c - 1, r)) next[(c, r + 1)] = (c, r);
                }
            var start = next.Keys.OrderBy(k => k.Item2).ThenBy(k => k.Item1).First();
            var loop = new List<(int x, int y)> { start };
            for (var at = next[start]; at != start; at = next[at]) loop.Add(at);
            // keep only the corners where the outline turns
            var corners = loop.Where((p, i) =>
            {
                var a = loop[(i + loop.Count - 1) % loop.Count]; var b = loop[(i + 1) % loop.Count];
                return (p.x - a.x) * (b.y - p.y) - (p.y - a.y) * (b.x - p.x) != 0;
            }).ToList();
            corners.Add(corners[0]);
            var edge = hall.gameObject.AddComponent<EdgeCollider2D>();
            edge.points = corners.Select(p => (Vector2)Center(p.x - 0.5f, p.y - 0.5f)).ToArray();
        }

        // ------------------------------------------------------------------ objects and stations
        static int BuildObjects(HallLayout L, Transform hall)
        {
            var root = new GameObject("Objects").transform; root.SetParent(hall);
            int count = 0;
            var displayIndex = new Dictionary<string, int>();   // next index per kind of display (pedestal, plinth, showcase)
            BoothStation booth = null; SpriteRenderer cash = null, boothSprite = null;
            foreach (var o in L.Objects.OrderBy(x => x.R).ThenBy(x => x.C))
            {
                var e = o.Entry;
                var go = new GameObject($"{e.Role}_{o.C}_{o.R}");
                go.transform.SetParent(root);
                go.transform.position = Bottom(o.FrontC, o.FrontR);
                var renderers = new List<SpriteRenderer>();
                var sprite = PropSprite(e, out bool placeholder, out float scale, out float top);
                if (e.IsOwn || placeholder)
                {
                    var sr = Renderer("Sprite", go.transform, sprite, "World", go.transform.position);
                    sr.transform.localScale = Vector3.one * scale;   // pivot is bottom centre, so the prop stays on its cell
                    if (placeholder) sr.color = new Color(1f, 0.75f, 0.4f);
                    renderers.Add(sr);
                }
                else
                    for (int dr = 0; dr < e.H; dr++)
                        for (int dc = 0; dc < e.W; dc++)
                            renderers.Add(Renderer($"Sprite_{dc}_{dr}", go.transform, sprite, "World", Bottom(o.C + dc, o.R + dr)));
                if (!e.IsBlocking) foreach (var sr in renderers) { sr.sortingLayerName = "Floor"; sr.sortingOrder = 100; }
                // the booth's canopy overhangs its tiles; the sign gets only a sliver (wider closed the path beside it: guide bot)
                if (e.IsBlocking) AddFootprint(go, o, e.Role == "booth" ? 0.3f : e.Role == "sign" ? 0.08f : 0f);
                if (IsCandle(sprite)) AddCandleLight(go.transform, LightHeights[BaseName(sprite)]);
                AddRevival(go, o, root);
                count++;

                switch (e.Role)
                {
                    case "crate": AddStation<CrateStation>(go, o); break;
                    case "dig_site": AddStation<DigStation>(go, o).reach = 1.1f; break;   // Hall II stage 3: the yard
                    case "basin": AddStation<BasinStation>(go, o); break;
                    case "tour": AddStation<TourStation>(go, o); break;
                    case "bench":
                    case "bench2":
                        var b = AddStation<BenchStation>(go, o);
                        b.benchIndex = e.Role == "bench" ? 0 : 1; b.sprites = renderers.ToArray(); b.reach = 1.1f;
                        break;
                    case "desk": AddStation<DeskStation>(go, o).reach = 1.1f; break;
                    case "gate": go.AddComponent<HallGate>(); break;      // the corridor to Hall II
                    case "booth": booth = AddStation<BoothStation>(go, o); booth.reach = 1.5f; boothSprite = renderers[0]; break;   // a bigger footprint (canopy): a bigger reach
                    case "cash":
                        cash = renderers[0];
                        if (boothSprite != null) PutOnCounter(go, cash, boothSprite);   // the coins lie on the booth, not on the floor
                        break;
                    case "shelf": AddStation<StoreroomStation>(go, o).reach = 1.1f; break;   // the storeroom (collectors' pieces)
                    case "counter": AddStation<CounterStation>(go, o).reach = 1.2f; break;   // where a collector waits
                    case "mop": AddStation<MopStation>(go, o); break;                         // the mop bucket: clean dirty floor
                    case "pedestal":
                    case "cabinet":
                    case "plinth":       // Hall II
                    case "showcase":
                        var p = AddStation<PedestalStation>(go, o);
                        p.cabinet = e.Role == "cabinet";
                        p.group = e.Role;
                        displayIndex.TryGetValue(e.Role, out int di);
                        p.index = p.cabinet ? 0 : di;
                        displayIndex[e.Role] = di + 1;
                        DecoratePedestal(p, placeholder, top);
                        break;
                }
            }
            if (booth != null) booth.cashPile = cash;
            AddRubble(L, root);
            return count;
        }

        // ------------------------------------------------------------------ hall revival (Day 23)
        const int LabRows = 5;   // rows 0-4 are the lab behind the wall: always furnished
        const int HallIWidth = 14;   // columns 0-13 are Hall I; the corridor and Hall II are never dressed down

        /// <summary>Which pieces of the museum hall return at which revival stage (artifacts on display).
        /// Stations, columns, pedestals and the sign are always there.</summary>
        static (RevivalItem.Kind kind, int stage)? RevivalFor(string role, int col, int row)
        {
            if (row < LabRows || col >= HallIWidth) return null;
            switch (role)
            {
                case "carpet": case "runner": case "carpet_desk": return (RevivalItem.Kind.Appear, 1);
                case "banner": return (RevivalItem.Kind.Appear, 2);
                case "torch": return (RevivalItem.Kind.Light, 2);
                case "palm": case "seat": return (RevivalItem.Kind.Appear, 3);
                case "brazier": return (RevivalItem.Kind.Light, 4);
                case "relic": return (RevivalItem.Kind.Appear, 5);
                case "obelisk": return (RevivalItem.Kind.Appear, 6);
                case "decor": return (RevivalItem.Kind.Appear, 7);
                default: return null;
            }
        }

        static Sprite RubbleSprite(int i) => KenneySprite("Baked", i % 3 == 0 ? "rubble" : i % 3 == 1 ? "rocks" : "pot_shards", i % 2 == 0 ? "S" : "E");

        static void AddRevival(GameObject go, HallObject o, Transform root)
        {
            var r = RevivalFor(o.Entry.Role, o.C, o.R);
            if (r == null) return;
            var item = go.AddComponent<RevivalItem>();
            item.kind = r.Value.kind; item.stage = r.Value.stage;
            // a blocking piece leaves a pile of dusty rubble in its spot until it returns, so its cell never looks
            // empty while it is still solid. Saved inactive: edit mode shows the finished hall.
            if (item.kind == RevivalItem.Kind.Appear && o.Entry.IsBlocking)
            {
                var sr = Renderer($"Rubble ({o.Entry.Role})", root, RubbleSprite(o.C + o.R), "World", Bottom(o.FrontC, o.FrontR));
                sr.color = new Color(0.86f, 0.8f, 0.72f);
                item.standIn = sr.gameObject;
                sr.gameObject.SetActive(false);
            }
        }

        /// <summary>Loose rubble on the hall floor, along the walls and furniture where people rarely walk; some is
        /// cleared with every display. Saved active (it is part of the hall until play says otherwise).</summary>
        static void AddRubble(HallLayout L, Transform root)
        {
            var w = L.Walkable(includeLocked: true);
            var parent = new GameObject("Rubble").transform; parent.SetParent(root);
            var rnd = new System.Random(23);
            var cells = new List<(int c, int r)>();
            for (int r = LabRows + 1; r < L.Height; r++)
                for (int c = 4; c < HallIWidth; c++)
                {
                    if (!w[c, r] || r == 9 || (c == HallIWidth - 1 && (r == 10 || r == 11))) continue;   // the main runner, the corridor door
                    bool byWall = c == HallIWidth - 1 || r == L.Height - 1 || !w[c - 1, r] || !w[c, r - 1] || !w[c + 1, r];
                    if (byWall) cells.Add((c, r));
                }
            int i = 0;
            foreach (var (c, r) in cells.OrderBy(_ => rnd.Next()).Take(14))
            {
                var sr = Renderer($"Rubble_{c}_{r}", parent, RubbleSprite(i), "World", Bottom(c, r));
                sr.color = new Color(0.86f, 0.8f, 0.72f);
                sr.transform.localScale = Vector3.one * 0.75f;
                var item = sr.gameObject.AddComponent<RevivalItem>();
                item.kind = RevivalItem.Kind.Clear; item.stage = 1 + i % 7;    // two piles cleared per display
                i++;
            }
        }

        static T AddStation<T>(GameObject go, HallObject o) where T : Station
        {
            var s = go.AddComponent<T>();
            s.c = o.C; s.r = o.R; s.w = o.Entry.W; s.h = o.Entry.H;
            s.hall = o.C >= HallIWidth ? 2 : 1;
            AddMarker(go.transform, o);
            return s;
        }

        // Floor marker colour per station type, so every usable thing stands out from the floor.
        static Color MarkerColor(string role)
        {
            switch (role)
            {
                case "crate": return new Color(1f, 0.55f, 0.15f, 0.95f);       // orange: pick up shards
                case "dig_site": return new Color(1f, 0.55f, 0.15f, 0.95f);    // orange too: shards come from here
                case "basin": return new Color(0.3f, 0.7f, 1f, 0.95f);         // blue: wash
                case "tour": return new Color(0.7f, 0.5f, 1f, 0.95f);          // purple: the night tour
                case "bench": return new Color(0.15f, 0.85f, 0.8f, 0.95f);     // teal: restore
                case "bench2": return new Color(0.15f, 0.85f, 0.8f, 0.45f);    // teal, faint until bought
                case "desk": return new Color(0.7f, 0.5f, 1f, 0.95f);          // purple: upgrades
                case "booth": return new Color(0.35f, 0.9f, 0.4f, 0.95f);      // green: money
                case "counter": return new Color(0.35f, 0.9f, 0.4f, 0.95f);    // green too: collectors pay here
                case "shelf": return new Color(0.15f, 0.85f, 0.8f, 0.95f);     // teal: the storeroom
                case "mop": return new Color(0.3f, 0.7f, 1f, 0.95f);           // blue: cleaning, like the basin
                default: return new Color(1f, 0.82f, 0.3f, 0.95f);             // gold: pedestals and cabinet
            }
        }

        /// <summary>Coloured outline on the floor under a station's footprint (Assets/Art/Markers, made by
        /// Tools/art/make_markers.py). Drawn above floor and carpets, below props and people.</summary>
        static void AddMarker(Transform station, HallObject o)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/Art/Markers/pad_{o.Entry.W}x{o.Entry.H}.png");
            if (sprite == null) { Debug.LogWarning($"No marker for {o.Entry.W}x{o.Entry.H}: run Tools/art/make_markers.py"); return; }
            var p = Center(o.C + (o.Entry.W - 1) * 0.5f, o.R + (o.Entry.H - 1) * 0.5f);
            var sr = Renderer("Marker", station, sprite, "Floor", p);
            sr.color = MarkerColor(o.Entry.Role);
            sr.sortingOrder = 101;
        }

        /// <summary>The ticket money pile on the booth's counter (playtest: on the floor it lay in the walkway).
        /// A sorting group just in front of the booth keeps it drawn over the counter but under people in front.</summary>
        static void PutOnCounter(GameObject go, SpriteRenderer coins, SpriteRenderer booth)
        {
            var b = booth.bounds;
            go.transform.position = booth.transform.position + new Vector3(0f, -0.02f, 0f);
            var group = go.AddComponent<SortingGroup>();
            group.sortingLayerName = "World";
            coins.sortingLayerName = "World"; coins.sortingOrder = 0;
            coins.transform.position = new Vector3(b.center.x - 0.06f, b.min.y + b.size.y * 0.4f, 0f);   // the table top (40% up the sprite)
            coins.transform.localScale = coins.transform.localScale * 0.8f;
        }

        /// <summary>Blocks walking over the object's tiles; margin (in tiles) grows it for props wider than their tiles.</summary>
        static void AddFootprint(GameObject go, HallObject o, float margin = 0f)
        {
            float c0 = o.C - 0.5f - margin, r0 = o.R - 0.5f - margin, c1 = o.C + o.Entry.W - 0.5f + margin, r1 = o.R + o.Entry.H - 0.5f + margin;
            var pts = new[] { Center(c0, r0), Center(c1, r0), Center(c1, r1), Center(c0, r1) };
            var poly = go.AddComponent<PolygonCollider2D>();
            poly.points = pts.Select(v => (Vector2)(v - go.transform.position)).ToArray();
        }

        static void DecoratePedestal(PedestalStation p, bool placeholder, float standInTop)
        {
            var t = p.transform;
            var glow = Renderer("Glow", t, Resources.Load<Sprite>("UI/joy_base"), "Floor", t.position + new Vector3(0, 0.25f, 0));
            glow.transform.localScale = new Vector3(0.45f, 0.22f, 1f);
            glow.sortingOrder = 101; glow.enabled = false;
            p.glow = glow;
            // top = height of the surface the artifact stands on: the pedestal's top, or the middle board of the
            // arched cabinet shelf (measured on the Baked sprites).
            float top = standInTop >= 0f ? standInTop : p.cabinet ? 0.58f : placeholder ? 0.12f : 0.45f;
            float scale = p.cabinet ? 0.6f : 0.9f;
            // Artifact sprites stand 0.25 units above their pivot (cell centre above the cell's bottom corner,
            // Tools/art/artifacts_spec.txt), so lower the sprite by that much to put its foot on the surface.
            var art = Renderer("Artifact", t, null, "World", t.position + new Vector3(0, top - 0.25f * scale, 0));
            art.transform.localScale = Vector3.one * scale;
            art.sortingOrder = 5;
            p.artifact = art;
            var lightGo = new GameObject("Spot");
            lightGo.transform.SetParent(t, false);
            lightGo.transform.position = t.position + new Vector3(0, top + 0.3f, 0);
            var l = lightGo.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.pointLightOuterRadius = 1.4f; l.pointLightInnerRadius = 0.2f;
            l.intensity = 0.9f; l.color = new Color(1f, 0.88f, 0.65f);
            l.enabled = false;
            p.spot = l;
        }

        // ------------------------------------------------------------------ light and colour
        /// <summary>Warm flickering-free glow around a candle stand.</summary>
        static void AddCandleLight(Transform parent, float height)
        {
            var go = new GameObject("Candle Light");
            go.transform.SetParent(parent, false);
            go.transform.position = parent.position + new Vector3(0f, height, 0f);
            var l = go.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.pointLightInnerRadius = 0.15f; l.pointLightOuterRadius = 1.8f;
            l.intensity = 0.55f; l.color = new Color(1f, 0.8f, 0.55f);
        }

        const string PostFxPath = "Assets/Settings/HallPostFx.asset";

        static T FxComponent<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var c)) return c;
            c = profile.Add<T>(true);
            AssetDatabase.AddObjectToAsset(c, profile);
            return c;
        }

        /// <summary>Global post-processing for the clean modern look: a touch of contrast, faint bloom, very light vignette.
        /// The profile is an asset (Assets/Settings/HallPostFx); rebuilding the scene resets it to these values.</summary>
        static void AddPostFx(Transform hall)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostFxPath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostFxPath);
            }
            var ca = FxComponent<ColorAdjustments>(profile);
            ca.contrast.Override(6f); ca.saturation.Override(4f); ca.postExposure.Override(0.1f);
            var bloom = FxComponent<Bloom>(profile);
            bloom.threshold.Override(1.1f); bloom.intensity.Override(0.15f); bloom.scatter.Override(0.6f);
            var vig = FxComponent<Vignette>(profile);
            vig.intensity.Override(0.12f); vig.smoothness.Override(0.5f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            var go = new GameObject("Post FX");
            go.transform.SetParent(hall);
            var v = go.AddComponent<Volume>();
            v.isGlobal = true; v.sharedProfile = profile;
        }

        // ------------------------------------------------------------------ player and station highlights
        /// <summary>A teal ring and a soft light on the player, and a gold ring under the station you can use.</summary>
        static void AddHighlights(GameObject player)
        {
            var ringSprite = Resources.Load<Sprite>("UI/joy_base");
            var root = new GameObject("Highlights").transform;
            var ring = Renderer("Player Ring", root, ringSprite, "Floor", player.transform.position);
            ring.color = new Color(0.25f, 0.9f, 0.85f, 0.9f); ring.sortingOrder = 104;
            ring.transform.localScale = new Vector3(0.42f, 0.21f, 1f);
            var focus = Renderer("Focus Ring", root, ringSprite, "Floor", player.transform.position);
            focus.color = new Color(1f, 0.8f, 0.25f, 0.95f); focus.sortingOrder = 103; focus.enabled = false;

            var lightGo = new GameObject("Player Light");
            lightGo.transform.SetParent(player.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            var l = lightGo.AddComponent<Light2D>();
            l.lightType = Light2D.LightType.Point;
            l.pointLightInnerRadius = 0.1f; l.pointLightOuterRadius = 1.3f;
            l.intensity = 0.45f; l.color = new Color(0.85f, 1f, 0.97f);

            var h = player.AddComponent<PlayerHighlight>();
            h.ring = ring; h.focus = focus;
        }

        // ------------------------------------------------------------------ people
        static GameObject MakePerson(string name, (int c, int r) cell, out CharacterSprite body, out CarryStack stack, string who = "base")
        {
            var go = new GameObject(name);
            go.transform.position = Center(cell.c, cell.r);
            var group = go.AddComponent<SortingGroup>();
            group.sortingLayerName = "World";
            var bodyGo = new GameObject("Body");
            bodyGo.transform.SetParent(go.transform, false);
            var sr = bodyGo.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "World"; sr.spriteSortPoint = SpriteSortPoint.Pivot;
            body = bodyGo.AddComponent<CharacterSprite>();
            bool own = AssignFrames(body, who);
            bodyGo.transform.localPosition = new Vector3(0f, own ? 0f : KenneyFeet, 0f);
            sr.sprite = body.directions.Length > 0 && body.directions[0].idle.Length > 0 ? body.directions[0].idle[0] : null;
            var stackGo = new GameObject("Stack");
            stackGo.transform.SetParent(go.transform, false);
            stack = stackGo.AddComponent<CarryStack>();
            stack.chip = Resources.Load<Sprite>("Shards/chip");
            return go;
        }

        /// <summary>The person's own frames (Assets/Art/Sprites/Characters/&lt;who&gt;/&lt;who&gt;_front_walk_0.png ...),
        /// else the shared base_* figure, else Kenney's 8-direction placeholder person. Returns true for own art.</summary>
        static bool AssignFrames(CharacterSprite body, string who)
        {
            string prefix = File.Exists($"{OwnChars}/{who}/{who}_front_walk_0.png") ? $"{OwnChars}/{who}/{who}"
                          : File.Exists($"{OwnChars}/base_front_walk_0.png") ? $"{OwnChars}/base" : null;
            if (prefix != null)
            {
                body.directions = new[] { OwnSet(prefix, "front"), OwnSet(prefix, "back") };
                body.fps = 8f;
                return true;
            }
            body.directions = new DirectionFrames[8];
            for (int d = 0; d < 8; d++)
            {
                int k = KenneyDir[d];
                body.directions[d] = new DirectionFrames
                {
                    idle = Frames($"{Kenney}/Prototype/Characters/Human/Human_{k}_Idle", 1),
                    walk = Frames($"{Kenney}/Prototype/Characters/Human/Human_{k}_Run", 10),
                    carry = new Sprite[0]
                };
            }
            body.fps = 14f; body.bob = 0f;
            return false;
        }

        static DirectionFrames OwnSet(string prefix, string facing) => new DirectionFrames
        {
            idle = Frames($"{prefix}_{facing}_idle_", 1),
            walk = Frames($"{prefix}_{facing}_walk_", 4),
            carry = Frames($"{prefix}_{facing}_carry_", 4),
        };

        static Sprite[] Frames(string prefix, int max)
        {
            var list = new List<Sprite>();
            for (int i = 0; i < max; i++)
            {
                var s = AssetDatabase.LoadAssetAtPath<Sprite>(prefix + i + ".png");
                if (s != null) list.Add(s);
            }
            return list.ToArray();
        }
    }
}
