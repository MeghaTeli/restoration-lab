#!/usr/bin/env python3
"""Break each case artifact into the pieces the player puts back (the drag-and-drop restoration board).

    python -I Tools/art/make_artifact_pieces.py Tools/art/artifacts_spec.txt Assets/Resources/Cases Assets/Resources/ArtifactPieces

1. Renders every artifact 4x sharper than the hall sprite (render_props.py --px-scale 4) into <out>/<id>.png.
2. Cuts it into one piece per slot, top to bottom in the case file's slot order (rim at the top, foot at the
   bottom), along jagged break lines, with a darker broken edge on each side of a break. The twin jars (E2) are
   split down the middle first: left jar = bench 1 (Imsety), right jar = bench 2 (Hapy).
3. Writes each piece cropped to its own size, <out>/<id>_<bench>_<slot>.png, and <out>/<id>.json with where
   each piece sits in the whole image (x, y from the top-left, w, h) so the game can lay them back together.
"""
import json, os, subprocess, sys
import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SCALE = 4


def jagged(width, seed, amp):
    """A broken edge: a slow wander plus a few sharp zigzag teeth, like fired clay snapping."""
    r = np.random.default_rng(seed)
    walk = np.cumsum(r.normal(0, 1, width))
    k = max(9, width // 12)
    walk = np.convolve(np.pad(walk, k, mode="edge"), np.ones(2 * k + 1) / (2 * k + 1), mode="same")[k:-k]
    walk -= np.linspace(walk[0], walk[-1], width)              # starts and ends on the line
    walk = walk / max(np.abs(walk).max(), 1e-6) * amp * 0.7
    # zigzag: points every 14-32 px, alternating up and down, joined by straight segments
    xs, x, up = [0], 0, 1
    while x < width - 1:
        x = min(width - 1, x + int(r.integers(14, 33))); xs.append(x)
    ys = [0.0] + [(1 if i % 2 else -1) * r.uniform(0.25, 0.6) * amp for i in range(1, len(xs) - 1)] + [0.0]
    teeth = np.interp(np.arange(width), xs, ys)
    return walk + teeth

def cut(img, regions, seed):
    """regions: list of (x0, x1, slot ids top to bottom). Returns {(bench, slot): (rgba array, x, y)}."""
    a = np.asarray(img).astype(np.float32)
    H, W = a.shape[:2]
    alpha = a[..., 3]
    owner = np.full((H, W), -1, int)
    keys = []
    for bench, (x0, x1, slots) in enumerate(regions):
        cols = alpha[:, x0:x1] > 8
        rows = np.where(cols.any(axis=1))[0]
        if len(rows) == 0: continue
        y0, y1 = rows[0], rows[-1] + 1
        n = len(slots)
        # break lines between the pieces: evenly spaced, each one jagged
        lines = [np.full(x1 - x0, y0, float)]
        for k in range(1, n):
            base = y0 + (y1 - y0) * k / n
            lines.append(base + jagged(x1 - x0, seed * 31 + bench * 7 + k, (y1 - y0) / n * 0.22))
        lines.append(np.full(x1 - x0, y1 + 1, float))
        yy = np.arange(H)[:, None]
        for i, sid in enumerate(slots):
            mask = (yy >= lines[i][None, :]) & (yy < lines[i + 1][None, :])
            sub = owner[:, x0:x1]
            sub[mask] = len(keys)
            keys.append((bench, sid))
    pieces = {}
    for idx, key in enumerate(keys):
        m = (owner == idx) & (alpha > 0)
        if not m.any(): continue
        p = np.zeros_like(a)
        p[m] = a[m]
        # darker broken edge: pixels of this piece next to another piece
        other = (owner != idx) & (owner >= 0)
        near1 = np.zeros_like(m); near2 = np.zeros_like(m)
        for dy, dx in ((-1, 0), (1, 0), (0, -1), (0, 1)):
            near1 |= np.roll(np.roll(other, dy, 0), dx, 1)
        for dy, dx in ((-2, 0), (2, 0), (0, -2), (0, 2), (-1, -1), (1, 1), (-1, 1), (1, -1)):
            near2 |= np.roll(np.roll(other, dy, 0), dx, 1)
        p[m & near2 & ~near1, :3] *= 0.86          # a thin, slightly darker broken edge
        p[m & near1, :3] *= 0.7
        ys, xs = np.where(m)
        ya, yb, xa, xb = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        pieces[key] = (p[ya:yb, xa:xb].clip(0, 255).astype(np.uint8), int(xa), int(ya))
    return pieces


def main(spec, cases_dir, out):
    os.makedirs(out, exist_ok=True)
    subprocess.check_call([sys.executable, "-I", os.path.join(HERE, "render_props.py"), spec, ".", out, "--px-scale", str(SCALE)])
    catalog = json.load(open(os.path.join(cases_dir, "catalog.json"), encoding="utf-8"))
    ids = catalog["cases"] if isinstance(catalog, dict) else catalog
    for seed, cid in enumerate(ids):
        case = json.load(open(os.path.join(cases_dir, cid + ".json"), encoding="utf-8"))
        img = Image.open(os.path.join(out, cid + ".png")).convert("RGBA")
        W, H = img.size
        benches = case["benches"]
        if len(benches) == 1:
            regions = [(0, W, [s["id"] for s in benches[0]["slots"]])]
        else:   # twin jars side by side: split at the clearest column between them
            alpha = np.asarray(img)[..., 3]
            colsum = (alpha > 8).sum(axis=0)
            mid = W // 4 + int(np.argmin(colsum[W // 4: 3 * W // 4]))
            regions = [(0, mid, [s["id"] for s in benches[0]["slots"]]), (mid, W, [s["id"] for s in benches[1]["slots"]])]
        pieces = cut(img, regions, seed + 1)
        info = {"w": W, "h": H, "pieces": []}
        for (bench, sid), (arr, x, y) in sorted(pieces.items()):
            name = f"{cid}_{bench}_{sid}"
            Image.fromarray(arr, "RGBA").save(os.path.join(out, name + ".png"))
            info["pieces"].append({"bench": bench, "slot": sid, "x": x, "y": y, "w": arr.shape[1], "h": arr.shape[0]})
        json.dump(info, open(os.path.join(out, cid + ".json"), "w"), indent=1)
        print(cid, f"{W}x{H}", len(info["pieces"]), "pieces")


if __name__ == "__main__":
    main(*sys.argv[1:4])
