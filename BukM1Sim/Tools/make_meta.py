"""Створює .meta з постійними GUID для файлів, у яких його ще нема. Решту налаштувань Unity допише сам."""
import hashlib, os
ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..")
n = 0
for base, dirs, files in os.walk(os.path.join(ROOT, "Assets")):
    for name in dirs + files:
        path = os.path.join(base, name)
        if name.endswith(".meta") or name.startswith(".") or os.path.exists(path + ".meta"): continue
        rel = os.path.relpath(path, ROOT).replace(os.sep, "/")
        text = "fileFormatVersion: 2\nguid: " + hashlib.md5(("buk:" + rel).encode()).hexdigest() + "\n"
        if os.path.isdir(path): text += "folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"
        open(path + ".meta", "w").write(text); n += 1
print("нових .meta:", n)
