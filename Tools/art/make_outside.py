#!/usr/bin/env python3
"""Writes the desert around the museum: Assets/Resources/Halls/outside_egypt.txt (read by SceneBuilder and
preview_hall.py). Same output every run (fixed seed), so re-running it does not move anything.

    python -I Tools/art/make_outside.py Assets/Resources/Halls/outside_egypt.txt

Sprites are Art:<name> from Assets/Art/Sprites/Rendered (Tools/art/outdoor_spec.txt).
Rules:
- sand everywhere outside the 14 x 14 hall, a margin of MARGIN cells on each side, a little lower than the hall floor
- a paved path out of the entrance (columns 1-2, in front of the hall), lined with palms
- four oasis patches (grass, palms, bushes)
- scattered desert plants and rocks; only low ones close to the two open front edges, so nothing hides the hall
"""
import math, random, sys

N, MARGIN = 14, 14
PATH_COLS = (1, 2)              # the red carpet at the entrance runs down columns 1-2 to row 13
OASES = [((10, -6), 3.2), ((-6, 3), 2.8), ((20, 7), 3.0), ((9, 20), 2.6)]

DESERT = [("grass_dry", 30), ("bush_dry", 12), ("rock_flat", 12), ("rock_big", 9), ("cactus_short", 10),
          ("cactus_tall", 7), ("rock_tall", 4), ("palm_bend", 4), ("palm_bend_r", 4), ("palm_tall", 3)]
LOW = [("grass_dry", 30), ("bush_dry", 10), ("rock_flat", 12), ("cactus_short", 6)]
OASIS = [("grass_green", 30), ("bush_dry", 8), ("palm_tall", 12), ("palm_short", 10), ("palm_bend", 8), ("palm_bend_r", 8)]


def pick(rng, table):
    total = sum(w for _, w in table)
    x = rng.uniform(0, total)
    for name, w in table:
        x -= w
        if x <= 0:
            return name
    return table[-1][0]


def main(out):
    rng = random.Random(11)
    ground, props = [], []
    lo, hi = -MARGIN, N + MARGIN
    for r in range(lo, hi):
        for c in range(lo, hi):
            if 0 <= c < N and 0 <= r < N:
                continue                                   # the hall
            path = c in PATH_COLS and r >= N
            oasis = any(math.hypot(c - ox, r - oy) <= rad for (ox, oy), rad in OASES)
            if path:
                ground.append((c, r, "path_tile"))
            elif oasis:
                ground.append((c, r, "grass_tile"))
            else:
                ground.append((c, r, "sand_ripple" if rng.random() < 0.12 else rng.choice(["sand_a", "sand_b", "sand_c"])))

            # props
            if path or r == -1 or c == -1:                 # the path and the wall row/column stay clear
                continue
            front = max(c - (N - 1), r - (N - 1), 0)       # distance from the open front edges
            if r >= N and c in (0, 3) and (r - N) % 2 == 1 and N + 3 <= r < N + 12:
                props.append((c, r, "palm_tall" if (r - N) % 4 == 3 else "palm_short"))   # palms along the path
                continue
            if c in (0, 3) and r >= N:
                continue
            if oasis:
                if rng.random() < 0.45:
                    name = pick(rng, OASIS)
                    if front and front < 4 and name.startswith("palm"):
                        name = "grass_green"
                    props.append((c, r, name))
                continue
            if front and front < 4:
                if rng.random() < 0.10:
                    props.append((c, r, pick(rng, LOW)))
            elif rng.random() < 0.13:
                props.append((c, r, pick(rng, DESERT)))

    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write("# Desert around Hall I, written by Tools/art/make_outside.py (do not edit by hand: change the script).\n")
        f.write("# column row sprite  (Art: sprites in Assets/Art/Sprites/Rendered; cells outside the 14 x 14 hall)\n")
        f.write("[ground]\n")
        for c, r, n in ground:
            f.write("%d %d %s\n" % (c, r, n))
        f.write("[props]\n")
        for c, r, n in props:
            f.write("%d %d %s\n" % (c, r, n))
    print("wrote", out, len(ground), "ground tiles,", len(props), "props")


if __name__ == "__main__":
    main(sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources/Halls/outside_egypt.txt")
