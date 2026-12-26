#!/usr/bin/env python3
"""Draws act1-music.png: everything that stands in the Music Room, and the boards of its stage.

    python3 tools/build_music_art.py

The table it prints is repeated in PropCatalog.Music.cs.
"""

import random

from cozy_art import *

CHALK, CHALK_FAINT = (230, 234, 216, 255), (134, 164, 140, 255)
SPRUCE, SPRUCE_LIGHT, ROSEWOOD = (226, 158, 78, 255), (250, 200, 122, 255), (110, 52, 34, 255)


def note(draw, x, y, color, flag=False):
    box(draw, x, y, 3, 2, color)
    box(draw, x + 2, y - 6, 1, 7, color)
    if flag:
        box(draw, x + 3, y - 6, 2, 1, color)
        box(draw, x + 4, y - 5, 1, 2, color)


def guitar(draw, x, y):
    """Seen from the front, standing on its end. About 40 px tall."""
    box(draw, x + 7, y, 4, 5, ROSEWOOD, INK)
    for peg in (y + 1, y + 3):
        box(draw, x + 6, peg, 1, 1, BRASS_LIGHT)
        box(draw, x + 11, peg, 1, 1, BRASS_LIGHT)
    box(draw, x + 7, y + 4, 4, 17, WOOD_DARK, INK)
    for fret in range(y + 7, y + 20, 3):
        box(draw, x + 8, fret, 2, 1, BRASS)
    draw.ellipse((x + 3, y + 17, x + 14, y + 28), fill=SPRUCE, outline=INK)
    draw.ellipse((x, y + 24, x + 17, y + 40), fill=SPRUCE, outline=INK)
    box(draw, x + 4, y + 23, 10, 5, SPRUCE)
    draw.arc((x + 1, y + 25, x + 16, y + 39), 110, 230, fill=SPRUCE_LIGHT)
    box(draw, x + 5, y + 20, 2, 3, SPRUCE_LIGHT)
    draw.ellipse((x + 6, y + 24, x + 11, y + 29), fill=INK)
    box(draw, x + 8, y + 16, 2, 8, WOOD_DARK)
    box(draw, x + 5, y + 34, 8, 2, ROSEWOOD)
    box(draw, x + 8, y + 24, 1, 10, (250, 238, 206, 255))


def guitar_stand():
    image, draw = canvas(24, 50)
    for x0, x1 in ((7, 2), (16, 21)):
        draw.line((x0, 38, x1, 49), fill=INK, width=3)
        draw.line((x0, 38, x1, 48), fill=IRON_LIGHT)
    guitar(draw, 3, 3)
    box(draw, 4, 43, 16, 3, IRON, INK)
    return image


def stool():
    image, draw = canvas(22, 24)
    for x in (3, 15):
        plank(draw, x, 9, 4, 15, WOOD, x, upright=True)
    box(draw, 6, 17, 10, 2, WOOD, INK)
    draw.ellipse((0, 0, 21, 11), fill=WOOD_DARK, outline=INK)
    draw.ellipse((0, 0, 21, 9), fill=(170, 62, 50, 255), outline=INK)
    draw.arc((2, 1, 19, 8), 180, 300, fill=(222, 116, 90, 255))
    return image


def sheet_stand():
    image, draw = canvas(30, 48)
    box(draw, 14, 20, 3, 24, IRON, INK)
    for x in (7, 23):
        draw.line((15, 38, x, 46), fill=INK, width=3)
        draw.line((15, 38, x, 46), fill=IRON_LIGHT)
    draw.polygon(((3, 0), (26, 0), (29, 22), (0, 22)), fill=IRON, outline=INK)
    for x in (4, 15):
        box(draw, x, 2, 11, 17, PAPER, (150, 122, 92, 255))
        for y in (5, 10, 15):
            box(draw, x + 1, y, 9, 1, (190, 164, 128, 255))
            for i in range(3):
                box(draw, x + 2 + i * 3, y - (i + y) % 2 - 1, 2, 2, INK)
    box(draw, 0, 20, 30, 4, IRON_LIGHT, INK)
    return image


