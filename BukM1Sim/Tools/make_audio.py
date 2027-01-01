"""Звуки гри з нуля (numpy) і радіоголоси (Piper TTS, український голос, набір даних Apache 2.0)."""
import os, subprocess, sys, tempfile, wave
import numpy as np
import soundfile as sf
from scipy import signal as sg

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/BukSim/Resources/Audio"); SR = 44100
r = np.random.default_rng(7)
T = lambda s: np.arange(int(s * SR)) / SR
white = lambda s: r.standard_normal(int(s * SR))
def band(x, lo, hi, sr=SR, o=2):
    if lo: x = sg.sosfilt(sg.butter(o, lo, "hp", fs=sr, output="sos"), x)
    if hi: x = sg.sosfilt(sg.butter(o, hi, "lp", fs=sr, output="sos"), x)
    return x
def loop(x, f=0.5):
    n = int(f * SR); w = np.linspace(0, 1, n); y = x[n:].copy(); y[-n:] = y[-n:] * np.sqrt(1 - w) + x[:n] * np.sqrt(w); return y
def save(name, x, peak=0.85, sr=SR):
    x = np.asarray(x, np.float64); x = x / (np.abs(x).max() + 1e-9) * peak; p = os.path.join(OUT, name + ".ogg"); os.makedirs(os.path.dirname(p), exist_ok=True)
    with sf.SoundFile(p, "w", sr, 1, format="OGG", subtype="VORBIS") as f:
        for i in range(0, len(x), 8192): f.write(x[i:i + 8192].astype(np.float32))
env = lambda t, a, d: np.clip(t / a, 0, 1) * np.exp(-np.maximum(t - a, 0) / d)

def sfx():
    t = T(6.5); hum = sum(np.sin(2 * np.pi * f * t + p) * a for f, a, p in [(50, .5, 0), (100, .8, 1), (150, .25, 2), (200, .3, .5), (400, .25, 1.4), (800, .07, 0)])
    whine = np.sin(2 * np.pi * 2650 * t + 2 * np.sin(2 * np.pi * 0.7 * t)) * .07 + np.sin(2 * np.pi * 5300 * t) * .02
    save("Sfx/turbine_loop", loop(hum * .5 + whine + band(white(6.5), 120, 900) * .35 + band(white(6.5), 2000, 6000) * .05), .6)
    save("Sfx/fans_loop", loop(band(white(5.5), 200, 1600) + np.sin(2 * np.pi * 190 * T(5.5)) * .12 + np.sin(2 * np.pi * 400 * T(5.5)) * .1), .4)
    w = band(white(13), 60, 700) * (1 + .7 * np.sin(2 * np.pi * T(13) / 6.5)); save("Sfx/wind_loop", loop(w + band(white(13), 1500, 5000) * .07, 1), .5)
    t = T(9); crack = band(white(9), 300, 9000) * env(t, .004, .09) * 1.6; roar = band(white(9), 30, 420, o=3) * 3.4 * env(t, .05, 2.3) + band(white(9), 400, 3500) * .55 * env(t, .03, 1.5)
    crk = band(white(9) * (r.random(len(t)) < .004) * 26, 120, 4000) * env(t, .2, 2.2); save("Sfx/launch", np.tanh((crack + roar + crk) * 1.5), .95)
    save("Sfx/rocket_loop", loop(np.tanh((band(white(4.5), 35, 500, o=3) * 3 + band(white(4.5), 500, 4000) * .5) * 1.2)), .8)
    for nm, d, lo, br in [("explosion_near", 5, 24, 5000), ("explosion_far", 7, 20, 420)]:
        t = T(d); x = band(white(d), lo, br) * env(t, .003 if d == 5 else .06, d / 6) * 2; x += np.sin(2 * np.pi * (34 * t + 26 * np.exp(-t * 5) / -5)) * env(t, .01, d / 7) * 1.6; x += band(white(d), 30, 200, o=3) * env(t, .3, d / 3) * 1.5; save("Sfx/" + nm, np.tanh(x * 1.4), .95)
    t = T(.12); save("Sfx/switch", band(white(.12), 900, 9000) * env(t, .0005, .006) + np.sin(2 * np.pi * 320 * t) * env(t, .001, .015) * .8 + np.roll(band(white(.12), 1500, 9000) * env(t, .0005, .004), int(.03 * SR)) * .6, .7)
    t = T(.08); save("Sfx/button", band(white(.08), 500, 5000) * env(t, .0005, .008) + np.sin(2 * np.pi * 210 * t) * env(t, .001, .012), .55)
    t = T(.9); save("Sfx/relay", (band(white(.9), 300, 4000) * env(t, .001, .02) + np.roll(band(white(.9), 200, 2500) * env(t, .001, .05), int(.13 * SR)) * 1.2 + np.sin(2 * np.pi * 50 * t) * env(t, .05, .25) * .6), .7)
    t = T(1.0); save("Sfx/lock_loop", np.sign(np.sin(2 * np.pi * 760 * t)) * .25 + np.sin(2 * np.pi * 760 * t) * .4, .3)
    t = T(.1); save("Sfx/blip", np.sin(2 * np.pi * 1180 * t) * env(t, .003, .03), .35)
    t = T(.34); save("Sfx/denied", np.sign(np.sin(2 * np.pi * 185 * t)) * np.where((t < .12) | (t > .18), 1, 0) * .4, .35)
    t = T(1.2); save("Sfx/alarm_loop", np.sin(2 * np.pi * np.where((t % .3) < .15, 940, 700) * t) * .5 + np.sign(np.sin(2 * np.pi * np.where((t % .3) < .15, 940, 700) * t)) * .15, .4)
    t = T(17); f = np.interp(t, [0, 4, 9, 13, 17], [120, 430, 430, 250, 120]); ph = 2 * np.pi * np.cumsum(f) / SR; s = sum(np.sin(ph * k) / k for k in range(1, 9)) + .5 * np.sin(ph * 1.02); d = np.zeros_like(s)
    for dl, g in [(.31, .5), (.57, .34), (.93, .2)]: n = int(dl * SR); d[n:] += s[:-n] * g
    save("Sfx/siren", band(s + d, 150, 1500) * np.clip(t / 1.5, 0, 1) * np.clip((17 - t) / 2, 0, 1), .6)
    t = T(2.4); x = np.zeros_like(t)
    for at, f0 in [(.0, 190), (.55, 260), (1.3, 170), (1.42, 320)]:
        n = int(at * SR); q = t[:len(t) - n]; x[n:] += sum(np.sin(2 * np.pi * f0 * k * q) * np.exp(-q * (7 + 3 * k)) for k in (1, 2.76, 5.4)) + band(r.standard_normal(len(q)), 300, 5000) * np.exp(-q * 40)
    save("Sfx/reload", x + band(white(2.4), 60, 260) * .5 * env(t, .4, 1), .75)

