"""Converts assets/glb/pipe1.glb into the small files embedded in the DLL.

Needs: pip install numpy pillow scipy fast-simplification xatlas

The scan has 100,000 triangles. This reduces it, gives it new texture coordinates, copies the scan's colors
over, and adds a bed of tobacco in the bowl. The file layout is the same as in convert-model.py. The mouthpiece
is at the origin, the pipe points along +Z with the bowl opening up (+Y), in Unity's left-handed space.
The emissive texture is grey, so each filling can tint it.
"""
import io
import json
import pathlib
import struct

import fast_simplification
import numpy as np
import xatlas
from PIL import Image
from scipy.ndimage import distance_transform_edt, gaussian_filter
from scipy.spatial import cKDTree

ROOT = pathlib.Path(__file__).resolve().parent.parent
OUT = ROOT / "src" / "CigarettesWithBuffs" / "Assets"
TRIANGLES = 6000
SIZE = 512
PATCH = 72           # Pixels along the top of the texture kept for the tobacco.
PITCH = 27           # Degrees. Makes the mouthpiece level, so the bowl hangs below the chin.


def load():
    blob = (ROOT / "assets" / "glb" / "pipe1.glb").read_bytes()
    size = struct.unpack("<I", blob[12:16])[0]
    doc, data = json.loads(blob[20:20 + size]), blob[28 + size:]
    views, accessors = doc["bufferViews"], doc["accessors"]

    def array(index, dtype, width):
        a = accessors[index]
        start = views[a["bufferView"]].get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(data, dtype, a["count"] * width, start).reshape(-1, width)

    prim = doc["meshes"][0]["primitives"][0]
    texture = doc["materials"][0]["pbrMetallicRoughness"]["baseColorTexture"]["index"]
    view = views[doc["images"][doc["textures"][texture]["source"]]["bufferView"]]
    start = view.get("byteOffset", 0)
    image = Image.open(io.BytesIO(data[start:start + view["byteLength"]])).convert("RGB")
    att = prim["attributes"]
    return (array(att["POSITION"], "<f4", 3).astype(float), array(att["TEXCOORD_0"], "<f4", 2).astype(float),
            array(prim["indices"], "<u4", 1).reshape(-1, 3).astype(np.int64), np.asarray(image).astype(float))


def align(v):
    """Turns the scan so that the mouthpiece is at the origin and the bowl opens upwards."""
    centered = v - v.mean(0)
    _, _, axes = np.linalg.svd(centered, full_matrices=False)
    if np.linalg.det(axes) < 0:
        axes[2] *= -1
    p = centered @ axes.T
    if abs(p[:, 0].max()) < abs(p[:, 0].min()):    # The heavy bowl is near the center of mass, the mouthpiece is far.
        p[:, [0, 2]] *= -1
    collar = p[np.abs(p[:, 0] - p[:, 0].min() - 0.06) < 0.01]
    if collar[:, 1].mean() > 0:                    # The bowl bends away from this collar, so it must be low.
        p[:, [1, 2]] *= -1
    c, s = np.cos(np.radians(PITCH)), np.sin(np.radians(PITCH))
    p = np.column_stack([p[:, 0] * c - p[:, 1] * s, p[:, 0] * s + p[:, 1] * c, p[:, 2]])
    p = np.column_stack([-p[:, 2], p[:, 1], -p[:, 0]])
    end = p[p[:, 2] < p[:, 2].min() + 0.003]
    p -= (end.max(0) + end.min(0)) / 2
    p[:, 2] -= p[:, 2].min()
    return p / p[:, 2].max()


def outward(v, tri):
    """Unity expects cross(b-a, c-a) to point out of the surface, so the signed volume must be positive."""
    volume = (v[tri[:, 0]] * np.cross(v[tri[:, 1]], v[tri[:, 2]])).sum()
    return tri if volume > 0 else tri[:, ::-1]


def smooth_normals(v, tri):
    face = np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]])
    n = np.zeros_like(v)
    for k in range(3):
        np.add.at(n, tri[:, k], face)
    return n / (np.linalg.norm(n, axis=1)[:, None] + 1e-20)


def surface_samples(v, uv, tri, image, count=1500000, seed=3):
    """Random points on the scan with their color and direction."""
    rng = np.random.default_rng(seed)
    a, b, c = (v[tri[:, k]] for k in range(3))
    cross = np.cross(b - a, c - a)
    area = np.linalg.norm(cross, axis=1)
    pick = rng.choice(len(tri), count, p=area / area.sum())
    r = rng.random((count, 2))
    r[r.sum(1) > 1] = 1 - r[r.sum(1) > 1]
    w = np.column_stack([1 - r.sum(1), r])[:, :, None]
    points = (v[tri[pick]] * w).sum(1)
    coords = (uv[tri[pick]] * w).sum(1) % 1
    h, wide = image.shape[:2]
    colors = image[(coords[:, 1] * h).astype(int) % h, (coords[:, 0] * wide).astype(int) % wide]
    return points, colors, cross[pick] / (area[pick][:, None] + 1e-20)


