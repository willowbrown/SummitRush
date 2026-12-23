using System.Collections.Generic;
using UnityEngine;

namespace SummitRush
{
    /// <summary>What the body is doing. Each value runs from 0 to 1 unless noted.</summary>
    public struct SkierPose
    {
        public float Tuck, Brake, Air, Compress;
        public float Turn;   // -1 carving left .. 1 carving right
        public float Flail;  // 0 unless crashing
        public float Time;
    }

    /// <summary>
    /// A rounded human figure with hips, knees, ankles, shoulders, elbows and wrists.
    /// Feet and hands are placed first; two-bone IK then finds the knees and elbows.
    /// </summary>
    public class SkierModel
    {
        private const float Thigh = 0.44f, Shin = 0.43f;
        private const float UpperArm = 0.31f, Forearm = 0.29f;
        private const float PoleLength = 1.15f;

        private static readonly Color Jacket = new Color(0.86f, 0.1f, 0.09f);
        private static readonly Color JacketDark = new Color(0.55f, 0.05f, 0.07f);
        private static readonly Color Pants = new Color(0.1f, 0.13f, 0.24f);
        private static readonly Color Skin = new Color(0.93f, 0.7f, 0.55f);
        private static readonly Color Lip = new Color(0.72f, 0.38f, 0.36f);
        private static readonly Color Glove = new Color(0.07f, 0.07f, 0.09f);
        private static readonly Color Boot = new Color(0.14f, 0.15f, 0.19f);
        private static readonly Color Gold = new Color(1f, 0.76f, 0.08f);
        private static readonly Color White = new Color(0.95f, 0.96f, 0.98f);
        private static readonly Color Metal = new Color(0.62f, 0.65f, 0.72f);

        private class Limb
        {
            public Transform Thigh, Shin, Knee, Foot, Ski, Upper, Fore, Elbow, Hand, Pole;
        }

        private readonly Limb[] _limbs = new Limb[2];
        private readonly Transform _pelvis, _torso, _head;

        public SkierModel(Transform body)
        {
            _pelvis = Part(body, "Pelvis", Ellipsoid(new Vector3(0.165f, 0.12f, 0.125f), Pants));
            _torso = Part(body, "Torso", Torso());
            _head = Part(body, "Head", Head());

            Mesh thigh = Segment(Thigh, Pants, 0.096f, 0.094f, 0.07f);
            Mesh shin = Segment(Shin, Pants, 0.07f, 0.078f, 0.056f);
            Mesh knee = Ellipsoid(Vector3.one * 0.073f, Pants);
            Mesh upper = Segment(UpperArm, Jacket, 0.072f, 0.064f, 0.054f);
            Mesh fore = Segment(Forearm, Jacket, 0.056f, 0.055f, 0.038f);
            Mesh elbow = Ellipsoid(Vector3.one * 0.057f, Jacket);
            Mesh hand = Hand();
            Mesh boot = BootMesh();
            Mesh ski = Ski();
            Mesh pole = Pole();

            for (int i = 0; i < 2; i++)
            {
                string s = i == 0 ? "Left " : "Right ";
                _limbs[i] = new Limb
                {
                    Thigh = Part(body, s + "thigh", thigh),
                    Shin = Part(body, s + "shin", shin),
                    Knee = Part(body, s + "knee", knee),
                    Foot = Part(body, s + "boot", boot),
                    Ski = Part(body, s + "ski", ski),
                    Upper = Part(body, s + "upper arm", upper),
                    Fore = Part(body, s + "forearm", fore),
                    Elbow = Part(body, s + "elbow", elbow),
                    Hand = Part(body, s + "hand", hand),
                    Pole = Part(body, s + "pole", pole),
                };
            }
        }

