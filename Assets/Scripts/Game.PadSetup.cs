using UnityEngine;

namespace SummitRush
{
    // The controller setup page: shows every button lighting up and lets the racing buttons be changed.
    public partial class Game
    {
        private const int PadLT = 100, PadRT = 101;     // the triggers are axes, so they get codes of their own
        private const int ActJump = 0, ActTuck = 1, ActBrake = 2, ActPause = 3;

        private static readonly string[] ActionNames = { "Jump", "Tuck", "Brake", "Pause" };
        private static readonly int[] DefaultBinds = { PadA, PadRT, PadLT, PadMenu };
        private static readonly int[] Bindable = { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, PadLT, PadRT };

        private readonly int[] _binds = (int[])DefaultBinds.Clone();
        private bool _padSetup;
        private int _setupRow;              // 0 try buttons, 1-4 actions, 5 reset, 6 back
        private int _capturing = -1;        // action waiting for a new button
        private float _captureLeft, _backHeld;
        private int _setupDir;
        private bool _ltWas, _rtWas;

        private static string PadName(int code)
        {
            switch (code)
            {
                case PadA: return "A";
                case PadB: return "B";
                case PadX: return "X";
                case PadY: return "Y";
                case PadLB: return "LB";
                case PadRB: return "RB";
                case PadView: return "View";
                case PadMenu: return "Menu";
                case 8: return "Left stick click";
                case 9: return "Right stick click";
                case PadLT: return "LT";
                case PadRT: return "RT";
                default: return "?";
            }
        }

        private void LoadBinds()
        {
            if (_padTesting) return;
            for (int i = 0; i < _binds.Length; i++) _binds[i] = PlayerPrefs.GetInt("pad-" + ActionNames[i], DefaultBinds[i]);
        }

        private void SaveBinds()
        {
            if (_padTesting) return;
            for (int i = 0; i < _binds.Length; i++) PlayerPrefs.SetInt("pad-" + ActionNames[i], _binds[i]);
            PlayerPrefs.Save();
        }

        /// <summary>Gives an action a new button; whatever had that button takes the old one.</summary>
        private void Bind(int action, int code)
        {
            for (int i = 0; i < _binds.Length; i++)
            {
                if (i != action && _binds[i] == code) _binds[i] = _binds[action];
            }
            _binds[action] = code;
            SaveBinds();
        }

        private bool Held(int code)
        {
            if (code == PadLT) return PadAxis("PadLT") > 0.3f;
            if (code == PadRT) return PadAxis("PadRT") > 0.3f;
            if (Application.isMobilePlatform) return false;
            if (_padTesting) return _fakeButton == code || PadAxis("B" + code) > 0.5f;
            return Input.GetKey(KeyCode.JoystickButton0 + code);
        }

        /// <summary>True only on the frame the button or trigger goes down.</summary>
        private bool Pressed(int code)
        {
            if (code == PadLT) return Held(PadLT) && !_ltWas;
            if (code == PadRT) return Held(PadRT) && !_rtWas;
            return PadDown(code);
        }

        private void RememberTriggers()
        {
            _ltWas = Held(PadLT);
            _rtWas = Held(PadRT);
        }

        private void OpenPadSetup()
        {
            _padSetup = true;
            _setupRow = 0;
            _capturing = -1;
            _backHeld = 0f;
        }

        private void ActivateSetupRow()
        {
            if (_setupRow >= 1 && _setupRow <= 4)
            {
                _capturing = _setupRow - 1;
                _captureLeft = 8f;
            }
            else if (_setupRow == 5)
            {
                System.Array.Copy(DefaultBinds, _binds, _binds.Length);
                SaveBinds();
            }
            else if (_setupRow == 6) _padSetup = false;
        }

        private void HandlePadSetup()
        {
            if (_capturing >= 0)
            {
                _captureLeft -= Time.unscaledDeltaTime;
                if (Input.GetKeyDown(KeyCode.Escape) || _captureLeft <= 0f) { _capturing = -1; return; }
                foreach (int code in Bindable)
                {
                    if (!Pressed(code)) continue;
                    Bind(_capturing, code);
                    _capturing = -1;
                    _backHeld = -100f;          // don't count a newly assigned B as "hold to go back"
                    return;
                }
                return;
            }

            // Holding B leaves, so a quick press can still be tried out.
            if (Held(PadB)) _backHeld += Time.unscaledDeltaTime;
            else _backHeld = 0f;
            if (Input.GetKeyDown(KeyCode.Escape) || _backHeld > 1f) { _padSetup = false; return; }

            float y = PadAxis("PadDY");
            if (Mathf.Abs(y) < 0.5f) y = _padTesting ? PadAxis("Vertical") : Input.GetAxisRaw("Vertical");
            int direction = Mathf.Abs(y) < 0.5f ? 0 : y > 0f ? -1 : 1;
            if (direction != 0 && direction != _setupDir) _setupRow = (_setupRow + direction + 7) % 7;
            _setupDir = direction;

            if (PadDown(PadA) || Input.GetKeyDown(KeyCode.Return)) ActivateSetupRow();
        }

