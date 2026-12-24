using UnityEngine;

namespace SummitRush
{
    /// <summary>Game flow, camera, input and on-screen display. The only component in the scene.</summary>
    public partial class Game : MonoBehaviour
    {
        private enum State { Title, Countdown, Racing, Paused, Finished }

        private const float MissPenalty = 2f;
        private const float MaxStep = 1f / 60f;

        private State _state = State.Title;
        private int _courseIndex;
        private Course _course;
        private GameObject _courseRoot;
        private Skier _skier;
        private Effects _effects;
        private Camera _camera;

        private SkierInput _input;
        private bool _jumpQueued;
        private float _clock, _penalty, _bonus, _countdown, _finishedFor;
        private int _nextGate, _passed, _missed, _lastBeep;
        private float _topSpeed;
        private bool _newBest;
        private string _flash = "";
        private float _flashTime;
        private Color _flashColor;

        private float Total { get { return Mathf.Max(0f, _clock + _penalty - _bonus); } }

        private void Awake()
        {
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            QualitySettings.shadowDistance = 90f;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.antiAliasing = 4;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            QualitySettings.shadowCascades = 4;

            Color sky = Scenery.Horizon;
            RenderSettings.skybox = new Material(Resources.Load<Shader>("Sky"));
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = sky;
            RenderSettings.fogStartDistance = 90f;
            RenderSettings.fogEndDistance = 480f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.47f, 0.57f, 0.76f);

            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.84f);
            sun.intensity = 1.15f;
            sun.shadowStrength = 0.85f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(33f, -52f, 0f);
            Shader.SetGlobalVector("_SunDir", -sun.transform.forward);
            Shader.SetGlobalColor("_HazeColor", Scenery.Horizon.linear);

            _camera = new GameObject("Camera").AddComponent<Camera>();
            _camera.tag = "MainCamera";
            _camera.clearFlags = CameraClearFlags.Skybox;
            _camera.backgroundColor = sky;
            _camera.farClipPlane = 1400f;
            _camera.gameObject.AddComponent<AudioListener>();
            _camera.allowHDR = true;
            _camera.gameObject.AddComponent<PostEffects>();

            _skier = new Skier(transform);
            _effects = new Effects(transform);
            _touchUi = Application.isMobilePlatform || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-touch") >= 0;
            if (Application.isMobilePlatform) UseMobileSettings();
            if (Application.isMobilePlatform || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-easy") >= 0)
            {
                CourseSpec.Ease();
                _skier.Easy = true;
            }
            LoadCourse(0);
            StartSelfTestIfRequested();
            StartPadTestIfRequested();
            LoadBinds();
        }

