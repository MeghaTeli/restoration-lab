#!/usr/bin/env python3
"""Build the Restoration Lab sprite pack: renders every prop for Hall I in 4 facings
with bake_sprites.py and writes them in the game's folder layout.

    python make_sprite_pack.py <folder with the unzipped asset packs> <output folder>

Output:
  Assets/Art/Kenney/Baked/Isometric/<name>_<N|E|S|W>.png   1x1 props (use as Baked:<name>)
  Assets/Art/Sprites/Props/<name>.png (+ _E/_S/_W)          multi-cell props (use as Own:<name>)
  sprite_catalog.txt                                        name, footprint, legend line to paste
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bake_sprites as B

SRC = sys.argv[1] if len(sys.argv) > 1 else "/home/claude/x"
OUT = sys.argv[2] if len(sys.argv) > 2 else "/home/claude/work/pack"
MK = os.path.join(SRC, "fantasy_props_megakitstandard/Exports/OBJ")
MK_TEX = os.path.join(SRC, "Fantasy_Props_MegaKit_Standard_/Textures")
GY = os.path.join(SRC, "ab9ef3f0-kenney_graveyard-kit_5.0/Models/OBJ format")
FT = os.path.join(SRC, "765bb453-kenney_fantasy-town-kit_2.0/Models/OBJ format")
NK = os.path.join(SRC, "39b21bb7-kenney_nature-kit/Models/OBJ format")
FONT_DIR = os.path.join(SRC, "9e8b7884-Barlow_CondensedFredokaIBM_Plex_MonoLoraNunito")
MKS = 1 / 1.5            # MegaKit is in metres: one cell = 1.5 m

GOLD, RED, RED_D = (214, 168, 74), (150, 36, 32), (104, 22, 22)
SAND = (1.04, 0.88, 0.66)


# ---------------------------------------------------------------- textures
def font(size, bold=True):
    for p in ("Lora/static/Lora-Bold.ttf", "Lora/Lora-VariableFont_wght.ttf"):
        f = os.path.join(FONT_DIR, p)
        if os.path.exists(f): return ImageFont.truetype(f, size)
    return ImageFont.load_default()


def eye_of_horus(d, cx, cy, s, colr, w=None):
    """Simple Eye of Horus (wedjat) drawn with strokes, centred on (cx, cy), width ~ 2s."""
    w = w or max(2, int(s * 0.12))
    d.arc((cx - s, cy - s * 0.95, cx + s, cy + s * 0.55), 200, 340, fill=colr, width=w)       # upper lid
    d.arc((cx - s, cy - s * 0.55, cx + s, cy + s * 0.75), 20, 160, fill=colr, width=w)        # lower lid
    r = s * 0.28; d.ellipse((cx - r, cy - r * 0.9, cx + r, cy + r * 1.1), fill=colr)          # pupil
    d.line((cx - s * 0.95, cy - s * 0.75, cx + s * 1.05, cy - s * 0.8), fill=colr, width=w)   # brow
    d.line((cx + s * 0.95, cy - s * 0.12, cx + s * 1.5, cy - s * 0.12), fill=colr, width=w)   # tail
    d.line((cx - s * 0.1, cy + s * 0.45, cx - s * 0.25, cy + s * 1.2), fill=colr, width=w)    # teardrop
    d.arc((cx - s * 0.2, cy + s * 0.6, cx + s * 0.75, cy + s * 1.45), 90, 330, fill=colr, width=w)  # spiral


def carpet_tex(kind):
    S = 256; im = Image.new("RGB", (S, S), RED); d = ImageDraw.Draw(im)
    # long sides run along v (the runner direction); border on u = 0 and u = 1
    for x0 in (10, S - 30):
        d.rectangle((x0, 0, x0 + 20, S), fill=GOLD); d.rectangle((x0 + 6, 0, x0 + 14, S), fill=RED_D)
    for y in range(0, S, 32):
        d.polygon([(S / 2, y + 6), (S / 2 + 10, y + 16), (S / 2, y + 26), (S / 2 - 10, y + 16)], fill=RED_D)
    if kind == "eye":
        d.rectangle((44, 44, S - 44, S - 44), fill=RED_D)
        d.rectangle((50, 50, S - 50, S - 50), outline=GOLD, width=4)
        eye_of_horus(d, S / 2 - 10, S / 2 - 10, 46, GOLD, 9)
    if kind == "end":
        d.rectangle((0, S - 30, S, S - 10), fill=GOLD); d.rectangle((0, S - 24, S, S - 16), fill=RED_D)
    noise = Image.effect_noise((S, S), 18).convert("RGB")
    return Image.blend(im, Image.composite(im, noise, Image.new("L", (S, S), 225)), 0.25)


def banner_tex():
    W, H = 160, 400; im = Image.new("RGB", (W, H), RED); d = ImageDraw.Draw(im)
    d.rectangle((0, 0, W, 28), fill=GOLD); d.rectangle((0, H - 70, W, H - 52), fill=GOLD)
    d.rectangle((8, 34, W - 8, H - 78), outline=GOLD, width=4)
    eye_of_horus(d, W / 2 - 12, 150, 40, GOLD, 8)
    for i, y in enumerate(range(230, H - 100, 26)):
        d.rectangle((W / 2 - 22 + (i % 2) * 8, y, W / 2 + 22 - (i % 2) * 8, y + 8), fill=GOLD)
    for x in range(0, W, 16):                                   # fringe
        d.polygon([(x, H - 52), (x + 16, H - 52), (x + 8, H - 6)], fill=GOLD)
    a = Image.new("L", (W, H), 255); ad = ImageDraw.Draw(a)
    for x in range(0, W, 16): ad.polygon([(x + 16, H - 52), (x + 16, H), (x + 8, H - 6)], fill=0); ad.polygon([(x, H), (x, H - 52), (x + 8, H - 6)], fill=0)
    im = im.convert("RGBA"); im.putalpha(a); return im


def sandstone_tex(W, H, seed=1):
    rng = np.random.default_rng(seed)
    base = np.ones((H, W, 3)) * np.array([222, 196, 150]) / 255
    n = rng.normal(0, 0.035, (H // 4 + 1, W // 4 + 1))
    n = np.kron(n, np.ones((4, 4)))[:H, :W]
    return Image.fromarray((np.clip(base + n[..., None], 0, 1) * 255).astype(np.uint8))


def sign_tex():
    im = sandstone_tex(512, 300, 3); d = ImageDraw.Draw(im)
    carve = (120, 88, 56)
    d.rectangle((14, 14, 498, 286), outline=carve, width=5)
    f = font(56)
    for i, word in enumerate(("PRESERVE", "EXPLORE", "LEARN")):
        tw = d.textlength(word, font=f); d.text(((512 - tw) / 2, 30 + i * 74), word, font=f, fill=carve)
    d.line((60, 272, 140, 236, 220, 272), fill=carve, width=4); d.line((180, 272, 250, 240, 320, 272), fill=carve, width=4)
    return im


def obelisk_tex():
    im = sandstone_tex(128, 512, 5); d = ImageDraw.Draw(im); carve = (130, 96, 60)
    d.rectangle((16, 20, 112, 500), outline=carve, width=3)
    y = 40
    shapes = ("eye", "ankh", "bird", "wave", "reed", "sun")
    for i in range(9):
        s = shapes[i % len(shapes)]
        if s == "eye": eye_of_horus(d, 60, y + 22, 18, carve, 3)
        elif s == "ankh": d.ellipse((52, y, 76, y + 22), outline=carve, width=4); d.line((64, y + 22, 64, y + 46), fill=carve, width=4); d.line((50, y + 30, 78, y + 30), fill=carve, width=4)
        elif s == "bird": d.ellipse((46, y + 8, 82, y + 34), outline=carve, width=4); d.line((82, y + 14, 92, y + 10), fill=carve, width=4)
        elif s == "wave": d.line([(40 + k * 8, y + 22 + (6 if k % 2 else -6)) for k in range(7)], fill=carve, width=4)
        elif s == "reed": d.line((64, y, 64, y + 44), fill=carve, width=4); d.ellipse((56, y, 72, y + 14), outline=carve, width=3)
        elif s == "sun": d.ellipse((50, y + 8, 78, y + 36), outline=carve, width=4); d.ellipse((60, y + 18, 68, y + 26), fill=carve)
        y += 52
    return im


def marble_tex(seed=2):
    rng = np.random.default_rng(seed); S = 256
    base = np.ones((S, S, 3)) * np.array([240, 234, 224]) / 255
    im = Image.fromarray((base * 255).astype(np.uint8)); d = ImageDraw.Draw(im)
    for _ in range(7):
        x, y = rng.uniform(0, S, 2); pts = []
        for k in range(10): x += rng.normal(18, 8); y += rng.normal(10, 14); pts.append((x % S, y % S))
        d.line(pts, fill=(205, 196, 184), width=2)
    return im.filter(ImageFilter.GaussianBlur(0.8))


def plaque_tex():
    im = Image.new("RGB", (128, 80), (58, 44, 34)); d = ImageDraw.Draw(im)
    d.rectangle((4, 4, 123, 75), outline=GOLD, width=3)
    for i, w in enumerate((80, 96, 70, 88)): d.rectangle((16, 16 + i * 14, 16 + w, 22 + i * 14), fill=(222, 206, 176))
    return im


# ---------------------------------------------------------------- loaders
def obj(path, scale=1.0, tint=None, tex_fn=None, mat_fn=None, height=None):
    m = B.load_obj(path, scale=scale, tex_dir=MK_TEX, tint=tint, tex_fn=tex_fn, mat_fn=mat_fn)
    m = B.recenter(m)
    if height:
        lo, hi = B.bounds(m); B.scale_mesh(m, height / (hi[1] - lo[1]))
    return m


def mk(name, **kw): return obj(os.path.join(MK, name + ".obj"), scale=MKS, **kw)
def gy(name, **kw): return obj(os.path.join(GY, name + ".obj"), **kw)


def sandstone_fn(tex):
    lum = tex[..., :3].mean(-1, keepdims=True)
    tex[..., :3] = np.clip(lum * np.array(SAND) * 1.25, 0, 1); return tex


def fire_fn(tex):                         # Kenney colormap: green swatch -> orange flames
    tex[256:384, 320:384] = tex[256:384, 448:512]; return tex


def gold_fn(tex):
    lum = tex[..., :3].mean(-1, keepdims=True)
    tex[..., :3] = np.clip(lum * np.array([1.25, 0.95, 0.45]) * 1.3, 0, 1); return tex


def flame(cc, cr, y, s=0.08):
    """Little emissive flame: two stacked boxes, orange core + yellow tip."""
    return B.merge(B.box(cc - s, cc + s, y, y + s * 2.2, cr - s, cr + s, B.emit("FF8A2A")),
                   B.box(cc - s * 0.55, cc + s * 0.55, y + s * 1.2, y + s * 3.2, cr - s * 0.55, cr + s * 0.55, B.emit("FFD45E")))


# ---------------------------------------------------------------- procedural props
def carpet(kind):
    def build():
        return B.quad([(-0.5, 0.004, -0.5), (0.5, 0.004, -0.5), (0.5, 0.004, 0.5), (-0.5, 0.004, 0.5)],
                      B.tex_mat(carpet_tex(kind)), (0, 1, 0))
    return build


def wall_banner():
    t = B.tex_mat(banner_tex())
    cloth = B.quad([(-0.28, 0.25, -0.44), (0.28, 0.25, -0.44), (0.28, 1.35, -0.44), (-0.28, 1.35, -0.44)], t, (0, 0, 1))
    # quad uv (0,0) is bottom-left: flip so the texture reads upright
    cloth.UV = [[(u, v) for (u, v) in tri] for tri in cloth.UV]
    pole = B.box(-0.34, 0.34, 1.35, 1.39, -0.47, -0.43, B.col("5A3A22"))
    caps = B.merge(B.box(-0.38, -0.33, 1.33, 1.41, -0.48, -0.42, B.col("D6A84A")), B.box(0.33, 0.38, 1.33, 1.41, -0.48, -0.42, B.col("D6A84A")))
    return B.merge(cloth, pole, caps)


def stanchion_rope():
    brass, velvet = B.col("C9A04A"), B.col("8E1F1F")
    parts = []
    for c in (-0.42, 0.42):
        parts += [B.cylinder(c, 0, 0.07, 0, 0.03, brass), B.cylinder(c, 0, 0.025, 0.03, 0.36, brass), B.cylinder(c, 0, 0.045, 0.36, 0.40, brass)]
    n = 10
    for k in range(n):                                          # sagging rope
        c0, c1 = -0.42 + 0.84 * k / n, -0.42 + 0.84 * (k + 1) / n
        y0 = 0.35 - 0.08 * math.sin(math.pi * k / n); y1 = 0.35 - 0.08 * math.sin(math.pi * (k + 1) / n)
        parts.append(B.box(c0, c1, min(y0, y1) - 0.02, max(y0, y1) + 0.005, -0.018, 0.018, velvet))
    return B.merge(*parts)


def museum_pedestal():
    """Marble plinth with a gold band and a bronze plaque; top ~0.45 u above the cell's bottom vertex."""
    marble = B.tex_mat(marble_tex()); gold = B.col("C99A3E")
    # top face at y = 0.33 cells: its centre is 115 px above the cell's bottom vertex, exactly where
    # SceneBuilder.DecoratePedestal puts the artifact (0.45 units), so no code change is needed
    return B.merge(B.box(-0.36, 0.36, 0, 0.05, -0.36, 0.36, marble),
                   B.box(-0.32, 0.32, 0.05, 0.065, -0.32, 0.32, gold),
                   B.box(-0.29, 0.29, 0.065, 0.29, -0.29, 0.29, marble),
                   B.box(-0.34, 0.34, 0.29, 0.33, -0.34, 0.34, marble),
                   B.quad([(-0.12, 0.11, 0.295), (0.12, 0.11, 0.295), (0.12, 0.23, 0.295), (-0.12, 0.23, 0.295)], B.tex_mat(plaque_tex()), (0, 0, 1)))


