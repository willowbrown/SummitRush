using System.Collections.Generic;
using UnityEngine;

namespace SummitRush
{
    public class CourseSpec
    {
        public string Name;
        public string Blurb;
        public float Length;
        public float Grade;       // metres of drop per metre travelled
        public float HalfWidth;   // groomed piste half width
        public float Winding;     // sideways swing of the piste
        public float GateSpacing;
        public float GateWidth;
        public float Swing = 1f;  // how far gates sit from the middle, as a share of the green run
        public int JumpEvery;     // one kicker after this many gates
        public float Gold, Silver, Bronze;
        public int Seed;
        public Color Accent;

        private static bool _eased;

        /// <summary>Relaxes every run for touch play.</summary>
        public static void Ease()
        {
            if (_eased) return;
            _eased = true;
            foreach (CourseSpec c in All)
            {
                c.GateWidth += 3f;
                c.Swing *= 0.8f;
                c.Gold = c.EasyGold;
                c.Silver = c.EasyGold * 1.08f;
                c.Bronze = c.EasyGold * 1.3f;
            }
        }

        public float EasyGold;

        public static readonly CourseSpec[] All =
        {
            new CourseSpec { Name = "Bunny Ridge", Blurb = "Green run: wide, gentle, forgiving", Length = 1100f, Grade = 0.25f, HalfWidth = 19f, Winding = 7f,
                GateSpacing = 36f, GateWidth = 8f, JumpEvery = 7, Gold = 42.3f, EasyGold = 47f, Silver = 45f, Bronze = 54f, Seed = 11, Accent = new Color(0.2f, 0.75f, 0.35f) },
            new CourseSpec { Name = "Blue Glacier", Blurb = "Blue run: faster, with tighter gates", Length = 1500f, Grade = 0.32f, HalfWidth = 16f, Winding = 11f,
                GateSpacing = 36f, GateWidth = 6.5f, Swing = 0.85f, JumpEvery = 6, Gold = 48.2f, EasyGold = 54f, Silver = 51.5f, Bronze = 62f, Seed = 27, Accent = new Color(0.2f, 0.5f, 0.95f) },
            new CourseSpec { Name = "Widow's Chute", Blurb = "Black run: steep, narrow, fast", Length = 1900f, Grade = 0.42f, HalfWidth = 13f, Winding = 13f,
                GateSpacing = 41f, GateWidth = 6.5f, Swing = 0.75f, JumpEvery = 8, Gold = 53.5f, EasyGold = 62f, Silver = 58f, Bronze = 72f, Seed = 63, Accent = new Color(0.12f, 0.12f, 0.14f) },
        };
    }

    public class Gate
    {
        public float X, Z, HalfWidth;
        public bool Resolved, Passed;
        public GameObject Visual;
    }

    public struct Obstacle
    {
        public float X, Z, Radius, Height;
    }

    public struct Kicker
    {
        public float X, Z, HalfWidth;
    }

    /// <summary>One run down the mountain: terrain shape, gates, jumps and scenery.</summary>
    public class Course
    {
        public const int TreeLayer = 8;
        private int _planted;
        private const float Margin = 34f;   // snow drawn beyond the piste on each side
        private const float RunOut = 140f;  // snow past the finish line

        public readonly CourseSpec Spec;
        public readonly List<Gate> Gates = new List<Gate>();
        public readonly List<Kicker> Kickers = new List<Kicker>();
        private readonly Dictionary<int, List<Obstacle>> _obstacles = new Dictionary<int, List<Obstacle>>();
        private readonly Transform _root;
        private System.Random _rng;

        public Course(CourseSpec spec, Transform root)
        {
            Spec = spec;
            _root = root;
            _rng = new System.Random(spec.Seed);
            PlaceGates();
            BuildTerrain();
            BuildGateVisuals();
            BuildKickers();
            ScatterScenery();
            BuildArch(28f, "Start", new Color(0.15f, 0.65f, 0.3f));
            BuildArch(spec.Length, "Finish", new Color(0.9f, 0.15f, 0.15f));
            BuildLift();
        }

