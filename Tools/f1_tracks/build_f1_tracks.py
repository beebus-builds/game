"""Generate Assets/Scripts/Runtime/TrackCatalog.cs from real F1 circuit outlines.

Data source: https://github.com/bacinger/f1-circuits (GeoJSON, OpenStreetMap-derived).
Each circuit is projected to a local metric plane, resampled, simplified and
rotated so the lap starts on the longest straight. Run from the repo root:

    python Tools/f1_tracks/build_f1_tracks.py
"""

from __future__ import annotations

import json
import math
import os
import urllib.request

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
CACHE = os.path.join(HERE, "geojson")
OUT = os.path.join(ROOT, "Assets", "Scripts", "Runtime", "TrackCatalog.cs")

BASE_URL = "https://raw.githubusercontent.com/bacinger/f1-circuits/master/circuits/"

# key, name, grand prix, country, geojson file, known length (m, hint for layout pick)
CIRCUITS = [
    ("au-1953", "Albert Park", "Australian Grand Prix", "Australia", "au-1953.geojson", 5278),
    ("cn-2004", "Shanghai", "Chinese Grand Prix", "China", "cn-2004.geojson", 5451),
    ("jp-1962", "Suzuka", "Japanese Grand Prix", "Japan", "jp-1962.geojson", 5807),
    ("us-2022", "Miami", "Miami Grand Prix", "United States", "us-2022.geojson", 5412),
    ("ca-1978", "Montreal", "Canadian Grand Prix", "Canada", "ca-1978.geojson", 4361),
    ("mc-1929", "Monaco", "Monaco Grand Prix", "Monaco", "mc-1929.geojson", 3337),
    ("es-1991", "Barcelona", "Barcelona-Catalunya Grand Prix", "Spain", "es-1991.geojson", 4657),
    ("at-1969", "Spielberg", "Austrian Grand Prix", "Austria", "at-1969.geojson", 4318),
    ("gb-1948", "Silverstone", "British Grand Prix", "United Kingdom", "gb-1948.geojson", 5891),
    ("be-1925", "Spa", "Belgian Grand Prix", "Belgium", "be-1925.geojson", 7004),
    ("hu-1986", "Hungaroring", "Hungarian Grand Prix", "Hungary", "hu-1986.geojson", 4381),
    ("nl-1948", "Zandvoort", "Dutch Grand Prix", "Netherlands", "nl-1948.geojson", 4259),
    ("it-1922", "Monza", "Italian Grand Prix", "Italy", "it-1922.geojson", 5793),
    ("es-2026", "Madring", "Spanish Grand Prix", "Spain", "es-2026.geojson", None),
    ("az-2016", "Baku", "Azerbaijan Grand Prix", "Azerbaijan", "az-2016.geojson", 6003),
    ("my-1999", "Sepang", "Bahrain Grand Prix (in Malaysia)", "Malaysia", "my-1999.geojson", 5543),
    ("sg-2008", "Singapore", "Singapore Grand Prix", "Singapore", "sg-2008.geojson", 4940),
    ("us-2012", "COTA", "United States Grand Prix", "United States", "us-2012.geojson", 5513),
    ("mx-1962", "Mexico City", "Mexico City Grand Prix", "Mexico", "mx-1962.geojson", 4304),
    ("br-1940", "Interlagos", "Sao Paulo Grand Prix", "Brazil", "br-1940.geojson", 4309),
    ("us-2023", "Las Vegas", "Las Vegas Grand Prix", "United States", "us-2023.geojson", 6201),
    ("qa-2004", "Lusail", "Qatar Grand Prix", "Qatar", "qa-2004.geojson", 5419),
    ("ae-2009", "Yas Marina", "Abu Dhabi Grand Prix", "United Arab Emirates", "ae-2009.geojson", 5281),
]

EARTH_R = 6371000.0
RESAMPLE_STEP = 15.0   # metres between control points before simplification
SIMPLIFY_TOL = 1.4    # Douglas-Peucker tolerance in metres
STRAIGHT_WINDOW = 220.0  # metres used to find the longest straight for the start line


def download(fname: str) -> dict:
    os.makedirs(CACHE, exist_ok=True)
    path = os.path.join(CACHE, fname)
    if not os.path.exists(path):
        url = BASE_URL + fname
        print(f"  downloading {url}")
        with urllib.request.urlopen(url, timeout=60) as r:
            data = r.read()
        with open(path, "wb") as f:
            f.write(data)
    with open(path, encoding="utf-8") as f:
        return json.load(f)


