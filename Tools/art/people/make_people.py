#!/usr/bin/env python3
"""Restoration Lab human cast, v2: chibi proportions (big head, small body) like Pizza Ready!,
painted faces (eyes with highlights, brows, blush, smile), styled hair, sleeves and collars,
rim light and a soft dark outline. Rendered with bake_sprites.py in the same light and angle
as the props.

    python make_people.py <output folder> [names...]   (names: render only those, e.g. cleaner)

Writes Assets/Art/Sprites/Characters/<name>/<name>_<front|back>_<idle|walk|carry>_<n>.png
(256 x 512, pivot = bottom centre, feet 12 px above the bottom; front = facing SE, back =
facing NE; the game flips them for the other directions). The player (Maya) is also copied
to Characters/base_*.png, the names SceneBuilder already loads.
"""
import math, os, shutil, sys
from PIL import Image, ImageDraw, ImageFilter
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bake_sprites as B

OUT = sys.argv[1] if len(sys.argv) > 1 else "/home/claude/work/people"
C = B.col; ell = B.ellipsoid; cyl = B.cylinder; box = B.box
B.RIM = 0.16

SKIN = {"light": "F3CFAE", "tan": "DDAA7E", "brown": "B07650", "deep": "74482F"}
HEAD_Y, HEAD_R = 0.66, 0.19


def hexrgb(h): return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4))


# ---------------------------------------------------------------- face texture (equirectangular)
def face_tex(skin, iris="4A2E1E", brow="3B2318", lashes=False, glasses=None, freckles=False, beard=None):
    W, H = 1024, 512
    sk = hexrgb(SKIN[skin])
    im = Image.new("RGB", (W, H), sk); d = ImageDraw.Draw(im)
    cx, ey = W // 2, 272                    # u = 0.5 is the front; eyes a little below the equator
    for side in (-1, 1):
        x = cx + side * 58
        # blush
        bl = Image.new("L", (W, H), 0); ImageDraw.Draw(bl).ellipse((x + side * 18 - 30, ey + 34, x + side * 18 + 30, ey + 56), fill=110)
        bl = bl.filter(ImageFilter.GaussianBlur(9))
        im.paste(Image.new("RGB", (W, H), (232, 122, 112)), (0, 0), bl); d = ImageDraw.Draw(im)
        # eye: white, iris, pupil, two highlights
        d.ellipse((x - 21, ey - 26, x + 21, ey + 26), fill=(252, 250, 246))
        d.ellipse((x - 17, ey - 20, x + 17, ey + 24), fill=hexrgb(iris))
        d.ellipse((x - 9, ey - 8, x + 9, ey + 14), fill=(24, 16, 14))
        d.ellipse((x - 12, ey - 16, x - 2, ey - 6), fill=(255, 255, 255))
        d.ellipse((x + 4, ey + 6, x + 9, ey + 11), fill=(255, 255, 255))
        d.arc((x - 23, ey - 30, x + 23, ey + 22), 200, 340, fill=(40, 26, 22), width=5)    # upper lid line
        if lashes: d.line((x + side * 20, ey - 18, x + side * 30, ey - 26), fill=(40, 26, 22), width=4)
        # brow
        d.line((x - 20, ey - 46 + (4 if side < 0 else 0), x + 20, ey - 46 + (0 if side < 0 else 4)), fill=hexrgb(brow), width=8)
        if glasses:
            d.rounded_rectangle((x - 32, ey - 32, x + 32, ey + 30), 12, outline=hexrgb(glasses), width=6)
    if glasses: d.line((cx - 26, ey - 8, cx + 26, ey - 8), fill=hexrgb(glasses), width=6)
    d.arc((cx - 22, ey + 34, cx + 22, ey + 66), 20, 160, fill=(120, 50, 44), width=6)       # smile
    d.ellipse((cx - 7, ey + 18, cx + 7, ey + 30), fill=tuple(max(0, v - 28) for v in sk))    # nose shading
    if freckles:
        for dx, dy in ((-74, 40), (-62, 48), (-82, 50), (74, 40), (62, 48), (82, 50)):
            d.ellipse((cx + dx - 3, ey + dy - 3, cx + dx + 3, ey + dy + 3), fill=tuple(max(0, v - 50) for v in sk))
    if beard:
        d.ellipse((cx - 90, ey + 40, cx + 90, ey + 150), fill=hexrgb(beard))
        d.arc((cx - 22, ey + 34, cx + 22, ey + 66), 20, 160, fill=(120, 50, 44), width=6)
    return im


