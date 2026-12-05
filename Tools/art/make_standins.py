#!/usr/bin/env python3
"""Draw clean isometric stand-ins for the Own: props that are not painted yet
(pedestal, ticket booth, cash pile), in the Restoration Lab sprite convention:
256 px per cell width, pivot = bottom centre = bottom vertex of the footprint.
Replace them with your Krita art whenever you like (same file names).

    python make_standins.py Assets/Art/Sprites/Props
"""
import os, sys
from PIL import Image, ImageDraw

HW, HH = 128, 64          # half cell width / height in px


def hexrgb(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))
def shade(rgb, k): return tuple(max(0, min(255, int(v * k))) for v in rgb)


class Canvas:
    """Coordinates are cells relative to the FRONT cell's centre; z is px upward."""
    def __init__(self, w=512, h=640):
        self.im = Image.new("RGBA", (w, h))
        self.d = ImageDraw.Draw(self.im)
        self.w, self.h = w, h

    def p(self, c, r, z):
        x = (c - r) * HW
        y = (c + r) * HH - z            # screen y (down = +)
        return (self.w / 2 + x, self.h - HH + y)  # bottom vertex (c=r=0.5) lands on the image bottom

    def box(self, cc, cr, hc, hr, z0, z1, rgb, top=None, outline=None):
        c0, c1, r0, r1 = cc - hc, cc + hc, cr - hr, cr + hr
        P = self.p
        left = [P(c0, r1, z0), P(c1, r1, z0), P(c1, r1, z1), P(c0, r1, z1)]    # +r face
        right = [P(c1, r0, z0), P(c1, r1, z0), P(c1, r1, z1), P(c1, r0, z1)]   # +c face
        topf = [P(c0, r0, z1), P(c1, r0, z1), P(c1, r1, z1), P(c0, r1, z1)]
        self.d.polygon(left, fill=shade(rgb, 0.80), outline=outline)
        self.d.polygon(right, fill=shade(rgb, 0.64), outline=outline)
        self.d.polygon(topf, fill=top or rgb, outline=outline)

    def ellipse(self, cc, cr, rad, z, rgb):
        x, y = self.p(cc, cr, z)
        self.d.ellipse((x - rad * HW, y - rad * HH, x + rad * HW, y + rad * HH), fill=rgb)

    def save(self, path):
        bb = self.im.getbbox()
        half = max(abs(bb[0] - self.w / 2), abs(bb[2] - self.w / 2)) + 2
        self.im.crop((int(self.w / 2 - half), max(0, bb[1] - 2), int(self.w / 2 + half), self.h)).save(path)


def pedestal(path):
    """Marble plinth. Top face centre sits ~0.45 units (115 px) above the cell's bottom
    vertex, which is where SceneBuilder.DecoratePedestal puts the artifact."""
    m, line = hexrgb("EFE7DA"), hexrgb("B9AE9C")
    cv = Canvas()
    cv.box(0, 0, 0.36, 0.36, 0, 12, shade(m, 0.90), outline=line)       # plinth base
    cv.box(0, 0, 0.29, 0.29, 12, 18, hexrgb("2A9D8F"))                  # teal inlay band
    cv.box(0, 0, 0.27, 0.27, 18, 66, shade(m, 0.97), outline=line)      # shaft
    cv.box(0, 0, 0.33, 0.33, 66, 78, shade(m, 1.04), outline=line)      # cap
    cv.save(path)


def ticket_booth(path):
    """2x2 kiosk: sandstone counter, teal-and-cream striped awning on four posts."""
    sand, teal, cream, wood = hexrgb("D8C29A"), hexrgb("2A9D8F"), hexrgb("F3EBDD"), hexrgb("7A5236")
    cv = Canvas(700, 820)
    fc, fr = -0.5, -0.5                                   # footprint centre (2x2) from front cell
    for dc, dr in ((-0.68, -0.68), (0.68, -0.68), (-0.68, 0.68), (0.68, 0.68)):
        if dc < 0 and dr < 0: cv.box(fc + dc, fr + dr, 0.05, 0.05, 0, 190, wood)   # back post first
    cv.box(fc, fr, 0.62, 0.62, 0, 50, sand)                                           # counter
    cv.box(fc, fr, 0.63, 0.63, 50, 58, teal)                                          # stripe
    cv.box(fc, fr, 0.62, 0.62, 58, 70, sand, top=shade(sand, 1.08))                   # counter top
    cv.box(fc - 0.25, fr - 0.25, 0.2, 0.15, 70, 92, hexrgb("3B2C24"))                 # till
    for dc, dr in ((0.68, -0.68), (-0.68, 0.68), (0.68, 0.68)):
        cv.box(fc + dc, fr + dr, 0.05, 0.05, 0, 190, wood)
    for i in range(6):                                                                # striped awning
        c0 = -0.8 + i * (1.6 / 6)
        cv.box(fc + c0 + 0.8 / 6, fr, 0.8 / 6, 0.82, 190, 206, teal if i % 2 == 0 else cream)
    cv.save(path)


def cash_pile(path):
    gold, dark = hexrgb("F2C14E"), hexrgb("B9862B")
    cv = Canvas()
    for cc, cr, n in ((-0.1, -0.15, 5), (0.15, 0.05, 3), (-0.18, 0.15, 2), (0.12, -0.2, 4)):
        for k in range(n):
            cv.ellipse(cc, cr, 0.13, k * 7, dark)
            cv.ellipse(cc, cr, 0.13, k * 7 + 3, gold)
    cv.save(path)


if __name__ == "__main__":
    out = sys.argv[1]
    os.makedirs(out, exist_ok=True)
    pedestal(os.path.join(out, "pedestal.png"))
    ticket_booth(os.path.join(out, "ticket_booth.png"))
    cash_pile(os.path.join(out, "cash_pile.png"))
    print("wrote pedestal, ticket_booth, cash_pile to", out)
