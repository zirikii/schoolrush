#!/usr/bin/env python3
"""Draws act1-garden.png: everything that stands in the School Garden.

    python3 tools/build_garden_art.py

The table it prints is repeated in PropCatalog.Garden.cs.
"""

import random

from cozy_art import *

FLOWERS = ((248, 232, 214, 255), (238, 142, 128, 255), (250, 206, 96, 255))
SOIL, SOIL_LIGHT, SOIL_DARK = (98, 60, 38, 255), (128, 82, 52, 255), (68, 40, 28, 255)
BARN = (150, 88, 48, 255)


def post(draw, x, top, bottom, w, seed=1):
    plank(draw, x, top + 2, w, bottom - top - 2, WOOD_LIGHT, seed, upright=True)
    box(draw, x, top, w, 4, WOOD_PALE, INK)


def lantern(draw, x, y):
    box(draw, x + 3, y - 4, 1, 4, INK)
    box(draw, x, y, 7, 9, IRON, INK)
    box(draw, x + 2, y + 2, 3, 5, (255, 224, 138, 255))
    box(draw, x + 3, y + 3, 1, 3, (255, 250, 220, 255))


def gate_s():
    """The gate from the front: two posts and a rose arch."""
    image, draw = canvas(68, 88)
    post(draw, 2, 14, 88, 8, 1)
    post(draw, 58, 14, 88, 8, 2)
    for i, lift in enumerate((8, 4, 2, 4, 8)):
        plank(draw, i * 13 + 1 if i else 0, lift, 15, 7, WOOD_LIGHT, i)
    leaves(image, [(6, 15, 5, 46), (18, 9, 5, 34), (34, 6, 5, 34), (50, 9, 5, 34), (62, 15, 5, 46), (6, 32, 4, 16), (62, 30, 4, 14)], 3, flowers=FLOWERS)
    lantern(draw, 31, 14)
    return outlined(image)


def gate_far_e():
    """The far post, with the gate swung right back on it along the edge of the path."""
    image, draw = canvas(31, 76)
    for i in range(4):
        plank(draw, 9 + i * 5, 45 - (i == 1 or i == 2) * 2, 5, 29 + (i == 1 or i == 2) * 2, WOOD_PALE, i + 40, upright=True)
    for y in (50, 65):
        plank(draw, 8, y, 22, 4, WOOD_LIGHT, y)
        box(draw, 7, y + 1, 5, 2, IRON_LIGHT)
    post(draw, 1, 2, 76, 8, 3)
    leaves(image, [(5, 10, 4, 24), (5, 26, 3, 9)], 4, flowers=FLOWERS)
    return outlined(image)


def gate_near_e():
    """The near post, and the top of the arch running back to the far one."""
    image, draw = canvas(18, 130)
    post(draw, 5, 58, 130, 8, 4)
    plank(draw, 4, 2, 10, 60, WOOD_LIGHT, 5, upright=True)
    leaves(image, [(9, 7, 6, 44), (9, 20, 6, 34), (9, 34, 6, 34), (9, 48, 6, 40), (9, 62, 6, 44), (9, 80, 4, 14)], 6, flowers=FLOWERS)
    lantern(draw, 6, 36)
    return outlined(image)


FENCE_TOP = 28


def fence_s():
    """One tile of post and rail. Each end is half a post, so lengths join into whole ones."""
    image, draw = canvas(32, FENCE_TOP)
    for y, seed in ((6, 1), (15, 2)):
        box(draw, 0, y, 32, 6, WOOD, INK)
        plank(draw, 0, y + 1, 32, 4, WOOD_LIGHT, seed, ink=False)
    for x in (0, 28):
        box(draw, x, 0, 4, FENCE_TOP, WOOD_LIGHT)
        box(draw, x, 0, 4, 1, INK)
        box(draw, x, 1, 4, 3, WOOD_PALE)
        box(draw, x, FENCE_TOP - 1, 4, 1, INK)
    box(draw, 3, 0, 1, FENCE_TOP, INK)
    box(draw, 28, 0, 1, FENCE_TOP, INK)
    box(draw, 0, 4, 1, FENCE_TOP - 5, shade(WOOD_LIGHT, 1.12))
    box(draw, 31, 4, 1, FENCE_TOP - 5, shade(WOOD_LIGHT, 0.8))
    return image