def info_stand():
    bronze = B.col("4A3628")
    top = B.quad([(-0.16, 0.42, 0.02), (0.16, 0.42, 0.02), (0.16, 0.56, -0.1), (-0.16, 0.56, -0.1)], B.tex_mat(plaque_tex()), (0, 0.7, 0.7))
    return B.merge(B.cylinder(0, 0, 0.1, 0, 0.03, bronze), B.cylinder(0, 0, 0.025, 0.03, 0.46, bronze), top)


def entrance_sign():
    stone = B.tex_mat(sandstone_tex(64, 64, 9))
    face = B.quad([(-0.85, 0.12, 0.2), (0.85, 0.12, 0.2), (0.85, 1.05, 0.2), (-0.85, 1.05, 0.2)], B.tex_mat(sign_tex()), (0, 0, 1))
    return B.merge(B.box(-0.95, 0.95, 0, 0.12, -0.3, 0.3, stone), B.box(-0.88, 0.88, 0.12, 1.1, -0.18, 0.199, stone), face)


def carved_obelisk():
    stone = B.tex_mat(sandstone_tex(64, 64, 7)); glyph = B.tex_mat(obelisk_tex())
    m = B.Mesh(); gi = m.add_material(glyph); si = m.add_material(stone)
    b0, b1, y0, y1 = 0.2, 0.13, 0.18, 1.55                      # tapered shaft
    corners = lambda h, y: [(-h, y, -h), (h, y, -h), (h, y, h), (-h, y, h)]
    lo, hi = corners(b0, y0), corners(b1, y1)
    for k, n in enumerate(((0, 0, -1), (1, 0, 0), (0, 0, 1), (-1, 0, 0))):
        a, b = k, (k + 1) % 4
        q = [lo[a], lo[b], hi[b], hi[a]]
        m.tri([q[0], q[1], q[2]], [(0, 0), (1, 0), (1, 1)], [n] * 3, gi); m.tri([q[0], q[2], q[3]], [(0, 0), (1, 1), (0, 1)], [n] * 3, gi)
    tip = (0, y1 + 0.16, 0)
    for k in range(4):
        a, b = hi[k], hi[(k + 1) % 4]; m.tri([a, b, tip], [(0, 0)] * 3, [(0, 1, 0)] * 3, si)
    gold_tip = B.Mesh(); gold_tip.materials = [B.col("D6A84A")]
    return B.merge(B.box(-0.3, 0.3, 0, 0.18, -0.3, 0.3, stone), m)