def project(coords):
    """lon/lat -> local metres (x east, z north) around the mean position."""
    lat0 = sum(c[1] for c in coords) / len(coords)
    lon0 = sum(c[0] for c in coords) / len(coords)
    coslat = math.cos(math.radians(lat0))
    pts = []
    for lon, lat in coords:
        x = math.radians(lon - lon0) * EARTH_R * coslat
        z = math.radians(lat - lat0) * EARTH_R
        pts.append((x, z))
    return pts


def polyline_length(pts, closed=True):
    total = 0.0
    n = len(pts)
    for i in range(n if closed else n - 1):
        a, b = pts[i], pts[(i + 1) % n]
        total += math.hypot(b[0] - a[0], b[1] - a[1])
    return total


def resample(pts, step):
    """Uniform arc-length resampling of a closed polyline."""
    segs = []
    total = 0.0
    n = len(pts)
    for i in range(n):
        a, b = pts[i], pts[(i + 1) % n]
        d = math.hypot(b[0] - a[0], b[1] - a[1])
        segs.append(d)
        total += d
    count = max(16, round(total / step))
    spacing = total / count
    out = []
    seg = 0
    seg_start = 0.0
    target = 0.0
    for _ in range(count):
        while seg < n - 1 and seg_start + segs[seg] < target:
            seg_start += segs[seg]
            seg += 1
        a, b = pts[seg], pts[(seg + 1) % n]
        t = 0.0 if segs[seg] < 1e-9 else (target - seg_start) / segs[seg]
        out.append((a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t))
        target += spacing
    return out


def douglas_peucker(pts, tol):
    """Closed-loop simplification: always keeps index 0, splits the loop at the farthest point."""
    n = len(pts)
    if n < 8:
        return pts
    far = max(range(n), key=lambda i: (pts[i][0] - pts[0][0]) ** 2 + (pts[i][1] - pts[0][1]) ** 2)
    keep = [False] * n
    keep[0] = keep[far] = True

    def simplify(indices):
        stack = [(0, len(indices) - 1)]
        while stack:
            a, b = stack.pop()
            if b - a < 2:
                continue
            ia, ib = indices[a], indices[b]
            ax, az = pts[ia]
            bx, bz = pts[ib]
            dx, dz = bx - ax, bz - az
            seg_len2 = dx * dx + dz * dz
            best_i, best_d = -1, tol * tol
            for k in range(a + 1, b):
                px, pz = pts[indices[k]]
                if seg_len2 < 1e-12:
                    d2 = (px - ax) ** 2 + (pz - az) ** 2
                else:
                    t = ((px - ax) * dx + (pz - az) * dz) / seg_len2
                    t = max(0.0, min(1.0, t))
                    cx, cz = ax + dx * t, az + dz * t
                    d2 = (px - cx) ** 2 + (pz - cz) ** 2
                if d2 > best_d:
                    best_d, best_i = d2, k
            if best_i >= 0:
                keep[indices[best_i]] = True
                stack.append((a, best_i))
                stack.append((best_i, b))

    simplify(list(range(0, far + 1)))
    simplify(list(range(far, n)) + [0])
    return [p for p, k in zip(pts, keep) if k]


