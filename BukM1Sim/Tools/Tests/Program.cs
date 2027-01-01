using System;
using System.Collections.Generic;
using BukSim.Core;

// dotnet run -- test | balance
static class Program
{
    static int failed, passed;

    static void Check(bool ok, string what)
    {
        if (ok) { passed++; return; }
        failed++;
        Console.WriteLine("  ПРОВАЛ: " + what);
    }

    static int Main(string[] args)
    {
        string mode = args.Length > 0 ? args[0] : "test";
        if (mode == "balance") { Balance(); return 0; }
        if (mode == "losses") { Losses(); return 0; }
        if (mode == "shots") { Shots.Run(args[1]); return 0; }
        if (mode == "mesh") { MeshExport.Run(args[1]); return 0; }
        RulesTests();
        MeshTests();
        Console.WriteLine($"пройшло {passed}, впало {failed}");
        return failed == 0 ? 0 : 1;
    }

    static GameWorld World(string id, ulong seed = 1) => new GameWorld(Missions.All.Find(m => m.Id == id), seed);

    static void Run(GameWorld w, double seconds, Action<GameWorld> each = null)
    {
        for (double t = 0; t < seconds; t += 0.05) { each?.Invoke(w); w.Step(0.05); }
    }

    static void PowerUp(GameWorld w)
    {
        w.Player.Toggle(w, Sw.Generator); Run(w, 5);
        w.Player.Toggle(w, Sw.Screens); w.Player.Toggle(w, Sw.Radar); w.Player.Toggle(w, Sw.Drive); Run(w, 4);
    }

    static void MeshTests()
    {
        foreach (var p in MeshExport.Everything())
        {
            MeshData m = p.Value();
            bool finite = true, unit = true, index = true;
            foreach (Vec3 v in m.Pos) if (double.IsNaN(v.x + v.y + v.z) || Math.Abs(v.x) > 400 || Math.Abs(v.y) > 400) finite = false;
            foreach (Vec3 v in m.Nrm) if (Math.Abs(v.Magnitude - 1) > 0.01) unit = false;
            foreach (var q in m.Parts.Values) foreach (int i in q) if (i < 0 || i >= m.Pos.Count) index = false;
            Check(m.Triangles > 10 && finite && unit && index && m.Uv.Count == m.Pos.Count * 2, "меш справний: " + p.Key);
        }
        foreach (ConsoleControl c in ConsoleLayout.All)
        {
            Vec3 at = CabinModel.Panel(c.Panel).At(c.X, c.Y);
            ConsoleControl hit = CabinModel.Raycast(Vec3.Zero, at.Normalized, out double u, out double v);
            Check(hit == c, $"клік по центру {c.Id} ловить саме його, а не {hit?.Id}");
        }
        Check(PanelPainter.Buttons().Count <= PanelPainter.CapCols * PanelPainter.CapRows, "усі кнопки влазять в атлас");
        var l = new Launcher("т", Vec3.Zero, 90) { ArmPitch = 30 };
        l.RailPose(0, out Vec3 pos, out Vec3 dir);
        Check(pos.z > 0.8 && pos.y > 3.5 && dir.x > 0.8, "ліва ракета зліва від напрямку стрільби");
    }

