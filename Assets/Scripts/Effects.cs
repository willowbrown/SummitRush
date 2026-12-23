using UnityEngine;

namespace SummitRush
{
    /// <summary>Snow spray, ski tracks, snowfall, the far mountains and all sound.</summary>
    public class Effects
    {
        private readonly ParticleSystem _spray, _snowfall;
        private readonly TrailRenderer[] _tracks = new TrailRenderer[2];
        private readonly Transform _mountains;
        private readonly AudioSource _wind, _oneShot;
        private readonly AudioClip _good, _bad, _beep, _go, _thud;

        public Effects(Transform parent)
        {
            _spray = Particles(parent, "Spray", 900, 0.09f, 0.6f, 1.4f);
            _snowfall = Particles(parent, "Snowfall", 1500, 0.09f, 5f, 0.05f);
            var shape = _snowfall.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(50f, 1f, 60f);
            var main = _snowfall.main;
            main.startSpeed = 0f;
            var fall = _snowfall.velocityOverLifetime;
            fall.enabled = true;
            fall.space = ParticleSystemSimulationSpace.World;
            fall.x = 0.6f;
            fall.y = -3f;
            fall.z = 0f;
            var emission = _snowfall.emission;
            emission.rateOverTime = 260f;
            _snowfall.Play();

            var trackMaterial = new Material(MeshKit.Lit);
            trackMaterial.color = new Color(0.72f, 0.79f, 0.93f);
            for (int i = 0; i < 2; i++)
            {
                var go = new GameObject("Track");
                go.transform.SetParent(parent, false);
                TrailRenderer t = go.AddComponent<TrailRenderer>();
                t.sharedMaterial = trackMaterial;
                t.time = 4f;
                t.widthMultiplier = 0.12f;
                t.minVertexDistance = 0.4f;
                t.alignment = LineAlignment.TransformZ;
                t.startColor = t.endColor = Color.white;
                t.generateLightingData = true;
                go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                _tracks[i] = t;
            }

            _mountains = BuildMountains(parent);

            var audio = new GameObject("Audio");
            audio.transform.SetParent(parent, false);
            _wind = audio.AddComponent<AudioSource>();
            _wind.clip = Noise(2f);
            _wind.loop = true;
            _wind.volume = 0f;
            _wind.Play();
            _oneShot = audio.AddComponent<AudioSource>();
            _good = Tone(880f, 0.12f, 1.5f);
            _bad = Tone(180f, 0.3f, 0.8f);
            _beep = Tone(520f, 0.18f, 1f);
            _go = Tone(1040f, 0.5f, 1f);
            _thud = Noise(0.35f);
        }

        private static ParticleSystem Particles(Transform parent, string name, int max, float size, float life, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.maxParticles = max;
            main.startSize = size;
            main.startLifetime = life;
            main.startSpeed = 3f;
            main.gravityModifier = gravity * 0.5f;
            main.startColor = Color.white;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            var shape = ps.shape;
            shape.enabled = false;
            var material = new Material(Resources.Load<Shader>("Flake"));
            go.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
            return ps;
        }

        private static Transform BuildMountains(Transform parent)
        {
            var root = new GameObject("Mountains").transform;
            root.SetParent(parent, false);
            MeshKit.Spawn("Range", Scenery.MountainRange(), root, Vector3.zero, MeshKit.Backdrop);
            return root;
        }

        public void Follow(Vector3 camera)
        {
            _mountains.position = camera;
            _snowfall.transform.position = camera + new Vector3(0f, 9f, 22f);
        }

        public void UpdateSkier(Skier skier, SkierInput input, float dt, bool active)
        {
            bool onSnow = active && !skier.Airborne && skier.Speed > 3f;
            float amount = onSnow ? (Mathf.Abs(skier.Edge) * 14f + skier.Slip * 2.2f + (input.Brake ? 30f : 0f) + (skier.Down ? 30f : 0f) + 2f) * skier.Speed * 0.08f : 0f;
            _spray.transform.position = skier.Position + Vector3.up * 0.15f;
            _carry += amount * dt;
            while (_carry >= 1f)
            {
                _carry -= 1f;
                var p = new ParticleSystem.EmitParams();
                p.position = skier.Position + new Vector3(Random.Range(-0.4f, 0.4f), 0.1f, Random.Range(-0.6f, 0.2f));
                p.velocity = skier.Root.right * (skier.Edge * -3f + Random.Range(-1.5f, 1.5f)) + Vector3.up * Random.Range(0.5f, 2.5f)
                    + skier.Root.forward * skier.Speed * 0.35f;
                _spray.Emit(p, 1);
            }

            for (int i = 0; i < 2; i++)
            {
                _tracks[i].transform.position = skier.Root.TransformPoint(new Vector3(i == 0 ? -0.22f : 0.22f, 0.06f, -0.4f));
                _tracks[i].emitting = active && !skier.Airborne;
            }

            float loud = active ? Mathf.Clamp01(skier.Speed / 38f) : 0f;
            _wind.volume = Mathf.Lerp(_wind.volume, 0.04f + loud * 0.45f + (onSnow ? Mathf.Clamp01(skier.Slip / 30f) * 0.3f : 0f), 1f - Mathf.Exp(-4f * dt));
            _wind.pitch = 0.6f + loud * 0.9f;
        }

        private float _carry;

        public void ClearTrails()
        {
            _spray.Clear();
            foreach (TrailRenderer t in _tracks) t.Clear();
        }

        public void Good() { _oneShot.PlayOneShot(_good, 0.35f); }
        public void Bad() { _oneShot.PlayOneShot(_bad, 0.45f); }
        public void Beep() { _oneShot.PlayOneShot(_beep, 0.4f); }
        public void Go() { _oneShot.PlayOneShot(_go, 0.45f); }
        public void Thud() { _oneShot.PlayOneShot(_thud, 0.8f); }

        private static AudioClip Tone(float frequency, float seconds, float sweep)
        {
            const int rate = 44100;
            var data = new float[(int)(rate * seconds)];
            float phase = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / data.Length;
                phase += frequency * Mathf.Lerp(1f, sweep, t) / rate;
                data[i] = Mathf.Sin(phase * Mathf.PI * 2f) * (1f - t) * Mathf.Min(1f, i / 200f);
            }
            AudioClip clip = AudioClip.Create("Tone", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip Noise(float seconds)
        {
            const int rate = 44100;
            var data = new float[(int)(rate * seconds)];
            var rng = new System.Random(3);
            float low = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                low += ((float)rng.NextDouble() * 2f - 1f - low) * 0.08f;
                data[i] = low * 2.2f;
                if (seconds < 1f) data[i] *= 1f - (float)i / data.Length;
            }
            AudioClip clip = AudioClip.Create("Noise", data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
