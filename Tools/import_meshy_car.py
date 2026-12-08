"""Converts the Meshy 'FormulaCarBody' concept-F1 GLB into the OBJ assets used by
Formula Racer.

Input : Tools/car_model/FormulaCarBody.glb   (glTF binary, KHR_mesh_quantization)
Output: Assets/Resources/Models/FormulaCarBody.obj + .mtl
        Assets/Resources/Models/FormulaWheel<FR|FL|RR|RL>.obj + .mtl

The GLB stores positions as raw uint16 triples; the node transform scales them to
~0.95 m.  This tool bakes a real-world scale (4.90 m long), turns the model to
Unity's +Z forward, puts the tyre contact patches on y = 0 and splits the four
wheels out into their own meshes so the runtime can spin and steer them.

Standard library only.  Run: python Tools/import_meshy_car.py
"""

import json
import math
import os
import struct

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GLB = os.path.join(ROOT, 'Tools', 'car_model', 'FormulaCarBody.glb')
OUT_DIR = os.path.join(ROOT, 'Assets', 'Resources', 'Models')

TARGET_LENGTH = 4.90      # metres, nose tip to rear wing trailing edge
GROUND_OFFSET = 0.06      # matches the procedural car's tyre clearance
CREASE_DEGREES = 42.0     # normals split above this angle -> crisp aero edges


# --------------------------------------------------------------------------- glb
def read_glb(path):
    data = open(path, 'rb').read()
    magic, _ver, length = struct.unpack_from('<III', data, 0)
    if magic != 0x46546C67:
        raise SystemExit('not a GLB file: ' + path)
    off, gltf, blob = 12, None, None
    while off < length:
        clen, ctype = struct.unpack_from('<II', data, off)
        chunk = data[off + 8: off + 8 + clen]
        if ctype == 0x4E4F534A:
            gltf = json.loads(chunk.decode('utf-8'))
        elif ctype == 0x004E4942:
            blob = chunk
        off += 8 + clen

    prim = gltf['meshes'][0]['primitives'][0]
    pacc = gltf['accessors'][prim['attributes']['POSITION']]
    pbv = gltf['bufferViews'][pacc['bufferView']]
    stride = pbv.get('byteStride') or 6
    base = pbv.get('byteOffset', 0) + pacc.get('byteOffset', 0)
    verts = [struct.unpack_from('<HHH', blob, base + i * stride) for i in range(pacc['count'])]

    iacc = gltf['accessors'][prim['indices']]
    ibv = gltf['bufferViews'][iacc['bufferView']]
    ibase = ibv.get('byteOffset', 0) + iacc.get('byteOffset', 0)
    fmt = {5121: 'B', 5123: 'H', 5125: 'I'}[iacc['componentType']]
    idx = list(struct.unpack_from('<' + fmt * iacc['count'], blob, ibase))
    tris = [tuple(idx[i:i + 3]) for i in range(0, len(idx), 3)]
    return verts, tris


def components(nverts, tris):
    parent = list(range(nverts))

    def find(a):
        while parent[a] != a:
            parent[a] = parent[parent[a]]
            a = parent[a]
        return a

    for a, b, c in tris:
        ra, rb, rc = find(a), find(b), find(c)
        parent[rb] = ra
        parent[find(rc)] = ra
    groups = {}
    for i in range(nverts):
        groups.setdefault(find(i), []).append(i)
    return list(groups.values())


def bbox(verts, ids):
    xs = [verts[i][0] for i in ids]
    ys = [verts[i][1] for i in ids]
    zs = [verts[i][2] for i in ids]
    return (min(xs), min(ys), min(zs), max(xs), max(ys), max(zs))


def span(b):
    return (b[3] - b[0], b[4] - b[1], b[5] - b[2])


# ------------------------------------------------------------------ mesh writing
class Part:
    """Triangles + per-corner smoothing data for one material."""

    def __init__(self, name):
        self.name = name
        self.tris = []          # list of ((x,y,z),(x,y,z),(x,y,z))


