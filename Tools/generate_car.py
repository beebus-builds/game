"""Generates detailed F1 car meshes as OBJ assets for Formula Racer.

Standard library only. Run: python Tools/generate_car.py
Outputs Assets/Resources/Models/FormulaCarBody.obj and FormulaWheel.obj.
All coordinates are in metres, Y up, +Z forward (Unity convention).
"""

import math
import os

OUT_DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),
                       'Assets', 'Resources', 'Models')


class Mesh:
    def __init__(self):
        self.v = []
        self.vt = []
        self.faces = {}          # material -> list of (indices, uv indices)

    def vertex(self, x, y, z, u=0.0, v=0.0):
        self.v.append((x, y, z))
        self.vt.append((u, v))
        return len(self.v) - 1

    def face(self, mat, ids, uvs=None):
        self.faces.setdefault(mat, []).append((ids, uvs))

    def write(self, path, name):
        with open(path, 'w') as f:
            f.write('# %s - generated for Formula Racer\n' % name)
            f.write('mtllib %s.mtl\n' % name)
            f.write('o %s\n' % name)
            for x, y, z in self.v:
                f.write('v %.5f %.5f %.5f\n' % (x, y, z))
            for u, v in self.vt:
                f.write('vt %.5f %.5f\n' % (u, v))
            for mat, fs in self.faces.items():
                f.write('usemtl %s\n' % mat)
                f.write('s 1\n')
                for ids, _ in fs:
                    # One UV coordinate set per vertex, so vt index == vertex index.
                    parts = ['%d/%d' % (idx + 1, idx + 1) for idx in ids]
                    f.write('f %s\n' % ' '.join(parts))
        with open(os.path.join(os.path.dirname(path), name + '.mtl'), 'w') as f:
            for mat in self.faces:
                f.write('newmtl %s\nKd 0.8 0.8 0.8\nKs 0.3 0.3 0.3\nNs 60\n\n' % mat)


def superellipse(cx, cy, half_w, half_h, z, power=3.2, segments=24, bottom=0.0):
    pts = []
    for i in range(segments):
        a = 2.0 * math.pi * i / segments
        ca, sa = math.cos(a), math.sin(a)
        x = cx + half_w * math.copysign(abs(ca) ** (2.0 / power), ca)
        y = cy + half_h * math.copysign(abs(sa) ** (2.0 / power), sa)
        y = max(y, bottom)
        pts.append((x, y, z))
    return pts


def loft(mesh, sections, mat, cap=True, u_scale=1.0):
    """sections: list of rings, each ring a list of (x,y,z). Rings must match count."""
    n = len(sections[0])
    rings = []
    for s, ring in enumerate(sections):
        ids = []
        for j, (x, y, z) in enumerate(ring):
            ids.append(mesh.vertex(x, y, z, u_scale * j / n, s / max(1, len(sections) - 1)))
        rings.append(ids)
    for s in range(len(rings) - 1):
        a, b = rings[s], rings[s + 1]
        for j in range(n):
            k = (j + 1) % n
            mesh.face(mat, (a[j], a[k], b[k], b[j]))
    if cap:
        mesh.face(mat, tuple(reversed(rings[0])))
        mesh.face(mat, tuple(rings[-1]))


def box(mesh, mat, centre, size, rot_y=0.0):
    cx, cy, cz = centre
    hx, hy, hz = size[0] / 2, size[1] / 2, size[2] / 2
    c, s = math.cos(rot_y), math.sin(rot_y)
    pts = []
    for dz in (-hz, hz):
        for dy in (-hy, hy):
            for dx in (-hx, hx):
                x = cx + dx * c + dz * s
                z = cz - dx * s + dz * c
                pts.append(mesh.vertex(x, cy + dy, z))
    # indices: 0(-x,-y,-z) 1(+x,-y,-z) 2(-x,+y,-z) 3(+x,+y,-z)
    #         4(-x,-y,+z) 5(+x,-y,+z) 6(-x,+y,+z) 7(+x,+y,+z)
    faces = [(4, 5, 7, 6), (1, 0, 2, 3), (0, 1, 5, 4),
             (6, 7, 3, 2), (2, 0, 4, 6), (5, 1, 3, 7)]
    for f in faces:
        mesh.face(mat, tuple(pts[i] for i in f))


