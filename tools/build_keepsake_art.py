#!/usr/bin/env python3
"""Draws act1-keepsakes.png: the four keepsakes for Dorm 204, and what people bring along on a Campus Date.

    python3 tools/build_keepsake_art.py

The table it prints is repeated in PropCatalog.Keepsakes.cs.
"""

import random

from cozy_art import *

ROSE, ROSE_LIGHT, ROSE_DARK = (196, 74, 74, 255), (232, 128, 118, 255), (142, 44, 50, 255)
CREAM, CREAM_DARK = (250, 238, 212, 255), (222, 200, 164, 255)
CHINA, CHINA_SHADE, CHINA_BLUE = (244, 240, 232, 255), (204, 200, 206, 255), (92, 124, 168, 255)
TEA = (190, 120, 48, 255)
TERRACOTTA = (190, 98, 60, 255)
WRITING = (112, 88, 70, 255)
DAISY, DAISY_EYE = (252, 250, 240, 255), (240, 190, 66, 255)
SAGE_CLOTH = (128, 154, 112, 255)


def side_table(w, h, top, color=WOOD):
    """A little table with room on it. The top is `top` px down, and it is seen a little from above."""
    image, draw = canvas(w, h)
    for x in (2, w - 6):
        plank(draw, x, top + 8, 4, h - top - 8, color, x, upright=True)
    box(draw, 6, h - 7, w - 12, 3, WOOD_DARK, INK)
    plank(draw, 1, top + 7, w - 2, 7, WOOD_DARK, 3)
    plank(draw, 0, top, w, 9, WOOD_LIGHT, 5)
    return image, draw


def cup(draw, x, y):
    box(draw, x, y + 5, 9, 2, CHINA_SHADE, None)
    box(draw, x + 1, y, 6, 5, CHINA, INK)
    box(draw, x + 2, y + 1, 4, 1, TEA)
    box(draw, x + 7, y + 1, 2, 3, INK)
    box(draw, x + 7, y + 2, 1, 1, CHINA)


def teapot(draw, x, y, color, light, dark):
    """About 19 px wide and 15 tall, with its spout to the left."""
    draw.line((x + 1, y + 5, x + 5, y + 10), fill=INK, width=3)
    draw.line((x + 1, y + 5, x + 5, y + 10), fill=color)
    draw.arc((x + 13, y + 4, x + 19, y + 12), 250, 110, fill=INK, width=2)
    draw.ellipse((x + 4, y + 3, x + 15, y + 14), fill=color, outline=INK)
    draw.arc((x + 5, y + 4, x + 14, y + 13), 150, 260, fill=light)
    draw.arc((x + 6, y + 5, x + 14, y + 13), 10, 80, fill=dark)
    box(draw, x + 7, y + 2, 6, 2, light, None)
    box(draw, x + 8, y, 3, 3, dark, INK)


def inkwell_table():
    image, draw = side_table(30, 46, 16)
    # A week of essays, with her red pen across the top one
    for i, tone in enumerate((0.86, 0.94, 1.0)):
        box(draw, 13 - i, 17 - i * 2, 15, 6, shade(PAPER, tone), INK)
    for y in (14, 16):
        box(draw, 14, y, 8, 1, WRITING)
    box(draw, 22, 14, 3, 1, ROSE)
    draw.line((15, 17, 25, 11), fill=INK, width=3)
    draw.line((15, 17, 25, 11), fill=ROSE)
    # The inkwell, polished, and a quill standing in it
    draw.line((7, 13, 11, 1), fill=INK, width=4)
    draw.line((7, 13, 11, 1), fill=CREAM, width=2)
    draw.line((8, 12, 10, 4), fill=CREAM_DARK)
    draw.ellipse((2, 12, 12, 22), fill=BRASS, outline=INK)
    draw.arc((3, 13, 11, 21), 150, 260, fill=BRASS_LIGHT)
    box(draw, 5, 10, 5, 4, BRASS_DARK, INK)
    return image


def teaset_table():
    image, draw = side_table(30, 42, 13)
    # A cloth with one corner hanging over the edge
    draw.polygon((5, 14, 24, 14, 24, 20, 15, 28, 5, 20), fill=CREAM, outline=INK)
    draw.line((7, 20, 15, 26), fill=ROSE_LIGHT)
    draw.line((15, 26, 22, 20), fill=ROSE_LIGHT)
    teapot(draw, 5, 1, BRASS, BRASS_LIGHT, BRASS_DARK)
    cup(draw, 1, 12)
    cup(draw, 20, 12)
    for x, y in ((14, 17), (17, 18)):
        box(draw, x, y, 2, 2, DAISY)
        box(draw, x, y, 1, 1, DAISY_EYE)
    return image