        public void Apply(SkierPose p)
        {
            float turn = Mathf.Abs(p.Turn);
            float flail = p.Flail > 0f ? 1f : 0f;

            // Hips sink for a tuck or a landing and shift towards the inside of a turn.
            float hipY = Mathf.Lerp(1.02f, 0.66f, p.Tuck);
            hipY = Mathf.Lerp(hipY, 0.92f, p.Brake);
            hipY = Mathf.Lerp(hipY, 0.86f, p.Air);
            hipY -= p.Compress * 0.22f + turn * 0.09f;
            var hips = new Vector3(p.Turn * 0.07f, hipY, Mathf.Lerp(-0.07f, -0.2f, p.Tuck) - p.Brake * 0.06f);

            float bend = Mathf.Lerp(26f, 74f, p.Tuck);
            bend = Mathf.Lerp(bend, 20f, p.Brake);
            bend = Mathf.Lerp(bend, 42f, p.Air) + p.Compress * 14f;
            // The upper body stays more upright than the legs in a turn (angulation).
            Quaternion chest = Quaternion.Euler(bend, p.Turn * 9f, p.Turn * 14f + Mathf.Sin(p.Time * 17f) * 20f * flail);

            _pelvis.localPosition = hips;
            _pelvis.localRotation = Quaternion.Euler(bend * 0.4f, 0f, 0f);
            _torso.localPosition = hips;
            _torso.localRotation = chest;
            _head.localPosition = hips + chest * new Vector3(0f, 0.572f, 0f);
            _head.localRotation = Quaternion.Euler(Mathf.Lerp(4f, -6f, p.Tuck), p.Turn * 14f, p.Turn * 5f);

            for (int i = 0; i < 2; i++)
            {
                Limb limb = _limbs[i];
                float side = i == 0 ? -1f : 1f;
                float inside = Mathf.Clamp01(side * p.Turn);
                float wave = Mathf.Sin(p.Time * 13f + i * 2.6f) * flail;

                // Leg: the inside ski rides higher and slightly ahead in a turn.
                float stance = Mathf.Lerp(0.17f, 0.34f, p.Brake) + 0.18f * flail;
                var footBase = new Vector3(side * stance, inside * 0.11f + p.Air * 0.12f + Mathf.Max(0f, wave) * 0.35f, inside * 0.1f + wave * 0.3f);
                Quaternion footTurn = Quaternion.Euler(p.Air * 8f, -side * p.Brake * 15f, -side * p.Brake * 7f);
                limb.Ski.localPosition = footBase;
                limb.Ski.localRotation = footTurn;
                limb.Foot.localPosition = footBase;
                limb.Foot.localRotation = footTurn;

                Vector3 hip = hips + new Vector3(side * 0.105f, -0.02f, 0f);
                Vector3 ankle = footBase + new Vector3(0f, 0.24f, -0.02f);
                var kneePoint = new Vector3(p.Turn * 0.55f - side * p.Brake * 0.35f + side * 0.08f, 0f, 1f);
                Vector3 knee, foot;
                Solve(hip, ankle, Thigh, Shin, kneePoint, out knee, out foot);
                Span(limb.Thigh, hip, knee);
                Span(limb.Shin, knee, foot);
                limb.Knee.localPosition = knee;

                // Arm: choose where the hand should be, then find the elbow.
                Vector3 shoulder = hips + chest * new Vector3(side * 0.215f, 0.47f, 0f);
                var hand = new Vector3(side * 0.39f, hipY + 0.08f, 0.4f);
                hand = Vector3.Lerp(hand, new Vector3(side * 0.075f, 0.76f, 0.6f), p.Tuck);
                hand = Vector3.Lerp(hand, new Vector3(side * 0.47f, 1.02f, 0.42f), p.Brake);
                hand = Vector3.Lerp(hand, new Vector3(side * 0.6f, hipY + 0.34f, 0.22f), p.Air);
                // Outside hand reaches across and forward to drive the turn.
                hand += new Vector3(p.Turn * 0.1f, inside * -0.08f, (turn - inside) * 0.1f);
                if (flail > 0f) hand = shoulder + new Vector3(side * (0.4f + wave * 0.1f), wave * 0.45f, 0.1f - wave * 0.3f);

                var elbowPoint = new Vector3(side, Mathf.Lerp(-0.55f, -1f, p.Tuck), -0.6f);
                Vector3 elbow, wrist;
                Solve(shoulder, hand, UpperArm, Forearm, elbowPoint, out elbow, out wrist);
                Span(limb.Upper, shoulder, elbow);
                Span(limb.Fore, elbow, wrist);
                limb.Elbow.localPosition = elbow;
                limb.Hand.localPosition = wrist;
                limb.Hand.localRotation = Quaternion.FromToRotation(Vector3.up, (wrist - elbow).normalized);

                var poleAim = new Vector3(side * 0.14f, -0.72f, -0.66f);
                poleAim = Vector3.Lerp(poleAim, new Vector3(side * 0.17f, -0.2f, -1f), p.Tuck);
                poleAim = Vector3.Lerp(poleAim, new Vector3(side * 0.3f, -0.55f, -0.75f), p.Air);
                if (flail > 0f) poleAim = new Vector3(side * 0.6f, wave, -0.5f);
                limb.Pole.localPosition = wrist;
                limb.Pole.localRotation = Quaternion.FromToRotation(Vector3.up, poleAim.normalized);
            }
        }

