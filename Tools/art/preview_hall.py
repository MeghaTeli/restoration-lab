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


def load(kenney, sprite, facing, cache={}):
    pack, name = sprite.split(":")
    key = (pack, name, facing)
    if key in cache:
        return cache[key]
    if pack == "Own":
        im = None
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


def main(layout, kenney, out):
    d = parse(layout)
    items = []  # (pivot_y, layer, x, y, image)
    for r, row in enumerate(d["floor"]):
        for c, ch in enumerate(row):
            x, y = cell_bottom(c, r)
            sprite, tint = d["tiles"][ch]
            items.append((y, 0, x, y, tinted(load(kenney, sprite, "N"), tint)))
    for r, row in enumerate(d["objects"]):
        for c, ch in enumerate(row):
            if ch in ".+":
                continue
            L = d["legend"][ch]
            im = load(kenney, L["sprite"], L["facing"])
            if L["sprite"].startswith("Own:"):
                x, y = cell_bottom(c + L["w"] - 1, r + L["h"] - 1)
                items.append((y, 1, x, y, im))
            else:
                for dr in range(L["h"]):
                    for dc in range(L["w"]):
                        x, y = cell_bottom(c + dc, r + dr)
                        items.append((y, 1, x, y, im))
    n = len(d["floor"])
    rs, rf = d["walls"]["right"]
    ls, lf = d["walls"]["left"]
    for c in range(n):  # back-right wall: outside row r = -1
        x, y = cell_bottom(c, -1)
        items.append((y, 1, x, y, load(kenney, rs, rf)))
    for r in range(n):  # back-left wall: outside column c = -1
        x, y = cell_bottom(-1, r)
        items.append((y, 1, x, y, load(kenney, ls, lf)))
    W, H = int((n + 1) * PPU) + 64, int((n + 2) * PPU * 0.5) + 512
    ox, oy = W // 2, 400
    img = Image.new("RGBA", (W, H), (58, 44, 36, 255))
    items.sort(key=lambda t: (t[1] != 0, -t[0]))
    for _, layer, x, y, im in items:
        px, py = ox + x * PPU, oy - y * PPU
        img.alpha_composite(im, (int(px - im.width / 2), int(py - im.height)))
    img = img.convert("RGB")
    img.thumbnail((1600, 1600))
    img.save(out)
    print("wrote", out, img.size)


if __name__ == "__main__":
    main(*sys.argv[1:4])
