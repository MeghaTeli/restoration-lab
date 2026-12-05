#!/usr/bin/env python3
"""Restoration Lab sprite baker (pure Python: numpy + Pillow, no Blender, no Unity).

Renders 3D models (.obj + .mtl + textures) or procedural meshes into isometric
sprites in the game's convention:
  * 2:1 isometric, 30 deg camera elevation: one cell = a 256 x 128 px diamond,
    one cell of height = 157 px
  * pivot = bottom centre of the PNG = bottom vertex of the object's footprint
  * 256 px per unit in Unity (SpriteImportRules does this for Assets/Art/...)
  * warm museum lighting (key light upper-left, warm ambient, sky fill) and a
    soft contact shadow, rendered at 2x and downsampled for clean edges

Used by make_sprite_pack.py; import it, don't run it.
"""
import math, os
import numpy as np
from PIL import Image, ImageFilter

HALF_W, HALF_H = 128.0, 64.0
HEIGHT = 156.77
SS = 2                                   # supersampling factor

KEY = np.array([-0.55, 0.75, 0.38]); KEY /= np.linalg.norm(KEY)     # (c, up, r)
KEY_COL = np.array([1.00, 0.86, 0.68])
AMB_COL = np.array([0.50, 0.44, 0.40])
SKY_COL = np.array([0.16, 0.17, 0.20])
RIM = 0.0                                  # rim-light strength; characters turn it on
VIEW_DEPTH = np.array([math.cos(math.radians(30)) / math.sqrt(2), math.sin(math.radians(30)),
                       math.cos(math.radians(30)) / math.sqrt(2)])  # bigger = nearer the camera

_tex_cache = {}


def load_texture(path):
    if path not in _tex_cache:
        im = Image.open(path).convert("RGBA")
        _tex_cache[path] = np.asarray(im, dtype=np.float32) / 255.0
    return _tex_cache[path]


class Mesh:
    """Triangles with per-vertex positions (c, up, r), uvs, normals and a material per triangle.
    A material is either ('tex', HxWx4 array, tint rgb) or ('col', rgb)."""
    def __init__(self):
        self.P, self.UV, self.N, self.M = [], [], [], []
        self.materials = []

    def add_material(self, m):
        self.materials.append(m); return len(self.materials) - 1

    def tri(self, p, uv, n, m):
        self.P.append(p); self.UV.append(uv); self.N.append(n); self.M.append(m)

    def arrays(self):
        return (np.array(self.P, np.float64), np.array(self.UV, np.float64),
                np.array(self.N, np.float64), np.array(self.M, np.int32))


def load_obj(path, scale=1.0, yaw_deg=0.0, tex_dir=None, tint=None, tex_fn=None, mat_fn=None):
    """Y-up OBJ -> Mesh in cell units. x -> c (down-right on screen), z -> r (down-left)."""
    base = os.path.dirname(path)
    V, VT, VN = [], [], []
    mesh = Mesh(); mat_ids = {}; cur = None
    mtl = {}
    a = math.radians(yaw_deg); ca, sa = math.cos(a), math.sin(a)

    def rot(x, y, z): return (x * ca - z * sa, y, x * sa + z * ca)

    for line in open(path, encoding="utf-8", errors="ignore"):
        t = line.split()
        if not t: continue
        if t[0] == "mtllib":
            mtl.update(parse_mtl(os.path.join(base, " ".join(t[1:])), tex_dir))
        elif t[0] == "v":
            x, y, z = (float(v) * scale for v in t[1:4]); V.append(rot(x, y, z))
        elif t[0] == "vt":
            VT.append((float(t[1]), float(t[2]) if len(t) > 2 else 0.0))
        elif t[0] == "vn":
            VN.append(rot(*(float(v) for v in t[1:4])))
        elif t[0] == "usemtl":
            name = " ".join(t[1:])
            if name not in mat_ids:
                m = mtl.get(name, ("col", np.array([0.8, 0.8, 0.8])))
                if tex_fn is not None and m[0] == "tex":
                    m = ("tex", tex_fn(m[1].copy()), m[2])
                if mat_fn is not None:
                    m = mat_fn(name, m)
                if tint is not None:
                    m = (m[0], m[1], np.array(tint)) if m[0] == "tex" else ("col", m[1] * np.array(tint))
                mat_ids[name] = mesh.add_material(m)
            cur = mat_ids[name]
        elif t[0] == "f":
            if cur is None: cur = mat_ids.setdefault("_", mesh.add_material(("col", np.array([0.8, 0.8, 0.8]))))
            idx = []
            for v in t[1:]:
                p = v.split("/")
                vi = int(p[0]); ti = int(p[1]) if len(p) > 1 and p[1] else 0; ni = int(p[2]) if len(p) > 2 and p[2] else 0
                idx.append((vi - 1 if vi > 0 else len(V) + vi, ti - 1 if ti > 0 else (len(VT) + ti if ti < 0 else -1),
                            ni - 1 if ni > 0 else (len(VN) + ni if ni < 0 else -1)))
            for k in range(1, len(idx) - 1):
                tri = (idx[0], idx[k], idx[k + 1])
                P = [V[i[0]] for i in tri]
                UV = [VT[i[1]] if i[1] >= 0 else (0.5, 0.5) for i in tri]
                fn = np.cross(np.subtract(P[1], P[0]), np.subtract(P[2], P[0]))
                l = np.linalg.norm(fn); fn = fn / l if l > 0 else np.array([0, 1, 0])
                N = [VN[i[2]] if i[2] >= 0 else tuple(fn) for i in tri]
                mesh.tri(P, UV, N, cur)
    return mesh


