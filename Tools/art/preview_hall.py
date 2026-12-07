#!/usr/bin/env python3
"""Render a preview of a hall layout with the real Kenney sprites, using exactly the
same placement maths as HallBuilder.cs and IsoMath.cs. Use it to check a layout
before building it in Unity.

    python Tools/art/preview_hall.py Assets/Resources/Halls/hall_egypt.txt Assets/Art/Kenney hall_preview.png

Placement rules (identical in C#):
  * cell (c, r) diamond centre in world units:  x = (c - r) * 0.5,  y = -(c + r) * 0.25
  * every Kenney sprite is 256 x 512 px, 256 px per unit, pivot = bottom centre, and the
    bottom centre is the bottom vertex of the cell diamond = centre + (0, -0.25)
  * Kenney props repeat in every cell of their footprint; Own: sprites (or the Prototype slab standing in for them) are placed once at
    the bottom vertex of the footprint's front cell
  * draw order: floor first, then everything else by pivot y (higher y = further back = first)
"""
import os, sys
from PIL import Image, ImageDraw

PPU = 256


def parse(path):
    sec, data = None, {"floor": [], "objects": [], "legend": {}, "walls": {}, "tiles": {}}
    for raw in open(path, encoding="utf-8"):
        line = raw.rstrip("\n")
        if not line.strip() or line.lstrip().startswith("#"):
            continue
        if line.startswith("["):
            sec = line.strip("[] "); continue
        if sec in ("floor", "objects"):
            data[sec].append(line.strip())
        elif sec == "legend":
            g, role, size, sprite, facing, blocks = line.split()
            w, h = map(int, size.split("x"))
            data["legend"][g] = dict(role=role, w=w, h=h, sprite=sprite, facing=facing, blocks=blocks)
        elif sec == "tiles":
            k, sprite, tint = line.split()
            data["tiles"][k] = (sprite, tuple(int(tint[i:i + 2], 16) for i in (0, 2, 4)))
        elif sec == "walls":
            k, sprite, arg = line.split()
            data["walls"][k] = (sprite, arg)
    return data


def cell_bottom(c, r):
    return ((c - r) * 0.5, -(c + r) * 0.25 - 0.25)


# Kenney stand-ins for Own: props that are not painted yet (same table as STAND_INS in SceneBuilder.cs).
# own name -> (pack, sprite, facing, scale)
STAND_INS = {
    "pedestal": ("Dungeon", "stoneColumn", "S", 1.0),
    "ticket_booth": ("Library", "longTableDecorated", "S", 1.6),
    "cash_pile": ("Dungeon", "chestOpen", "S", 1.0),
    "palm": ("Library", "candleStandDouble", "S", 1.0),
    "mound": ("Dungeon", "woodenPile", "S", 1.2),
}


def scaled(im, s):
    if s == 1.0:
        return im
    w, h = int(im.width * s), int(im.height * s)
    return im.resize((w, h), Image.LANCZOS)


def load(kenney, sprite, facing, cache={}):
    pack, name = sprite.split(":")
    key = (pack, name, facing)
    if key in cache:
        return cache[key]
    if pack in ("Own", "Art"):
        im = None
        own = os.path.join(os.path.dirname(kenney), "Sprites", "Props" if pack == "Own" else "Rendered", name + ".png")
        if os.path.exists(own):
            im = Image.open(own).convert("RGBA")
        elif name in STAND_INS:
            sp, sn, sf, ss = STAND_INS[name]
            p = os.path.join(kenney, sp, "Isometric", "%s_%s.png" % (sn, sf))
            if os.path.exists(p):
                im = scaled(Image.open(p).convert("RGBA"), ss)
    else:
        p = os.path.join(kenney, pack, "Isometric", "%s_%s.png" % (name, facing))
        im = Image.open(p).convert("RGBA") if os.path.exists(p) else None
    if im is None:  # placeholder: prototype block, like HallBuilder does
        p = os.path.join(kenney, "Prototype", "Isometric", "slab_%s.png" % facing)
        im = Image.open(p).convert("RGBA") if os.path.exists(p) else Image.new("RGBA", (256, 512))
    cache[key] = im
    return im


