using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Меню, брифінг, підказки, журнал, підсумок. Верстка під висоту 1080, далі масштабується.</summary>
    public sealed class Hud : MonoBehaviour
    {
        private static readonly Color Ink = Lib.Rgb(0xE9E6DA), Dim = Lib.Rgb(0xE9E6DA, 0.62f), Amber = Lib.Rgb(0xFFB238), Red = Lib.Rgb(0xFF6A55), Green = Lib.Rgb(0x7BE495), Blue = Lib.Rgb(0x8EC5FF);
        private GUIStyle text, title, button, center;
        private Texture2D dot, star;
        private float w, intro;
        private int pick;
        private bool settings;
        private const float H = 1080;

        private void Setup()
        {
            dot = new Texture2D(1, 1) { hideFlags = HideFlags.HideAndDontSave }; dot.SetPixel(0, 0, Color.white); dot.Apply();
            star = MakeStar();
            text = new GUIStyle { font = Lib.Body, fontSize = 26, wordWrap = true, richText = true }; text.normal.textColor = Ink;
            title = new GUIStyle { font = Lib.Title, fontSize = 44 }; title.normal.textColor = Ink;
            center = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter };
            button = new GUIStyle { font = Lib.Title, fontSize = 30, alignment = TextAnchor.MiddleCenter }; button.normal.textColor = Ink;
        }

        private void Fill(Rect r, Color c) { Color o = GUI.color; GUI.color = c; GUI.DrawTexture(r, dot); GUI.color = o; }

        private void Put(Rect r, string s, GUIStyle st, int size, Color c, TextAnchor a = TextAnchor.UpperLeft)
        {
            st.fontSize = size; st.normal.textColor = c; st.alignment = a; GUI.Label(r, s, st);
        }

        private bool Button(Rect r, string s, bool main = false, int size = 30)
        {
            bool over = r.Contains(Event.current.mousePosition);
            Fill(r, main ? (over ? Lib.Rgb(0xFFC25E) : Amber) : Lib.Rgb(0xFFFFFF, over ? 0.18f : 0.09f));
            button.fontSize = size; button.normal.textColor = main ? Lib.Rgb(0x17140C) : Ink; GUI.Label(r, s, button);
            if (!over || Event.current.type != EventType.MouseDown || Event.current.button != 0) return false;
            Event.current.Use(); GameRoot.I.Sound.Click("button"); return true;
        }

        private void OnGUI()
        {
            if (text == null || dot == null) Setup();
            float k = Screen.height / H; w = Screen.width / k;
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1));
            GameRoot g = GameRoot.I;
            switch (g.Phase)
            {
                case Phase.Menu: if (settings) Options(g); else Menu(g); break;
                case Phase.Briefing: Briefing(g); break;
                case Phase.Playing: Play(g); break;
                case Phase.Paused: if (settings) Options(g); else Pause(g); break;
                case Phase.Debrief: Debrief(g); break;
            }
        }

        // ---------- меню ----------

        /// <summary>Зірка малюється пікселями: у шрифтах гри такого знака нема.</summary>
        private static Texture2D MakeStar()
        {
            const int n = 64; var c = new GlowCanvas(n, n); var p = new double[20];
            for (int i = 0; i < 10; i++) { double a = i * System.Math.PI / 5, r = i % 2 == 0 ? 30 : 13; p[i * 2] = 32 + System.Math.Sin(a) * r; p[i * 2 + 1] = 33 + System.Math.Cos(a) * r; }
            c.Polygon(p);
            var px = new byte[n * n * 4];
            for (int i = 0; i < n * n; i++) { px[i * 4] = px[i * 4 + 1] = px[i * 4 + 2] = 255; px[i * 4 + 3] = c.Px[i]; }
            var t = new Texture2D(n, n, TextureFormat.RGBA32, true, false) { hideFlags = HideFlags.HideAndDontSave, filterMode = FilterMode.Trilinear };
            t.SetPixelData(px, 0); t.Apply(true); return t;
        }

        private void Stars(float x, float y, float size, int n)
        {
            Color o = GUI.color;
            for (int i = 0; i < 3; i++) { GUI.color = i < n ? Amber : Lib.Rgb(0xFFFFFF, 0.2f); GUI.DrawTexture(new Rect(x + i * size * 1.15f, y, size, size), star); }
            GUI.color = o;
        }

        private void Menu(GameRoot g)
        {
            Fill(new Rect(0, 0, 760, H), Lib.Rgb(0x0B0E0C, 0.72f));
            Put(new Rect(72, 54, 640, 120), "БУК", title, 104, Ink);
            Put(new Rect(76, 190, 640, 40), "Зміна на позиції", text, 30, Amber);
            for (int i = 0; i < Missions.All.Count; i++)
            {
                Mission m = Missions.All[i]; var r = new Rect(56, 262 + i * 76, 648, 68);
                bool over = r.Contains(Event.current.mousePosition); if (over) pick = i;
                Fill(r, Lib.Rgb(0xFFFFFF, over ? 0.15f : 0.06f)); if (over) Fill(new Rect(r.x, r.y, 5, r.height), Amber);
                Put(new Rect(r.x + 24, r.y, 420, r.height), m.Title, title, 30, Ink, TextAnchor.MiddleLeft);
                if (!m.Endless) Stars(r.xMax - 128, r.y + 18, 32, g.Options.Stars(m));
                else if (g.Options.Best(m) > 0) Put(new Rect(r.xMax - 240, r.y, 220, r.height), "рекорд " + g.Options.Best(m), text, 28, Dim, TextAnchor.MiddleRight);
                if (over && Event.current.type == EventType.MouseDown && Event.current.button == 0) { Event.current.Use(); g.Sound.Click("button"); g.Brief(m); return; }
            }
            if (Button(new Rect(56, 904, 316, 60), "Налаштування", false, 26)) settings = true;
            if (Button(new Rect(388, 904, 316, 60), "Вийти", false, 26)) Application.Quit();
            Put(new Rect(56, 988, 648, 70), "Гра, а не тренажер: усі числа й правила підібрані під баланс.", text, 22, Dim);
        }

        private void Briefing(GameRoot g)
        {
            Mission m = g.Mission;
            Fill(new Rect(0, 0, 820, H), Lib.Rgb(0x0B0E0C, 0.78f));
            int hh = (int)m.Hour, mm = (int)((m.Hour - hh) * 60);
            string sky = m.Weather == Weather.Clear ? "ясно" : m.Weather == Weather.Cloudy ? "хмарно" : "суцільні хмари";
            Put(new Rect(72, 70, 700, 40), $"{hh:00}:{mm:00}, {sky}", text, 28, Amber);
            Put(new Rect(72, 108, 720, 90), m.Title, title, 60, Ink);
            Put(new Rect(72, 220, 680, 220), m.Brief, text, 30, Ink);
            string[,] keys = { { "1 2 3 4", "генератор, екрани, радар, башта" }, { "A D", "крутити башту" }, { "Tab", "вибрати ціль" }, { "E", "тримати: свій чи чужий" }, { "Пробіл", "тримати: захват" }, { "Enter", "пуск" }, { "R", "перезарядка" }, { "F G", "віддати ціль сусідам" }, { "F1 F2 F3 F4", "кабіна, планшет, ззовні, за ракетою" }, { "T", "прискорити час" } };
            for (int i = 0; i < keys.GetLength(0); i++)
            {
                float y = 470 + i * 40; Put(new Rect(72, y, 190, 36), keys[i, 0], title, 24, Amber); Put(new Rect(270, y, 520, 36), keys[i, 1], text, 26, Ink);
            }
            Put(new Rect(72, 882, 700, 40), "Усе на пульті можна натискати мишкою. Права кнопка: озирнутись.", text, 24, Dim);
            if (Button(new Rect(72, 950, 400, 76), "На позицію", true, 36)) { intro = 0; g.Begin(); }
            if (Button(new Rect(492, 950, 220, 76), "Назад")) g.ToMenu();
        }

        private void Pause(GameRoot g)
        {
            Fill(new Rect(0, 0, w, H), Lib.Rgb(0x0B0E0C, 0.7f)); float x = w / 2 - 210;
            Put(new Rect(0, 250, w, 90), "Пауза", title, 64, Ink, TextAnchor.MiddleCenter);
            if (Button(new Rect(x, 390, 420, 72), "Далі", true)) g.Resume();
            if (Button(new Rect(x, 478, 420, 72), "Спочатку")) g.Retry();
            if (Button(new Rect(x, 566, 420, 72), "Налаштування")) settings = true;
            if (Button(new Rect(x, 654, 420, 72), "У меню")) g.ToMenu();
        }

        private void Options(GameRoot g)
        {
            Settings o = g.Options; Fill(new Rect(0, 0, w, H), Lib.Rgb(0x0B0E0C, 0.85f)); float x = w / 2 - 360;
            Put(new Rect(x, 180, 720, 80), "Налаштування", title, 56, Ink);
            Row(x, 310, "Гучність", ((int)Mathf.Round(o.Volume * 100)) + "%", d => o.Volume = Mathf.Clamp01(o.Volume + d * 0.1f));
            Row(x, 390, "Чутливість миші", o.Mouse.ToString("0.0"), d => o.Mouse = Mathf.Clamp(o.Mouse + d * 0.2f, 0.2f, 3));
            Row(x, 470, "Рослинність", o.Quality > 0 ? "густа" : "рідка", d => o.Quality = o.Quality > 0 ? 0 : 1);
            Row(x, 550, "Підказки", o.Hints ? "є" : "нема", d => o.Hints = !o.Hints);
            Row(x, 630, "Камера йде за ракетою", o.FollowMissile ? "так" : "ні", d => o.FollowMissile = !o.FollowMissile);
            Row(x, 710, "Повний екран", Screen.fullScreen ? "так" : "ні", d => Screen.fullScreen = !Screen.fullScreen);
            if (Button(new Rect(x, 820, 320, 72), "Готово", true)) { o.Apply(); settings = false; }
        }

        private void Row(float x, float y, string name, string value, System.Action<int> change)
        {
            Put(new Rect(x, y, 380, 60), name, text, 30, Ink, TextAnchor.MiddleLeft);
            if (Button(new Rect(x + 420, y, 60, 60), "‹")) { change(-1); GameRoot.I.Options.Apply(); }
            Put(new Rect(x + 480, y, 180, 60), value, text, 30, Amber, TextAnchor.MiddleCenter);
            if (Button(new Rect(x + 660, y, 60, 60), "›")) { change(1); GameRoot.I.Options.Apply(); }
        }

        // ---------- бій ----------

        private void Play(GameRoot g)
        {
            GameWorld s = g.World; if (Event.current.type == EventType.Repaint) intro += Time.deltaTime;
            float y = 28;
            foreach (Objective o in s.Objectives)
            {
                Put(new Rect(32, y, 170, 30), o.Name, text, 24, o.Alive ? Ink : Red, TextAnchor.MiddleLeft);
                Fill(new Rect(206, y + 10, 150, 10), Lib.Rgb(0x000000, 0.5f));
                Fill(new Rect(206, y + 10, 150 * (float)o.Health / 100, 10), o.Health > 60 ? Green : o.Health > 30 ? Amber : Red);
                y += 34;
            }
            Put(new Rect(w - 332, 24, 300, 40), s.Stats.Score.ToString(), title, 38, Ink, TextAnchor.UpperRight);
            Put(new Rect(w - 332, 74, 300, 34), (s.Mission.Endless ? "хвиля " + s.WaveNumber + ", " : "") + "збито " + s.Stats.Kills, text, 24, Dim, TextAnchor.UpperRight);
            if (g.Speed > 1) Put(new Rect(w - 332, 106, 300, 40), "час ×" + g.Speed, title, 28, Amber, TextAnchor.UpperRight);

            for (int i = 0; i < g.Log.Count; i++)
            {
                GameRoot.Line l = g.Log[i]; float a = Mathf.Clamp01(l.Left); Color c = l.Kind == EventKind.Alarm || l.Kind == EventKind.Impact || l.Kind == EventKind.ObjectiveLost || l.Kind == EventKind.Lost ? Red : l.Kind == EventKind.Hit || l.Kind == EventKind.Won ? Green : l.Kind == EventKind.Denied || l.Kind == EventKind.Miss || l.Kind == EventKind.LockLost ? Amber : Ink;
                float ly = H - 60 - (g.Log.Count - i) * 36; c.a = a;
                Put(new Rect(34, ly + 2, 760, 34), l.Text, text, 26, new Color(0, 0, 0, a * 0.8f)); Put(new Rect(32, ly, 760, 34), l.Text, text, 26, c);
            }

            if (!g.Rig.InCabin) Outside(g, s);
            string hint = g.Options.Hints || s.Mission.Tutorial ? Tutorial.Hint(s) : null;
            if (hint != null && s.Outcome == Outcome.Running)
            {
                center.fontSize = 30; float hw = Mathf.Min(center.CalcSize(new GUIContent(hint)).x + 72, w - 80); var r = new Rect(w / 2 - hw / 2, 30, hw, 58);
                Fill(r, Lib.Rgb(0x0B0E0C, 0.78f)); Fill(new Rect(r.x, r.yMax - 4, r.width, 4), Amber); Put(r, hint, center, 30, Ink, TextAnchor.MiddleCenter);
            }
            if (g.Hover != null && g.Hover.Hint != null)
            {
                Vector2 m = Event.current.mousePosition; center.fontSize = 24; float tw = center.CalcSize(new GUIContent(g.Hover.Hint)).x + 32;
                var r = new Rect(Mathf.Clamp(m.x + 22, 10, w - tw - 10), Mathf.Min(m.y + 26, H - 54), tw, 42); Fill(r, Lib.Rgb(0x0B0E0C, 0.9f)); Put(r, g.Hover.Hint, center, 24, Ink, TextAnchor.MiddleCenter);
            }
            if (s.Outcome != Outcome.Running) Put(new Rect(0, 400, w, 120), s.Outcome == Outcome.Won ? "Небо чисте" : "Бій програно", title, 84, s.Outcome == Outcome.Won ? Green : Red, TextAnchor.MiddleCenter);
            if (intro < 6) { Color c = Dim; c.a *= Mathf.Clamp01(6 - intro); Put(new Rect(0, H - 60, w, 36), "F1 кабіна   F2 планшет   F3 ззовні   F4 за ракетою   H підказки   Esc пауза", text, 24, c, TextAnchor.MiddleCenter); }
        }

        /// <summary>Мітки цілей, коли дивимось ззовні.</summary>
        private void Outside(GameRoot g, GameWorld s)
        {
            Camera c = g.Rig.Main; float k = Screen.height / H; PlayerStation p = s.Player;
            foreach (Blip b in s.Board.Blips)
            {
                AirTarget t = b.Target; if (b.Ghost || !t.InFight) continue;
                Vector3 q = c.WorldToScreenPoint(t.Pos.V()); if (q.z < 50) continue;
                float x = q.x / k, y = H - q.y / k; Color col = t.Identity == Identity.Friend ? Blue : t.Identity == Identity.Enemy ? Red : Ink; col.a = t == p.Locked || t == p.Selected ? 1 : 0.6f;
                float r = t == p.Locked ? 20 : 13;
                Fill(new Rect(x - r, y - r, r * 2, 2), col); Fill(new Rect(x - r, y + r, r * 2, 2), col); Fill(new Rect(x - r, y - r, 2, r * 2), col); Fill(new Rect(x + r, y - r, 2, r * 2 + 2), col);
                Put(new Rect(x + r + 8, y - 16, 300, 30), $"{t.Label}  {p.RangeTo(t) / 1000:0.0} км", text, 20, col);
            }
            string state = p.Locked != null ? "Захват: " + p.Locked.Label : p.Selected != null ? "Вибрано: " + p.Selected.Label : "Ціль не вибрано";
            Put(new Rect(w - 532, H - 92, 500, 32), state, text, 26, p.Locked != null ? Green : Ink, TextAnchor.UpperRight);
            Put(new Rect(w - 532, H - 58, 500, 32), p.Reloading ? $"зарядка {p.ReloadLeft:0} с" : "ракет " + p.Ready, text, 26, Dim, TextAnchor.UpperRight);
        }

        private void Debrief(GameRoot g)
        {
            GameWorld s = g.World; bool won = s.Outcome == Outcome.Won;
            Fill(new Rect(0, 0, 760, H), Lib.Rgb(0x0B0E0C, 0.8f));
            Put(new Rect(72, 90, 640, 90), won ? "Небо чисте" : "Бій програно", title, 64, won ? Green : Red);
            Put(new Rect(72, 190, 620, 130), s.OutcomeReason, text, 30, Ink);
            if (!s.Mission.Endless) Stars(72, 322, 64, s.Stars());
            string[,] rows =
            {
                { "Рахунок", s.Stats.Score.ToString() }, { "Збито", s.Stats.Kills.ToString() }, { "Пусків", s.Stats.Shots.ToString() },
                { "Влучність", Mathf.RoundToInt((float)s.Stats.Accuracy * 100) + "%" }, { "Прорвалось", s.Stats.Leaked.ToString() }, { s.Mission.Endless ? "Хвиль" : "Втекло", (s.Mission.Endless ? s.WaveNumber : s.Stats.Escaped).ToString() }
            };
            for (int i = 0; i < rows.GetLength(0); i++)
            {
                float y = 420 + i * 58; Put(new Rect(72, y, 360, 50), rows[i, 0], text, 30, Dim, TextAnchor.MiddleLeft); Put(new Rect(432, y, 256, 50), rows[i, 1], title, 34, Ink, TextAnchor.MiddleRight); Fill(new Rect(72, y + 54, 616, 1), Lib.Rgb(0xFFFFFF, 0.14f));
            }
            int next = Missions.All.IndexOf(s.Mission) + 1;
            if (won && next < Missions.All.Count) { if (Button(new Rect(72, 830, 616, 76), "Далі: " + Missions.All[next].Title, true)) { g.Brief(Missions.All[next]); return; } }
            if (Button(new Rect(72, 922, 300, 72), "Ще раз", !won)) { g.Retry(); return; }
            if (Button(new Rect(388, 922, 300, 72), "У меню")) g.ToMenu();
        }
    }
}
