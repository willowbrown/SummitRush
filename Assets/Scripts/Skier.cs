using UnityEngine;

namespace SummitRush
{
    public struct SkierInput
    {
        public float Steer;   // -1 left .. 1 right
        public bool Tuck;
        public bool Brake;
        public bool Jump;
    }

    /// <summary>Ski physics and the skier model. Heading 0 points straight down the fall line.</summary>
    public class Skier
    {
        private const float Gravity = 9.81f;
        private const float CrashTime = 1.5f;
        private const float Grip = 32f;   // sideways acceleration the edges can hold, m/s^2

        public Vector3 Position;
        public float Heading;   // where the skis point, degrees from the fall line
        public float Travel;    // where the skier is actually moving
        public bool Easy;        // touch play: turns build and stop more calmly, skids cost less
        public float Edge;      // -1 .. 1, builds up as the skier rolls onto the edges
        public float Slip;      // degrees between Heading and Travel: how much is skidding
        private float _turnRate;
        public float TurnRate { get { return _turnRate; } }
        public float Speed;
        public bool Airborne;
        public float AirTime;
        public float LastAirTime;
        public float Lean;
        public int Crashes;
        public bool Landed;   // set for the step in which a jump ends
        public bool OffKicker; // the current or last jump started on a kicker
        public bool Crashed;  // set for the step in which a crash starts

        private float _verticalSpeed;
        private float _crashTimer;
        private float _safeTimer;
        private float _tuckPose, _brakePose, _airPose, _compress, _turnPose, _time;

        private readonly Transform _root, _body;
        private readonly SkierModel _model;

        public bool Down { get { return _crashTimer > 0f; } }
        public Transform Root { get { return _root; } }

        public Skier(Transform parent)
        {
            _root = new GameObject("Skier").transform;
            _root.SetParent(parent, false);
            _body = new GameObject("Body").transform;
            _body.SetParent(_root, false);

            _model = new SkierModel(_body);
        }

        public void Reset(Course course)
        {
            Position = course.OnSnow(0f, 0f);
            Heading = Travel = Edge = Slip = _turnRate = 0f;
            Speed = 0f;
            Airborne = false;
            AirTime = LastAirTime = Lean = _crashTimer = _safeTimer = _verticalSpeed = 0f;
            _tuckPose = _brakePose = _airPose = _compress = _turnPose = 0f;
            Crashes = 0;
            Pose(course);
        }

        public void Step(Course course, SkierInput input, float dt)
        {
            Landed = false;
            Crashed = false;
            _safeTimer = Mathf.Max(0f, _safeTimer - dt);

            if (_crashTimer > 0f)
            {
                _crashTimer -= dt;
                Speed = Mathf.MoveTowards(Speed, 0f, 20f * dt);
                Advance(course, dt);
                Position.y = course.Height(Position.x, Position.z);
                if (_crashTimer <= 0f)
                {
                    _crashTimer = 0f;
                    _safeTimer = 2.2f;
                    Heading = Travel = Edge = Slip = _turnRate = 0f;
                    Speed = 3f;
                }
                return;
            }

            float previousZ = Position.z;
            float previousGround = course.Height(Position.x, Position.z);

            if (!Airborne)
            {
                Turn(input, dt);

                float slope = course.Spec.Grade / Mathf.Sqrt(1f + course.Spec.Grade * course.Spec.Grade);
                if (Position.z > course.Spec.Length) slope = 0f;
                float accel = Gravity * slope * Mathf.Cos(Travel * Mathf.Deg2Rad);
                float drag = (input.Tuck ? 0.0019f : 0.0032f) * Speed * Speed;
                // A clean carve costs little; skis dragged sideways scrub off speed.
                float friction = 0.3f + Mathf.Abs(Edge) * Speed * 0.012f;
                friction += Mathf.Sin(Slip * Mathf.Deg2Rad) * (3f + Speed * 0.1f) * (Easy ? 0.5f : 1f);
                if (input.Brake) friction += 7f;
                if (Position.z > course.Spec.Length) friction += 9f;
                if (Mathf.Abs(Position.x - course.CenterX(Position.z)) > course.Spec.HalfWidth) friction += 1.5f + Speed * 0.12f;
                Speed = Mathf.Max(0f, Speed + (accel - drag - friction) * dt);
            }
            else
            {
                // In the air the skis can be twisted a little, but momentum carries straight on.
                Heading = Mathf.Clamp(Heading + input.Steer * 30f * dt, -100f, 100f);
                Edge = Mathf.MoveTowards(Edge, 0f, 4f * dt);
                Slip = 0f;
                _turnRate = 0f;
            }

            Advance(course, dt);
            float ground = course.Height(Position.x, Position.z);

            if (Airborne)
            {
                AirTime += dt;
                _verticalSpeed -= Gravity * dt;
                Position.y += _verticalSpeed * dt;
                if (Position.y <= ground)
                {
                    Position.y = ground;
                    Airborne = false;
                    Landed = true;
                    LastAirTime = AirTime;
                }
            }
            else
            {
                Position.y = ground;
                float boost = 0f;
                foreach (Kicker k in course.Kickers)
                {
                    if (previousZ < k.Z && Position.z >= k.Z && Mathf.Abs(Position.x - k.X) < k.HalfWidth && Speed > 5f)
                    {
                        boost = 2.5f + Speed * 0.14f;
                        Position.y += 1.1f;
                    }
                }
                OffKicker = boost > 0f;
                if (boost <= 0f && input.Jump) boost = 3.6f;
                if (boost > 0f)
                {
                    Airborne = true;
                    AirTime = 0f;
                    _verticalSpeed = (ground - previousGround) / Mathf.Max(dt, 0.0001f) + boost;
                }
            }

            if (_safeTimer <= 0f && Speed > 2f && course.Hits(Position, Position.y - ground))
            {
                _crashTimer = CrashTime;
                Crashes++;
                Crashed = true;
                Airborne = false;
                Position.y = ground;
                Speed = Mathf.Min(Speed * 0.25f, 5f);
            }
        }

