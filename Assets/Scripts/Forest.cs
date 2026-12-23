using System.Collections.Generic;
using UnityEngine;

namespace SummitRush
{
    /// <summary>
    /// Spruces built from many textured bough cards. The needle and bark textures are painted here in code.
    /// </summary>
    public static class Forest
    {
        private static Material[] _materials;

        /// <summary>Submesh 0 is bark, submesh 1 is needles.</summary>
        public static Material[] Materials
        {
            get
            {
                if (_materials == null)
                {
                    var bark = new Material(Resources.Load<Shader>("Foliage")) { enableInstancing = true, mainTexture = BarkTexture() };
                    bark.SetFloat("_Cutoff", 0f);
                    var needles = new Material(Resources.Load<Shader>("Foliage")) { enableInstancing = true, mainTexture = BoughTexture() };
                    needles.SetFloat("_Cutoff", 0.4f);
                    _materials = new[] { bark, needles };
                }
                return _materials;
            }
        }

        private static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        private class Builder
        {
            public readonly List<Vector3> Verts = new List<Vector3>();
            public readonly List<Vector3> Normals = new List<Vector3>();
            public readonly List<Vector2> Uvs = new List<Vector2>();
            public readonly List<Color> Colors = new List<Color>();

            public int Add(Vector3 v, Vector3 n, Vector2 uv, float shade)
            {
                Verts.Add(v);
                Normals.Add(n.normalized);
                Uvs.Add(uv);
                Colors.Add(new Color(shade, shade, shade, 1f));
                return Verts.Count - 1;
            }
        }

        /// <summary>A spruce about 6 m tall. <paramref name="snowiness"/> is the share of snow-laden boughs.</summary>
        public static Mesh Spruce(int seed, float snowiness)
        {
            var rng = new System.Random(seed);
            var b = new Builder();
            var trunk = new List<int>();
            var leaves = new List<int>();
            float height = Range(rng, 5.6f, 7f);

            const int sides = 9;
            for (int s = 0; s <= sides; s++)
            {
                float a = s * Mathf.PI * 2f / sides;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b.Add(d * 0.2f - Vector3.up * 0.2f, d, new Vector2(s / (float)sides * 2f, 0f), 0.9f);
                b.Add(d * 0.02f + Vector3.up * (height - 0.2f), d, new Vector2(s / (float)sides * 2f, height * 0.5f), 0.7f);
            }
            for (int s = 0; s < sides; s++)
            {
                int i = s * 2;
                trunk.AddRange(new[] { i, i + 1, i + 2, i + 2, i + 1, i + 3 });
            }

            const int whorls = 17;
            float twist = 0f;
            for (int w = 0; w < whorls; w++)
            {
                float t = w / (whorls - 1f);
                float y = Mathf.Lerp(0.85f, height - 0.45f, t);
                float reach = Mathf.Lerp(1.85f, 0.35f, Mathf.Pow(t, 0.9f));
                int boughs = t > 0.75f ? 5 : 6;
                twist += 2.4f;
                for (int k = 0; k < boughs; k++)
                {
                    float a = twist + (k + Range(rng, -0.25f, 0.25f)) * Mathf.PI * 2f / boughs;
                    var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    var across = new Vector3(-dir.z, 0f, dir.x);
                    float length = reach * Range(rng, 0.8f, 1.15f);
                    float width = length * Range(rng, 0.34f, 0.44f);
                    bool snowy = rng.NextDouble() < snowiness;
                    float u0 = snowy ? 0.5f : 0f;
                    float shade = Range(rng, 0.8f, 1.05f);
                    var foot = new Vector3(0f, y + Range(rng, -0.12f, 0.12f), 0f);

                    // Three rows of three: the bough arches out, droops and curls up at the tip.
                    int first = b.Verts.Count;
                    for (int row = 0; row <= 2; row++)
                    {
                        float f = row / 2f;
                        float lift = row == 0 ? 0f : row == 1 ? -length * 0.12f : -length * 0.3f;
                        Vector3 spine = foot + dir * (length * f) + Vector3.up * lift;
                        for (int col = -1; col <= 1; col++)
                        {
                            float sag = col == 0 ? 0.05f : -width * 0.22f;
                            Vector3 v = spine + across * (col * width) + Vector3.up * sag;
                            Vector3 n = dir * (0.35f + f * 0.4f) + Vector3.up * 0.85f + across * (col * 0.3f);
                            b.Add(v, n, new Vector2(u0 + (col + 1) * 0.25f, f), shade * Mathf.Lerp(0.45f, 1.1f, f));
                        }
                    }
                    for (int row = 0; row < 2; row++)
                    {
                        for (int col = 0; col < 2; col++)
                        {
                            int i = first + row * 3 + col;
                            leaves.AddRange(new[] { i, i + 3, i + 1, i + 1, i + 3, i + 4 });
                        }
                    }
                }
            }

            // Upright cards form the leader at the top and thicken the core.
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.PI / 4f;
                var across = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var normal = new Vector3(-across.z, 0.6f, across.x);
                int i = b.Add(-across * 0.45f + Vector3.up * (height - 1.5f), normal, new Vector2(0f, 0f), 0.75f);
                b.Add(across * 0.45f + Vector3.up * (height - 1.5f), normal, new Vector2(0.5f, 0f), 0.75f);
                b.Add(-across * 0.45f + Vector3.up * (height + 0.25f), normal, new Vector2(0f, 1f), 1f);
                b.Add(across * 0.45f + Vector3.up * (height + 0.25f), normal, new Vector2(0.5f, 1f), 1f);
                leaves.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }

