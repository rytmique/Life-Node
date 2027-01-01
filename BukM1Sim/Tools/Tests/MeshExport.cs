using System;
using System.Collections.Generic;
using System.IO;
using BukSim.Core;

/// <summary>Вивантажує моделі у простий двійковий формат для перегляду поза Unity.</summary>
static class MeshExport
{
    public static Dictionary<string, Func<MeshData>> Everything()
    {
        var d = new Dictionary<string, Func<MeshData>>
        {
            ["hull"] = VehicleModels.TelarHull, ["turret"] = VehicleModels.TelarTurret, ["arm"] = VehicleModels.TelarArm, ["missile"] = VehicleModels.BukMissile,
            ["props"] = VehicleModels.PositionProps, ["kupol"] = VehicleModels.KupolHull, ["kupolAnt"] = VehicleModels.KupolAntenna, ["cp"] = VehicleModels.CommandPost, ["loader"] = VehicleModels.LoaderTruck,
            ["block"] = () => SceneryModels.Block(9, 3, 1), ["house"] = () => SceneryModels.House(1), ["plant"] = SceneryModels.PowerPlant, ["substation"] = SceneryModels.Substation, ["pylon"] = SceneryModels.Pylon, ["tree"] = () => SceneryModels.Tree(1),
            ["cabin"] = CabinModel.Static, ["toggle"] = CabinModel.ToggleHandle, ["fireCap"] = CabinModel.FireCap
        };
        foreach (TargetType t in TargetTypes.All) { string m = t.Model; d["air_" + m] = () => AircraftModels.Build(m); }
        return d;
    }

    public static void Run(string dir)
    {
        Directory.CreateDirectory(dir);
        foreach (var p in Everything())
        {
            MeshData m = p.Value();
            using var w = new BinaryWriter(File.Create(Path.Combine(dir, p.Key + ".bin")));
            w.Write(m.Pos.Count); w.Write(m.Parts.Count);
            foreach (Vec3 v in m.Pos) { w.Write((float)v.x); w.Write((float)v.y); w.Write((float)-v.z); }
            foreach (Vec3 v in m.Nrm) { w.Write((float)v.x); w.Write((float)v.y); w.Write((float)-v.z); }
            foreach (float f in m.Uv) w.Write(f);
            foreach (var q in m.Parts) { w.Write((int)q.Key); w.Write(q.Value.Count); for (int i = 0; i < q.Value.Count; i += 3) { w.Write(q.Value[i]); w.Write(q.Value[i + 2]); w.Write(q.Value[i + 1]); } }
            Console.WriteLine($"{p.Key,-18} {m.Pos.Count,7} вершин {m.Triangles,7} трикутників");
        }
    }
}