def orient_faces(tris, verts):
    """Make every shell consistently wound and pointing outwards.

    AI meshes come back with a mix of flipped triangles, which renders as holes /
    black patches with backface culling on.  Walk each shell across shared edges,
    then use the signed volume to decide which way is 'outside'.
    """
    ntris = len(tris)
    edges = {}
    for ti, (a, b, c) in enumerate(tris):
        for p, q in ((a, b), (b, c), (c, a)):
            key = (p, q) if p < q else (q, p)
            edges.setdefault(key, []).append((ti, p < q))

    flipped = [False] * ntris
    visited = [False] * ntris
    result = list(tris)
    for seed in range(ntris):
        if visited[seed]:
            continue
        visited[seed] = True
        stack = [seed]
        shell = []
        while stack:
            t = stack.pop()
            shell.append(t)
            a, b, c = tris[t]
            for p, q in ((a, b), (b, c), (c, a)):
                key = (p, q) if p < q else (q, p)
                for u, fwd in edges[key]:
                    if u == t or visited[u]:
                        continue
                    # neighbours are consistent when they cross the edge in opposite directions
                    same_dir = (fwd == (p < q))
                    mine = same_dir ^ flipped[t]
                    flipped[u] = mine
                    visited[u] = True
                    stack.append(u)
        vol = 0.0
        cx = cy = cz = 0.0
        for t in shell:
            a, b, c = tris[t]
            for vi in (a, b, c):
                cx += verts[vi][0]
                cy += verts[vi][1]
                cz += verts[vi][2]
        n = 3.0 * len(shell)
        cx, cy, cz = cx / n, cy / n, cz / n
        for t in shell:
            a, b, c = tris[t]
            pa, pb, pc = verts[a], verts[b], verts[c]
            u = (pb[0] - pa[0], pb[1] - pa[1], pb[2] - pa[2])
            v = (pc[0] - pa[0], pc[1] - pa[1], pc[2] - pa[2])
            nx = u[1] * v[2] - u[2] * v[1]
            ny = u[2] * v[0] - u[0] * v[2]
            nz = u[0] * v[1] - u[1] * v[0]
            mx = (pa[0] + pb[0] + pc[0]) / 3.0 - cx
            my = (pa[1] + pb[1] + pc[1]) / 3.0 - cy
            mz = (pa[2] + pb[2] + pc[2]) / 3.0 - cz
            vol += nx * mx + ny * my + nz * mz
        invert = vol < 0
        for t in shell:
            a, b, c = tris[t]
            if flipped[t] ^ invert:
                result[t] = (a, c, b)
    return result


def smooth_normals(tris):
    """Area weighted vertex normals with a crease angle so hard aero edges stay hard."""
    cos_lim = math.cos(math.radians(CREASE_DEGREES))
    face_n = []
    for a, b, c in tris:
        u = (b[0] - a[0], b[1] - a[1], b[2] - a[2])
        v = (c[0] - a[0], c[1] - a[1], c[2] - a[2])
        n = (u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0])
        ln = math.sqrt(n[0] ** 2 + n[1] ** 2 + n[2] ** 2) or 1.0
        face_n.append((n[0] / ln, n[1] / ln, n[2] / ln))

    by_pos = {}
    for f, tri in enumerate(tris):
        for vi, p in enumerate(tri):
            by_pos.setdefault((round(p[0], 5), round(p[1], 5), round(p[2], 5)), []).append(f)

    corner_n = []
    for f, tri in enumerate(tris):
        fn = face_n[f]
        for p in tri:
            key = (round(p[0], 5), round(p[1], 5), round(p[2], 5))
            acc = [0.0, 0.0, 0.0]
            for g in by_pos[key]:
                gn = face_n[g]
                if fn[0] * gn[0] + fn[1] * gn[1] + fn[2] * gn[2] >= cos_lim:
                    acc[0] += gn[0]
                    acc[1] += gn[1]
                    acc[2] += gn[2]
            ln = math.sqrt(acc[0] ** 2 + acc[1] ** 2 + acc[2] ** 2)
            if ln < 1e-9:
                corner_n.append(fn)
            else:
                corner_n.append((acc[0] / ln, acc[1] / ln, acc[2] / ln))
    return corner_n


