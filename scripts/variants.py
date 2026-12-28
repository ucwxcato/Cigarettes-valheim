"""Reshapes and repaints the base cig for each variant. Used by convert-model.py."""
import numpy as np
from PIL import Image, ImageFilter

SIZE = 512


def slice_along(v, n, t, tri, cuts):
    """Splits triangles at the given Z values. The source tube has no vertices between its ends, so it can't bend."""
    v, n, t = [list(map(np.asarray, a)) for a in (v, n, t)]
    tris = [tuple(x) for x in tri]
    for cut in cuts:
        cache, out = {}, []

        def mid(a, b):
            key = (min(a, b), max(a, b))
            if key not in cache:
                a, b = key
                k = (cut - v[a][2]) / (v[b][2] - v[a][2])
                v.append(v[a] + k * (v[b] - v[a]))
                m = n[a] + k * (n[b] - n[a])
                n.append(m / (np.linalg.norm(m) + 1e-9))
                t.append(t[a] + k * (t[b] - t[a]))
                cache[key] = len(v) - 1
            return cache[key]

        for f in tris:
            side = [v[i][2] > cut + 1e-6 for i in f]
            if all(side) or not any(side) or min(abs(v[i][2] - cut) for i in f) < 1e-6:
                out.append(f)
                continue
            lone = side.index(sum(side) == 1)
            a, b, c = f[lone], f[(lone + 1) % 3], f[(lone + 2) % 3]
            ab, ac = mid(a, b), mid(a, c)
            out += [(a, ab, ac), (ab, b, c), (ab, c, ac)]
        tris = out
    return np.array(v), np.array(n), np.array(t), np.array(tris)


def deform(v, n, f):
    """Moves vertices with f and turns the normals to match."""
    e = 1e-4
    jac = np.stack([(f(v + e * axis) - f(v - e * axis)) / (2 * e) for axis in np.eye(3)], axis=2)
    out = np.einsum("nij,nj->ni", np.linalg.inv(jac).transpose(0, 2, 1), n)
    return f(v), out / (np.linalg.norm(out, axis=1)[:, None] + 1e-9)


def surface_map(v, t, tri):
    """For every texel: position along the cig, and angle around it. NaN where the mesh uses no texture."""
    pos = np.full((SIZE, SIZE, 3), np.nan)
    p = np.column_stack([t[:, 0], 1 - t[:, 1]]) * SIZE
    for f in tri:
        a, b, c = p[f]
        d = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(d) < 1e-9:
            continue
        lo = np.clip(np.floor(p[f].min(0)).astype(int) - 1, 0, SIZE - 1)
        hi = np.clip(np.ceil(p[f].max(0)).astype(int) + 1, 0, SIZE - 1)
        x, y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        k = ((x + .5 - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y + .5 - a[1])) / d
        m = ((b[0] - a[0]) * (y + .5 - a[1]) - (x + .5 - a[0]) * (b[1] - a[1])) / d
        ok = (k >= -.02) & (m >= -.02) & (k + m <= 1.02)
        pos[y[ok], x[ok]] = v[f[0]] + k[ok][:, None] * (v[f[1]] - v[f[0]]) + m[ok][:, None] * (v[f[2]] - v[f[0]])
    return pos[..., 2], np.arctan2(pos[..., 1], pos[..., 0])


def noise(z, a, freq_z, freq_a, seed):
    """Smooth noise that wraps around the cig."""
    rng = np.random.default_rng(seed)
    total = np.zeros_like(z)
    for i in range(10):
        total += np.sin(z * freq_z * rng.uniform(.4, 1.6) * 6.28 + rng.integers(0, freq_a + 1) * a + rng.uniform(0, 6.28))
    return total / 10