        // Phones have far less graphics power: fewer pixels, shorter shadows, nearer trees.
        private void UseMobileSettings()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            if (Screen.height > 720) Screen.SetResolution(Screen.width * 720 / Screen.height, 720, true);
            Shader.EnableKeyword("SR_MOBILE");
            QualitySettings.shadows = ShadowQuality.HardOnly;
            QualitySettings.shadowDistance = 32f;
            QualitySettings.shadowResolution = ShadowResolution.Medium;
            QualitySettings.shadowCascades = 1;
            QualitySettings.antiAliasing = 0;
            // The finishing pass costs too much here, so light the scene a little softer instead.
            _camera.allowHDR = false;
            _camera.GetComponent<PostEffects>().enabled = false;
            GameObject.Find("Sun").GetComponent<Light>().intensity = 0.95f;
            var distances = new float[32];
            distances[Course.TreeLayer] = 240f;
            _camera.layerCullDistances = distances;
        }

        private void LoadCourse(int index)
        {
            _courseIndex = index;
            if (_courseRoot != null) Destroy(_courseRoot);
            _courseRoot = new GameObject("Course");
            _course = new Course(CourseSpec.All[index], _courseRoot.transform);
            ResetRun();
        }

        private void ResetRun()
        {
            _skier.Reset(_course);
            _effects.ClearTrails();
            _clock = _penalty = _bonus = _topSpeed = _finishedFor = 0f;
            _nextGate = _passed = _missed = 0;
            _flashTime = 0f;
            _newBest = false;
            _input = new SkierInput();
            foreach (Gate g in _course.Gates)
            {
                g.Resolved = g.Passed = false;
                g.Visual.SetActive(true);
            }
            SnapCamera();
        }

        private void StartRace()
        {
            ResetRun();
            _state = State.Countdown;
            _countdown = 3f;
            _lastBeep = 4;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!SelfTesting)
            {
                HandleKeys();
                RememberTriggers();
            }

            switch (_state)
            {
                case State.Countdown:
                    _countdown -= dt;
                    int second = Mathf.CeilToInt(_countdown);
                    if (second != _lastBeep && second > 0)
                    {
                        _lastBeep = second;
                        _effects.Beep();
                    }
                    if (_countdown <= 0f)
                    {
                        _state = State.Racing;
                        _skier.Speed = 4f;
                        _effects.Go();
                        Flash("GO!", Color.green);
                    }
                    break;
                case State.Racing:
                    Simulate(dt);
                    break;
                case State.Finished:
                    _finishedFor += dt;
                    SimulateRunOut(dt);
                    break;
            }

            if (_state != State.Paused)
            {
                _skier.Animate(_course, _input, dt);
                _effects.UpdateSkier(_skier, _input, dt, _state == State.Racing || _state == State.Finished);
                _flashTime -= dt;
            }
        }

        private void LateUpdate()
        {
            UpdateCamera(Time.deltaTime);
            _effects.Follow(_camera.transform.position);
        }

        private void HandleKeys()
        {
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.JoystickButton7) || PadDown(PadMenu);
            bool back = Input.GetKeyDown(KeyCode.Escape);

            switch (_state)
            {
                case State.Title:
                    if (_padSetup) { HandlePadSetup(); break; }
                    if (!_touchUi && (PadDown(PadY) || Input.GetKeyDown(KeyCode.C))) { OpenPadSetup(); break; }
                    for (int i = 0; i < CourseSpec.All.Length; i++)
                    {
                        if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) LoadCourse(i);
                    }
                    if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) LoadCourse((_courseIndex + 2) % 3);
                    if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) LoadCourse((_courseIndex + 1) % 3);
                    ChooseRunWithPad();
                    if (confirm || PadDown(PadA) || Input.GetKeyDown(KeyCode.Space)) StartRace();
                    else if (back || PadDown(PadView)) Application.Quit();
                    break;
                case State.Paused:
                    if (back || confirm || PadDown(PadA) || PadDown(PadB) || Pressed(_binds[ActPause])) Resume();
                    else if (Input.GetKeyDown(KeyCode.R) || PadDown(PadX)) { Resume(); StartRace(); }
                    else if (Input.GetKeyDown(KeyCode.Q) || PadDown(PadY)) { Resume(); ToTitle(); }
                    break;
                case State.Finished:
                    if (_finishedFor < 0.8f) break;
                    if (Input.GetKeyDown(KeyCode.R) || PadDown(PadA)) StartRace();
                    else if (confirm || back || PadDown(PadB)) ToTitle();
                    break;
                default:
                    if (back || Pressed(_binds[ActPause]))
                    {
                        Pause();
                        return;
                    }
                    if (Input.GetKeyDown(KeyCode.R)) { StartRace(); return; }
                    ReadRacingInput();
                    break;
            }
        }

        private void ReadRacingInput()
        {
            float steer = _padTesting ? PadAxis("Horizontal") : Input.GetAxisRaw("Horizontal");
            float vertical = Input.GetAxisRaw("Vertical");
            _input.Steer = Mathf.Abs(steer) < 0.15f ? 0f : Mathf.Clamp(steer, -1f, 1f);
            _input.Tuck = vertical > 0.4f;
            _input.Brake = vertical < -0.4f;
            if (Input.GetKeyDown(KeyCode.Space)) _jumpQueued = true;
            ReadPad();
            ReadTouch();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && _state == State.Racing && !SelfTesting && !_padTesting) Pause();
        }

        private void Pause()
        {
            _state = State.Paused;
            Time.timeScale = 0f;
            AudioListener.pause = true;
        }

        private void Resume()
        {
            _state = _countdown > 0f ? State.Countdown : State.Racing;
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        private void ToTitle()
        {
            _state = State.Title;
            ResetRun();
        }

        private void Simulate(float dt)
        {
            while (dt > 0f && _state == State.Racing)
            {
                float step = Mathf.Min(dt, MaxStep);
                dt -= step;
                if (SelfTesting) _input = _handsOff ? new SkierInput() : AutoPilot();
                _input.Jump = _jumpQueued;
                _jumpQueued = false;

                float previousZ = _skier.Position.z;
                float previousX = _skier.Position.x;
                SkierInput input = _input;
                // Touch play: the skier helps aim at the next gate, and the arrows nudge that line.
                if (_skier.Easy)
                {
                    float help = AutoPilot().Steer;
                    input.Steer = input.Steer == 0f ? help * 0.8f : Mathf.Lerp(help, input.Steer, 0.7f);
                }
                _skier.Step(_course, input, step);
                _clock += step;
                _topSpeed = Mathf.Max(_topSpeed, _skier.Speed);

                if (_skier.Crashed)
                {
                    _effects.Thud();
                    Flash("WIPEOUT!", new Color(1f, 0.4f, 0.2f));
                }
                if (_skier.Landed && _skier.OffKicker && _skier.LastAirTime > 0.6f)
                {
                    float reward = Mathf.Round(_skier.LastAirTime * 5f) / 10f;
                    _bonus += reward;
                    _effects.Good();
                    Flash(string.Format("BIG AIR  -{0:0.0}s", reward), new Color(0.3f, 0.9f, 1f));
                }
                CheckGates(previousX, previousZ);
                if (_skier.Position.z >= _course.Spec.Length) Finish();
            }
        }

        private void CheckGates(float previousX, float previousZ)
        {
            while (_nextGate < _course.Gates.Count && _skier.Position.z >= _course.Gates[_nextGate].Z)
            {
                Gate g = _course.Gates[_nextGate++];
                float x = Mathf.Lerp(previousX, _skier.Position.x, Mathf.InverseLerp(previousZ, _skier.Position.z, g.Z));
                g.Resolved = true;
                g.Passed = Mathf.Abs(x - g.X) <= g.HalfWidth + 0.15f;
                if (g.Passed)
                {
                    _passed++;
                    _effects.Good();
                    g.Visual.SetActive(false);
                }
                else
                {
                    _missed++;
                    _penalty += MissPenalty;
                    _effects.Bad();
                    Flash(string.Format("GATE MISSED  +{0:0}s", MissPenalty), new Color(1f, 0.3f, 0.3f));
                }
            }
        }

        private void SimulateRunOut(float dt)
        {
            _input = new SkierInput { Brake = _finishedFor > 0.6f };
            while (dt > 0f)
            {
                float step = Mathf.Min(dt, MaxStep);
                dt -= step;
                SkierInput input = _input;
                // Touch play: the skier helps aim at the next gate, and the arrows nudge that line.
                if (_skier.Easy)
                {
                    float help = AutoPilot().Steer;
                    input.Steer = input.Steer == 0f ? help * 0.8f : Mathf.Lerp(help, input.Steer, 0.7f);
                }
                _skier.Step(_course, input, step);
            }
        }

        private void Finish()
        {
            _state = State.Finished;
            _finishedFor = 0f;
            float best = BestTime(_courseIndex);
            _newBest = best <= 0f || Total < best;
            if (_newBest && !SelfTesting)
            {
                PlayerPrefs.SetFloat("best2-" + _courseIndex, Total);
                PlayerPrefs.Save();
            }
            _effects.Go();
        }

        private static float BestTime(int course)
        {
            return PlayerPrefs.GetFloat("best2-" + course, 0f);
        }

        private void Flash(string text, Color color)
        {
            _flash = text;
            _flashColor = color;
            _flashTime = 1.4f;
        }

        // ---- camera -------------------------------------------------------

        private Vector3 CameraTarget()
        {
            Vector3 p = _skier.Position;
            float back = _state == State.Title ? 9f : 6.5f;
            var target = new Vector3(p.x - Mathf.Sin(_skier.Travel * Mathf.Deg2Rad) * 2f, 0f, p.z - back);
            float ground = _course.Height(target.x, target.z);
            target.y = Mathf.Max(ground + 1.5f, p.y + 3f + back * _course.Spec.Grade * 0.55f);
            return target;
        }

        private Vector3 LookPoint()
        {
            Vector3 p = _skier.Position;
            return new Vector3(p.x, p.y + 0.8f - 9f * _course.Spec.Grade * 0.6f, p.z + 9f);
        }

        private void SnapCamera()
        {
            _camera.transform.position = CameraTarget();
            _camera.transform.LookAt(LookPoint());
            _camera.fieldOfView = 62f;
        }

        private void UpdateCamera(float dt)
        {
            if (_state == State.Paused || _portrait) return;
            Vector3 target = CameraTarget();
            Vector3 now = _camera.transform.position;
            float side = 1f - Mathf.Exp(-6f * dt);
            // Follow tightly down the slope so speed never leaves the skier behind.
            _camera.transform.position = new Vector3(Mathf.Lerp(now.x, target.x, side), Mathf.Lerp(now.y, target.y, 1f - Mathf.Exp(-14f * dt)), target.z);
            _camera.transform.LookAt(LookPoint());
            _camera.fieldOfView = Mathf.Lerp(_camera.fieldOfView, 62f + Mathf.Clamp01(_skier.Speed / 40f) * 18f, 1f - Mathf.Exp(-3f * dt));
        }
    }
}
