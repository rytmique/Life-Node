using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Установка: корпус, башта, стріла, ракети на напрямних, машина заряджання.</summary>
    public sealed class LauncherView : MonoBehaviour
    {
        private Launcher launcher;
        private Transform hull, turret, arm, loader;
        private readonly GameObject[] rails = new GameObject[Launcher.Rails];
        private float kick, loaderAt;
        public Transform Turret => turret;
        public Transform Arm => arm;

        public void Init(Launcher l, bool player)
        {
            launcher = l;
            transform.position = l.Pos.V();
            hull = MeshFactory.Spawn("telarHull", VehicleModels.TelarHull, transform).transform;
            hull.localRotation = Quaternion.Euler(0, player ? 8 : (float)l.TurretAz, 0);
            turret = new GameObject("Башта").transform; turret.SetParent(transform, false); turret.localPosition = new Vector3(0, (float)VehicleModels.DeckY, 0);
            MeshFactory.Spawn("telarTurret", VehicleModels.TelarTurret, turret);
            arm = new GameObject("Стріла").transform; arm.SetParent(turret, false);
            arm.localPosition = new Vector3(0, (float)(Launcher.PivotUp - VehicleModels.DeckY), -(float)Launcher.PivotBack);
            MeshFactory.Spawn("telarArm", VehicleModels.TelarArm, arm);
            for (int i = 0; i < rails.Length; i++)
            {
                rails[i] = MeshFactory.Spawn("missile", VehicleModels.BukMissile, arm);
                rails[i].transform.localPosition = new Vector3((float)((i - 1.5) * Launcher.RailStep), (float)Launcher.MissileUp, (float)Launcher.MissileAhead);
            }
            if (!player) return;
            MeshFactory.Spawn("props", VehicleModels.PositionProps, transform).transform.localPosition = new Vector3(0, 0.02f, 0);
            loader = MeshFactory.Spawn("loader", VehicleModels.LoaderTruck, transform).transform; loader.gameObject.SetActive(false);
        }

        public void Kick() => kick = 1;

        public void Sync()
        {
            kick = Mathf.MoveTowards(kick, 0, Time.deltaTime * 1.6f);
            float rock = Mathf.Sin(kick * 14) * kick * kick * 1.1f;
            turret.localRotation = Quaternion.Euler(rock, (float)launcher.TurretAz, 0);
            arm.localRotation = Quaternion.Euler(-(float)launcher.ArmPitch, 0, 0);
            hull.localPosition = new Vector3(0, rock * 0.02f, 0);
            for (int i = 0; i < rails.Length; i++) if (rails[i].activeSelf != launcher.Loaded[i]) rails[i].SetActive(launcher.Loaded[i]);

            if (loader == null) return;
            // заряджальна машина під'їжджає ззаду, стоїть і від'їжджає
            float want = launcher.Reloading && launcher.ReloadLeft > 6 ? 1 : 0;
            loaderAt = Mathf.MoveTowards(loaderAt, want, Time.deltaTime / 9);
            loader.gameObject.SetActive(loaderAt > 0.001f);
            if (loaderAt <= 0.001f) return;
            float e = Mathf.SmoothStep(0, 1, loaderAt), x = 4.6f + (1 - e) * 2, z = -Mathf.Lerp(95, 4, e);
            Vector3 at = transform.position + new Vector3(x, 0, z);
            at.y = (float)GameRoot.I.World.Terrain.Height(at.x, at.z); loader.position = at; loader.rotation = Quaternion.identity;
        }
    }
}