def mic_stand():
    image, draw = canvas(18, 58)
    draw.ellipse((1, 49, 16, 57), fill=IRON, outline=INK)
    draw.arc((3, 50, 14, 55), 180, 300, fill=IRON_LIGHT)
    box(draw, 7, 14, 4, 38, IRON_LIGHT, INK)
    box(draw, 6, 28, 6, 4, BRASS, INK)
    box(draw, 6, 9, 6, 8, IRON, INK)
    draw.ellipse((4, 0, 13, 10), fill=(196, 196, 206, 255), outline=INK)
    for y in (3, 6):
        box(draw, 6, y, 7, 1, (128, 126, 138, 255))
    box(draw, 6, 2, 2, 2, (246, 246, 250, 255))
    return image


def stage_lamp():
    """A borrowed theatre lamp on a tripod, turned down towards the microphone."""
    image, draw = canvas(24, 66)
    for x in (3, 20):
        draw.line((11, 48, x, 64), fill=INK, width=3)
        draw.line((11, 48, x, 63), fill=IRON_LIGHT)
    box(draw, 10, 16, 4, 48, IRON, INK)
    box(draw, 8, 34, 8, 4, BRASS, INK)
    box(draw, 2, 4, 20, 16, IRON, INK)
    box(draw, 4, 0, 16, 5, IRON_LIGHT, INK)
    draw.ellipse((4, 6, 19, 21), fill=BRASS_DARK, outline=INK)
    draw.ellipse((6, 8, 17, 19), fill=(255, 226, 150, 255))
    draw.ellipse((8, 9, 14, 15), fill=(255, 250, 226, 255))
    return image


def ribbon_shelf():
    """A shelf with a row of brass hooks under it, all of them still waiting."""
    image, draw = canvas(60, 40)
    plank(draw, 2, 13, 56, 22, WOOD, 1)
    for x in range(8, 56, 8):
        box(draw, x, 24, 2, 5, BRASS)
        box(draw, x + 1, 28, 2, 1, BRASS_LIGHT)
    plank(draw, 0, 12, 60, 5, WOOD_LIGHT, 2)
    box(draw, 6, 4, 9, 9, (92, 132, 158, 255), INK)
    box(draw, 7, 5, 2, 6, (162, 200, 216, 255))
    leaves(image, [(10, 3, 3, 14)], 4, flowers=((250, 206, 96, 255),))
    box(draw, 22, 3, 14, 10, BRASS, INK)
    box(draw, 24, 5, 10, 6, PAPER)
    note(draw, 27, 9, WOOD_DARK)
    for i, color in enumerate(((176, 62, 52, 255), (74, 108, 140, 255), (108, 140, 74, 255))):
        box(draw, 42 + i * 4, 2 + i, 4, 11 - i, color, INK)
    return image


def instrument_cases():
    """Whatever the last band left behind: a cello, a guitar and something with a dent in it."""
    image, draw = canvas(58, 68)
    dark, light = (58, 48, 58, 255), (92, 80, 92, 255)
    draw.ellipse((3, 34, 25, 67), fill=dark, outline=INK)
    draw.ellipse((5, 20, 23, 44), fill=dark, outline=INK)
    box(draw, 6, 36, 17, 9, dark)
    box(draw, 10, 0, 9, 26, dark, INK)
    box(draw, 11, 18, 7, 10, dark)
    draw.arc((5, 36, 23, 65), 120, 230, fill=light)
    box(draw, 11, 2, 1, 20, light)
    for y in (30, 46):
        box(draw, 20, y, 4, 3, BRASS)
    brown, tan = (132, 78, 44, 255), (178, 116, 66, 255)
    draw.ellipse((26, 38, 46, 63), fill=brown, outline=INK)
    draw.ellipse((28, 27, 44, 45), fill=brown, outline=INK)
    box(draw, 29, 39, 14, 7, brown)
    box(draw, 32, 9, 8, 24, brown, INK)
    box(draw, 33, 26, 6, 8, brown)
    box(draw, 33, 11, 1, 18, tan)
    draw.arc((28, 40, 44, 61), 120, 230, fill=tan)
    box(draw, 42, 41, 3, 3, BRASS)
    plank(draw, 31, 52, 26, 16, (112, 58, 52, 255), 3)
    box(draw, 32, 59, 24, 1, INK)
    for x in (36, 49):
        box(draw, x, 57, 3, 4, BRASS, INK)
    box(draw, 41, 55, 6, 2, INK)
    return image


