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


def patch(p, color, glow=(0, 0, 0)):
    """Colors an unused corner of the texture, and returns its UV. Parts added to the mesh get their color from it."""
    if not hasattr(p, "taken"):
        p.taken = ~np.isnan(p.raw_z)
    free = Image.fromarray((~p.taken).astype(np.uint8) * 255).filter(ImageFilter.MinFilter(21))
    spots = np.argwhere(np.asarray(free) > 0)
    spots = spots[(spots > 10).all(1) & (spots < SIZE - 10).all(1)]
    y, x = spots[len(spots) // 2]
    area = np.s_[y - 9:y + 10, x - 9:x + 10]
    p.rgb[area], p.glow[area], p.taken[area] = color, glow, True
    return np.array([(x + .5) / SIZE, 1 - (y + .5) / SIZE])


class Parts:
    """Adds small shapes to a mesh."""
    def __init__(self, v, n, t, tri):
        self.v, self.n, self.t, self.tri = list(v), list(n), list(t), list(map(tuple, tri))

    def face(self, corners, uv, outward, normals=None):
        """One triangle that faces outward. Flat shaded unless it is given normals."""
        corners = list(corners)
        normal = np.cross(corners[1] - corners[0], corners[2] - corners[0])
        size = np.linalg.norm(normal)
        if size < 1e-12:
            return
        normals = list(normals) if normals is not None else None
        if normal @ outward < 0:
            corners, normal = corners[::-1], -normal
            normals = normals[::-1] if normals else None
        start = len(self.v)
        self.v += corners
        self.n += normals or [normal / size] * 3
        self.t += [uv] * 3
        self.tri.append((start, start + 1, start + 2))

    def ball(self, center, radius, uv, sides=8, rings=5):
        def at(i, j):
            a, b = np.pi * i / rings, 2 * np.pi * j / sides
            return np.array([np.sin(a) * np.cos(b), np.sin(a) * np.sin(b), np.cos(a)])
        for i in range(rings):
            for j in range(sides):
                q = [at(i, j), at(i + 1, j), at(i + 1, j + 1), at(i, j + 1)]
                for f in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):
                    self.face([center + radius * k for k in f], uv, sum(f), f)

    def cone(self, root, axis, height, wide, narrow, uv, top_uv, sides=6):
        """A cut-off cone with a sunken top, like a barnacle."""
        side = np.cross(axis, [0, 0, 1.])
        side /= np.linalg.norm(side)
        up = np.cross(axis, side)
        ring = [np.cos(k) * side + np.sin(k) * up for k in np.arange(sides) * 2 * np.pi / sides]
        low, high = [root + wide * r for r in ring], [root + axis * height + narrow * r for r in ring]
        pit = root + axis * height * .55
        for i in range(sides):
            j = (i + 1) % sides
            out = ring[i] + ring[j]
            self.face((low[i], low[j], high[j]), uv, out)
            self.face((low[i], high[j], high[i]), uv, out)
            self.face((high[i], high[j], pit), top_uv, axis)

    def tube(self, path, radius, uv, sides=5):
        """A closed tube along a path around the Z axis."""
        path = np.asarray(path)
        along = np.gradient(path, axis=0)
        along /= np.linalg.norm(along, axis=1)[:, None]
        out = path * [1, 1, 0]
        out -= (out * along).sum(1)[:, None] * along
        out /= np.linalg.norm(out, axis=1)[:, None]
        other = np.cross(along, out)
        rings = [[np.cos(k) * out[i] + np.sin(k) * other[i] for k in np.arange(sides) * 2 * np.pi / sides] for i in range(len(path))]
        for i in range(len(path) - 1):
            for a in range(sides):
                b = (a + 1) % sides
                q = [(i, a), (i + 1, a), (i + 1, b), (i, b)]
                for f in ((q[0], q[1], q[2]), (q[0], q[2], q[3])):
                    normals = [rings[k][m] for k, m in f]
                    self.face([path[k] + radius * rings[k][m] for k, m in f], uv, sum(normals), normals)
        for i, way in ((0, -1), (len(path) - 1, 1)):
            for a in range(sides):
                self.face([path[i], path[i] + radius * rings[i][a], path[i] + radius * rings[i][(a + 1) % sides]], uv, along[i] * way)

    def mesh(self):
        return np.array(self.v), np.array(self.n), np.array(self.t), np.array(self.tri)