def rotate_to_straight(pts):
    """Start the lap in the middle of the straightest stretch."""
    n = len(pts)
    spacing = polyline_length(pts) / n
    window = max(4, round(STRAIGHT_WINDOW / spacing))
    best_i, best_turn = 0, float("inf")
    for i in range(n):
        turn = 0.0
        for k in range(window):
            a = pts[(i + k - 1) % n]
            b = pts[(i + k) % n]
            c = pts[(i + k + 1) % n]
            h1 = math.atan2(b[1] - a[1], b[0] - a[0])
            h2 = math.atan2(c[1] - b[1], c[0] - b[0])
            d = (h2 - h1 + math.pi) % (2 * math.pi) - math.pi
            turn += abs(d)
        if turn < best_turn:
            best_turn, best_i = turn, i
    # start in the middle of the straightest window so the grid sits on the straight
    best_i = (best_i + window // 2) % n
    return pts[best_i:] + pts[:best_i]


def centre(pts):
    xs = [p[0] for p in pts]
    zs = [p[1] for p in pts]
    cx = (min(xs) + max(xs)) * 0.5
    cz = (min(zs) + max(zs)) * 0.5
    return [(x - cx, z - cz) for x, z in pts]


def load_layout(fname, hint):
    fc = download(fname)
    feats = fc["features"]
    best = None
    for f in feats:
        props = f.get("properties", {})
        geom = f["geometry"]
        lines = geom["coordinates"] if geom["type"] == "MultiLineString" else [geom["coordinates"]]
        coords = lines[0]
        pts = project(coords)
        length = polyline_length(pts)
        if hint is None:
            score = abs(props.get("length", length) - length)
        else:
            score = abs(length - hint)
        print(f"    layout {props.get('id', '?')}: {length:7.0f} m (hint {hint})")
        if best is None or score < best[0]:
            best = (score, length, pts)
    return best[1], best[2]


def main():
    entries = []
    for key, name, gp, country, fname, hint in CIRCUITS:
        print(f"[{name}] {fname}")
        length, pts = load_layout(fname, hint)
        pts = resample(pts, RESAMPLE_STEP)
        pts = douglas_peucker(pts, SIMPLIFY_TOL)
        pts = rotate_to_straight(pts)
        pts = centre(pts)
        length = polyline_length(pts)
        entries.append((name, gp, country, length, pts))
        print(f"  -> {len(pts)} control points, {length:.0f} m")

    lines = []
    lines.append("// <auto-generated by Tools/f1_tracks/build_f1_tracks.py -- do not edit by hand.>")
    lines.append("// Real circuit outlines from the bacinger/f1-circuits GeoJSON dataset (OpenStreetMap-derived).")
    lines.append("// x = east, y = north in metres; converted to Unity world space (x, 0, z).")
    lines.append("using UnityEngine;")
    lines.append("")
    lines.append("namespace FormulaRacer")
    lines.append("{")
    lines.append("    public static class TrackCatalog")
    lines.append("    {")
    lines.append("        public class Entry")
    lines.append("        {")
    lines.append("            public string Name;")
    lines.append("            public string GrandPrix;")
    lines.append("            public string Country;")
    lines.append("            public float Length;")
    lines.append("            public Vector2[] Outline;")
    lines.append("            private Vector3[] _points;")
    lines.append("")
    lines.append("            public Vector3[] Points")
    lines.append("            {")
    lines.append("                get")
    lines.append("                {")
    lines.append("                    if (_points == null)")
    lines.append("                    {")
    lines.append("                        _points = new Vector3[Outline.Length];")
    lines.append("                        for (int i = 0; i < Outline.Length; i++)")
    lines.append("                            _points[i] = new Vector3(Outline[i].x, 0f, Outline[i].y);")
    lines.append("                    }")
    lines.append("                    return _points;")
    lines.append("                }")
    lines.append("            }")
    lines.append("        }")
    lines.append("")
    lines.append("        /// <summary>Track used next time the world is built (-track <name> overrides at start-up).</summary>")
    lines.append('        public static string SelectedName = "Monza";')
    lines.append("")
    lines.append("        public static Entry Selected { get { return Get(SelectedName); } }")
    lines.append("")
    lines.append("        public static Entry Get(string name)")
    lines.append("        {")
    lines.append("            for (int i = 0; i < All.Length; i++)")
    lines.append("                if (string.Equals(All[i].Name, name, System.StringComparison.OrdinalIgnoreCase))")
    lines.append("                    return All[i];")
    lines.append("            return All[0];")
    lines.append("        }")
    lines.append("")
    lines.append("        public static readonly Entry[] All =")
    lines.append("        {")
    for name, gp, country, length, pts in entries:
        lines.append("            new Entry")
        lines.append("            {")
        lines.append(f'                Name = "{name}", GrandPrix = "{gp}", Country = "{country}", Length = {length:.1f}f,')
        lines.append("                Outline = new[]")
        lines.append("                {")
        row = []
        for x, z in pts:
            row.append(f"new Vector2({x:.1f}f, {z:.1f}f)")
            if len(row) == 4:
                lines.append("                    " + ", ".join(row) + ",")
                row = []
        if row:
            lines.append("                    " + ", ".join(row) + ",")
        lines.append("                }")
        lines.append("            },")
    lines.append("        };")
    lines.append("    }")
    lines.append("}")

    with open(OUT, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print(f"\nWrote {OUT} ({len(entries)} tracks)")


if __name__ == "__main__":
    main()