        /// <summary>Rolls onto the edges, pivots the skis, then lets the edges drag the path round.</summary>
        private void Turn(SkierInput input, float dt)
        {
            // Changing edges takes a moment, so a turn starts and ends progressively.
            float rate = Mathf.Abs(input.Steer) > Mathf.Abs(Edge) && input.Steer * Edge >= 0f ? 4.5f : 7f;
            if (Easy) rate = Mathf.Abs(input.Steer) > Mathf.Abs(Edge) && input.Steer * Edge >= 0f ? 3f : 8f;
            Edge = Mathf.MoveTowards(Edge, input.Steer, rate * dt);

            // Slow skis pivot freely. Fast ones are limited by the forces the legs can hold.
            float speed = Mathf.Max(Speed, 1f);
            float held = Grip / speed * Mathf.Rad2Deg;
            float pivot = Mathf.Min(115f, held * 1.12f);
            if (input.Tuck) pivot *= 0.55f;
            if (input.Brake) pivot = Mathf.Min(115f, pivot * 1.35f);
            float before = Heading;
            Heading = Mathf.Clamp(Heading + Edge * pivot * dt, -100f, 100f);
            _turnRate = (Heading - before) / dt;

            if (Speed < 2.5f)
            {
                Travel = Heading;
            }
            else
            {
                float gap = Heading - Travel;
                float follow = Mathf.Min(Mathf.Abs(gap) * 12f, held) * dt;
                Travel = Mathf.MoveTowards(Travel, Heading, follow);
                Travel = Mathf.Clamp(Travel, Heading - 40f, Heading + 40f);
            }
            Slip = Mathf.Abs(Heading - Travel);
        }

        private void Advance(Course course, float dt)
        {
            float rad = Travel * Mathf.Deg2Rad;
            Position.x += Mathf.Sin(rad) * Speed * dt;
            Position.z = Mathf.Max(0f, Position.z + Mathf.Cos(rad) * Speed * dt);
            float limit = course.Spec.HalfWidth + 14f;
            float center = course.CenterX(Position.z);
            Position.x = Mathf.Clamp(Position.x, center - limit, center + limit);
        }

        public void Animate(Course course, SkierInput input, float dt)
        {
            float cornering = Speed * _turnRate * Mathf.Deg2Rad;
            float targetLean = Airborne || Down ? 0f : Mathf.Clamp(-Mathf.Atan(cornering / Gravity) * Mathf.Rad2Deg * 0.65f, -42f, 42f);
            Lean = Mathf.Lerp(Lean, targetLean, 1f - Mathf.Exp(-8f * dt));
            bool up = !Down;
            _tuckPose = Mathf.MoveTowards(_tuckPose, input.Tuck && !input.Brake && !Airborne && up ? 1f : 0f, 4f * dt);
            _brakePose = Mathf.MoveTowards(_brakePose, input.Brake && !Airborne && up ? 1f : 0f, 4f * dt);
            _airPose = Mathf.MoveTowards(_airPose, Airborne && up ? 1f : 0f, 6f * dt);
            _turnPose = Mathf.Lerp(_turnPose, Airborne || Down ? 0f : Edge * Mathf.Clamp01(Speed / 14f), 1f - Mathf.Exp(-8f * dt));
            if (Landed) _compress = 1f;
            _compress = Mathf.MoveTowards(_compress, 0f, 2.5f * dt);
            _time += dt;
            Pose(course);
        }

        private void Pose(Course course)
        {
            float ahead = course.Height(Position.x, Position.z + 1f) - course.Height(Position.x, Position.z - 1f);
            float pitch = -Mathf.Atan(ahead * 0.5f * Mathf.Cos(Heading * Mathf.Deg2Rad)) * Mathf.Rad2Deg;
            _root.position = Position;
            _root.rotation = Quaternion.Euler(0f, Heading, 0f) * Quaternion.Euler(Airborne ? pitch * 0.4f : pitch, 0f, 0f);

            if (Down)
            {
                float t = 1f - _crashTimer / CrashTime;
                _body.localRotation = Quaternion.Euler(Mathf.Min(t * 3f, 1f) * 80f, t * 360f, 20f);
                _body.localPosition = new Vector3(0f, 0.35f + Mathf.Sin(t * Mathf.PI) * 0.6f, 0f);
            }
            else
            {
                _body.localRotation = Quaternion.Euler(0f, 0f, Lean);
                _body.localPosition = Vector3.zero;
            }
            // Blink while recovering from a crash.
            bool visible = _safeTimer <= 0f || Mathf.Repeat(_safeTimer * 8f, 1f) > 0.35f;
            if (_body.gameObject.activeSelf != visible) _body.gameObject.SetActive(visible);

            // Knees absorb small bumps at speed.
            float rattle = Airborne || Down ? 0f : (Mathf.PerlinNoise(_time * 7f, 0.5f) - 0.5f) * Mathf.Clamp01(Speed / 25f) * 0.22f;
            _model.Apply(new SkierPose
            {
                Tuck = _tuckPose,
                Brake = _brakePose,
                Air = _airPose,
                Compress = Mathf.Clamp(_compress + rattle, -0.15f, 1f),
                Turn = _turnPose,
                Flail = Down ? 1f : 0f,
                Time = _time,
            });
        }
    }
}
