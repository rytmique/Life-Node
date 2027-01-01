using System;
using System.IO;
using BukSim.Core;

/// <summary>Знімки екранів у PPM, щоб подивитись на них без Unity.</summary>
static class Shots
{
    public static BakedFont Font(string name) => new BakedFont(File.ReadAllBytes(Path.Combine(Root(), "Assets/BukSim/Resources/Display", name + ".bytes")));

    public static string Root()
    {
        string d = Directory.GetCurrentDirectory();
        while (d != null && !Directory.Exists(Path.Combine(d, "Assets/BukSim"))) d = Path.GetDirectoryName(d);
        return d ?? throw new Exception("запускай із папки BukM1Sim");
    }

    public static void Run(string dir)
    {
        Directory.CreateDirectory(dir);
        BakedFont crt = Font("font_crt"), label = Font("font_label");
        var w = new GameWorld(Missions.All.Find(m => m.Id == "massive"), 4);
        var bot = new AutoPlayer();
        for (int i = 0; i < 20 * 176; i++) { bot.Step(w, 0.05); w.Step(0.05); }
        for (int i = 0; i < 2000 && w.Player.Locked == null; i++) { bot.Step(w, 0.05); w.Step(0.05); }
        var aim = new AimScreen(crt); aim.Draw(w); Save(dir, "aim", aim.Px, 0x58FF7A);
        var board = new BoardScreen(crt); board.Draw(w, w.Board.Blips.Count > 0 ? w.Board.Blips[0].Target : null); Save(dir, "board", board.Px, 0xFFB238);
        var s = new SightOverlay(crt); s.Draw(w, 34, 12, 20); Save(dir, "sight", s.Px, 0xFFF2D8);
        for (int p = 0; p < 2; p++)
        {
            ColorCanvas c = PanelPainter.Draw(p, label);
            using var f = File.Create(Path.Combine(dir, "panel" + p + ".ppm"));
            Head(f, c.W, c.H);
            var row = new byte[c.W * c.H * 3];
            for (int i = 0; i < c.W * c.H; i++) { row[i * 3] = c.Px[i * 4]; row[i * 3 + 1] = c.Px[i * 4 + 1]; row[i * 3 + 2] = c.Px[i * 4 + 2]; }
            f.Write(row);
        }
    }

    static void Head(Stream f, int w, int h) => f.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {w} {h} 255\n"));

    static void Save(string dir, string name, GlowCanvas c, int rgb)
    {
        using var f = File.Create(Path.Combine(dir, name + ".ppm"));
        Head(f, c.W, c.H);
        var o = new byte[c.Px.Length * 3];
        for (int i = 0; i < c.Px.Length; i++)
        {
            double v = c.Px[i] / 255.0;
            for (int k = 0; k < 3; k++) o[i * 3 + k] = (byte)Math.Min(255, 8 + v * ((rgb >> (16 - k * 8)) & 255) + Math.Max(0, v - 0.75) * 200);
        }
        f.Write(o);
    }
}