def parse_mtl(path, tex_dir):
    out, name = {}, None
    if not os.path.exists(path): return out
    kd = {}
    for line in open(path, encoding="utf-8", errors="ignore"):
        t = line.split()
        if not t: continue
        if t[0] == "newmtl":
            name = " ".join(t[1:]); kd[name] = np.array([0.8, 0.8, 0.8]); out[name] = ("col", kd[name])
        elif t[0] == "Kd" and name:
            kd[name] = np.array([float(v) for v in t[1:4]]); out[name] = ("col", kd[name])
        elif t[0] == "map_Kd" and name:
            rel = " ".join(t[1:])
            cands = [os.path.join(os.path.dirname(path), rel)]
            if tex_dir: cands.append(os.path.join(tex_dir, os.path.basename(rel)))
            for c in cands:
                if os.path.exists(c):
                    out[name] = ("tex", load_texture(c), kd[name]); break
    return out


def merge(*meshes):
    m = Mesh()
    for src in meshes:
        off = len(m.materials); m.materials += src.materials
        m.P += src.P; m.UV += src.UV; m.N += src.N; m.M += [i + off for i in src.M]
    return m


def translate(mesh, dc, dy, dr):
    mesh.P = [[(p[0] + dc, p[1] + dy, p[2] + dr) for p in tri] for tri in mesh.P]
    return mesh


def project(P):
    """(c, up, r) -> screen px relative to the footprint centre's ground point (y down)."""
    x = (P[..., 0] - P[..., 2]) * HALF_W
    y = (P[..., 0] + P[..., 2]) * HALF_H - P[..., 1] * HEIGHT
    return x, y


