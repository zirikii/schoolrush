#!/usr/bin/env python3
"""Draws act1-animals.png: the hens and lop bunnies of the School Garden.

    python3 tools/build_animal_art.py

Every cell is 32 x 32 with the feet on row 29. Each animal has a row, in the order of AnimalSystem.Roster. For each of
east, south and north there are four cells: standing, two steps, and head down. The last cell is asleep. West is east
mirrored. AnimalArt.cs reads the same grid.
"""

from cozy_art import *

CELL = 32
FEET = 29
COMB, BEAK, LEGS = (206, 58, 54, 255), (240, 172, 62, 255), (222, 142, 58, 255)
EYE, PINK = (40, 26, 26, 255), (232, 148, 148, 255)
WHITE = (250, 246, 238, 255)


def ball(draw, x0, y0, x1, y1, color):
    """A round body: lit from above, with a darker belly."""
    draw.ellipse((x0, y0, x1, y1), fill=shade(color, 0.8))
    h = y1 - y0
    draw.ellipse((x0, y0, x1, y1 - max(2, h // 5)), fill=color)
    if x1 - x0 > 6:
        draw.ellipse((x0 + 2, y0 + 1, x1 - 3, y0 + max(3, h // 2)), fill=shade(color, 1.12))


def hen(facing, pose, coat, wing, tail, small=0):
    image, draw = canvas(CELL, CELL)
    s = small
    step = {"a": 1, "b": -1}.get(pose, 0)
    low = pose == "eat"
    bottom = FEET - 4
    if pose == "sleep":
        ball(draw, 6 + s, 15 + s, 25 - s, FEET, coat)
        draw.polygon(((6 + s, 20), (2 + s, 12 + s), (8 + s, 13 + s), (11, 18)), fill=tail)
        ball(draw, 9 + s, 19 + s, 19, FEET - 3, wing)
        ball(draw, 17, 14 + s, 25 - s, 22, coat)
        draw.line((20, 18, 22, 18), fill=EYE)
        box(draw, 19, 12 + s, 4, 2, COMB)
        put(image, 24 - s, 19, BEAK)
        return outlined(image)

    if facing == "E":
        for x, lift in ((14, step > 0), (18, step < 0)):
            foot = x + (3 if lift else -1 if step else 0)
            draw.line((x, bottom, foot, FEET - 1 - lift * 2), fill=LEGS)
            box(draw, foot, FEET - lift * 2, 3, 1, LEGS)
        draw.polygon(((9 + s, 18 + s), (3 + s, 8 + s), (8 + s, 9 + s), (13, 16)), fill=tail)
        draw.line((5 + s, 10 + s, 9 + s, 16 + s), fill=shade(tail, 1.3))
        ball(draw, 6 + s, 13 + s, 23 - s, bottom + 1, coat)
        ball(draw, 9 + s, 16 + s, 18 - s // 2, bottom - 1, wing)
        if low:
            draw.polygon(((17, 16 + s), (23, 17 + s), (28, 25), (24, 27)), fill=coat)
            ball(draw, 22, 21, 28, 27, coat)
            box(draw, 26, 19, 3, 3, COMB)
            box(draw, 27, 26, 2, 3, BEAK)
            put(image, 26, 23, EYE)
        else:
            bob = 1 if step else 0
            draw.polygon(((16, 18), (18 + bob, 8 + s), (24 + bob, 8 + s), (23, 20)), fill=coat)
            ball(draw, 17 + bob, 5 + s, 24 + bob, 12 + s, coat)
            box(draw, 18 + bob, 2 + s, 2, 3, COMB)
            box(draw, 20 + bob, 1 + s, 2, 4, COMB)
            box(draw, 22 + bob, 3 + s, 2, 2, COMB)
            box(draw, 25 + bob, 8 + s, 3, 2, BEAK)
            box(draw, 23 + bob, 11 + s, 2, 3, COMB)
            put(image, 22 + bob, 8 + s, EYE)
            put(image, 22 + bob, 7 + s, shade(coat, 1.3))
        return outlined(image)

    for x, lift in ((12, step > 0), (18, step < 0)):
        box(draw, x + 1, bottom, 1, 4 - lift * 2, LEGS)
        box(draw, x, FEET - lift * 2, 3, 1, LEGS)
    if facing == "S":
        draw.polygon(((13, 14), (12, 6 + s), (16, 4 + s), (20, 6 + s), (19, 14)), fill=tail)
        ball(draw, 7 + s, 12 + s, 24 - s, bottom + 1, coat)
        for x0, x1 in ((6 + s, 10 + s), (21 - s, 25 - s)):
            ball(draw, x0, 15 + s, x1, bottom - 1, wing)
        top = 13 if low else 5 + s
        ball(draw, 12, top, 19, top + 9, coat)
        box(draw, 14, top - 3, 4, 4, COMB)
        put(image, 13, top + 3, EYE)
        put(image, 18, top + 3, EYE)
        box(draw, 15, top + 4 + low * 2, 2, 3, BEAK)
        box(draw, 15, top + 7 + low * 2, 2, 2, COMB)
    else:
        top = 11 if low else 5 + s
        if not low:
            ball(draw, 12, top, 19, top + 9, coat)
            box(draw, 14, top - 3, 4, 4, COMB)
        ball(draw, 7 + s, 12 + s, 24 - s, bottom + 1, coat)
        for x0, x1 in ((6 + s, 11 + s), (20 - s, 25 - s)):
            ball(draw, x0, 14 + s, x1, bottom - 1, wing)
        lift = 3 if low else 0
        draw.polygon(((12, 21), (10, 11 + s - lift), (15, 9 + s - lift), (21, 11 + s - lift), (19, 21)), fill=tail)
        draw.line((15, 10 + s - lift, 15, 20), fill=shade(tail, 1.3))
    return outlined(image)


def bunny(facing, pose, fur, ear, patch=None):
    image, draw = canvas(CELL, CELL)
    low = pose == "eat"
    stretch, tuck = pose == "a", pose == "b"
    if pose == "sleep":
        ball(draw, 5, 17, 23, FEET, fur)
        ball(draw, 16, 17, 27, 27, fur)
        draw.ellipse((15, 20, 20, 29), fill=ear)
        ball(draw, 2, 22, 7, 27, WHITE)
        draw.line((22, 22, 24, 22), fill=EYE)
        put(image, 27, 24, PINK)
        return outlined(image)

    if facing == "E":
        if stretch:
            ball(draw, 3, 15, 21, 24, fur)
            draw.line((5, 23, 1, 27), fill=shade(fur, 0.8), width=3)
            draw.line((20, 23, 25, 26), fill=shade(fur, 0.92), width=2)
            hx, hy = 18, 10
        elif tuck:
            ball(draw, 5, 14, 21, 26, fur)
            draw.ellipse((6, 21, 14, 28), fill=shade(fur, 0.88))
            box(draw, 18, 25, 4, 3, shade(fur, 0.95))
            hx, hy = 17, 9
        else:
            ball(draw, 5, 15, 21, FEET - 1, fur)
            draw.ellipse((6, 20, 15, FEET), fill=shade(fur, 0.9))
            box(draw, 7, FEET - 1, 9, 2, shade(fur, 1.08))
            box(draw, 18, FEET - 3, 4, 4, shade(fur, 1.02))
            hx, hy = (18, 17) if low else (16, 9)
        if patch:
            draw.ellipse((9, 16, 16, 21), fill=patch)
        ball(draw, 2, 19 - stretch * 2, 7, 24 - stretch * 2, WHITE)
        ball(draw, hx, hy, hx + 11, hy + 9, fur)
        draw.ellipse((hx + 7, hy + 5, hx + 11, hy + 9), fill=shade(fur, 1.15))
        # A lop's ear hangs from the top of its head to below its chin.
        draw.ellipse((hx + 1, hy, hx + 5, hy + 12 - low * 2 - stretch * 2), fill=ear)
        box(draw, hx + 3, hy + 3, 1, 6 - low, PINK)
        box(draw, hx + 7, hy + 3, 2, 2, EYE)
        put(image, hx + 7, hy + 3, WHITE)
        put(image, hx + 11, hy + 5, PINK)
        return outlined(image)

    hop = 2 if stretch else 0
    ball(draw, 8 + (stretch or tuck), 14 - hop, 23 - (stretch or tuck), FEET - 1 - hop - tuck, fur)
    if facing == "S":
        for x in (8, 18):
            box(draw, x, FEET - 2 - hop, 6, 3, shade(fur, 1.06))
        hx, hy = 10, 14 if low else 7 - hop
        ball(draw, hx, hy, hx + 11, hy + 10, fur)
        if patch:
            draw.ellipse((hx + 6, hy + 1, hx + 10, hy + 6), fill=patch)
        draw.ellipse((hx + 3, hy + 6, hx + 8, hy + 10), fill=shade(fur, 1.15))
        for x in (hx - 3, hx + 10):
            draw.ellipse((x, hy, x + 4, hy + 12 - low * 2), fill=ear)
            box(draw, x + 2, hy + 4, 1, 5, PINK)
        for x in (hx + 2, hx + 8):
            box(draw, x, hy + 4, 2, 2, EYE)
            put(image, x, hy + 4, WHITE)
        box(draw, hx + 5, hy + 7, 2, 1, PINK)
    else:
        hx, hy = 10, 11 if low else 6 - hop
        ball(draw, hx, hy, hx + 11, hy + 10, fur)
        for x in (hx - 3, hx + 10):
            draw.ellipse((x, hy, x + 4, hy + 12 - low * 2), fill=ear)
        ball(draw, 8 + (stretch or tuck), 15 - hop, 23 - (stretch or tuck), FEET - 1 - hop - tuck, fur)
        if patch:
            draw.ellipse((11, 17 - hop, 17, 22 - hop), fill=patch)
        for x in (8, 18):
            box(draw, x, FEET - 1 - hop, 6, 2, shade(fur, 0.95))
        ball(draw, 12, 20 - hop, 19, 26 - hop, WHITE)
    return outlined(image)


ROSTER = (
    lambda f, p: hen(f, p, (240, 226, 200, 255), (218, 194, 158, 255), (206, 176, 138, 255)),
    lambda f, p: hen(f, p, (190, 112, 60, 255), (156, 84, 44, 255), (74, 58, 62, 255)),
    lambda f, p: bunny(f, p, (176, 170, 178, 255), (138, 130, 142, 255), (214, 208, 214, 255)),
    lambda f, p: bunny(f, p, (246, 236, 220, 255), (214, 190, 160, 255)),
    lambda f, p: hen(f, p, (104, 98, 112, 255), (78, 72, 88, 255), (52, 48, 62, 255), small=2),
    lambda f, p: bunny(f, p, (206, 154, 104, 255), (164, 112, 70, 255), (246, 232, 208, 255)),
)

if __name__ == "__main__":
    sheet = Image.new("RGBA", (CELL * 13, CELL * len(ROSTER)), (0, 0, 0, 0))
    for row, paint in enumerate(ROSTER):
        poses = [(f, p) for f in "ESN" for p in ("stand", "a", "b", "eat")] + [("E", "sleep")]
        for column, (facing, pose) in enumerate(poses):
            sheet.paste(paint(facing, pose), (column * CELL, row * CELL))
    sheet.save(CONTENT / "act1-animals.png", optimize=True)
