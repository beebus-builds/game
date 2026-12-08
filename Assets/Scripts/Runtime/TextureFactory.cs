using UnityEngine;

namespace FormulaRacer
{
    /// <summary>All textures are generated at runtime; the game ships with no art assets.</summary>
    public static class TextureFactory
    {
        private static Texture2D _white;
        private static Texture2D _arrowLeft;
        private static Texture2D _arrowRight;

        public static Texture2D White
        {
            get
            {
                if (_white == null)
                {
                    _white = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                    _white.SetPixel(0, 0, Color.white);
                    _white.Apply(false, false);
                    _white.name = "White";
                }
                return _white;
            }
        }

        public static Texture2D Arrow(bool left)
        {
            if (left && _arrowLeft != null) return _arrowLeft;
            if (!left && _arrowRight != null) return _arrowRight;
            const int s = 64;
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float fx = left ? (s - 1 - x) / (float)(s - 1) : x / (float)(s - 1);
                    float fy = Mathf.Abs(y - (s - 1) * 0.5f) / ((s - 1) * 0.5f);
                    bool inside = fx > 0.18f && fx < 0.92f && fy < 0.82f * (1f - fx);
                    px[y * s + x] = inside ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 0);
                }
            }
            t.SetPixels32(px);
            t.Apply(false, false);
            t.name = left ? "ArrowLeft" : "ArrowRight";
            if (left) _arrowLeft = t; else _arrowRight = t;
            return t;
        }

        public static Texture2D Asphalt()
        {
            const int w = 512, h = 512;
            var px = new Color32[w * h];
            var rng = new System.Random(4411);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int n = rng.Next(-10, 11);
                    int baseV = 68 + n;
                    byte r = (byte)Mathf.Clamp(baseV + 2, 0, 255);
                    byte g = (byte)Mathf.Clamp(baseV + 1, 0, 255);
                    byte b = (byte)Mathf.Clamp(baseV + 4, 0, 255);
                    px[y * w + x] = new Color32(r, g, b, 255);
                }
            }

            // Slightly darker racing line.
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Abs(x - w * 0.5f) - 90f;
                    if (d < 0f) continue;
                    float edge = 1f - Mathf.Clamp01(d / 45f);
                    if (edge <= 0f) continue;
                    Color32 c = px[y * w + x];
                    c.r = (byte)Mathf.Lerp(c.r, c.r * 0.82f, edge * 0.4f);
                    c.g = (byte)Mathf.Lerp(c.g, c.g * 0.82f, edge * 0.4f);
                    c.b = (byte)Mathf.Lerp(c.b, c.b * 0.84f, edge * 0.4f);
                    px[y * w + x] = c;
                }
            }

            // Edge lines.
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool edge = (x >= 14 && x < 23) || (x >= w - 23 && x < w - 14);
                    if (!edge) continue;
                    px[y * w + x] = new Color32(225, 225, 220, 255);
                }
            }

            // Centre dashes.
            for (int y = 0; y < h; y++)
            {
                int band = y % 96;
                if (band >= 56) continue;
                for (int x = w / 2 - 4; x < w / 2 + 4; x++)
                    px[y * w + x] = new Color32(240, 240, 235, 255);
            }

            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.name = "Asphalt";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 8;
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        public static Texture2D Curb()
        {
            const int w = 64, h = 256;
            var px = new Color32[w * h];
            var rng = new System.Random(711);
            for (int y = 0; y < h; y++)
            {
                bool red = (y / 32) % 2 == 0;
                Color baseC = red ? new Color(0.83f, 0.09f, 0.12f) : new Color(0.88f, 0.88f, 0.86f);
                for (int x = 0; x < w; x++)
                {
                    float n = (float)(rng.NextDouble() * 0.12 - 0.06);
                    Color c = baseC + new Color(n, n, n, 0f);
                    px[y * w + x] = c;
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.name = "Curb";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 8;
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        public static Texture2D Gravel()
        {
            const int w = 256, h = 256;
            var px = new Color32[w * h];
            var rng = new System.Random(9001);
            for (int i = 0; i < px.Length; i++)
            {
                int v = 118 + rng.Next(-24, 25);
                px[i] = new Color32((byte)v, (byte)(v - 4), (byte)(v - 16), 255);
            }
            for (int i = 0; i < 900; i++)
            {
                int x = rng.Next(w), y = rng.Next(h), r = rng.Next(1, 3);
                for (int yy = -r; yy <= r; yy++)
                    for (int xx = -r; xx <= r; xx++)
                    {
                        int pxX = (x + xx + w) % w, pxY = (y + yy + h) % h;
                        px[pxY * w + pxX] = new Color32(165, 152, 132, 255);
                    }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.name = "Gravel";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        public static Texture2D Grass()
        {
            const int w = 256, h = 256;
            var px = new Color32[w * h];
            var rng = new System.Random(1337);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float wave = Mathf.Sin(x * 0.07f) * 0.5f + Mathf.Cos(y * 0.05f) * 0.5f;
                    int g = 92 + (int)(wave * 16f) + rng.Next(-12, 13);
                    int r = g - 42 + rng.Next(-6, 7);
                    int b = g - 58 + rng.Next(-6, 7);
                    px[y * w + x] = new Color32((byte)Mathf.Clamp(r, 0, 255),
                                                (byte)Mathf.Clamp(g, 0, 255),
                                                (byte)Mathf.Clamp(b, 0, 255), 255);
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true);
            t.name = "Grass";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        public static Texture2D Checker()
        {
            const int w = 256, h = 64;
            var px = new Color32[w * h];
            int cells = 16;
            int cw = w / cells;
            int ch = h / 2;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    bool white = ((x / cw) + (y / ch)) % 2 == 0;
                    px[y * w + x] = white ? new Color32(238, 238, 232, 255) : new Color32(18, 20, 24, 255);
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.name = "Checker";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Point;
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        public static Texture2D Crowd()
        {
            const int w = 256, h = 128;
            var px = new Color32[w * h];
            var rng = new System.Random(2222);
            Color32 bg = new Color32(20, 24, 32, 255);
            for (int i = 0; i < px.Length; i++) px[i] = bg;
            Color32[] shirts =
            {
                new Color32(240, 70, 70, 255), new Color32(70, 150, 240, 255),
                new Color32(245, 230, 80, 255), new Color32(80, 220, 130, 255),
                new Color32(240, 140, 60, 255), new Color32(230, 230, 235, 255),
                new Color32(180, 90, 230, 255)
            };
            for (int row = 0; row < 7; row++)
            {
                int y = 10 + row * 16;
                for (int col = 0; col < 20; col++)
                {
                    int x = 7 + col * 12 + rng.Next(-1, 2);
                    Color32 c = shirts[rng.Next(shirts.Length)];
                    // Shirt/body silhouette.
                    for (int yy = 0; yy < 9; yy++)
                        for (int xx = 0; xx < 7; xx++)
                            if (x + xx < w && y + yy < h)
                                px[(y + yy) * w + x + xx] = c;

                    // Raised, waving arms make the repeating grandstand crowd read as cheering fans.
                    for (int arm = 0; arm < 2; arm++)
                    {
                        int shoulderX = x + (arm == 0 ? 1 : 5);
                        int shoulderY = y + 3;
                        for (int step = 0; step < 7; step++)
                        {
                            int ax = shoulderX + (arm == 0 ? -step / 2 : step / 2);
                            int ay = shoulderY - step;
                            if (ax >= 0 && ax < w && ay >= 0 && ay < h)
                                px[ay * w + ax] = c;
                        }
                        int handX = shoulderX + (arm == 0 ? -3 : 3);
                        int handY = shoulderY - 7;
                        if (handX >= 0 && handX < w && handY >= 0 && handY < h)
                            px[handY * w + handX] = new Color32(224, 184, 150, 255);
                    }

                    // Head above the shirt.
                    for (int yy = 9; yy < 13; yy++)
                        for (int xx = 1; xx < 6; xx++)
                            if (x + xx < w && y + yy < h)
                                px[(y + yy) * w + x + xx] = new Color32(224, 184, 150, 255);
                }
            }
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.name = "Crowd";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }

        /// <summary>Small seamless carbon-fibre weave for car aero parts.</summary>
        public static Texture2D Carbon()
        {
            const int s = 64;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    int cell = 8;
                    bool weave = (((x / cell) + (y / cell)) % 2) == 0;
                    bool strand = ((weave ? x : y) % cell) < cell / 2;
                    int v = strand ? 46 : 26;
                    px[y * s + x] = new Color32((byte)v, (byte)(v + 1), (byte)(v + 3), 255);
                }
            }
            var t = new Texture2D(s, s, TextureFormat.RGBA32, true);
            t.name = "Carbon";
            t.wrapMode = TextureWrapMode.Repeat;
            t.anisoLevel = 4;
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Fine-grain rubber noise for slick tyres.</summary>
        public static Texture2D Rubber()
        {
            const int s = 64;
            var px = new Color32[s * s];
            var rng = new System.Random(5150);
            for (int i = 0; i < px.Length; i++)
            {
                int v = 38 + rng.Next(-6, 7);
                px[i] = new Color32((byte)v, (byte)v, (byte)(v + 1), 255);
            }
            var t = new Texture2D(s, s, TextureFormat.RGBA32, true);
            t.name = "Rubber";
            t.wrapMode = TextureWrapMode.Repeat;
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Chain-link fence with transparent holes (for guardrail fences).</summary>
        public static Texture2D Fence()
        {
            const int s = 128;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float fx = Mathf.PingPong(x, 16f) / 16f;
                    float fy = Mathf.PingPong(y, 16f) / 16f;
                    float wire = Mathf.Min(Mathf.Abs(fx - 0.5f), Mathf.Abs(fy - 0.5f));
                    float diag = Mathf.Abs(((x + y) % 16) / 16f - 0.5f);
                    float a = Mathf.Max(wire < 0.06f ? 1f : 0f, diag < 0.055f ? 0.9f : 0f);
                    byte v = (byte)Mathf.Lerp(60f, 200f, a);
                    px[y * s + x] = new Color32(v, v, (byte)(v + 6), (byte)(a * 255f));
                }
            }
            var t = new Texture2D(s, s, TextureFormat.RGBA32, true);
            t.name = "Fence";
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Bilinear;
            t.anisoLevel = 4;
            t.SetPixels32(px);
            t.Apply(true, false);
            return t;
        }

        public static Texture2D SoftCircle()
        {
            const int s = 64;
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float dx = (x - (s - 1) * 0.5f) / ((s - 1) * 0.5f);
                    float dy = (y - (s - 1) * 0.5f) / ((s - 1) * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - d);
                    a = a * a;
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            }
            var t = new Texture2D(s, s, TextureFormat.RGBA32, false);
            t.name = "SoftCircle";
            t.wrapMode = TextureWrapMode.Clamp;
            t.filterMode = FilterMode.Bilinear;
            t.SetPixels32(px);
            t.Apply(false, false);
            return t;
        }
    }
}