def potted_palm():
    def mat_fn(name, m):
        if name == "leafsGreen": return ("col", np.array([0.30, 0.55, 0.20]))
        if name == "woodBark": return ("col", np.array([0.55, 0.38, 0.24]))
        return m
    pot = mk("Pot_1", height=0.24); B.scale_mesh(pot, 1.15)
    palm = obj(os.path.join(NK, "tree_palmTall.obj"), mat_fn=mat_fn, height=1.35)
    B.translate(palm, 0, 0.2, 0)
    soil = B.cylinder(0, 0, 0.2, 0.2, 0.24, B.col("4A3020"))
    return B.merge(pot, soil, palm)


def standing_brazier():
    stone = gy("pillar-small", tex_fn=sandstone_fn, height=0.55)
    basket = gy("fire-basket", tex_fn=fire_fn); B.scale_mesh(basket, 1.2); B.translate(basket, 0, 0.55, 0)
    return B.merge(stone, basket, flame(0, 0, 0.66, 0.07))


def wall_torch():
    t = mk("Torch_Metal"); lo, hi = B.bounds(t)
    B.translate(t, 0, 0.55, -0.5 - lo[2])                       # mounted on the back wall
    return B.merge(t, flame(0, -0.5 + (hi[2] - lo[2]) * 0.9, 0.55 + hi[1] - 0.02, 0.06))


