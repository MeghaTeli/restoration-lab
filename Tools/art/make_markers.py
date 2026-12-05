#!/usr/bin/env python3
"""Draw the floor markers that sit under every station (bench, crate, pedestal, desk, booth, cabinet),
so stations never blend into the floor. One white image per footprint size; Unity tints it per station type.

    python Tools/art/make_markers.py Assets/Art/Markers

Each image is the station's footprint as an isometric parallelogram (2:1, 128 px per half tile),
with a soft fill and a solid rounded border. Imported with pivot Center and 256 px per unit
(SpriteImportRules), so SceneBuilder places it at the footprint's centre cell.
"""
import os, sys
from PIL import Image, ImageDraw, ImageFilter

SIZES = [(1, 1), (2, 1), (1, 2), (2, 2), (1, 3), (3, 1)]
SS = 4            # supersampling for smooth edges
HALF_W, HALF_H = 128, 64
INSET = 0.10      # leave a small gap to the footprint edge (in cells)


def corners(w, h, inset):
    # footprint corners in cell space, then to pixels; origin = top-left of the image
    c0, r0, c1, r1 = inset, inset, w - inset, h - inset
    pts = [(c0, r0), (c1, r0), (c1, r1), (c0, r1)]
    ox = h * HALF_W  # x of cell-space origin (0,0) corner
    return [((c - r) * HALF_W + ox, (c + r) * HALF_H) for c, r in pts]


def draw(w, h):
    W, H = (w + h) * HALF_W, (w + h) * HALF_H
    big = Image.new("RGBA", (W * SS, H * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    outer = [(x * SS, y * SS) for x, y in corners(w, h, INSET)]
    inner = [(x * SS, y * SS) for x, y in corners(w, h, INSET + 0.09)]
    d.polygon(outer, fill=(255, 255, 255, 255))          # border colour
    d.polygon(inner, fill=(255, 255, 255, 95))           # soft fill
    big = big.filter(ImageFilter.GaussianBlur(SS * 0.8))  # rounded, soft corners
    return big.resize((W, H), Image.LANCZOS)


def main(out):
    os.makedirs(out, exist_ok=True)
    for w, h in SIZES:
        p = os.path.join(out, "pad_%dx%d.png" % (w, h))
        draw(w, h).save(p)
        print("wrote", p)


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/Art/Markers")
