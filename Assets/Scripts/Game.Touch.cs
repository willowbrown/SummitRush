using UnityEngine;

namespace SummitRush
{
    // On-screen buttons for phones and tablets. They are laid out on the same canvas as the HUD.
    public partial class Game
    {
        private bool _touchUi;

        private float CanvasScale { get { return Mathf.Min(Screen.width / 1280f, Screen.height / 720f); } }

        private static Rect LeftButton(float w, float h) { return new Rect(24f, h - 184f, 160f, 160f); }
        private static Rect RightButton(float w, float h) { return new Rect(204f, h - 184f, 160f, 160f); }
        private static Rect BrakeButton(float w, float h) { return new Rect(w - 364f, h - 184f, 160f, 160f); }
        private static Rect JumpButton(float w, float h) { return new Rect(w - 184f, h - 184f, 160f, 160f); }
        private static Rect TuckButton(float w, float h) { return new Rect(w - 184f, h - 364f, 160f, 160f); }
        private static Rect PauseButton(float w, float h) { return new Rect(w - 126f, 140f, 110f, 70f); }

        /// <summary>Adds any fingers on the buttons to the keyboard and gamepad input.</summary>
        private void ReadTouch()
        {
            if (!_touchUi) return;
            float scale = CanvasScale;
            float w = Screen.width / scale, h = Screen.height / scale;
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled) continue;
                var at = new Vector2(touch.position.x / scale, (Screen.height - touch.position.y) / scale);
                if (LeftButton(w, h).Contains(at)) _input.Steer = -1f;
                if (RightButton(w, h).Contains(at)) _input.Steer = 1f;
                if (TuckButton(w, h).Contains(at)) _input.Tuck = true;
                if (BrakeButton(w, h).Contains(at)) _input.Brake = true;
                if (touch.phase != TouchPhase.Began) continue;
                if (JumpButton(w, h).Contains(at)) _jumpQueued = true;
                if (PauseButton(w, h).Contains(at)) Pause();
            }
        }

        private void DrawTouchControls(float w, float h)
        {
            Pad(LeftButton(w, h), "<", 72, _input.Steer < 0f);
            Pad(RightButton(w, h), ">", 72, _input.Steer > 0f);
            Pad(BrakeButton(w, h), "BRAKE", 30, _input.Brake);
            Pad(JumpButton(w, h), "JUMP", 30, false);
            Pad(TuckButton(w, h), "TUCK", 30, _input.Tuck);
            Pad(PauseButton(w, h), "II", 34, false);
        }

        private void Pad(Rect r, string label, int size, bool held)
        {
            Fill(r, held ? new Color(1f, 0.8f, 0.2f, 0.6f) : new Color(0.04f, 0.09f, 0.2f, 0.42f));
            Text(r.center.x, r.center.y - size * 0.65f, label, size, Color.white);
        }

        /// <summary>A large tappable menu button.</summary>
        private bool Tap(Rect r, string label)
        {
            Fill(r, new Color(0.12f, 0.45f, 0.85f, 0.92f));
            Text(r.center.x, r.center.y - 20f, label, 30, Color.white);
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }
    }
}
