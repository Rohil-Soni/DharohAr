"""Splits the Ram Janmabhoomi Mandir OBJ into GLB chunks for the temple1 sample site.

Usage: python3 Tools/convert_obj_chunks.py "<path to .obj>" Assets/StreamingAssets/Sites/temple1/chunks
The OBJ itself (from Assets/Models/ayodhya-ram-mandir.zip) is not committed.

- Turned 180° about Y so the entrance faces +Z (the app's "front"), centred on X/Z, resting on y = 0.
- Each OBJ object goes to one chunk: base (plinth and ground), main (large structure), spire (high parts),
  or one of four detail quadrants (small pieces, streamed by distance).
- The OBJ has no materials, so each chunk gets a flat sandstone colour.
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).parent))
from make_placeholder_chunks import write_glb  # noqa: E402

BASE_COLOR = (0.70, 0.52, 0.44)
MAIN_COLOR = (0.88, 0.66, 0.56)
SPIRE_COLOR = (0.93, 0.74, 0.62)
DETAIL_COLOR = (0.90, 0.70, 0.60)

SPIRE_MIN_CENTRE_Y = 1.9  # model units, after the y shift
BASE_MAX_TOP_Y = 0.35
DETAIL_MAX_EXTENT = 0.5  # small pieces (carvings, pillars, statues) hold most of the triangles


def read_obj(path):
    vs, vns, objs = [], [], []
    cur = None
    with open(path, encoding="utf-8", errors="replace") as f:
        for line in f:
            if line.startswith("v "):
                vs.append(tuple(map(float, line.split()[1:4])))
            elif line.startswith("vn "):
                vns.append(tuple(map(float, line.split()[1:4])))
            elif line.startswith("o "):
                cur = {"name": line[2:].strip(), "faces": []}
                objs.append(cur)
            elif line.startswith("f "):
                if cur is None:
                    cur = {"name": "default", "faces": []}
                    objs.append(cur)
                tri = []
                for t in line.split()[1:]:
                    parts = t.split("/")
                    vi = int(parts[0])
                    ni = int(parts[2]) if len(parts) > 2 and parts[2] else 0
                    tri.append((vi, ni))
                for k in range(1, len(tri) - 1):
                    cur["faces"].append((tri[0], tri[k], tri[k + 1]))
    return vs, vns, objs


def main(obj_path, out_dir):
    vs, vns, objs = read_obj(obj_path)
    xs = [v[0] for v in vs]
    zs = [v[2] for v in vs]
    cx = (min(xs) + max(xs)) / 2
    cz = (min(zs) + max(zs)) / 2
    min_y = min(v[1] for v in vs)

    def tp(v):  # rotate 180° about Y around the centre, rest on y = 0
        return (-(v[0] - cx), v[1] - min_y, -(v[2] - cz))

    def tn(n):
        return (-n[0], n[1], -n[2])

    chunks = {name: [] for name in
              ("base", "main", "spire", "detail_fl", "detail_fr", "detail_bl", "detail_br")}
    for o in objs:
        if not o["faces"]:
            continue
        pts = [tp(vs[vi - 1]) for face in o["faces"] for vi, _ in face]
        lo = [min(p[k] for p in pts) for k in range(3)]
        hi = [max(p[k] for p in pts) for k in range(3)]
        centre = [(lo[k] + hi[k]) / 2 for k in range(3)]
        extent = max(hi[k] - lo[k] for k in range(3))
        if hi[1] <= BASE_MAX_TOP_Y or (hi[0] - lo[0] > 4 and hi[2] - lo[2] > 6):
            key = "base"
        elif centre[1] >= SPIRE_MIN_CENTRE_Y:
            key = "spire"
        elif extent <= DETAIL_MAX_EXTENT:
            key = ("detail_f" if centre[2] >= 0 else "detail_b") + ("r" if centre[0] >= 0 else "l")
        else:
            key = "main"
        chunks[key].append(o)

    colors = {"base": BASE_COLOR, "main": MAIN_COLOR, "spire": SPIRE_COLOR}
    out = Path(out_dir)
    out.mkdir(parents=True, exist_ok=True)
    for key, members in chunks.items():
        index = {}
        pos, nrm, idx = [], [], []
        for o in members:
            for face in o["faces"]:
                for vi, ni in face:
                    k = (vi, ni)
                    if k not in index:
                        index[k] = len(pos)
                        pos.append(tp(vs[vi - 1]))
                        nrm.append(tn(vns[ni - 1]) if ni else (0.0, 1.0, 0.0))
                    idx.append(index[k])
        if not idx:
            print(f"{key}: empty, skipped")
            continue
        name = f"RamMandir_{key}"
        write_glb(out / f"{name}.glb", name, (pos, nrm, idx), (0.0, 0.0, 0.0), colors.get(key, DETAIL_COLOR))
        print(f"{name}.glb: {len(members)} parts, {len(pos)} vertices, {len(idx) // 3} triangles")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