def fence_e():
    """The same fence running away from us: we see along the tops of its rails to the post before."""
    drop = 6
    image, draw = canvas(8, FENCE_TOP + T - drop)
    box(draw, 1, 9, 6, T, WOOD, INK)
    box(draw, 1, 0, 6, T, WOOD_LIGHT, INK)
    plank(draw, 2, 0, 4, T, WOOD_LIGHT, 3, upright=True, ink=False)
    post(draw, 0, T - drop, T - drop + FENCE_TOP, 8, 5)
    return image


def fence_corner():
    image, draw = canvas(20, FENCE_TOP)
    for y, seed in ((6, 1), (15, 2)):
        box(draw, 4, y, 16, 6, WOOD, INK)
        plank(draw, 4, y + 1, 16, 4, WOOD_LIGHT, seed, ink=False)
    box(draw, 16, 0, 4, FENCE_TOP, WOOD_LIGHT)
    box(draw, 16, 0, 4, 1, INK)
    box(draw, 16, 1, 4, 3, WOOD_PALE)
    box(draw, 16, FENCE_TOP - 1, 4, 1, INK)
    box(draw, 16, 0, 1, FENCE_TOP, INK)
    post(draw, 0, 0, FENCE_TOP, 8, 6)
    return image


def pen_gate():
    """Two posts with their leaves swung all the way back, flat against the fence on either side."""
    image, draw = canvas(116, 34)
    for x in (1, 90):
        for i in range(4):
            plank(draw, x + 1 + i * 6, 9, 5, 21, WOOD_PALE, i + x, upright=True)
        plank(draw, x, 12, 25, 4, WOOD_LIGHT, x)
        plank(draw, x, 23, 25, 4, WOOD_LIGHT, x + 1)
    for x in (26, 84):
        post(draw, x, 0, 34, 6, x)
    for x in (24, 88):
        for y in (13, 24):
            box(draw, x, y, 4, 2, IRON_LIGHT)
    return image


