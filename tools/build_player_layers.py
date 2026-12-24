#!/usr/bin/env python3
"""Bake the recolourable layers for the player's character customizer.

Reads the shipped cast sheets and writes two part maps to src/SchoolRush/Content:
  - act1-player-heads.png  (1120x324, 35x9 grid of 32x36): hairstyle rows, headwear x view columns
  - act1-player-body.png   (448x1024, 14x16 grid of 32x64): uniform, legs, bag, scarf and data rows x pose columns

The maps are not colour art. Red is the body part, green its shade and blue flags the ankle.
PlayerSpriteCompositor in SchoolRush.Core tints and stacks them, and shares the order of every list below.

  python3 tools/build_player_layers.py [--preview out.png]
"""

from __future__ import annotations
import argparse
import os
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
CONTENT = os.path.join(ROOT, "src", "SchoolRush", "Content")
SHEETS = {
    name: Image.open(os.path.join(CONTENT, file)).convert("RGBA") for name, file in (("act1", "act1-characters.png"), ("school", "characters.png"))
}
W, H = (32, 64)
HEAD_H = 36
POSE_CELLS = dict(
    S=(14, 0),
    SA=(16, 0),
    N=(0, 0),
    N0=(2, 0),
    N1=(3, 0),
    N2=(4, 0),
    W=(21, 0),
    WA=(23, 0),
    WB=(25, 0),
    WP=(26, 0),
    ATK=(16, 20),
    GRD=(18, 20),
    DSH=(20, 20),
    KNK=(22, 20),
)


def cell(n):
    c, r = POSE_CELLS[n]
    return SHEETS["act1"].crop((c * 32, r * 64, c * 32 + 32, r * 64 + 64))


def tone(p):
    """Sorts one of Sam's colours: b/n blue cloth, w/c shirt, r tie, s/o/h skin or trim, p grey, % near black, # outline."""
    r, g, b, a = p
    if a == 0:
        return " "
    if (r, g, b) == (42, 24, 16):
        return "#"
    L = 0.3 * r + 0.59 * g + 0.11 * b
    if b > r + 3 and b >= g:
        return "b" if L > 32 else "n"
    if L < 30:
        return "%"
    if r > 190 and g > r * 0.8:
        return "w"
    if r > 185 and g > 110 and (b < g * 0.75):
        return "s"
    if r > 1.9 * g and r > 70:
        return "r"
    if r > 110 and g < r * 0.75:
        return "o"
    if r > 110:
        return "c"
    if r - b > 34:
        return "h"
    return "p"


OUT, SKIN, HAIR, WHITE, PUPIL, IRIS = (1, 2, 3, 4, 5, 6)


def lum(p):
    return 0.3 * p[0] + 0.59 * p[1] + 0.11 * p[2]


class Layer(dict):
    """Maps (x, y) to (part, shade) or (part, shade, 1) where a tall shoe covers the pixel."""


def ellipse(l, cx, cy, rx, ry, shade, y0, y1):
    for y in range(y0, y1):
        for x in range(W):
            if ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1:
                l[x, y] = (SKIN, shade)


def rows(l, x0, y0, text):
    for j, row in enumerate(text):
        for i, c in enumerate(row):
            p = (x0 + i, y0 + j)
            if c == ".":
                l.pop(p, None)
            elif c == "#":
                l[p] = (OUT, 0)
            elif c == "W":
                l[p] = (WHITE, 235)
            elif c == "P":
                l[p] = (PUPIL, 0)
            elif c == "I":
                l[p] = (IRIS, 150)
            elif c == "B":
                l[p] = (HAIR, 20)
            else:
                l[p] = (SKIN, int(c) * 28 + 3)


def outline(l):
    add = [(x + dx, y + dy) for (x, y), v in l.items() if v[0] != OUT for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)) if (x + dx, y + dy) not in l]
    for p in add:
        l[p] = (OUT, 0)


def front():
    l = Layer()
    ellipse(l, 15.5, 17, 6.9, 8, 6 * 28, 9, 17)
    rows(
        l,
        8,
        15,
        [
            ".#678888888876#.",
            ".#678888888876#.",
            ".#56BB8888BB65#.",
            "##567888888765##",
            "#345WP7887PW543#",
            "#645WI8888IW546#",
            "#54788888888745#",
            ".#368888888863#.",
            "..#3788668873#..",
            "...#36888863#...",
        ],
    )
    outline(l)
    return {k: v for k, v in l.items() if k[1] <= 24}


def side():
    l = Layer()
    ellipse(l, 16, 16.5, 7.4, 8, 5 * 28, 9, 24)
    rows(
        l,
        7,
        14,
        [
            ".#78888887766666",
            ".#78888887766666",
            ".#7BB88887766666",
            ".#78888888776666",
            ".#68PW8873436666",
            ".#68IW8875646666",
            "#378788867645555",
            ".#58888874335555",
            ".#36788875445 5#".replace(" ", ""),
            "..#4757876544#..",
            "...###3344##....",
        ],
    )
    for y in range(8, 14):
        for x in range(0, 9):
            l.pop((x, y), None)
    outline(l)
    return {k: v for k, v in l.items() if k[1] <= 24}


def back():
    l = Layer()
    ellipse(l, 15.5, 16, 7, 7.5, 4 * 28, 9, 23)
    rows(l, 8, 19, ["#34", "#64", "#36", ".#2"])
    rows(l, 21, 19, ["43#", "46#", "63#", "2#."])
    for x in range(12, 20):
        for y in range(22, 25):
            l[x, y] = (SKIN, 2 * 28)
    outline(l)
    return {k: v for k, v in l.items() if k[1] <= 24}


FACE = {"S": front(), "W": side(), "N": back()}


def warm(p):
    r, g, b, _ = p
    return r > 150 and r - b > 50 and (b > 0.38 * r)


def lift(sheet, row, col, off, ycut, skin=warm, face=(), drop=(), keep=(), special=None, skin_from=16, tie=()):
    im = SHEETS[sheet]
    px = {}
    for y in range(H):
        for x in range(W):
            p = im.getpixel((col * 32 + x, row * 64 + y))
            if p[3] == 0 or y > (ycut(x) if callable(ycut) else ycut):
                continue
            inside = any((x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in face))
            kept = any((x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in keep))
            if not kept and (inside or (y >= skin_from and skin(p)) or any((x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in drop))):
                continue
            px[x, y] = p
    op = lambda x, y: 0 <= x < W and im.getpixel((col * 32 + x, row * 64 + y))[3] > 0
    hair = {}
    line = lambda p: p[:3] == (42, 24, 16)
    for (x, y), p in px.items():
        edge = any((not op(x + dx, y + dy) for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))))
        hair[x, y] = (OUT if line(p) and edge else HAIR, lum(p), p)
    hair = {
        k: v
        for k, v in hair.items()
        if v[0] != OUT or any((hair.get((k[0] + dx, k[1] + dy), (0,))[0] == HAIR for dx in (-1, 0, 1) for dy in (-1, 0, 1)))
    }
    ls = sorted((v[1] for v in hair.values() if v[0] == HAIR))
    lo, hi = (ls[int(len(ls) * 0.03)], ls[int(len(ls) * 0.985)])
    out = Layer()
    for (x, y), (r, L, p) in hair.items():
        reg = r
        t = int(max(0, min(1, (L - lo) / (hi - lo))) * 255)
        if special and r == HAIR and any((x0 <= x <= x1 and y0 <= y <= y1 for x0, y0, x1, y1 in tie)) and special(p):
            reg = 7
            t = min(255, int(lum(p) * 2.6))
        if r == OUT:
            t = 0
        out[x + off[0], y + off[1]] = (reg, t)
    return out