def bake(v, n, uv, tri, samples):
    """Fills the new texture. uv is in pixels, with y down."""
    points, colors, normals = samples
    where = np.zeros((SIZE, SIZE), bool)
    position, direction = np.zeros((SIZE, SIZE, 3)), np.zeros((SIZE, SIZE, 3))
    for t in tri:
        x, y = uv[t, 0], uv[t, 1]
        d = (x[1] - x[0]) * (y[2] - y[0]) - (x[2] - x[0]) * (y[1] - y[0])
        if abs(d) < 1e-9:
            continue
        gx, gy = np.meshgrid(np.arange(max(0, int(x.min()) - 1), min(SIZE, int(x.max()) + 2)),
                             np.arange(max(0, int(y.min()) - 1), min(SIZE, int(y.max()) + 2)))
        px, py = gx + .5, gy + .5
        p = ((px - x[0]) * (y[2] - y[0]) - (x[2] - x[0]) * (py - y[0])) / d
        q = ((x[1] - x[0]) * (py - y[0]) - (px - x[0]) * (y[1] - y[0])) / d
        k = (p >= -.02) & (q >= -.02) & (p + q <= 1.02)
        w = np.stack([1 - p[k] - q[k], p[k], q[k]], 1)
        where[gy[k], gx[k]] = True
        position[gy[k], gx[k]] = w @ v[t]
        direction[gy[k], gx[k]] = w @ n[t]
    # Look a little along the normal too, so the thin bowl wall doesn't pick up color from its other side.
    tree = cKDTree(np.column_stack([points, normals * .03]))
    _, near = tree.query(np.column_stack([position[where], direction[where] * .03]), k=6, workers=-1)
    image = np.zeros((SIZE, SIZE, 3))
    image[where] = colors[near].mean(1)
    # Spread the colors past the edges of each piece, so no seams show from a distance.
    fill = distance_transform_edt(~where, return_distances=False, return_indices=True)
    return image[fill[0], fill[1]]


def find_opening(v, n):
    """Returns the center, direction and inner radius of the bowl a little below its rim."""
    bowl = v[:, 2] > 0.72
    top = v[bowl][np.argsort(-v[bowl][:, 1])[:max(40, bowl.sum() // 40)]]
    up = np.array([0., 1., 0.])
    for _ in range(12):
        height = v[bowl] @ up
        rim = v[bowl][height > height.max() - 0.012]
        center = (rim.max(0) + rim.min(0)) / 2
        _, _, axes = np.linalg.svd(rim - rim.mean(0), full_matrices=False)
        normal = axes[2] * np.sign(axes[2][1])
        up = up * .5 + normal * .5
        up /= np.linalg.norm(up)
    center = center - up * 0.035
    offset = v - center
    along = offset @ up
    radial = offset - along[:, None] * up
    distance = np.linalg.norm(radial, axis=1)
    inside = bowl & (np.abs(along) < 0.02) & ((radial * n).sum(1) < 0) & (distance < .12)
    print("bowl", center, up, "inner wall points", inside.sum(), "radius", np.percentile(distance[inside], [5, 50, 95]))
    center = center + radial[inside].mean(0)
    distance = np.linalg.norm((v - center) - ((v - center) @ up)[:, None] * up, axis=1)
    return center, up, np.percentile(distance[inside], 90)


def tobacco(center, up, radius, rings=5, around=24, seed=5):
    """A slightly bumpy disc that fills the bowl. Its edge goes into the wall, so there is no gap."""
    rng = np.random.default_rng(seed)
    side = np.cross(up, [0, 0, 1.])
    side /= np.linalg.norm(side)
    front = np.cross(up, side)
    v, uv = [center + up * .012], [(.5, .5)]
    for r in range(1, rings + 1):
        for a in np.arange(around) / around * 2 * np.pi:
            f = r / rings
            bump = .012 * (1 - f * f) + rng.uniform(-.005, .005)
            v.append(center + (side * np.cos(a) + front * np.sin(a)) * radius * 1.06 * f + up * bump)
            uv.append((.5 + .47 * f * np.cos(a), .5 + .47 * f * np.sin(a)))
    tri = [(0, 1 + (a + 1) % around, 1 + a) for a in range(around)]
    for r in range(rings - 1):
        for a in range(around):
            i, j = 1 + r * around + a, 1 + r * around + (a + 1) % around
            tri += [(i, j, i + around), (j, j + around, i + around)]
    v, tri = np.array(v), np.array(tri)
    face = np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]])
    tri[(face @ up) < 0] = tri[(face @ up) < 0][:, ::-1]
    return v, smooth_normals(v, tri), np.array(uv), tri