# ---------------------------------------------------------------- body parts
def swing(f, pose):
    return math.sin(2 * math.pi * f / 4) if pose != "idle" else 0.0


def leg(r, ang, pants, shoes):
    m = B.merge(cyl(0, r, 0.05, 0.06, 0.25, pants),
                ell(0.03, 0.04, r, 0.078, 0.045, 0.058, shoes))
    return B.rotate_about(m, "r", ang, (0, 0.25, r))


def arm(r, ang, sleeve, forearm, skin):
    m = B.merge(ell(0, 0.43, r, 0.045, 0.045, 0.045, sleeve),
                cyl(0, r, 0.04, 0.35, 0.44, sleeve),
                cyl(0, r, 0.034, 0.27, 0.35, forearm),
                ell(0, 0.255, r, 0.043, 0.045, 0.043, skin))
    return B.rotate_about(m, "r", ang, (0, 0.44, r))


def hair(style, col):
    H = C(col); p = []
    cap = lambda cut: ell(-0.01, HEAD_Y + 0.01, 0, HEAD_R + 0.014, HEAD_R + 0.014, HEAD_R + 0.01, H, seg=24, ring=14, y_cut=cut)
    back = ell(-0.06, HEAD_Y - 0.01, 0, 0.16, 0.19, 0.195, H, seg=24, ring=14)
    if style == "bun":
        p += [cap(0.71), back, ell(0.11, 0.735, -0.04, 0.09, 0.05, 0.12, H), ell(-0.05, 0.9, 0, 0.085, 0.08, 0.085, H)]
    elif style == "short":
        p += [cap(0.72), back, ell(0.1, 0.8, 0.03, 0.1, 0.05, 0.13, H)]
    elif style == "bob":
        p += [cap(0.735), back, ell(-0.04, 0.6, 0, 0.16, 0.13, 0.215, H), ell(0.1, 0.765, 0.06, 0.08, 0.04, 0.1, H)]
    elif style == "long":
        p += [cap(0.71), back, ell(-0.11, 0.5, 0, 0.1, 0.2, 0.18, H), ell(0.12, 0.74, 0.05, 0.08, 0.05, 0.12, H)]
    elif style == "buzz":
        p += [ell(-0.01, HEAD_Y + 0.005, 0, HEAD_R + 0.006, HEAD_R + 0.006, HEAD_R + 0.004, H, seg=24, ring=14, y_cut=0.72),
              ell(-0.05, HEAD_Y, 0, 0.152, 0.19, 0.19, H)]
    elif style == "curly":
        p += [cap(0.72), back]
        for k in range(10):
            a = 2 * math.pi * k / 10
            p.append(ell(-0.02 + 0.15 * math.cos(a), 0.8 + 0.03 * math.sin(3 * a), 0.15 * math.sin(a), 0.07, 0.07, 0.07, H))
        p.append(ell(-0.02, 0.86, 0, 0.11, 0.07, 0.11, H))
    return p