        /// <summary>Two-bone IK. The middle joint bends towards <paramref name="towards"/>.</summary>
        private static void Solve(Vector3 root, Vector3 target, float first, float second, Vector3 towards, out Vector3 joint, out Vector3 end)
        {
            Vector3 line = target - root;
            float reach = Mathf.Clamp(line.magnitude, Mathf.Abs(first - second) + 0.02f, first + second - 0.002f);
            Vector3 dir = line.normalized;
            float along = (first * first - second * second + reach * reach) / (2f * reach);
            float out_ = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Vector3 side = Vector3.ProjectOnPlane(towards, dir).normalized;
            joint = root + dir * along + side * out_;
            end = root + dir * reach;
        }

        private static void Span(Transform part, Vector3 from, Vector3 to)
        {
            part.localPosition = from;
            part.localRotation = Quaternion.FromToRotation(Vector3.up, (to - from).normalized);
        }

        private static Transform Part(Transform parent, string name, Mesh mesh)
        {
            return MeshKit.Spawn(name, mesh, parent, Vector3.zero).transform;
        }

        // ---- smooth meshes ------------------------------------------------

        private class Shape
        {
            private readonly List<Vector3> _verts = new List<Vector3>();
            private readonly List<Color> _colors = new List<Color>();
            private readonly List<int> _tris = new List<int>();
            private const int Sides = 16;

            /// <summary>Stacks elliptical rings (y, half width, half depth) into a smooth solid.</summary>
            public void Loft(Vector3 origin, Quaternion turn, Vector3[] rings, Color[] colors)
            {
                int start = _verts.Count;
                for (int r = 0; r < rings.Length; r++)
                {
                    for (int s = 0; s < Sides; s++)
                    {
                        float a = s * Mathf.PI * 2f / Sides;
                        _verts.Add(origin + turn * new Vector3(Mathf.Cos(a) * rings[r].y, rings[r].x, Mathf.Sin(a) * rings[r].z));
                        _colors.Add(colors[Mathf.Min(r, colors.Length - 1)]);
                    }
                }
                for (int r = 0; r < rings.Length - 1; r++)
                {
                    for (int s = 0; s < Sides; s++)
                    {
                        int a = start + r * Sides + s, b = start + r * Sides + (s + 1) % Sides;
                        int c = a + Sides, d = b + Sides;
                        _tris.AddRange(new[] { a, c, b, b, c, d });
                    }
                }
            }

            public void Ball(Vector3 center, Vector3 radius, Color color, Quaternion turn)
            {
                const int count = 11;
                var rings = new Vector3[count];
                for (int i = 0; i < count; i++)
                {
                    float a = Mathf.PI * (i / (count - 1f) - 0.5f);
                    float c = Mathf.Max(0f, Mathf.Cos(a));
                    rings[i] = new Vector3(Mathf.Sin(a) * radius.y, c * radius.x, c * radius.z);
                }
                Loft(center, turn, rings, new[] { color });
            }

            public void Ball(Vector3 center, Vector3 radius, Color color)
            {
                Ball(center, radius, color, Quaternion.identity);
            }

            public void Tube(Vector3 from, Vector3 to, float r0, float r1, Color color)
            {
                float length = (to - from).magnitude;
                var rings = new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, r0, r0), new Vector3(length, r1, r1), new Vector3(length, 0f, 0f) };
                Loft(from, Quaternion.FromToRotation(Vector3.up, to - from), rings, new[] { color });
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh();
                mesh.SetVertices(_verts);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_tris, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        private static Mesh Ellipsoid(Vector3 radius, Color color)
        {
            var shape = new Shape();
            shape.Ball(Vector3.zero, radius, color);
            return shape.ToMesh();
        }

