"""Converts assets/glb/cig1.glb into the small files embedded in the DLL. Needs numpy and Pillow.

cig.bin layout (little endian): int32 vertex count, int32 index count, then float32 positions,
normals and uvs, then uint16 indices. The mesh is 1 unit long: the filter end is at the origin
and the lit tip is at +Z, in Unity's left-handed space.
"""
import io
import json
import pathlib
import struct

import numpy as np
from PIL import Image

import variants

ROOT = pathlib.Path(__file__).resolve().parent.parent
OUT = ROOT / "src" / "CigarettesWithBuffs" / "Assets"


def load():
    blob = (ROOT / "assets" / "glb" / "cig1.glb").read_bytes()
    size = struct.unpack("<I", blob[12:16])[0]
    doc = json.loads(blob[20:20 + size])
    data = blob[28 + size:]
    views, accessors = doc["bufferViews"], doc["accessors"]

    def array(index, dtype, width):
        a = accessors[index]
        start = views[a["bufferView"]].get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(data, dtype, a["count"] * width, start).reshape(-1, width)

    def image(texture):
        v = views[doc["images"][doc["textures"][texture]["source"]]["bufferView"]]
        return Image.open(io.BytesIO(data[v["byteOffset"]:v["byteOffset"] + v["byteLength"]])).convert("RGB")

    prim = doc["meshes"][0]["primitives"][0]
    att = prim["attributes"]
    material = doc["materials"][0]
    return (array(att["POSITION"], "<f4", 3), array(att["NORMAL"], "<f4", 3), array(att["TEXCOORD_0"], "<f4", 2),
            array(prim["indices"], "<u4", 1).reshape(-1, 3),
            image(material["pbrMetallicRoughness"]["baseColorTexture"]["index"]),
            image(material["emissiveTexture"]["index"]))


def convert():
    pos, nor, uv, tri, base, emissive = load()
    # The source lies along +X with the lit end at +X. Swapping X and Z also makes it left-handed.
    v = pos[:, ::-1].copy()
    n = nor[:, ::-1].copy()
    length = v[:, 2].max() - v[:, 2].min()
    body = v[:, 2] < v[:, 2].min() + 1
    v[:, :2] -= (v[body, :2].max(0) + v[body, :2].min(0)) / 2
    v[:, 2] -= v[:, 2].min()
    v /= length
    t = np.column_stack([uv[:, 0], 1 - uv[:, 1]])
    # Unity expects cross(b-a, c-a) to point out of the surface.
    face = np.cross(v[tri[:, 1]] - v[tri[:, 0]], v[tri[:, 2]] - v[tri[:, 0]])
    if (face * n[tri[:, 0]]).sum() < 0:
        tri = tri[:, ::-1]
    return v, n, t, tri, base.resize((256, 256), Image.LANCZOS), emissive.resize((256, 256), Image.LANCZOS)


def puff(size=128, seed=7):
    """Soft, uneven smoke puff: white, with the shape in the alpha channel."""
    rng = np.random.default_rng(seed)
    noise = np.zeros((size, size))
    for cells, weight in ((4, .5), (8, .3), (16, .2)):
        layer = Image.fromarray((rng.random((cells, cells)) * 255).astype(np.uint8)).resize((size, size), Image.BICUBIC)
        noise += np.asarray(layer) / 255 * weight
    y, x = np.mgrid[0:size, 0:size] / (size - 1) * 2 - 1
    fall = np.clip(1 - np.hypot(x, y), 0, 1)
    fall = fall * fall * (3 - 2 * fall)
    rgba = np.full((size, size, 4), 255, np.uint8)
    rgba[..., 3] = np.clip(fall * (.35 + .95 * noise), 0, 1) * 255
    return Image.fromarray(rgba, "RGBA")


def save(name, v, n, t, tri, base, emissive):
    with open(OUT / (name + ".bin"), "wb") as f:
        f.write(struct.pack("<ii", len(v), tri.size))
        for a in (v, n, t):
            f.write(a.astype("<f4").tobytes())
        f.write(tri.astype("<u2").tobytes())
    base.save(OUT / (name + "_base.png"), optimize=True)
    emissive.save(OUT / (name + "_emissive.png"), optimize=True)


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    v, n, t, tri, base, emissive = convert()
    save("cig", v, n, t, tri, base, emissive)
    for name in variants.VARIANTS:
        save("cig_" + name, *variants.build(name, v, n, t, tri, base, emissive))
    puff().save(OUT / "puff.png", optimize=True)
    for p in sorted(OUT.iterdir()):
        print(p.name, p.stat().st_size)


if __name__ == "__main__":
    main()