        private float Rand(float min, float max)
        {
            return min + (float)_rng.NextDouble() * (max - min);
        }

        public float CenterX(float z)
        {
            float ease = Mathf.Clamp01((z - 20f) / 120f);
            return ease * Spec.Winding * (Mathf.Sin(z * 0.0115f + Spec.Seed) * 0.75f + Mathf.Sin(z * 0.027f) * 0.25f);
        }

        public float Height(float x, float z)
        {
            float y = -z * Spec.Grade;
            if (z > Spec.Length) y += (z - Spec.Length) * Spec.Grade * 0.8f; // flatten into the run-out
            float off = Mathf.Abs(x - CenterX(z)) - Spec.HalfWidth;
            if (off > 0f) y += Mathf.Min(off * off * 0.025f, 14f) + Mathf.PerlinNoise(x * 0.11f, z * 0.11f) * Mathf.Min(off * 0.25f, 2f);
            y += (Mathf.PerlinNoise(x * 0.07f + 40f, z * 0.07f) - 0.5f) * 0.7f;
            return y;
        }

        public Vector3 OnSnow(float x, float z)
        {
            return new Vector3(x, Height(x, z), z);
        }

        private void PlaceGates()
        {
            float side = 1f;
            float z = 70f;
            while (z < Spec.Length - 40f)
            {
                side = -side;
                float x = CenterX(z) + side * Rand(2.5f, 5.5f) * Spec.Swing;
                AddGate(x, z);
                if (Gates.Count % Spec.JumpEvery == 0 && z + 62f < Spec.Length - 40f)
                {
                    // The kicker and the gate after its landing sit straight ahead,
                    // because a skier in the air can barely steer.
                    Kickers.Add(new Kicker { X = x, Z = z + 14f, HalfWidth = 2.6f });
                    z += 62f;
                    float reach = Spec.HalfWidth - 4f;
                    float landing = Mathf.Clamp(x, CenterX(z) - reach, CenterX(z) + reach);
                    AddGate(landing, z);
                    side = landing >= CenterX(z) ? 1f : -1f;
                    z += 34f; // room to recover after a long flight
                }
                z += Spec.GateSpacing;
            }
        }

        private void AddGate(float x, float z)
        {
            Gates.Add(new Gate { X = x, Z = z, HalfWidth = Spec.GateWidth * 0.5f });
        }

