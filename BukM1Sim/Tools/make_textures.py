"""Малює всі текстури гри процедурно: поля, деталь ґрунту, дерева, фасади, дим. Зерно фіксоване."""
import os
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "../Assets/BukSim/Resources/Textures")
os.makedirs(OUT, exist_ok=True)
rng = np.random.default_rng(1986)

def noise(n, beta, seed, lo=1, hi=None):
    """Безшовний шум зі спектром 1/f^beta, нормований у 0..1."""
    r = np.random.default_rng(seed)
    f = np.hypot(np.fft.fftfreq(n)[:, None], np.fft.rfftfreq(n)[None, :]) * n
    amp = np.where(f >= lo, np.maximum(f, 1e-9) ** (-beta / 2), 0)
    if hi: amp = amp * (f <= hi)
    x = np.fft.irfft2(amp * np.exp(2j * np.pi * r.random(f.shape)), s=(n, n))
    x = (x - x.mean()) / x.std()
    return np.clip(0.5 + x / 5, 0, 1).astype(np.float32)

def save(name, a, mode=None, **kw):
    im = Image.fromarray(np.clip(a * 255 + 0.5, 0, 255).astype(np.uint8), mode)
    im.save(os.path.join(OUT, name), **kw); print(name, im.size, im.mode, os.path.getsize(os.path.join(OUT, name)) // 1024, "КБ")

def normal_map(h, k):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * k; dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * k
    v = np.stack([-dx, dy, np.ones_like(h)], -1); v /= np.linalg.norm(v, axis=-1, keepdims=True)
    return v * 0.5 + 0.5

def col(h): return np.array([int(h[i:i+2], 16) for i in (0, 2, 4)], np.float32) / 255

def fields():
    """Плитка 16 км: поля, лісосмуги, дороги, села. Плюс маска для розставляння дерев і хат."""
    n = 4096; m = 16000 / n
    ids = np.zeros((n, n), np.int32); ang = [0]; rects = []
    def split(x0, y0, x1, y1):
        w, h = x1 - x0, y1 - y0
        if max(w, h) * m < 1900 and (min(w, h) * m < 750 or rng.random() < 0.25):
            ids[y0:y1, x0:x1] = len(ang); ang.append(0 if w > h else 1); rects.append((x0, y0, x1, y1)); return
        t = rng.uniform(0.36, 0.64)
        if w > h: c = int(x0 + w * t); split(x0, y0, c, y1); split(c, y0, x1, y1)
        else: c = int(y0 + h * t); split(x0, y0, x1, c); split(x0, c, x1, y1)
    split(0, 0, n, n)
    # легкий вигин, щоб межі не були лінійкою
    wx = (noise(n, 3.4, 1, 1, 12) - 0.5) * 170; wy = (noise(n, 3.4, 2, 1, 12) - 0.5) * 170
    yy, xx = np.mgrid[0:n, 0:n].astype(np.float32)
    sx, sy = (xx + wx) % n, (yy + wy) % n
    ids = ids[sy.astype(int) % n, sx.astype(int) % n]
    crops = [("b3a15f", .22), ("c6ac62", .12), ("7c8a45", .2), ("5f7838", .16), ("54453a", .14), ("8f8257", .1), ("98a04a", .06)]
    pick = rng.choice(len(crops), len(ang), p=np.array([c[1] for c in crops]) / sum(c[1] for c in crops))
    base = np.stack([col(c[0]) for c in crops])[pick] * rng.uniform(0.88, 1.1, (len(ang), 1)); img = base[ids].astype(np.float32)
    # колії трактора і плями ґрунту
    a = np.array(ang)[ids]; line = np.where(a == 0, sy, sx)
    img *= (1 + 0.045 * np.sin(line * 2 * np.pi / 6.0) + 0.05 * (np.sin(line * 2 * np.pi / 23.0) > 0.93))[..., None]
    img *= (0.84 + 0.32 * noise(n, 2.2, 3, 3))[..., None]; img *= (0.93 + 0.14 * noise(n, 1.0, 4, 60))[..., None]
    # межі полів
    e = (ids != np.roll(ids, 1, 0)) | (ids != np.roll(ids, 1, 1))
    d = nd.distance_transform_edt(~np.pad(e, 64, mode="wrap"))[64:-64, 64:-64].astype(np.float32) * m
    big = noise(n, 2.6, 5, 2, 60)
    road = np.exp(-(np.abs(d - 0) / 4.5) ** 2) * (big > 0.47); img = img * (1 - road[..., None] * 0.75) + col("a8977a") * road[..., None] * 0.75
    strip = (np.abs(d - 17) < 11 + 9 * (noise(n, 1.6, 6, 80) - 0.5)) & (noise(n, 2.4, 7, 3, 50) > 0.44)
    wood = (noise(n, 2.9, 8, 3, 90) > 0.69); trees = strip | wood
    tex = noise(n, 0.7, 9, 200); green = col("34462a") * (0.62 + 0.8 * tex)[..., None]
    soft = nd.gaussian_filter(trees.astype(np.float32), 0.8, mode="wrap"); img = img * (1 - soft[..., None]) + green * soft[..., None]
    sh = np.roll(soft, (3, 3), (0, 1)) * (1 - soft); img *= (1 - 0.38 * sh)[..., None]
    # села: ділянки й дахи вздовж вулиці
    mask = np.where(trees, 1, 0).astype(np.uint8); pil = Image.fromarray((np.clip(img, 0, 1) * 255).astype(np.uint8)); dr = ImageDraw.Draw(pil); md = Image.fromarray(mask); mdr = ImageDraw.Draw(md)
    for _ in range(7):
        cx, cy, th = rng.uniform(500, n - 500), rng.uniform(500, n - 500), rng.uniform(0, np.pi)
        for row in range(3):
            t2 = th + rng.normal(0, 0.1); ox, oy = cx - np.sin(th) * row * 42, cy + np.cos(th) * row * 42; L = rng.uniform(110, 210)
            p = lambda u, v: (ox + np.cos(t2) * u - np.sin(t2) * v, oy + np.sin(t2) * u + np.cos(t2) * v)
            dr.line([p(-L - 60, 0), p(L + 60, 0)], fill=(122, 116, 106), width=2); mdr.line([p(-L - 60, 0), p(L + 60, 0)], fill=0, width=3)
            for u in np.arange(-L, L, 9):
                for side in (-1, 1):
                    g = rng.uniform(0.8, 1.15); dr.polygon([p(u, side * 2), p(u + 8, side * 2), p(u + 8, side * 19), p(u, side * 19)], fill=tuple(int(c * g) for c in (98, 108, 62)))
                    if rng.random() < 0.85:
                        x, y = p(u + 4, side * 5); c = [(132, 84, 64), (120, 118, 114), (96, 78, 66), (142, 140, 134)][rng.integers(4)]; dr.rectangle([x - 1, y - 1, x + 1, y + 1], fill=c); mdr.point((int(x) % n, int(y) % n), 2)
                    if rng.random() < 0.6: x, y = p(u + rng.uniform(0, 8), side * rng.uniform(9, 18)); dr.ellipse([x - 1, y - 1, x + 1, y + 1], fill=(48, 62, 36)); mdr.point((int(x) % n, int(y) % n), 1)
    pil.save(os.path.join(OUT, "fields.jpg"), quality=88, subsampling=0); print("fields.jpg", os.path.getsize(os.path.join(OUT, "fields.jpg")) // 1024, "КБ")
    # маска 2048: 0 нічого, 1 дерево, 2 хата (по 2 біти на клітинку). Рядок 0 = південь, як в Unity
    k = np.asarray(md).reshape(2048, 2, 2048, 2).max((1, 3))[::-1]
    k4 = k.reshape(2048, 512, 4); (k4[..., 0] | k4[..., 1] << 2 | k4[..., 2] << 4 | k4[..., 3] << 6).astype(np.uint8).tofile(os.path.join(OUT, "../Display/landmask.bytes"))
    print("дерев у масці:", int((k == 1).sum()), "хат:", int((k == 2).sum()))

def grounds():
    n = 1024
    # трава: багато коротких мазків
    im = Image.new("L", (n, n), 70); dr = ImageDraw.Draw(im); r = np.random.default_rng(11)
    for i in range(52000):
        x, y, a, L = r.uniform(0, n), r.uniform(0, n), r.normal(-1.57, 0.75), r.uniform(7, 24); v = int(np.clip(60 + i / 52000 * 120 + r.normal(0, 26), 0, 255))
        for ox in (0, -n, n):
            for oy in (0, -n, n):
                if -30 < x + ox < n + 30 and -30 < y + oy < n + 30: dr.line([x + ox, y + oy, x + ox + np.cos(a) * L, y + oy + np.sin(a) * L], fill=v, width=int(r.integers(1, 3)))
    g = np.asarray(im, np.float32) / 255; g = g * 0.8 + noise(n, 1.8, 12, 2) * 0.35
    save("grass_detail.png", np.dstack([normal_map(g, 2.2)[..., :2], g, noise(n, 2.0, 13, 2)]), "RGBA")
    s = noise(n, 1.5, 14, 3) * 0.7 + noise(n, 0.6, 15, 60) * 0.3; clod = nd.grey_closing(noise(n, 1.1, 16, 24), 7, mode="wrap"); s = s * 0.5 + clod * 0.5
    save("soil_detail.png", np.dstack([normal_map(s, 3.4)[..., :2], s, noise(n, 2.0, 17, 2)]), "RGBA")
    save("noise.png", np.dstack([noise(512, 3.0, 18, 2), noise(512, 2.0, 19, 3), noise(512, 1.0, 20, 8), noise(512, 3.4, 21, 1, 20)]), "RGBA")
    c1, c2 = noise(1024, 3.1, 22, 2), noise(1024, 2.3, 23, 6); save("clouds.png", np.dstack([c1, c2, noise(1024, 3.6, 24, 1, 12)]), "RGB")

def tree(r, size):
    """Крона з тисяч мазків листя у кількох кулях, гілки тягнуться до кожної. Світло зліва зверху."""
    W = size; im = Image.new("RGBA", (W, W), (40, 52, 28, 0)); d = ImageDraw.Draw(im)
    balls = []
    for i in range(30): a = i * 2.4 + r.normal(0, 0.4); q = 0.33 * np.sqrt(r.random()); balls.append((0.5 + np.cos(a) * q * 1.12, 0.41 + np.sin(a) * q, r.uniform(0.055, 0.125)))
    fx, fy = W * 0.5, W * 0.72
    d.line([W * 0.5, W * 0.99, fx, fy], fill=(70, 60, 46, 255), width=int(W * 0.03))
    for x, y, q in balls:
        mx, my = (fx + x * W) / 2 + r.normal(0, W * 0.02), (fy + y * W) / 2 - W * 0.02; d.line([fx, fy, mx, my, x * W, y * W], fill=(62, 53, 40, 255), width=int(W * 0.011), joint="curve")
    order = []
    for x, y, q in sorted(balls, key=lambda b: -b[1]):
        for _ in range(int(150000 * q * q)):
            a, k = r.uniform(0, 6.283), np.sqrt(r.random()) * (1 + abs(r.normal(0, 0.09))); order.append((x + np.cos(a) * q * k, y + np.sin(a) * q * k * 0.9, np.cos(a) * k, np.sin(a) * k))
    # кулі лягають одна на одну від нижніх до верхніх, тому між ними лишаються тіні
    for i, (x, y, u, v) in enumerate(order):
        if not (0.015 < x < 0.985 and 0.015 < y < 0.9): continue
        lit = np.clip(0.58 - v * 0.5 - u * 0.22 + (0.42 - y) * 0.5 + r.normal(0, 0.11), 0.13, 1.35); q = W * r.uniform(0.004, 0.0085); a = r.uniform(0, 3.14); x *= W; y *= W
        d.polygon([(x + np.cos(a) * q, y + np.sin(a) * q), (x - np.sin(a) * q * 0.55, y + np.cos(a) * q * 0.55), (x - np.cos(a) * q, y - np.sin(a) * q), (x + np.sin(a) * q * 0.55, y - np.cos(a) * q * 0.55)], fill=(int(84 * lit), int(98 * lit), int(50 * lit), 255))
    return im

def sprites():
    at = Image.new("RGBA", (2048, 1024)); r = np.random.default_rng(31)
    for i in range(2): at.paste(tree(r, 2048).resize((1024, 1024), Image.LANCZOS), (i * 1024, 0))
    a = np.asarray(at, np.float32) / 255; al = a[..., 3]
    # колір розтікається під прозоре, щоб на краях не було темної облямівки
    w = nd.gaussian_filter(al, 6) + 1e-4; rgb = np.dstack([nd.gaussian_filter(a[..., c] * al, 6) / w for c in range(3)]); rgb = np.where(al[..., None] > 0.5, a[..., :3], rgb)
    save("trees.png", np.dstack([rgb, al]), "RGBA")
    g = Image.new("RGBA", (1024, 512), (96, 104, 56, 0)); d = ImageDraw.Draw(g)
    for i in range(900):
        x = r.uniform(-20, 1044); h = r.uniform(90, 330) * (1 + 0.45 * (r.random() < 0.12)); b = r.normal(0, 55); v = r.uniform(0.6, 1.3); c = tuple(int(q * v) for q in ((132, 130, 70) if r.random() < 0.45 else (92, 110, 52))) + (255,)
        pts = [(x + b * t * t, 512 - h * t) for t in np.linspace(0, 1, 9)]; d.line(pts, fill=c, width=int(r.integers(2, 5)))
    save("grass_blades.png", np.asarray(g, np.float32) / 255, "RGBA")
    # клуби диму: атлас 2x2, у каналах світло зліва / зверху / щільність ядра, альфа = форма
    n = 512; out = np.zeros((n * 2, n * 2, 4), np.float32); yy, xx = np.mgrid[0:n, 0:n] / (n - 1) * 2 - 1
    for i in range(4):
        h = np.zeros((n, n), np.float32)
        for _ in range(60):
            rr = r.uniform(0.16, 0.4); a0 = r.uniform(0, 6.28); q = r.uniform(0, 0.78 - rr); z = rr ** 2 - (xx - np.cos(a0) * q) ** 2 - (yy - np.sin(a0) * q) ** 2; h = np.maximum(h, np.sqrt(np.maximum(z, 0)) + 0.14 * (1 - q) * (z > 0))
        h = nd.gaussian_filter(h, 9) + (noise(n, 3.3, 40 + i, 3) - 0.5) * 0.34; fall = np.clip((1 - np.hypot(xx, yy)) * 2.2, 0, 1); al = np.clip((h - 0.1) * 2.6, 0, 1) * fall ** 1.2; al = nd.gaussian_filter(al, 3)
        nm = normal_map(nd.gaussian_filter(h, 11), 34); y0, x0 = i // 2 * n, i % 2 * n; out[y0:y0 + n, x0:x0 + n] = np.dstack([nm[..., 0], nm[..., 1], np.clip(h * 1.5, 0, 1), al])
    save("puffs.png", out, "RGBA")
    rr = np.hypot(xx, yy); save("glow.png", np.clip(1 - rr, 0, 1) ** 2.2 * 0.75 + np.exp(-(rr / 0.09) ** 2) * 0.6, "L")

def facades():
    """Панелька: 4x4 вікна, альфа = де світиться вночі. Цегла для хат."""
    c = 256; n = c * 4; r = np.random.default_rng(51); im = Image.new("RGB", (n, n), (176, 170, 156)); gl = Image.new("L", (n, n), 0); d, e = ImageDraw.Draw(im), ImageDraw.Draw(gl)
    for j in range(4):
        for i in range(4):
            x, y = i * c, j * c; v = int(r.normal(0, 5)); d.rectangle([x, y, x + c, y + c], fill=(176 + v, 170 + v, 156 + v)); d.rectangle([x, y, x + c, y + 4], fill=(120, 115, 106)); d.rectangle([x, y, x + 3, y + c], fill=(128, 123, 113))
            balc = (i + j * 3) % 4 == 1; bx = [x + 58, y + 62, x + 198, y + 196]
            if balc: d.rectangle([x + 20, y + 130, x + 236, y + 232], fill=[(142, 150, 146), (150, 138, 120), (120, 134, 148)][r.integers(3)]); d.rectangle([x + 20, y + 130, x + 236, y + 136], fill=(96, 96, 92))
            d.rectangle([bx[0] - 6, bx[1] - 6, bx[2] + 6, bx[3] + 6], fill=(214, 211, 202)); d.rectangle(bx, fill=(38, 46, 54))
            for q in range(bx[1], bx[3]): k = (q - bx[1]) / 134; d.line([bx[0], q, bx[2], q], fill=(int(74 - 34 * k), int(88 - 38 * k), int(102 - 42 * k)))
            if r.random() < 0.5: d.polygon([(bx[0], bx[1]), (bx[0] + 40, bx[1]), (bx[0] + 22, bx[3]), (bx[0], bx[3])], fill=(150, 142, 128))
            d.rectangle([bx[0] + 66, bx[1], bx[0] + 72, bx[3]], fill=(206, 203, 194)); d.rectangle([bx[0], bx[1] + 38, bx[0] + 66, bx[1] + 42], fill=(206, 203, 194))
            if r.random() < 0.5: e.rectangle(bx, fill=int(r.uniform(110, 255))); e.rectangle([bx[0] + 66, bx[1], bx[0] + 72, bx[3]], fill=0)
    a = np.asarray(im.filter(ImageFilter.GaussianBlur(0.6)), np.float32) / 255 * (0.8 + 0.36 * noise(n, 1.7, 52, 2))[..., None]; drip = nd.gaussian_filter(noise(n, 0.4, 53, 10), (60, 1), mode="wrap"); a *= (0.9 + 0.9 * np.clip(drip - drip.mean(), -.1, .1) / .1 * .06)[..., None]
    save("panels.png", np.dstack([a, np.asarray(gl, np.float32) / 255]), "RGBA")
    im = Image.new("RGB", (512, 512), (188, 180, 164)); d = ImageDraw.Draw(im)
    for j in range(32):
        for i in range(-1, 9): v = r.normal(0, 10); x = i * 64 + (j % 2) * 32; d.rectangle([x + 2, j * 16 + 2, x + 62, j * 16 + 14], fill=(int(196 + v), int(188 + v), int(168 + v)))
    gl = Image.new("L", (512, 512), 0); d.rectangle([150, 150, 362, 372], fill=(92, 128, 148)); d.rectangle([164, 164, 348, 358], fill=(40, 50, 60)); d.rectangle([250, 164, 260, 358], fill=(220, 224, 222)); ImageDraw.Draw(gl).rectangle([164, 164, 348, 358], fill=180); d.rectangle([0, 440, 512, 512], fill=(118, 112, 104))
    save("house.png", np.dstack([np.asarray(im, np.float32) / 255 * (0.84 + 0.3 * noise(512, 1.6, 54, 2))[..., None], np.asarray(gl, np.float32) / 255]), "RGBA")

if __name__ == "__main__":
    from concurrent.futures import ProcessPoolExecutor
    with ProcessPoolExecutor(4) as ex: [f.result() for f in [ex.submit(q) for q in (fields, grounds, sprites, facades)]]
