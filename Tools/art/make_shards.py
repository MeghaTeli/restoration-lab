#!/usr/bin/env python3
"""Shard art for the case sheet (guide Day 14), replacing the plain polygons from make_art.py.

    python -I Tools/art/make_shards.py Assets/Resources

Writes Shards/shard_<shape>.png (24, 256 x 256) and Shards/mark_<mark>.png (5, 256 x 256).
Shards are GREYSCALE: the game multiplies them by the material colour (Palette.Material), so keep them light.
Each one is the part it comes from (a rim keeps its curved lip, a handle its loop, a foot its ring...) broken out
by a jagged fracture line, with a darker broken edge underneath (thickness), light from the top left, and a crack.
Marks are drawn on top of the shard in the case sheet, centred, so they read at card size.
"""
import math, os, random, sys
from PIL import Image, ImageDraw, ImageFilter, ImageChops

S = 4                    # supersampling
N = 256
SHAPES = ["arch", "arm", "back", "base", "belly", "body", "cartouche", "chest", "collar", "crown", "edge", "face",
          "foot", "frame", "handle", "legs", "lid", "neck", "panel", "plinth", "rim", "shoulder", "wall", "well"]


def P(v): return v * S


def annulus(d, cx, cy, r0, r1, a0, a1, fill=255):
    """Thick arc band between radii r0 < r1, angles a0..a1 (degrees, 0 = right, clockwise like PIL)."""
    pts = [(P(cx + r1 * math.cos(math.radians(a))), P(cy + r1 * math.sin(math.radians(a)))) for a in range(a0, a1 + 1, 3)]
    pts += [(P(cx + r0 * math.cos(math.radians(a))), P(cy + r0 * math.sin(math.radians(a)))) for a in range(a1, a0 - 1, -3)]
    d.polygon(pts, fill=fill)


def part(name):
    """The intact part as a mask (L, supersampled) plus detail lines drawn later: list of (kind, coords)."""
    m = Image.new("L", (P(N), P(N)), 0); d = ImageDraw.Draw(m)
    det = []
    if name == "rim":
        annulus(d, 128, 250, 120, 175, 205, 335); det += [("arc", (128, 250, 166, 212, 328))]
    elif name == "neck":
        d.rounded_rectangle([P(70), P(40), P(186), P(216)], P(10), fill=255)
        det += [("hline", 80), ("hline", 176), ("vshade", None)]
    elif name == "lid":
        d.pieslice([P(36), P(80), P(220), P(260)], 180, 360, fill=255)
        d.rounded_rectangle([P(108), P(52), P(148), P(96)], P(12), fill=255)
        det += [("arc", (128, 170, 70, 200, 340))]
    elif name == "handle":
        d.rectangle([P(40), P(150), P(216), P(222)], fill=255)
        annulus(d, 128, 150, 38, 70, 180, 360)
        det += [("hline", 160)]
    elif name == "shoulder":
        annulus(d, 128, 300, 110, 210, 215, 325); det += [("arc", (128, 300, 160, 225, 315))]
    elif name in ("wall", "body"):
        d.rectangle([P(40), P(40), P(216), P(216)], fill=255)
        det += [("hline", 100), ("hline", 160)] if name == "wall" else [("arc", (128, 330, 230, 240, 300))]
    elif name == "belly":
        d.ellipse([P(28), P(48), P(228), P(232)], fill=255); det += [("arc", (128, 140, 80, 20, 160))]
    elif name == "foot":
        annulus(d, 128, 40, 120, 176, 25, 155); d.rectangle([P(30), P(160), P(226), P(206)], fill=255)
        det += [("hline", 170)]
    elif name == "base":
        d.polygon([(P(30), P(110)), (P(226), P(110)), (P(236), P(206)), (P(20), P(206))], fill=255); det += [("hline", 190)]
    elif name == "plinth":
        d.rectangle([P(30), P(150), P(226), P(214)], fill=255); d.rectangle([P(56), P(96), P(200), P(152)], fill=255)
        d.rectangle([P(82), P(50), P(174), P(98)], fill=255); det += [("hline", 150), ("hline", 97)]
    elif name == "crown":
        d.rectangle([P(36), P(140), P(220), P(206)], fill=255)
        for x in (52, 104, 156):
            d.polygon([(P(x), P(142)), (P(x + 24), P(56)), (P(x + 48), P(142))], fill=255)
        det += [("hline", 176)]
    elif name == "face":
        d.ellipse([P(52), P(28), P(204), P(228)], fill=255)
        det += [("eye", (98, 108)), ("eye", (158, 108)), ("nose", None)]
    elif name == "collar":
        annulus(d, 128, 40, 70, 180, 20, 160)
        det += [("arc", (128, 40, 105, 30, 150)), ("arc", (128, 40, 140, 30, 150)), ("beads", None)]
    elif name == "chest":
        d.rounded_rectangle([P(42), P(36), P(214), P(226)], P(60), fill=255); det += [("vline", 128)]
    elif name == "arm":
        d.rounded_rectangle([P(92), P(20), P(164), P(236)], P(36), fill=255); det += [("hline", 128)]
    elif name == "arch":
        d.pieslice([P(28), P(48), P(228), P(248)], 180, 360, fill=255); d.rectangle([P(28), P(146), P(228), P(230)], fill=255)
        det += [("arc", (128, 148, 78, 200, 340))]
    elif name == "cartouche":
        d.rounded_rectangle([P(40), P(30), P(216), P(226)], P(70), fill=255)
        det += [("rring", (60, 50, 196, 206, 54)), ("hline", 214)]
    elif name == "panel":
        d.rectangle([P(30), P(36), P(226), P(220)], fill=255); det += [("hline", 92), ("hline", 152), ("frame", 44)]
    elif name == "edge":
        d.rectangle([P(24), P(86), P(232), P(170)], fill=255); det += [("hline", 104)]
    elif name == "frame":
        d.rectangle([P(36), P(36), P(220), P(96)], fill=255); d.rectangle([P(36), P(36), P(96), P(220)], fill=255)
        det += [("lcorner", None)]
    elif name == "well":
        d.rounded_rectangle([P(30), P(56), P(226), P(200)], P(18), fill=255); det += [("well", (128, 128, 40))]
    elif name == "back":
        d.rectangle([P(80), P(16), P(176), P(240)], fill=255); det += [("vline", 128)]
    elif name == "legs":
        d.rounded_rectangle([P(64), P(24), P(118), P(232)], P(20), fill=255)
        d.rounded_rectangle([P(138), P(40), P(192), P(232)], P(20), fill=255)
    return m, det