class Paint:
    def __init__(self, base, emissive, z, a):
        self.rgb = np.asarray(base.resize((SIZE, SIZE), Image.LANCZOS)).astype(float)
        self.glow = np.asarray(emissive.resize((SIZE, SIZE), Image.LANCZOS)).astype(float)
        self.z, self.a = np.nan_to_num(z, nan=.6), np.nan_to_num(a)
        light = self.rgb.mean(2)
        warm = self.rgb[..., 0] - self.rgb[..., 2]
        self.ash = light < 60
        self.filter = (warm > 45) & (self.z < .5) & ~self.ash
        self.paper = ~self.filter & ~self.ash
        self.detail = np.ones_like(light)
        for m in (self.filter, self.paper):
            self.detail[m] = light[m] / np.median(light[m])

    def fill(self, mask, color, strength=1.0):
        s = np.broadcast_to(np.asarray(strength, float), mask.shape)[mask][:, None]
        self.rgb[mask] = self.rgb[mask] * (1 - s) + np.array(color) * self.detail[mask][:, None] * s

    def ember(self, color):
        power = self.glow.max(2, keepdims=True) / 255
        self.glow = power * np.array(color, float)
        hot = self.ash & (self.rgb[..., 0] - self.rgb[..., 2] > 15)
        self.rgb[hot] = np.array(color) * .35

    def images(self):
        return [Image.fromarray(np.clip(x, 0, 255).astype(np.uint8)).resize((256, 256), Image.LANCZOS) for x in (self.rgb, self.glow)]


def swamp(v, n, t, tri, p):
    p.fill(p.paper, (150, 160, 104))
    stain = np.clip(noise(p.z, p.a, 3, 2, 1) * 2.6, 0, 1)
    p.fill(p.paper, (70, 92, 38), stain * .85)
    p.fill(p.paper & (noise(p.z, p.a, 7, 4, 5) > .42), (44, 54, 24), .8)
    p.fill(p.filter, (52, 66, 36))
    p.fill((p.z > .285) & (p.z < .31) & ~p.ash, (120, 200, 60))
    p.ember((110, 255, 50))

    def bend(q):
        z = q[:, 2]
        r = 1.05 + .10 * np.sin(z * 17) + .07 * np.sin(z * 31 + 1)
        r = np.where(z > .9, 1.05 + (r - 1.05) * np.clip((1 - z) * 10, 0, 1), r)
        k = np.clip((z - .3) / .7, 0, 1)
        return np.column_stack([q[:, 0] * r + .05 * np.sin(k * 5.2), q[:, 1] * r - .11 * k ** 1.6 + .03 * np.sin(k * 9), z])
    return (*deform(v, n, bend), t, tri)


def crystals(v, n, t, tri, uv, count, seed):
    """Adds small flat-shaded ice shards growing out of the paper."""
    rng = np.random.default_rng(seed)
    v, n, t, tri = list(v), list(n), list(t), list(tri)
    for i in range(count):
        angle, z = rng.uniform(0, 6.28), rng.choice([rng.uniform(.3, .46), rng.uniform(.3, .82)])
        out = np.array([np.cos(angle), np.sin(angle), 0])
        axis = out + np.array([0, 0, rng.uniform(-.7, .9)])
        axis /= np.linalg.norm(axis)
        side = np.cross(axis, [0, 0, 1.])
        side /= np.linalg.norm(side)
        up = np.cross(axis, side)
        length, width = rng.uniform(.028, .062), rng.uniform(.008, .015)
        root = out * .036 + np.array([0, 0, z])
        ring = [root + width * (np.cos(k) * side + np.sin(k) * up) for k in np.arange(4) * 1.5708]
        waist = [q + axis * length * .55 for q in ring]
        faces = [(ring[k], ring[(k + 1) % 4], waist[(k + 1) % 4]) for k in range(4)] + \
                [(ring[k], waist[(k + 1) % 4], waist[k]) for k in range(4)] + \
                [(waist[k], waist[(k + 1) % 4], root + axis * length) for k in range(4)]
        for f in faces:
            normal = np.cross(f[1] - f[0], f[2] - f[0])
            if normal @ (sum(f) / 3 - root - axis * length * .4) < 0:
                f, normal = f[::-1], -normal
            start = len(v)
            for q in f:
                v.append(q); n.append(normal / np.linalg.norm(normal)); t.append(uv)
            tri.append((start, start + 1, start + 2))
    return np.array(v), np.array(n), np.array(t), np.array(tri)