def bed():
    """A raised bed: boards round six squares of raked soil."""
    image, draw = canvas(94, 67)
    rng = random.Random(8)
    plank(draw, 0, 0, 94, 54, WOOD_LIGHT, 1)
    box(draw, 5, 5, 84, 45, SOIL, INK)
    box(draw, 6, 6, 82, 3, SOIL_DARK)
    for y in range(9, 48, 4):
        for x in range(7, 87):
            if rng.random() < 0.72:
                put(image, x, y + (x // 9) % 2, SOIL_LIGHT)
            if rng.random() < 0.72:
                put(image, x, y + 2 + (x // 9) % 2, SOIL_DARK)
    for x in (33, 60):
        box(draw, x, 7, 1, 41, SOIL_DARK)
    box(draw, 7, 28, 80, 1, SOIL_DARK)
    for i in range(16):
        put(image, rng.randrange(8, 86), rng.randrange(9, 47), rng.choice(((196, 164, 126, 255), STRAW)))
    plank(draw, 0, 53, 94, 14, WOOD, 2)
    box(draw, 1, 59, 92, 1, INK)
    for x in (0, 87):
        plank(draw, x, 50, 7, 17, WOOD_LIGHT, x, upright=True)
    for x in (3, 90):
        put(image, x, 56, IRON)
        put(image, x, 62, IRON)
    return image


def staked_ground():
    """A bed somebody has measured out and not dug yet."""
    image, draw = canvas(94, 62)
    rng = random.Random(12)
    for y in range(6, 60):
        for x in range(5, 90):
            edge = min(x - 5, 89 - x, y - 6, 59 - y)
            if rng.random() < min(1.0, 0.18 + edge * 0.05) * 0.62:
                put(image, x, y, rng.choice((SOIL_LIGHT, (150, 104, 66, 255), (112, 116, 62, 255))))
    for x0, y0, x1, y1 in ((3, 7, 90, 7), (3, 57, 90, 57), (3, 7, 3, 57), (90, 7, 90, 57)):
        draw.line((x0, y0, x1, y1), fill=(240, 226, 188, 255))
    for x in (1, 88):
        for y in (0, 50):
            plank(draw, x, y, 5, 12, WOOD_PALE, x + y, upright=True)
    return image


def seed_crate():
    """A market stand no bigger than a desk, with seed packets pinned along the back."""
    image, draw = canvas(58, 56)
    rng = random.Random(3)
    for x in (2, 50):
        plank(draw, x, 6, 6, 50, WOOD, x, upright=True)
    plank(draw, 0, 0, 58, 17, WOOD_LIGHT, 4)
    for i, color in enumerate(((206, 72, 78, 255), (240, 176, 62, 255), (246, 238, 214, 255), (232, 138, 46, 255), (104, 156, 96, 255), (140, 112, 184, 255))):
        x = 4 + i * 9
        box(draw, x, 3, 6, 10, PAPER, INK)
        box(draw, x + 2, 6, 2, 4, color)
    box(draw, 2, 18, 54, 20, SOIL_DARK, INK)
    for left, fruit, leaf in ((4, (206, 58, 72, 255), LEAF_LIGHT), (22, (238, 170, 58, 255), LEAF), (40, (232, 224, 188, 255), LEAF_LIGHT)):
        for row in range(3):
            for i in range(3):
                x, y = left + i * 5 + row % 2 * 2, 20 + row * 5
                box(draw, x, y, 4, 4, shade(fruit, 0.94 + rng.random() * 0.14))
                put(image, x, y, shade(fruit, 1.3))
                put(image, x + 3, y + 3, shade(fruit, 0.66))
                put(image, x + 1 + i % 2, y - 1, leaf)
    for x in (20, 38):
        plank(draw, x, 17, 3, 21, WOOD, x, upright=True)
    plank(draw, 0, 36, 58, 8, WOOD_LIGHT, 5)
    plank(draw, 1, 43, 56, 10, WOOD, 6)
    box(draw, 20, 40, 18, 9, (44, 66, 52, 255), INK)
    box(draw, 23, 43, 12, 1, (230, 234, 216, 255))
    box(draw, 25, 45, 8, 1, (230, 234, 216, 255))
    return image


def water_barrel():
    image, draw = canvas(28, 44)
    for x in range(1, 27):
        across = (x - 1) / 25
        light = 0.62 + 0.6 * (1 - abs(across - 0.36) * 1.5)
        bulge = round(2 * (1 - (2 * across - 1) ** 2))
        draw.line((x, 7, x, 40 + bulge), fill=shade(WOOD_LIGHT, light * (0.78 if (x - 1) % 5 == 0 else 1)))
        for hoop in (14, 32):
            draw.line((x, hoop + bulge, x, hoop + 2 + bulge), fill=shade(IRON_LIGHT, light))
        put(image, x, 41 + bulge, INK)
    draw.line((0, 8, 0, 40), fill=INK)
    draw.line((27, 8, 27, 40), fill=INK)
    draw.ellipse((0, 0, 27, 13), fill=WOOD, outline=INK)
    draw.ellipse((3, 2, 24, 11), fill=(56, 104, 138, 255), outline=INK)
    box(draw, 7, 5, 8, 1, (162, 212, 228, 255))
    box(draw, 13, 8, 6, 1, (108, 164, 192, 255))
    box(draw, 11, 26, 6, 4, BRASS, INK)
    box(draw, 13, 29, 3, 4, BRASS_DARK, INK)
    put(image, 12, 27, BRASS_LIGHT)
    return image


def tool_rack():
    """Everything back on its own hook, which is Ms. Mercer's doing."""
    image, draw = canvas(58, 50)
    plank(draw, 0, 5, 58, 7, WOOD_LIGHT, 1)
    for x in (6, 19, 31, 43):
        box(draw, x, 9, 2, 3, IRON)
    for x, head in ((6, "spade"), (19, "rake"), (31, "hoe")):
        plank(draw, x - 1, 0, 4, 38, WOOD_PALE, x, upright=True)
        if head == "spade":
            draw.polygon(((x - 4, 34), (x + 5, 34), (x + 5, 43), (x + 1, 48), (x, 48), (x - 4, 43)), fill=IRON_LIGHT, outline=INK)
            box(draw, x - 2, 36, 1, 7, (190, 188, 198, 255))
        elif head == "rake":
            box(draw, x - 5, 36, 12, 4, IRON_LIGHT, INK)
            for t in range(x - 5, x + 7, 3):
                box(draw, t, 39, 2, 6, IRON)
        else:
            box(draw, x - 1, 36, 9, 5, IRON_LIGHT, INK)
    draw.ellipse((40, 12, 56, 28), fill=STRAW, outline=INK)
    draw.ellipse((44, 16, 52, 24), fill=STRAW_LIGHT, outline=(188, 70, 58, 255))
    return image


def shingles(image, left, right, top, bottom, spread, color, seed):
    """A roof that widens by <spread> on each side on its way down."""
    rng = random.Random(seed)
    for y in range(top, bottom):
        grow = round(spread * (y - top) / max(1, bottom - 1 - top))
        x0, x1 = left - grow, right + grow
        row = (y - top) // 6
        for x in range(x0, x1 + 1):
            tone = 1.08 - 0.1 * ((x // 8 + row * 3) % 3) + (0.12 if (y - top) % 6 == 0 else 0)
            if (y - top) % 6 == 5 or (x + row * 4) % 9 == 0:
                tone = 0.62
            put(image, x, y, INK if x in (x0, x1) or y in (top, bottom - 1) else shade(color, tone + rng.random() * 0.06))


def hen_coop():
    """A little house on legs with a ramp up to its door."""
    image, draw = canvas(94, 96)
    for x in (4, 82):
        plank(draw, x, 80, 8, 16, WOOD_DARK, x, upright=True)
    box(draw, 6, 82, 82, 12, (46, 28, 20, 255))
    for i in range(14):
        plank(draw, 4 + i * 6, 46, 8 if i == 13 else 7, 40, BARN, i, upright=True)
    plank(draw, 3, 82, 88, 6, WOOD_LIGHT, 3)
    # The door, and the ramp down from it with a slat to grip at every step.
    box(draw, 14, 56, 20, 27, INK)
    box(draw, 16, 58, 16, 25, (58, 34, 24, 255))
    box(draw, 17, 74, 14, 9, STRAW_DARK)
    for i in range(9):
        put(image, 17 + i * 3 % 14, 75 + i % 5, STRAW_LIGHT)
    draw.polygon(((15, 82), (33, 82), (36, 95), (12, 95)), fill=WOOD_PALE, outline=INK)
    for y in (85, 89, 92):
        draw.line((14, y, 34, y), fill=WOOD)
    # A window with chicken wire and something round and asleep behind it.
    box(draw, 46, 55, 34, 20, WOOD_LIGHT, INK)
    box(draw, 48, 57, 30, 16, (62, 40, 30, 255), INK)
    draw.ellipse((52, 63, 63, 74), fill=(238, 224, 196, 255))
    draw.ellipse((63, 64, 74, 75), fill=(186, 110, 58, 255))
    box(draw, 56, 62, 2, 2, (204, 62, 52, 255))
    box(draw, 68, 63, 2, 2, (204, 62, 52, 255))
    box(draw, 49, 71, 28, 2, STRAW)
    for y in range(58, 72):
        for x in range(49, 77):
            if (x + y) % 6 == 0 or (x - y) % 6 == 0:
                put(image, x, y, (150, 138, 122, 255))
    plank(draw, 51, 76, 24, 6, PAPER, 9)
    for x in (54, 58, 61, 65, 69):
        box(draw, x, 78, 2, 2, WOOD)
    shingles(image, 8, 85, 4, 50, 7, (168, 74, 52, 255), 5)
    plank(draw, 6, 0, 82, 7, WOOD_LIGHT, 6)
    return image


def rabbit_hutch():
    image, draw = canvas(60, 58)
    for x in (2, 53):
        plank(draw, x, 16, 5, 42, WOOD, x, upright=True)
    box(draw, 7, 48, 46, 8, (40, 26, 20, 255))
    plank(draw, 1, 14, 58, 36, BARN, 2)
    for x in (5, 32):
        box(draw, x, 19, 23, 26, WOOD_LIGHT, INK)
        box(draw, x + 2, 21, 19, 22, (66, 42, 30, 255), INK)
        box(draw, x + 3, 37, 17, 5, STRAW)
        for i in range(8):
            put(image, x + 3 + i * 5 % 17, 38 + i % 3, STRAW_LIGHT if i % 2 else STRAW_DARK)
    for x, fur in ((9, (240, 232, 220, 255)), (37, (188, 142, 104, 255))):
        draw.ellipse((x, 30, x + 12, 40), fill=fur)
        box(draw, x + 1, 28, 3, 8, shade(fur, 0.86))
        put(image, x + 4, 34, INK)
    for left in (8, 35):
        for x in range(left, left + 17, 4):
            box(draw, x, 22, 1, 20, (150, 138, 122, 255))
        for y in range(24, 42, 5):
            box(draw, left, y, 17, 1, (150, 138, 122, 255))
    box(draw, 29, 30, 2, 5, BRASS)
    plank(draw, 1, 46, 58, 5, WOOD_LIGHT, 3)
    shingles(image, 2, 57, 1, 17, 2, (168, 74, 52, 255), 7)
    return image


def hay_trough():
    image, draw = canvas(60, 32)
    rng = random.Random(6)
    for x in (4, 50):
        plank(draw, x, 14, 6, 18, WOOD_DARK, x, upright=True)
    box(draw, 2, 6, 56, 10, STRAW_DARK, INK)
    for _ in range(120):
        x, y = rng.randrange(4, 52), rng.randrange(2, 14)
        draw.line((x, y, x + rng.randrange(2, 6), y + rng.randrange(-2, 3)), fill=rng.choice((STRAW, STRAW_LIGHT, STRAW_DARK)))
    plank(draw, 0, 12, 60, 13, WOOD_LIGHT, 4)
    box(draw, 1, 18, 58, 1, INK)
    return outlined(image)


def straw():
    image, draw = canvas(94, 28)
    rng = random.Random(16)
    for _ in range(170):
        x = min(88, max(1, round(rng.gauss(44, 22))))
        y = min(25, max(1, round(rng.gauss(12, 6))))
        draw.line((x, y, x + rng.randrange(2, 6), y + rng.randrange(-2, 3)), fill=rng.choice((STRAW, STRAW, STRAW_LIGHT, STRAW_DARK)))
    return image


def scarecrow():
    """He wears somebody's old trench coat, and a hat nobody in the drama club will admit to."""
    image, draw = canvas(46, 68)
    coat, coat_light, coat_dark = (186, 146, 92, 255), (216, 180, 124, 255), (138, 102, 62, 255)
    plank(draw, 20, 40, 6, 28, WOOD, 1, upright=True)
    plank(draw, 1, 25, 44, 4, WOOD, 2)
    for x in (0, 41):
        for i in range(5):
            draw.line((x + i, 24, x + (i * 3 % 5), 33), fill=STRAW if i % 2 else STRAW_LIGHT)
    draw.polygon(((6, 22), (39, 22), (39, 31), (32, 31), (34, 51), (11, 51), (13, 31), (6, 31)), fill=coat, outline=INK)
    box(draw, 7, 23, 32, 1, coat_light)
    draw.line((23, 24, 23, 50), fill=coat_dark)
    draw.polygon(((17, 22), (28, 22), (23, 30)), fill=PAPER, outline=coat_dark)
    box(draw, 22, 24, 2, 6, (176, 58, 50, 255))
    box(draw, 13, 38, 20, 3, coat_dark)
    box(draw, 21, 37, 5, 5, BRASS, INK)
    for y in (33, 45):
        put(image, 19, y, WOOD_DARK)
        put(image, 27, y, WOOD_DARK)
    draw.ellipse((15, 8, 30, 23), fill=(222, 186, 128, 255), outline=INK)
    box(draw, 18, 14, 3, 3, INK)
    box(draw, 25, 14, 3, 3, INK)
    draw.line((19, 19, 26, 19), fill=INK)
    for x in (18, 21, 24, 27):
        put(image, x, 20, INK)
    draw.ellipse((9, 8, 36, 14), fill=(96, 66, 48, 255), outline=INK)
    box(draw, 15, 1, 16, 10, (118, 82, 58, 255), INK)
    box(draw, 16, 7, 14, 3, (72, 46, 36, 255))
    return image


if __name__ == "__main__":
    save_sheet("act1-garden.png", (512, 256), {
        "gate_s": gate_s(), "gate_far_e": gate_far_e(), "gate_near_e": gate_near_e(),
        "fence_s": fence_s(), "fence_e": fence_e(), "fence_corner": fence_corner(), "pen_gate": pen_gate(),
        "bed": bed(), "staked_ground": staked_ground(), "seed_crate": seed_crate(), "water_barrel": water_barrel(), "tool_rack": tool_rack(),
        "hen_coop": hen_coop(), "rabbit_hutch": rabbit_hutch(), "hay_trough": hay_trough(), "straw": straw(), "scarecrow": scarecrow(),
    })
