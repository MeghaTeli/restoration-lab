#!/usr/bin/env python3
"""Thought clouds and reaction faces for people in the hall (own work, drawn in code).

    python -I Tools/art/make_bubbles.py Assets/Resources/UI

Writes into the folder (Resources/UI, imported as UI sprites by SpriteImportRules):
  cloud.png         thought cloud with two small puffs trailing down to the person (a collector's wish, reactions)
  react_heart.png   loves a display          react_happy.png  enjoys it
  react_wow.png     amazed (a new artifact)  react_frown.png  litter nearby
  react_angry.png   the museum is closed for cleaning, or a collector who waited in vain
  react_coin.png    a collector who got their piece
"""
import os, sys, math
from PIL import Image, ImageDraw

INK = (43, 33, 24, 255)
CREAM = (255, 250, 241, 255)
SS = 4                                            # draw 4x, shrink once: smooth edges


def save(img, out, name, size):
    img.resize(size, Image.LANCZOS).save(os.path.join(out, name), optimize=True)


def cloud(out):
    W, H = 256 * SS, 224 * SS
    im = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # puffs around an oval (the body), then the two trailing puffs; outline first, fill second
    cx, cy, rx, ry = W * 0.5, H * 0.41, W * 0.26, H * 0.20
    puffs = []
    for i in range(9):
        a = i / 9 * 2 * math.pi
        puffs.append((cx + math.cos(a) * rx, cy + math.sin(a) * ry, W * (0.125 if i % 2 else 0.14)))
    puffs.append((cx, cy, W * 0.27))
    trail = [(W * 0.31, H * 0.77, W * 0.05), (W * 0.22, H * 0.88, W * 0.032)]
    line = 9 * SS
    for x, y, r in puffs + trail:
        d.ellipse((x - r - line, y - r * 0.92 - line, x + r + line, y + r * 0.92 + line), fill=INK)
    for x, y, r in puffs + trail:
        d.ellipse((x - r, y - r * 0.92, x + r, y + r * 0.92), fill=CREAM)
    save(im, out, "cloud.png", (256, 224))


def face(out, name, colour, mouth, eyes="dots", extra=None):
    S = 128 * SS
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    m = 6 * SS
    d.ellipse((m, m, S - m, S - m), fill=INK)
    d.ellipse((m + 6 * SS, m + 6 * SS, S - m - 6 * SS, S - m - 6 * SS), fill=colour)
    ex, ey, er = S * 0.34, S * 0.40, S * 0.065
    if eyes == "dots":
        for x in (ex, S - ex):
            d.ellipse((x - er, ey - er * 1.3, x + er, ey + er * 1.3), fill=INK)
    elif eyes == "wide":
        for x in (ex, S - ex):
            d.ellipse((x - er * 1.5, ey - er * 1.7, x + er * 1.5, ey + er * 1.7), fill=CREAM)
            d.ellipse((x - er * 0.8, ey - er * 0.9, x + er * 0.8, ey + er * 0.9), fill=INK)
    elif eyes == "angry":
        for x, s in ((ex, 1), (S - ex, -1)):
            d.ellipse((x - er, ey - er + 8 * SS, x + er, ey + er + 8 * SS), fill=INK)
            d.line((x - er * 2 * s, ey - er * 1.8, x + er * 1.2 * s, ey - er * 0.2), fill=INK, width=7 * SS)
    w = 8 * SS
    if mouth == "smile":
        d.arc((S * 0.28, S * 0.36, S * 0.72, S * 0.76), 20, 160, fill=INK, width=w)
    elif mouth == "frown":
        d.arc((S * 0.30, S * 0.62, S * 0.70, S * 0.92), 200, 340, fill=INK, width=w)
    elif mouth == "o":
        d.ellipse((S * 0.42, S * 0.60, S * 0.58, S * 0.80), fill=INK)
    elif mouth == "flat":
        d.line((S * 0.34, S * 0.72, S * 0.66, S * 0.70), fill=INK, width=w)
    if extra:
        extra(d, S)
    save(im, out, name, (128, 128))


def heart(out):
    S = 128 * SS
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)

    def shape(grow, fill):
        r = S * 0.22 + grow
        d.ellipse((S * 0.30 - r, S * 0.38 - r, S * 0.30 + r, S * 0.38 + r), fill=fill)
        d.ellipse((S * 0.70 - r, S * 0.38 - r, S * 0.70 + r, S * 0.38 + r), fill=fill)
        d.polygon([(S * 0.08 - grow * 0.7, S * 0.47), (S * 0.92 + grow * 0.7, S * 0.47), (S * 0.5, S * 0.90 + grow)], fill=fill)
    shape(7 * SS, INK)
    shape(0, (214, 69, 80, 255))
    d.ellipse((S * 0.20, S * 0.26, S * 0.32, S * 0.36), fill=(255, 255, 255, 150))
    save(im, out, "react_heart.png", (128, 128))


def coin(out):
    S = 128 * SS
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    m = 8 * SS
    d.ellipse((m, m, S - m, S - m), fill=INK)
    d.ellipse((m + 7 * SS, m + 7 * SS, S - m - 7 * SS, S - m - 7 * SS), fill=(233, 180, 76, 255))
    d.ellipse((S * 0.26, S * 0.26, S * 0.74, S * 0.74), outline=(190, 135, 40, 255), width=6 * SS)
    d.line((S * 0.5, S * 0.34, S * 0.5, S * 0.66), fill=(190, 135, 40, 255), width=9 * SS)
    save(im, out, "react_coin.png", (128, 128))


def main(out):
    os.makedirs(out, exist_ok=True)
    cloud(out)
    heart(out)
    coin(out)
    yellow, blue, red = (246, 205, 92, 255), (150, 185, 214, 255), (226, 104, 84, 255)
    face(out, "react_happy.png", yellow, "smile")
    face(out, "react_wow.png", yellow, "o", eyes="wide")
    face(out, "react_frown.png", blue, "frown")
    face(out, "react_angry.png", red, "frown", eyes="angry")
    for n in ("cloud", "react_heart", "react_happy", "react_wow", "react_frown", "react_angry", "react_coin"):
        print("wrote", os.path.join(out, n + ".png"))


if __name__ == "__main__":
    if len(sys.argv) != 2:
        sys.exit(__doc__)
    main(sys.argv[1])