def person(pose, f, s):
    k = swing(f, pose); bob = abs(k) * 0.018
    SK, SH, PA, SO = C(SKIN[s["skin"]]), C(s["shirt"]), C(s["pants"]), C(s.get("shoes", "3B2C24"))
    sleeve = C(s.get("sleeve", s["shirt"]))
    forearm = C(s["sleeve"]) if s.get("long_sleeves") else SK
    head = ell(0, HEAD_Y, 0, HEAD_R, HEAD_R + 0.01, HEAD_R - 0.005,
               B.tex_mat(face_tex(s["skin"], s.get("iris", "4A2E1E"), s.get("brow", s["hair_col"]), s.get("lashes", False),
                                  s.get("glasses"), s.get("freckles", False), s.get("beard"))), seg=32, ring=18)
    m = [leg(-0.07, 32 * k, PA, SO), leg(0.07, -32 * k, PA, SO),
         ell(0, 0.27, 0, 0.11, 0.06, 0.135, PA),                               # hips
         cyl(0, 0, 0.118, 0.285, 0.305, C(s.get("belt", "4A3426"))),          # belt
         ell(0, 0.36, 0, 0.115, 0.125, 0.145, SH),                              # torso
         ell(0, 0.425, 0, 0.1, 0.05, 0.155, SH),                                # shoulders
         ell(0.02, 0.465, 0, 0.075, 0.025, 0.095, C(s.get("collar", s["shirt"]))),
         cyl(0, 0, 0.035, 0.46, 0.5, SK), head,
         ell(-0.01, HEAD_Y - 0.01, -0.18, 0.026, 0.036, 0.016, SK), ell(-0.01, HEAD_Y - 0.01, 0.18, 0.026, 0.036, 0.016, SK)]
    m += hair(s["hair"], s["hair_col"])
    if pose == "carry":
        # arms forward under the tray (+78: the pack had -78, which pointed them backwards, away from the tray)
        m += [arm(-0.165, 78, sleeve, forearm, SK), arm(0.165, 78, sleeve, forearm, SK),
              box(0.12, 0.38, 0.4, 0.425, -0.17, 0.17, C("7A5236"))]
    else:
        m += [arm(-0.165, -32 * k, sleeve, forearm, SK), arm(0.165, s.get("right_arm", 32 * k), sleeve, forearm, SK)]
        if "prop" in s: m.append(s["prop"](k))
    for extra in s.get("extras", []):
        m.append(extra())
    return B.translate(B.merge(*m), 0, bob, 0)


# ---------------------------------------------------------------- outfit pieces
def apron(col):
    return lambda: B.merge(ell(0.03, 0.33, 0, 0.1, 0.15, 0.13, C(col)), ell(0.05, 0.25, 0, 0.085, 0.05, 0.13, C(col)),
                           box(0.12, 0.13, 0.27, 0.32, 0.02, 0.08, C("176B62")), box(0.06, 0.1, 0.42, 0.47, -0.09, -0.06, C(col)), box(0.06, 0.1, 0.42, 0.47, 0.06, 0.09, C(col)))
def vest(col):
    return lambda: B.merge(ell(0, 0.365, 0, 0.122, 0.12, 0.152, C(col)), box(0.112, 0.124, 0.3, 0.46, -0.022, 0.022, C("F7F3EC")),
                           ell(0.122, 0.4, 0.035, 0.006, 0.01, 0.01, C("D6A84A")), ell(0.122, 0.35, 0.035, 0.006, 0.01, 0.01, C("D6A84A")))
def blazer(col):
    return lambda: B.merge(ell(-0.005, 0.365, 0, 0.123, 0.128, 0.153, C(col)), ell(0, 0.43, 0, 0.104, 0.052, 0.16, C(col)),
                           box(0.112, 0.124, 0.32, 0.46, -0.03, 0.03, C("F1E9DA")), ell(0.12, 0.34, 0.04, 0.006, 0.01, 0.01, C("D6A84A")))
