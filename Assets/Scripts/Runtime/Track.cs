using System;
using UnityEngine;

namespace FormulaRacer
{
    /// <summary>
    /// Closed Catmull-Rom circuit with helpers for AI, lap tracking and the minimap.
    /// </summary>
    public class Track
    {
        public const float HalfWidth = 7f;
        public const float CurbOuter = 7.8f;
        public const float RunoffOuter = 10.2f;
        public const float BarrierOffset = 10.7f;

        public readonly Vector3[] Points;
        public readonly Vector3[] Tangents;
        public readonly float[] Distances;
        public readonly float Length;
        public readonly int Count;
        public Bounds Bounds;

        public Track(Vector3[] controlPoints, int samples)
        {
            Count = Mathf.Max(64, samples);
            Points = new Vector3[Count];
            Tangents = new Vector3[Count];
            Distances = new float[Count + 1];

            for (int i = 0; i < Count; i++)
            {
                float t = (float)i / Count * controlPoints.Length;
                Points[i] = CatmullRom(controlPoints, t);
            }

            for (int i = 0; i < Count; i++)
            {
                Vector3 prev = Points[(i - 1 + Count) % Count];
                Vector3 next = Points[(i + 1) % Count];
                Tangents[i] = (next - prev).normalized;
            }

            float d = 0f;
            for (int i = 0; i < Count; i++)
            {
                Distances[i] = d;
                d += Vector3.Distance(Points[i], Points[(i + 1) % Count]);
            }
            Distances[Count] = d;
            Length = d;

            Bounds = new Bounds(Points[0], Vector3.zero);
            for (int i = 1; i < Count; i++) Bounds.Encapsulate(Points[i]);
        }

        private static Vector3 CatmullRom(Vector3[] p, float t)
        {
            int n = p.Length;
            int i1 = Mathf.FloorToInt(t);
            float f = t - i1;
            int i0 = (i1 - 1 + n) % n;
            int i2 = (i1 + 1) % n;
            int i3 = (i1 + 2) % n;
            Vector3 p0 = p[i0], p1 = p[i1], p2 = p[i2], p3 = p[i3];

            float f2 = f * f;
            float f3 = f2 * f;
            return 0.5f * ((2f * p1) + (-p0 + p2) * f +
                           (2f * p0 - 5f * p1 + 4f * p2 - p3) * f2 +
                           (-p0 + 3f * p1 - 3f * p2 + p3) * f3);
        }

        public float Wrap(float distance)
        {
            if (Length <= 0f) return 0f;
            return Mathf.Repeat(distance, Length);
        }

        public Vector3 PointAt(float distance)
        {
            float d = Wrap(distance);
            int i = FindSegment(d);
            float seg = Distances[i + 1] - Distances[i];
            float f = seg > 0.0001f ? (d - Distances[i]) / seg : 0f;
            return Vector3.LerpUnclamped(Points[i], Points[(i + 1) % Count], f);
        }

        public Vector3 TangentAt(float distance)
        {
            float d = Wrap(distance);
            int i = FindSegment(d);
            Vector3 a = Tangents[i];
            Vector3 b = Tangents[(i + 1) % Count];
            float seg = Distances[i + 1] - Distances[i];
            float f = seg > 0.0001f ? (d - Distances[i]) / seg : 0f;
            return Vector3.Lerp(a, b, f).normalized;
        }

        public Vector3 RightAt(float distance)
        {
            return Vector3.Cross(Vector3.up, TangentAt(distance)).normalized;
        }

        private int FindSegment(float d)
        {
            int lo = 0, hi = Count - 1;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (Distances[mid] <= d) lo = mid;
                else hi = mid - 1;
            }
            if (lo >= Count) lo = Count - 1;
            return lo;
        }

