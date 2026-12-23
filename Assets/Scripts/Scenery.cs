using UnityEngine;

namespace SummitRush
{
    /// <summary>Meshes for the trees, rocks, buildings and the far mountain range.</summary>
    public static class Scenery
    {
        /// <summary>Colour of the sky at the horizon; fog and distance haze fade to it.</summary>
        public static readonly Color Horizon = new Color(0.73f, 0.82f, 0.93f);

        private static readonly Color Bark = new Color(0.27f, 0.18f, 0.12f);
        private static readonly Color SnowLight = new Color(0.93f, 0.95f, 0.99f);
        private static readonly Color SnowShade = new Color(0.8f, 0.85f, 0.95f);

        private static float Range(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }

        /// <summary>A lumpy boulder; the Rock shader paints the granite and snow.</summary>
        public static Mesh Boulder(int seed)
        {
            const int rows = 14, sides = 22;
            var verts = new Vector3[(rows + 1) * sides];
            for (int r = 0; r <= rows; r++)
            {
                float lat = Mathf.Lerp(-0.3f, 0.5f, r / (float)rows) * Mathf.PI;
                for (int s = 0; s < sides; s++)
                {
                    float lon = s * Mathf.PI * 2f / sides;
                    var d = new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
                    float lumps = Mathf.PerlinNoise(d.x * 1.8f + seed * 3.1f, d.z * 1.8f + d.y * 1.3f);
                    float chips = Mathf.PerlinNoise(d.x * 5f + d.y * 3f + seed, d.z * 5f - d.y * 2f);
                    float size = 0.55f + lumps * 0.85f + (chips - 0.5f) * 0.3f;
                    verts[r * sides + s] = new Vector3(d.x * 1.05f * size, d.y * size + 0.15f, d.z * 0.9f * size);
                }
            }
            var tris = new int[rows * sides * 6];
            int i = 0;
            for (int r = 0; r < rows; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = r * sides + s, b = r * sides + (s + 1) % sides;
                    tris[i++] = a; tris[i++] = a + sides; tris[i++] = b;
                    tris[i++] = b; tris[i++] = a + sides; tris[i++] = b + sides;
                }
            }
            var mesh = new Mesh();
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A log cabin with a snowy pitched roof, door side facing +X.</summary>
        public static Mesh Chalet()
        {
            var kit = new MeshKit();
            var log = new Color(0.42f, 0.26f, 0.14f);
            var dark = new Color(0.2f, 0.12f, 0.08f);
            var glow = new Color(1f, 0.82f, 0.42f);
            for (int i = 0; i < 8; i++)
            {
                Color c = log * (i % 2 == 0 ? 1f : 0.82f);
                kit.Box(new Vector3(0f, 0.2f + i * 0.4f, 0f), new Vector3(5f, 0.38f, 7f), c);
            }
            kit.Box(new Vector3(0f, -2.4f, 0f), new Vector3(5.2f, 5f, 7.2f), new Color(0.4f, 0.4f, 0.43f));
            // Gables and roof.
            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * 3.5f;
                kit.Tri(new Vector3(-2.5f, 3.2f, z), new Vector3(2.5f, 3.2f, z), new Vector3(0f, 5f, z), log * 0.9f, new Vector3(0f, 0f, end));
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Quaternion slope = Quaternion.Euler(0f, 0f, -side * 36f);
                var middle = new Vector3(side * 1.55f, 4.15f, 0f);
                kit.Box(middle, new Vector3(3.9f, 0.18f, 8f), dark, slope);
                kit.Box(middle + slope * new Vector3(0f, 0.24f, 0f), new Vector3(3.85f, 0.32f, 7.9f), SnowLight, slope);
            }
            kit.Box(new Vector3(-1.2f, 4.9f, -2f), new Vector3(0.7f, 1.6f, 0.7f), new Color(0.45f, 0.3f, 0.27f));
            kit.Box(new Vector3(-1.2f, 5.75f, -2f), new Vector3(0.85f, 0.18f, 0.85f), SnowLight);
            kit.Box(new Vector3(2.52f, 0.95f, 0f), new Vector3(0.1f, 1.9f, 1.1f), dark);
            for (int i = -1; i <= 1; i += 2)
            {
                kit.Box(new Vector3(2.52f, 1.7f, i * 2.1f), new Vector3(0.1f, 1.1f, 1.3f), dark);
                kit.Box(new Vector3(2.57f, 1.7f, i * 2.1f), new Vector3(0.06f, 0.85f, 1.05f), glow);
                kit.Box(new Vector3(2.61f, 1.7f, i * 2.1f), new Vector3(0.04f, 0.85f, 0.08f), dark);
            }
            kit.Box(new Vector3(0f, 1.8f, 3.53f), new Vector3(1.4f, 1f, 0.06f), glow);
            kit.Box(new Vector3(0f, 1.8f, -3.53f), new Vector3(1.4f, 1f, 0.06f), glow);
            return kit.ToMesh();
        }

        /// <summary>Orange piste-edge marker pole.</summary>
        public static Mesh Marker()
        {
            var kit = new MeshKit();
            kit.Box(new Vector3(0f, 0.7f, 0f), new Vector3(0.07f, 1.4f, 0.07f), new Color(1f, 0.45f, 0.05f));
            kit.Box(new Vector3(0f, 1.5f, 0f), new Vector3(0.09f, 0.22f, 0.09f), new Color(0.08f, 0.08f, 0.09f));
            return kit.ToMesh();
        }

        // ---- mountains ----------------------------------------------------

        private static float Ridged(float x, float z)
        {
            float sum = 0f, weight = 1f, amplitude = 0.55f, frequency = 1f / 390f;
            for (int i = 0; i < 6; i++)
            {
                float n = 1f - Mathf.Abs(Mathf.PerlinNoise(x * frequency + 17.3f * i + 50f, z * frequency + 9.1f * i + 50f) * 2f - 1f);
                n *= n * weight;
                weight = Mathf.Clamp01(n * 2f);
                sum += n * amplitude;
                frequency *= 2.1f;
                amplitude *= 0.5f;
            }
            return sum;
        }

        /// <summary>A ring of rugged peaks around the camera, drawn by the Mountain shader.</summary>
        public static Mesh MountainRange()
        {
            const int around = 600, rings = 90;
            const float near = 430f, far = 1150f;
            var verts = new Vector3[(rings + 1) * around];
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float radius = Mathf.Lerp(near, far, t);
                float envelope = Mathf.SmoothStep(0f, 1f, t / 0.5f) * Mathf.SmoothStep(0f, 1f, (1f - t) / 0.3f);
                for (int a = 0; a < around; a++)
                {
                    float angle = a * Mathf.PI * 2f / around;
                    float x = Mathf.Sin(angle) * radius, z = Mathf.Cos(angle) * radius;
                    verts[r * around + a] = new Vector3(x, -170f + envelope * (40f + Mathf.Pow(Ridged(x, z), 1.5f) * 340f), z);
                }
            }

            var tris = new int[rings * around * 6];
            int i = 0;
            for (int r = 0; r < rings; r++)
            {
                for (int a = 0; a < around; a++)
                {
                    int p = r * around + a, q = r * around + (a + 1) % around;
                    int u = p + around, v = q + around;
                    // Angle runs clockwise seen from above, so this order faces up.
                    tris[i++] = p; tris[i++] = u; tris[i++] = q;
                    tris[i++] = q; tris[i++] = u; tris[i++] = v;
                }
            }
            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.vertices = verts;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