def scarf(col):    return lambda: B.merge(ell(0.01, 0.47, 0, 0.085, 0.03, 0.105, C(col)), box(0.08, 0.11, 0.33, 0.47, 0.03, 0.075, C(col)))
def loupe():       return B.merge(cyl(-0.01, 0, HEAD_R + 0.012, 0.74, 0.76, C("3B2C24")), cyl(0.17, 0.08, 0.035, 0.73, 0.77, C("D6A84A")), cyl(0.18, 0.08, 0.025, 0.735, 0.765, C("9FD3E0")))
def safari_hat():  return B.merge(cyl(0, 0, 0.3, 0.8, 0.815, C("C9A86A")), ell(-0.01, 0.8, 0, 0.2, 0.15, 0.2, C("D9BC82"), y_cut=0.8), cyl(-0.01, 0, 0.202, 0.815, 0.85, C("7A5236")))
def cap(col):      return lambda: B.merge(ell(-0.01, 0.75, 0, 0.205, 0.13, 0.2, C(col), y_cut=0.75), box(0.12, 0.33, 0.75, 0.765, -0.12, 0.12, C(col)), ell(-0.01, 0.885, 0, 0.02, 0.012, 0.02, C(col)))
def sun_hat(col):  return lambda: B.merge(cyl(0, 0, 0.3, 0.79, 0.802, C(col)), ell(-0.01, 0.79, 0, 0.2, 0.14, 0.2, C(col), y_cut=0.79), cyl(-0.01, 0, 0.202, 0.8, 0.83, C("B3472F")))
def camera():      return B.merge(box(0.1, 0.17, 0.3, 0.37, -0.09, 0.01, C("2A2A2E")), cyl(0.17, -0.04, 0.024, 0.32, 0.35, C("6B7480")), box(0.02, 0.1, 0.46, 0.47, -0.12, -0.1, C("2A2A2E")))
def backpack(col): return lambda: B.merge(box(-0.24, -0.12, 0.26, 0.46, -0.1, 0.1, C(col)), box(-0.25, -0.13, 0.28, 0.35, -0.08, 0.08, C("3B2C24")), box(0.0, 0.11, 0.44, 0.455, -0.12, -0.08, C(col)), box(0.0, 0.11, 0.44, 0.455, 0.08, 0.12, C(col)))


def shovel(k):
    m = B.merge(cyl(0.0, 0.2, 0.015, 0.06, 0.52, C("8A5A34")), box(-0.05, 0.07, 0.0, 0.12, 0.17, 0.23, C("9AA0A6")))
    return B.rotate_about(m, "r", 32 * k, (0, 0.44, 0.2))
def mop(k):
    """A floor mop gripped in the right hand (right_arm=35 puts the hand at c 0.106, y 0.288, r 0.165): the handle runs
    through the hand, leaning forward so the head rests on the floor in front of the feet; it rocks with the walk."""
    hc, hy, hr = 0.106, 0.288, 0.165
    m = B.merge(cyl(hc, hr, 0.016, 0.03, 0.66, C("B07A46")),                     # wooden handle, through the hand
                box(hc - 0.035, hc + 0.035, 0.03, 0.075, hr - 0.04, hr + 0.04, C("8C969E")),   # metal clamp
                box(hc - 0.06, hc + 0.06, 0.0, 0.045, hr - 0.13, hr + 0.13, C("D7EAF0")),     # mop head (strands)
                box(hc - 0.064, hc + 0.064, 0.0, 0.014, hr - 0.134, hr + 0.134, C("8FB9C9")))   # wet underside
    m = B.rotate_about(m, "r", 24 + 6 * k, (hc, hy, hr))                       # bottom forward, rocking with the walk
    return B.translate(m, 0, 0.03, 0)
def overalls(col):
    """Work overalls: bib and straps over the shirt, the museum's cleaning crew uniform."""
    return lambda: B.merge(ell(0.0, 0.34, 0, 0.122, 0.11, 0.152, C(col)), box(0.1, 0.124, 0.33, 0.45, -0.07, 0.07, C(col)),
                           box(0.06, 0.1, 0.42, 0.47, -0.1, -0.07, C(col)), box(0.06, 0.1, 0.42, 0.47, 0.07, 0.1, C(col)),
                           box(0.118, 0.126, 0.36, 0.4, -0.04, 0.04, C("F2C14E")))         # yellow name badge
def tablet(k):      return box(0.15, 0.175, 0.28, 0.42, 0.11, 0.25, C("3B2C24"))
def ticket_roll(k): return B.merge(box(0.13, 0.21, 0.27, 0.32, 0.12, 0.23, C("F6EFE3")), box(0.13, 0.21, 0.32, 0.335, 0.12, 0.23, C("C4344C")))