    static void RulesTests()
    {
        GameWorld w = World("training");
        w.Player.Toggle(w, Sw.Radar);
        Check(!w.Player.Switches[(int)Sw.Radar], "радар не вмикається без генератора");
        PowerUp(w);
        Check(w.Player.RadarOn && w.Player.ScreensOn, "після вмикання все працює");
        Check(w.Player.Fire(w) == null && w.Player.Ready == 4, "без захвату пуску нема");

        Run(w, 30);
        w.Player.SelectNext();
        Check(w.Player.Selected != null, "мішень видно на екрані");
        w.Player.HoldAsk = true; Run(w, 2); w.Player.HoldAsk = false;
        Check(w.Player.Selected?.Identity == Identity.Enemy, "запит визначає чужого");
        w.Player.HoldLock = true; Run(w, 2.5); w.Player.HoldLock = false;
        Check(w.Player.Locked != null, "захват береться утриманням");
        Run(w, 5);
        Check(w.Player.WhyNot() == null, "готовий до пуску: " + w.Player.WhyNot());
        Missile m = w.Player.Fire(w);
        Check(m != null && w.Player.Ready == 3, "ракета пішла з напрямної");
        int shots = w.Stats.Shots;
        Run(w, 60);
        Check(m.Gone, "ракета закінчила політ");
        Check(w.Stats.Shots == shots, "сама гра не стріляє");

        w = World("training"); PowerUp(w); Run(w, 30); w.Player.SelectNext();
        w.Player.HoldLock = true; Run(w, 3); w.Player.HoldLock = false; Run(w, 5);
        m = w.Player.Fire(w); Run(w, 3);
        w.Player.Toggle(w, Sw.Radar); Run(w, 6);
        Check(m != null && m.Gone && w.Stats.Kills == 0, "вимкнув радар: ракета втрачена");

        w = World("friends"); PowerUp(w);
        AirTarget fr = null;
        Run(w, 20, x => { foreach (AirTarget t in x.Targets) if (t.Type.Side == Side.Friend) fr = t; });
        w.Identify(fr); w.Player.Locked = fr; w.Player.RadarOn.ToString();
        Check(w.Player.WhyNot().StartsWith("Це свій"), "по своєму пуск заблоковано");

        w = World("hunter"); PowerUp(w); bool seen = false;
        Run(w, 200, x => { foreach (AirTarget t in x.Targets) if (t.Type.Id == "seeker") seen = true; });
        Check(seen, "мисливець стріляє по ввімкненому радару");
        Check(w.Outcome == Outcome.Lost && !w.Player.Alive, "не вимкнув радар: установку втрачено");

        w = World("hunter"); PowerUp(w);
        Run(w, 130, x =>
        {
            foreach (AirTarget t in x.Targets)
                if (t.Type.Id == "seeker" && x.Player.Switches[(int)Sw.Radar]) x.Player.Toggle(x, Sw.Radar);
        });
        Check(w.Player.Alive, "вимкнув радар: установка ціла");

        w = World("night_drones");
        Run(w, 700);
        Check(w.Stats.Leaked > 0 && w.Find("substation").Health < 100, "без оборони цілі долітають");

        w = World("bombers"); Run(w, 25);
        Check(w.Allies.Count == 2, "є союзники");
        Check(w.Allies[0].Assign(w, w.Targets[0]), "союзник приймає ціль");
        int before = w.Stats.Shots; Run(w, 150);
        Check(w.Stats.Shots > before, "союзник стріляє");

        for (int i = 0; i < 2; i++)
        {
            var a = World("massive", 5); var b = World("massive", 5);
            var ba = new AutoPlayer(); var bb = new AutoPlayer();
            Run(a, 200, x => ba.Step(x, 0.05)); Run(b, 200, x => bb.Step(x, 0.05));
            Check(a.Stats.Score == b.Stats.Score && a.Stats.Shots == b.Stats.Shots, "однакове зерно, однакова гра");
        }

        foreach (Mission q in Missions.All)
        {
            if (q.Endless) continue;
            w = World(q.Id, 3); var bot = new AutoPlayer();
            Run(w, 1500, x => bot.Step(x, 0.05));
            Check(w.Outcome != Outcome.Running, "місія завершується: " + q.Title);
            foreach (AirTarget t in w.Targets) Check(!double.IsNaN(t.Pos.x), "координати справжні");
        }
    }

    /// <summary>Куди діваються ракети: влучання, промахи, втрачені й чому.</summary>
    static void Losses()
    {
        foreach (string id in new[] { "night_drones", "hunter", "cruise" })
        {
            var sum = new SortedDictionary<string, int>();
            for (int i = 0; i < 10; i++)
            {
                GameWorld w = World(id, (ulong)(100 + i)); var bot = new AutoPlayer();
                while (w.Outcome == Outcome.Running && w.Time < 1800)
                {
                    bot.Step(w, 0.05); w.Step(0.05);
                    while (w.Events.Count > 0)
                    {
                        SimEvent e = w.Events.Dequeue();
                        if (e.Kind != EventKind.Hit && e.Kind != EventKind.Miss && e.Kind != EventKind.Wasted) continue;
                        string k = e.Kind.ToString();
                        if (e.Kind == EventKind.Wasted)
                            k += (e.Missile.Lost ? " без захвату" : w.Terrain.Agl(e.Missile.Pos) < 2 ? " у землю" : " за часом") + " " + e.Missile.Target.Type.Id;
                        sum[k] = sum.TryGetValue(k, out int c) ? c + 1 : 1;
                    }
                }
            }
            Console.WriteLine(id); foreach (var k in sum) Console.WriteLine("   " + k.Value + "x " + k.Key);
        }
    }

    static void Balance()
    {
        foreach (Mission q in Missions.All)
        {
            int n = 20, won = 0, stars = 0; double score = 0, time = 0, acc = 0, waves = 0;
            var why = new Dictionary<string, int>();
            for (int i = 0; i < n; i++)
            {
                GameWorld w = World(q.Id, (ulong)(100 + i)); var bot = new AutoPlayer();
                while (w.Outcome == Outcome.Running && w.Time < 1800) { bot.Step(w, 0.05); w.Step(0.05); w.Events.Clear(); }
                if (w.Outcome == Outcome.Won) won++;
                else { string k = w.Outcome + " " + w.OutcomeReason; why[k] = why.TryGetValue(k, out int c) ? c + 1 : 1; }
                stars += w.Stars(); score += w.Stats.Score; time += w.Time; acc += w.Stats.Accuracy; waves += w.WaveNumber;
            }
            Console.WriteLine($"{q.Title,-22} виграно {won}/{n}  зірок {stars / (double)n:0.0}  очок {score / n:0}  час {time / n:0} с  влучність {acc / n:0.00}  хвиль {waves / n:0.0}");
            foreach (var k in why) Console.WriteLine("      " + k.Value + "x " + k.Key);
        }
    }
}
