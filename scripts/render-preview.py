"""Renders assets/previews/variants.png-style sheets: each cig from the side, and in a viking's mouth.

Run from the project root after convert-model.py. Needs: pip install numpy pillow UnityPy
Usage: python scripts/render-preview.py [output.png]
The head is read from the installed game each time. It is never saved, because it isn't ours to share.
"""
import pathlib
import struct
import sys

import numpy as np
from PIL import Image, ImageDraw, ImageFont
import UnityPy

ASSETS = pathlib.Path("src/CigarettesWithBuffs/Assets")
BUNDLES = pathlib.Path("C:/Program Files (x86)/Steam/steamapps/common/Valheim/valheim_Data/StreamingAssets/SoftRef")
PLAYER = "Assets/Characters/Player/Player.prefab"

# Name, model, worn length and thickness. The last two match CigaretteDefinition.cs.
CIGS = [
    ("Blueberry Blunt", "cig_blueberry", .125, 1.5),
    ("Salty Seadog", "cig_seadog", .115, 1.5),
    ("Ashen Cheroot", "cig_ashen", .13, 1.5),
    ("Northern Lights", "cig_northern", .115, 1.5),
]
# The defaults in ModConfig.cs.
MOUTH, ANGLE = np.array([.016, .046, .147]), (6, 14)
BACK, SKIN = (51, 45, 41), (226, 176, 144)
WIDTH, ROW, SCALE = 1500, 258, 2


def load_cig(name):
    b = (ASSETS / (name + ".bin")).read_bytes()
    count, size = struct.unpack("<ii", b[:8])
    f = np.frombuffer(b, "<f4", count * 8, 8).astype(float)
    images = [np.asarray(Image.open(ASSETS / (name + s)).convert("RGB")).astype(float) for s in ("_base.png", "_emissive.png")]
    return (f[:count * 3].reshape(-1, 3), f[count * 3:count * 6].reshape(-1, 3), f[count * 6:].reshape(-1, 2),
            np.frombuffer(b, "<u2", size, 8 + count * 32).reshape(-1, 3).astype(int), *images)


def load_head():
    """The player's head in "face" space: X right, Y up, Z forward, with the head bone at the origin."""
    bundle, last = None, None
    for line in (BUNDLES / "manifest_extended").read_text(encoding="utf-8-sig").splitlines():
        if line.strip().startswith("bundle:"):
            last = line.split(":", 1)[1].strip()
        if line.strip() == "path in bundle: " + PLAYER:
            bundle = last
            break
    env = UnityPy.load(str(BUNDLES / "Bundles" / bundle))
    root = next(o for path, o in env.container.items() if path.lower() == PLAYER.lower()).read()

    def find(transform):
        for entry in transform.m_GameObject.read().m_Component:
            if entry.component.type.name == "SkinnedMeshRenderer":
                return entry.component.read()
        for child in transform.m_Children:
            found = find(child.read())
            if found:
                return found
    body = find(root.m_Component[0].component.read())
    bones = [b.read().m_GameObject.read().m_Name for b in body.m_Bones]
    mesh = body.m_Mesh.read()
    m = mesh.m_BindPose[bones.index("Head")]
    m = np.array([[getattr(m, "e%d%d" % (r, c)) for c in range(4)] for r in range(4)])
    from UnityPy.helpers.MeshHelper import MeshHandler
    helper = MeshHandler(mesh)
    helper.process()
    v = np.column_stack([np.array(helper.m_Vertices)[:, :3], np.ones(len(helper.m_Vertices))]) @ m[:3].T * 100   # The armature is scaled by 100.
    # FaceToHeadBone in CigaretteModel.cs. The columns are the face's right, up and forward in bone space.
    forward, up = np.array([-.927, .375, 0]), np.array([.375, .927, 0])
    v = v @ np.column_stack([np.cross(up, forward), up, forward])
    tri = np.concatenate([np.array(s).reshape(-1, 3) for s in helper.get_triangles()])
    near = (np.abs(v[:, 0]) < .19) & (v[:, 1] > -.17) & (v[:, 1] < .4) & (np.abs(v[:, 2]) < .3)
    return v, tri[near[tri].all(1)]


def rotate(pitch, yaw):
    """Unity's Quaternion.Euler(pitch, yaw, 0) as a matrix."""
    a, b = np.radians(pitch), np.radians(yaw)
    x = np.array([[1, 0, 0], [0, np.cos(a), -np.sin(a)], [0, np.sin(a), np.cos(a)]])
    y = np.array([[np.cos(b), 0, np.sin(b)], [0, 1, 0], [-np.sin(b), 0, np.cos(b)]])
    return y @ x