def candle_stand():
    c = mk("CandleStick_Stand"); lo, hi = B.bounds(c)
    flames = []
    for k in range(6):
        a = 2 * math.pi * k / 6; r = (hi[0] - lo[0]) * 0.36
        flames.append(flame(r * math.cos(a), r * math.sin(a), hi[1] - 0.01, 0.025))
    return B.merge(c, *flames)


def ticket_booth():
    teal = lambda t: _teal_awning(t)
    s = obj(os.path.join(FT, "stall-green.obj"), tex_fn=teal); B.scale_mesh(s, 1.75)
    return s


def _teal_awning(tex):                     # green awning stripes -> teal like the UI accent
    g = (tex[..., 1] > tex[..., 0] + 0.1) & (tex[..., 1] > tex[..., 2] - 0.05)
    lum = tex[g, :3].mean(-1, keepdims=True)
    tex[g, :3] = np.clip(lum * np.array([0.12, 0.54, 0.49]) * 1.9, 0, 1)
    return tex


def sarcophagus():
    return gy("coffin", tex_fn=gold_fn, height=0.4)


# ---------------------------------------------------------------- catalogue
ITEMS = [
    # name, builder, group
    ("carpet_runner", carpet("plain"), "floor"), ("carpet_eye", carpet("eye"), "floor"), ("carpet_end", carpet("end"), "floor"),
    ("museum_pedestal", museum_pedestal, "display"), ("info_stand", info_stand, "display"),
    ("rope_barrier", stanchion_rope, "display"), ("sarcophagus", sarcophagus, "display"),
    ("carved_obelisk", carved_obelisk, "display"), ("entrance_sign", entrance_sign, "display"),
    ("urn_round", lambda: gy("urn-round", tex_fn=sandstone_fn, height=0.5), "display"),
    ("urn_square", lambda: gy("urn-square", tex_fn=sandstone_fn, height=0.5), "display"),
    ("column_large", lambda: gy("column-large", tex_fn=sandstone_fn, height=1.5), "architecture"),
    ("pillar_square", lambda: gy("pillar-square", tex_fn=sandstone_fn, height=1.3), "architecture"),
    ("altar_stone", lambda: gy("altar-stone", tex_fn=sandstone_fn), "display"),
    ("wall_banner", wall_banner, "architecture"), ("wall_torch", wall_torch, "lighting"),
    ("brazier", standing_brazier, "lighting"), ("candle_stand", candle_stand, "lighting"),
    ("potted_palm", potted_palm, "plants"),
    ("vase_tall", lambda: mk("Vase_4"), "display"), ("vase_round", lambda: mk("Vase_2"), "display"),
    ("visitor_bench", lambda: mk("Bench"), "hall"),
    ("ticket_booth", ticket_booth, "hall"), ("cash_pile", lambda: mk("Coin_Pile_2", height=0.12, tex_fn=gold_fn), "hall"),
    ("workbench", lambda: mk("Workbench"), "lab"),
    ("table_large", lambda: mk("Table_Large"), "lab"), ("bookcase", lambda: mk("Bookcase_2"), "lab"),
    ("cabinet", lambda: mk("Cabinet"), "lab"), ("shelf_bottles", lambda: mk("Shelf_Small_Bottles"), "lab"),
    ("shelf_arch", lambda: mk("Shelf_Arch"), "lab"), ("book_stand", lambda: mk("BookStand"), "lab"),
    ("stool", lambda: mk("Stool"), "lab"), ("chair", lambda: mk("Chair_1"), "lab"),
    ("crate", lambda: mk("Crate_Wooden"), "dig"), ("barrel", lambda: mk("Barrel"), "dig"),
    ("pot_shards", lambda: mk("Vase_Rubble_Medium"), "dig"), ("clay_pot", lambda: mk("Pot_1_Lid"), "dig"),
    ("bucket", lambda: mk("Bucket_Wooden_1"), "dig"), ("pickaxe", lambda: mk("Pickaxe_Bronze"), "dig"),
    ("sack", lambda: mk("Bag"), "dig"), ("rope_coil", lambda: mk("Rope_1"), "dig"),
    ("shovel_dirt", lambda: gy("shovel-dirt", tex_fn=sandstone_fn), "dig"),
    ("rubble", lambda: gy("debris", tex_fn=sandstone_fn), "dig"), ("rocks", lambda: gy("rocks", tex_fn=sandstone_fn), "dig"),
]

