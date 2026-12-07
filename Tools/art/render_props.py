#!/usr/bin/env python3
"""Render free 3D models (OBJ + MTL, e.g. the CC0 Kenney and Quaternius kits) into isometric prop sprites
that match the hall exactly: same camera as Kenney's isometric packs (30 deg down, 45 deg turned),
256 px per tile width, pivot at the bottom-centre of the image = the bottom corner of the prop's front cell.

    python -I Tools/art/render_props.py <spec.txt> <pack root folder> <output folder> [--only name,name]
    python -I Tools/art/render_props.py --info <pack root folder> <relative/model.obj>

The output goes to Assets/Art/Sprites/Props, so the hall layout uses it as Own:<name>
(placed once per footprint, at the bottom corner of the front cell).

Spec file: one prop per line, columns separated by two or more spaces (paths may contain one), '#' starts a comment.
    name   model.obj (relative to pack root) or box:... (see box_model)   texture folder (relative, or -)   turn   size   WxH
      turn  = 0, 90, 180 or 270: degrees the model is turned around its vertical axis
      size  = target height of the model in tiles (h1.4), or its widest side in tiles (w0.8), or a plain scale (s0.5);
              add @0.4 to lift it 0.4 tiles off the floor (banners on a wall)
      WxH   = footprint in cells; the model is centred on it
      tint  = optional: HEX multiplies the whole model, or material=HEX,material=HEX (part of the material name);
              =!HEX replaces that material's colour instead of multiplying it (grass=!B9AE5A)
No Unity needed: a small numpy software renderer (z-buffer, flat Lambert shading, 3x supersampling).
"""
import math, os, re, sys
import numpy as np
from PIL import Image

PX = 256 / math.sqrt(2)          # pixels per world unit along a tile edge (1 tile = 256 px wide diamond)
EL = math.radians(30)            # camera looks 30 degrees down
SS = 3                           # supersampling
LIGHT = np.array([0.45, 1.0, 0.75]); LIGHT /= np.linalg.norm(LIGHT)
AMBIENT, DIFFUSE = 0.52, 0.62
BRASS = np.array([1.08, 0.86, 0.55], np.float32)


# ---------------------------------------------------------------- loading
def load_mtl(path):
    mats, cur = {}, None
    if not os.path.exists(path): return mats
    for line in open(path, encoding="utf-8", errors="ignore"):
        p = line.split()
        if not p: continue
        if p[0] == "newmtl": cur = p[1]; mats[cur] = {"kd": (0.8, 0.8, 0.8), "map": None}
        elif cur and p[0] == "Kd": mats[cur]["kd"] = tuple(float(v) for v in p[1:4])
        elif cur and p[0] == "map_Kd": mats[cur]["map"] = os.path.basename(p[-1].replace("\\", "/"))
    return mats


def load_obj(path):
    V, VT, tris, uvs, mats = [], [], [], [], []
    mtl, cur = {}, None
    for line in open(path, encoding="utf-8", errors="ignore"):
        p = line.split()
        if not p: continue
        if p[0] == "v": V.append([float(x) for x in p[1:4]])
        elif p[0] == "vt": VT.append([float(x) for x in p[1:3]])
        elif p[0] == "mtllib": mtl.update(load_mtl(os.path.join(os.path.dirname(path), " ".join(p[1:]))))
        elif p[0] == "usemtl": cur = p[1]
        elif p[0] == "f":
            idx = []
            for t in p[1:]:
                a = t.split("/")
                vi = int(a[0]); ti = int(a[1]) if len(a) > 1 and a[1] else 0
                idx.append((vi - 1 if vi > 0 else len(V) + vi, (ti - 1 if ti > 0 else len(VT) + ti) if ti else -1))
            for k in range(1, len(idx) - 1):   # fan-triangulate
                tri = (idx[0], idx[k], idx[k + 1])
                tris.append([t[0] for t in tri]); uvs.append([t[1] for t in tri]); mats.append(cur)
    return np.array(V, float), np.array(VT, float) if VT else np.zeros((1, 2)), np.array(tris, int), np.array(uvs, int), mats, mtl


