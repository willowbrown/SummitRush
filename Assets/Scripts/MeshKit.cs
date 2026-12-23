using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SummitRush
{
    /// <summary>Builds flat-shaded, vertex-coloured low-poly meshes in code.</summary>
    public class MeshKit
    {
        private readonly List<Vector3> _verts = new List<Vector3>();
        private readonly List<Color> _colors = new List<Color>();
        private readonly List<int> _tris = new List<int>();

        private static Material _lit;
        private static Material _backdrop;

        public static Material Lit
        {
            get
            {
                if (_lit == null)
                {
                    _lit = new Material(Resources.Load<Shader>("Snow")) { enableInstancing = true };
                }
                return _lit;
            }
        }

        public static Material Backdrop
        {
            get
            {
                if (_backdrop == null) _backdrop = new Material(Resources.Load<Shader>("Mountain"));
                return _backdrop;
            }
        }

        /// <summary>Adds a triangle, wound so that it faces the <paramref name="outward"/> direction.</summary>
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 outward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f)
            {
                Vector3 t = b;
                b = c;
                c = t;
            }

            int i = _verts.Count;
            _verts.Add(a);
            _verts.Add(b);
            _verts.Add(c);
            _colors.Add(color);
            _colors.Add(color);
            _colors.Add(color);
            _tris.Add(i);
            _tris.Add(i + 1);
            _tris.Add(i + 2);
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 outward)
        {
            Tri(a, b, c, color, outward);
            Tri(a, c, d, color, outward);
        }

        public void Box(Vector3 center, Vector3 size, Color color, Quaternion rotation)
        {
            Vector3 h = size * 0.5f;
            var p = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -h.x : h.x, (i & 2) == 0 ? -h.y : h.y, (i & 4) == 0 ? -h.z : h.z);
                p[i] = center + rotation * corner;
            }

            Quad(p[0], p[1], p[3], p[2], color, rotation * Vector3.back);
            Quad(p[4], p[5], p[7], p[6], color, rotation * Vector3.forward);
            Quad(p[0], p[2], p[6], p[4], color, rotation * Vector3.left);
            Quad(p[1], p[3], p[7], p[5], color, rotation * Vector3.right);
            Quad(p[0], p[1], p[5], p[4], color, rotation * Vector3.down);
            Quad(p[2], p[3], p[7], p[6], color, rotation * Vector3.up);
        }

        public void Box(Vector3 center, Vector3 size, Color color)
        {
            Box(center, size, color, Quaternion.identity);
        }

        /// <summary>A thin square beam from one point to another.</summary>
        public void Beam(Vector3 from, Vector3 to, float thickness, Color color)
        {
            Vector3 d = to - from;
            Box((from + to) * 0.5f, new Vector3(thickness, thickness, d.magnitude), color, Quaternion.LookRotation(d.normalized));
        }

        public void Cone(Vector3 baseCenter, float radius, float height, int sides, Color color, float twist = 0f)
        {
            Vector3 tip = baseCenter + Vector3.up * height;
            for (int i = 0; i < sides; i++)
            {
                float a0 = twist + i * Mathf.PI * 2f / sides;
                float a1 = twist + (i + 1) * Mathf.PI * 2f / sides;
                Vector3 p0 = baseCenter + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * radius;
                Vector3 p1 = baseCenter + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * radius;
                Vector3 mid = (p0 + p1) * 0.5f - baseCenter;
                Tri(p0, p1, tip, color, mid + Vector3.up * radius * 0.5f);
                Tri(p0, p1, baseCenter, color * 0.7f, Vector3.down);
            }
        }

        public Mesh ToMesh()
        {
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(_verts);
            mesh.SetColors(_colors);
            mesh.SetTriangles(_tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        public static GameObject Spawn(string name, Mesh mesh, Transform parent, Vector3 position, Material material = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = material != null ? material : Lit;
            return go;
        }

        public GameObject Spawn(string name, Transform parent, Vector3 position)
        {
            return Spawn(name, ToMesh(), parent, position);
        }
    }
}
