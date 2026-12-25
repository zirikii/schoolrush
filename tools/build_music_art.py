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


if __name__ == "__main__":
    save_sheet("act1-music.png", (512, 128), {
        "guitar_stand": guitar_stand(), "stool": stool(), "sheet_stand": sheet_stand(), "mic_stand": mic_stand(), "stage_lamp": stage_lamp(),
        "ribbon_shelf": ribbon_shelf(), "instrument_cases": instrument_cases(), "music_board": music_board(),
        "stage_boards": stage_boards(), "stage_front": stage_front(), "stage_side": stage_side(),
    })