def music_board():
    """The homeroom board's twin, ruled for music."""
    image, draw = canvas(98, 44)
    box(draw, 0, 0, 98, 40, WOOD, INK)
    box(draw, 1, 1, 96, 1, WOOD_LIGHT)
    box(draw, 4, 4, 90, 31, (30, 62, 46, 255), INK)
    rng = random.Random(9)
    for _ in range(60):
        box(draw, rng.randrange(6, 88), rng.randrange(6, 32), rng.randrange(2, 5), 1, (38, 74, 56, 255))
    for top in (8, 22):
        for line in range(5):
            box(draw, 8, top + line * 2, 82, 1, CHALK_FAINT)
        box(draw, 11, top - 1, 1, 11, CHALK)
        box(draw, 10, top + 1, 3, 1, CHALK)
        box(draw, 10, top + 5, 4, 1, CHALK)
    for i, y in enumerate((14, 12, 11, 13, 10, 12, 14, 11)):
        note(draw, 20 + i * 9, y, (244, 204, 108, 255) if i == 4 else CHALK, flag=i % 3 == 1)
    for i, y in enumerate((28, 26, 27, 25, 28, 26)):
        note(draw, 20 + i * 11, y, CHALK, flag=i % 2 == 0)
    box(draw, 2, 40, 94, 3, WOOD_LIGHT, INK)
    for x, c in ((20, CHALK), (30, (240, 196, 96, 255)), (66, (206, 92, 72, 255))):
        box(draw, x, 39, 4, 1, c)
    return image


def stage_boards():
    """Eight narrow boards that carry on into the next tile."""
    image, draw = canvas(T, T)
    rng = random.Random(21)
    base = (150, 86, 46, 255)
    for i in range(4):
        tone = shade(base, (1.0, 1.08, 0.95, 1.04)[i])
        box(draw, i * 8, 0, 8, T, tone)
        box(draw, i * 8, 0, 1, T, shade(base, 0.62))
        box(draw, i * 8 + 1, 0, 1, T, shade(tone, 1.14))
        for _ in range(5):
            box(draw, i * 8 + rng.randrange(2, 8), rng.randrange(0, 26), 1, rng.randrange(3, 7), shade(tone, rng.choice((0.88, 1.08))))
    return image


def stage_front():
    """The drop at the front of the stage, with the shade it throws on the floor."""
    image, draw = canvas(T, 12)
    box(draw, 0, 0, T, 2, (214, 150, 88, 255))
    box(draw, 0, 2, T, 1, INK)
    box(draw, 0, 3, T, 8, (104, 54, 32, 255))
    for x in (0, 16):
        box(draw, x, 3, 1, 8, (74, 38, 24, 255))
    box(draw, 0, 4, T, 1, (140, 78, 46, 255))
    box(draw, 0, 11, T, 1, INK)
    return image


def stage_side():
    image, draw = canvas(4, T)
    box(draw, 0, 0, 1, T, INK)
    box(draw, 1, 0, 2, T, (214, 150, 88, 255))
    box(draw, 3, 0, 1, T, (92, 48, 30, 255))
    return image


def guitar_stand_empty():
    """The same stand while somebody is playing what belongs on it."""
    image, draw = canvas(24, 50)
    for x0, x1 in ((7, 2), (16, 21)):
        draw.line((x0, 38, x1, 49), fill=INK, width=3)
        draw.line((x0, 38, x1, 48), fill=IRON_LIGHT)
    box(draw, 10, 14, 4, 28, IRON, INK)
    box(draw, 6, 12, 3, 6, IRON_LIGHT, INK)
    box(draw, 15, 12, 3, 6, IRON_LIGHT, INK)
    box(draw, 6, 17, 12, 3, IRON, INK)
    box(draw, 4, 43, 16, 3, IRON, INK)
    return image


