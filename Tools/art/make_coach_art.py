# Tools/art/make_coach_art.py
# The lesson pointer (Coach): a fat gold arrow pointing down, with a dark outline and a soft shadow, so it reads
# on any background. Usage: python -I Tools/art/make_coach_art.py Assets/Resources/UI
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

S = 4


def arrow(out):
    W = H = 128
    pts = [(44, 6), (84, 6), (84, 62), (112, 62), (64, 120), (16, 62), (44, 62)]
    big = [(x * S, y * S) for x, y in pts]
    shadow = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).polygon([(x + 5 * S, y + 6 * S) for x, y in big], fill=(0, 0, 0, 110))
    shadow = shadow.filter(ImageFilter.GaussianBlur(4 * S))
    im = Image.new("RGBA", (W * S, H * S), (0, 0, 0, 0))
    im.alpha_composite(shadow)
    d = ImageDraw.Draw(im)
    d.polygon(big, fill=(255, 200, 60, 255), outline=(70, 45, 20, 255), width=5 * S)
    # a lighter stripe for a bit of shine
    d.polygon([(52 * S, 14 * S), (62 * S, 14 * S), (62 * S, 66 * S), (52 * S, 66 * S)], fill=(255, 232, 150, 255))
    im.resize((W, H), Image.LANCZOS).save(out)


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    arrow(out / "coach_arrow.png")
    print("wrote coach_arrow.png")


if __name__ == "__main__":
    main()