def skin_allowed(view, x, y):
    if view == "S":
        return y >= 14
    if view == "W":
        return y >= 14 and (x <= 18 or (x == 19 and 18 <= y <= 20))
    return y >= 22 and 11 <= x <= 20 or (19 <= y <= 22 and (x <= 10 or x >= 21))


def compose(view, hair):
    l = Layer({k: v for k, v in FACE[view].items() if v[0] != OUT})
    l.update(hair)
    for _ in range(4):
        for (x, y), v in sorted(l.items()):
            if v[0] != SKIN:
                continue
            near = [l.get((x + dx, y + dy), (0, 0)) for dx in (-1, 0, 1) for dy in (-1, 0, 1)]
            h = [q[1] for q in near if q[0] == HAIR]
            if not skin_allowed(view, x, y) or len(h) >= 6:
                if h:
                    l[x, y] = (HAIR, sum(h) // len(h))
    for (x, y), v in list(l.items()):
        if v[0] == SKIN and (not skin_allowed(view, x, y)):
            del l[x, y]
    for y in range(H):
        xs = [x for x in range(W) if (x, y) in l]
        if not xs or y > 24:
            continue
        for x in range(min(xs), max(xs)):
            if (x, y) not in l and sum(((x + dx, y + dy) in l for dx in (-1, 0, 1) for dy in (-1, 0, 1))) >= 6:
                l[x, y] = (HAIR, 15)
    outline(l)
    return l


blond = lambda p: p[0] > 150 and p[2] > 0.52 * p[0] or (p[0] > 1.9 * p[1] and p[0] > 150)
red = lambda p: p[0] > 1.8 * p[1] and p[0] > 110
tan = lambda p: p[0] > 95 and p[0] - p[2] > 45
STYLES = {
    "messy": dict(S=("act1", 0, 14, (0, 0), 21), W=("act1", 0, 21, (0, 0), 23), N=("act1", 0, 0, (0, 0), 24)),
    "spiky": dict(S=("school", 9, 14, (0, 1), 21), W=("school", 9, 21, (-2, -4), 24), N=("school", 9, 0, (0, 2), 21)),
    "side": dict(S=("school", 13, 14, (0, 9), 14), W=("school", 13, 21, (-1, 5), 18), N=("school", 13, 0, (0, 8), 16)),
    "curly": dict(S=("act1", 4, 14, (0, 0), 22), W=("act1", 4, 21, (-1, -1), 22), N=("act1", 4, 0, (0, 0), 23)),
    "quiff": dict(S=("act1", 5, 14, (0, 5), 18), W=("act1", 5, 21, (0, 5), 18), N=("act1", 5, 0, (0, 5), 18)),
    "slick": dict(S=("act1", 9, 14, (0, 1), 20), W=("act1", 9, 21, (0, 2), 20), N=("act1", 9, 0, (0, 1), 20)),
    "bob": dict(S=("act1", 1, 14, (0, 1), 23), W=("act1", 1, 21, (0, 1), 24), N=("act1", 1, 0, (0, 1), 24)),
    "pony": dict(S=("school", 5, 14, (0, 0), 24), W=("school", 5, 21, (-2, -1), 28), N=("school", 5, 0, (0, 0), 29)),
    "waves": dict(S=("act1", 8, 14, (0, -3), 33), W=("act1", 8, 21, (1, -1), 33), N=("act1", 8, 0, (0, -3), 33)),
}
EXTRA = {
    ("spiky", "S"): dict(skin=blond, face=[(11, 17, 20, 22), (12, 16, 14, 16), (17, 16, 18, 16)], skin_from=15),
    ("spiky", "W"): dict(skin=blond, face=[(10, 20, 18, 27), (12, 19, 14, 19), (17, 19, 18, 19)], drop=[(8, 25, 16, 30)], skin_from=19),
    ("spiky", "N"): dict(skin=blond, skin_from=19),
    ("curly", "S"): dict(skin=tan, face=[(12, 17, 19, 24)], skin_from=17),
    ("curly", "W"): dict(skin=tan, face=[(9, 18, 17, 24)], skin_from=17),
    ("curly", "N"): dict(skin=tan, skin_from=19),
    ("messy", "S"): dict(skin=tan, face=[(11, 18, 20, 24)], skin_from=16),
    ("messy", "W"): dict(skin=tan, face=[(8, 18, 14, 24)], skin_from=16),
    ("messy", "N"): dict(skin=tan, skin_from=19),
    ("side", "S"): dict(skin=tan, face=[(10, 8, 21, 17)], skin_from=6),
    ("side", "W"): dict(skin=tan, face=[(9, 11, 15, 20)], skin_from=10),
    ("side", "N"): dict(skin=tan, skin_from=11),
    ("quiff", "S"): dict(skin=tan, face=[(11, 12, 20, 20)], skin_from=11),
    ("quiff", "W"): dict(skin=tan, face=[(9, 11, 16, 20)], skin_from=10),
    ("quiff", "N"): dict(skin=tan, skin_from=13),
    ("slick", "S"): dict(skin=tan, face=[(11, 15, 21, 26)], skin_from=13),
    ("slick", "W"): dict(skin=tan, face=[(8, 13, 15, 26)], drop=[(20, 18, 30, 30)], skin_from=12),
    ("slick", "N"): dict(skin=tan, skin_from=16),
    ("bob", "S"): dict(skin=tan, face=[(12, 18, 19, 24)], skin_from=16),
    ("bob", "W"): dict(skin=tan, face=[(8, 17, 13, 26)], skin_from=17, keep=[(14, 20, 24, 26), (16, 8, 24, 19)]),
    ("bob", "N"): dict(skin_from=40),
    ("pony", "S"): dict(skin=tan, face=[(11, 18, 20, 26)], special=red, tie=[(11, 6, 19, 9)], skin_from=16),
    ("pony", "W"): dict(skin=tan, face=[(9, 19, 17, 28)], drop=[(10, 24, 22, 30)], special=red, tie=[(18, 8, 24, 15)], skin_from=16),
    ("pony", "N"): dict(
        skin=tan, special=red, tie=[(11, 9, 20, 13)], skin_from=17, drop=[(0, 24, 12, 30), (19, 24, 31, 30), (0, 26, 13, 30), (18, 26, 31, 30)]
    ),
    ("waves", "S"): dict(skin=tan, face=[(11, 21, 20, 27)], skin_from=18, drop=[(11, 26, 20, 33), (8, 31, 23, 33)]),
    ("waves", "W"): dict(skin=tan, face=[(6, 20, 13, 29)], skin_from=17, drop=[(6, 25, 14, 33), (6, 29, 17, 33)], keep=[(17, 10, 28, 33)]),
    ("waves", "N"): dict(skin_from=40, drop=[(7, 32, 24, 33)]),
}


def all_heads():
    return {(s, v): compose(v, lift(*spec, **EXTRA.get((s, v), {}))) for s, vs in STYLES.items() for v, spec in vs.items()}


ACC, LENS = (8, 9)


def put(l, pts, reg, t):
    for p in pts:
        l[p] = (reg, t)


def bar(x0, x1, y):
    return [(x, y) for x in range(x0, x1 + 1)]


def col(x, y0, y1):
    return [(x, y) for y in range(y0, y1 + 1)]


def wear(l, view, acc):
    l = Layer(l)
    if acc == "none":
        return l
    if acc == "glasses":
        if view == "S":
            put(
                l,
                bar(11, 14, 18)
                + bar(17, 20, 18)
                + bar(11, 14, 21)
                + bar(17, 20, 21)
                + col(11, 19, 20)
                + col(14, 19, 20)
                + col(17, 19, 20)
                + col(20, 19, 20),
                ACC,
                120,
            )
            put(l, [(15, 19), (16, 19), (10, 19), (21, 19)], ACC, 70)
        elif view == "W":
            put(l, bar(9, 13, 17) + bar(10, 13, 20) + col(13, 18, 19) + [(9, 18), (9, 19)], ACC, 120)
            put(l, bar(14, 16, 18), ACC, 70)
    elif acc == "shades":
        if view == "S":
            put(l, bar(10, 21, 18), ACC, 120)
            put(l, bar(11, 14, 19) + bar(17, 20, 19) + bar(11, 14, 20) + bar(17, 20, 20) + bar(12, 13, 21) + bar(18, 19, 21), LENS, 60)
            put(l, [(12, 19), (18, 19)], LENS, 255)
            put(l, [(13, 20), (19, 20)], LENS, 150)
            put(l, [(15, 19), (16, 19)], ACC, 60)
        elif view == "W":
            put(l, bar(9, 16, 17), ACC, 120)
            put(l, bar(9, 13, 18) + bar(9, 13, 19) + bar(10, 12, 20), LENS, 60)
            put(l, [(10, 18)], LENS, 255)
            put(l, [(11, 19)], LENS, 150)
    elif acc == "bandaid":
        if view == "S":
            put(l, [(17, 22), (18, 22), (19, 22), (18, 23), (19, 23)][:3] + [(17, 21), (19, 21), (18, 21)], ACC, 235)
            put(l, [(18, 21), (18, 22)], ACC, 140)
        elif view == "W":
            put(l, bar(11, 14, 21) + bar(11, 14, 22), ACC, 235)
            put(l, [(12, 21), (13, 22)], ACC, 140)
    elif acc == "headband":
        for (x, y), v in list(l.items()):
            if v[0] not in (HAIR, SKIN):
                continue
            if view == "S":
                d = y - (14 - (abs(x - 15.5) < 4))
                ok = 6 <= x <= 25
            elif view == "W":
                d = y - (13 + (x - 8) // 5)
                ok = x <= 24
            else:
                d = y - 15
                ok = 6 <= x <= 25
            if ok and 0 <= d <= 1:
                l[x, y] = (ACC, (210 if d == 0 else 110) - int(abs(x - 15.5) * 5))
        if view == "N":
            put(l, [(14, 17), (15, 17), (16, 17), (17, 17)], ACC, 90)
            put(l, [(14, 18), (17, 18), (13, 19), (18, 19), (18, 20)], ACC, 170)
        if view == "W":
            put(l, [(24, 18), (25, 19), (26, 20)], ACC, 150)
            put(l, [(24, 19), (25, 20)], ACC, 90)
    elif acc == "beanie":
        top = 5
        for p in [p for p in l if p[1] <= 13 and p[0] <= (25 if view == "W" else 31) and (l[p][0] != 0)]:
            del l[p]
        cx = 16 if view == "W" else 15.5
        for y in range(top, 14):
            for x in range(W):
                u = (x - cx) / 9.6
                v = (y - 14) / 8.4
                if u * u + v * v <= 1:
                    l[x, y] = (ACC, int(max(25, min(235, 215 - abs(u + 0.25) * 120 - (y - top) * 4 - (18 if x % 3 == 0 else 0)))))
        for y in (13, 14, 15):
            for x in range(6, 26):
                if y == 15 and x in (6, 25):
                    continue
                l[x, y] = (ACC, (235 if y == 13 else 190 if y == 14 else 95) - (70 if x % 2 else 0))
        put(l, [(int(cx), 3), (int(cx) + 1, 3), (int(cx) - 1, 4), (int(cx), 4), (int(cx) + 1, 4), (int(cx) + 2, 4)], ACC, 240)
        for p in [p for p in l if l[p][0] == OUT and p[1] < 16]:
            del l[p]
    elif acc == "headphones":
        crown = max(7, min((y for (x, y), v in l.items() if 14 <= x <= 17)))
        if view in "SN":
            for x in range(6, 26):
                u = (x - 15.5) / 9.4
                y = 17 - (18 - crown) * max(0, 1 - u * u) ** 0.5
                for k in range(2):
                    yy = int(round(y)) + k
                    l[x, yy] = (ACC, 200 if k == 0 else 90)
            for y in range(int(17 - (18 - crown) * 0.42), 18):
                put(l, [(6, y), (25, y)], ACC, 130)
            for x0 in (5, 24):
                for y in range(17, 23):
                    for x in range(x0, x0 + 3):
                        if y in (17, 22) and x == (x0 if x0 == 5 else x0 + 2):
                            continue
                        l[x, y] = (ACC, (215 if x == x0 + 1 else 120) - (60 if y == 22 else 0))
        else:
            for y in range(crown - 1, 17):
                put(l, [(16, y)], ACC, 190)
                put(l, [(17, y)], ACC, 100)
            for y in range(16, 23):
                for x in range(14, 20):
                    if x in (14, 19) and y in (16, 22):
                        continue
                    edge = x in (14, 19) or y in (16, 22)
                    l[x, y] = (ACC, 100 if edge else 220)
            put(l, [(16, 19), (17, 19), (16, 20), (17, 20)], ACC, 40)
        for p in [p for p in l if l[p][0] == OUT and p[1] < crown]:
            del l[p]
    outline(l)
    return l


def shrink(l, cols, rowsgone):
    """Drops whole rows and columns, so the pixels that stay are untouched."""
    cx = {x: i for i, x in enumerate((x for x in range(W) if x not in cols))}
    cy = {y: i for i, y in enumerate((y for y in range(H) if y not in rowsgone))}
    o = Layer({(cx[x], cy[y]): v for (x, y), v in l.items() if x in cx and y in cy and (v[0] != OUT)})
    outline(o)
    return o


def small(l, view):
    if view == "W":
        return shrink(l, {10, 14, 18, 21, 23, 26, 29}, {9, 11, 13, 15, 22, 26, 29, 32})
    k = Layer(l)
    for x in (12, 13, 18, 19):
        if k[x, 19][0] in (WHITE, PUPIL, IRIS):
            k[x, 19] = (SKIN, 7 * 28)
            k[x, 20] = (PUPIL, 0)
    return shrink(k, {8, 10, 15, 21, 23, 27, 4}, {9, 11, 13, 15, 22, 26, 29, 32})


HEADWEAR = ["none", "glasses", "shades", "headphones", "bandaid", "headband", "beanie"]


def even_shading(head):
    """The hair comes from cast members with light and dark hair, so each view is brought to a similar mean shade."""
    shades = [v[1] / 255 for v in head.values() if v[0] == HAIR]
    target = min(0.52, max(0.42, sum(shades) / len(shades)))
    low, high = 0.2, 3.0
    for _ in range(20):
        power = (low + high) / 2
        if sum(t**power for t in shades) / len(shades) > target:
            low = power
        else:
            high = power
    for p, v in head.items():
        if v[0] == HAIR:
            head[p] = (HAIR, round(255 * (v[1] / 255) ** power))


def every_head():
    base = all_heads()
    for head in base.values():
        even_shading(head)
    out = {}
    for s in STYLES:
        for a in HEADWEAR:
            for v in "SWN":
                out[s, a, v] = wear(base[s, v], v, a)
            out[s, a, "w"] = small(out[s, a, "W"], "W")
            out[s, a, "k"] = small(out[s, a, "S"], "S")
    return out


RAMP = {
    OUT: [(42, 24, 16)] * 2,
    SKIN: [(86, 42, 24), (166, 98, 47), (236, 164, 94), (250, 194, 128)],
    HAIR: [(24, 14, 11), (54, 33, 22), (84, 52, 33), (140, 90, 56)],
    WHITE: [(120, 120, 110), (251, 239, 203)],
    PUPIL: [(12, 8, 8)] * 2,
    IRIS: [(40, 90, 150)] * 2,
    7: [(60, 10, 16), (230, 60, 60)],
    8: [(60, 16, 24), (150, 36, 40), (232, 92, 76)],
    9: [(20, 24, 34), (60, 70, 92), (190, 220, 236)],
}


def color(v, ramps=RAMP):
    r = ramps[v[0]]
    f = v[1] / 255 * (len(r) - 1)
    i = min(int(f), len(r) - 2)
    f -= i
    return tuple((int(r[i][k] + (r[i + 1][k] - r[i][k]) * f) for k in range(3))) + (255,)


def contact(cells, out, ncol, S=6, box=(0, 0, 32, 36), ramps=None, bg=(120, 170, 120, 255)):
    bw, bh = (box[2] - box[0], box[3] - box[1])
    nr = (len(cells) + ncol - 1) // ncol
    im = Image.new("RGBA", (ncol * (bw * S + 4), nr * (bh * S + 4)), (255, 255, 255, 255))
    for i, l in enumerate(cells):
        t = Image.new("RGBA", (bw, bh), bg)
        for (x, y), c in l.items():
            if box[0] <= x < box[2] and box[1] <= y < box[3]:
                t.putpixel((x - box[0], y - box[1]), color(c, ramps or RAMP))
        im.paste(t.resize((bw * S, bh * S), 0), (i % ncol * (bw * S + 4), i // ncol * (bh * S + 4)))
    im.convert("RGB").save(out)


ACCENT = 7
UNI, SHIRT, TRIM, PANTS, SHOE, SOCK, PACK, PACKTRIM, BOOK, PAGE = (10, 11, 12, 13, 14, 15, 16, 17, 18, 19)


def lerp(pts, y):
    if y <= pts[0][0]:
        return pts[0][1]
    for (y0, x0), (y1, x1) in zip(pts, pts[1:]):
        if y <= y1:
            return x0 + (x1 - x0) * (y - y0) / (y1 - y0)
    return pts[-1][1]


def box(p, b):
    return b[0] <= p[0] <= b[2] and b[1] <= p[1] <= b[3]


POSE = {
    "S": dict(
        view="S",
        mid=[(25, 15.5)],
        half=6,
        left=[(26, 8), (29, 9)],
        right=[(26, 23), (29, 22)],
        hands=[(5, 42, 9, 46), (23, 42, 27, 46)],
        shoes=[(0, 57, 31, 63)],
        top=25,
        hip=41,
        hem=42,
        head=("S", 0, 0),
    ),
    "SA": dict(
        view="S",
        mid=[(25, 15)],
        half=6,
        left=[(26, 7), (29, 9)],
        right=[(26, 22), (29, 21)],
        hands=[(3, 35, 8, 40), (23, 39, 28, 44)],
        shoes=[(10, 53, 13, 56), (13, 57, 24, 63)],
        top=25,
        hip=40,
        hem=42,
        head=("S", 0, 1),
    ),
    "N": dict(
        view="N",
        mid=[(25, 15.5)],
        half=6,
        left=[(27, 8), (30, 9)],
        right=[(27, 23), (30, 22)],
        hands=[(5, 42, 9, 46), (23, 42, 27, 46)],
        shoes=[(0, 57, 31, 63)],
        top=25,
        hip=43,
        hem=43,
        head=("N", 0, 0),
    ),
    "N0": dict(
        view="N",
        mid=[(25, 15.5)],
        half=6,
        left=[(27, 8), (32, 10)],
        right=[(27, 23), (33, 22)],
        hands=[(0, 38, 5, 42), (25, 39, 31, 45)],
        shoes=[(10, 56, 16, 62), (17, 53, 25, 63)],
        top=25,
        hip=42,
        hem=42,
        head=("N", 0, 1),
    ),
    "N1": dict(
        view="N",
        mid=[(26, 16.5)],
        half=6,
        left=[(28, 9), (33, 11.6)],
        right=[(28, 24), (33, 22)],
        hands=[(0, 38, 5, 42), (26, 39, 31, 44)],
        shoes=[(4, 54, 10, 60), (22, 53, 29, 63)],
        top=26,
        hip=42,
        hem=42,
        head=("N", 1, 2),
    ),
    "N2": dict(
        view="N",
        mid=[(25, 16)],
        half=6,
        left=[(27, 8), (32, 10)],
        right=[(27, 24), (32, 22)],
        hands=[(2, 38, 7, 43), (24, 39, 30, 44)],
        shoes=[(9, 56, 15, 62), (17, 53, 26, 63)],
        top=25,
        hip=42,
        hem=42,
        head=("N", 1, 1),
    ),
    "W": dict(
        view="W",
        mid=[(25, 12.5), (28, 11)],
        arm=[(27, 16, 20), (38, 16, 20), (41, 16, 20)],
        hands=[(15, 42, 20, 45)],
        shoes=[(0, 57, 31, 63)],
        top=25,
        hip=43,
        hem=43,
        back=22,
        head=("W", 0, 0),
    ),
    "WA": dict(
        view="W",
        mid=[(26, 14.5), (29, 13.6), (40, 12.6)],
        fore=[(32, 11)],
        arm=[(28, 18, 21), (31, 19, 24), (34, 21, 27), (39, 23, 29)],
        hands=[(2, 37, 8, 41), (25, 38, 30, 44)],
        shoes=[(0, 54, 8, 62), (25, 53, 31, 62)],
        top=26,
        hip=40,
        hem=43,
        back=23,
        head=("W", 1, 2),
    ),
    "WB": dict(
        view="W",
        mid=[(27, 14.5), (30, 14), (40, 13)],
        fore=[(32, 11)],
        arm=[(29, 18, 22), (32, 19, 25), (35, 22, 28), (39, 24, 30)],
        hands=[(2, 37, 8, 41), (26, 38, 31, 43)],
        shoes=[(0, 55, 8, 62), (26, 53, 31, 62)],
        top=27,
        hip=40,
        hem=42,
        back=24,
        head=("W", 2, 3),
    ),
    "WP": dict(
        view="W",
        mid=[(26, 14.5), (29, 13.6), (39, 12.6)],
        fore=[(31, 11)],
        arm=[(28, 18, 22), (31, 19, 25), (34, 22, 28), (38, 24, 30)],
        hands=[(2, 36, 7, 40), (26, 37, 31, 42)],
        shoes=[(0, 54, 9, 62), (26, 52, 31, 61)],
        top=26,
        hip=40,
        hem=42,
        back=23,
        head=("W", 2, 2),
    ),
    "ATK": dict(
        view="E",
        mid=[(32, 15.5), (37, 14.5), (42, 13)],
        arm=[(30, 18, 24), (35, 18, 24)],
        fore=[(32, 8.6), (35, 8), (37, 7), (44, 7)],
        hands=[(2, 39, 7, 43), (26, 31, 31, 35)],
        shoes=[(0, 57, 6, 62), (17, 58, 27, 62)],
        top=31,
        hip=43,
        hem=45,
        back=8,
        head=("w", 18, 32),
    ),
    "GRD": dict(
        view="G",
        mid=[(24, 16)],
        half=6,
        left=[(24, 7), (30, 8)],
        right=[(24, 24), (30, 24)],
        hands=[(6, 32, 9, 35), (24, 31, 27, 35)],
        shoes=[(0, 57, 31, 63)],
        top=23,
        hip=40,
        hem=42,
        head=("S", 0, -1),
    ),
    "DSH": dict(
        view="E",
        mid=[(34, 24), (38, 23), (41, 21.5), (44, 18)],
        arm=[(41, 23, 27), (46, 24, 28)],
        fore=[(33, 14), (37, 16), (40, 12.5), (43, 9)],
        hands=[(5, 39, 9, 43), (26, 43, 31, 46)],
        shoes=[(0, 56, 5, 62), (18, 58, 27, 62)],
        top=33,
        hip=46,
        hem=47,
        back=11,
        head=("w", 25, 37),
    ),
    "KNK": dict(
        view="S",
        mid=[(32, 15.5), (36, 16.3), (42, 17)],
        half=5,
        left=[(32, 9), (34, 11.4), (40, 11)],
        right=[(28, 17), (33, 18.4), (34, 26)],
        hands=[(0, 33, 7, 40), (24, 23, 31, 30)],
        shoes=[(4, 58, 11, 62), (22, 58, 31, 62)],
        top=31,
        hip=43,
        hem=44,
        head=("k", 14, 32),
    ),
}


def parts(n):
    """Labels every pixel below the head: (part, shade, how far it is from the chest line)."""
    im = cell(n)
    d = POSE[n]
    out = {}
    keep_y = d["top"]
    hv, hx, hy = d["head"]
    for y in range(H):
        for x in range(W):
            p = im.getpixel((x, y))
            if p[3] == 0:
                continue
            c = tone(p)
            L = lum(p)
            q = (x, y)
            raised = (
                n in ("KNK", "ATK")
                and any((box(q, b) for b in d["hands"] + [(17, 28, 31, 34)]))
                and (not (n == "KNK" and x < 20 and (y < 31)))
                and (not (n == "ATK" and x < 19 and (y < 31)))
            )
            if n == "DSH" and x >= 19 and (y <= 36 + (x < 22)):
                continue
            if y < keep_y and (not raised):
                continue
            if n == "ATK" and y <= 32 and (9 <= x <= 20) and (not (x <= 11 and y >= 32)):
                if not raised or x < 20:
                    continue
            if n == "KNK" and y <= 32 and (x < 18):
                continue
            if n == "GRD" and y <= 24 and (11 <= x <= 20):
                continue
            hand = any((box(q, b) for b in d["hands"])) and c not in "bn"
            shoe = any((box(q, b) for b in d["shoes"]))
            if c == "#" and any(
                (not (0 <= x + a < W and 0 <= y + b < H) or im.getpixel((x + a, y + b))[3] == 0 for a, b in ((1, 0), (-1, 0), (0, 1), (0, -1)))
            ):
                out[q] = ("line", 0)
            elif hand and (c in "srohwc" or L > 45):
                out[q] = ("skin", min(255, int((L - 40) * 1.45)))
            elif shoe:
                out[q] = ("shoe", max(0, min(255, int((L - 30) * 1.2))))
            elif y >= d["hip"] and (not (c in "bn" and y <= d["hem"] + 1)):
                out[q] = ("leg", max(0, min(255, int((L - 20) * 4.6))))
            else:
                out[q] = ("top", max(0, min(255, int((L - 18) * 5.6))) if c in "bn%#" else 165, c, L)
    return out


def chest(n, x, y):
    return x - lerp(POSE[n]["mid"], y)


def is_sleeve(n, x, y):
    d = POSE[n]
    if "left" in d:
        return x <= lerp(d["left"], y) or x >= lerp(d["right"], y)
    if "fore" in d and y >= d["fore"][0][0] and (x <= lerp(d["fore"], y)):
        return True
    a = d["arm"]
    if y < a[0][0] or y > a[-1][0] + 3:
        return False
    return lerp([(r[0], r[1]) for r in a], y) <= x <= lerp([(r[0], r[2]) for r in a], y) + 0.99


UNIFORMS = ["blazer", "vest", "hoodie", "cardigan", "varsity"]


def uniform(n, style):
    d = POSE[n]
    ps = parts(n)
    l = Layer()
    v = d["view"]
    neck = d["top"]
    small_ = n in ("ATK", "DSH", "KNK")
    for (x, y), q in ps.items():
        if q[0] == "line":
            l[x, y] = (OUT, 0)
            continue
        if q[0] != "top":
            if q[0] == "skin":
                l[x, y] = (SKIN, q[1])
            continue
        _, t, c, L = q
        u = chest(n, x, y)
        f = u if v in "SG" else u if v == "W" else -u
        dy = y - neck
        sleeve = is_sleeve(n, x, y)
        bottom = d["hem"] - y
        near_hand = any((b[0] - 1 <= x <= b[2] + 1 and b[1] - 3 <= y <= b[3] for b in d["hands"])) and sleeve
        book = n == "GRD" and 26 <= y <= 36 and (9 <= x <= 23) and (not any((box((x, y), b) for b in d["hands"])))
        if book:
            l[x, y] = (PAGE, min(255, int(L * 1.1))) if c in "wcprsho" and y <= 30 else (BOOK, t)
            continue
        warmc = c in "horscwp"
        if style == "blazer":
            if c in "r":
                l[x, y] = (ACCENT, min(255, int(60 + L * 3)))
            elif c in "wc":
                l[x, y] = (SHIRT, min(255, int(L * 1.05)))
            elif c in "ohs":
                l[x, y] = (TRIM, min(255, int(L * 1.7)))
            elif c == "p" and v != "N" and (abs(u) <= 3.2):
                l[x, y] = (SHIRT, min(255, int(L * 0.95)))
            else:
                l[x, y] = (UNI, t if c in "bn%" else 70)
            continue
        fold = t if c in "bn%" else 150
        if v == "N" and c not in "bn%":
            fold = 120
        front = v in "SG"
        side = v in "WE"
        au = abs(u)
        vdepth = 99 if front and (not small_) else 7
        if style == "vest":
            vneck = 2.6 - dy * 0.24 if front else 1.5 - dy * 0.05
            if sleeve:
                l[x, y] = (SHIRT, int(95 + fold * 0.62))
            elif v != "N" and au <= vneck and (dy <= vdepth):
                l[x, y] = (ACCENT, 130 + int(40 * (u < 0))) if au < (0.9 if front and (not small_) else 0.7) and dy >= 2 else (SHIRT, 225)
            elif front and (not small_) and (au <= vneck + 1.05):
                l[x, y] = (ACCENT, 205)
            elif bottom in (0, 1):
                l[x, y] = (ACCENT, 150) if bottom == 1 else (UNI, 45)
            elif dy <= 1 and v == "N":
                l[x, y] = (SHIRT, 190)
            else:
                l[x, y] = (UNI, min(255, fold + (18 if x % 2 == 0 else 0)))
        elif style == "hoodie":
            if near_hand and (not c in "bn"):
                l[x, y] = (UNI, 60)
            elif sleeve:
                l[x, y] = (UNI, fold)
            elif v == "N":
                e = (u / 5.4) ** 2 + ((dy - 1) / 6.0) ** 2
                l[x, y] = (UNI, 25) if 0.78 < e <= 1.12 and dy >= 0 else (UNI, min(255, fold + 45) if e <= 0.78 else fold)
                if bottom in (0, 1):
                    l[x, y] = (UNI, 60 + 60 * (x % 2))
            else:
                vneck = 2.2 - dy * 0.5 if front else 1.2 - dy * 0.4
                if au <= vneck:
                    l[x, y] = (ACCENT, 190)
                elif dy <= 3 and au <= 5.4 - dy * 0.4 and front or (side and dy <= 3 and (au <= 5)):
                    l[x, y] = (UNI, 235 if dy < 3 else 30)
                elif front and au < 0.7:
                    l[x, y] = (UNI, 20 if y % 2 else 120)
                elif side and au < 0.8:
                    l[x, y] = (UNI, 30)
                elif front and 1.2 < au < 2.2 and (4 <= dy <= (7 if u < 0 else 6)):
                    l[x, y] = (SHIRT, 235)
                elif side and 1.2 < au < 2.2 and (4 <= dy <= 6):
                    l[x, y] = (SHIRT, 235)
                elif bottom in (0, 1):
                    l[x, y] = (UNI, 60 + 60 * (x % 2))
                elif front and 3 <= bottom <= 7 and (not small_) and (abs(au - (4.6 if bottom < 5 else 3.4)) < 0.6):
                    l[x, y] = (UNI, 35)
                elif front and bottom == 7 and (au < 3.4) and (not small_):
                    l[x, y] = (UNI, 35)
                else:
                    l[x, y] = (UNI, fold)
        elif style == "cardigan":
            vneck = 3.0 - dy * 0.27 if front else 1.7 - dy * 0.1
            if near_hand and c not in "bn":
                l[x, y] = (ACCENT, 170)
            elif sleeve:
                l[x, y] = (UNI, min(255, fold + (14 if y % 2 else 0)))
            elif v != "N" and au <= vneck and (dy <= vdepth):
                l[x, y] = (ACCENT, 120 + int(40 * (u < 0))) if au < (0.9 if front and (not small_) else 0.7) and dy >= 2 else (SHIRT, 225)
            elif front and (not small_) and (au <= vneck + 1.05):
                l[x, y] = (ACCENT, 225) if dy < 11 else (UNI, 30)
            elif side and 0 <= f - vneck < 1 or (side and dy > vdepth and (au < 0.7)):
                l[x, y] = (ACCENT, 200)
            elif v != "N" and au < 0.8:
                l[x, y] = (TRIM, 235) if dy % 3 == 0 else (UNI, 40)
            elif bottom in (0, 1):
                l[x, y] = (ACCENT, 190) if bottom == 1 else (UNI, 40)
            elif dy <= 1 and v == "N":
                l[x, y] = (ACCENT, 200)
            else:
                l[x, y] = (UNI, min(255, fold + (14 if y % 2 else 0)))
        elif style == "varsity":
            if near_hand and c not in "bn":
                l[x, y] = (ACCENT, 190 if y % 2 else 90)
            elif sleeve:
                l[x, y] = (SHIRT, int(85 + fold * 0.62))
            elif bottom in (0, 1, 2):
                l[x, y] = (ACCENT, 200) if bottom == 1 else (UNI, 45)
            elif dy <= 1 and (v == "N" or au > 1.6):
                l[x, y] = (ACCENT, 200 if dy == 0 else 110)
            elif v == "N":
                l[x, y] = (UNI, fold)
                if not small_ and (int(round(u * 2)), dy) in WPATCH:
                    l[x, y] = (SHIRT, 215)
            else:
                open_ = 1.7 if front else 0.9
                if au <= open_:
                    l[x, y] = (SHIRT, 240 if au < 1 else 190)
                elif au <= open_ + 1:
                    l[x, y] = (UNI, 35 if dy % 3 else 200)
                elif (
                    front
                    and (not small_)
                    and (3.1 <= u <= 5.9)
                    and (5 <= dy <= 8)
                    and (dy in (5, 6, 7) and u < 4 or (dy == 8 and u < 5.9) or (dy == 5 and u >= 4) or (u >= 5 and dy >= 5))
                ):
                    l[x, y] = (ACCENT, 235)
                else:
                    l[x, y] = (UNI, fold)
    return l


WPATCH = {
    (u, dy)
    for dy, row in enumerate(["#.....#", "#.....#", "#..#..#", "#.#.#.#", "##...##", "#.....#"], 6)
    for u2, ch in enumerate(row)
    for u in ((u2 - 3) * 2 + 1, (u2 - 3) * 2 - 1 + 2)
    if ch == "#"
}


def distance(points, targets, limit):
    near = set()
    ts = set(targets)
    for x, y in points:
        if any(((x + a, y + b) in ts for a in range(-limit, limit + 1) for b in range(-limit, limit + 1) if abs(a) + abs(b) <= limit)):
            near.add((x, y))
    return near


LOWER = ["slacks", "skirt", "shorts"]


def lower(n, style):
    """Legs and shoes. The third value flags the ankle, which tall shoes cover."""
    ps = parts(n)
    d = POSE[n]
    l = Layer()
    leg = {p: q[1] for p, q in ps.items() if q[0] == "leg"}
    shoe = {p: q[1] for p, q in ps.items() if q[0] == "shoe"}
    ankle = distance(leg, shoe, 3)
    for p, t in shoe.items():
        l[p] = (SHOE, t)
    hipx = (
        lerp(d["mid"], d["hip"])
        if d["view"] in "SGN"
        else sum((x for x, y in leg if y <= d["hip"] + 3)) / max(1, sum((1 for x, y in leg if y <= d["hip"] + 3)))
    )
    hip = d["hip"]
    short = distance(leg, shoe, 2)
    knee = distance(leg, shoe, 3)
    for (x, y), t in leg.items():
        far = ((x - hipx) ** 2 * 0.55 + (y - hip) ** 2) ** 0.5
        if style == "slacks" or (style == "shorts" and far <= 8.4):
            l[x, y] = (PANTS, t if not (style == "shorts" and far > 7.4) else max(0, t - 90))
        elif (x, y) in (knee if style == "skirt" else short):
            l[x, y] = (SOCK, min(255, 110 + t // 2))
        else:
            l[x, y] = (SKIN, min(255, 40 + int(t * 0.85)))
    if style == "skirt":
        length = 9 if n not in ("ATK", "DSH", "KNK") else 8
        solid = [p for p, q in ps.items() if q[0] in ("leg", "line") and hip <= p[1] <= hip + length]
        for y in range(hip, hip + length + 1):
            xs = [x for x, yy in solid if yy == y]
            if not xs:
                continue
            a, b = (min(xs), max(xs))
            flare = (y - hip) / length
            mid = hipx
            a = max(a, int(mid - 6 - 3.4 * flare))
            b = min(b, int(round(mid + 6 + 3.4 * flare)))
            if d["view"] in "SGN" and n != "KNK":
                a = min(a, int(mid - 5.5 - 2.2 * flare))
                b = max(b, int(round(mid + 5.5 + 2.2 * flare)))
            for x in range(a, b + 1):
                pleat = (x - int(mid) + 40) % 4
                l[x, y] = (PANTS, [205, 150, 110, 45][pleat] - (50 if y == hip + length else 0) - (40 if y == hip else 0)) if a < x < b else (OUT, 0)
        for x in range(W):
            if l.get((x, hip + length), (0,))[0] == PANTS and (x, hip + length + 1) in l and (l[x, hip + length + 1][0] != PANTS):
                l[x, hip + length + 1] = (OUT, 0)
    for p in ankle:
        if p in l and l[p][0] in (PANTS, SKIN, SOCK):
            l[p] = (*l[p], 1)
    return l


def shape(l, rowsd, reg):
    for y, (a, b) in rowsd.items():
        for x in range(a, b + 1):
            l[x, y] = (reg, 150)


PACKS = ["classic", "messenger", "street"]


def pack(n, style):
    """(behind the body, over the body)"""
    d = POSE[n]
    v = d["view"]
    back, over = (Layer(), Layer())
    top = d["top"]
    mid = lerp(d["mid"], top)
    ps = parts(n)
    body = {p for p, q in ps.items() if q[0] == "top"}
    torso = lambda x, y: (x, y) in body and (not is_sleeve(n, x, y))
    hv, hx, hy = d["head"]
    if style == "messenger":
        flip = -1 if v == "N" else 1
        if v in "SGN":
            hipx = mid - 7.5 * flip if v != "N" else mid + 7.5
            y0, y1 = (top + 2, d["hem"] - 2)
            for y in range(y0 - 1, y1 + 1):
                s = (y - y0) / (y1 - y0)
                xc = mid + (4.5 - 10 * s) * flip if v != "N" else mid - 4.5 + 10 * s
                for x in (int(xc), int(xc) + 1):
                    if (x, y) in body and (not (v == "G" and 26 <= y <= 36)):
                        over[x, y] = (PACK, 200 if x == int(xc) else 90)
            bx = int(mid - 9) if v != "N" else int(mid + 3)
            for y in range(d["hem"] - 4, d["hem"] + 5):
                for x in range(bx, bx + 7):
                    e = x in (bx, bx + 6) or y in (d["hem"] - 4, d["hem"] + 4)
                    over[x, y] = (OUT, 0) if e else (PACK, 215 if y < d["hem"] else 60 if y == d["hem"] else 150)
            over[bx + 3, d["hem"] + 1] = (TRIM, 235)
        else:
            sgn = 1 if v == "W" else -1
            bx = (17 if n == "W" else 16) if v == "W" else d["back"] + 1
            if n == "DSH":
                bx = 10
            by = d["hem"] - 4
            for y in range(top + 1, by + 1):
                s = (y - top - 1) / max(1, by - top - 1)
                xc = mid + 3 * sgn + (bx + 3 - mid - 3 * sgn) * s
                for x in (int(xc), int(xc) + 1):
                    if (x, y) in body:
                        over[x, y] = (PACK, 200 if x == int(xc) else 90)
            for y in range(by, by + 9):
                for x in range(bx, bx + 8):
                    e = x in (bx, bx + 7) or y in (by, by + 8)
                    over[x, y] = (OUT, 0) if e else (PACK, 215 if y < by + 4 else 60 if y == by + 4 else 150)
            over[bx + 4, by + 5] = (TRIM, 235)
        hands = {p for p, q in ps.items() if q[0] == "skin"}
        for p in list(over):
            if p in hands or (p in body and is_sleeve(n, *p) and (p[1] > d["hem"] - 8) and (v != "N")):
                del over[p]
        return (back, over)
    tall = style == "street"
    if v == "N":
        x0, x1 = (int(mid - 5), int(mid + 6))
        y0 = top + (1 if tall else 3)
        y1 = d["hem"] - (0 if not tall else 0)
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                corner = y in (y0, y1) and x in (x0, x1)
                if corner:
                    continue
                e = x in (x0, x1) or y in (y0, y1)
                t = 190 - int((x - x0) * 7)
                over[x, y] = (OUT, 0) if e else (PACK, t)
        if tall:
            for x in range(x0 + 1, x1):
                over[x, y0 + 3] = (PACK, 30)
                over[x, y0 + 8] = (ACCENT, 220)
                over[x, y0 + 9] = (ACCENT, 130)
            for y in range(y0 + 1, y0 + 3):
                for x in range(x0 + 1, x1):
                    over[x, y] = (PACK, 235 if y == y0 + 1 else 150)
            for y in range(y0 + 3, y0 + 7):
                over[int(mid), y] = (TRIM, 220)
        else:
            for x in range(x0 + 1, x1):
                over[x, y0 + 5] = (PACK, 25)
            for x in range(x0 + 3, x1 - 2):
                over[x, y0 + 7] = (PACK, 40)
                over[x, y1 - 2] = (PACK, 40)
            for y in range(y0 + 7, y1 - 1):
                over[x0 + 3, y] = (PACK, 40)
                over[x1 - 3, y] = (PACK, 40)
            over[int(mid), y0 + 5] = (TRIM, 240)
            over[int(mid) + 1, y0 + 5] = (TRIM, 170)
            for x in range(int(mid) - 1, int(mid) + 3):
                over[x, y0 - 1] = (OUT, 0)
    elif v in "SG":
        span = 7 if v == "G" else 11 if n != "KNK" else 8
        for side in (-1, 1):
            for dy in range(0, span):
                y = top + 1 + dy
                if v == "G" and y >= 26:
                    break
                xx = lerp(d["mid"], y) + side * (4.6 if n != "KNK" else 4)
                x = int(round(xx - 0.5))
                for i, t in ((0, 200), (1, 80)):
                    if (x + i, y) in body:
                        over[x + i, y] = (PACK, t)
                if tall and dy == 5 and ((x, y) in over):
                    over[x, y] = (TRIM, 220)
    else:
        sgn = 1 if v == "W" else -1
        if n == "DSH":
            for i in range(11):
                for j in range(7):
                    x = 9 + i
                    y = 36 - j - i // 3 + 1
                    e = i in (0, 10) or j == 6
                    back[x, y] = (OUT, 0) if e else (PACK, 200 - j * 12)
            for i in range(1, 10):
                back[9 + i, 33 - i // 3 + 1] = (PACK, 35)
        else:
            b = d["back"]
            wide = 7 if not tall else 6
            y0 = top + (2 if not tall else 0) - (1 if n == "ATK" else 0)
            y1 = min(d["hem"] - 1, y0 + (14 if not tall else 16))
            if n == "ATK":
                y1 = y0 + 11
            for y in range(y0, y1 + 1):
                for i in range(-3, wide + 1):
                    x = b + sgn * i
                    if y in (y0, y1) and i >= wide - 1:
                        continue
                    e = i == wide or y in (y0, y1) or (i == wide - 1 and y in (y0 + 1, y1 - 1))
                    back[x, y] = (OUT, 0) if e else (PACK, 205 - i * 14)
            for i in range(-3, wide):
                x = b + sgn * i
                if tall:
                    back[x, y0 + 3] = (PACK, 30)
                    back[x, y0 + 8] = (ACCENT, 210)
                    back[x, y0 + 9] = (ACCENT, 120)
                else:
                    back[x, y0 + 5] = (PACK, 25)
            if not tall:
                for y in range(y0 + 7, y1 - 1):
                    back[b + sgn * (wide - 2), y] = (PACK, 60)
        for dy in range(1, 9 if n != "DSH" else 5):
            y = top + dy
            x = int(round(lerp(d["mid"], y) + sgn * (3.6 + (dy > 5) * 0.8)))
            for i, t in ((0, 200), (1, 80)):
                if (x + i, y) in body:
                    over[x + i, y] = (PACK, t)
    return (back, over)


def scarf(n):
    d = POSE[n]
    l = Layer()
    hv, hx, hy = d["head"]
    v = d["view"]
    s = n in ("ATK", "DSH", "KNK")
    cx = 15.5 + hx if not s else hx
    y0 = 24 + hy if not s else hy
    if v == "W":
        cx = 15 + hx
    if n == "ATK":
        cx, y0 = (15, 32)
    if n == "DSH":
        cx, y0 = (21.5, 36)
    if n == "KNK":
        cx, y0 = (14.5, 32)
    half = 5.6 if not s else 4
    if v == "W":
        half = 4.6
    for y in range(y0, y0 + (4 if not s else 3)):
        i = y - y0
        for x in range(int(cx - half), int(cx + half) + 2):
            if abs(x - cx) > half - (0.8 if i in (0, 3) else 0):
                continue
            l[x, y] = (ACC, [150, 235, 190, 90][i] - (60 if (x + i) % 4 == 0 else 0))
    tail = {"S": (2, 6), "G": (2, 2), "N": (-3, 7), "W": (4, 8), "E": (-4, 6)}[v]
    tx = int(cx) + tail[0]
    for i in range(tail[1]):
        for j, t in ((0, 215), (1, 170), (2, 95)):
            l[tx + j, y0 + 3 + i - s] = (ACC, t if i % 4 != 2 else 30)
    for j in (0, 2):
        l[tx + j, y0 + 3 + tail[1] - s] = (ACC, 130)
    return {p: v for p, v in l.items() if 0 <= p[0] < W}


def stack(n, uni="blazer", low="slacks", bag=None, scarf_=False, hair="messy", wearing="none", heads=None):
    l = Layer()
    b, o = pack(n, bag) if bag else ({}, {})
    l.update({p: v for p, v in b.items() if 0 <= p[0] < W})
    if b:
        outline(l)
    l.update(lower(n, low))
    l.update(uniform(n, uni))
    skirt = lower(n, low) if low == "skirt" else {}
    l.update({p: v for p, v in o.items() if 0 <= p[0] < W})
    if scarf_:
        l.update(scarf(n))
    hv, hx, hy = POSE[n]["head"]
    h = heads[hair, wearing, hv]
    if n in FACING_EAST:
        h = {(31 - x, y): v for (x, y), v in h.items()}
    dx, dy = chin_shift(n)
    for (x, y), v in h.items():
        if 0 <= x + dx < W and 0 <= y + dy < H:
            l[x + dx, y + dy] = v
    return l


def chin_shift(n):
    hv, hx, hy = POSE[n]["head"]
    if hv in "SWN":
        return (hx, hy)
    return {"w": (hx - (31 - 10), hy - 18), "k": (hx - 11, hy - 18)}[hv]


RAMP.update(
    {
        ACCENT: [(58, 12, 16), (116, 22, 24), (168, 44, 40)],
        UNI: [(17, 18, 28), (30, 34, 58), (40, 48, 80), (52, 66, 104)],
        SHIRT: [(80, 68, 60), (160, 136, 108), (222, 196, 150), (250, 236, 206)],
        TRIM: [(80, 48, 24), (150, 96, 42), (222, 164, 80)],
        PANTS: [(34, 28, 24), (58, 48, 42), (84, 68, 62), (104, 88, 80)],
        SHOE: [(60, 44, 36), (140, 117, 92), (216, 189, 148), (248, 228, 186)],
        SOCK: [(120, 110, 100), (220, 210, 190), (250, 245, 235)],
        PACK: [(50, 26, 14), (110, 62, 30), (160, 100, 50), (200, 140, 80)],
        PACKTRIM: [(60, 50, 40), (200, 190, 160)],
        BOOK: [(17, 18, 28), (30, 38, 66), (48, 64, 104)],
        PAGE: [(120, 90, 60), (220, 190, 140), (250, 236, 200)],
    }
)
VIEWS = "SWNwk"
BODY_ROWS = 16
FACING_EAST = ("ATK", "DSH")


def write_cell(image, column, row, height, layer):
    for (x, y), v in layer.items():
        if 0 <= x < W and 0 <= y < height:
            image.putpixel((column * W + x, row * height + y), (v[0], max(0, min(255, v[1])), v[2] if len(v) > 2 else 0, 255))


def bake():
    """The last body row is data: head offset and view, then the line above which a breath moves and whether to flip the head."""
    heads = every_head()
    image = Image.new("RGBA", (len(HEADWEAR) * len(VIEWS) * W, len(STYLES) * HEAD_H))
    for row, style in enumerate(STYLES):
        for i, wearing in enumerate(HEADWEAR):
            for j, view in enumerate(VIEWS):
                write_cell(image, i * len(VIEWS) + j, row, HEAD_H, heads[style, wearing, view])
    image.save(os.path.join(CONTENT, "act1-player-heads.png"), optimize=True)
    image = Image.new("RGBA", (len(POSE) * W, BODY_ROWS * H))
    for column, n in enumerate(POSE):
        layers = [uniform(n, u) for u in UNIFORMS] + [lower(n, s) for s in LOWER]
        bags = [pack(n, b) for b in PACKS]
        for behind, _ in bags:
            if behind:
                outline(behind)
        layers += [behind for behind, _ in bags] + [over for _, over in bags] + [scarf(n)]
        for row, layer in enumerate(layers):
            write_cell(image, column, row, H, layer)
        dx, dy = chin_shift(n)
        image.putpixel((column * W, (BODY_ROWS - 1) * H), (128 + dx, 128 + dy, VIEWS.index(POSE[n]["head"][0]), 255))
        image.putpixel((column * W + 1, (BODY_ROWS - 1) * H), (breath_line(n), 1 if n in FACING_EAST else 0, 0, 255))
    image.save(os.path.join(CONTENT, "act1-player-body.png"), optimize=True)
    return heads


def breath_line(n):
    x0, y0, x1, y1 = cell(n).getbbox()
    return y0 + int((y1 - y0) * 0.62)


def main():
    parser = argparse.ArgumentParser(description="Bake the player customizer layers.")
    parser.add_argument("--preview", help="also write a contact sheet of every pose in each uniform")
    args = parser.parse_args()
    heads = bake()
    if args.preview:
        contact([stack(n, u, heads=heads) for u in UNIFORMS for n in POSE], args.preview, len(POSE), S=5, box=(0, 4, 32, 64))


if __name__ == "__main__":
    main()