CAST = [
    ("maya", "Maya", "Player: restorer", dict(skin="tan", hair="bun", hair_col="3B2318", iris="5A3A22", lashes=True, freckles=True,
        shirt="F1E9DA", collar="FFFFFF", pants="4F5D6B", shoes="5A3A28", extras=[apron("1F8A7E"), loupe])),
    ("maya_mop", "Maya", "Player with the mop (MopStation)", dict(skin="tan", hair="bun", hair_col="3B2318", iris="5A3A22", lashes=True, freckles=True,
        shirt="F1E9DA", collar="FFFFFF", pants="4F5D6B", shoes="5A3A28", extras=[apron("1F8A7E"), loupe], prop=mop, right_arm=35)),
    ("omar", "Omar", "Staff: dig crew", dict(skin="brown", hair="short", hair_col="1E1410", beard="2A1C14", shirt="C9A86A", collar="B8955A",
        pants="6F5B45", shoes="4A3426", extras=[safari_hat, scarf("C4344C")], prop=shovel, right_arm=-20)),
    ("leo", "Leo", "Staff: courier", dict(skin="light", hair="buzz", hair_col="B5762E", iris="3C6FA8", freckles=True, shirt="3C6FA8",
        collar="2E5A8A", pants="2E3A4E", shoes="2A2A2E", extras=[cap("2E5A8A"), backpack("A0764A")])),
    ("nadia", "Dr. Nadia", "Curator: quest giver", dict(skin="deep", hair="bob", hair_col="D8D2CA", brow="8C8278", lashes=True, glasses="2A1E1A",
        shirt="F1E9DA", sleeve="23395B", long_sleeves=True, pants="23395B", shoes="2A1E1A", extras=[blazer("23395B"), scarf("D6A84A")], prop=tablet, right_arm=-35)),
    ("sam", "Sam", "Ticket clerk", dict(skin="light", hair="buzz", hair_col="3B2318", shirt="F7F3EC", pants="2E2A28", shoes="2A1E1A",
        extras=[vest("C4344C"), cap("1F8A7E")], prop=ticket_roll, right_arm=-25)),
    ("cleaner", "Cleaner", "Staff: cleaning crew", dict(skin="tan", hair="buzz", hair_col="2A1C14", shirt="DCEFF5", collar="BFDCE6",
        pants="2E6C8A", shoes="2A2A2E", extras=[overalls("2E6C8A"), cap("2E6C8A")], prop=mop, right_arm=35)),
    ("visitor_a", "Visitor A", "Visitor: tourist", dict(skin="light", hair="long", hair_col="E0B860", iris="3C8DBC", lashes=True,
        shirt="7B5EA7", pants="3E5C76", extras=[sun_hat("E9D9B0"), camera])),
    ("visitor_b", "Visitor B", "Visitor: student", dict(skin="brown", hair="curly", hair_col="1E1410", shirt="4FB286", pants="2E3A4E",
        extras=[backpack("D9822B")])),
    ("visitor_c", "Visitor C", "Visitor: grandparent", dict(skin="tan", hair="bob", hair_col="EDE8E0", brow="B8B0A6", glasses="6B4A2E",
        shirt="D1495B", sleeve="D1495B", long_sleeves=True, pants="6B5A4C")),
    ("visitor_d", "Visitor D", "Visitor: photographer", dict(skin="deep", hair="buzz", hair_col="1E1410", beard="1E1410", shirt="F2C14E",
        pants="3B4A3A", extras=[cap("2E3A4E"), camera])),
]
FACING = {"front": 22, "back": -112}     # turned ~20 deg towards / away from the camera for a clear 3/4 view


def main():
    root = os.path.join(OUT, "Assets/Art/Sprites/Characters")
    only = set(sys.argv[2:])                 # optional: render only these (e.g. "cleaner")
    for key, name, role, spec in CAST:
        if only and key not in only: continue
        d = os.path.join(root, key); os.makedirs(d, exist_ok=True)
        for facing, yaw in FACING.items():
            B.render_character(B.rotate(person("idle", 0, spec), yaw), os.path.join(d, f"{key}_{facing}_idle_0.png"), line=2)
            for pose in ("walk", "carry"):
                for f in range(4):
                    B.render_character(B.rotate(person(pose, f, spec), yaw), os.path.join(d, f"{key}_{facing}_{pose}_{f}.png"), line=2)
        print("rendered", key, flush=True)
    if only and "maya" not in only: return
    for fn in os.listdir(os.path.join(root, "maya")):
        shutil.copy(os.path.join(root, "maya", fn), os.path.join(root, fn.replace("maya_", "base_", 1)))


if __name__ == "__main__":
    main()
