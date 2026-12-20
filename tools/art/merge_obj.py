"""Merge several .obj files into one (used for KayKit pieces whose doors are separate files).

Usage: python tools/art/merge_obj.py out.obj first.obj second.obj ...
The first file's mtllib line is kept; v/vt/vn indices of later files are shifted.
"""
import sys


def main():
    out, sources = sys.argv[1], sys.argv[2:]
    lines, nv, nvt, nvn, mtl_done = [], 0, 0, 0, False
    for src in sources:
        cv = cvt = cvn = 0
        for raw in open(src, encoding="utf-8"):
            t = raw.split()
            if not t:
                continue
            if t[0] == "mtllib":
                if not mtl_done:
                    lines.append(raw.rstrip("\n"))
                    mtl_done = True
                continue
            if t[0] == "v":
                cv += 1
            elif t[0] == "vt":
                cvt += 1
            elif t[0] == "vn":
                cvn += 1
            elif t[0] == "f":
                corners = []
                for c in t[1:]:
                    parts = c.split("/")
                    shifted = []
                    for i, p in enumerate(parts):
                        if p == "":
                            shifted.append(p)
                        else:
                            shifted.append(str(int(p) + (nv, nvt, nvn)[i]))
                    corners.append("/".join(shifted))
                lines.append("f " + " ".join(corners))
                continue
            lines.append(raw.rstrip("\n"))
        nv, nvt, nvn = nv + cv, nvt + cvt, nvn + cvn
    with open(out, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


if __name__ == "__main__":
    main()