# ---------------------------------------------------------------- camera
def project(P):
    """World (X right-down along columns, Y up, Z left-down along rows) -> screen x, y (up), depth (towards viewer)."""
    X, Y, Z = P[:, 0], P[:, 1], P[:, 2]
    a, b = (X - Z) / math.sqrt(2), (X + Z) / math.sqrt(2)
    sx = a * PX
    sy = Y * math.cos(EL) * PX - b * math.sin(EL) * PX
    d = b * math.cos(EL) + Y * math.sin(EL)
    return sx, sy, d


def turn(V, deg):
    r = math.radians(deg); c, s = math.cos(r), math.sin(r)
    out = V.copy()
    out[:, 0] = V[:, 0] * c + V[:, 2] * s
    out[:, 2] = -V[:, 0] * s + V[:, 2] * c
    return out


# ---------------------------------------------------------------- render
def _lathe(profile, segs, sx=1.0, sz=1.0, caps=True):
    """Surface of revolution around the vertical axis. profile = [(radius, height), ...] from bottom to top;
    a radius > 0 at either end gets a flat cap. sx, sz stretch it (an oval scarab body)."""
    V, T = [], []
    for r, y in profile:
        for k in range(segs):
            a = 2 * math.pi * k / segs
            V.append([math.cos(a) * r * sx, y, math.sin(a) * r * sz])
    for i in range(len(profile) - 1):
        for k in range(segs):
            a, b = i * segs + k, i * segs + (k + 1) % segs
            T += [[a, b, b + segs], [a, b + segs, a + segs]]
    for end in (0, len(profile) - 1) if caps else ():
        if profile[end][0] > 0:
            c = len(V); V.append([0.0, profile[end][1], 0.0])
            for k in range(segs):
                T.append([c, end * segs + k, end * segs + (k + 1) % segs])
    return V, T


def box_model(desc):
    """'box:' models for clean shapes the kits lack (walls, plinths, partitions, floor tiles, artifacts).
    desc = part+part+...; each part ends with an optional [@ox,oy,oz][*RRGGBB]: its bottom centre at ox,oy,oz from
    the footprint centre on the floor (tiles, not re-centred), and its colour.
      sx,sy,sz                    a box sx wide (along columns), sy tall, sz deep (along rows)
      lathe=r/y/r/y/...[~sx,sz]   a turned shape (jar, bowl, lid): radius/height pairs from the bottom up
      ring=r/y/r/y/...[~sx,sz]    the same without end caps (a painted band around a jar)
      ball=rx,ry,rz               an ellipsoid standing on its bottom point (heads, scarab backs)"""
    V, T, M, mtl = [], [], [], {}
    for k, part in enumerate(desc.split("+")):
        part, _, col = part.partition("*")
        dims, _, off = part.partition("@")
        ox, oy, oz = (float(v) for v in off.split(",")) if off else (0.0, 0.0, 0.0)
        col = col or "FFFFFF"
        name = "box%d" % k
        mtl[name] = {"kd": tuple(int(col[i:i + 2], 16) / 255 for i in (0, 2, 4)), "map": None}
        b = len(V)
        if dims.startswith(("lathe=", "ring=", "ball=")):
            caps = not dims.startswith("ring=")
            if dims.startswith(("lathe=", "ring=")):
                body, _, st = dims.split("=", 1)[1].partition("~")
                nums = [float(v) for v in body.split("/")]
                prof = list(zip(nums[0::2], nums[1::2]))
                psx, psz = (float(v) for v in st.split(",")) if st else (1.0, 1.0)
            else:
                rx, ry, rz = (float(v) for v in dims[5:].split(","))
                prof = [(math.sin(math.pi * i / 10), ry * (1 - math.cos(math.pi * i / 10))) for i in range(11)]
                psx, psz = rx, rz
            pv, pt = _lathe(prof, 20, psx, psz, caps)
            V += [[x + ox, y + oy, z + oz] for x, y, z in pv]
            T += [[b + i for i in t] for t in pt]
            M += [name] * len(pt)
            continue
        sx, sy, sz = (float(v) for v in dims.split(","))
        for y in (oy, oy + sy):
            for z in (oz - sz / 2, oz + sz / 2):
                for x in (ox - sx / 2, ox + sx / 2):
                    V.append([x, y, z])
        # vertex index = b + 4*yi + 2*zi + xi; outward-facing quads
        for q in ((0, 1, 3, 2), (4, 6, 7, 5), (0, 4, 5, 1), (2, 3, 7, 6), (0, 2, 6, 4), (1, 5, 7, 3)):
            T += [[b + q[0], b + q[1], b + q[2]], [b + q[0], b + q[2], b + q[3]]]
            M += [name, name]
    T = np.array(T, int)
    return np.array(V, float), np.zeros((1, 2)), T, -np.ones(T.shape, int), M, mtl