def frost(v, n, t, tri, p):
    p.fill(p.paper, (206, 228, 242))
    p.fill(p.paper, (150, 198, 232), np.clip(noise(p.z, p.a, 5, 5, 2) * 2.5, 0, 1) * .7)
    p.fill(p.paper, (120, 176, 222), np.clip(1 - (p.z - .3) * 5, 0, 1) * .8)
    p.fill(p.filter, (44, 88, 138))
    p.fill((p.z > .255) & (p.z < .30) & ~p.ash, (226, 240, 250))
    p.ember((70, 190, 255))
    # An unused corner of the texture gives the shards their own color.
    used = ~np.isnan(p.raw_z)
    free = Image.fromarray((~used).astype(np.uint8) * 255).filter(ImageFilter.MinFilter(21))
    spots = np.argwhere(np.asarray(free) > 0)
    y, x = spots[len(spots) // 2] if len(spots) else np.argwhere(p.paper & (p.z > .5))[0]
    if len(spots):
        p.rgb[y - 9:y + 10, x - 9:x + 10] = (176, 222, 250)
        p.glow[y - 9:y + 10, x - 9:x + 10] = (8, 26, 42)
    return crystals(v, n, t, tri, np.array([(x + .5) / SIZE, 1 - (y + .5) / SIZE]), 20, 4)


def plains(v, n, t, tri, p):
    p.fill(p.paper, (240, 232, 214))
    p.fill(p.filter, (168, 24, 22))
    p.fill((p.z > .275) & (p.z < .295) & ~p.ash, (226, 178, 74))
    p.fill((p.z > .315) & (p.z < .325) & ~p.ash, (226, 178, 74))
    zigzag = np.abs((p.a / 6.2832 * 8) % 1 - .5) * .09
    p.fill((np.abs(p.z - .385 - zigzag) < .014) & ~p.ash, (178, 30, 26))
    p.ember((255, 74, 20))
    return (*deform(v, n, lambda q: q * [1.28, 1.28, 1]), t, tri)


def yggdrasil(v, n, t, tri, p):
    body = p.paper | p.filter
    p.fill(body, (96, 58, 30))
    twist = p.a + p.z * 13
    vein = np.abs(np.sin(twist * 1.0 + .25 * np.sin(p.z * 40)))
    p.fill(body, (58, 32, 16), np.clip(1 - vein * 5, 0, 1) * .9)
    p.fill(body, (128, 82, 44), np.clip(noise(p.z, p.a, 9, 6, 3) * 2, 0, 1) * .55)
    band = (p.z > .27) & (p.z < .42) & ~p.ash
    p.fill(band, (222, 168, 52))
    p.fill((np.abs(p.z - .285) < .007) & band, (122, 78, 18))
    p.fill((np.abs(p.z - .405) < .007) & band, (122, 78, 18))
    # A small glowing tree-like rune, repeated around the band.
    u, w = (p.a / 6.2832 * 6) % 1 - .5, (p.z - .345) / .045
    rune = (np.abs(w) < 1) & ((np.abs(u) < .06) | (np.abs(np.abs(u) - (w + .1) * .33) < .055) & (w > -.1))
    p.fill(rune & band, (32, 70, 64))
    p.ember((255, 186, 60))
    p.glow[rune & band] = (30, 110, 96)

    def shape(q):
        z = q[:, 2]
        mouth = np.sqrt(np.clip(z / .16, .0, 1) * (2 - np.clip(z / .16, 0, 1)))
        r = (.95 + 1.15 * mouth) * (1 - .10 * z ** 2) + .07 * ((z > .27) & (z < .42))
        return np.column_stack([q[:, 0] * r, q[:, 1] * r, z])
    return (*deform(v, n, shape), t, tri)


VARIANTS = {"swamp": swamp, "frost": frost, "plains": plains, "yggdrasil": yggdrasil}


# Every cut adds triangles, and the count grows quickly, so only the shapes that need them get any.
CUTS = {
    "swamp": (.3, .4, .5, .6, .7, .8, .88),
    "yggdrasil": (.025, .07, .15, .269, .271, .419, .421),
}


def build(name, v, n, t, tri, base, emissive):
    p_z, p_a = surface_map(v, t, tri)
    v, n, t, tri = slice_along(v, n, t, tri, CUTS.get(name, ()))
    paint = Paint(base, emissive, p_z, p_a)
    paint.raw_z = p_z
    v, n, t, tri = VARIANTS[name](v, n, t, tri, paint)
    return v, n, t, tri, *paint.images()
