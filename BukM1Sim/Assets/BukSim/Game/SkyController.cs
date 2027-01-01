using BukSim.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BukSim.Game
{
    /// <summary>Сонце, небо, серпанок, спалахи й постобробка. Роздає глобальні змінні шейдерам.</summary>
    public sealed class SkyController : MonoBehaviour
    {
        private Light sun;
        private Volume volume;
        private ColorAdjustments grade;
        private FilmGrain grain;
        private Vignette vignette;
        private SkyModel model;
        private readonly Vector4[] flashPos = new Vector4[2], flashCol = new Vector4[2];
        private readonly Color[] flash = new Color[2];
        private readonly float[] flashLeft = new float[2], flashTime = { 1, 1 };
        public SkyModel Model => model;
        public static SkyController I { get; private set; }

        private void Awake()
        {
            I = this;
            sun = new GameObject("Сонце").AddComponent<Light>();
            sun.transform.SetParent(transform, false);
            sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.shadowStrength = 1;
            sun.shadowBias = 0.05f; sun.shadowNormalBias = 0.6f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = Lib.NewMaterial("Sky");
            RenderSettings.fog = false;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Color.black;

            volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true; volume.priority = 10;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            volume.profile = profile;
            var tone = profile.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            var bloom = profile.Add<Bloom>(); bloom.threshold.Override(1.1f); bloom.intensity.Override(0.55f); bloom.scatter.Override(0.68f); bloom.highQualityFiltering.Override(true);
            grade = profile.Add<ColorAdjustments>(); grade.postExposure.Override(0f); grade.contrast.Override(6f); grade.saturation.Override(-6f);
            vignette = profile.Add<Vignette>(); vignette.intensity.Override(0.2f); vignette.smoothness.Override(0.5f);
            grain = profile.Add<FilmGrain>(); grain.intensity.Override(0.12f);
        }

        public void Apply(double hour, Weather weather)
        {
            model = SkyModel.At(hour, weather);
            Shader.SetGlobalVector("_BukSkyTop", C(model.Top)); Shader.SetGlobalVector("_BukSkyHor", C(model.Horizon));
            Shader.SetGlobalVector("_BukGround", C(model.Ground)); Shader.SetGlobalVector("_BukSunCol", C(model.Sun));
            Vector3 d = model.SunDir.V();
            Shader.SetGlobalVector("_BukSunDir", d);
            Shader.SetGlobalVector("_BukHaze", new Vector4((float)model.HazeDensity, 1f / 1600, 0, 0));
            sun.transform.rotation = Quaternion.LookRotation(-d, Vector3.up);
            sun.color = Color.white; sun.intensity = 1; // колір бере шейдер, Light потрібен для тіней
        }

        private static Vector4 C(double[] c) => new Vector4((float)c[0], (float)c[1], (float)c[2], 1);

        /// <summary>У кабіні своя витримка: світло плафонів однакове вдень і вночі.</summary>
        public void SetView(bool cabin)
        {
            if (model == null) return;
            grade.postExposure.value = cabin ? 0.35f : (float)model.Exposure;
            vignette.intensity.value = cabin ? 0.3f : 0.2f;
            grain.intensity.value = cabin ? 0.1f : 0.1f + 0.25f * (float)model.Night;
        }

        /// <summary>Спалах, що освітлює все навколо: пуск, вибух, факел ракети.</summary>
        public void Flash(int slot, Vector3 pos, Color color, float radius, float seconds)
        {
            flashPos[slot] = new Vector4(pos.x, pos.y, pos.z, radius);
            flash[slot] = color; flashLeft[slot] = flashTime[slot] = Mathf.Max(seconds, 0.02f);
        }

        private void LateUpdate()
        {
            for (int i = 0; i < 2; i++)
            {
                flashLeft[i] = Mathf.Max(0, flashLeft[i] - Time.deltaTime);
                float k = flashLeft[i] / flashTime[i];
                flashCol[i] = (Vector4)flash[i] * (k * k);
                if (flashPos[i].w < 1) flashPos[i].w = 1;
            }
            Shader.SetGlobalVectorArray("_BukFlashPos", flashPos); Shader.SetGlobalVectorArray("_BukFlashCol", flashCol);
            if (model != null) Shader.SetGlobalVector("_BukSky", new Vector4((float)model.Night, (float)model.Cloud, Time.time, 0));
        }
    }
}