def fracture(name):
    """Jagged break outline: the shard is the part cut by this polygon."""
    r = random.Random("break-" + name)
    n = r.randint(9, 13)
    pts = []
    for i in range(n):
        a = 2 * math.pi * i / n + r.uniform(-0.18, 0.18)
        rad = r.uniform(78, 118)
        pts.append((P(128 + rad * math.cos(a)), P(128 + rad * math.sin(a) * r.uniform(0.85, 1.05))))
    m = Image.new("L", (P(N), P(N)), 0)
    ImageDraw.Draw(m).polygon(pts, fill=255)
    return m


def details(d, det, name):
    ink = (70, 70, 70, 150); hi = (255, 255, 255, 120)
    for kind, a in det:
        if kind == "hline":
            d.line([(P(10), P(a)), (P(246), P(a))], fill=ink, width=P(3)); d.line([(P(10), P(a + 3)), (P(246), P(a + 3))], fill=hi, width=P(2))
        elif kind == "vline":
            d.line([(P(a), P(10)), (P(a), P(246))], fill=ink, width=P(3))
        elif kind == "arc":
            cx, cy, rr, a0, a1 = a
            d.arc([P(cx - rr), P(cy - rr), P(cx + rr), P(cy + rr)], a0, a1, fill=ink, width=P(3))
        elif kind == "eye":
            x, y = a
            d.ellipse([P(x - 20), P(y - 9), P(x + 20), P(y + 9)], outline=ink, width=P(4))
            d.ellipse([P(x - 6), P(y - 6), P(x + 6), P(y + 6)], fill=ink)
        elif kind == "nose":
            d.line([(P(128), P(112)), (P(122), P(160)), (P(136), P(162))], fill=ink, width=P(4))
        elif kind == "beads":
            for ang in range(36, 150, 12):
                for rr in (88, 122, 158):
                    x = 128 + rr * math.cos(math.radians(ang)); y = 40 + rr * math.sin(math.radians(ang))
                    d.ellipse([P(x - 5), P(y - 5), P(x + 5), P(y + 5)], fill=(90, 90, 90, 120))
        elif kind == "rring":
            x0, y0, x1, y1, rr = a
            d.rounded_rectangle([P(x0), P(y0), P(x1), P(y1)], P(rr), outline=ink, width=P(4))
        elif kind == "frame":
            d.rectangle([P(a), P(a), P(256 - a), P(256 - a)], outline=ink, width=P(3))
        elif kind == "lcorner":
            d.line([(P(60), P(220)), (P(60), P(60)), (P(220), P(60))], fill=ink, width=P(4))
        elif kind == "well":
            cx, cy, rr = a
            d.ellipse([P(cx - rr), P(cy - rr), P(cx + rr), P(cy + rr)], fill=(120, 120, 120, 255))
            d.ellipse([P(cx - rr + 6), P(cy - rr + 6), P(cx + rr - 6), P(cy + rr - 6)], fill=(165, 165, 165, 255))
        elif kind == "vshade":
            for x, v in ((74, 210), (182, 150)):
                d.line([(P(x), P(40)), (P(x), P(216))], fill=(v, v, v, 90), width=P(10))