def guitar_held():
    """Across somebody's middle, neck up to their left."""
    image, draw = canvas(34, 22)
    draw.line((15, 11, 29, 4), fill=INK, width=5)
    draw.line((15, 11, 29, 4), fill=WOOD, width=3)
    draw.line((16, 10, 28, 4), fill=BRASS)
    box(draw, 28, 0, 5, 6, ROSEWOOD, INK)
    draw.ellipse((9, 5, 19, 16), fill=SPRUCE, outline=INK)
    draw.ellipse((0, 7, 14, 21), fill=SPRUCE, outline=INK)
    draw.polygon(((8, 8), (13, 7), (14, 14), (9, 17)), fill=SPRUCE)
    draw.arc((1, 8, 13, 20), 150, 280, fill=SPRUCE_LIGHT)
    draw.ellipse((9, 8, 14, 13), fill=INK)
    draw.line((5, 14, 14, 10), fill=PAPER)
    box(draw, 4, 12, 2, 5, ROSEWOOD)
    return image


def upright_piano():
    """Second-hand walnut, with the lid up and a candle bracket at each end. The keys face the room."""
    image, draw = canvas(64, 60)
    walnut, walnut_light, walnut_dark = (116, 62, 36, 255), (160, 94, 54, 255), (76, 40, 26, 255)
    plank(draw, 3, 4, 58, 52, walnut, 5)
    box(draw, 0, 2, 64, 5, walnut_light, INK)
    box(draw, 1, 3, 62, 1, WOOD_PALE)
    # The front board has a carved panel on each side of the music.
    for x in (7, 43):
        box(draw, x, 10, 14, 13, walnut_dark, INK)
        box(draw, x + 2, 12, 10, 9, walnut)
        box(draw, x + 2, 12, 10, 1, walnut_light)
        box(draw, x + 6, 14, 2, 5, BRASS)
    box(draw, 23, 9, 18, 14, PAPER, INK)
    box(draw, 32, 10, 1, 12, (190, 164, 128, 255))
    for y in (12, 16, 20):
        box(draw, 25, y, 6, 1, (170, 144, 112, 255))
        box(draw, 34, y, 5, 1, (170, 144, 112, 255))
    for x, y in ((26, 11), (29, 15), (35, 14), (38, 11), (36, 19), (27, 19)):
        box(draw, x, y, 2, 2, INK)
    for x in (4, 57):
        box(draw, x, 15, 3, 2, BRASS, None)
        box(draw, x, 9, 3, 6, (250, 240, 214, 255))
        box(draw, x + 1, 7, 1, 2, (255, 196, 92, 255))
    # Keys, seen from above, on a shelf that stands out from the body.
    box(draw, 0, 26, 64, 14, walnut_dark, INK)
    box(draw, 4, 28, 56, 8, (250, 244, 226, 255), INK)
    for x in range(8, 60, 4):
        box(draw, x, 29, 1, 6, (188, 176, 158, 255))
    for i, x in enumerate(range(7, 58, 4)):
        if i % 7 not in (2, 6):
            box(draw, x, 28, 2, 5, INK)
    box(draw, 1, 37, 62, 2, walnut_light)
    for x in (2, 57):
        plank(draw, x, 40, 5, 19, walnut_light, x, upright=True)
    box(draw, 9, 43, 46, 12, walnut_dark, INK)
    box(draw, 11, 45, 42, 8, walnut)
    box(draw, 11, 45, 42, 1, walnut_light)
    for x in (28, 33):
        box(draw, x, 54, 4, 3, BRASS, INK)
    return image


