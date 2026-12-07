#!/usr/bin/env python3
"""Generate the starter UI and shard art for Restoration Lab (own work, drawn by code).

    pip install pillow
    python Tools/art/make_art.py Assets/Resources

Writes (into Assets/Resources so the code-built UI can load them at runtime):
  UI/icon_<name>.png        24 white icons, 128 px, tinted in Unity
  UI/panel.png, UI/pill.png, UI/button.png, UI/joy_base.png, UI/joy_knob.png, UI/coin.png, UI/star.png
  Shards/shard_<shape>.png  24 greyscale soft-shaded shard silhouettes (256 px), tinted by material in Unity
  Shards/mark_<mark>.png    5 marking overlays drawn on top of a shard
  Shards/tool_<tool>.png    5 tool-mark close-ups for the magnifier view (512 px)
  Shards/style_<A|B|C>.png  3 cartouche style icons
  Shards/chip.png           small shard chip for the carried stack
  ../Art/Sprites/Characters/base_*.png  the lab robot: 2 facings x (1 idle + 4 walk + 4 carry) = 18 frames
Every file can be replaced later by a Krita painting with the same name and size.
"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter

S = 4  # supersampling


def canvas(w, h):
    return Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))


def done(im, w, h):
    return im.resize((w, h), Image.LANCZOS)


def save(im, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)


# ---------------------------------------------------------------- icons
def icon(name, draw_fn, out):
    im = canvas(128, 128)
    d = ImageDraw.Draw(im)
    draw_fn(d, lambda v: v * S)
    save(done(im, 128, 128), os.path.join(out, "UI", "icon_%s.png" % name))


W = (255, 255, 255, 255)


def star_pts(cx, cy, r1, r2, n=5, rot=-90):
    pts = []
    for i in range(n * 2):
        r = r1 if i % 2 == 0 else r2
        a = math.radians(rot + i * 180 / n)
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


ICONS = {
    "coin": lambda d, s: (d.ellipse([s(14), s(14), s(114), s(114)], outline=W, width=s(12)), d.ellipse([s(44), s(44), s(84), s(84)], fill=W)),
    "star": lambda d, s: d.polygon([(s(x), s(y)) for x, y in star_pts(64, 68, 54, 22)], fill=W),
    "visitor": lambda d, s: (d.ellipse([s(44), s(14), s(84), s(54)], fill=W), d.rounded_rectangle([s(28), s(62), s(100), s(118)], s(24), fill=W)),
    "journal": lambda d, s: (d.rounded_rectangle([s(22), s(14), s(106), s(114)], s(8), outline=W, width=s(10)), d.line([s(64), s(20), s(64), s(110)], fill=W, width=s(8)), d.line([s(34), s(44), s(54), s(44)], fill=W, width=s(6)), d.line([s(74), s(44), s(94), s(44)], fill=W, width=s(6))),
    "staff": lambda d, s: (d.ellipse([s(24), s(20), s(56), s(52)], fill=W), d.ellipse([s(72), s(20), s(104), s(52)], fill=W), d.rounded_rectangle([s(12), s(60), s(66), s(110)], s(18), fill=W), d.rounded_rectangle([s(62), s(60), s(116), s(110)], s(18), fill=W)),
    "map": lambda d, s: (d.polygon([(s(14), s(28)), (s(48), s(16)), (s(80), s(28)), (s(114), s(16)), (s(114), s(100)), (s(80), s(112)), (s(48), s(100)), (s(14), s(112))], outline=W, width=s(9)), d.line([s(48), s(16), s(48), s(100)], fill=W, width=s(7)), d.line([s(80), s(28), s(80), s(112)], fill=W, width=s(7))),
    "settings": lambda d, s: ([d.line([s(64 + 30 * math.cos(math.radians(a))), s(64 + 30 * math.sin(math.radians(a))), s(64 + 54 * math.cos(math.radians(a))), s(64 + 54 * math.sin(math.radians(a)))], fill=W, width=s(18)) for a in range(0, 360, 45)], d.ellipse([s(30), s(30), s(98), s(98)], outline=W, width=s(16))),
    "close": lambda d, s: (d.line([s(28), s(28), s(100), s(100)], fill=W, width=s(14)), d.line([s(100), s(28), s(28), s(100)], fill=W, width=s(14))),
    "back": lambda d, s: (d.line([s(30), s(64), s(104), s(64)], fill=W, width=s(14)), d.polygon([(s(14), s(64)), (s(56), s(28)), (s(56), s(100))], fill=W)),
    "hint": lambda d, s: (d.ellipse([s(30), s(10), s(98), s(78)], fill=W), d.rectangle([s(48), s(70), s(80), s(96)], fill=W), d.rounded_rectangle([s(50), s(102), s(78), s(116)], s(6), fill=W)),
    "magnifier": lambda d, s: (d.ellipse([s(14), s(14), s(84), s(84)], outline=W, width=s(13)), d.line([s(74), s(74), s(112), s(112)], fill=W, width=s(18))),
    "flag": lambda d, s: (d.line([s(28), s(12), s(28), s(118)], fill=W, width=s(12)), d.polygon([(s(34), s(16)), (s(108), s(36)), (s(34), s(64))], fill=W)),
    "storage": lambda d, s: (d.rectangle([s(16), s(44), s(112), s(112)], outline=W, width=s(11)), d.polygon([(s(10), s(44)), (s(30), s(16)), (s(98), s(16)), (s(118), s(44))], fill=W), d.line([s(48), s(72), s(80), s(72)], fill=W, width=s(10))),
    "lock": lambda d, s: (d.rounded_rectangle([s(22), s(56), s(106), s(116)], s(10), fill=W), d.arc([s(36), s(14), s(92), s(84)], 180, 360, fill=W, width=s(12)), d.line([s(36), s(48), s(36), s(60)], fill=W, width=s(12)), d.line([s(92), s(48), s(92), s(60)], fill=W, width=s(12))),
    "unlock": lambda d, s: (d.rounded_rectangle([s(22), s(56), s(106), s(116)], s(10), fill=W), d.arc([s(36), s(4), s(92), s(74)], 180, 330, fill=W, width=s(12)), d.line([s(36), s(38), s(36), s(60)], fill=W, width=s(12))),
    "arrow": lambda d, s: (d.line([s(64), s(16), s(64), s(96)], fill=W, width=s(16)), d.polygon([(s(26), s(78)), (s(102), s(78)), (s(64), s(120))], fill=W)),
    "check": lambda d, s: d.line([s(18), s(66), s(50), s(98), s(112), s(30)], fill=W, width=s(16), joint="curve"),
    "cross": lambda d, s: (d.line([s(28), s(28), s(100), s(100)], fill=W, width=s(16)), d.line([s(100), s(28), s(28), s(100)], fill=W, width=s(16))),
    "play": lambda d, s: d.polygon([(s(34), s(18)), (s(108), s(64)), (s(34), s(110))], fill=W),
    "pause": lambda d, s: (d.rounded_rectangle([s(30), s(20), s(54), s(108)], s(4), fill=W), d.rounded_rectangle([s(74), s(20), s(98), s(108)], s(4), fill=W)),
    "sound": lambda d, s: (d.polygon([(s(14), s(46)), (s(40), s(46)), (s(70), s(18)), (s(70), s(110)), (s(40), s(82)), (s(14), s(82))], fill=W), d.arc([s(56), s(34), s(104), s(94)], -50, 50, fill=W, width=s(9))),
    "music": lambda d, s: (d.ellipse([s(18), s(80), s(54), s(112)], fill=W), d.ellipse([s(74), s(68), s(110), s(100)], fill=W), d.line([s(50), s(96), s(50), s(22), s(106), s(12), s(106), s(84)], fill=W, width=s(10))),
    "vibration": lambda d, s: (d.rounded_rectangle([s(40), s(14), s(88), s(114)], s(10), outline=W, width=s(10)), d.line([s(20), s(44), s(20), s(84)], fill=W, width=s(8)), d.line([s(108), s(44), s(108), s(84)], fill=W, width=s(8))),
    "info": lambda d, s: (d.ellipse([s(10), s(10), s(118), s(118)], outline=W, width=s(10)), d.ellipse([s(56), s(28), s(72), s(44)], fill=W), d.rectangle([s(56), s(54), s(72), s(98)], fill=W)),
}


def ui_shapes(out):
    p = os.path.join(out, "UI")
    im = canvas(96, 96); d = ImageDraw.Draw(im)  # 9-slice panel (border 32 px)
    d.rounded_rectangle([0, 0, 96 * S - 1, 96 * S - 1], 24 * S, fill=W); save(done(im, 96, 96), os.path.join(p, "panel.png"))
    im = canvas(96, 48); d = ImageDraw.Draw(im)
    d.rounded_rectangle([0, 0, 96 * S - 1, 48 * S - 1], 24 * S, fill=W); save(done(im, 96, 48), os.path.join(p, "pill.png"))
    im = canvas(96, 96); d = ImageDraw.Draw(im)
    d.rounded_rectangle([0, 6 * S, 96 * S - 1, 96 * S - 1], 22 * S, fill=(0, 0, 0, 90))
    d.rounded_rectangle([0, 0, 96 * S - 1, 88 * S], 22 * S, fill=W); save(done(im, 96, 96), os.path.join(p, "button.png"))
    im = canvas(256, 256); d = ImageDraw.Draw(im)
    d.ellipse([4 * S, 4 * S, 252 * S, 252 * S], fill=(255, 255, 255, 60), outline=(255, 255, 255, 140), width=6 * S); save(done(im, 256, 256), os.path.join(p, "joy_base.png"))
    im = canvas(128, 128); d = ImageDraw.Draw(im)
    d.ellipse([4 * S, 4 * S, 124 * S, 124 * S], fill=(255, 255, 255, 230)); save(done(im, 128, 128), os.path.join(p, "joy_knob.png"))
    im = canvas(64, 64); d = ImageDraw.Draw(im)
    d.ellipse([2 * S, 2 * S, 62 * S, 62 * S], fill=(201, 143, 37, 255)); d.ellipse([6 * S, 5 * S, 58 * S, 57 * S], fill=(233, 180, 76, 255))
    d.ellipse([18 * S, 16 * S, 30 * S, 28 * S], fill=(255, 231, 160, 255)); save(done(im, 64, 64), os.path.join(p, "coin.png"))
    im = canvas(64, 64); d = ImageDraw.Draw(im)
    d.polygon([(x * S, y * S) for x, y in star_pts(32, 34, 30, 12)], fill=W); save(done(im, 64, 64), os.path.join(p, "star.png"))


# ---------------------------------------------------------------- shards
SHAPES = ["arch", "arm", "back", "base", "belly", "body", "cartouche", "chest", "collar", "crown", "edge", "face",
          "foot", "frame", "handle", "legs", "lid", "neck", "panel", "plinth", "rim", "shoulder", "wall", "well"]


def shard_polygon(name, size=256):
    r = random.Random(name)
    n = r.randint(6, 9)
    cx, cy, base = size / 2, size / 2, size * 0.36
    aspect = r.uniform(0.6, 1.0)
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n + r.uniform(-0.25, 0.25)
        rad = base * r.uniform(0.7, 1.05)
        pts.append((cx + rad * math.cos(a), cy + rad * math.sin(a) * aspect))
    return pts


def shard(name, out):
    size = 256
    pts = [(x * S, y * S) for x, y in shard_polygon(name, size)]
    mask = Image.new("L", (size * S, size * S), 0)
    ImageDraw.Draw(mask).polygon(pts, fill=255)
    # soft shading: light from top left (Kenney rule), three tones blended
    shade = Image.new("L", mask.size, 0)
    sd = ImageDraw.Draw(shade)
    for i in range(0, size * S, S):
        v = int(235 - 70 * (i / (size * S)))
        sd.line([(i, 0), (0, i)], fill=v, width=S * 2)
        sd.line([(size * S, i), (i, size * S)], fill=max(150, v - 60), width=S * 2)
    shade = shade.filter(ImageFilter.GaussianBlur(10 * S))
    grey = Image.new("RGBA", mask.size, (0, 0, 0, 0))
    grey.paste(Image.merge("RGBA", (shade, shade, shade, mask)), (0, 0), mask)
    d = ImageDraw.Draw(grey)
    d.line(pts[: len(pts) // 2 + 1], fill=(255, 255, 255, 170), width=3 * S)  # lit edge
    d.line(pts[len(pts) // 2:] + [pts[0]], fill=(110, 110, 110, 170), width=3 * S)  # shadow edge
    save(done(grey, size, size), os.path.join(out, "Shards", "shard_%s.png" % name))


def mark(name, out):
    size = 256
    im = canvas(size, size); d = ImageDraw.Draw(im)
    teal, ink = (42, 157, 143, 230), (60, 45, 30, 220)
    if name == "glyph":
        for x in range(70, 190, 22):
            d.rectangle([x * S, 116 * S, (x + 12) * S, 134 * S], fill=teal)
    elif name == "lotus":
        for x in range(74, 186, 28):
            d.polygon([(x * S, 132 * S), ((x + 10) * S, 108 * S), ((x + 20) * S, 132 * S)], fill=teal)
        d.line([60 * S, 136 * S, 196 * S, 136 * S], fill=teal, width=3 * S)
    elif name == "cartouche":
        d.rounded_rectangle([96 * S, 92 * S, 160 * S, 164 * S], 28 * S, outline=ink, width=5 * S)
        d.line([96 * S, 170 * S, 160 * S, 170 * S], fill=ink, width=5 * S)
    elif name == "eyes":
        for x in (98, 146):
            d.ellipse([(x - 14) * S, 118 * S, (x + 14) * S, 136 * S], outline=ink, width=4 * S)
            d.ellipse([(x - 5) * S, 122 * S, (x + 5) * S, 132 * S], fill=ink)
    save(done(im, size, size), os.path.join(out, "Shards", "mark_%s.png" % name))


def tool(name, out):
    size = 512
    r = random.Random(name)
    im = Image.new("RGBA", (size, size), (236, 226, 206, 255))
    d = ImageDraw.Draw(im)
    for _ in range(4000):  # stone grain
        x, y = r.randrange(size), r.randrange(size); v = r.randrange(200, 240)
        d.point((x, y), fill=(v, v - 8, v - 22, 255))
    dark = (120, 100, 80, 255)
    if name in ("bronze_chisel", "copper_chisel", "iron_point"):
        n = {"bronze_chisel": 26, "copper_chisel": 18, "iron_point": 60}[name]
        for _ in range(n):
            x, y = r.randrange(40, 472), r.randrange(40, 472)
            if name == "iron_point":
                rr = r.uniform(3, 7); d.ellipse([x - rr, y - rr, x + rr, y + rr], fill=dark)
            else:
                ln, ang = r.uniform(30, 90), math.radians(r.uniform(20, 70) if name == "bronze_chisel" else r.uniform(-30, 30))
                d.line([x, y, x + ln * math.cos(ang), y + ln * math.sin(ang)], fill=dark, width=r.randint(3, 7))
    elif name == "rotary_drill":
        for gx in range(96, 480, 96):
            for gy in range(96, 480, 96):
                d.ellipse([gx - 16, gy - 16, gx + 16, gy + 16], outline=dark, width=5)
                d.ellipse([gx - 5, gy - 5, gx + 5, gy + 5], fill=dark)
    elif name == "diamond_saw":
        for y in range(60, 470, 14):
            d.line([30, y, 482, y], fill=(150, 130, 110, 255), width=2)
    im = im.filter(ImageFilter.GaussianBlur(0.8))
    save(im, os.path.join(out, "Shards", "tool_%s.png" % name))


def style_icon(letter, out):
    im = canvas(128, 128); d = ImageDraw.Draw(im); ink = (60, 45, 30, 255)
    d.rounded_rectangle([34 * S, 10 * S, 94 * S, 110 * S], 30 * S, outline=ink, width=7 * S)
    d.line([30 * S, 118 * S, 98 * S, 118 * S], fill=ink, width=7 * S)
    if letter == "A":
        d.polygon([(64 * S, 30 * S), (80 * S, 84 * S), (48 * S, 84 * S)], outline=ink, width=6 * S)
    elif letter == "B":
        d.ellipse([48 * S, 30 * S, 80 * S, 62 * S], outline=ink, width=6 * S); d.line([64 * S, 62 * S, 64 * S, 92 * S], fill=ink, width=6 * S)
    else:
        for y in (36, 56, 76):
            d.line([50 * S, y * S, 78 * S, (y + 8) * S], fill=ink, width=6 * S)
    save(done(im, 128, 128), os.path.join(out, "Shards", "style_%s.png" % letter))


def chip(out):
    im = canvas(96, 48); d = ImageDraw.Draw(im)
    d.polygon([(4 * S, 24 * S), (48 * S, 4 * S), (92 * S, 24 * S), (48 * S, 40 * S)], fill=(255, 255, 255, 255))
    d.polygon([(4 * S, 24 * S), (48 * S, 40 * S), (48 * S, 46 * S), (4 * S, 30 * S)], fill=(190, 190, 190, 255))
    d.polygon([(92 * S, 24 * S), (48 * S, 40 * S), (48 * S, 46 * S), (92 * S, 30 * S)], fill=(215, 215, 215, 255))
    save(done(im, 96, 48), os.path.join(out, "Shards", "chip.png"))


def placeholder_artifact(out):
    """A soft-shaded jar used for any artifact that has no painted sprite yet (Resources/Artifacts/placeholder.png)."""
    w, h = 256, 512
    im = canvas(w, h); d = ImageDraw.Draw(im)
    body = [(96, 380), (84, 330), (88, 290), (108, 268), (148, 268), (168, 290), (172, 330), (160, 380), (150, 448), (106, 448)]
    d.polygon([(x * S, y * S) for x, y in body], fill=(226, 214, 188, 255))
    d.polygon([(x * S, y * S) for x, y in [(128, 268), (148, 268), (168, 290), (172, 330), (160, 380), (150, 448), (128, 448)]], fill=(196, 182, 152, 255))
    d.ellipse([104 * S, 248 * S, 152 * S, 276 * S], fill=(236, 226, 204, 255))
    d.rectangle([90 * S, 318 * S, 166 * S, 326 * S], fill=(42, 157, 143, 200))
    # no floor shadow: the jar is also drawn on the carry tray, where a shadow would land on the person
    im = done(im, w, h).filter(ImageFilter.GaussianBlur(0.6))
    save(im, os.path.join(out, "Artifacts", "placeholder.png"))


# ---------------------------------------------------------------- the lab robot (player, staff, visitors)
# 256 x 512 canvas, feet on the bottom centre (pivot Bottom Center, 256 px = 1 tile), about 165 px tall so the
# carried stack (CarryStack.headHeight = 0.62 units = 159 px) sits just above the head. Light greys and creams,
# so Unity can tint visitors and staff by multiplying. front = facing down-right (SE), back = facing up-right (NE);
# the game flips both for the left-hand directions.
BODY, SHADE, LIGHT = (238, 232, 220, 255), (200, 191, 175, 255), (252, 249, 243, 255)
JOINT, VISOR, TEAL, GOLD = (92, 84, 78, 255), (44, 50, 58, 255), (42, 157, 143, 255), (233, 180, 76, 255)


def _rr(d, box, r, fill):
    d.rounded_rectangle([v * S for v in box], radius=r * S, fill=fill)


def robot_frame(facing, pose, f):
    """pose: idle | walk | carry; f: frame 0-3 (contact, passing, contact, passing)."""
    im = canvas(256, 512); d = ImageDraw.Draw(im)
    lift = [(0, 0), (-7, 0), (0, 0), (0, -7)][f] if pose != "idle" else (0, 0)
    swing = [3, 0, -3, 0][f] if pose == "walk" else 0
    d.ellipse([88 * S, 492 * S, 168 * S, 510 * S], fill=(0, 0, 0, 70))                       # floor shadow
    for x0, ly, col in ((106, lift[0], BODY), (134, lift[1], SHADE)):                       # legs + feet
        _rr(d, (x0 + 4, 462 + ly, x0 + 14, 486 + ly), 4, JOINT)
        _rr(d, (x0, 482 + ly, x0 + 20, 500 + ly), 7, col)
    if pose == "carry":                                                                      # arms up, holding the tray
        d.line([(100 * S, 418 * S), (104 * S, 350 * S)], fill=JOINT, width=7 * S)
        d.line([(156 * S, 418 * S), (152 * S, 350 * S)], fill=JOINT, width=7 * S)
        d.ellipse([96 * S, 340 * S, 112 * S, 356 * S], fill=BODY); d.ellipse([144 * S, 340 * S, 160 * S, 356 * S], fill=SHADE)
    else:
        _rr(d, (86, 416 - swing, 100, 452 - swing), 7, BODY)                                 # left arm
        _rr(d, (156, 416 + swing, 170, 452 + swing), 7, SHADE)                               # right arm (shaded side)
    _rr(d, (96, 402, 160, 474), 22, BODY)                                                   # body
    d.pieslice([118 * S, 402 * S, 160 * S, 474 * S], -90, 90, fill=SHADE)                    # shaded right half
    d.rectangle([128 * S, 402 * S, 139 * S, 474 * S], fill=SHADE)
    _rr(d, (102, 406, 124, 418), 6, LIGHT)                                                  # top-left highlight
    _rr(d, (120, 394, 136, 404), 3, JOINT)                                                  # neck
    _rr(d, (98, 352, 158, 400), 20, BODY)                                                   # head
    d.pieslice([122 * S, 352 * S, 158 * S, 400 * S], -90, 90, fill=SHADE)
    d.rectangle([128 * S, 352 * S, 140 * S, 400 * S], fill=SHADE)
    _rr(d, (104, 356, 124, 364), 4, LIGHT)
    d.line([(112 * S, 354 * S), (106 * S, 338 * S)], fill=JOINT, width=3 * S)               # antenna
    d.ellipse([101 * S, 332 * S, 111 * S, 342 * S], fill=GOLD)
    if facing == "front":
        _rr(d, (112, 364, 156, 390), 11, VISOR)                                             # visor, turned to the right
        d.ellipse([136 * S, 368 * S, 152 * S, 384 * S], fill=TEAL)                           # lens eye
        d.ellipse([140 * S, 371 * S, 145 * S, 376 * S], fill=(255, 255, 255, 230))
        _rr(d, (112, 428, 134, 446), 5, VISOR)                                              # chest panel
        d.ellipse([117 * S, 433 * S, 125 * S, 441 * S], fill=TEAL); d.ellipse([127 * S, 434 * S, 132 * S, 439 * S], fill=GOLD)
    else:
        for y in (366, 374, 382):                                                           # back of the head: vents
            _rr(d, (110, y, 132, y + 4), 2, SHADE)
        _rr(d, (106, 420, 132, 452), 7, SHADE)                                              # back hatch
        d.ellipse([114 * S, 428 * S, 124 * S, 438 * S], fill=TEAL)
    return done(im, 256, 512)


def robot(art_out):
    """Writes Assets/Art/Sprites/Characters/base_<front|back>_<idle|walk|carry>_<n>.png (the names SceneBuilder looks for)."""
    for facing in ("front", "back"):
        save(robot_frame(facing, "idle", 0), os.path.join(art_out, "base_%s_idle_0.png" % facing))
        for f in range(4):
            save(robot_frame(facing, "walk", f), os.path.join(art_out, "base_%s_walk_%d.png" % (facing, f)))
            save(robot_frame(facing, "carry", f), os.path.join(art_out, "base_%s_carry_%d.png" % (facing, f)))


def main(out):
    for k, fn in ICONS.items():
        icon(k, fn, out)
    ui_shapes(out)
    # shards and marks: the Day 14 art in make_shards.py replaces the plain polygons below (kept for reference)
    # (loaded by path: python -I does not put this folder on sys.path)
    import importlib.util
    spec = importlib.util.spec_from_file_location("make_shards", os.path.join(os.path.dirname(os.path.abspath(__file__)), "make_shards.py"))
    ms = importlib.util.module_from_spec(spec); spec.loader.exec_module(ms)
    ms.main(out)
    for t in ("bronze_chisel", "copper_chisel", "iron_point", "rotary_drill", "diamond_saw"):
        tool(t, out)
    for L in "ABC":
        style_icon(L, out)
    chip(out)
    placeholder_artifact(out)
    chars = os.path.join(os.path.dirname(os.path.abspath(out)), "Art", "Sprites", "Characters")
    if not os.path.isdir(os.path.join(chars, "maya")):   # the human cast pack replaced the robot: never overwrite it
        robot(chars)
    print("done:", out)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources")