def blueberry(v, n, t, tri, p):
    """A fat leaf wrap without a filter, with a few berries stuck to it."""
    body = p.paper | p.filter
    p.fill(body, (74, 58, 104))
    wrap = (p.a / 6.2832 + p.z * 3.2) % 1
    p.fill(body, (112, 84, 150), np.clip(noise(p.z, p.a, 6, 5, 11) * 2.4, 0, 1) * .7)
    p.fill(body, (150, 122, 186), np.clip(1 - np.abs((wrap * 5) % 1 - .5) * 14, 0, 1) * .3)
    p.fill(body, (38, 28, 60), np.clip(1 - wrap * 9, 0, 1) * .9)
    p.ember((140, 96, 255))
    skin, light = patch(p, (62, 84, 172)), patch(p, (28, 34, 84))

    def shape(q):
        z = q[:, 2]
        r = (1.15 + .75 * np.clip(z, 0, 1) ** .8) * (1 + .035 * np.sin(z * 23))
        return np.column_stack([q[:, 0] * r, q[:, 1] * r, z])
    v, n = deform(v, n, shape)
    parts = Parts(v, n, t, tri)
    for angle, z, size in ((1.9, .42, .030), (2.6, .47, .024), (1.3, .485, .026), (4.6, .60, .029), (5.3, .645, .023), (.2, .36, .025), (3.6, .30, .023)):
        out = np.array([np.cos(angle), np.sin(angle), 0])
        center = out * (.036 * (1.15 + .75 * z ** .8) + size * .45) + np.array([0, 0, z])
        parts.ball(center, size, skin)
        # The little crown on top of a blueberry.
        parts.cone(center + out * size * .8, out, size * .34, size * .5, size * .56, light, light, 5)
    return parts.mesh()


def seadog(v, n, t, tri, p):
    """Sailor stripes, rope around the filter and barnacles."""
    p.fill(p.paper, (206, 212, 208))
    p.fill(p.paper & ((p.z * 11.5) % 1 < .42) & (p.z > .33), (40, 66, 104))
    p.fill(p.paper, (120, 134, 132), np.clip(noise(p.z, p.a, 4, 3, 21) * 2.5, 0, 1) * .6)
    p.fill(p.filter, (96, 76, 54))
    p.ember((255, 150, 60))
    rope, shell, hole = patch(p, (196, 164, 108)), patch(p, (190, 186, 170)), patch(p, (58, 54, 52))

    def sway(z):
        # Straight between the cuts, like the mesh itself.
        k = np.array([0, *CUTS["seadog"], 1])
        return np.interp(z, k, .018 * np.sin(np.clip((k - .3) / .7, 0, 1) * 4.4))
    v, n = deform(v, n, lambda q: np.column_stack([q[:, 0] * 1.12, q[:, 1] * 1.12 + sway(q[:, 2]), q[:, 2]]))
    parts = Parts(v, n, t, tri)
    turn = np.linspace(0, 4.5 * 2 * np.pi, 55)
    parts.tube(np.column_stack([.045 * np.cos(turn), .045 * np.sin(turn), .205 + turn / turn[-1] * .095]), .0105, rope)
    # The loose end of the rope.
    end = np.linspace(0, 1, 6)
    parts.tube(np.column_stack([.047 + .016 * end, -.004 - .062 * end, .297 + .03 * np.sin(end * 3)]), .0095, rope)
    rng = np.random.default_rng(8)
    for angle, z in ((1.7, .47), (2.25, .50), (1.25, .515), (1.8, .545), (5.0, .66), (4.5, .69), (5.3, .705), (3.3, .80), (.3, .76), (.7, .79), (3.0, .42)):
        out = np.array([np.cos(angle), np.sin(angle), 0])
        size = rng.uniform(.013, .021)
        axis = out + np.array([0, 0, rng.uniform(-.25, .25)])
        parts.cone(out * .037 + np.array([0, sway(z), z]), axis / np.linalg.norm(axis), size * 1.35, size, size * .55, shell, hole)
    return parts.mesh()


