using System.Collections.Generic;
using BukSim.Core;
using UnityEngine;

namespace BukSim.Game
{
    /// <summary>Звук: у кабіні глухо й гуде апаратура, надворі вітер і грім пусків із запізненням за відстанню.</summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private readonly Dictionary<string, List<AudioClip>> voices = new Dictionary<string, List<AudioClip>>();
        private readonly Queue<AudioClip> queue = new Queue<AudioClip>();
        private readonly List<AudioSource> pool = new List<AudioSource>();
        private AudioSource voice, turbine, fans, wind, rocket, tone, alarm, ui;
        private AudioLowPassFilter muffle;
        private readonly System.Random rnd = new System.Random();
        private float pause;

        public void Init(AudioListener ear)
        {
            foreach (AudioClip c in Resources.LoadAll<AudioClip>("Audio/Voice"))
            {
                string key = c.name.Substring(0, c.name.LastIndexOf('_'));
                if (!voices.TryGetValue(key, out List<AudioClip> l)) voices[key] = l = new List<AudioClip>();
                l.Add(c);
            }
            voice = Flat(); voice.priority = 0; ui = Flat();
            turbine = Loop("turbine_loop"); fans = Loop("fans_loop"); wind = Loop("wind_loop"); rocket = Loop("rocket_loop"); tone = Loop("lock_loop"); alarm = Loop("alarm_loop");
            // глушиться лише зовнішній світ, рація лишається чіткою
            muffle = ear.gameObject.AddComponent<AudioLowPassFilter>(); muffle.cutoffFrequency = 22000;
            foreach (AudioSource s in new[] { voice, ui, fans, tone, alarm }) s.bypassListenerEffects = true;
            for (int i = 0; i < 14; i++) { AudioSource s = Flat(); pool.Add(s); }
        }

        private AudioSource Flat() { var s = gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; return s; }

        private AudioSource Loop(string clip)
        {
            AudioSource s = Flat(); s.clip = Clip(clip); s.loop = true; s.volume = 0; s.Play(); return s;
        }

        private static AudioClip Clip(string n) => Lib.Get<AudioClip>("Audio/Sfx/" + n);

        public void Click(string clip, float volume = 0.8f) => ui.PlayOneShot(Clip(clip), volume);

        public void Say(string key)
        {
            if (key == null || !voices.TryGetValue(key, out List<AudioClip> l)) return;
            if (queue.Count > 2) queue.Dequeue();
            queue.Enqueue(l[rnd.Next(l.Count)]);
        }

        public void Hush() { queue.Clear(); voice.Stop(); }

        /// <summary>Звук у точці світу. Далекий приходить пізніше, як справжній грім.</summary>
        public void At(string clip, Vector3 pos, float volume, float reach, Vector3 ear, float pitch = 1)
        {
            float d = Vector3.Distance(pos, ear);
            if (d > reach) return;
            AudioSource s = pool.Find(q => !q.isPlaying) ?? pool[0];
            // усі джерела на одному об'єкті, тому відстань рахуємо самі
            s.clip = Clip(clip); s.pitch = pitch * Random.Range(0.95f, 1.05f);
            float k = 1 - d / reach; s.volume = volume * k * k;
            s.PlayDelayed(Mathf.Min(d / 343f, 14));
        }

        public void Tick(float dt, GameWorld w, CameraRig cam, AirView air, bool active)
        {
            pause -= dt;
            if (!voice.isPlaying && pause <= 0 && queue.Count > 0) { voice.clip = queue.Dequeue(); voice.Play(); pause = 0.12f; }
            bool cabin = cam.InCabin; PlayerStation p = w.Player;
            float power = (float)p.Ready01[0], near = cabin ? 1 : Mathf.Clamp01(1 - Vector3.Distance(cam.Main.transform.position, p.Pos.V()) / 220);
            muffle.cutoffFrequency = Mathf.Lerp(muffle.cutoffFrequency, cabin ? 1100 : 22000, dt * 8);
            Fade(turbine, power * near * (cabin ? 0.5f : 0.75f), dt); turbine.pitch = 0.35f + 0.65f * power;
            Fade(fans, cabin && active ? 0.1f + 0.35f * power : 0, dt);
            Fade(wind, cabin ? 0.05f : 0.38f, dt);

            float loud = 0;
            foreach (Missile m in w.Missiles)
            {
                if (!m.Burning) continue;
                float d = Vector3.Distance(m.Pos.V(), cam.Main.transform.position); loud = Mathf.Max(loud, cabin ? 0.35f * Mathf.Clamp01(1 - (float)m.Age / 4) : Mathf.Clamp01(1 - d / 5200));
            }
            Fade(rocket, loud * loud, dt);
            Fade(tone, active && cabin && p.Locked != null ? 0.05f : 0, dt);
            bool seeker = false;
            foreach (AirTarget t in w.Targets) if (t.InFight && t.Goal != null && t.Goal.Id == "player" && !t.Blinded) seeker = true;
            Fade(alarm, active && seeker ? 0.3f : 0, dt);
        }

        private static void Fade(AudioSource s, float v, float dt) => s.volume = Mathf.MoveTowards(s.volume, v, dt * 2.5f);
    }
}
