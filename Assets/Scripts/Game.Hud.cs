using UnityEngine;

namespace SummitRush
{
    public partial class Game
    {
        private GUIStyle _style;

        private void OnGUI()
        {
            if (_portrait) return;
            if (_style == null) _style = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = false };

            // Lay everything out on a 1280x720 canvas scaled to the window.
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            float w = Screen.width / scale, h = Screen.height / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            switch (_state)
            {
                case State.Title:
                    if (_padSetup) DrawPadSetup(w, h);
                    else DrawTitle(w, h);
                    break;
                case State.Finished: DrawResults(w, h); break;
                default:
                    DrawRace(w, h);
                    if (_touchUi && _state != State.Paused) DrawTouchControls(w, h);
                    if (_state == State.Paused && _touchUi)
                    {
                        Panel(new Rect(w / 2 - 230, h / 2 - 180, 460, 360));
                        Text(w / 2, h / 2 - 165, "PAUSED", 48, Color.white);
                        if (Tap(new Rect(w / 2 - 170, h / 2 - 80, 340, 70), "Resume")) Resume();
                        if (Tap(new Rect(w / 2 - 170, h / 2 + 5, 340, 70), "Restart run")) { Resume(); StartRace(); }
                        if (Tap(new Rect(w / 2 - 170, h / 2 + 90, 340, 70), "Menu")) { Resume(); ToTitle(); }
                    }
                    else if (_state == State.Paused)
                    {
                        Panel(new Rect(w / 2 - 230, h / 2 - 110, 460, 220));
                        Text(w / 2, h / 2 - 95, "PAUSED", 48, Color.white);
                        Text(w / 2, h / 2 - 15, "Esc / Enter / A - resume", 24, Color.white);
                        Text(w / 2, h / 2 + 22, "R / X - restart run", 24, Color.white);
                        Text(w / 2, h / 2 + 59, "Q / Y - back to menu", 24, Color.white);
                    }
                    break;
            }
        }

        private void DrawTitle(float w, float h)
        {
            Text(w / 2, 34, "SUMMIT RUSH", 88, Color.white);
            Text(w / 2, 138, "Downhill ski racing", 28, new Color(1f, 0.9f, 0.4f));

            for (int i = 0; i < CourseSpec.All.Length; i++)
            {
                CourseSpec c = CourseSpec.All[i];
                var card = new Rect(w / 2 - 560 + i * 380, h - 300, 360, 170);
                Panel(card);
                Fill(new Rect(card.x, card.y, card.width, i == _courseIndex ? 14 : 6), c.Accent);
                if (i == _courseIndex) Fill(new Rect(card.x, card.yMax - 6, card.width, 6), new Color(1f, 0.85f, 0.2f));
                Text(card.center.x, card.y + 22, (i + 1) + ".  " + c.Name, 30, i == _courseIndex ? new Color(1f, 0.88f, 0.3f) : Color.white);
                Text(card.center.x, card.y + 66, c.Blurb, 17, Color.white);
                Text(card.center.x, card.y + 98, string.Format("{0:0} m   gold {1}", c.Length, Format(c.Gold)), 19, Color.white);
                float best = BestTime(i);
                Text(card.center.x, card.y + 128, best > 0f ? "Your best " + Format(best) : "No time yet", 19, new Color(0.6f, 0.9f, 1f));
                if (GUI.Button(card, GUIContent.none, GUIStyle.none) && i != _courseIndex) LoadCourse(i);
            }

            if (_touchUi)
            {
                Text(w / 2, h - 118, "Tap a run to choose it", 22, Color.white);
                if (Tap(new Rect(w / 2 - 170, h - 82, 340, 68), "RACE")) StartRace();
                return;
            }
            var setup = new Rect(w - 340, 20, 320, 46);
            Panel(setup);
            Text(setup.center.x, setup.y + 9, "Controller setup  (C / Y)", 20, Color.white);
            if (GUI.Button(setup, GUIContent.none, GUIStyle.none)) OpenPadSetup();
            Panel(new Rect(w / 2 - 560, h - 112, 1120, 92));
            Text(w / 2, h - 104, "Choose a run with 1-3, arrows or the D-pad. Enter, Space or A to race", 24, Color.white);
            Text(w / 2, h - 66, "A/D steer   W tuck   S brake   Space jump   Esc pause     |     Xbox: stick steer   " + PadName(_binds[ActTuck]) + " tuck   " +
                PadName(_binds[ActBrake]) + " brake   " + PadName(_binds[ActJump]) + " jump   " + PadName(_binds[ActPause]) + " pause", 17, new Color(0.8f, 0.88f, 1f));
        }