def ashen(v, n, t, tri, p):
    """A gnarled, charred cheroot with glowing cracks."""
    body = p.paper | p.filter
    p.fill(body, (52, 45, 43))
    p.fill(body, (92, 84, 80), np.clip(noise(p.z, p.a, 5, 5, 31) * 2.4, 0, 1) * .75)
    p.fill(body, (24, 20, 20), np.clip(noise(p.z, p.a, 9, 6, 32) * 2.4, 0, 1) * .8)
    p.ember((255, 84, 18))
    crack = np.clip(1 - np.abs(noise(p.z, p.a, 5, 4, 33)) * 24, 0, 1) * np.clip((p.z - .16) * 1.9, 0, 1) * body
    p.fill(body, (150, 44, 14), crack)
    p.glow = np.maximum(p.glow, crack[..., None] * np.array([255, 84, 16.]))

    def shape(q):
        z = q[:, 2]
        r = .85 + 1.0 * np.sin(np.clip(z * .78 + .06, 0, 1) * np.pi) ** .9 + .07 * np.sin(z * 26) + .05 * np.sin(z * 41 + 2)
        return np.column_stack([q[:, 0] * r + .005 * np.sin(z * 8), q[:, 1] * r + .007 * np.sin(z * 6 + .4) - .003, z])
    return (*deform(v, n, shape), t, tri)


def northern(v, n, t, tri, p):
    """Night-blue twisted paper with an aurora and stars that glow in the dark."""
    p.fill(p.paper, (24, 34, 74))
    p.fill(p.filter, (226, 234, 242))
    p.fill((p.z > .262) & (p.z < .30) & ~p.ash, (176, 26, 44))
    p.ember((70, 255, 176))
    sky = p.paper & (p.z > .31)
    # Two curtains of light that wave around the cig. They are sharp below and fade out above.
    for middle, color, waves, phase in ((.50, (40, 235, 140), 2, 0.), (.72, (150, 80, 255), 3, 1.9)):
        above = p.z - middle - .055 * np.sin(p.a * waves + phase) - .02 * np.sin(p.a * 5 + phase * 2)
        light = np.where(above < 0, np.clip(1 + above * 38, 0, 1), np.clip(1 - above * 5.6, 0, 1) ** 1.6)
        light = light * (.72 + .28 * np.sin(p.a * 24)) * sky
        p.fill(sky, color, light * .85)
        p.glow = np.maximum(p.glow, light[..., None] * np.array(color, float) * .62)
    rng = np.random.default_rng(5)
    spots = np.argwhere(sky)
    y, x = np.mgrid[:SIZE, :SIZE]
    for cy, cx in spots[rng.integers(0, len(spots), 46)]:
        star = ((y - cy) ** 2 + (x - cx) ** 2 < rng.choice([2.5, 5])) & sky
        p.rgb[star], p.glow[star] = (236, 244, 255), (150, 170, 200)

    def twist(q):
        z = q[:, 2]
        k = np.clip((z - .3) * 6, 0, 1) * np.clip((1.02 - z) * 8, 0, 1)
        a = np.arctan2(q[:, 1], q[:, 0])
        r = 1.12 + k * .17 * np.cos(3 * (a - z * 6.5))
        return np.column_stack([q[:, 0] * r, q[:, 1] * r, z])
    return (*deform(v, n, twist), t, tri)


VARIANTS = {"swamp": swamp, "frost": frost, "plains": plains, "yggdrasil": yggdrasil,
            "blueberry": blueberry, "seadog": seadog, "ashen": ashen, "northern": northern}


# Every cut adds triangles, and the count grows quickly, so only the shapes that need them get any.
CUTS = {
    "swamp": (.3, .4, .5, .6, .7, .8, .88),
    "yggdrasil": (.025, .07, .15, .269, .271, .419, .421),
    "blueberry": (.2, .4, .6, .8),
    "seadog": (.3, .4, .5, .6, .7, .8, .9),
    "ashen": (.08, .16, .25, .36, .48, .6, .72, .84),
    "northern": (.31, .4, .5, .6, .7, .8, .9),
}


def build(name, v, n, t, tri, base, emissive):
    p_z, p_a = surface_map(v, t, tri)
    v, n, t, tri = slice_along(v, n, t, tri, CUTS.get(name, ()))
    paint = Paint(base, emissive, p_z, p_a)
    paint.raw_z = p_z
    v, n, t, tri = VARIANTS[name](v, n, t, tri, paint)
    return v, n, t, tri, *paint.images()