        private void BuildTerrain()
        {
            const float step = 2f;
            const float chunk = 100f;
            var groomed = new Color(0.9f, 0.93f, 0.985f);
            var powder = new Color(0.955f, 0.965f, 0.99f);
            var material = new Material(Resources.Load<Shader>("Terrain"));
            float reach = Spec.HalfWidth + Margin + Spec.Winding;
            int columns = Mathf.CeilToInt(reach * 2f / step) + 1;
            int rows = Mathf.RoundToInt(chunk / step) + 1;

            for (float z0 = -40f; z0 < Spec.Length + RunOut; z0 += chunk)
            {
                var verts = new Vector3[columns * rows];
                var normals = new Vector3[columns * rows];
                var colors = new Color[columns * rows];
                var tris = new int[(columns - 1) * (rows - 1) * 6];
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < columns; c++)
                    {
                        float x = -reach + c * step, z = z0 + r * step;
                        int i = r * columns + c;
                        verts[i] = OnSnow(x, z);
                        // Normals come from the height function, so chunks join without a seam.
                        normals[i] = new Vector3(Height(x - 1f, z) - Height(x + 1f, z), 2f, Height(x, z - 1f) - Height(x, z + 1f)).normalized;
                        float on = Mathf.Clamp01((Spec.HalfWidth - Mathf.Abs(x - CenterX(z))) * 0.5f + 0.5f);
                        Color col = Color.Lerp(powder, groomed, on);
                        col.a = on;
                        colors[i] = col;
                    }
                }
                int t = 0;
                for (int r = 0; r < rows - 1; r++)
                {
                    for (int c = 0; c < columns - 1; c++)
                    {
                        int a = r * columns + c, b = a + columns;
                        tris[t++] = a; tris[t++] = b; tris[t++] = b + 1;
                        tris[t++] = a; tris[t++] = b + 1; tris[t++] = a + 1;
                    }
                }
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.vertices = verts;
                mesh.normals = normals;
                mesh.colors = colors;
                var tangents = new Vector4[verts.Length];
                for (int i = 0; i < tangents.Length; i++) tangents[i] = new Vector4(1f, 0f, 0f, -1f);
                mesh.tangents = tangents;
                mesh.triangles = tris;
                mesh.RecalculateBounds();
                MeshKit.Spawn("Snow", mesh, _root, Vector3.zero, material);
            }
        }

        private void BuildGateVisuals()
        {
            Mesh red = GatePole(new Color(0.9f, 0.1f, 0.12f));
            Mesh blue = GatePole(new Color(0.08f, 0.3f, 0.9f));
            for (int i = 0; i < Gates.Count; i++)
            {
                Gate g = Gates[i];
                Mesh mesh = i % 2 == 0 ? red : blue;
                g.Visual = new GameObject("Gate " + (i + 1));
                g.Visual.transform.SetParent(_root, false);
                MeshKit.Spawn("Left", mesh, g.Visual.transform, OnSnow(g.X - g.HalfWidth, g.Z));
                GameObject right = MeshKit.Spawn("Right", mesh, g.Visual.transform, OnSnow(g.X + g.HalfWidth, g.Z));
                right.transform.localScale = new Vector3(-1f, 1f, 1f);
            }
        }

        private static Mesh GatePole(Color color)
        {
            var kit = new MeshKit();
            kit.Box(new Vector3(0f, 1f, 0f), new Vector3(0.12f, 2f, 0.12f), color);
            kit.Box(new Vector3(-0.5f, 1.65f, 0f), new Vector3(0.9f, 0.6f, 0.05f), color);
            kit.Box(new Vector3(-0.5f, 1.65f, 0f), new Vector3(0.5f, 0.12f, 0.07f), Color.white);
            return kit.ToMesh();
        }

        private void BuildKickers()
        {
            foreach (Kicker k in Kickers)
            {
                var kit = new MeshKit();
                float w = k.HalfWidth;
                var snow = new Color(0.82f, 0.88f, 1f);
                var edge = new Color(1f, 0.5f, 0.1f);
                Vector3 bl = OnSnow(k.X - w, k.Z - 3.5f), br = OnSnow(k.X + w, k.Z - 3.5f);
                Vector3 tl = OnSnow(k.X - w, k.Z) + Vector3.up * 1.1f, tr = OnSnow(k.X + w, k.Z) + Vector3.up * 1.1f;
                Vector3 fl = OnSnow(k.X - w, k.Z), fr = OnSnow(k.X + w, k.Z);
                kit.Quad(bl, br, tr, tl, snow, Vector3.up);
                kit.Quad(fl, fr, tr, tl, edge, Vector3.forward);
                kit.Tri(bl, fl, tl, snow * 0.85f, Vector3.left);
                kit.Tri(br, fr, tr, snow * 0.85f, Vector3.right);
                kit.Beam(tl, tr, 0.18f, edge);
                kit.Spawn("Jump", _root, Vector3.zero);
            }
        }

        private void ScatterScenery()
        {
            var trees = new Mesh[7];
            for (int i = 0; i < trees.Length; i++) trees[i] = Forest.Spruce(100 + i, 0.15f + i * 0.11f);
            var boulders = new[] { Scenery.Boulder(1), Scenery.Boulder(2), Scenery.Boulder(3) };

            float startCabin = 26f, finishCabin = Spec.Length + 22f;
            BuildChalet(startCabin);
            BuildChalet(finishCabin);

            // Forest along both banks: a thick back row, clumps nearer the piste.
            for (float z = -30f; z < Spec.Length + RunOut - 10f; z += 3f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    bool cabinSide = side < 0 && (Mathf.Abs(z - startCabin) < 11f || Mathf.Abs(z - finishCabin) < 11f);
                    if (cabinSide) continue;
                    float off = Spec.HalfWidth + Rand(9f, Margin - 3f);
                    Place(trees[_rng.Next(trees.Length)], CenterX(z) + side * off, z + Rand(-1.5f, 1.5f), Rand(0.8f, 1.55f), 0.55f, 5f);
                    // Noise leaves gaps, so the edge of the wood is ragged.
                    float clump = Mathf.PerlinNoise(z * 0.045f, side * 7.3f + Spec.Seed);
                    if (_rng.NextDouble() < clump * 1.2f - 0.15f)
                    {
                        off = Spec.HalfWidth + Rand(2.2f, 10f);
                        Place(trees[_rng.Next(trees.Length)], CenterX(z) + side * off, z + Rand(-1.5f, 1.5f), Rand(0.35f, 1.15f), 0.55f, 4f);
                    }
                    if (_rng.NextDouble() < 0.07)
                    {
                        off = Spec.HalfWidth + Rand(3f, 16f);
                        Place(boulders[_rng.Next(boulders.Length)], CenterX(z) + side * off, z, Rand(0.7f, 2.6f), 0.85f, 0.9f);
                    }
                }
            }

            // Piste-edge markers. They are thin poles you can ski through.
            Mesh marker = Scenery.Marker();
            for (float z = 10f; z < Spec.Length; z += 14f)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    MeshKit.Spawn("Marker", marker, _root, OnSnow(CenterX(z) + side * (Spec.HalfWidth + 0.6f), z));
                }
            }
        }

        private void BuildChalet(float z)
        {
            float x = CenterX(z) - Spec.HalfWidth - 8f;
            float floor = Mathf.Max(Height(x, z - 3.5f), Height(x, z + 3.5f));
            MeshKit.Spawn("Chalet", Scenery.Chalet(), _root, new Vector3(x, floor, z));
            for (float dz = -2f; dz <= 2f; dz += 2f) AddObstacle(x, z + dz, 3.1f, 8f);
        }

        private static Material _rock;

        private static Material Rock
        {
            get
            {
                if (_rock == null) _rock = new Material(Resources.Load<Shader>("Rock")) { enableInstancing = true };
                return _rock;
            }
        }

        private void Place(Mesh mesh, float x, float z, float scale, float radius, float height)
        {
            bool tree = mesh.subMeshCount > 1;
            // Phones get a thinner wood.
            if (tree && Application.isMobilePlatform && ++_planted % 2 == 0) return;
            GameObject go = MeshKit.Spawn("Scenery", mesh, _root, OnSnow(x, z) + Vector3.down * 0.15f);
            var surface = go.GetComponent<MeshRenderer>();
            if (tree) { surface.sharedMaterials = Forest.Materials; go.layer = TreeLayer; }
            else surface.sharedMaterial = Rock;
            go.transform.localScale = new Vector3(scale, scale * Rand(0.9f, 1.12f), scale);
            go.transform.localRotation = Quaternion.Euler(Rand(-3f, 3f), Rand(0f, 360f), Rand(-3f, 3f));
            AddObstacle(x, z, radius * scale, height * scale);
        }

        private void AddObstacle(float x, float z, float radius, float height)
        {
            int cell = Mathf.FloorToInt(z / 10f);
            List<Obstacle> list;
            if (!_obstacles.TryGetValue(cell, out list)) _obstacles[cell] = list = new List<Obstacle>();
            list.Add(new Obstacle { X = x, Z = z, Radius = radius, Height = height });
        }

        /// <summary>True if a skier at this spot, this far above the snow, is inside an obstacle.</summary>
        public bool Hits(Vector3 position, float airHeight)
        {
            int cell = Mathf.FloorToInt(position.z / 10f);
            for (int c = cell - 1; c <= cell + 1; c++)
            {
                List<Obstacle> list;
                if (!_obstacles.TryGetValue(c, out list)) continue;
                foreach (Obstacle o in list)
                {
                    float dx = position.x - o.X, dz = position.z - o.Z, r = o.Radius + 0.35f;
                    if (airHeight < o.Height && dx * dx + dz * dz < r * r) return true;
                }
            }
            return false;
        }

        private void BuildArch(float z, string name, Color color)
        {
            var kit = new MeshKit();
            float c = CenterX(z), w = 9f;
            float top = Mathf.Max(Height(c - w, z), Height(c + w, z)) + 5.5f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 foot = OnSnow(c + side * w, z);
                kit.Beam(foot, new Vector3(foot.x, top, z), 0.5f, color);
            }
            for (int i = 0; i < 18; i++)
            {
                for (int row = 0; row < 2; row++)
                {
                    Color col = (i + row) % 2 == 0 ? color : Color.white;
                    kit.Box(new Vector3(c - w + 0.5f + i, top - row * 0.6f, z), new Vector3(1f, 0.6f, 0.3f), col);
                }
            }
            kit.Spawn(name, _root, Vector3.zero);
        }

        private void BuildLift()
        {
            var steel = new Color(0.42f, 0.45f, 0.5f);
            var cable = new Color(0.16f, 0.17f, 0.2f);
            var seat = new Color(0.75f, 0.16f, 0.12f);
            var concrete = new Color(0.55f, 0.55f, 0.56f);
            var kit = new MeshKit();
            var previous = Vector3.zero;
            int index = 0;
            for (float z = 0f; z < Spec.Length + 60f; z += 55f, index++)
            {
                float x = Spec.Winding + Spec.HalfWidth + 12f;
                Vector3 foot = OnSnow(x, z);
                Vector3 head = foot + Vector3.up * 13f;
                kit.Box(foot, new Vector3(1.4f, 1.2f, 1.4f), concrete);
                kit.Beam(foot, foot + Vector3.up * 6.5f, 0.6f, steel);
                kit.Beam(foot + Vector3.up * 6.4f, head, 0.42f, steel);
                kit.Box(head, new Vector3(4f, 0.34f, 0.45f), steel);
                kit.Box(head + Vector3.up * 0.3f, new Vector3(3.6f, 0.08f, 1.1f), new Color(0.93f, 0.95f, 0.99f));
                for (int side = -1; side <= 1; side += 2)
                {
                    kit.Box(head + new Vector3(side * 1.7f, -0.28f, 0f), new Vector3(0.22f, 0.3f, 1.5f), cable);
                    if (index == 0) continue;
                    Vector3 from = previous + new Vector3(side * 1.7f, -0.45f, 0f), to = head + new Vector3(side * 1.7f, -0.45f, 0f);
                    kit.Beam(from, to, 0.07f, cable);
                    Vector3 hang = Vector3.Lerp(from, to, side < 0 ? 0.3f : 0.7f);
                    kit.Beam(hang, hang + Vector3.down * 2.5f, 0.09f, steel);
                    Vector3 chair = hang + Vector3.down * 2.5f;
                    kit.Box(chair, new Vector3(1.9f, 0.08f, 0.08f), steel);
                    for (int end = -1; end <= 1; end += 2)
                    {
                        Vector3 arm = chair + new Vector3(end * 0.92f, 0f, 0f);
                        kit.Beam(arm, arm + Vector3.down * 0.9f, 0.07f, steel);
                        kit.Beam(arm + Vector3.down * 0.55f, arm + new Vector3(0f, -0.55f, 0.55f), 0.05f, steel);
                    }
                    kit.Box(chair + new Vector3(0f, -0.92f, 0.22f), new Vector3(1.85f, 0.1f, 0.55f), seat);
                    kit.Box(chair + new Vector3(0f, -0.52f, -0.06f), new Vector3(1.85f, 0.55f, 0.08f), seat);
                    kit.Beam(chair + new Vector3(-0.92f, -0.55f, 0.55f), chair + new Vector3(0.92f, -0.55f, 0.55f), 0.05f, steel);
                }
                previous = head;
            }
            kit.Spawn("Chairlift", _root, Vector3.zero);
        }
    }
}