        private void DrawRace(float w, float h)
        {
            Panel(new Rect(16, 16, 270, 112));
            Text(151, 20, Format(Total), 48, Color.white);
            Text(151, 82, string.Format("penalty +{0:0.0}   air -{1:0.0}", _penalty, _bonus), 18, new Color(0.8f, 0.88f, 1f));

            Panel(new Rect(w - 236, 16, 220, 112));
            Text(w - 126, 20, string.Format("{0:0}", _skier.Speed * 3.6f), 48, Color.white);
            Text(w - 126, 82, "km/h", 18, new Color(0.8f, 0.88f, 1f));

            Panel(new Rect(w / 2 - 190, 16, 380, 64));
            Text(w / 2, 22, string.Format("Gates {0}/{1}   missed {2}", _passed, _course.Gates.Count, _missed), 24, Color.white);
            Fill(new Rect(w / 2 - 170, 62, 340, 8), new Color(1f, 1f, 1f, 0.25f));
            Fill(new Rect(w / 2 - 170, 62, 340 * Mathf.Clamp01(_skier.Position.z / _course.Spec.Length), 8), new Color(1f, 0.8f, 0.2f));

            if (_state == State.Countdown) Text(w / 2, h * 0.24f, Mathf.CeilToInt(_countdown).ToString(), 130, Color.white);
            else if (_flashTime > 0f) Text(w / 2, h * 0.2f, _flash, 48, _flashColor);
        }

        private void DrawResults(float w, float h)
        {
            var box = new Rect(w / 2 - 290, 70, 580, 480);
            Panel(box);
            CourseSpec c = _course.Spec;
            Text(w / 2, box.y + 16, c.Name + " complete", 36, Color.white);
            Text(w / 2, box.y + 74, Format(Total), 84, new Color(1f, 0.88f, 0.3f));

            string medal = Total <= c.Gold ? "GOLD MEDAL" : Total <= c.Silver ? "SILVER MEDAL" : Total <= c.Bronze ? "BRONZE MEDAL" : "No medal this time";
            Color tint = Total <= c.Gold ? new Color(1f, 0.82f, 0.2f) : Total <= c.Silver ? new Color(0.85f, 0.88f, 0.95f)
                : Total <= c.Bronze ? new Color(0.9f, 0.6f, 0.35f) : Color.gray;
            Text(w / 2, box.y + 180, medal, 36, tint);
            if (_newBest) Text(w / 2, box.y + 228, "New personal best!", 24, new Color(0.5f, 1f, 0.6f));

            Text(w / 2, box.y + 272, string.Format("Run time {0}    Penalty +{1:0.0}s    Air bonus -{2:0.0}s", Format(_clock), _penalty, _bonus), 19, Color.white);
            Text(w / 2, box.y + 306, string.Format("Gates {0}/{1}    Wipeouts {2}    Top speed {3:0} km/h", _passed, _course.Gates.Count, _skier.Crashes, _topSpeed * 3.6f), 19, Color.white);
            Text(w / 2, box.y + 340, string.Format("Gold {0}    Silver {1}    Bronze {2}", Format(c.Gold), Format(c.Silver), Format(c.Bronze)), 19, new Color(0.8f, 0.88f, 1f));
            if (!_touchUi) Text(w / 2, box.y + 416, "R / A - race again      Enter / B - menu", 24, Color.white);
            else if (_finishedFor >= 0.8f)
            {
                if (Tap(new Rect(w / 2 - 260, box.y + 390, 250, 72), "Race again")) StartRace();
                if (Tap(new Rect(w / 2 + 10, box.y + 390, 250, 72), "Menu")) ToTitle();
            }
        }

        private static string Format(float seconds)
        {
            int hundredths = Mathf.RoundToInt(seconds * 100f);
            return string.Format("{0}:{1:00}.{2:00}", hundredths / 6000, hundredths / 100 % 60, hundredths % 100);
        }

        private static void Fill(Rect r, Color color)
        {
            Color old = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        private static void Panel(Rect r)
        {
            Fill(r, new Color(0.04f, 0.09f, 0.2f, 0.72f));
        }

        private void Text(float centerX, float top, string text, int size, Color color)
        {
            _style.fontSize = size;
            _style.alignment = TextAnchor.UpperCenter;
            var r = new Rect(centerX - 640, top, 1280, size * 1.5f);
            _style.normal.textColor = new Color(0f, 0.04f, 0.12f, 0.8f);
            GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), text, _style);
            _style.normal.textColor = color;
            GUI.Label(r, text, _style);
        }
    }
}