LINES = {
 "power_on": "Живлення є.", "no_power": "Нема живлення.", "radar_on": "Радар працює.", "radar_off": "Радар вимкнено.", "locked": ["Є захват.", "Захват є, тримаю."], "lock_lost": "Захват зірвано!",
 "launch": ["Пуск!", "Пуск! Ракета пішла."], "denied": "Не можна.", "kill": ["Ціль знищено!", "Є! Ціль падає.", "Влучили! Ціль знищено."], "miss": ["Промах.", "Промах, працюй далі."], "reloading": "Перезаряджаємо.", "reloaded": "Ракети на місці.",
 "friend": "Це свій. Не стріляти.", "foe": "Чужий. Працюй.", "friend_down": "Збито свого! Відставити!", "new_targets": ["Увага, нові цілі!", "Бачу групу цілей!"], "bombs": "Увага, скид бомб!", "friends_air": "У повітрі наші. Перевіряй запитом.",
 "seeker": "Ракета йде на радар! Вимикай радар!", "seeker_lost": "Ракета нас втратила.", "impact": "Є влучання по об'єкту!", "objective_lost": "Об'єкт втрачено.", "ally_ack": ["Прийняв, працюю.", "Зрозумів, беру ціль."], "ally_launch": "Пуск по цілі.",
 "mission_won": "Відбій тривоги. Небо чисте. Дякую за роботу!", "mission_lost": "Бій закінчено."}

def voices(models):
    from piper import PiperVoice
    pv = {k: PiperVoice.load(os.path.join(models, v)) for k, v in {"m": "uk_UA-oleksa-high.onnx", "f": "uk_UA-lada-medium.onnx"}.items()}
    for key, lines in LINES.items():
        for i, text in enumerate([lines] if isinstance(lines, str) else lines):
            who = "f" if key in ("new_targets", "bombs", "friends_air", "mission_won", "mission_lost", "objective_lost", "impact") else "m"
            tmp = tempfile.mktemp(".wav")
            with wave.open(tmp, "wb") as w: pv[who].synthesize_wav(text, w)
            x, sr = sf.read(tmp); os.remove(tmp); x = x / (np.abs(x).max() + 1e-9)
            # рація: вузька смуга, перевантаження, шипіння, клацання тангенти
            n0, n1 = int(.07 * sr), int(.16 * sr); y = np.concatenate([np.zeros(n0), x, np.zeros(n1)]); y = band(y, 380, 3100, sr, 3); y = np.tanh(y / (np.abs(y).max() + 1e-9) * 3.2) * .8
            h = band(r.standard_normal(len(y)), 500, 3400, sr) * .035; y = y + h; c = band(r.standard_normal(n0), 700, 4000, sr) * np.exp(-np.arange(n0) / (sr * .012)) * .5; y[:n0] += c; y[-n0:] += c * .8
            save(f"Voice/{key}_{i + 1}", y, .8, sr)
    print("голосів:", len(os.listdir(os.path.join(OUT, "Voice"))))

if __name__ == "__main__":
    what = sys.argv[1]
    sfx() if what == "sfx" else voices(sys.argv[2])
