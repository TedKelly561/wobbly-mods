"""Convert the Kd colours of .mtl files from linear light to sRGB (used for the Quaternius dinosaur pack).

Old Blender exports write linear colours, which look almost black in the game. A converted file is marked with a
comment, and a marked file is left alone, so running this twice is safe.

Usage: python tools/art/srgb_mtl.py models/furniture/dinosaurs/*.mtl   (changes the files in place)
"""
import glob
import sys

MARK = "# Kd converted from linear to sRGB (tools/art/srgb_mtl.py)"


def to_srgb(c):
    c = max(0.0, min(1.0, c))
    return 12.92 * c if c <= 0.0031308 else 1.055 * c ** (1 / 2.4) - 0.055


def convert(text):
    out = [MARK]
    for line in text.splitlines():
        t = line.split()
        if len(t) == 4 and t[0] == "Kd":
            line = "Kd " + " ".join(f"{to_srgb(float(v)):.6f}" for v in t[1:])
        out.append(line)
    return "\n".join(out) + "\n"


def main():
    for pattern in sys.argv[1:]:
        for path in sorted(glob.glob(pattern)) or [pattern]:
            with open(path, encoding="utf-8") as f:
                text = f.read()
            if MARK in text:
                print(f"{path}: already converted")
                continue
            with open(path, "w", encoding="utf-8", newline="\n") as f:
                f.write(convert(text))
            print(f"{path}: converted")


if __name__ == "__main__":
    main()