def write_obj(path, name, parts, origin=(0.0, 0.0, 0.0)):
    ox, oy, oz = origin
    all_tris = []
    for part in parts:
        all_tris.extend(part.tris)
    normals = smooth_normals(all_tris)

    vindex = {}
    vlines = []

    def vid(p):
        key = (round(p[0] - ox, 5), round(p[1] - oy, 5), round(p[2] - oz, 5))
        got = vindex.get(key)
        if got is None:
            vlines.append(key)
            got = vindex[key] = len(vlines)
        return got

    blocks = []      # (material, [(v, vn, vn, vn) ...])
    corner = 0
    for part in parts:
        faced = []
        for tri in part.tris:
            ids = tuple(vid(p) for p in tri)
            faced.append((ids, corner + 1, corner + 2, corner + 3))
            corner += 3
        blocks.append((part.name, faced))

    with open(path, 'w') as f:
        f.write('# %s - concept F1 car, generated by Tools/import_meshy_car.py\n' % name)
        f.write('mtllib %s.mtl\n' % name)
        f.write('o %s\n' % name)
        for x, y, z in vlines:
            f.write('v %.5f %.5f %.5f\n' % (x, y, z))
        for nx, ny, nz in normals:
            f.write('vn %.4f %.4f %.4f\n' % (nx, ny, nz))
        for mat, faced in blocks:
            f.write('usemtl %s\n' % mat)
            f.write('s 1\n')
            for (a, b, c), na, nb, nc in faced:
                f.write('f %d//%d %d//%d %d//%d\n' % (a, na, b, nb, c, nc))

    mats = []
    for part in parts:
        if part.name not in mats:
            mats.append(part.name)
    with open(os.path.join(os.path.dirname(path), name + '.mtl'), 'w') as f:
        for m in mats:
            f.write('newmtl %s\nKd 0.8 0.8 0.8\nKs 0.3 0.3 0.3\nNs 60\n\n' % m)
    return len(all_tris)