def render(mesh, footprint=(1, 1), shadow=0.32, out=None, lift=0.0):
    """Render a Mesh whose footprint centre is at the origin. footprint=(w along c, h along r)."""
    P, UV, N, M = mesh.arrays()
    if len(P) == 0: raise ValueError("empty mesh")
    P = P.copy(); P[..., 1] += lift
    sx, sy = project(P)
    depth = P @ VIEW_DEPTH
    w, h = footprint
    ax, ay = (w - h) / 2 * HALF_W, (w + h) / 2 * HALF_H          # footprint bottom vertex
    minx, maxx = min(sx.min(), -w * HALF_W, -h * HALF_W) - 8, max(sx.max(), w * HALF_W, h * HALF_W) + 8
    half = max(ax - minx, maxx - ax, 128)
    top = min(sy.min(), 0) - 8
    W = int(math.ceil(2 * half)) * SS; H = int(math.ceil(ay - top)) * SS
    ox, oy = (ax - half), top                                      # canvas origin in projected space
    X = (sx - ox) * SS; Y = (sy - oy) * SS

    color = np.zeros((H, W, 3), np.float32); alpha = np.zeros((H, W), np.float32)
    zbuf = np.full((H, W), -1e9, np.float32)

    for i in range(len(P)):
        x0, y0 = X[i], Y[i]; z = depth[i]
        xmin, xmax = int(max(0, math.floor(x0.min()))), int(min(W - 1, math.ceil(x0.max())))
        ymin, ymax = int(max(0, math.floor(y0.min()))), int(min(H - 1, math.ceil(y0.max())))
        if xmin > xmax or ymin > ymax: continue
        (xa, xb, xc), (ya, yb, yc) = x0, y0
        den = (yb - yc) * (xa - xc) + (xc - xb) * (ya - yc)
        if abs(den) < 1e-9: continue
        gx, gy = np.meshgrid(np.arange(xmin, xmax + 1) + 0.5, np.arange(ymin, ymax + 1) + 0.5)
        l1 = ((yb - yc) * (gx - xc) + (xc - xb) * (gy - yc)) / den
        l2 = ((yc - ya) * (gx - xc) + (xa - xc) * (gy - yc)) / den
        l3 = 1 - l1 - l2
        inside = (l1 >= -1e-4) & (l2 >= -1e-4) & (l3 >= -1e-4)
        if not inside.any(): continue
        zz = l1 * z[0] + l2 * z[1] + l3 * z[2]
        sub = zbuf[ymin:ymax + 1, xmin:xmax + 1]
        win = inside & (zz > sub)
        if not win.any(): continue
        n = l1[..., None] * N[i, 0] + l2[..., None] * N[i, 1] + l3[..., None] * N[i, 2]
        n /= np.linalg.norm(n, axis=-1, keepdims=True) + 1e-9
        # back faces (cards, cloth) get lit from the side facing the camera
        flip = (n @ VIEW_DEPTH) < 0
        n[flip] *= -1
        mat = mesh.materials[M[i]]
        if mat[0] == "tex":
            tex = mat[1]; th, tw = tex.shape[:2]
            u = l1 * UV[i, 0, 0] + l2 * UV[i, 1, 0] + l3 * UV[i, 2, 0]
            v = l1 * UV[i, 0, 1] + l2 * UV[i, 1, 1] + l3 * UV[i, 2, 1]
            tx = (np.mod(u, 1.0) * (tw - 1)).astype(int); ty = ((1 - np.mod(v, 1.0)) * (th - 1)).astype(int)
            texel = tex[ty, tx]
            alb = texel[..., :3] * mat[2]
            win &= texel[..., 3] > 0.5
        elif mat[0] == "emit":
            sub[win] = zz[win]
            color[ymin:ymax + 1, xmin:xmax + 1][win] = mat[1]
            alpha[ymin:ymax + 1, xmin:xmax + 1][win] = 1.0
            continue
        else:
            alb = np.broadcast_to(mat[1], gx.shape + (3,))
        lam = np.clip(n @ KEY, 0, 1)[..., None]
        sky = np.clip(n[..., 1], 0, 1)[..., None]
        rim = np.clip(1 - np.abs(n @ VIEW_DEPTH), 0, 1)[..., None] ** 3
        shade = alb * (AMB_COL + KEY_COL * lam * 0.95 + SKY_COL * sky) + RIM * rim
        sub[win] = zz[win]
        color[ymin:ymax + 1, xmin:xmax + 1][win] = shade[win]
        alpha[ymin:ymax + 1, xmin:xmax + 1][win] = 1.0

    rgba = np.dstack([np.clip(color, 0, 1), alpha])
    img = Image.fromarray((rgba * 255).astype(np.uint8), "RGBA")
    img = premul_resize(img, (W // SS, H // SS))

    if shadow > 0:                                                   # soft contact shadow on the footprint
        sh = Image.new("L", img.size, 0)
        foot = np.array([[-w / 2 * 0.8, 0, -h / 2 * 0.8], [w / 2 * 0.8, 0, -h / 2 * 0.8],
                         [w / 2 * 0.8, 0, h / 2 * 0.8], [-w / 2 * 0.8, 0, h / 2 * 0.8]])
        fx, fy = project(foot)
        from PIL import ImageDraw
        ImageDraw.Draw(sh).polygon([(float(a - ox), float(b - oy)) for a, b in zip(fx, fy)], fill=int(255 * shadow))
        sh = sh.filter(ImageFilter.GaussianBlur(9))
        base = Image.new("RGBA", img.size, (40, 24, 14, 0)); base.putalpha(sh)
        base.alpha_composite(img); img = base
    if out: img.save(out)
    return img


def premul_resize(img, size):
    a = np.asarray(img, np.float32) / 255.0
    pm = np.dstack([a[..., :3] * a[..., 3:], a[..., 3]])
    big = Image.fromarray((pm * 255).astype(np.uint8), "RGBA").resize(size, Image.LANCZOS)
    b = np.asarray(big, np.float32) / 255.0
    rgb = np.where(b[..., 3:] > 1e-3, b[..., :3] / np.maximum(b[..., 3:], 1e-3), 0)
    return Image.fromarray((np.dstack([np.clip(rgb, 0, 1), b[..., 3]]) * 255).astype(np.uint8), "RGBA")


# ---------------------------------------------------------------- procedural primitives
def box(c0, c1, y0, y1, r0, r1, mat, uvmap=None):
    """Axis-aligned box; uvmap(face, corner_uv) optional. Returns Mesh."""
    m = Mesh(); mi = m.add_material(mat)
    faces = {
        "top": ([(c0, y1, r0), (c1, y1, r0), (c1, y1, r1), (c0, y1, r1)], (0, 1, 0)),
        "c+": ([(c1, y0, r0), (c1, y0, r1), (c1, y1, r1), (c1, y1, r0)], (1, 0, 0)),
        "r+": ([(c1, y0, r1), (c0, y0, r1), (c0, y1, r1), (c1, y1, r1)], (0, 0, 1)),
        "c-": ([(c0, y0, r1), (c0, y0, r0), (c0, y1, r0), (c0, y1, r1)], (-1, 0, 0)),
        "r-": ([(c0, y0, r0), (c1, y0, r0), (c1, y1, r0), (c0, y1, r0)], (0, 0, -1)),
    }
    for name, (q, n) in faces.items():
        uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
        if uvmap: uv = [uvmap(name, u) for u in uv]
        m.tri([q[0], q[1], q[2]], [uv[0], uv[1], uv[2]], [n] * 3, mi)
        m.tri([q[0], q[2], q[3]], [uv[0], uv[2], uv[3]], [n] * 3, mi)
    return m


def cylinder(cc, cr, rad, y0, y1, mat, seg=16):
    m = Mesh(); mi = m.add_material(mat)
    for k in range(seg):
        a0, a1 = 2 * math.pi * k / seg, 2 * math.pi * (k + 1) / seg
        p0 = (cc + rad * math.cos(a0), cr + rad * math.sin(a0)); p1 = (cc + rad * math.cos(a1), cr + rad * math.sin(a1))
        n0 = (math.cos(a0), 0, math.sin(a0)); n1 = (math.cos(a1), 0, math.sin(a1))
        q = [(p0[0], y0, p0[1]), (p1[0], y0, p1[1]), (p1[0], y1, p1[1]), (p0[0], y1, p0[1])]
        m.tri([q[0], q[1], q[2]], [(0, 0)] * 3, [n0, n1, n1], mi)
        m.tri([q[0], q[2], q[3]], [(0, 0)] * 3, [n0, n1, n0], mi)
        m.tri([(cc, y1, cr), q[3], q[2]], [(0, 0)] * 3, [(0, 1, 0)] * 3, mi)
    return m


def quad(corners, mat, n):
    m = Mesh(); mi = m.add_material(mat)
    uv = [(0, 0), (1, 0), (1, 1), (0, 1)]
    m.tri([corners[0], corners[1], corners[2]], [uv[0], uv[1], uv[2]], [n] * 3, mi)
    m.tri([corners[0], corners[2], corners[3]], [uv[0], uv[2], uv[3]], [n] * 3, mi)
    return m


def tex_mat(pil_img, tint=(1, 1, 1)):
    return ("tex", np.asarray(pil_img.convert("RGBA"), np.float32) / 255.0, np.array(tint))


def emit(hexstr):
    return ("emit", np.array([int(hexstr[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]))


def bounds(mesh):
    P = np.array(mesh.P).reshape(-1, 3)
    return P.min(0), P.max(0)


def recenter(mesh):
    """Move the mesh so its footprint (c, r) is centred on the origin and it stands on y = 0."""
    lo, hi = bounds(mesh)
    return translate(mesh, -(lo[0] + hi[0]) / 2, -lo[1], -(lo[2] + hi[2]) / 2)


def scale_mesh(mesh, k):
    mesh.P = [[(p[0] * k, p[1] * k, p[2] * k) for p in tri] for tri in mesh.P]
    return mesh


def rotate(mesh, deg):
    a = math.radians(deg); ca, sa = math.cos(a), math.sin(a)
    mesh.P = [[(p[0] * ca - p[2] * sa, p[1], p[0] * sa + p[2] * ca) for p in tri] for tri in mesh.P]
    mesh.N = [[(n[0] * ca - n[2] * sa, n[1], n[0] * sa + n[2] * ca) for n in tri] for tri in mesh.N]
    return mesh


def col(hexstr):
    return ("col", np.array([int(hexstr[i:i + 2], 16) / 255.0 for i in (0, 2, 4)]))


def ellipsoid(cc, cy, cr, rx, ry, rz, mat, seg=18, ring=10, y_cut=None):
    """UVs are equirectangular: u = 0.5 faces +c (the character's front), v = 1 at the top."""
    """Ellipsoid centred at (cc, cy, cr); y_cut keeps only the part above that height (domes)."""
    m = Mesh(); mi = m.add_material(mat)
    def pt(i, j):
        th = math.pi * i / ring; ph = 2 * math.pi * j / seg
        n = (math.sin(th) * math.cos(ph), math.cos(th), math.sin(th) * math.sin(ph))
        p = (cc + rx * n[0], cy + ry * n[1], cr + rz * n[2])
        nn = np.array([n[0] / rx, n[1] / ry, n[2] / rz]); nn /= np.linalg.norm(nn)
        return p, tuple(nn)
    for i in range(ring):
        for j in range(seg):
            a, b, c, d = pt(i, j), pt(i + 1, j), pt(i + 1, j + 1), pt(i, j + 1)
            if y_cut is not None and min(a[0][1], b[0][1], c[0][1], d[0][1]) < y_cut: continue
            uv = lambda ii, jj: (jj / seg + 0.5, 1 - ii / ring)      # sampled with mod 1: no seam
            ua, ub, uc, ud = uv(i, j), uv(i + 1, j), uv(i + 1, j + 1), uv(i, j + 1)
            m.tri([a[0], b[0], c[0]], [ua, ub, uc], [a[1], b[1], c[1]], mi)
            m.tri([a[0], c[0], d[0]], [ua, uc, ud], [a[1], c[1], d[1]], mi)
    return m


def rotate_about(mesh, axis, deg, pivot):
    """Rotate a mesh about an axis ('c', 'y' or 'r') through pivot (c, y, r)."""
    a = math.radians(deg); ca, sa = math.cos(a), math.sin(a)
    i, j = {"c": (1, 2), "y": (0, 2), "r": (0, 1)}[axis]
    def f(p, is_n):
        q = list(p) if is_n else [p[k] - pivot[k] for k in range(3)]
        q[i], q[j] = q[i] * ca - q[j] * sa, q[i] * sa + q[j] * ca
        return tuple(q) if is_n else tuple(q[k] + pivot[k] for k in range(3))
    mesh.P = [[f(p, False) for p in tri] for tri in mesh.P]
    mesh.N = [[f(n, True) for n in tri] for tri in mesh.N]
    return mesh


def outline(img, px=2, colr=(46, 30, 24)):
    a = img.split()[3].filter(ImageFilter.MaxFilter(px * 2 + 1))
    o = Image.new("RGBA", img.size, colr + (0,)); o.putalpha(a)
    o.alpha_composite(img); return o


def render_character(mesh, out=None, size=(256, 512), shadow=0.35, shadow_r=0.28, feet=12, line=0):
    """Render a character whose feet are at the origin onto a fixed 256 x 512 canvas.
    The feet sit `feet` px above the bottom edge (the sprite pivot), so toes are not cut off."""
    img = render(mesh, footprint=(0.4, 0.4), shadow=0)       # image bottom = 25.6 px below the feet
    if line: img = outline(img, line)
    canvas = Image.new("RGBA", size, (0, 0, 0, 0))
    fy = size[1] - feet
    if shadow > 0:
        from PIL import ImageDraw
        sh = Image.new("L", size, 0)
        rx, ry = shadow_r * HALF_W * 1.4, shadow_r * HALF_H * 1.4
        ImageDraw.Draw(sh).ellipse((size[0] / 2 - rx, fy - ry, size[0] / 2 + rx, fy + ry), fill=int(255 * shadow))
        sh = sh.filter(ImageFilter.GaussianBlur(4))
        base = Image.new("RGBA", size, (40, 24, 14, 0)); base.putalpha(sh); canvas = base
    canvas.alpha_composite(img, (int(size[0] / 2 - img.width / 2), int(fy + 0.4 * HALF_H - img.height)))
    if out: canvas.save(out)
    return canvas