def sphere(mesh, mat, centre, radius, rings=10, segs=16):
    cx, cy, cz = centre
    grid = []
    for i in range(rings + 1):
        phi = math.pi * i / rings
        row = []
        for j in range(segs):
            theta = 2 * math.pi * j / segs
            x = cx + radius * math.sin(phi) * math.cos(theta)
            y = cy + radius * math.cos(phi)
            z = cz + radius * math.sin(phi) * math.sin(theta)
            row.append(mesh.vertex(x, y, z, j / segs, i / rings))
        grid.append(row)
    for i in range(rings):
        for j in range(segs):
            k = (j + 1) % segs
            mesh.face(mat, (grid[i][j], grid[i + 1][j], grid[i + 1][k], grid[i][k]))


def tube(mesh, mat, points, radius, sides=8):
    """Tube along a polyline; used for halo and suspension."""
    rings = []
    for i, p in enumerate(points):
        prev = points[max(0, i - 1)]
        nxt = points[min(len(points) - 1, i + 1)]
        d = [nxt[j] - prev[j] for j in range(3)]
        ln = math.sqrt(sum(v * v for v in d)) or 1.0
        d = [v / ln for v in d]
        ref = (0, 1, 0) if abs(d[1]) < 0.9 else (1, 0, 0)
        u = [d[1] * ref[2] - d[2] * ref[1], d[2] * ref[0] - d[0] * ref[2], d[0] * ref[1] - d[1] * ref[0]]
        ul = math.sqrt(sum(v * v for v in u)) or 1.0
        u = [v / ul for v in u]
        w = [d[1] * u[2] - d[2] * u[1], d[2] * u[0] - d[0] * u[2], d[0] * u[1] - d[1] * u[0]]
        ring = []
        for j in range(sides):
            a = 2 * math.pi * j / sides
            ca, sa = math.cos(a), math.sin(a)
            ring.append(mesh.vertex(p[0] + radius * (u[0] * ca + w[0] * sa),
                                    p[1] + radius * (u[1] * ca + w[1] * sa),
                                    p[2] + radius * (u[2] * ca + w[2] * sa), j / sides, i / max(1, len(points) - 1)))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for j in range(sides):
            k = (j + 1) % sides
            mesh.face(mat, (rings[i][j], rings[i][k], rings[i + 1][k], rings[i + 1][j]))


def airfoil(mesh, mat, z, y, span, chord, thickness, angle=0.0):
    """A thin, cambered wing element spanning X with a slight angle of attack."""
    n = 16
    sections = []
    for x in (-span, span):
        ring = []
        for j in range(n):
            a = 2 * math.pi * j / n
            ca, sa = math.cos(a), math.sin(a)
            # teardrop-ish section: rounded leading edge, sharp trailing edge
            xx = (ca + 1) * 0.5
            yy = sa * thickness * (1.0 - xx * 0.7)
            zz = (0.5 - xx) * chord
            zr = zz * math.cos(angle) - yy * math.sin(angle)
            yr = zz * math.sin(angle) + yy * math.cos(angle)
            ring.append((x, y + yr, z + zr))
        sections.append(ring)
    loft(mesh, sections, mat, cap=True)


def lathe_x(mesh, mat, profile, segments=32):
    """Revolve (x, radius) profile around X axis."""
    rings = []
    for i, (x, r) in enumerate(profile):
        ring = []
        for j in range(segments):
            a = 2 * math.pi * j / segments
            ring.append(mesh.vertex(x, r * math.cos(a), r * math.sin(a), j / segments, i / max(1, len(profile) - 1)))
        rings.append(ring)
    for i in range(len(rings) - 1):
        for j in range(segments):
            k = (j + 1) % segments
            mesh.face(mat, (rings[i][j], rings[i + 1][j], rings[i + 1][k], rings[i][k]))