def drum_kit():
    """A small jazz kit: one bass drum with a willow leaf on it, a snare, a tom and one cymbal that has seen things."""
    image, draw = canvas(64, 54)
    red, red_light, skin, rim = (158, 48, 44, 255), (206, 84, 68, 255), (244, 232, 206, 255), (204, 198, 194, 255)
    # Cymbal stand behind everything.
    box(draw, 53, 8, 3, 44, IRON, INK)
    draw.line((54, 44, 48, 53), fill=INK, width=2)
    draw.line((54, 44, 61, 53), fill=INK, width=2)
    draw.ellipse((42, 4, 63, 11), fill=BRASS, outline=INK)
    draw.arc((44, 4, 61, 10), 180, 320, fill=BRASS_LIGHT)
    box(draw, 52, 3, 4, 3, IRON_LIGHT, INK)
    # Tom over the bass drum.
    box(draw, 24, 12, 18, 13, red, INK)
    box(draw, 25, 15, 3, 9, red_light)
    draw.ellipse((23, 7, 42, 16), fill=skin, outline=INK)
    draw.arc((25, 8, 40, 14), 180, 300, fill=(255, 250, 236, 255))
    # Bass drum, face on.
    draw.ellipse((15, 18, 49, 52), fill=red, outline=INK)
    draw.ellipse((18, 21, 46, 49), fill=skin, outline=INK)
    draw.arc((16, 19, 48, 51), 150, 290, fill=red_light)
    draw.polygon(((32, 26), (38, 35), (32, 45), (26, 35)), fill=LEAF)
    draw.line((32, 28, 32, 43), fill=LEAF_DARK)
    draw.line((32, 33, 35, 31), fill=LEAF_LIGHT)
    draw.line((32, 37, 29, 34), fill=LEAF_LIGHT)
    for x in (17, 44):
        box(draw, x, 48, 4, 6, IRON, INK)
    # Snare on its own stand, with the brushes resting on it.
    for x0, x1 in ((9, 3), (9, 15)):
        draw.line((x0, 38, x1, 52), fill=INK, width=3)
        draw.line((x0, 38, x1, 52), fill=IRON_LIGHT)
    box(draw, 0, 29, 19, 8, rim, INK)
    for x in range(3, 18, 4):
        box(draw, x, 30, 1, 6, (138, 132, 134, 255))
    draw.ellipse((0, 24, 18, 32), fill=skin, outline=INK)
    draw.line((4, 29, 13, 25), fill=WOOD_LIGHT)
    draw.line((6, 30, 15, 27), fill=WOOD_LIGHT)
    return image