def tinted(im, rgb, cache={}):
    key = (id(im), rgb)
    if key not in cache:
        r, g, b, a = im.split()
        r = r.point(lambda v: v * rgb[0] // 255); g = g.point(lambda v: v * rgb[1] // 255); b = b.point(lambda v: v * rgb[2] // 255)
        cache[key] = Image.merge("RGBA", (r, g, b, a))
    return cache[key]


def main(layout, kenney, out, outside=None):
    d = parse(layout)
    items = []  # (pivot_y, layer, x, y, image); layer -1 = desert ground, 0 = hall floor, 0.5 = markers, 1 = props
    if outside:  # desert around the hall (Tools/art/make_outside.py)
        section = None
        for line in open(outside, encoding="utf-8"):
            line = line.split("#")[0].strip()
            if not line: continue
            if line.startswith("["): section = line[1:-1]; continue
            c, r, name = line.split()
            x, y = cell_bottom(int(c), int(r))
            items.append((y, -1 if section == "ground" else 1, x, y, load(kenney, "Art:" + name, "N")))
    for r, row in enumerate(d["floor"]):
        for c, ch in enumerate(row):
            if ch == "_":          # no floor: the desert between the halls
                continue
            x, y = cell_bottom(c, r)
            sprite, tint = d["tiles"][ch]
            items.append((y, 0, x, y, tinted(load(kenney, sprite, "N"), tint)))
    for r, row in enumerate(d["objects"]):
        for c, ch in enumerate(row):
            if ch in ".+":
                continue
            L = d["legend"][ch]
            im = load(kenney, L["sprite"], L["facing"])
            if L["sprite"].startswith(("Own:", "Art:")):
                x, y = cell_bottom(c + L["w"] - 1, r + L["h"] - 1)
                items.append((y, 1, x, y, im))
            else:
                for dr in range(L["h"]):
                    for dc in range(L["w"]):
                        x, y = cell_bottom(c + dc, r + dr)
                        items.append((y, 1, x, y, im))
    # coloured floor markers under stations (same colours as SceneBuilder.MarkerColor)
    marker_dir = os.path.join(os.path.dirname(kenney), "Markers")
    colors = {"crate": (255, 140, 38, 242), "bench": (38, 217, 204, 242), "bench2": (38, 217, 204, 115),
              "desk": (178, 128, 255, 242), "booth": (89, 230, 102, 242), "pedestal": (255, 209, 77, 242),
              "cabinet": (255, 209, 77, 242)}
    for r, row in enumerate(d["objects"]):
        for c, ch in enumerate(row):
            if ch in ".+":
                continue
            L = d["legend"][ch]
            mp = os.path.join(marker_dir, "pad_%dx%d.png" % (L["w"], L["h"]))
            if L["role"] in colors and os.path.exists(mp):
                pad = Image.open(mp).convert("RGBA")
                col = colors[L["role"]]
                tint = Image.new("RGBA", pad.size, col[:3] + (255,))
                alpha = pad.getchannel("A").point(lambda v: v * col[3] // 255)
                tint.putalpha(alpha)
                cx, cy = (c + (L["w"] - 1) / 2 - (r + (L["h"] - 1) / 2)) * 0.5, -(c + (L["w"] - 1) / 2 + r + (L["h"] - 1) / 2) * 0.25
                # centre pivot: shift so the image centre lands on (cx, cy); layer 0.5 = above floor, below props
                items.append((cy + 0.5 + 1000, 0.5, cx, cy - pad.height / 2 / PPU, tint, pad.width))
    fl = d["floor"]
    rs, rf = d["walls"]["right"]
    ls, lf = d["walls"]["left"]
    for c in range(len(fl[0])):  # back-right wall: outside row r = -1, wherever row 0 has floor
        if fl[0][c] != "_":
            x, y = cell_bottom(c, -1)
            items.append((y, 1, x, y, load(kenney, rs, rf)))
    for r in range(len(fl)):  # back-left wall: outside column c = -1
        if fl[r][0] != "_":
            x, y = cell_bottom(-1, r)
            items.append((y, 1, x, y, load(kenney, ls, lf)))
    # canvas: the museum floor plus a few cells of desert round it
    pad = 9 if outside else 1
    xs = [(c - r) * 0.5 for c in (-pad, len(fl[0]) + pad) for r in (-pad, len(fl) + pad)]
    ys = [-(c + r) * 0.25 for c in (-pad, len(fl[0]) + pad) for r in (-pad, len(fl) + pad)]
    W, H = int((max(xs) - min(xs)) * PPU) + 64, int((max(ys) - min(ys)) * PPU) + 512
    ox, oy = int(-min(xs) * PPU) + 32, int(max(ys) * PPU) + 480
    img = Image.new("RGBA", (W, H), (233, 211, 166, 255) if outside else (58, 44, 36, 255))
    rank = {-1: 0, 0: 1, 0.5: 2, 1: 3}
    items.sort(key=lambda t: (rank[t[1]], -t[0]))
    for it in items:
        _, layer, x, y, im = it[:5]
        px, py = ox + x * PPU, oy - y * PPU
        img.alpha_composite(im, (int(px - im.width / 2), int(py - im.height)))
    img = img.convert("RGB")
    img.thumbnail((1600, 1600))
    img.save(out)
    print("wrote", out, img.size)


if __name__ == "__main__":
    main(*sys.argv[1:5])
