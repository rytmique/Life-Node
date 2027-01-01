"""Пече шрифти в прості растрові атласи, які читає BakedFont.cs (екрани й написи на пульті)."""
import os, struct
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "../Assets/BukSim/Resources/Display")
CHARS = "".join(chr(c) for c in range(32, 127)) + "АБВГҐДЕЄЖЗИІЇЙКЛМНОПРСТУФХЦЧШЩЬЮЯабвгґдеєжзиіїйклмнопрстуфхцчшщьюяʼ’«»—–…°·№×±←→↑↓▲▼◄►●○■□"

def bake(src, size, name):
    font = ImageFont.truetype(os.path.join(HERE, "fonts", src), size)
    ascent, descent = font.getmetrics()
    missing = font.getmask("\uFFFF").getbbox()
    recs, data = [], b""
    for ch in sorted(set(CHARS)):
        box = font.getbbox(ch)
        w, h = max(box[2] - box[0], 0), max(box[3] - box[1], 0)
        img = Image.new("L", (max(w, 1), max(h, 1)))
        if w and h:
            ImageDraw.Draw(img).text((-box[0], -box[1]), ch, font=font, fill=255)
        px = img.tobytes() if w and h else b""
        recs.append(struct.pack("<HhhHHfI", ord(ch), box[0], box[1], w, h, font.getlength(ch), len(data)))
        data += px
    with open(os.path.join(OUT, name + ".bytes"), "wb") as f:
        f.write(struct.pack("<4sHHHH", b"BKF1", size, ascent, descent, len(recs)))
        f.write(b"".join(recs)); f.write(data)
    print(name, len(recs), "знаків,", len(data) // 1024, "КБ")

bake("JetBrainsMono_700Bold.ttf", 34, "font_crt")
bake("FiraSansCondensed_600SemiBold.ttf", 56, "font_label")
