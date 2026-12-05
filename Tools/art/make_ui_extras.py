#!/usr/bin/env python3
"""Extra UI sprites for the Game UI design (Restoration Lab - Game UI.pdf), same style as make_art.py:
white shapes on transparent, tinted in Unity.

    python Tools/art/make_ui_extras.py Assets/Resources/UI

icon_up, icon_bag, icon_bench, icon_shovel, icon_box, icon_chest, icon_plus (128 px)
outline.png  rounded-rectangle border only (9-sliced by SpriteImportRules) for outlined cards and slots
"""
import os, sys
from PIL import Image, ImageDraw

S = 512          # draw size, scaled down to 128
W = 30           # stroke width at draw size


def new():
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    return im, ImageDraw.Draw(im)


def done(im, path, size=128):
    im.resize((size, size), Image.LANCZOS).save(path)
    print("wrote", path)


def icon_up(d):
    d.polygon([(256, 70), (420, 250), (316, 250), (316, 420), (196, 420), (196, 250), (92, 250)], fill="white")
    d.rounded_rectangle([96, 448, 416, 488], 18, fill="white")


def icon_bag(d):
    d.rounded_rectangle([90, 170, 422, 450], 50, fill="white")
    d.arc([170, 60, 342, 260], 180, 360, fill="white", width=W + 6)
    d.rounded_rectangle([206, 260, 306, 330], 14, fill=(0, 0, 0, 0))


def icon_bench(d):
    d.rounded_rectangle([60, 170, 452, 240], 18, fill="white")
    for x in (100, 372):
        d.rounded_rectangle([x, 230, x + 40, 440], 12, fill="white")
    d.rounded_rectangle([130, 320, 382, 350], 10, fill="white")
    d.rounded_rectangle([150, 100, 230, 170], 12, fill="white")


def icon_shovel(d):
    d.line([(150, 90), (330, 330)], fill="white", width=W + 8)
    d.rounded_rectangle([110, 60, 200, 110], 16, fill="white")
    d.polygon([(290, 300), (380, 230), (470, 360), (400, 450), (330, 430)], fill="white")


def icon_box(d):
    d.polygon([(256, 70), (450, 160), (256, 250), (62, 160)], fill="white")
    d.polygon([(62, 190), (240, 275), (240, 460), (62, 370)], fill="white")
    d.polygon([(450, 190), (272, 275), (272, 460), (450, 370)], fill="white")


def icon_chest(d):
    d.rounded_rectangle([70, 120, 442, 250], 60, fill="white")
    d.rounded_rectangle([70, 266, 442, 430], 24, fill="white")
    d.rounded_rectangle([226, 220, 286, 320], 14, fill=(0, 0, 0, 0))


def icon_plus(d):
    d.rounded_rectangle([216, 80, 296, 432], 30, fill="white")
    d.rounded_rectangle([80, 216, 432, 296], 30, fill="white")


def outline(path):
    # 96 px image, 32 px corners, 6 px border; Unity slices it with a 32 px border
    big = Image.new("RGBA", (384, 384), (0, 0, 0, 0))
    d = ImageDraw.Draw(big)
    d.rounded_rectangle([0, 0, 383, 383], 112, fill="white")
    d.rounded_rectangle([24, 24, 359, 359], 88, fill=(0, 0, 0, 0))
    big.resize((96, 96), Image.LANCZOS).save(path)
    print("wrote", path)


def main(out):
    os.makedirs(out, exist_ok=True)
    for name, fn in [("up", icon_up), ("bag", icon_bag), ("bench", icon_bench), ("shovel", icon_shovel),
                     ("box", icon_box), ("chest", icon_chest), ("plus", icon_plus)]:
        im, d = new()
        fn(d)
        done(im, os.path.join(out, "icon_%s.png" % name))
    outline(os.path.join(out, "outline.png"))


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources/UI")
