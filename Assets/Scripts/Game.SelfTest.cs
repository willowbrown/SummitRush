using System.Collections;
using System.IO;
using UnityEngine;

namespace SummitRush
{
    // Run "SummitRush.exe -selftest <folder>" to have the computer ski all three runs,
    // save screenshots and write a report. It never changes your saved best times.
    public partial class Game
    {
        private bool SelfTesting;
        private string _testFolder;
        private int _errors;
        private bool _portrait, _expert, _handsOff;   // -handsoff: no buttons pressed at all

        private void StartSelfTestIfRequested()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = System.Array.IndexOf(args, "-selftest");
            if (i < 0 || i + 1 >= args.Length) return;
            SelfTesting = true;
            _expert = System.Array.IndexOf(args, "-expert") >= 0;
            _handsOff = System.Array.IndexOf(args, "-handsoff") >= 0;
            _testFolder = args[i + 1];
            Directory.CreateDirectory(_testFolder);
            Application.runInBackground = true;
            if (System.Array.IndexOf(args, "-icon") >= 0) { StartCoroutine(IconShots()); return; }
            Application.logMessageReceived += (message, stack, type) =>
            {
                if (type == LogType.Error || type == LogType.Exception) _errors++;
            };
            StartCoroutine(SelfTest());
        }

        private SkierInput AutoPilot()
        {
            float x = _course.CenterX(_course.Spec.Length), z = _course.Spec.Length + 10f;
            if (_nextGate < _course.Gates.Count)
            {
                x = _course.Gates[_nextGate].X;
                z = _course.Gates[_nextGate].Z;
                if (_expert && _nextGate + 1 < _course.Gates.Count)
                {
                    float room = _course.Gates[_nextGate].HalfWidth - 0.9f;
                    x += Mathf.Clamp(_course.Gates[_nextGate + 1].X - x, -room, room);
                }
            }
            float wanted = Mathf.Atan2(x - _skier.Position.x, Mathf.Max(10f, z - _skier.Position.z)) * Mathf.Rad2Deg;
            float error = wanted - _skier.Travel - _skier.TurnRate * 0.06f;
            return new SkierInput { Steer = Mathf.Clamp(error / 3.5f, -1f, 1f), Tuck = Mathf.Abs(error) < 8f };
        }

        private IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(_testFolder, name + ".png"));
            yield return null;
            yield return null;
        }

        /// <summary>Close-ups of the skier in each pose, from the side, front and back.</summary>
        private IEnumerator Portraits()
        {
            _portrait = true;
            string[] names = { "stance", "tuck", "brake", "turn", "air" };
            for (int pose = 0; pose < names.Length; pose++)
            {
                _input = new SkierInput { Tuck = pose == 1, Brake = pose == 2, Steer = pose == 3 ? 1f : 0f };
                _skier.Speed = pose == 3 ? 20f : 0f;
                _skier.Edge = pose == 3 ? 1f : 0f;
                _skier.Airborne = pose == 4;
                yield return new WaitForSecondsRealtime(0.8f);
                Vector3 middle = _skier.Position + Vector3.up * 0.9f;
                Vector3[] views = { new Vector3(3f, 0.4f, 0f), new Vector3(1.4f, 0.6f, 2.7f), new Vector3(-0.9f, 1.2f, -2.8f) };
                for (int view = 0; view < views.Length; view++)
                {
                    _camera.transform.position = middle + views[view];
                    _camera.transform.LookAt(middle);
                    _camera.fieldOfView = 40f;
                    yield return Shot("pose-" + names[pose] + "-" + view);
                }
            }
            _skier.Airborne = false;
            _portrait = false;
        }

        /// <summary>Low camera angles on a carving skier with sky and peaks behind.</summary>
        private IEnumerator IconShots()
        {
            _portrait = true;
            LoadCourse(1);
            _input = new SkierInput { Steer = 1f };
            _skier.Speed = 22f;
            _skier.Edge = 0.8f;
            yield return new WaitForSecondsRealtime(1.5f);
            Vector3 middle = _skier.Position + Vector3.up * 0.95f;
            Vector3[] views =
            {
                new Vector3(0.9f, -0.35f, 2.7f), new Vector3(-0.9f, -0.35f, 2.7f), new Vector3(1.8f, -0.3f, 2.2f),
                new Vector3(-1.8f, -0.3f, 2.2f), new Vector3(0.4f, -0.45f, 2.9f), new Vector3(2.6f, -0.3f, 1.2f),
            };
            for (int view = 0; view < views.Length; view++)
            {
                _camera.transform.position = middle + views[view];
                _camera.transform.LookAt(middle + Vector3.up * 0.05f);
                _camera.fieldOfView = 40f;
                yield return Shot("icon-" + view);
            }
            Application.Quit();
        }

        private IEnumerator SelfTest()
        {
            string report = "";
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Shot("0-title");
            yield return Portraits();

            for (int i = 0; i < CourseSpec.All.Length; i++)
            {
                LoadCourse(i);
                StartRace();
                Time.timeScale = 3f;
                bool racingShot = false, airShot = false;
                float limit = Time.realtimeSinceStartup + 180f;
                while (_state != State.Finished && Time.realtimeSinceStartup < limit)
                {
                    if (!racingShot && _clock > 9f)
                    {
                        racingShot = true;
                        yield return Shot((i + 1) + "-racing");
                    }
                    if (!airShot && _skier.Airborne && _skier.AirTime > 0.25f)
                    {
                        airShot = true;
                        yield return Shot((i + 1) + "-jump");
                    }
                    yield return null;
                }
                Time.timeScale = 1f;
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Shot((i + 1) + "-result");
                report += string.Format("{0}: finished={1} total={2} gates={3}/{4} missed={5} wipeouts={6} air={7:0.0} top={8:0}km/h fps={9:0}\n",
                    _course.Spec.Name, _state == State.Finished, Format(Total), _passed, _course.Gates.Count, _missed,
                    _skier.Crashes, _bonus, _topSpeed * 3.6f, 1f / Time.smoothDeltaTime);
            }

            File.WriteAllText(Path.Combine(_testFolder, "report.txt"), report + "errors=" + _errors + "\n");
            Application.Quit();
        }
    }
}