def tobacco_textures(size=PATCH, seed=11):
    rng = np.random.default_rng(seed)
    fine, coarse = gaussian_filter(rng.random((size, size)), .8), gaussian_filter(rng.random((size, size)), 4)
    fine, coarse = ((a - a.min()) / (a.max() - a.min()) for a in (fine, coarse))
    y, x = np.mgrid[0:size, 0:size] / (size - 1) * 2 - 1
    middle = np.clip(1.15 - np.hypot(x, y), 0, 1)
    base = np.array([34, 24, 17]) + fine[..., None] * [62, 48, 36]
    base = base + (np.clip(coarse - .6, 0, 1) * 2.2 * middle)[..., None] * [120, 116, 110]    # Ash.
    glow = np.clip(fine * 1.5 - .62, 0, 1) * np.clip(coarse * 1.5 - .1, 0, 1) * middle ** .7
    return np.clip(base, 0, 255), np.clip(glow * 420, 0, 255)


def main():
    source_v, source_uv, tri, image = load()
    v = align(source_v)
    tri = outward(v, tri)
    samples = surface_samples(v, source_uv, tri, image)

    # The scan has separate corners at texture seams. Join them, or the reduced mesh would tear there.
    welded, back = np.unique(v.round(6), axis=0, return_inverse=True)
    joined = back.reshape(-1)[tri]
    joined = joined[(joined[:, 0] != joined[:, 1]) & (joined[:, 1] != joined[:, 2]) & (joined[:, 0] != joined[:, 2])]
    small_v, small_tri = fast_simplification.simplify(welded.astype(np.float32), joined.astype(np.int32),
                                                      target_count=TRIANGLES, agg=4)
    small_v = small_v.astype(float)
    small_tri = outward(small_v, small_tri.astype(np.int64))
    small_n = smooth_normals(small_v, small_tri)
    print("triangles", len(tri), "->", len(small_tri))

    atlas = xatlas.Atlas()
    atlas.add_mesh(small_v.astype(np.float32), small_tri.astype(np.uint32), small_n.astype(np.float32))
    options = xatlas.PackOptions()
    options.padding, options.resolution, options.bruteForce = 3, SIZE - PATCH - 8, True
    atlas.generate(pack_options=options)
    source, new_tri, new_uv = atlas[0]
    new_tri = new_tri.astype(np.int64)
    pv, pn = small_v[source], small_n[source]
    pixels = np.column_stack([new_uv[:, 0] * (SIZE - 4) + 2, new_uv[:, 1] * (SIZE - PATCH - 8) + PATCH + 6])
    print("texture pieces", atlas.chart_count, "atlases", atlas.atlas_count, atlas.width, atlas.height)
    base = bake(pv, pn, pixels, new_tri, samples)
    emissive = np.zeros((SIZE, SIZE))

    center, up, radius = find_opening(v, smooth_normals(v, tri))
    tv, tn, tuv, ttri = tobacco(center, up, radius)
    base[:PATCH, :PATCH], emissive[:PATCH, :PATCH] = tobacco_textures()

    all_v, all_n = np.vstack([pv, tv]), np.vstack([pn, tn])
    all_uv = np.vstack([pixels, tuv * (PATCH - 4) + 2]) / SIZE
    all_uv[:, 1] = 1 - all_uv[:, 1]
    all_tri = np.vstack([new_tri, ttri + len(pv)])
    assert len(all_v) < 65536
    with open(OUT / "pipe.bin", "wb") as f:
        f.write(struct.pack("<ii", len(all_v), all_tri.size))
        for a in (all_v, all_n, all_uv):
            f.write(a.astype("<f4").tobytes())
        f.write(all_tri.astype("<u2").tobytes())
    Image.fromarray(base.astype(np.uint8), "RGB").save(OUT / "pipe_base.png", optimize=True)
    glow = Image.fromarray(emissive.astype(np.uint8), "L").convert("RGB")
    glow.save(OUT / "pipe_emissive.png", optimize=True)
    print("vertices", len(all_v), "bounds", all_v.min(0).round(3), all_v.max(0).round(3))
    print("Ember in CigaretteDefinition.cs:", (center + up * .02).round(3), "radius", round(radius, 3))
    for p in sorted(OUT.glob("pipe*")):
        print(p.name, p.stat().st_size)


if __name__ == "__main__":
    main()
