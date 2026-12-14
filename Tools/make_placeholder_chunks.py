"""Writes simple placeholder GLB chunks for the temple1 sample site.

The original chunk models are gone, so these stand in until real models exist.
Usage: python3 Tools/make_placeholder_chunks.py <output folder>
"""
import json
import math
import struct
import sys
from pathlib import Path


def box(sx, sy, sz):
    hx, hy, hz = sx / 2, sy / 2, sz / 2
    faces = [
        ((1, 0, 0), [(hx, -hy, -hz), (hx, hy, -hz), (hx, hy, hz), (hx, -hy, hz)]),
        ((-1, 0, 0), [(-hx, -hy, hz), (-hx, hy, hz), (-hx, hy, -hz), (-hx, -hy, -hz)]),
        ((0, 1, 0), [(-hx, hy, -hz), (-hx, hy, hz), (hx, hy, hz), (hx, hy, -hz)]),
        ((0, -1, 0), [(-hx, -hy, hz), (-hx, -hy, -hz), (hx, -hy, -hz), (hx, -hy, hz)]),
        ((0, 0, 1), [(hx, -hy, hz), (hx, hy, hz), (-hx, hy, hz), (-hx, -hy, hz)]),
        ((0, 0, -1), [(-hx, -hy, -hz), (-hx, hy, -hz), (hx, hy, -hz), (hx, -hy, -hz)]),
    ]
    pos, nrm, idx = [], [], []
    for n, quad in faces:
        b = len(pos)
        pos += quad
        nrm += [n] * 4
        idx += [b, b + 2, b + 1, b, b + 3, b + 2]
    return pos, nrm, idx


def cylinder(r, h, seg=16):
    pos, nrm, idx = [], [], []
    hy = h / 2
    for i in range(seg):
        a0 = 2 * math.pi * i / seg
        a1 = 2 * math.pi * (i + 1) / seg
        p = [(r * math.cos(a), r * math.sin(a)) for a in (a0, a1)]
        n = [(math.cos(a), 0, math.sin(a)) for a in (a0, a1)]
        b = len(pos)
        pos += [(p[0][0], -hy, p[0][1]), (p[1][0], -hy, p[1][1]), (p[1][0], hy, p[1][1]), (p[0][0], hy, p[0][1])]
        nrm += [n[0], n[1], n[1], n[0]]
        idx += [b, b + 2, b + 1, b, b + 3, b + 2]
        for y, ny in ((hy, 1), (-hy, -1)):
            b = len(pos)
            pos += [(0, y, 0), (p[0][0], y, p[0][1]), (p[1][0], y, p[1][1])]
            nrm += [(0, ny, 0)] * 3
            idx += [b, b + 2, b + 1] if ny > 0 else [b, b + 1, b + 2]
    return pos, nrm, idx


def pyramid(s, h):
    hs = s / 2
    apex = (0, h, 0)
    corners = [(-hs, 0, -hs), (-hs, 0, hs), (hs, 0, hs), (hs, 0, -hs)]
    pos, nrm, idx = [], [], []
    for i in range(4):
        a, c = corners[i], corners[(i + 1) % 4]
        u = [c[k] - a[k] for k in range(3)]
        v = [apex[k] - a[k] for k in range(3)]
        n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
        ln = math.sqrt(sum(x * x for x in n))
        n = tuple(-x / ln for x in n)
        b = len(pos)
        pos += [a, c, apex]
        nrm += [n] * 3
        idx += [b, b + 2, b + 1]
    return pos, nrm, idx


def merge(*parts):
    pos, nrm, idx = [], [], []
    for (p, n, i), off in parts:
        b = len(pos)
        pos += [(x + off[0], y + off[1], z + off[2]) for x, y, z in p]
        nrm += n
        idx += [b + k for k in i]
    return pos, nrm, idx


def write_glb(path, name, mesh, translation, color):
    pos, nrm, idx = mesh
    pbin = b"".join(struct.pack("<3f", *p) for p in pos)
    nbin = b"".join(struct.pack("<3f", *n) for n in nrm)
    ibin = b"".join(struct.pack("<I", i) for i in idx)
    binbuf = pbin + nbin + ibin
    binbuf += b"\0" * ((4 - len(binbuf) % 4) % 4)
    mins = [min(p[k] for p in pos) for k in range(3)]
    maxs = [max(p[k] for p in pos) for k in range(3)]
    gltf = {
        "asset": {"version": "2.0", "generator": "DharohAR placeholder chunks"},
        "scene": 0,
        "scenes": [{"nodes": [0]}],
        "nodes": [{"name": name, "mesh": 0, "translation": list(translation)}],
        "meshes": [{"name": name, "primitives": [{"attributes": {"POSITION": 0, "NORMAL": 1}, "indices": 2, "material": 0}]}],
        "materials": [{"name": name + "_mat", "pbrMetallicRoughness": {"baseColorFactor": list(color) + [1.0], "metallicFactor": 0.0, "roughnessFactor": 0.85}}],
        "buffers": [{"byteLength": len(binbuf)}],
        "bufferViews": [
            {"buffer": 0, "byteOffset": 0, "byteLength": len(pbin), "target": 34962},
            {"buffer": 0, "byteOffset": len(pbin), "byteLength": len(nbin), "target": 34962},
            {"buffer": 0, "byteOffset": len(pbin) + len(nbin), "byteLength": len(ibin), "target": 34963},
        ],
        "accessors": [
            {"bufferView": 0, "componentType": 5126, "count": len(pos), "type": "VEC3", "min": mins, "max": maxs},
            {"bufferView": 1, "componentType": 5126, "count": len(nrm), "type": "VEC3"},
            {"bufferView": 2, "componentType": 5125, "count": len(idx), "type": "SCALAR"},
        ],
    }
    js = json.dumps(gltf, separators=(",", ":")).encode()
    js += b" " * ((4 - len(js) % 4) % 4)
    total = 12 + 8 + len(js) + 8 + len(binbuf)
    with open(path, "wb") as f:
        f.write(struct.pack("<III", 0x46546C67, 2, total))
        f.write(struct.pack("<II", len(js), 0x4E4F534A) + js)
        f.write(struct.pack("<II", len(binbuf), 0x004E4942) + binbuf)


SANDSTONE = (0.80, 0.62, 0.45)
DARK = (0.62, 0.42, 0.30)
ROOF = (0.70, 0.30, 0.22)

CHUNKS = [
    ("Structure_Base", box(7, 0.6, 7), (0, 0.3, 0), DARK),
    ("Structure_main", box(3.5, 3, 3.5), (0, 2.1, 0), SANDSTONE),
    ("Structure_Pillar1", cylinder(0.3, 3), (2.5, 2.1, 2.5), SANDSTONE),
    ("Structure_Pillar2", cylinder(0.3, 3), (-2.5, 2.1, 2.5), SANDSTONE),
    ("Structure_Pillar3", cylinder(0.3, 3), (2.5, 2.1, -2.5), SANDSTONE),
    ("Structure_Pillar4", cylinder(0.3, 3), (-2.5, 2.1, -2.5), SANDSTONE),
    ("Structure_Roof", merge((box(6.4, 0.4, 6.4), (0, 0, 0)), (pyramid(4.5, 2.4), (0, 0.2, 0))), (0, 3.8, 0), ROOF),
]

if __name__ == "__main__":
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    for name, mesh, t, color in CHUNKS:
        write_glb(out / f"{name}.glb", name, mesh, t, color)
        print(out / f"{name}.glb")