def glockenspiel_rig():
    """Two rows of steel bars on a rolling frame. Seen from the side of the audience, over the resonator tubes."""
    image, draw = canvas(60, 42)
    for x in (3, 52):
        plank(draw, x, 14, 5, 25, WOOD_LIGHT, x, upright=True)
        draw.ellipse((x, 36, x + 4, 41), fill=IRON, outline=INK)
    box(draw, 6, 30, 48, 3, WOOD, INK)
    for i, x in enumerate(range(8, 52, 4)):
        length = 17 - i
        box(draw, x, 14, 3, length, BRASS, None)
        box(draw, x, 14, 1, length, BRASS_LIGHT)
        box(draw, x + 2, 14, 1, length, BRASS_DARK)
    draw.polygon(((1, 4), (58, 6), (58, 15), (1, 17)), fill=WOOD_DARK, outline=INK)
    for i, x in enumerate(range(3, 57, 4)):
        inset = i // 4
        box(draw, x, 5 + inset // 2, 3, 10 - inset, (208, 214, 224, 255))
        box(draw, x, 5 + inset // 2, 1, 10 - inset, (250, 252, 255, 255))
        box(draw, x + 2, 5 + inset // 2, 1, 10 - inset, (146, 152, 168, 255))
    draw.line((14, 1, 30, 8), fill=INK, width=2)
    draw.line((14, 1, 30, 8), fill=WOOD_PALE)
    draw.ellipse((28, 5, 33, 10), fill=(196, 66, 56, 255), outline=INK)
    return image


def trophy_stand():
    """The cup, on a turned pillar with a velvet top."""
    image, draw = canvas(26, 62)
    plank(draw, 1, 54, 24, 8, WOOD, 1)
    plank(draw, 4, 50, 18, 5, WOOD_LIGHT, 2)
    plank(draw, 7, 32, 12, 19, WOOD, 3, upright=True)
    box(draw, 9, 38, 8, 6, BRASS, INK)
    box(draw, 10, 40, 6, 1, BRASS_DARK)
    plank(draw, 3, 28, 20, 5, WOOD_LIGHT, 4)
    box(draw, 4, 25, 18, 4, (150, 32, 48, 255), INK)
    box(draw, 5, 26, 16, 1, (206, 70, 80, 255))
    box(draw, 8, 21, 10, 4, BRASS, INK)
    box(draw, 11, 16, 4, 6, BRASS_DARK, INK)
    draw.arc((2, 4, 10, 14), 90, 270, fill=INK, width=3)
    draw.arc((15, 4, 23, 14), 270, 90, fill=INK, width=3)
    draw.arc((3, 5, 9, 13), 90, 270, fill=BRASS)
    draw.arc((16, 5, 22, 13), 270, 90, fill=BRASS)
    draw.polygon(((6, 2), (19, 2), (17, 14), (14, 17), (11, 17), (8, 14)), fill=BRASS, outline=INK)
    draw.ellipse((6, 0, 19, 4), fill=BRASS_LIGHT, outline=INK)
    box(draw, 8, 5, 2, 7, BRASS_LIGHT)
    note(draw, 12, 11, BRASS_DARK, flag=True)
    return image


def cedar_panel():
    """Upright slats that stop the room from ringing. One tile wide, and they carry on into the next."""
    image, draw = canvas(T, 50)
    cedar = (164, 94, 56, 255)
    box(draw, 0, 0, T, 50, (72, 38, 26, 255))
    for i, x in enumerate(range(0, T, 8)):
        tone = shade(cedar, (1.0, 0.9, 1.08, 0.96)[i])
        box(draw, x, 3, 6, 44, tone)
        box(draw, x, 3, 1, 44, shade(tone, 1.25))
        box(draw, x + 5, 3, 1, 44, shade(tone, 0.74))
        rng = random.Random(i + 40)
        for _ in range(7):
            box(draw, x + rng.randrange(1, 5), rng.randrange(4, 38), 1, rng.randrange(3, 9), shade(tone, 0.86))
    box(draw, 0, 0, T, 3, WOOD_LIGHT)
    box(draw, 0, 0, T, 1, WOOD_PALE)
    box(draw, 0, 47, T, 3, WOOD_LIGHT)
    box(draw, 0, 49, T, 1, WOOD_DARK)
    return image


def music_banner():
    """Sewn by the student council, which is to say by Nadia."""
    image, draw = canvas(24, 44)
    wine, wine_light, wine_dark = (132, 40, 52, 255), (170, 62, 70, 255), (94, 26, 40, 255)
    box(draw, 0, 0, 24, 4, WOOD_LIGHT, INK)
    draw.polygon(((2, 4), (21, 4), (21, 36), (11, 43), (2, 36)), fill=wine, outline=INK)
    box(draw, 3, 5, 2, 31, wine_light)
    box(draw, 19, 5, 2, 31, wine_dark)
    draw.line((3, 34, 11, 41), fill=BRASS)
    draw.line((11, 41, 20, 34), fill=BRASS)
    for x, y in ((8, 22), (14, 20)):
        draw.ellipse((x - 2, y, x + 2, y + 3), fill=BRASS_LIGHT)
        box(draw, x + 2, y - 10, 1, 12, BRASS_LIGHT)
    draw.line((10, 12, 16, 10), fill=BRASS_LIGHT, width=2)
    return image


VELVET, VELVET_LIGHT, VELVET_DARK = (148, 30, 44, 255), (196, 58, 66, 255), (92, 16, 34, 255)


def curtain():
    """The left half of the stage curtain, tied back. The right half is this one turned round."""
    image, draw = canvas(40, 64)
    tie = 40
    for y in range(64):
        # Hangs full at the top, is drawn in at the tie, and falls out again below it.
        width = 38 - round(20 * (y / tie) ** 1.8) if y < tie else 18 + round(7 * ((y - tie) / (63 - tie)) ** 0.7)
        for x in range(width):
            fold = (x * 38 / width) % 9
            tone = VELVET_LIGHT if fold < 2 else VELVET_DARK if fold > 6.5 else VELVET
            image.putpixel((x, y), shade(tone, 0.88) if y > tie + 3 else tone)
        image.putpixel((min(39, width), y), INK)
    box(draw, 0, tie - 1, 20, 4, BRASS, INK)
    box(draw, 1, tie, 17, 1, BRASS_LIGHT)
    box(draw, 12, tie + 3, 3, 7, BRASS, INK)
    box(draw, 0, 61, 25, 2, BRASS)
    box(draw, 0, 63, 26, 1, INK)
    return image


def pelmet():
    """The gathered strip along the top, one tile of it, with a gold fringe."""
    image, draw = canvas(T, 18)
    for x in range(T):
        swag = 11 + round(4 * (1 - abs(x - 15.5) / 15.5) ** 0.6)
        for y in range(swag):
            fold = (x + y // 3) % 8
            image.putpixel((x, y), VELVET_LIGHT if fold < 2 else VELVET_DARK if fold > 5 else VELVET)
        image.putpixel((x, swag), BRASS_LIGHT if x % 2 else BRASS)
        image.putpixel((x, swag + 1), BRASS_DARK if x % 2 else BRASS)
    box(draw, 0, 0, T, 2, BRASS)
    box(draw, 0, 2, T, 1, INK)
    return image


def spotlight():
    """A theatre lantern on the ceiling bar, seen from below."""
    image, draw = canvas(20, 20)
    box(draw, 8, 0, 4, 5, IRON_LIGHT, INK)
    box(draw, 4, 4, 12, 9, IRON, INK)
    box(draw, 5, 5, 10, 1, IRON_LIGHT)
    draw.ellipse((3, 9, 16, 19), fill=BRASS_DARK, outline=INK)
    draw.ellipse((5, 11, 14, 17), fill=(255, 230, 158, 255))
    draw.ellipse((7, 12, 11, 15), fill=(255, 252, 232, 255))
    return image


def ribbon_rail():
    """For everything the shelf has no hooks left for."""
    image, draw = canvas(62, 9)
    plank(draw, 0, 0, 62, 6, WOOD_LIGHT, 8)
    for x in range(4, 60, 9):
        box(draw, x, 4, 2, 4, BRASS)
        box(draw, x + 1, 7, 1, 1, BRASS_LIGHT)
    return image


def ribbon(color, center, medley):
    """A rosette with two tails, or three for an evening with two songs."""
    image, draw = canvas(11, 19)
    dark = shade(color, 0.72)
    tails = [(2, 8, dark), (6, 8, color)]
    if medley:
        tails.append((4, 10, shade(color, 1.18)))
    for x, y, tone in tails:
        box(draw, x, y, 3, 18 - y - (0 if x == 4 else 1), tone)
    draw.ellipse((0, 0, 10, 10), fill=color, outline=INK)
    for x, y in ((1, 3), (3, 1), (7, 1), (9, 3), (9, 7), (7, 9), (3, 9), (1, 7)):
        image.putpixel((x, y), shade(color, 1.3))
    draw.ellipse((3, 3, 7, 7), fill=center, outline=dark)
    image.putpixel((5, 5), shade(center, 1.2))
    return image


RIBBONS = {
    "bronze": ((172, 100, 52, 255), (232, 170, 110, 255)),
    "silver": ((126, 140, 162, 255), (228, 234, 242, 255)),
    "gold": ((214, 158, 44, 255), (255, 232, 142, 255)),
    "ovation": ((176, 36, 58, 255), (255, 222, 116, 255)),
}


if __name__ == "__main__":
    save_sheet("act1-music.png", (512, 128), {
        "guitar_stand": guitar_stand(), "stool": stool(), "sheet_stand": sheet_stand(), "mic_stand": mic_stand(), "stage_lamp": stage_lamp(),
        "ribbon_shelf": ribbon_shelf(), "instrument_cases": instrument_cases(), "music_board": music_board(),
        "stage_boards": stage_boards(), "stage_front": stage_front(), "stage_side": stage_side(),
        "guitar_stand_empty": guitar_stand_empty(), "guitar_held": guitar_held(), "upright_piano": upright_piano(), "drum_kit": drum_kit(),
        "glockenspiel_rig": glockenspiel_rig(), "trophy_stand": trophy_stand(), "cedar_panel": cedar_panel(), "music_banner": music_banner(),
        "curtain": curtain(), "pelmet": pelmet(), "spotlight": spotlight(), "ribbon_rail": ribbon_rail(),
        **{f"ribbon_{name}{suffix}": ribbon(*colors, medley) for name, colors in RIBBONS.items() for suffix, medley in (("", False), ("_medley", True))},
    })