def render(obj, texdir, deg, size, w, h, tints=()):
    is_box = "box:" in obj
    V, VT, T, UV, M, mtl = box_model(obj.split("box:", 1)[1]) if is_box else load_obj(obj)
    V = turn(V, deg)
    lo, hi = V.min(0), V.max(0)
    size, _, lift = size.partition("@")     # h1.8@0.4 = 1.8 tiles tall, hanging 0.4 tiles above the floor
    lift = float(lift) if lift else 0.0
    kind, val = size[0], float(size[1:])
    if kind == "h": scale = val / max(hi[1] - lo[1], 1e-6)
    elif kind == "w": scale = val / max(hi[0] - lo[0], hi[2] - lo[2], 1e-6)
    else: scale = val
    # stand on the floor (y = 0), centred on the footprint centre (box: models are already placed)
    V = V * scale if is_box else (V - np.array([(lo[0] + hi[0]) / 2, lo[1], (lo[2] + hi[2]) / 2])) * scale
    # pivot = bottom corner of the front cell; footprint centre sits w/2, h/2 cells behind it
    V[:, 0] -= w / 2; V[:, 2] -= h / 2; V[:, 1] += lift

    sx, sy, d = project(V)
    half = int(math.ceil(max(abs(sx.min()), abs(sx.max())) + 4)); half += half % 2
    top = int(math.ceil(max(sy.max(), 1) + 4))
    if sy.min() < -1: print("  warning: model reaches %.0f px below the pivot; it will be cropped" % -sy.min())
    Wd, Ht = 2 * half, top
    W2, H2 = Wd * SS, Ht * SS
    px = (sx + half) * SS; py = (top - sy) * SS

    col = np.zeros((H2, W2, 3), np.float32); zb = np.full((H2, W2), -1e9, np.float32)
    texcache = {}

    def tex(name):
        if name not in texcache:
            path = os.path.join(texdir, name) if texdir else None
            texcache[name] = np.asarray(Image.open(path).convert("RGB"), np.float32) / 255 if path and os.path.exists(path) else None
        return texcache[name]

    def material(name):
        if name in mtl: return mtl[name]
        # Some Quaternius models ship without their .mtl: MI_Trim_Metal(_Vertex) -> T_Trim_Metal_BaseColor.png
        n = (name or "").replace("_Vertex", "")
        if n.startswith("MI_Trim_"): return {"kd": (1, 1, 1), "map": "T_Trim_%s_BaseColor.png" % n[8:]}
        return {"kd": (0.8, 0.8, 0.8), "map": None}

    def tint_for(name):
        """(rgb, replace): replace = use rgb as the colour, otherwise multiply."""
        for key, rgb, replace in tints:
            if key == "*" or (name and key.lower() in name.lower()): return rgb, replace
        if name and "Trim_Metal" in name: return BRASS, False   # Quaternius metal is plain grey; brass reads warmer
        return np.ones(3, np.float32), False

    P = V[T]                                   # (n,3,3)
    N = np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0])
    N /= np.maximum(np.linalg.norm(N, axis=1, keepdims=True), 1e-12)
    # faces we can see always point towards the camera: flip any normal that does not (winding differs between kits)
    view = np.array([math.cos(EL) / math.sqrt(2), math.sin(EL), math.cos(EL) / math.sqrt(2)])
    N *= np.where(N @ view < 0, -1.0, 1.0)[:, None]
    shade = AMBIENT + DIFFUSE * np.clip(N @ LIGHT, 0, 1)

    for i in range(len(T)):
        ia, ib, ic = T[i]
        x0, x1, x2 = px[ia], px[ib], px[ic]; y0, y1, y2 = py[ia], py[ib], py[ic]
        area = (x1 - x0) * (y2 - y0) - (x2 - x0) * (y1 - y0)
        if abs(area) < 1e-9: continue
        xmin, xmax = int(max(math.floor(min(x0, x1, x2)), 0)), int(min(math.ceil(max(x0, x1, x2)), W2 - 1))
        ymin, ymax = int(max(math.floor(min(y0, y1, y2)), 0)), int(min(math.ceil(max(y0, y1, y2)), H2 - 1))
        if xmin > xmax or ymin > ymax: continue
        gx, gy = np.meshgrid(np.arange(xmin, xmax + 1) + 0.5, np.arange(ymin, ymax + 1) + 0.5)
        w0 = ((x1 - gx) * (y2 - gy) - (x2 - gx) * (y1 - gy)) / area
        w1 = ((x2 - gx) * (y0 - gy) - (x0 - gx) * (y2 - gy)) / area
        w2 = 1 - w0 - w1
        inside = (w0 >= -1e-6) & (w1 >= -1e-6) & (w2 >= -1e-6)
        if not inside.any(): continue
        z = w0 * d[ia] + w1 * d[ib] + w2 * d[ic]
        sub = zb[ymin:ymax + 1, xmin:xmax + 1]
        win = inside & (z > sub)
        if not win.any(): continue
        m = material(M[i])
        t = tex(m["map"]) if m["map"] else None
        if t is not None and UV[i].min() >= 0:
            uv = VT[UV[i]]
            u = (w0 * uv[0, 0] + w1 * uv[1, 0] + w2 * uv[2, 0]) % 1.0
            v = (w0 * uv[0, 1] + w1 * uv[1, 1] + w2 * uv[2, 1]) % 1.0
            th, tw = t.shape[:2]
            c = t[np.clip(((1 - v) * th).astype(int), 0, th - 1), np.clip((u * tw).astype(int), 0, tw - 1)]
        else:
            c = np.broadcast_to(np.array(m["kd"], np.float32), gx.shape + (3,))
        trgb, treplace = tint_for(M[i])
        c = np.broadcast_to(trgb, c.shape) if treplace else c * trgb
        sub[win] = z[win]
        col[ymin:ymax + 1, xmin:xmax + 1][win] = (c * shade[i])[win]

    alpha = (zb > -1e8).astype(np.float32)
    rgba = np.dstack([np.clip(col, 0, 1) * alpha[..., None], alpha])            # premultiplied
    rgba = rgba.reshape(Ht, SS, Wd, SS, 4).mean(axis=(1, 3))
    a = rgba[..., 3:4]
    rgb = np.where(a > 0, rgba[..., :3] / np.maximum(a, 1e-6), 0)
    return Image.fromarray((np.dstack([rgb, a]) * 255 + 0.5).astype(np.uint8), "RGBA")