        /// <summary>A limb bone along +Y: rounded ends and a muscle bulge near the top.</summary>
        private static Mesh Segment(float length, Color color, float top, float muscle, float end)
        {
            var shape = new Shape();
            var rings = new[]
            {
                new Vector3(-top * 0.7f, 0f, 0f), new Vector3(-top * 0.45f, top * 0.75f, top * 0.75f), new Vector3(0f, top, top),
                new Vector3(length * 0.3f, muscle, muscle), new Vector3(length * 0.7f, (muscle + end) * 0.5f, (muscle + end) * 0.5f),
                new Vector3(length, end, end), new Vector3(length + end * 0.45f, end * 0.75f, end * 0.75f), new Vector3(length + end * 0.7f, 0f, 0f),
            };
            shape.Loft(Vector3.zero, Quaternion.identity, rings, new[] { color });
            return shape.ToMesh();
        }

        private static Mesh Torso()
        {
            var shape = new Shape();
            // (height, half width, half depth) from the belt to the collar.
            var rings = new[]
            {
                new Vector3(-0.01f, 0f, 0f), new Vector3(0f, 0.15f, 0.11f), new Vector3(0.05f, 0.15f, 0.11f),
                new Vector3(0.05f, 0.142f, 0.102f), new Vector3(0.16f, 0.138f, 0.098f), new Vector3(0.28f, 0.172f, 0.118f),
                new Vector3(0.33f, 0.185f, 0.124f), new Vector3(0.33f, 0.185f, 0.124f), new Vector3(0.4f, 0.2f, 0.128f),
                new Vector3(0.4f, 0.2f, 0.128f), new Vector3(0.48f, 0.215f, 0.112f), new Vector3(0.53f, 0.165f, 0.092f),
                new Vector3(0.57f, 0.072f, 0.07f), new Vector3(0.6f, 0f, 0f),
            };
            var colors = new[]
            {
                Glove, Glove, Glove, Jacket, Jacket, Jacket, Jacket, White, White, Jacket, Jacket, Jacket, JacketDark, JacketDark,
            };
            shape.Loft(Vector3.zero, Quaternion.identity, rings, colors);
            // Shoulders.
            shape.Ball(new Vector3(-0.19f, 0.47f, 0f), Vector3.one * 0.082f, Jacket);
            shape.Ball(new Vector3(0.19f, 0.47f, 0f), Vector3.one * 0.082f, Jacket);
            // Racing bib with a number on the back.
            shape.Ball(new Vector3(0f, 0.3f, -0.1f), new Vector3(0.11f, 0.11f, 0.028f), White);
            shape.Tube(new Vector3(0.01f, 0.24f, -0.13f), new Vector3(0.01f, 0.37f, -0.138f), 0.014f, 0.014f, Pants);
            shape.Tube(new Vector3(0.01f, 0.37f, -0.138f), new Vector3(-0.035f, 0.33f, -0.135f), 0.013f, 0.013f, Pants);
            return shape.ToMesh();
        }