def shard(name, out):
    pm, det = part(name)
    shape = ImageChops.multiply(pm, fracture(name))
    bbox = shape.getbbox()
    # centre the fragment in the canvas, leaving room for the edge underneath
    frag = Image.new("L", shape.size, 0)
    ox = (P(N) - (bbox[2] - bbox[0])) // 2 - bbox[0] - P(4)
    oy = (P(N) - (bbox[3] - bbox[1])) // 2 - bbox[1] - P(5)
    frag.paste(shape, (ox, oy))

    # top face: light from the top left
    grad = Image.new("L", frag.size, 0); gd = ImageDraw.Draw(grad)
    for i in range(0, P(N) * 2, S):
        v = int(250 - 75 * i / (P(N) * 2))
        gd.line([(i, 0), (0, i)], fill=v, width=S * 2)
    top = Image.merge("RGBA", (grad, grad, grad, frag))
    # detail lines are drawn in the part's own coordinates, then moved with the fragment
    raw = Image.new("RGBA", frag.size, (0, 0, 0, 0))
    details(ImageDraw.Draw(raw), det, name)
    detail_layer = Image.new("RGBA", frag.size, (0, 0, 0, 0)); detail_layer.paste(raw, (ox, oy))
    clear = Image.new("RGBA", frag.size, (0, 0, 0, 0))
    top = Image.alpha_composite(top, Image.composite(detail_layer, clear, frag))
    # crack
    r = random.Random("crack-" + name)
    bb = frag.getbbox()
    x, y = r.uniform(bb[0], bb[2]), bb[1] + (bb[3] - bb[1]) * 0.3
    pts = [(x, y)]
    for _ in range(5):
        x += r.uniform(-P(14), P(14)); y += r.uniform(P(10), P(22)); pts.append((x, y))
    crack = Image.new("RGBA", frag.size, (0, 0, 0, 0))
    ImageDraw.Draw(crack).line(pts, fill=(60, 60, 60, 160), width=P(2))
    top = Image.alpha_composite(top, Image.composite(crack, Image.new("RGBA", frag.size, (0, 0, 0, 0)), frag))

    # broken edge underneath (thickness), then a soft outline
    edge = frag.transform(frag.size, Image.AFFINE, (1, 0, -P(7), 0, 1, -P(9)))
    under = Image.merge("RGBA", (Image.new("L", frag.size, 128),) * 3 + (edge,))
    outline = Image.merge("RGBA", (Image.new("L", frag.size, 85),) * 3 + (ImageChops.lighter(frag, edge).filter(ImageFilter.MaxFilter(9)),))
    im = Image.alpha_composite(Image.new("RGBA", frag.size, (0, 0, 0, 0)), outline)
    im = Image.alpha_composite(im, under)
    im = Image.alpha_composite(im, top)
    os.makedirs(os.path.join(out, "Shards"), exist_ok=True)
    im.resize((N, N), Image.LANCZOS).save(os.path.join(out, "Shards", "shard_%s.png" % name))


