#!/usr/bin/env python3
"""Store art for itch.io and the game's own icon (guide Day 29), made from the game's own art.

    python -I Tools/art/preview_hall.py Assets/Resources/Halls/hall_egypt.txt Assets/Art/Kenney <hall.png> Assets/Resources/Halls/outside_egypt.txt
    python -I Tools/art/make_store_art.py <hall.png> . docs/Store

<hall.png> is the whole-museum render from preview_hall.py; "." is the project folder (the jar render and the
fonts are read from it). Writes into the output folder:
  app_icon.png     512 x 512, alpha: the canopic jar (M2, rendered 4x) on a teal disc. Also the Windows .exe icon.
  itch_cover.png   630 x 500: the museum, the title in Fredoka, the jar.
  itch_banner.png  1260 x 300: a wide crop of the museum with the title, for the top of the itch.io page.
"""
import os, sys
from PIL import Image, ImageDraw, ImageFilter, ImageFont

TEAL, TEAL_DARK = (42, 157, 143), (29, 110, 104)
GOLD, CREAM, INK = (233, 180, 76), (255, 250, 241), (43, 33, 24)


def jar(project, height):
    im = Image.open(os.path.join(project, "Assets/Resources/ArtifactPieces/M2.png")).convert("RGBA")
    im = im.crop(im.getbbox())
    w = round(im.width * height / im.height)
    return im.resize((w, height), Image.LANCZOS)


def shadow(img, blur, alpha):
    """A soft dark shadow shaped like img's alpha."""
    a = img.getchannel("A").point(lambda v: v * alpha // 255)
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sh.putalpha(a)
    return sh.filter(ImageFilter.GaussianBlur(blur))


def icon(project, out):
    S = 2048                                        # draw big, shrink once: smooth edges
    im = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse((64, 64, S - 64, S - 64), fill=TEAL_DARK)
    d.ellipse((64, 40, S - 64, S - 88), fill=TEAL)
    d.ellipse((150, 120, S - 150, S - 170), outline=GOLD, width=34)
    j = jar(project, 1460)
    x, y = (S - j.width) // 2, (S - j.height) // 2 - 20
    im.alpha_composite(shadow(j, 30, 120), (x + 30, y + 40))
    im.alpha_composite(j, (x, y))
    im.resize((512, 512), Image.LANCZOS).save(os.path.join(out, "app_icon.png"), optimize=True)


def font(project, size):
    return ImageFont.truetype(os.path.join(project, "Assets/Resources/Fonts/Fredoka-SemiBold.ttf"), size)


def title(d, xy, text, f, anchor="la"):
    x, y = xy
    for dx, dy in ((0, 6), (3, 6), (-3, 6)):
        d.text((x + dx, y + dy), text, font=f, fill=(0, 0, 0, 110), anchor=anchor)
    d.text(xy, text, font=f, fill=CREAM, anchor=anchor, stroke_width=max(2, f.size // 18), stroke_fill=INK)


def cover_from(hall, w, h, focus, zoom):
    """Crop the hall render around focus (0..1 of its size) so it fills w x h at the given zoom."""
    cw, ch = w / zoom, h / zoom
    fx, fy = focus[0] * hall.width, focus[1] * hall.height
    box = (fx - cw / 2, fy - ch / 2, fx + cw / 2, fy + ch / 2)
    return hall.resize((round(hall.width * zoom), round(hall.height * zoom)), Image.LANCZOS) \
               .crop(tuple(round(v * zoom) for v in box))


def band(img, top, height, alpha):
    """A dark gradient behind the title so it reads on any part of the render."""
    g = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(g)
    for i in range(height):
        a = int(alpha * (1 - i / height) if top else alpha * i / height)
        y = i if top else img.height - height + i
        d.line((0, y, img.width, y), fill=(30, 22, 14, a))
    img.alpha_composite(g)


def cover(project, hall, out):
    im = cover_from(hall, 630, 500, (0.47, 0.46), 0.95).convert("RGBA")
    band(im, top=True, height=200, alpha=200)
    d = ImageDraw.Draw(im)
    title(d, (32, 26), "Restoration", font(project, 74))
    title(d, (36, 104), "Lab", font(project, 74))
    d.text((38, 196), "Rebuild ancient artifacts.\nExpose the forgeries.", font=font(project, 24), fill=CREAM, spacing=6,
           stroke_width=3, stroke_fill=INK)
    j = jar(project, 250)
    x, y = 630 - j.width - 34, 500 - j.height - 22
    im.alpha_composite(shadow(j, 10, 150), (x + 10, y + 14))
    im.alpha_composite(j, (x, y))
    im.convert("RGB").save(os.path.join(out, "itch_cover.png"), optimize=True)


def banner(project, hall, out):
    im = cover_from(hall, 1260, 300, (0.5, 0.45), 1.35).convert("RGBA")
    band(im, top=False, height=300, alpha=170)
    d = ImageDraw.Draw(im)
    title(d, (630, 150), "Restoration Lab", font(project, 96), anchor="mm")
    im.convert("RGB").save(os.path.join(out, "itch_banner.png"), optimize=True)


def main(hall_png, project, out):
    os.makedirs(out, exist_ok=True)
    hall = Image.open(hall_png).convert("RGBA")
    icon(project, out)
    cover(project, hall, out)
    banner(project, hall, out)
    for n in ("app_icon.png", "itch_cover.png", "itch_banner.png"):
        p = os.path.join(out, n)
        print(f"wrote {p}  {Image.open(p).size}  {os.path.getsize(p) // 1024} KB")


if __name__ == "__main__":
    if len(sys.argv) != 4:
        sys.exit(__doc__)
    main(*sys.argv[1:4])