FACINGS = (("N", 0), ("E", 90), ("S", 180), ("W", 270))


def footprint(mesh):
    lo, hi = B.bounds(mesh)
    return max(1, math.ceil(hi[0] - lo[0] - 0.12)), max(1, math.ceil(hi[2] - lo[2] - 0.12))


def main():
    tiles = os.path.join(OUT, "Assets/Art/Kenney/Baked/Isometric"); props = os.path.join(OUT, "Assets/Art/Sprites/Props")
    os.makedirs(tiles, exist_ok=True); os.makedirs(props, exist_ok=True)
    cat = ["# name  group  footprint(N)  legend line to paste into hall_egypt.txt"]
    for name, build, group in ITEMS:
        fp0 = None
        for f, yaw in FACINGS:
            m = B.rotate(build(), yaw)
            fp = footprint(m)
            # centre multi-cell footprints on whole cells
            if fp != (1, 1):
                lo, hi = B.bounds(m)
                B.translate(m, -(lo[0] + hi[0]) / 2, 0, -(lo[2] + hi[2]) / 2)
            fp0 = fp0 or fp
            flat = group == "floor"
            if fp == (1, 1) and fp0 == (1, 1):
                B.render(m, (1, 1), shadow=0 if flat else 0.32, out=os.path.join(tiles, f"{name}_{f}.png"))
            else:
                img = B.render(m, fp, shadow=0.32)
                img.save(os.path.join(props, f"{name}_{f}.png"))
                if f == "N": img.save(os.path.join(props, f"{name}.png"))
        if fp0 == (1, 1):
            line = f"x  {group:<8} 1x1  Baked:{name:<20} S  {'no' if group == 'floor' else 'yes'}"
        else:
            line = f"x  {group:<8} {fp0[0]}x{fp0[1]}  Own:{name:<22} S  yes"
        cat.append(f"{name:<20} {group:<12} {fp0[0]}x{fp0[1]}   {line}")
        print(cat[-1], flush=True)
    open(os.path.join(OUT, "sprite_catalog.txt"), "w").write("\n".join(cat) + "\n")


if __name__ == "__main__":
    main()
