"""Turn generated pictures into the house menu's surface textures (models/textures/<surface>.png).

The mod tints each surface picture by the part's own colour, so the pictures must be greyscale and fairly
light. This script, for every source picture named after a surface (wood.png, fabric.png, ...):
  1. makes it greyscale and 512 x 512,
  2. sets its average brightness to 0.85 (ShapeModels.SurfaceBrightness lifts the colour by the same amount)
     and its contrast to a fixed spread, so no surface comes out much darker or busier than the others,
  3. reports how well the edges meet (seam score: 1.0 means the edges differ no more than neighbouring pixels).

Usage:  python tools/art/make_surfaces.py <folder with generated pictures> [models/textures]
Needs Pillow. Look at every result tiled 2 x 2 (a *_preview.png is written next to the source) before using it.
"""
import os
import sys

from PIL import Image, ImageStat

SURFACES = ["wood", "fabric", "rug", "fur", "leaves", "metal", "plastic", "sisal", "scales", "tire", "sand", "stone"]
SIZE = 512
MEAN = 0.85 * 255
SPREAD = {"plastic": 10, "metal": 16, "sand": 14}  # quieter surfaces; everything else uses DEFAULT_SPREAD
DEFAULT_SPREAD = 24  # standard deviation in 0-255 grey levels


def seam_score(img):
    px = img.load()
    w, h = img.size
    edge = sum(abs(px[0, y] - px[w - 1, y]) for y in range(h)) + sum(abs(px[x, 0] - px[x, h - 1]) for x in range(w))
    inner = sum(abs(px[w // 2, y] - px[w // 2 - 1, y]) for y in range(h)) + sum(abs(px[x, h // 2] - px[x, h // 2 - 1]) for x in range(w))
    return edge / max(inner, 1)


def convert(src, dst, surface):
    img = Image.open(src).convert("L").resize((SIZE, SIZE), Image.LANCZOS)
    stat = ImageStat.Stat(img)
    mean, std = stat.mean[0], max(stat.stddev[0], 1.0)
    target = SPREAD.get(surface, DEFAULT_SPREAD)
    k = target / std
    img = img.point(lambda v: max(0, min(255, int(round((v - mean) * k + MEAN)))))
    img.convert("RGB").save(dst)
    tile = Image.new("L", (SIZE * 2, SIZE * 2))
    for x in (0, SIZE):
        for y in (0, SIZE):
            tile.paste(img, (x, y))
    tile.save(os.path.splitext(src)[0] + "_preview.png")
    out = ImageStat.Stat(img)
    return out.mean[0] / 255, out.stddev[0], seam_score(img)


def main():
    src_dir = sys.argv[1]
    dst_dir = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(__file__), "..", "..", "models", "textures")
    os.makedirs(dst_dir, exist_ok=True)
    for surface in SURFACES:
        src = os.path.join(src_dir, surface + ".png")
        if not os.path.exists(src):
            print(f"{surface:8s} missing (stays plain colour)")
            continue
        mean, std, seam = convert(src, os.path.join(dst_dir, surface + ".png"), surface)
        print(f"{surface:8s} mean {mean:.2f}  spread {std:4.1f}  seam {seam:.2f}")


if __name__ == "__main__":
    main()
