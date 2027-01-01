using System.Collections.Generic;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    public enum Phase { Menu, Briefing, Playing, Paused, Debrief }

    /// <summary>Запускає гру в будь-якій сцені: світ, вигляд, керування. Сцена може бути порожня.</summary>
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot I { get; private set; }
        private const double Step = 0.02;

        public GameWorld World { get; private set; }
        public Mission Mission { get; private set; }
        public Phase Phase { get; private set; }
        public CameraRig Rig { get; private set; }
        public CabinView Cabin { get; private set; }
        public AudioDirector Sound { get; private set; }
        public Settings Options { get; private set; }
        public ConsoleControl Hover { get; private set; }
        public int Speed { get; private set; } = 1;
        public readonly List<Line> Log = new List<Line>();

        public sealed class Line { public string Text; public float Left; public EventKind Kind; }

        private SkyController sky;
        private TerrainView ground;
        private Vegetation plants;
        private SceneryView scenery;
        private LauncherView station;
        private AirView air;
        private Effects fx;
        private AutoPlayer demo;
        private GameObject stage;
        private double acc;
        private float sirenWait, endWait;
        private string held;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (FindAnyObjectByType<GameRoot>() != null) return;
            new GameObject("БУК").AddComponent<GameRoot>();
        }

        private void Awake()
        {
            I = this;
            Lib.Load();
            Options = Settings.Load();
            // зайві камери сцени не потрібні, у гри своя
            foreach (Camera c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) c.gameObject.SetActive(false);
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None)) l.gameObject.SetActive(false);

            sky = Child<SkyController>("Небо"); fx = Child<Effects>("Ефекти"); Rig = Child<CameraRig>("Камери"); Cabin = Child<CabinView>("Кабіна");
            Sound = Child<AudioDirector>("Звук"); Sound.Init(Rig.Main.GetComponent<AudioListener>());
            Cabin.Init(Rig.SightRt);
            gameObject.AddComponent<Hud>();
            Options.Apply();
            ToMenu();
        }

        private T Child<T>(string title) where T : Component
        {
            var go = new GameObject(title); go.transform.SetParent(transform, false); return go.AddComponent<T>();
        }

        // ---------- переходи ----------

        public void ToMenu()
        {
            Mission = null; Phase = Phase.Menu; Speed = 1;
            demo = new AutoPlayer();
            Build(Missions.All.Find(m => m.Id == "endless"), 11);
            Rig.View = View.Demo;
            sky.Apply(17.55, Weather.Cloudy); // у меню завжди захід сонця
        }

        public void Brief(Mission m)
        {
            Mission = m; demo = null; Phase = Phase.Briefing; Speed = 1;
            Build(m, (ulong)System.DateTime.Now.Ticks);
            Rig.View = View.Demo;
        }

        public void Begin() { Phase = Phase.Playing; Rig.View = View.Cabin; Log.Clear(); sirenWait = Mission.Tutorial ? 1e9f : 5; }
        public void Retry() { Brief(Mission); Begin(); }
        public void Resume() { if (Phase == Phase.Paused) Phase = Phase.Playing; }

        private void Build(Mission m, ulong seed)
        {
            if (stage != null) Destroy(stage);
            fx.Clear(); Sound.Hush(); Log.Clear(); acc = 0; endWait = 0; held = null;
            World = new GameWorld(m, seed);
            stage = new GameObject("Сцена"); stage.transform.SetParent(transform, false);
            ground = Stage<TerrainView>("Земля"); ground.Init(World.Terrain);
            plants = Stage<Vegetation>("Рослинність"); plants.Init(World);
            scenery = Stage<SceneryView>("Об'єкти"); scenery.Init(World, fx);
            station = Stage<LauncherView>("СОУ-1"); station.Init(World.Player, true);
            air = Stage<AirView>("Повітря"); air.Init(World, fx);
            Rig.Init(World, air); Cabin.Picked = null;
            sky.Apply(m.Hour, m.Weather);
        }

        private T Stage<T>(string title) where T : Component
        {
            var go = new GameObject(title); go.transform.SetParent(stage.transform, false); return go.AddComponent<T>();
        }

        // ---------- кадр ----------

        private void Update()
        {
            float dt = Time.deltaTime;
            bool live = Phase == Phase.Playing || Phase == Phase.Menu || Phase == Phase.Debrief;
            if (Phase == Phase.Playing) Controls();
            else if (Phase == Phase.Paused && Input.GetKeyDown(KeyCode.Escape)) Resume();

            if (live)
            {
                acc += Mathf.Min(dt, 0.1f) * (Phase == Phase.Playing ? Speed : 1);
                while (acc >= Step)
                {
                    acc -= Step;
                    demo?.Step(World, Step);
                    World.Step(Step);
                }
                Drain();
            }
            if (Phase == Phase.Playing && World.Outcome != Outcome.Running)
            {
                endWait += dt;
                if (endWait > 5.5f) { Phase = Phase.Debrief; Options.Record(Mission, World); Rig.View = View.Outside; }
            }

            air.Sync(live ? (float)acc : 0); scenery.Sync(); station.Sync();
            Rig.Tick(dt, Phase == Phase.Playing, Cabin.Zoom, Options.Mouse);
            ground.Focus(Rig.InCabin ? World.Player.Pos.V() : Rig.Main.transform.position);
            if (!Rig.InCabin) plants.Draw(Rig.Main, Options.Quality > 0);
            else if (Rig.Sight.enabled) plants.Draw(Rig.Sight, false);
            sky.SetView(Rig.InCabin);
            Cabin.Sync(World, Rig.SightAz, Rig.SightEl, 46 / Rig.Sight.fieldOfView, Rig.InCabin);
            Sound.Tick(dt, World, Rig, air, Phase == Phase.Playing);

            for (int i = Log.Count - 1; i >= 0; i--) { Log[i].Left -= dt; if (Log[i].Left <= 0) Log.RemoveAt(i); }
        }

        private void Controls()
        {
            PlayerStation p = World.Player;
            if (Input.GetKeyDown(KeyCode.Escape)) { Phase = Phase.Paused; return; }
            if (Input.GetKeyDown(KeyCode.F1)) Rig.View = View.Cabin;
            if (Input.GetKeyDown(KeyCode.F2)) Rig.View = Rig.View == View.Board ? View.Cabin : View.Board;
            if (Input.GetKeyDown(KeyCode.F3)) Rig.View = View.Outside;
            if (Input.GetKeyDown(KeyCode.F4)) { Rig.Watch(null); Rig.View = View.Missile; }
            if (Input.GetKeyDown(KeyCode.T)) Speed = Speed >= 4 ? 1 : Speed * 2;

            for (int i = 0; i < 4; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) Do(new[] { "gen", "screens", "radar", "drive" }[i]);
            if (Input.GetKeyDown(KeyCode.Tab)) Do("next");
            if (Input.GetKeyDown(KeyCode.X)) Do("drop");
            if (Input.GetKeyDown(KeyCode.R)) Do("reload");
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Do("fire");
            if (Input.GetKeyDown(KeyCode.F)) Do("ally1");
            if (Input.GetKeyDown(KeyCode.G)) Do("ally2");
            if (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.KeypadPlus)) Do("zoomIn");
            if (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)) Do("zoomOut");
            if (Input.GetKeyDown(KeyCode.H)) Options.Hints = !Options.Hints;

            Hover = null;
            if (Rig.InCabin)
            {
                Ray r = Rig.CabinRay(Input.mousePosition);
                Hover = CabinModel.Raycast(r.origin.ToCore(), r.direction.ToCore(), out double u, out double v);
                if (Hover != null && Input.GetMouseButtonDown(0))
                {
                    if (Hover.Id == "aim") { if (p.ScreensOn && AimScreen.Pick(u, v, out double az, out double range) && p.SelectAt(az, range) != null) Sound.Click("blip"); }
                    else if (Hover.Id == "board") { AirTarget t = p.ScreensOn ? BoardScreen.Pick(World, u, v) : null; if (t != null) { Cabin.Picked = t; Sound.Click("blip"); } }
                    else if (Hover.Kind != ControlKind.Lamp && Hover.Kind != ControlKind.Gauge && Hover.Kind != ControlKind.Screen) { held = Hover.Id; Do(Hover.Id); }
                }
            }
            if (!Input.GetMouseButton(0)) held = null;
            if (held == "ask" || held == "lock" || held == "left" || held == "right") Cabin.Press(held);

            p.HoldAsk = Input.GetKey(KeyCode.E) || held == "ask";
            p.HoldLock = Input.GetKey(KeyCode.Space) || held == "lock";
            p.TurnInput = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) || held == "right" ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) || held == "left" ? 1 : 0);
            if (Input.GetKey(KeyCode.E)) Cabin.Press("ask");
            if (Input.GetKey(KeyCode.Space)) Cabin.Press("lock");
            if (p.TurnInput != 0) Cabin.Press(p.TurnInput > 0 ? "right" : "left");

            sirenWait -= Time.deltaTime;
            if (sirenWait < 0) { sirenWait = 1e9f; Sound.At("siren", World.Find("city").Pos.V(), 0.9f, 16000, World.Player.Pos.V()); }
        }

        /// <summary>Дія з пульта або з клавіатури.</summary>
        private void Do(string id)
        {
            PlayerStation p = World.Player;
            Cabin.Press(id);
            switch (id)
            {
                case "gen": p.Toggle(World, Sw.Generator); return;
                case "screens": p.Toggle(World, Sw.Screens); return;
                case "radar": p.Toggle(World, Sw.Radar); return;
                case "drive": p.Toggle(World, Sw.Drive); return;
                case "next": p.SelectNext(); Sound.Click("button"); return;
                case "drop": p.DropLock(World); p.Selected = null; Sound.Click("button"); return;
                case "reload": if (p.StartReload(World)) Sound.Click("reload"); else Sound.Click("denied"); return;
                case "fire": p.Fire(World); return;
                case "ally1": Order(0); return;
                case "ally2": Order(1); return;
                case "zoomIn": Cabin.Zoom = Mathf.Min(Cabin.Zoom * 1.5f, 8); Sound.Click("button"); return;
                case "zoomOut": Cabin.Zoom = Mathf.Max(Cabin.Zoom / 1.5f, 0.1f); Sound.Click("button"); return;
                default: Sound.Click("button"); return;
            }
        }

        private void Order(int i)
        {
            AirTarget t = Cabin.Picked ?? World.Player.Selected;
            if (i >= World.Allies.Count || t == null) { Sound.Click("denied"); return; }
            if (t.Identity == Identity.Friend) { Say("Це свій, не віддаю", EventKind.Denied); Sound.Click("denied"); return; }
            Sound.Click("button"); World.Allies[i].Assign(World, t);
        }

        private void Say(string text, EventKind kind) { Log.Add(new Line { Text = text, Left = 7, Kind = kind }); if (Log.Count > 7) Log.RemoveAt(0); }

        private void Drain()
        {
            Vector3 ear = Rig.InCabin ? World.Player.Pos.V() : Rig.Main.transform.position;
            while (World.Events.Count > 0)
            {
                SimEvent e = World.Events.Dequeue(); Vector3 at = e.Pos.V();
                if (Phase == Phase.Playing && e.Text != null) Say(e.Text, e.Kind);
                if (Phase == Phase.Playing) Sound.Say(e.Voice);
                float size = e.Target == null ? 1 : Mathf.Clamp((float)e.Target.Type.Length / 9f, 0.8f, 2.4f);
                switch (e.Kind)
                {
                    case EventKind.Switch: Sound.Click("switch"); break;
                    case EventKind.Denied: if (Phase == Phase.Playing) Sound.Click("denied"); break;
                    case EventKind.Locked: if (Phase == Phase.Playing) Sound.Click("relay"); break;
                    case EventKind.Launch:
                        bool mine = e.Missile.Owner == World.Player;
                        fx.LaunchBlast(at, e.Missile.Dir.V(), (float)World.Terrain.Height(at.x, at.z));
                        Sound.At("launch", at, 1, 12000, ear);
                        if (!mine) break;
                        station.Kick(); Rig.Shake = 1;
                        if (Phase == Phase.Playing && Options.FollowMissile && !Rig.InCabin) { Rig.Watch(e.Missile); Rig.View = View.Missile; }
                        break;
                    case EventKind.Hit: fx.Explosion(at, size, e.Target.Velocity.V(), false); Sound.At("explosion_far", at, 1, 32000, ear); break;
                    case EventKind.Miss: case EventKind.Wasted: fx.Explosion(at, 0.7f, Vector3.zero, false); Sound.At("explosion_far", at, 0.7f, 26000, ear); break;
                    case EventKind.Crash: fx.Explosion(at, size * 1.2f, Vector3.zero, true); fx.AddPlume(at, 4, 8, 90, false); Sound.At("explosion_far", at, 0.9f, 22000, ear); break;
                    case EventKind.Impact:
                        fx.Explosion(at, 2.4f, Vector3.zero, true);
                        bool near = Vector3.Distance(at, ear) < 700; Sound.At(near ? "explosion_near" : "explosion_far", at, 1, 26000, ear); if (near) Rig.Shake = 2;
                        break;
                }
            }
        }
    }

    /// <summary>Налаштування й рекорди. Лежать у PlayerPrefs.</summary>
    public sealed class Settings
    {
        public float Volume = 0.8f, Mouse = 1;
        public int Quality = 1;
        public bool Hints = true, FollowMissile = true;

        public static Settings Load() => new Settings
        {
            Volume = PlayerPrefs.GetFloat("volume", 0.8f), Mouse = PlayerPrefs.GetFloat("mouse", 1), Quality = PlayerPrefs.GetInt("quality", 1),
            Hints = PlayerPrefs.GetInt("hints", 1) == 1, FollowMissile = PlayerPrefs.GetInt("follow", 1) == 1
        };

        public void Apply()
        {
            AudioListener.volume = Volume;
            PlayerPrefs.SetFloat("volume", Volume); PlayerPrefs.SetFloat("mouse", Mouse); PlayerPrefs.SetInt("quality", Quality);
            PlayerPrefs.SetInt("hints", Hints ? 1 : 0); PlayerPrefs.SetInt("follow", FollowMissile ? 1 : 0);
            PlayerPrefs.Save();
        }

        public int Stars(Mission m) => PlayerPrefs.GetInt("stars_" + m.Id, 0);
        public int Best(Mission m) => PlayerPrefs.GetInt("best_" + m.Id, 0);

        public void Record(Mission m, GameWorld w)
        {
            if (w.Stars() > Stars(m)) PlayerPrefs.SetInt("stars_" + m.Id, w.Stars());
            if (w.Stats.Score > Best(m) && (m.Endless || w.Outcome == Outcome.Won)) PlayerPrefs.SetInt("best_" + m.Id, w.Stats.Score);
            PlayerPrefs.Save();
        }
    }
}