        /// <summary>Distance along the lap for the closest point on the centreline.</summary>
        public float ProgressAt(Vector3 position)
        {
            float best = float.MaxValue;
            float bestDistance = 0f;
            for (int i = 0; i < Count; i++)
            {
                Vector3 a = Points[i];
                Vector3 b = Points[(i + 1) % Count];
                Vector3 ab = b - a;
                float abLen = ab.x * ab.x + ab.z * ab.z;
                float t = 0f;
                if (abLen > 0.0001f)
                {
                    t = ((position.x - a.x) * ab.x + (position.z - a.z) * ab.z) / abLen;
                    t = Mathf.Clamp01(t);
                }
                float cx = a.x + ab.x * t - position.x;
                float cz = a.z + ab.z * t - position.z;
                float dist = cx * cx + cz * cz;
                if (dist < best)
                {
                    best = dist;
                    bestDistance = Distances[i] + t * (Distances[i + 1] - Distances[i]);
                }
            }
            return bestDistance % Length;
        }

        public float LateralOffset(Vector3 position)
        {
            float p = ProgressAt(position);
            Vector3 centre = PointAt(p);
            Vector3 right = RightAt(p);
            return Vector3.Dot(position - centre, right);
        }

        /// <summary>Small pre-rendered minimap. Returns texture; mapping uses Bounds.</summary>
        public Texture2D CreateMinimap(int size)
        {
            size = Mathf.Clamp(size, 64, 512);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(8, 12, 18, 255);

            float minX = Bounds.min.x, minZ = Bounds.min.z;
            float spanX = Mathf.Max(1f, Bounds.size.x);
            float spanZ = Mathf.Max(1f, Bounds.size.z);
            float span = Mathf.Max(spanX, spanZ);
            float pad = size * 0.12f;
            float scale = (size - pad * 2f) / span;
            float offX = (size - spanX * scale) * 0.5f;
            float offZ = (size - spanZ * scale) * 0.5f;

            Vector2 ToPixel(Vector3 w)
            {
                return new Vector2(offX + (w.x - minX) * scale,
                                   offZ + (w.z - minZ) * scale);
            }

            for (int pass = 0; pass < 2; pass++)
            {
                float radius = pass == 0 ? 7.5f : 4.5f;
                Color32 c = pass == 0 ? new Color32(40, 48, 64, 255) : new Color32(210, 220, 235, 255);
                for (int i = 0; i < Count; i++)
                {
                    Vector2 a = ToPixel(Points[i]);
                    Vector2 b = ToPixel(Points[(i + 1) % Count]);
                    DrawDiscLine(pixels, size, a, b, radius, c);
                }
            }

            Vector2 start = ToPixel(Points[0]);
            DrawDiscLine(pixels, size, start, start, 7f, new Color32(255, 210, 40, 255));

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.name = "Minimap";
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        public Vector2 WorldToMinimap(Vector3 world, float size)
        {
            float minX = Bounds.min.x, minZ = Bounds.min.z;
            float span = Mathf.Max(Bounds.size.x, Bounds.size.z);
            float pad = size * 0.12f;
            float scale = (size - pad * 2f) / span;
            float offX = (size - Bounds.size.x * scale) * 0.5f;
            float offZ = (size - Bounds.size.z * scale) * 0.5f;
            return new Vector2(offX + (world.x - minX) * scale, offZ + (world.z - minZ) * scale);
        }

        private static void DrawDiscLine(Color32[] pixels, int size, Vector2 a, Vector2 b, float radius, Color32 color)
        {
            float dist = Vector2.Distance(a, b);
            int steps = Mathf.Max(1, Mathf.CeilToInt(dist * 0.8f));
            int r = Mathf.CeilToInt(radius);
            for (int s = 0; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(a, b, (float)s / steps);
                int cx = Mathf.RoundToInt(p.x);
                int cy = Mathf.RoundToInt(p.y);
                for (int y = -r; y <= r; y++)
                {
                    for (int x = -r; x <= r; x++)
                    {
                        if (x * x + y * y > radius * radius) continue;
                        int px = cx + x, py = cy + y;
                        if (px < 0 || py < 0 || px >= size || py >= size) continue;
                        pixels[py * size + px] = color;
                    }
                }
            }
        }
    }
}