def build_body():
    m = Mesh()

    # Monocoque / nose: smooth lofted body from tail to nose tip.
    sections = []
    profile = [
        (-2.25, 0.26, 0.40, 0.30), (-1.95, 0.36, 0.46, 0.30),
        (-1.55, 0.44, 0.50, 0.31), (-1.05, 0.49, 0.53, 0.32),
        (-0.45, 0.47, 0.55, 0.34), (0.15, 0.43, 0.54, 0.34),
        (0.75, 0.35, 0.49, 0.32), (1.35, 0.25, 0.42, 0.29),
        (1.95, 0.16, 0.33, 0.27), (2.45, 0.09, 0.22, 0.25),
        (2.72, 0.05, 0.14, 0.24),
    ]
    for z, hw, hh, cy in profile:
        sections.append(superellipse(0, cy, hw, hh, z, 3.4, 24, bottom=0.10))
    loft(m, sections, 'BodyPaint')

    # Floor plank and venturi floor.
    box(m, 'Carbon', (0, 0.075, -0.35), (1.72, 0.05, 3.55))
    for side in (-1, 1):
        # Diffuser fins at the rear.
        for k in range(4):
            box(m, 'Carbon', (side * (0.20 + k * 0.17), 0.17, -2.05), (0.025, 0.24, 0.55), 0)
        # Sidepod: undercut loft.
        sp = []
        for z, hw, hh, cy in [(-1.75, 0.26, 0.36, 0.32), (-1.30, 0.38, 0.46, 0.34),
                              (-0.65, 0.40, 0.48, 0.34), (0.05, 0.34, 0.44, 0.33),
                              (0.55, 0.22, 0.34, 0.31)]:
            sp.append(superellipse(side * 0.68, cy, hw, hh, z, 3.0, 16, bottom=0.14))
        loft(m, sp, 'BodyPaint')
        # Radiator intake (dark opening at the front of the sidepod).
        box(m, 'Carbon', (side * 0.68, 0.46, 0.56), (0.34, 0.36, 0.06), 0)

    # Engine cover and airbox.
    ec = []
    for z, hw, hh, cy in [(-2.15, 0.20, 0.24, 0.55), (-1.70, 0.27, 0.36, 0.58),
                          (-1.20, 0.30, 0.44, 0.62), (-0.70, 0.28, 0.46, 0.64),
                          (-0.35, 0.22, 0.36, 0.62)]:
        ec.append(superellipse(0, cy, hw, hh, z, 3.0, 16, bottom=0.30))
    loft(m, ec, 'BodyPaint')
    # Airbox scoop.
    ab = []
    for z, hw, hh, cy in [(-1.25, 0.14, 0.16, 0.95), (-1.05, 0.17, 0.22, 0.97),
                          (-0.78, 0.16, 0.24, 0.95), (-0.50, 0.11, 0.17, 0.90)]:
        ab.append(superellipse(0, cy, hw, hh, z, 3.0, 16, bottom=0.60))
    loft(m, ab, 'BodyPaint')
    box(m, 'Carbon', (0, 0.97, -1.26), (0.25, 0.28, 0.04))

    # Cockpit recess and driver.
    box(m, 'Carbon', (0, 0.61, 0.16), (0.52, 0.10, 0.95))
    sphere(m, 'Helmet', (0, 0.90, 0.02), 0.20)
    box(m, 'Glass', (0, 0.93, 0.20), (0.30, 0.10, 0.06))

    # Halo.
    tube(m, 'Carbon', [(0, 1.00, 0.52), (0, 1.10, 0.44), (0.18, 1.16, 0.28),
                       (0.40, 1.13, 0.02), (0.40, 1.05, -0.28), (0.28, 1.00, -0.50)], 0.032)
    tube(m, 'Carbon', [(0, 1.00, 0.52), (0, 1.10, 0.44), (-0.18, 1.16, 0.28),
                       (-0.40, 1.13, 0.02), (-0.40, 1.05, -0.28), (-0.28, 1.00, -0.50)], 0.032)
    tube(m, 'Carbon', [(-0.28, 1.00, -0.50), (0, 0.99, -0.56), (0.28, 1.00, -0.50)], 0.032)
    tube(m, 'Carbon', [(0, 0.63, 0.50), (0, 0.98, 0.54)], 0.030)

    # Mirrors.
    for side in (-1, 1):
        tube(m, 'Carbon', [(side * 0.42, 0.72, 0.18), (side * 0.63, 0.82, 0.14)], 0.018)
        box(m, 'Carbon', (side * 0.68, 0.84, 0.14), (0.16, 0.09, 0.20))

    # Front wing: four elements plus endplates.
    for i, (y, chord, angle) in enumerate([(0.14, 0.44, -0.05), (0.21, 0.36, -0.02),
                                           (0.28, 0.30, 0.01), (0.34, 0.24, 0.04)]):
        airfoil(m, 'BodyPaint' if i % 2 == 0 else 'Accent', 2.42, y, 1.02, chord, 0.022, angle)
    for side in (-1, 1):
        box(m, 'Accent', (side * 1.03, 0.26, 2.44), (0.035, 0.34, 0.62))
        # Front suspension arms.
        tube(m, 'Carbon', [(side * 0.30, 0.34, 1.12), (side * 0.75, 0.36, 1.52)], 0.018)
        tube(m, 'Carbon', [(side * 0.30, 0.20, 1.30), (side * 0.75, 0.35, 1.52)], 0.018)
        # Rear suspension arms.
        tube(m, 'Carbon', [(side * 0.32, 0.36, -1.35), (side * 0.75, 0.36, -1.55)], 0.018)
        tube(m, 'Carbon', [(side * 0.32, 0.22, -1.10), (side * 0.75, 0.35, -1.55)], 0.018)

    # Rear wing: main plane, flap, endplates and support.
    airfoil(m, 'BodyPaint', -2.28, 1.06, 0.52, 0.34, 0.030, 0.10)
    airfoil(m, 'Accent', -2.38, 1.26, 0.50, 0.26, 0.022, 0.24)
    for side in (-1, 1):
        box(m, 'Accent', (side * 0.54, 1.17, -2.33), (0.035, 0.46, 0.62))
    box(m, 'Carbon', (0, 0.86, -2.22), (0.11, 0.62, 0.20))

    # Brake light and rear detail.
    box(m, 'Brake', (0, 0.62, -2.20), (0.12, 0.08, 0.05))
    box(m, 'Carbon', (0, 0.48, -2.22), (0.34, 0.10, 0.10))

    m.write(os.path.join(OUT_DIR, 'FormulaCarBody.obj'), 'FormulaCarBody')