LIGHT = np.array([.35, .62, -.7]) / np.linalg.norm([.35, .62, -.7])


def draw(img, depth, v, tri, center, scale, shade):
    """Draws triangles seen along +Z, with X right and Y up. shade gets the triangle and the weights of its corners."""
    x, y, z = center[0] + v[:, 0] * scale, center[1] - v[:, 1] * scale, v[:, 2]
    height, width = depth.shape
    for f in tri:
        fx, fy = x[f], y[f]
        d = (fx[1] - fx[0]) * (fy[2] - fy[0]) - (fx[2] - fx[0]) * (fy[1] - fy[0])
        if d <= 1e-9:
            continue  # The same back-face culling as Unity.
        gx, gy = np.meshgrid(np.arange(max(0, int(fx.min())), min(width, int(fx.max()) + 2)),
                             np.arange(max(0, int(fy.min())), min(height, int(fy.max()) + 2)))
        p = ((gx - fx[0]) * (fy[2] - fy[0]) - (fx[2] - fx[0]) * (gy - fy[0])) / d
        q = ((fx[1] - fx[0]) * (gy - fy[0]) - (gx - fx[0]) * (fy[1] - fy[0])) / d
        far = z[f[0]] + p * (z[f[1]] - z[f[0]]) + q * (z[f[2]] - z[f[0]])
        k = (p >= 0) & (q >= 0) & (p + q <= 1)
        k &= far < depth[gy, gx]
        if k.any():
            depth[gy[k], gx[k]] = far[k]
            img[gy[k], gx[k]] = shade(f, np.stack([1 - p[k] - q[k], p[k], q[k]], 1))


def cig_shader(n, t, base, glow):
    size = len(base)

    def shade(f, w):
        uv, normal = w @ t[f], w @ n[f]
        normal /= np.linalg.norm(normal, axis=1)[:, None] + 1e-9
        u = np.clip((uv[:, 0] * size).astype(int), 0, size - 1)
        r = np.clip(((1 - uv[:, 1]) * size).astype(int), 0, size - 1)
        return np.clip(base[r, u] * (.36 + .72 * np.clip(normal @ LIGHT, 0, 1))[:, None] + glow[r, u] * 1.5, 0, 255)
    return shade


def main():
    out = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else "assets/previews/variants2.png")
    head, head_tri = load_head()
    img = np.empty((ROW * len(CIGS) * SCALE, WIDTH * SCALE, 3))
    img[:] = BACK
    side = np.array([[0, 0, 1.], [0, 1, 0], [-1, 0, 0]])   # Seen from the side, with the tip to the right.
    view = side @ rotate(0, 44)                             # Turned a little towards the camera.

    for row, (_, name, length, thickness) in enumerate(CIGS):
        v, n, t, tri, base, glow = load_cig(name)
        strip = img[row * ROW * SCALE:(row + 1) * ROW * SCALE - 4 * SCALE]
        depth = np.full(strip.shape[:2], 1e9)
        size = np.array([length * thickness, length * thickness, length])
        normal = n / size
        normal /= np.linalg.norm(normal, axis=1)[:, None] + 1e-9

        zoom = 3840 * SCALE
        draw(strip, depth, (v * size - [0, 0, length / 2]) @ side.T, tri, (470 * SCALE, 146 * SCALE), zoom,
             cig_shader(normal @ side.T, t, base, glow))

        mouth = rotate(*ANGLE)
        center, zoom = (1130 * SCALE, 186 * SCALE), 900 * SCALE
        face = head @ view.T

        def skin(f, w):
            flat = np.cross(face[f[1]] - face[f[0]], face[f[2]] - face[f[0]])
            lit = abs(flat @ LIGHT) / (np.linalg.norm(flat) + 1e-9)
            return np.array(SKIN) * (.42 + .6 * lit)
        draw(strip, depth, face, head_tri, center, zoom, skin)
        draw(strip, depth, ((v * size) @ mouth.T + MOUTH) @ view.T, tri, center, zoom,
             cig_shader(normal @ mouth.T @ view.T, t, base, glow))

    sheet = Image.fromarray(np.clip(img, 0, 255).astype(np.uint8)).resize((WIDTH, ROW * len(CIGS)), Image.LANCZOS)
    pen, font = ImageDraw.Draw(sheet), ImageFont.truetype("arial.ttf", 22)
    for row, cig in enumerate(CIGS):
        pen.text((24, 10 + row * ROW), cig[0], fill=(240, 230, 215), font=font)
    sheet.save(out, optimize=True)
    print(out, sheet.size)


if __name__ == "__main__":
    main()