def herbarium_easel():
    image, draw = canvas(30, 58)
    draw.line((15, 2, 15, 50), fill=INK, width=4)
    for x0, x1 in ((12, 4), (17, 25)):
        draw.line((x0, 4, x1, 56), fill=INK, width=5)
        draw.line((x0, 4, x1, 56), fill=WOOD, width=3)
        draw.line((x0 - 1, 4, x1 - 1, 56), fill=WOOD_LIGHT)
    plank(draw, 2, 41, 26, 5, WOOD_LIGHT, 2)
    # The frame, with a willow sprig and three blossoms pressed under the glass
    plank(draw, 1, 7, 28, 35, WOOD_LIGHT, 8)
    box(draw, 4, 10, 22, 29, CREAM, INK)
    draw.line((15, 13, 13, 33), fill=LEAF_DARK)
    rng = random.Random(4)
    for i in range(7):
        y = 14 + i * 2
        side = 1 if i % 2 else -1
        draw.line((15 - i // 4, y, 15 + side * (4 + rng.randrange(3)), y + 4), fill=(LEAF, LEAF_LIGHT, STRAW_DARK)[i % 3], width=2)
    for x, y, petal in ((8, 28, (150, 124, 186, 255)), (19, 29, DAISY_EYE), (13, 31, ROSE_LIGHT)):
        box(draw, x, y - 1, 3, 5, petal)
        box(draw, x - 1, y, 5, 3, petal)
        box(draw, x + 1, y + 1, 1, 1, CREAM)
    box(draw, 9, 36, 12, 1, WRITING)
    draw.line((6, 18, 10, 12), fill=(255, 255, 255, 255))
    return image


def song_stand():
    image, draw = canvas(30, 56)
    for x in (4, 25):
        draw.line((15, 45, x, 54), fill=INK, width=4)
        draw.line((15, 45, x, 54), fill=WOOD, width=2)
    box(draw, 13, 26, 5, 28, WOOD, INK)
    box(draw, 14, 27, 1, 26, WOOD_PALE)
    box(draw, 12, 37, 7, 3, BRASS, INK)
    # The desk of the stand and the song on it, signed in red
    plank(draw, 0, 4, 30, 24, WOOD_DARK, 6)
    for x in (2, 15):
        box(draw, x, 2, 13, 22, CREAM, INK)
        for y in (6, 11, 16):
            for line in (0, 2):
                box(draw, x + 2, y + line, 9, 1, CREAM_DARK)
    for x, y in ((4, 6), (7, 8), (10, 5), (5, 12), (9, 11), (18, 7), (22, 5), (24, 12), (19, 11)):
        box(draw, x, y, 2, 2, INK)
        box(draw, x + 1, y - 2, 1, 3, INK)
    draw.line((17, 19, 20, 17), fill=ROSE)
    draw.line((20, 17, 22, 20), fill=ROSE)
    draw.line((22, 20, 25, 17), fill=ROSE)
    for x, y in ((4, 18), (6, 18), (4, 19), (5, 19), (6, 19), (5, 20)):
        box(draw, x, y, 1, 1, ROSE)
    plank(draw, 0, 25, 30, 5, WOOD_LIGHT, 7)
    # His tuning fork hangs from the ledge
    for x in (24, 27):
        box(draw, x, 29, 1, 6, BRASS)
    box(draw, 24, 34, 4, 1, BRASS)
    box(draw, 25, 35, 2, 6, BRASS_DARK)
    return image


def tea_crate():
    """An upturned crate from the roof store with a cloth over it: teapot, two cups and a plate of biscuits."""
    image, draw = canvas(32, 40)
    for y in (22, 29):
        plank(draw, 1, y, 30, 8, WOOD, y)
    for x in (1, 27):
        plank(draw, x, 22, 4, 17, WOOD_LIGHT, x, upright=True)
    draw.polygon((0, 14, 31, 14, 31, 25, 24, 30, 16, 25, 8, 30, 0, 25), fill=SAGE_CLOTH, outline=INK)
    box(draw, 1, 15, 30, 1, shade(SAGE_CLOTH, 1.2))
    for x in range(3, 30, 5):
        box(draw, x, 19 + x % 3, 2, 2, CREAM)
    teapot(draw, 7, 2, CHINA, (255, 255, 255, 255), CHINA_SHADE)
    box(draw, 14, 9, 3, 2, CHINA_BLUE)
    cup(draw, 0, 11)
    cup(draw, 22, 11)
    return image


def camp_stool():
    image, draw = canvas(24, 20)
    for a, b in ((3, 20), (20, 3)):
        draw.line((a, 6, b, 18), fill=INK, width=4)
        draw.line((a, 6, b, 18), fill=WOOD_LIGHT, width=2)
    plank(draw, 0, 2, 24, 6, ROSE, 3)
    for x in (5, 11, 17):
        box(draw, x, 3, 2, 4, CREAM)
    return image


def picnic_blanket():
    w, h = 126, 60
    image, draw = canvas(w, h)
    for y in range(2, h - 2):
        for x in range(2, w - 2):
            a, b = (x - 2) // 8 % 2, (y - 2) // 7 % 2
            tone = (CREAM, ROSE_LIGHT, ROSE)[a + b]
            image.putpixel((x, y), shade(tone, 0.95) if (x + y) % 5 == 0 else tone)
    draw.rectangle((1, 1, w - 2, h - 2), outline=ROSE_DARK)
    for x in range(2, w - 2, 3):
        for y in (0, h - 1):
            box(draw, x, y, 2, 1, CREAM)
    # One corner has blown over
    draw.polygon((w - 14, h - 1, w - 1, h - 13, w - 13, h - 12), fill=CREAM_DARK, outline=ROSE_DARK)
    draw.polygon((w - 12, h - 1, w, h - 11, w, h), fill=(0, 0, 0, 0))
    # A plate each, and two sandwiches
    for x in (20, 88):
        draw.ellipse((x, 42, x + 17, 53), fill=CHINA, outline=INK)
        draw.ellipse((x + 3, 44, x + 14, 51), fill=CHINA_SHADE)
        draw.polygon((x + 4, 49, x + 9, 43, x + 13, 49), fill=STRAW_LIGHT, outline=INK)
        box(draw, x + 6, 48, 6, 1, LEAF_LIGHT)
    return image


def cushion(color):
    image, draw = canvas(28, 14)
    draw.rounded_rectangle((0, 2, 27, 13), 5, fill=color, outline=INK)
    draw.arc((2, 3, 25, 12), 190, 300, fill=shade(color, 1.25))
    box(draw, 4, 11, 20, 1, shade(color, 0.76))
    return image


def picnic_basket():
    image, draw = canvas(28, 28)
    draw.arc((4, 0, 23, 24), 180, 360, fill=INK, width=4)
    draw.arc((5, 1, 22, 23), 180, 360, fill=STRAW_DARK, width=2)
    box(draw, 1, 11, 26, 16, STRAW_DARK, INK)
    for y in range(12, 26, 3):
        for x in range(2, 26, 4):
            box(draw, x + (y // 3 % 2) * 2, y, 2, 2, STRAW if x < 23 else STRAW_DARK)
    draw.polygon((8, 9, 21, 9, 24, 15, 14, 19, 5, 14), fill=CREAM, outline=INK)
    draw.line((9, 12, 20, 12), fill=ROSE)
    draw.line((10, 15, 19, 15), fill=ROSE_LIGHT)
    return image


def chamomile_pot():
    image, draw = canvas(30, 42)
    leaves(image, [(14, 17, 9, 60), (14, 10, 7, 34)], 11)
    for x, y in ((5, 9), (12, 3), (20, 6), (24, 14), (8, 16), (16, 11), (19, 18), (3, 20)):
        box(draw, x, y + 1, 5, 3, DAISY)
        box(draw, x + 1, y, 3, 5, DAISY)
        box(draw, x + 2, y + 1, 1, 2, DAISY_EYE)
    draw.polygon((6, 27, 23, 27, 20, 41, 9, 41), fill=TERRACOTTA, outline=INK)
    box(draw, 8, 29, 2, 10, shade(TERRACOTTA, 1.25))
    box(draw, 4, 23, 22, 6, TERRACOTTA, INK)
    box(draw, 5, 24, 20, 1, shade(TERRACOTTA, 1.25))
    # The label is the only place it admits to being a plant
    box(draw, 12, 31, 7, 5, PAPER, INK)
    return outlined(image)


save_sheet("act1-keepsakes.png", (256, 192), {
    "inkwell_table": inkwell_table(),
    "teaset_table": teaset_table(),
    "herbarium_easel": herbarium_easel(),
    "song_stand": song_stand(),
    "tea_crate": tea_crate(),
    "camp_stool": camp_stool(),
    "picnic_blanket": picnic_blanket(),
    "cushion_sage": cushion(SAGE_CLOTH),
    "cushion_gold": cushion(STRAW),
    "picnic_basket": picnic_basket(),
    "chamomile_pot": chamomile_pot(),
})