        /// <summary>Origin is the base of the neck.</summary>
        private static Mesh Head()
        {
            var shape = new Shape();
            var hair = new Color(0.27f, 0.16f, 0.08f);
            shape.Tube(new Vector3(0f, -0.05f, 0f), new Vector3(0f, 0.09f, 0.012f), 0.068f, 0.061f, Skin);
            shape.Ball(new Vector3(0f, 0.155f, 0.02f), new Vector3(0.092f, 0.117f, 0.1f), Skin);
            shape.Ball(new Vector3(0f, 0.095f, 0.055f), new Vector3(0.058f, 0.045f, 0.055f), Skin); // jaw
            shape.Ball(new Vector3(0f, 0.138f, 0.12f), new Vector3(0.017f, 0.028f, 0.022f), Skin);  // nose
            shape.Ball(new Vector3(0f, 0.094f, 0.107f), new Vector3(0.027f, 0.008f, 0.008f), Lip);
            shape.Ball(new Vector3(-0.092f, 0.15f, 0.005f), new Vector3(0.015f, 0.027f, 0.019f), Skin);
            shape.Ball(new Vector3(0.092f, 0.15f, 0.005f), new Vector3(0.015f, 0.027f, 0.019f), Skin);
            shape.Ball(new Vector3(0f, 0.14f, -0.035f), new Vector3(0.087f, 0.085f, 0.075f), hair);
            // Goggles and strap.
            shape.Ball(new Vector3(0f, 0.176f, 0.092f), new Vector3(0.083f, 0.036f, 0.034f), Glove);
            shape.Ball(new Vector3(0f, 0.176f, 0.11f), new Vector3(0.068f, 0.025f, 0.022f), new Color(1f, 0.55f, 0.08f));
            shape.Ball(new Vector3(0f, 0.18f, 0.005f), new Vector3(0.108f, 0.016f, 0.112f), Glove);
            // Helmet.
            shape.Ball(new Vector3(0f, 0.234f, -0.004f), new Vector3(0.116f, 0.092f, 0.126f), Jacket);
            shape.Ball(new Vector3(0f, 0.243f, -0.006f), new Vector3(0.028f, 0.09f, 0.128f), White);
            return shape.ToMesh();
        }

        /// <summary>A glove whose wrist is at the origin, fingers towards +Y.</summary>
        private static Mesh Hand()
        {
            var shape = new Shape();
            shape.Tube(new Vector3(0f, -0.04f, 0f), new Vector3(0f, 0.015f, 0f), 0.046f, 0.044f, Glove);
            shape.Ball(new Vector3(0f, 0.045f, 0f), new Vector3(0.043f, 0.056f, 0.045f), Glove);
            shape.Ball(new Vector3(0f, 0.04f, 0.042f), new Vector3(0.019f, 0.035f, 0.019f), Glove);
            return shape.ToMesh();
        }

        /// <summary>Origin is the snow under the foot.</summary>
        private static Mesh BootMesh()
        {
            var shape = new Shape();
            shape.Ball(new Vector3(0f, 0.15f, 0.045f), new Vector3(0.076f, 0.066f, 0.155f), Boot);
            shape.Tube(new Vector3(0f, 0.13f, -0.025f), new Vector3(0f, 0.34f, 0.005f), 0.072f, 0.067f, Boot);
            shape.Tube(new Vector3(0f, 0.29f, -0.002f), new Vector3(0f, 0.325f, 0.003f), 0.075f, 0.075f, White);
            shape.Tube(new Vector3(0f, 0.21f, -0.013f), new Vector3(0f, 0.23f, -0.01f), 0.078f, 0.078f, Metal);
            shape.Tube(new Vector3(0f, 0.09f, -0.09f), new Vector3(0f, 0.09f, 0.17f), 0.035f, 0.035f, Glove); // binding
            return shape.ToMesh();
        }

        private static Mesh Ski()
        {
            var kit = new MeshKit();
            kit.Box(new Vector3(0f, 0.05f, 0.1f), new Vector3(0.11f, 0.035f, 1.6f), Gold);
            kit.Box(new Vector3(0f, 0.085f, 0.975f), new Vector3(0.1f, 0.028f, 0.19f), Gold, Quaternion.Euler(-22f, 0f, 0f));
            kit.Box(new Vector3(0f, 0.07f, 0.35f), new Vector3(0.112f, 0.008f, 0.45f), Glove);
            return kit.ToMesh();
        }

        /// <summary>Grip at the origin, shaft running along +Y to the tip.</summary>
        private static Mesh Pole()
        {
            var shape = new Shape();
            shape.Tube(new Vector3(0f, -0.11f, 0f), new Vector3(0f, 0.08f, 0f), 0.022f, 0.022f, Gold);
            shape.Tube(Vector3.zero, new Vector3(0f, PoleLength, 0f), 0.011f, 0.007f, Metal);
            shape.Ball(new Vector3(0f, PoleLength - 0.09f, 0f), new Vector3(0.05f, 0.009f, 0.05f), Glove);
            return shape.ToMesh();
        }
    }
}