def build_wheel():
    m = Mesh()
    # Slick tyre: rounded shoulder profile revolved around X.
    profile = [(-0.175, 0.19), (-0.178, 0.25), (-0.168, 0.31), (-0.145, 0.348),
               (-0.100, 0.360), (0.000, 0.362), (0.100, 0.360), (0.145, 0.348),
               (0.168, 0.31), (0.178, 0.25), (0.175, 0.19)]
    lathe_x(m, 'Tire', profile, 40)
    # Rim barrel and outer face.
    lathe_x(m, 'Rim', [(-0.16, 0.185), (0.16, 0.185), (0.16, 0.205), (-0.16, 0.205)], 32)
    # Spokes and hub.
    for i in range(5):
        a = 2 * math.pi * i / 5
        tube(m, 'Rim', [(0.155, 0.055 * math.cos(a), 0.055 * math.sin(a)),
                        (0.158, 0.17 * math.cos(a), 0.17 * math.sin(a))], 0.022, 6)
    lathe_x(m, 'Rim', [(0.145, 0.03), (0.175, 0.03), (0.175, 0.062), (0.145, 0.062)], 20)
    # Brake disc visible behind spokes.
    lathe_x(m, 'Brake', [(-0.06, 0.10), (0.06, 0.10), (0.06, 0.15), (-0.06, 0.15)], 24)
    m.write(os.path.join(OUT_DIR, 'FormulaWheel.obj'), 'FormulaWheel')


if __name__ == '__main__':
    os.makedirs(OUT_DIR, exist_ok=True)
    build_body()
    build_wheel()
    print('Wrote car meshes to', OUT_DIR)
