#!/usr/bin/env python3
"""Writes the Ever-full Pouch's model (assets/vintagee/shapes/item/everfullpouch.json) and prints its transforms.

A small pouch, so that it isn't taken for an Alchemical Bag (a tall sack): a squat red matter body, a dark matter
band round it with a gem stud on each side, a drawn neck with a cord and two beaded cord ends, and a gathered top. The three
textures are the matter and gem textures every look swaps (the look maps' "textures" table), so the one model
serves all three looks.

Run from the repository root: python3 tools/gen_pouch.py
"""
import json
import os

import gen_newlook as g

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "vintagee")
OUT = os.path.join(ROOT, "shapes", "item", "everfullpouch.json")

TEXTURES = {
    "red": "vintagee:item/tool/material/redmatter",
    "dark": "vintagee:item/tool/material/darkmatter",
    "gem": "vintagee:item/tool/material/gem",
}


def elements():
    b = g.box
    els = [
        b("bottom", (5, 0, 6), (11, 1, 10), "red"),
        b("belly", (4.5, 1, 5.5), (11.5, 5.5, 10.5), "red"),
        b("shoulder", (5, 5.5, 6), (11, 7, 10), "red"),
        b("neck", (6, 7, 6.75), (10, 8.25, 9.25), "red"),
        b("cord", (5.6, 7.3, 6.35), (10.4, 7.95, 9.65), "dark"),
        b("gather", (5.75, 8.25, 6.5), (10.25, 9.5, 9.5), "red"),
        b("opening", (6.4, 9.5, 7), (9.6, 9.6, 9), "dark"),
        # A dark matter band round the belly with a gem stud on each side: the same from wherever it is looked at,
        # since which side the inventory shows was not something that could be checked.
        b("band", (4.3, 2.4, 5.3), (11.7, 4.1, 10.7), "dark"),
        b("stud north", (7.25, 2.5, 5.05), (8.75, 4, 5.3), "gem", glow=80),
        b("stud south", (7.25, 2.5, 10.7), (8.75, 4, 10.95), "gem", glow=80),
        b("stud west", (4.05, 2.5, 7.25), (4.3, 4, 8.75), "gem", glow=80),
        b("stud east", (11.7, 2.5, 7.25), (11.95, 4, 8.75), "gem", glow=80),
    ]
    # The cord's two ends, each with a bead, hanging at opposite corners.
    for name, x, z in (("a", 10.45, 5.95), ("b", 5.15, 9.65)):
        els.append(b("cord end " + name, (x, 5.9, z), (x + 0.4, 7.6, z + 0.4), "dark"))
        els.append(b("bead " + name, (x - 0.15, 5.3, z - 0.15), (x + 0.55, 5.9, z + 0.55), "gem", glow=80))
    return els


def transforms(els):
    pts = [p for e in els for p in (e["from"], e["to"])]
    lo = [min(p[i] for p in pts) for i in range(3)]
    hi = [max(p[i] for p in pts) for i in range(3)]
    ext = max(h - l for h, l in zip(hi, lo))
    c = [round((h + l) / 2 / 16, 3) for h, l in zip(hi, lo)]
    v = lambda x, y, z: {"x": x, "y": y, "z": z}
    r2 = lambda x: round(x, 2)
    # As tools/gen_newlook.py places its small items (item_transforms).
    return {
        "guiTransform": {"translation": v(0, 0, 0), "rotation": v(150, 45, 0), "origin": v(*c), "scale": r2(min(4.0, 15 / ext))},
        "tpHandTransform": {"translation": v(-0.8, -0.1, -0.7), "rotation": v(5, 82, 16), "origin": v(*c), "scale": r2(min(0.75, 4.5 / ext))},
        "groundTransform": {"translation": v(0, 0, 0), "rotation": v(0, 0, 0), "origin": v(c[0], round(lo[1] / 16, 3), c[2]),
                            "scale": r2(min(4.0, max(1.2, 16 / ext)))},
    }


def main():
    els = elements()
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    with open(OUT, "w") as f:
        json.dump(g.shape(TEXTURES, els), f, indent=1)
        f.write("\n")
    print(json.dumps(transforms(els)))


if __name__ == "__main__":
    main()
