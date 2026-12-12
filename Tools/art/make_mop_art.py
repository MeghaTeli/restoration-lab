# Tools/art/make_mop_art.py
# Draws the cleaning art (Pillow, no downloads):
#   dirt_a.png, dirt_b.png - muddy patches with footprints, flattened to sit on an isometric floor tile
#   mop.png                - the mop the player carries
# Usage: python -I Tools/art/make_mop_art.py Assets/Resources/UI
import math
import random
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

S = 4  # supersampling


def dirt(seed, out):
    rnd = random.Random(seed)
    W, H = 200, 100
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    mud = (92, 66, 40)
    # a soft stain made of overlapping blobs, flattened 2:1 like the floor tiles
    for _ in range(9):
        cx = rnd.uniform(0.3, 0.7) * W
        cy = rnd.uniform(0.35, 0.65) * H
        rx = rnd.uniform(18, 34)
        ry = rx * 0.5
        a = rnd.randint(120, 175)
        d.ellipse([(cx - rx) * S, (cy - ry) * S, (cx + rx) * S, (cy + ry) * S], fill=mud + (a,))
    im = im.filter(ImageFilter.GaussianBlur(5 * S))
    d = ImageDraw.Draw(im)
    # muddy footprints walking across it
    ang = rnd.uniform(-0.5, 0.5)
    for i in range(4):
        t = i / 3.0
        x = W * (0.2 + 0.6 * t)
        y = H * (0.5 + 0.18 * math.sin(ang + t * 2)) + (8 if i % 2 else -8)
        d.ellipse([(x - 7) * S, (y - 3.5) * S, (x + 7) * S, (y + 3.5) * S], fill=(70, 48, 28, 200))
        d.ellipse([(x + 8) * S, (y - 2.5) * S, (x + 13) * S, (y + 2.5) * S], fill=(70, 48, 28, 190))
    # a few splashes
    for _ in range(7):
        x = rnd.uniform(0.12, 0.88) * W
        y = rnd.uniform(0.2, 0.8) * H
        r = rnd.uniform(1.5, 3.5)
        d.ellipse([(x - r) * S, (y - r * 0.6) * S, (x + r) * S, (y + r * 0.6) * S], fill=(80, 56, 32, 170))
    im.resize((W, H), Image.LANCZOS).save(out)


def mop(out):
    W = H = 128
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # handle: from top right down to the head
    d.line([(100 * S, 8 * S), (52 * S, 88 * S)], fill=(60, 40, 22, 255), width=11 * S)
    d.line([(100 * S, 8 * S), (52 * S, 88 * S)], fill=(176, 122, 70, 255), width=7 * S)
    # metal clamp
    d.rounded_rectangle([38 * S, 82 * S, 68 * S, 96 * S], radius=3 * S, fill=(120, 130, 140, 255), outline=(50, 55, 60, 255), width=2 * S)
    # mop strands
    for i in range(9):
        x0 = 40 + i * 3.2
        x1 = 22 + i * 8.5
        d.line([(x0 * S, 94 * S), (x1 * S, 122 * S)], fill=(70, 90, 110, 255), width=7 * S)
        d.line([(x0 * S, 94 * S), (x1 * S, 122 * S)], fill=(150, 200, 230, 255), width=4 * S)
    im.resize((W, H), Image.LANCZOS).save(out)


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    dirt(7, out / "dirt_a.png")
    dirt(23, out / "dirt_b.png")
    mop(out / "mop.png")
    print("wrote", ", ".join(p.name for p in sorted(out.glob("dirt_*.png"))), "and mop.png")


if __name__ == "__main__":
    main()