def mark(name, out):
    """Centred, bold markings (drawn over the shard in the case sheet)."""
    im = Image.new("RGBA", (P(N), P(N)), (0, 0, 0, 0)); d = ImageDraw.Draw(im)
    teal, ink = (28, 70, 120, 235), (55, 40, 28, 235)   # dark blue paint reads on every material, faience too
    if name == "glyph":
        for i, x in enumerate(range(72, 184, 28)):
            if i % 2: d.ellipse([P(x), P(112), P(x + 18), P(130)], fill=teal)
            else: d.rectangle([P(x), P(108), P(x + 16), P(134)], fill=teal)
        d.line([(P(66), P(146)), (P(190), P(146))], fill=teal, width=P(5))
    elif name == "lotus":
        for x in (88, 128, 168):
            d.polygon([(P(x - 16), P(146)), (P(x), P(96)), (P(x + 16), P(146))], fill=teal)
            d.ellipse([P(x - 6), P(140), P(x + 6), P(152)], fill=teal)
        d.line([(P(62), P(152)), (P(194), P(152))], fill=teal, width=P(5))
    elif name == "cartouche":
        d.rounded_rectangle([P(92), P(78), P(164), P(166)], P(34), outline=ink, width=P(7))
        d.line([(P(88), P(176)), (P(168), P(176))], fill=ink, width=P(7))
        d.ellipse([P(118), P(98), P(138), P(118)], outline=ink, width=P(4))
        d.line([(P(110), P(138)), (P(146), P(138))], fill=ink, width=P(4))
    elif name == "eyes":
        for x in (96, 160):
            d.ellipse([P(x - 24), P(112), P(x + 24), P(138)], outline=ink, width=P(6))
            d.ellipse([P(x - 8), P(117), P(x + 8), P(133)], fill=ink)
            d.line([(P(x - 24), P(104)), (P(x + 24), P(100))], fill=ink, width=P(5))
    elif name == "laurel":       # Hall II: a laurel wreath branch, two rows of leaves on a curved stem
        green = (52, 96, 48, 235)
        stem = [(P(70 + 116 * t), P(150 - 52 * math.sin(math.pi * t * 0.9))) for t in [i / 20 for i in range(21)]]
        d.line(stem, fill=green, width=P(5))
        for i in range(1, 21, 3):
            x, y = stem[i][0] / S, stem[i][1] / S
            for side in (-1, 1):            # an almond leaf leaning forward along the stem
                vx, vy = 0.62, side * 0.78
                nx, ny = -vy, vx
                pts = []
                for k in range(13):
                    t = k / 12
                    wdt = 8 * math.sin(math.pi * t)
                    pts.append((x + vx * 24 * t + nx * wdt, y + vy * 24 * t + ny * wdt))
                for k in range(11, 0, -1):
                    t = k / 12
                    wdt = 8 * math.sin(math.pi * t)
                    pts.append((x + vx * 24 * t - nx * wdt, y + vy * 24 * t - ny * wdt))
                d.polygon([(P(a), P(b)) for a, b in pts], fill=green)
    elif name == "letters":      # Hall II: carved Roman capitals, S P Q R, as straight and round strokes
        w = P(6)
        x0, y0, y1 = 64, 104, 148
        # S
        d.arc([P(x0), P(y0), P(x0 + 24), P(y0 + 24)], 90, 360, fill=ink, width=w)
        d.arc([P(x0), P(y0 + 20), P(x0 + 24), P(y1)], 270, 180, fill=ink, width=w)
        # P
        x = x0 + 34
        d.line([(P(x), P(y0)), (P(x), P(y1))], fill=ink, width=w)
        d.arc([P(x - 12), P(y0), P(x + 22), P(y0 + 26)], 270, 90, fill=ink, width=w)
        # Q
        x = x0 + 66
        d.ellipse([P(x), P(y0), P(x + 30), P(y1)], outline=ink, width=w)
        d.line([(P(x + 18), P(y1 - 12)), (P(x + 34), P(y1 + 4))], fill=ink, width=w)
        # R
        x = x0 + 106
        d.line([(P(x), P(y0)), (P(x), P(y1))], fill=ink, width=w)
        d.arc([P(x - 12), P(y0), P(x + 22), P(y0 + 26)], 270, 90, fill=ink, width=w)
        d.line([(P(x + 4), P(y0 + 24)), (P(x + 22), P(y1))], fill=ink, width=w)
        d.line([(P(x0 - 4), P(y1 + 12)), (P(x0 + 134), P(y1 + 12))], fill=ink, width=P(4))
    im.resize((N, N), Image.LANCZOS).save(os.path.join(out, "Shards", "mark_%s.png" % name))


MARKS = ("plain", "glyph", "lotus", "cartouche", "eyes", "laurel", "letters")


def main(out, only_marks=None):
    if only_marks is None:
        for s in SHAPES:
            shard(s, out)
    for m in only_marks or MARKS:
        mark(m, out)
    print("wrote %d shards and %d marks to %s/Shards" % (0 if only_marks else len(SHAPES), len(only_marks or MARKS), out))


if __name__ == "__main__":
    # --marks laurel,letters  redraws only those marks (leaves the shard pictures untouched)
    args = [a for a in sys.argv[1:] if not a.startswith("--marks")]
    only = next((a.split("=", 1)[1].split(",") for a in sys.argv[1:] if a.startswith("--marks=")), None)
    main(args[0] if args else "Assets/Resources", only)