def main():
    verts, tris = read_glb(GLB)
    tris = orient_faces(tris, verts)
    comps = components(len(verts), tris)

    bounds = bbox(verts, range(len(verts)))
    x0, y0, z0, x1, y1, z1 = bounds
    scale = TARGET_LENGTH / (x1 - x0)
    cx = (x0 + x1) * 0.5
    cz = (z0 + z1) * 0.5

    # Which triangles belong to which component?
    comp_of = [None] * len(verts)
    for ci, ids in enumerate(comps):
        for i in ids:
            comp_of[i] = ci

    comp_boxes = [bbox(verts, ids) for ids in comps]
    comp_tris = [[] for _ in comps]
    for t in tris:
        comp_tris[comp_of[t[0]]].append(t)

    # ------------------------------------------------------------ wheel detection
    wheels = {}
    for ci, b in enumerate(comp_boxes):
        sx, sy, sz = span(b)
        if sy < 1200 or sy < sz * 1.2 or sx > 3000:
            continue
        zc = (b[2] + b[5]) * 0.5
        xc = (b[0] + b[3]) * 0.5
        if abs(zc - cz) < 0.28 * (z1 - z0):
            continue
        key = ('F' if xc < (x0 + x1) * 0.5 else 'R', 'R' if zc > cz else 'L')
        area = sy * sx
        if key not in wheels or area > wheels[key][1]:
            wheels[key] = (ci, area)
    kinds = {k: v[0] for k, v in wheels.items()}
    print('wheels found:', {k: (v[1], [round(x, 1) for x in comp_boxes[v[0]]]) for k, v in wheels.items()})

    def is_wheel(cb, wb):
        return (cb[0] >= wb[0] - 200 and cb[3] <= wb[3] + 200 and
                cb[2] >= wb[2] - 150 and cb[5] <= wb[5] + 150 and
                cb[1] >= wb[1] - 60 and cb[4] <= wb[4] + 60)

    assigned = {}            # component index -> wheel kind
    for key, ci in kinds.items():
        wb = comp_boxes[ci]
        for other, cb in enumerate(comp_boxes):
            if other in assigned or other in kinds.values():
                continue
            if is_wheel(cb, wb):
                assigned[other] = key
        assigned[ci] = key

    # The largest-shell component is split into livery zones below so each team can
    # paint the nose, sidepods and engine cover independently.
    main_shell_ci = max(
        (ci for ci in range(len(comps)) if ci not in assigned and comp_tris[ci]),
        key=lambda ci: ((comp_boxes[ci][3] - comp_boxes[ci][0]) *
                        (comp_boxes[ci][4] - comp_boxes[ci][1]) *
                        (comp_boxes[ci][5] - comp_boxes[ci][2])))

    def zone_material(x, y, z):
        if z > 1.40:
            return 'Nose'
        if z < -0.60 and abs(x) < 0.38 and y > 0.50:
            return 'EngineCover'
        if abs(x) > 0.32 and -1.20 < z < 1.00 and y < 0.66:
            return 'Sidepod'
        return 'BodyPaint'

    # --------------------------------------------------------------- coordinates
    def xf(p):
        # raw model: +x = rear, +y = up, +z = left.  Unity: +z forward, +y up, +x right.
        return ((p[2] - cz) * scale,
                (p[1] - y0) * scale + GROUND_OFFSET,
                -(p[0] - cx) * scale)

    ymax = max(v[1] for v in verts)
    print('scaled: length %.2f  width %.2f  height %.2f' % (
        (x1 - x0) * scale, (z1 - z0) * scale, (ymax - y0) * scale))

    ground = 0.0
    body_parts = {}
    wheel_parts = {k: {} for k in kinds}
    for ci, ctris in enumerate(comp_tris):
        if not ctris:
            continue
        if ci in assigned:
            kind = assigned[ci]
            wb = comp_boxes[kinds[kind]]
            sy = span(comp_boxes[ci])[1]
            tire = sy > span(wb)[1] * 0.9
            mat = 'Tire' if tire else 'Rim'
            target = wheel_parts[kind]
        elif ci == main_shell_ci:
            for a, b, c in ctris:
                ga = xf(verts[a])
                gb = xf(verts[b])
                gc = xf(verts[c])
                px = (ga[0] + gb[0] + gc[0]) / 3.0
                py = (ga[1] + gb[1] + gc[1]) / 3.0
                pz = (ga[2] + gb[2] + gc[2]) / 3.0
                mat = zone_material(px, py, pz)
                body_parts.setdefault(mat, Part(mat)).tris.append((ga, gb, gc))
            continue
        else:
            cb = comp_boxes[ci]
            sx0 = (cb[2] - cz) * scale
            sx1 = (cb[5] - cz) * scale
            sy0 = (cb[1] - y0) * scale + GROUND_OFFSET
            sy1 = (cb[4] - y0) * scale + GROUND_OFFSET
            sz0 = -(cb[3] - cx) * scale
            sz1 = -(cb[0] - cx) * scale
            dx, dy, dz = sx1 - sx0, sy1 - sy0, sz1 - sz0
            mat = 'BodyPaint'
            if sy1 < 0.30 or (dy < 0.16 and (dx > 0.34 or dz > 0.44)):
                mat = 'Carbon'          # floor, diffuser, wing planes
            elif sy0 > 0.94:
                mat = 'Accent'          # halo, mirrors, camera pods
            elif (sz0 < -2.05 or sz1 > 2.05) and dx < 0.70 and dy < 0.75:
                mat = 'Carbon'          # wing endplates, crash structure
            target = body_parts
        part = target.setdefault(mat, Part(mat))
        for a, b, c in ctris:
            part.tris.append((xf(verts[a]), xf(verts[b]), xf(verts[c])))

    os.makedirs(OUT_DIR, exist_ok=True)
    nb = write_obj(os.path.join(OUT_DIR, 'FormulaCarBody.obj'), 'FormulaCarBody',
                   list(body_parts.values()))
    print('body: %d triangles' % nb)

    pivots = {}
    for kind, parts in wheel_parts.items():
        # recentre the wheel on its own hub so it can spin around the axle (x).
        pts = [p for part in parts.values() for tri in part.tris for p in tri]
        if not pts:
            continue
        hx = (min(p[0] for p in pts) + max(p[0] for p in pts)) * 0.5
        hy = (min(p[1] for p in pts) + max(p[1] for p in pts)) * 0.5
        hz = (min(p[2] for p in pts) + max(p[2] for p in pts)) * 0.5
        name = 'FormulaWheel' + kind[0] + kind[1]
        n = write_obj(os.path.join(OUT_DIR, name + '.obj'), name,
                      list(parts.values()), origin=(hx, hy, hz))
        radius = (max(p[1] for p in pts) - min(p[1] for p in pts)) * 0.5
        pivots[kind] = (hx, hy, hz, radius)
        print('%s: %d triangles  centre (%.3f, %.3f, %.3f)  radius %.3f  width %.3f' % (
            name, n, hx, hy, hz, radius, max(p[0] for p in pts) - min(p[0] for p in pts)))

    print('\nCarFactory pivot values:')
    for kind, (hx, hy, hz, radius) in sorted(pivots.items()):
        print('    %s  x=%+.3ff y=%.3ff z=%+.3ff   (tyre radius %.3f)' % (kind, hx, hy, hz, radius))


if __name__ == '__main__':
    main()
