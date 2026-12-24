using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace SummitRush
{
    // Xbox controller support for the PC game (Windows button and axis numbering).
    public partial class Game
    {
        private const int PadA = 0, PadB = 1, PadX = 2, PadY = 3, PadLB = 4, PadRB = 5, PadView = 6, PadMenu = 7;

        private int _padChoosing;                       // direction held on the title screen
        private bool _padTesting;
        private int _fakeButton = -1;                   // used by -padtest in place of a real controller
        private readonly Dictionary<string, float> _fakeAxes = new Dictionary<string, float>();

        private bool PadDown(int button)
        {
            if (Application.isMobilePlatform) return false;
            if (_padTesting) return _fakeButton == button;
            return Input.GetKeyDown(KeyCode.JoystickButton0 + button);
        }

        private float PadAxis(string name)
        {
            if (Application.isMobilePlatform) return 0f;
            if (_padTesting) { float v; return _fakeAxes.TryGetValue(name, out v) ? v : 0f; }
            return Input.GetAxisRaw(name);
        }

        /// <summary>Left or right on the stick, D-pad or bumpers moves one run at a time.</summary>
        private void ChooseRunWithPad()
        {
            float x = PadAxis("PadDX");
            bool keys = Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D);
            if (Mathf.Abs(x) < 0.5f && !keys) x = PadAxis("Horizontal");
            int direction = Mathf.Abs(x) < 0.5f ? 0 : x > 0f ? 1 : -1;
            int step = direction != _padChoosing ? direction : 0;
            _padChoosing = direction;
            if (PadDown(PadLB)) step = -1;
            if (PadDown(PadRB)) step = 1;
            int count = CourseSpec.All.Length;
            if (step != 0) LoadCourse((_courseIndex + step + count) % count);
        }

        /// <summary>Stick or D-pad steers; the other buttons are whatever the setup page says.</summary>
        private void ReadPad()
        {
            float x = PadAxis("PadDX"), y = PadAxis("PadDY");
            if (Mathf.Abs(x) > 0.5f) _input.Steer = Mathf.Sign(x);
            if (y > 0.5f || Held(_binds[ActTuck])) _input.Tuck = true;
            if (y < -0.5f || Held(_binds[ActBrake])) _input.Brake = true;
            if (Pressed(_binds[ActJump])) _jumpQueued = true;
        }

        // "SummitRush.exe -padtest <folder>" presses pretend controller buttons and writes what happened.
        private void StartPadTestIfRequested()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-padtest");
            if (i < 0 || i + 1 >= args.Length) return;
            Directory.CreateDirectory(args[i + 1]);
            Application.runInBackground = true;
            _padTesting = true;
            StartCoroutine(PadTest(Path.Combine(args[i + 1], "padtest.txt")));
        }

        private IEnumerator Press(int button)
        {
            _fakeButton = button;
            yield return null;
            _fakeButton = -1;
            yield return null;
        }

        private IEnumerator Push(string axis, float value)
        {
            _fakeAxes.Clear();
            if (axis != null) _fakeAxes[axis] = value;
            yield return null;
            yield return null;
        }

        private IEnumerator PadTest(string report)
        {
            var lines = new List<string>();
            int failed = 0;
            System.Action<string, bool> check = (name, ok) => { lines.Add((ok ? "pass  " : "FAIL  ") + name); if (!ok) failed++; };
            yield return null;

            yield return Push("PadDX", 1f);
            check("D-pad right chooses the next run", _courseIndex == 1);
            yield return null;
            check("holding it moves only once", _courseIndex == 1);
            yield return Push(null, 0f);
            yield return Push("Horizontal", -1f);
            check("stick left chooses the previous run", _courseIndex == 0);
            yield return Push(null, 0f);
            yield return Press(PadRB);
            check("RB chooses the next run", _courseIndex == 1);
            yield return Press(PadLB);
            check("LB chooses the previous run", _courseIndex == 0);

            yield return Press(PadA);
            check("A starts the race", _state == State.Countdown);
            yield return new WaitForSeconds(3.3f);
            check("race is under way", _state == State.Racing);
            yield return Push("Horizontal", 1f);
            check("stick steers", _input.Steer > 0.9f);
            yield return Push("PadDX", -1f);
            check("D-pad steers", _input.Steer < -0.9f);
            yield return Push("PadRT", 1f);
            check("right trigger tucks", _input.Tuck && !_input.Brake);
            yield return Push("PadLT", 1f);
            check("left trigger brakes", _input.Brake && !_input.Tuck);
            yield return Push(null, 0f);
            check("letting go releases everything", _input.Steer == 0f && !_input.Tuck && !_input.Brake);
            yield return Press(PadA);
            yield return new WaitForSeconds(0.1f);
            check("A jumps", _skier.Airborne);

            yield return Press(PadMenu);
            check("Menu pauses", _state == State.Paused);
            yield return Press(PadB);
            check("B resumes", _state == State.Racing);
            yield return Press(PadMenu);
            yield return Press(PadX);
            check("X restarts from pause", _state == State.Countdown);
            yield return Press(PadMenu);
            yield return Press(PadY);
            check("Y goes back to the title from pause", _state == State.Title);

            yield return Press(PadMenu);
            check("Menu also starts a race", _state == State.Countdown);
            SelfTesting = true;                          // so this pretend finish is not saved as a best time
            Finish();
            SelfTesting = false;
            yield return new WaitForSeconds(1f);
            yield return Press(PadA);
            check("A races again from the results", _state == State.Countdown);
            SelfTesting = true;
            Finish();
            SelfTesting = false;
            yield return new WaitForSeconds(1f);
            yield return Press(PadB);
            check("B goes to the title from the results", _state == State.Title);

            yield return Press(PadY);
            check("Y opens controller setup", _padSetup);
            _fakeAxes["PadRT"] = 1f; _fakeAxes["B2"] = 1f; _fakeAxes["Horizontal"] = 0.8f;
            yield return null;
            ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(report), "setup.png"));
            yield return new WaitForSeconds(0.5f);
            yield return Push(null, 0f);
            yield return Push("PadDY", -1f);
            yield return Push(null, 0f);
            check("D-pad down selects Jump", _setupRow == 1);
            yield return Press(PadA);
            check("A waits for a new button", _capturing == ActJump);
            yield return Press(PadX);
            check("X is now jump", _binds[ActJump] == PadX && _capturing < 0);
            yield return Press(PadA);
            yield return Push("PadRT", 1f);
            yield return Push(null, 0f);
            check("giving jump the right trigger swaps tuck to X", _binds[ActJump] == PadRT && _binds[ActTuck] == PadX);
            _fakeAxes["B1"] = 1f;
            yield return new WaitForSeconds(1.3f);
            yield return Push(null, 0f);
            check("holding B goes back", !_padSetup && _state == State.Title);
            yield return Press(PadA);
            yield return new WaitForSeconds(3.3f);
            yield return Push("B2", 1f);
            check("the new tuck button tucks", _input.Tuck);
            yield return Push("PadRT", 1f);
            yield return new WaitForSeconds(0.1f);
            check("the new jump trigger jumps", _skier.Airborne);
            yield return Push(null, 0f);
            yield return Press(PadMenu);
            yield return Press(PadY);
            yield return Press(PadY);
            _setupRow = 5;
            yield return Press(PadA);
            check("reset puts the defaults back", _binds[ActJump] == PadA && _binds[ActTuck] == PadRT);

            lines.Add("failed=" + failed);
            File.WriteAllLines(report, lines.ToArray());
            Application.Quit();
        }
    }
}