        private void Lamp(Rect r, string label, bool on, int size = 20)
        {
            Fill(r, on ? new Color(1f, 0.82f, 0.2f, 0.95f) : new Color(1f, 1f, 1f, 0.16f));
            Text(r.center.x, r.center.y - size * 0.7f, label, size, Color.white);
        }

        private void DrawPadSetup(float w, float h)
        {
            float left = w / 2 - 610;
            Panel(new Rect(left, 20, 1220, h - 40));
            Text(w / 2, 32, "CONTROLLER SETUP", 44, Color.white);

            string connected = null;
            foreach (string name in Input.GetJoystickNames())
            {
                if (!string.IsNullOrEmpty(name)) connected = name;
            }
            Text(left + 340, 100, connected != null ? "Controller connected" : "No controller found", 22,
                connected != null ? new Color(0.5f, 1f, 0.6f) : new Color(1f, 0.6f, 0.4f));

            // The controller, lit by whatever is being pressed.
            float x = left + 40, top = 140;
            Lamp(new Rect(x + 40, top, 130, 44), "LT", Held(PadLT));
            Lamp(new Rect(x + 430, top, 130, 44), "RT", Held(PadRT));
            Lamp(new Rect(x + 40, top + 52, 130, 36), "LB", Held(PadLB));
            Lamp(new Rect(x + 430, top + 52, 130, 36), "RB", Held(PadRB));
            Lamp(new Rect(x + 212, top + 130, 80, 36), "View", Held(PadView), 17);
            Lamp(new Rect(x + 308, top + 130, 80, 36), "Menu", Held(PadMenu), 17);

            var stick = new Rect(x + 40, top + 112, 120, 120);
            Fill(stick, Held(8) ? new Color(1f, 0.82f, 0.2f, 0.95f) : new Color(1f, 1f, 1f, 0.16f));
            float sx = _padTesting ? PadAxis("Horizontal") : Input.GetAxisRaw("Horizontal");
            float sy = _padTesting ? PadAxis("Vertical") : Input.GetAxisRaw("Vertical");
            Fill(new Rect(stick.center.x - 16 + sx * 44, stick.center.y - 16 - sy * 44, 32, 32), Color.white);
            Text(stick.center.x, stick.yMax + 4, "Left stick", 17, Color.white);

            float dx = PadAxis("PadDX"), dy = PadAxis("PadDY");
            float cx = x + 195, cy = top + 290;
            Lamp(new Rect(cx - 20, cy - 62, 40, 40), "", dy > 0.5f);
            Lamp(new Rect(cx - 20, cy + 22, 40, 40), "", dy < -0.5f);
            Lamp(new Rect(cx - 62, cy - 20, 40, 40), "", dx < -0.5f);
            Lamp(new Rect(cx + 22, cy - 20, 40, 40), "", dx > 0.5f);
            Text(cx, cy + 68, "D-pad", 17, Color.white);

            float fx = x + 495, fy = top + 172;
            Lamp(new Rect(fx - 24, fy - 74, 48, 48), "Y", Held(PadY), 24);
            Lamp(new Rect(fx - 24, fy + 26, 48, 48), "A", Held(PadA), 24);
            Lamp(new Rect(fx - 74, fy - 24, 48, 48), "X", Held(PadX), 24);
            Lamp(new Rect(fx + 26, fy - 24, 48, 48), "B", Held(PadB), 24);

            Lamp(new Rect(x + 340, top + 258, 100, 60), "RS", Held(9));
            Text(x + 390, top + 322, "Right stick click", 17, Color.white);

            Text(left + 340, top + 400, "Press anything to check that it lights up.", 20, new Color(0.8f, 0.88f, 1f));
            Text(left + 340, top + 430, "Steering is always the left stick or D-pad.", 20, new Color(0.8f, 0.88f, 1f));

            // The list on the right.
            string[] rows =
            {
                "Try the buttons",
                "Jump:   " + PadName(_binds[ActJump]),
                "Tuck:   " + PadName(_binds[ActTuck]),
                "Brake:   " + PadName(_binds[ActBrake]),
                "Pause:   " + PadName(_binds[ActPause]),
                "Reset to defaults",
                "Back"
            };
            for (int i = 0; i < rows.Length; i++)
            {
                var r = new Rect(left + 720, 110 + i * 66, 450, 56);
                bool chosen = i == _setupRow;
                Fill(r, chosen ? new Color(0.25f, 0.55f, 0.95f, 0.9f) : new Color(1f, 1f, 1f, 0.12f));
                bool waiting = _capturing >= 0 && i == _capturing + 1;
                Text(r.center.x, r.y + 12, waiting ? "Press a button or trigger... " + Mathf.CeilToInt(_captureLeft) : rows[i], 24,
                    waiting ? new Color(1f, 0.9f, 0.3f) : Color.white);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    _setupRow = i;
                    _capturing = -1;
                    ActivateSetupRow();
                }
            }
            Text(w / 2, h - 64, "D-pad or stick: choose    A or click: change    Hold B or press Esc: back", 20, Color.white);
        }
    }
}