def parse_tint(t):
    key, hexc = t.split("=") if "=" in t else ("*", t)
    replace = hexc.startswith("!")
    hexc = hexc.lstrip("!")
    return key, np.array([int(hexc[i:i + 2], 16) / 255 for i in (0, 2, 4)], np.float32), replace


def info(root, rel):
    V = load_obj(os.path.join(root, rel))[0]
    lo, hi = V.min(0), V.max(0)
    print(rel, "size x %.2f  y(up) %.2f  z %.2f" % tuple(hi - lo), "min", np.round(lo, 2))


def main(argv):
    if argv[0] == "--info":
        for rel in argv[2:]: info(argv[1], rel)
        return
    spec, root, out = argv[0], argv[1], argv[2]
    only = set(argv[argv.index("--only") + 1].split(",")) if "--only" in argv else None
    if "--px-scale" in argv:                      # e.g. 4: a sharper render for close-up UI (artifact pieces)
        global PX
        PX *= float(argv[argv.index("--px-scale") + 1])
    os.makedirs(out, exist_ok=True)
    for line in open(spec, encoding="utf-8"):
        line = line.split("#")[0].strip()
        if not line: continue
        cols = re.split(r"\s{2,}|	", line)
        name, model, texdir, deg, size, fp = cols[:6]
        tints = [parse_tint(t) for t in cols[6].split(",")] if len(cols) > 6 else []
        if only and name not in only: continue
        w, h = (int(x) for x in fp.lower().split("x"))
        img = render(os.path.join(root, model), None if texdir == "-" else os.path.join(root, texdir), float(deg), size, w, h, tints)
        img.save(os.path.join(out, name + ".png"))
        print("wrote %-22s %dx%d" % (name + ".png", *img.size))


if __name__ == "__main__":
    main(sys.argv[1:])