            var mesh = new Mesh();
            mesh.SetVertices(b.Verts);
            mesh.SetNormals(b.Normals);
            mesh.SetUVs(0, b.Uvs);
            mesh.SetColors(b.Colors);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(trunk, 0);
            mesh.SetTriangles(leaves, 1);
            mesh.RecalculateBounds();
            return mesh;
        }

        // ---- textures -----------------------------------------------------

        private static Texture2D BarkTexture()
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float ridge = Mathf.PerlinNoise(x * 0.16f, y * 0.035f);
                    float grain = Mathf.PerlinNoise(x * 0.5f + 9f, y * 0.2f);
                    float v = Mathf.Clamp01(0.25f + ridge * 0.9f + (grain - 0.5f) * 0.5f);
                    pixels[y * size + x] = Color.Lerp(new Color(0.1f, 0.07f, 0.05f), new Color(0.4f, 0.31f, 0.24f), v);
                }
            }
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        /// <summary>Two boughs side by side: bare needles on the left, snow-laden on the right.</summary>
        private static Texture2D BoughTexture()
        {
            const int size = 512;
            var pixels = new Color32[size * 2 * size];
            // Clear pixels carry a needle colour so that mipmaps do not get pale fringes.
            var clear = new Color32(40, 64, 44, 0);
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

            for (int half = 0; half < 2; half++)
            {
                var rng = new System.Random(41);
                int left = half * size;
                var spineFoot = new Vector2(size * 0.5f, 4f);
                var spineTip = new Vector2(size * 0.5f, size - 18f);
                Twig(pixels, left, size, rng, spineFoot, spineTip);
                for (int i = 0; i < 19; i++)
                {
                    float f = 0.04f + i / 20f;
                    Vector2 from = Vector2.Lerp(spineFoot, spineTip, f);
                    float length = size * 0.46f * (1f - f * 0.72f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 to = from + new Vector2(side * length * Range(rng, 0.75f, 1f), length * Range(rng, 0.35f, 0.6f));
                        Twig(pixels, left, size, rng, from + new Vector2(0f, side * 7f), to);
                    }
                }
                if (half == 1) Snow(pixels, left, size, new System.Random(77));
            }

            var texture = new Texture2D(size * 2, size, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static void Twig(Color32[] pixels, int left, int size, System.Random rng, Vector2 from, Vector2 to)
        {
            Vector2 along = (to - from).normalized;
            var across = new Vector2(-along.y, along.x);
            float length = (to - from).magnitude;
            var wood = new Color(0.23f, 0.17f, 0.1f);
            for (float d = 0f; d < length; d += 2.6f)
            {
                Vector2 root = from + along * d;
                for (int side = -1; side <= 1; side += 2)
                {
                    float needle = Range(rng, 14f, 25f) * Mathf.Lerp(1f, 0.6f, d / length);
                    Vector2 end = root + (along * Range(rng, 0.45f, 0.95f) + across * side * Range(rng, 0.45f, 0.9f)).normalized * needle;
                    Color green = Color.Lerp(new Color(0.07f, 0.17f, 0.1f), new Color(0.3f, 0.43f, 0.24f), (float)rng.NextDouble());
                    Stroke(pixels, left, size, root, end, 2.6f, green);
                }
            }
            Stroke(pixels, left, size, from, to, 4f, wood);
        }

        private static void Stroke(Color32[] pixels, int left, int size, Vector2 a, Vector2 b, float width, Color color)
        {
            float length = (b - a).magnitude;
            for (float d = 0f; d <= length; d += 1f)
            {
                Vector2 p = Vector2.Lerp(a, b, d / Mathf.Max(length, 1f));
                Dot(pixels, left, size, p.x, p.y, width * Mathf.Lerp(0.65f, 0.4f, d / Mathf.Max(length, 1f)), color);
            }
        }

        private static void Dot(Color32[] pixels, int left, int size, float cx, float cy, float radius, Color32 color)
        {
            int r = Mathf.CeilToInt(radius);
            for (int y = (int)cy - r; y <= (int)cy + r; y++)
            {
                for (int x = (int)cx - r; x <= (int)cx + r; x++)
                {
                    if (x < 0 || y < 0 || x >= size || y >= size) continue;
                    float dx = x - cx, dy = y - cy;
                    if (dx * dx + dy * dy <= radius * radius) pixels[y * size * 2 + left + x] = color;
                }
            }
        }

        /// <summary>Settles clumps of snow on top of the needles that are already painted.</summary>
        private static void Snow(Color32[] pixels, int left, int size, System.Random rng)
        {
            int placed = 0;
            for (int attempt = 0; attempt < 6000 && placed < 520; attempt++)
            {
                int x = rng.Next(size), y = rng.Next(size);
                if (pixels[y * size * 2 + left + x].a == 0) continue;
                // Heavier along the middle of the bough.
                if (rng.NextDouble() < Mathf.Abs(x - size * 0.5f) / size * 1.4f) continue;
                placed++;
                float radius = Range(rng, 3f, 10f);
                for (int i = 0; i < 6; i++)
                {
                    float shade = Range(rng, 0.82f, 0.97f);
                    Color32 snow = new Color(shade * 0.96f, shade * 0.98f, shade);
                    Dot(pixels, left, size, x + Range(rng, -radius, radius), y + Range(rng, -radius, radius) * 0.6f, radius * Range(rng, 0.35f, 0.7f), snow);
                }
            }
        }
    }
}
