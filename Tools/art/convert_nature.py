#!/usr/bin/env python3
"""Convert Kenney Nature Kit isometric renders (512x512, NE/NW/SE/SW) into the
Restoration Lab sprite convention: 256 px per cell width, bottom-centre pivot = the
cell's bottom vertex, files named <name>_<N|E|S|W>.png.
Optional sandstone recolour for the pale-blue stone pieces (suffix _sand).

  python convert_nature.py <nature-kit/Isometric> <out Assets/Art/Kenney/Nature/Isometric>
"""
import os, sys
from PIL import Image

TILE_W, ANCHOR = 130.0, (256, 348)        # measured on cliff_block_stone / ground_pathTile
S = 256.0 / TILE_W
FACING = {"NE": "N", "SE": "E", "SW": "S", "NW": "W"}   # swap if props face the wrong way

PLAIN = """tree_palm tree_palmTall tree_palmDetailedTall tree_palmBend tree_palmShort
cactus_tall cactus_short pot_large pot_small rock_smallA rock_smallC rock_largeA
tent_detailedOpen tent_smallOpen log_stack sign grass_large
crops_dirtSingle""".split()
SAND = """statue_block statue_column statue_columnDamaged statue_head statue_obelisk
statue_ring campfire_stones stone_largeA stone_tallA stone_smallA path_stone path_stoneCircle""".split()


def sandstone(im):
    r, g, b, a = im.split()
    lum = Image.merge("RGB", (r, g, b)).convert("L")
    warm = [Image.eval(lum, lambda v, k=k: min(255, int(v * k))) for k in (1.02, 0.86, 0.64)]
    return Image.merge("RGBA", (*warm, a))


OLIVE = """tree_palm tree_palmTall tree_palmDetailedTall tree_palmBend tree_palmShort
cactus_tall grass_large""".split()


def olive(im):
    """Swap Kenney's bright teal foliage for a dusty desert olive; leave trunks alone."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and g > r + 20 and b > r:          # teal-ish pixel
                v = (r + g + b) / 3 / 160.0
                px[x, y] = (int(min(255, 118 * v)), int(min(255, 134 * v)), int(min(255, 74 * v)), a)
    return im


def convert(src, dst, sand):
    im = Image.open(src).convert("RGBA")
    l, t, rgt, btm = im.getbbox()
    if btm > ANCHOR[1] + 2:
        print("  skip (spills below its cell):", os.path.basename(src)); return False
    if sand == "olive": im = olive(im)
    elif sand: im = sandstone(im)
    im = im.resize((round(512 * S), round(512 * S)), Image.LANCZOS)
    ax, ay = ANCHOR[0] * S, ANCHOR[1] * S
    half = max(128, int(max(ax - l * S, rgt * S - ax)) + 2)
    top = max(0, int(t * S) - 2)
    out = im.crop((int(ax - half), top, int(ax + half), int(ay)))
    out.save(dst)
    return True


def main(src_dir, out_dir):
    os.makedirs(out_dir, exist_ok=True)
    n = 0
    for names, sand in ((PLAIN, False), (SAND, True), (OLIVE, "olive")):
        for name in names:
            for kf, f in FACING.items():
                p = os.path.join(src_dir, f"{name}_{kf}.png")
                if not os.path.exists(p): print("  missing", p); continue
                suffix = "_olive" if sand == "olive" else "_sand" if sand else ""
                outname = f"{name}{suffix}_{f}.png"
                n += convert(p, os.path.join(out_dir, outname), sand)
    print("wrote", n, "sprites to", out_dir)


if __name__ == "__main__":
    main(*sys.argv[1:3])
