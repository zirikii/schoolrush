#!/usr/bin/env python3
"""Generate School Rush 16x16 pixel-art atlases, bitmap font, and WAV audio."""
from __future__ import annotations

import math
import os
import struct
import wave
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "src", "SchoolRush", "Content")
os.makedirs(OUT, exist_ok=True)

INK = (30, 18, 12, 255)
OUTL = (22, 12, 8, 255)
WOOD_D = (90, 50, 24, 255)
WOOD = (138, 78, 40, 255)
WOOD_M = (181, 106, 52, 255)
WOOD_L = (212, 146, 74, 255)
WOOD_H = (240, 200, 120, 255)
PLANK = [(206, 142, 80, 255), (196, 130, 70, 255), (214, 150, 88, 255), (190, 124, 66, 255)]
GRAIN = (168, 108, 56, 255)
WALL = (246, 226, 184, 255)
WALL_S = (228, 196, 140, 255)
WALL_H = (255, 244, 214, 255)
WAIN = (188, 122, 64, 255)
WAIN_D = (132, 78, 36, 255)
WAIN_H = (220, 162, 90, 255)
HALL = [(236, 214, 172, 255), (216, 188, 140, 255)]
HALL_G = (164, 132, 92, 255)
SKY = (126, 196, 232, 255)
SKY_L = (176, 224, 246, 255)
LEAF = (72, 148, 82, 255)
LEAF_D = (40, 96, 50, 255)
LEAF_H = (128, 190, 104, 255)
CREAM = (255, 246, 228, 255)
PARCH = (246, 230, 196, 255)
GOLD = (240, 200, 90, 255)
RED = (196, 80, 64, 255)
BLUE = (61, 110, 154, 255)
GREEN = (61, 122, 82, 255)
BRICK = (176, 78, 62, 255)
BRICK_D = (120, 48, 40, 255)
BRICK_H = (204, 104, 82, 255)
SKIN_SH = None


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def px(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c)


def rect(img, x, y, w, h, c):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            px(img, xx, yy, c)


def outline_rect(img, x, y, w, h, fill, outline=OUTL):
    rect(img, x, y, w, h, outline)
    if w > 2 and h > 2:
        rect(img, x + 1, y + 1, w - 2, h - 2, fill)


def shade_block(img, x, y, w, h, fill, hi, shade):
    outline_rect(img, x, y, w, h, fill)
    if w > 2 and h > 2:
        rect(img, x + 1, y + 1, w - 2, 1, hi)
        rect(img, x + 1, y + h - 2, w - 2, 1, shade)


def blit(dst, src, x, y):
    dst.alpha_composite(src, (x, y))


def darker(c, n=28):
    return tuple(max(0, v - n) if i < 3 else v for i, v in enumerate(c))


def lighter(c, n=22):
    return tuple(min(255, v + n) if i < 3 else v for i, v in enumerate(c))


def tile_plank(variant: int) -> Image.Image:
    img = new(16, 16)
    base = PLANK[variant % 4]
    rect(img, 0, 0, 16, 16, base)
    seam = 4 + (variant % 3)
    rect(img, 0, seam, 16, 1, GRAIN)
    rect(img, 0, seam + 6, 16, 1, GRAIN)
    rect(img, 0, 15, 16, 1, darker(base, 18))
    for x in range(0, 16, 4):
        px(img, (x + variant * 2) % 16, 2, WOOD_H)
        px(img, (x + 1 + variant) % 16, 9, WOOD_D)
        px(img, (x + 3) % 16, 12, lighter(base, 12))
    return img


def tile_hall(variant: int) -> Image.Image:
    img = new(16, 16)
    a, b = HALL[variant % 2], HALL[(variant + 1) % 2]
    rect(img, 0, 0, 16, 16, a)
    rect(img, 0, 0, 8, 8, b)
    rect(img, 8, 8, 8, 8, b)
    rect(img, 0, 7, 16, 1, HALL_G)
    rect(img, 7, 0, 1, 16, HALL_G)
    px(img, 3, 3, CREAM)
    px(img, 12, 12, CREAM)
    px(img, 11, 3, WALL_H)
    px(img, 3, 11, WALL_H)
    return img


def tile_wall() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL)
    for y in range(0, 16, 4):
        rect(img, 0, y, 16, 1, WALL_S)
        ox = 0 if (y // 4) % 2 == 0 else 8
        rect(img, ox, y, 1, 4, WALL_S)
    rect(img, 0, 0, 16, 1, WALL_H)
    return img


def tile_wainscot() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WAIN)
    rect(img, 0, 0, 16, 2, WAIN_H)
    rect(img, 0, 14, 16, 2, WAIN_D)
    for x in range(2, 16, 5):
        rect(img, x, 3, 1, 11, WAIN_D)
        px(img, x + 1, 4, WAIN_H)
    return img


def tile_window() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL)
    outline_rect(img, 1, 1, 14, 13, SKY)
    rect(img, 2, 2, 12, 5, SKY_L)
    rect(img, 7, 2, 2, 11, WOOD_D)
    rect(img, 2, 7, 12, 1, WOOD_D)
    rect(img, 1, 13, 14, 2, WOOD)
    px(img, 4, 3, CREAM)
    px(img, 5, 4, CREAM)
    return img


def tile_board_wall() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WAIN)
    outline_rect(img, 1, 2, 14, 11, (42, 86, 64, 255))
    rect(img, 3, 5, 7, 1, CREAM)
    rect(img, 3, 8, 9, 1, GOLD)
    rect(img, 3, 11, 5, 1, (126, 200, 224, 255))
    return img


def tile_poster(kind: int) -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL)
    colors = [RED, BLUE, (212, 160, 74, 255)]
    outline_rect(img, 3, 2, 10, 12, colors[kind % 3])
    rect(img, 5, 5, 6, 1, CREAM)
    rect(img, 5, 8, 4, 1, CREAM)
    px(img, 8, 11, GOLD)
    return img


def tile_clock() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL)
    outline_rect(img, 3, 2, 10, 10, CREAM)
    px(img, 8, 7, INK)
    rect(img, 8, 4, 1, 3, INK)
    rect(img, 8, 7, 3, 1, INK)
    px(img, 8, 3, WOOD_D)
    return img


def tile_locker(kind: int) -> Image.Image:
    img = new(16, 24)
    colors = [RED, BLUE, GREEN, (200, 144, 56, 255)]
    his = [(224, 112, 96, 255), (90, 144, 188, 255), (90, 154, 108, 255), (232, 184, 88, 255)]
    c, h = colors[kind % 4], his[kind % 4]
    shade_block(img, 2, 1, 12, 22, c, h, WOOD_D)
    rect(img, 4, 4, 8, 1, h)
    rect(img, 4, 8, 8, 1, darker(c, 20))
    rect(img, 11, 12, 2, 2, GOLD)
    rect(img, 4, 18, 8, 1, darker(c, 24))
    return img


def tile_rug() -> Image.Image:
    img = new(32, 16)
    outline_rect(img, 0, 1, 32, 14, (156, 64, 64, 255))
    rect(img, 2, 3, 28, 10, (196, 96, 80, 255))
    rect(img, 4, 5, 24, 6, (156, 64, 64, 255))
    rect(img, 8, 6, 16, 4, GOLD)
    px(img, 16, 8, CREAM)
    return img


def furniture_desk(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 2, 21, 12, 2, (42, 24, 16, 90))
    chair_y = 16 if facing == "N" else 1 if facing == "S" else 9
    shade_block(img, 5, chair_y, 6, 6, WOOD, WOOD_L, WOOD_D)
    if facing in ("N", "S"):
        rect(img, 6, chair_y + 1, 4, 2, WOOD_H)
    shade_block(img, 1, 8, 14, 7, WOOD_M, WOOD_H, WOOD)
    rect(img, 3, 10, 5, 3, CREAM)
    px(img, 9, 11, BLUE)
    rect(img, 2, 15, 12, 4, WOOD)
    rect(img, 2, 19, 2, 3, WOOD_D)
    rect(img, 12, 19, 2, 3, WOOD_D)
    if facing == "E":
        rect(img, 12, 9, 2, 5, WOOD_H)
    elif facing == "W":
        rect(img, 2, 9, 2, 5, WOOD_H)
    return img


def furniture_board(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 2, 21, 12, 2, (42, 24, 16, 90))
    shade_block(img, 1, 1, 14, 18, (42, 86, 64, 255), (70, 122, 90, 255), WOOD_D)
    rect(img, 3, 4, 8, 1, CREAM)
    rect(img, 3, 7, 10, 1, GOLD)
    rect(img, 3, 10, 6, 1, (126, 200, 224, 255))
    rect(img, 2, 16, 12, 2, WOOD)
    if facing == "S":
        rect(img, 6, 18, 4, 2, WOOD_H)
    elif facing == "N":
        rect(img, 6, 0, 4, 2, WOOD_H)
    elif facing == "E":
        rect(img, 14, 8, 2, 4, WOOD_H)
    else:
        rect(img, 0, 8, 2, 4, WOOD_H)
    return img


def furniture_books(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 2, 21, 12, 2, (42, 24, 16, 90))
    shade_block(img, 1, 2, 14, 19, WOOD, WOOD_L, WOOD_D)
    books = [RED, BLUE, GOLD, GREEN, (122, 80, 136, 255), (90, 144, 188, 255)]
    for i, c in enumerate(books):
        rect(img, 3, 4 + i * 2, 10, 2, c)
        px(img, 4, 4 + i * 2, CREAM)
        px(img, 11, 5 + i * 2, darker(c, 30))
    if facing in ("E", "W"):
        rect(img, 2, 3, 1, 16, WOOD_H)
    return img


def furniture_plant() -> Image.Image:
    img = new(16, 24)
    rect(img, 3, 21, 10, 2, (42, 24, 16, 90))
    shade_block(img, 4, 15, 8, 6, (196, 106, 58, 255), (224, 138, 82, 255), (138, 68, 36, 255))
    rect(img, 5, 15, 6, 1, (224, 138, 82, 255))
    rect(img, 7, 8, 2, 8, LEAF_D)
    rect(img, 2, 6, 6, 5, LEAF)
    rect(img, 8, 5, 6, 6, LEAF_H)
    rect(img, 5, 2, 6, 5, LEAF)
    px(img, 6, 3, LEAF_H)
    px(img, 10, 7, LEAF_D)
    px(img, 4, 8, LEAF_H)
    return img


def furniture_espresso(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 2, 21, 12, 2, (42, 24, 16, 90))
    shade_block(img, 1, 11, 14, 10, WOOD_M, WOOD_H, WOOD_D)
    shade_block(img, 3, 4, 7, 8, (244, 239, 226, 255), CREAM, (216, 200, 176, 255))
    rect(img, 5, 6, 3, 3, (90, 50, 24, 255))
    rect(img, 11, 7, 3, 5, (224, 160, 80, 255))
    px(img, 6, 2, (247, 239, 224, 255))
    px(img, 7, 1, (247, 239, 224, 180))
    if facing in ("E", "W"):
        rect(img, 2, 12, 12, 1, WOOD_H)
    return img


def furniture_fan(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 3, 21, 10, 2, (42, 24, 16, 90))
    rect(img, 7, 14, 2, 7, (122, 144, 164, 255))
    outline_rect(img, 2, 3, 12, 12, (216, 208, 196, 255))
    rect(img, 7, 8, 2, 2, (90, 110, 130, 255))
    if facing in ("E", "W"):
        rect(img, 4, 8, 8, 2, (122, 144, 164, 255))
        px(img, 5, 6, (160, 176, 190, 255))
        px(img, 10, 10, (160, 176, 190, 255))
    else:
        rect(img, 7, 5, 2, 8, (122, 144, 164, 255))
        px(img, 5, 7, (160, 176, 190, 255))
        px(img, 10, 9, (160, 176, 190, 255))
    return img


def furniture_divider(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 2, 21, 12, 2, (42, 24, 16, 90))
    if facing in ("N", "S"):
        shade_block(img, 1, 3, 14, 18, (196, 137, 74, 255), WOOD_H, WOOD_D)
        rect(img, 5, 4, 1, 16, WOOD_D)
        rect(img, 10, 4, 1, 16, WOOD_D)
        rect(img, 2, 6, 3, 4, (232, 196, 140, 255))
        rect(img, 6, 6, 3, 4, (232, 196, 140, 255))
        rect(img, 11, 6, 3, 4, (232, 196, 140, 255))
    else:
        shade_block(img, 5, 2, 6, 19, (196, 137, 74, 255), WOOD_H, WOOD_D)
        rect(img, 7, 4, 2, 15, WOOD_D)
    return img


def furniture_bench(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 1, 21, 14, 2, (42, 24, 16, 90))
    shade_block(img, 1, 10, 14, 6, (168, 107, 60, 255), WOOD_H, WOOD_D)
    rect(img, 2, 16, 2, 5, WOOD_D)
    rect(img, 12, 16, 2, 5, WOOD_D)
    rect(img, 3, 7, 4, 3, CREAM)
    rect(img, 9, 7, 4, 3, CREAM)
    if facing in ("E", "W"):
        rect(img, 2, 11, 12, 1, WOOD_H)
    return img


FURN_DRAW = {
    "desk": furniture_desk,
    "whiteboard": furniture_board,
    "bookshelf": furniture_books,
    "plant": lambda facing: furniture_plant(),
    "espresso": furniture_espresso,
    "fan": furniture_fan,
    "divider": furniture_divider,
    "bench": furniture_bench,
}


def draw_person(skin, hair, shirt, accent, style, facing, frame, blink, teacher=False, glasses=False) -> Image.Image:
    img = new(16, 32)
    rect(img, 3, 29, 10, 2, (42, 24, 16, 90))
    bob = 1 if frame % 2 == 1 and not blink else 0
    pants = (58, 42, 36, 255)
    shoe = INK
    # legs / walk
    if frame == 1:
        rect(img, 4, 24 + bob, 3, 5, pants)
        rect(img, 9, 25 + bob, 3, 4, pants)
        rect(img, 4, 28, 3, 1, shoe)
        rect(img, 10, 28, 2, 1, shoe)
    elif frame == 2:
        rect(img, 4, 25 + bob, 3, 4, pants)
        rect(img, 9, 24 + bob, 3, 5, pants)
        rect(img, 4, 28, 2, 1, shoe)
        rect(img, 9, 28, 3, 1, shoe)
    else:
        rect(img, 5, 24 + bob, 2, 5, pants)
        rect(img, 9, 24 + bob, 2, 5, pants)
        rect(img, 5, 28, 2, 1, shoe)
        rect(img, 9, 28, 2, 1, shoe)
    # body
    shade_block(img, 4, 16 + bob, 8, 9, shirt, accent, darker(shirt, 30))
    rect(img, 5, 16 + bob, 6, 1, accent)
    # arms
    arm = 1 if frame == 1 else 0
    rect(img, 2, 17 + bob + arm, 2, 6, skin)
    rect(img, 12, 17 + bob + (1 - arm), 2, 6, skin)
    px(img, 2, 22 + bob + arm, darker(skin, 20))
    px(img, 13, 22 + bob + (1 - arm), darker(skin, 20))
    # head
    shade_block(img, 4, 6 + bob, 8, 9, skin, lighter(skin, 16), darker(skin, 22))
    # hair styles
    hy = 4 + bob
    if style == "spiky":
        rect(img, 4, hy, 8, 4, hair)
        px(img, 5, hy - 1, hair)
        px(img, 8, hy - 2, hair)
        px(img, 11, hy - 1, hair)
        px(img, 7, hy - 1, lighter(hair, 24))
    elif style == "braids":
        rect(img, 4, hy + 1, 8, 4, hair)
        rect(img, 3, 8 + bob, 2, 7, hair)
        rect(img, 11, 8 + bob, 2, 7, hair)
        px(img, 3, 14 + bob, accent)
        px(img, 12, 14 + bob, accent)
    elif style == "ponytail":
        rect(img, 4, hy + 1, 8, 4, hair)
        rect(img, 11, 8 + bob, 3, 8, hair)
        px(img, 12, 8 + bob, lighter(hair, 20))
    elif style == "curls":
        rect(img, 3, hy + 1, 10, 5, hair)
        px(img, 3, 9 + bob, hair)
        px(img, 12, 9 + bob, hair)
        px(img, 4, hy, hair)
        px(img, 11, hy, hair)
    elif style == "fluffy":
        rect(img, 3, hy, 10, 5, hair)
        px(img, 4, hy - 1, hair)
        px(img, 11, hy - 1, hair)
        px(img, 8, hy - 1, lighter(hair, 18))
    else:
        rect(img, 4, hy + 1, 8, 4, hair)
        rect(img, 3, 7 + bob, 2, 5, hair)
        rect(img, 11, 7 + bob, 2, 5, hair)
    # face
    if facing == "N":
        rect(img, 4, 6 + bob, 8, 7, hair)
        rect(img, 5, 7 + bob, 6, 2, lighter(hair, 16))
    else:
        eye_y = 10 + bob
        if blink:
            rect(img, 6, eye_y, 2, 1, INK)
            rect(img, 9, eye_y, 2, 1, INK)
        else:
            px(img, 6, eye_y, INK)
            px(img, 10, eye_y, INK)
            px(img, 6, eye_y - 1, CREAM)
            if facing == "E":
                px(img, 11, eye_y, INK)
                rect(img, 4, 7 + bob, 3, 6, hair)
            if facing == "W":
                px(img, 5, eye_y, INK)
                rect(img, 9, 7 + bob, 3, 6, hair)
        if glasses:
            outline_rect(img, 5, eye_y - 1, 3, 3, (80, 90, 110, 40), (70, 70, 84, 220))
            outline_rect(img, 9, eye_y - 1, 3, 3, (80, 90, 110, 40), (70, 70, 84, 220))
        px(img, 8, 13 + bob, (180, 90, 80, 255))
        px(img, 7, 12 + bob, darker(skin, 12))
    if teacher:
        rect(img, 4, 16 + bob, 8, 2, accent)
        rect(img, 7, 18 + bob, 2, 5, darker(accent, 20))
    return img


def build_tiles():
    sheet = new(256, 128)
    makers = [
        tile_plank(0), tile_plank(1), tile_plank(2), tile_plank(3),
        tile_hall(0), tile_hall(1), tile_wall(), tile_wainscot(),
        tile_window(), tile_board_wall(), tile_poster(0), tile_poster(1),
        tile_poster(2), tile_clock(), tile_rug().crop((0, 0, 16, 16)), tile_rug().crop((16, 0, 32, 16)),
    ]
    for i, t in enumerate(makers):
        blit(sheet, t, (i % 16) * 16, (i // 16) * 16)
    sheet.save(os.path.join(OUT, "tiles.png"))

    props = new(128, 96)
    for i, lk in enumerate(tile_locker(i) for i in range(4)):
        blit(props, lk, i * 16, 0)
    door = new(16, 32)
    shade_block(door, 2, 0, 12, 32, WOOD_L, WOOD_H, WOOD_D)
    rect(door, 4, 3, 8, 10, WOOD)
    rect(door, 4, 16, 8, 12, WOOD)
    rect(door, 11, 16, 2, 2, GOLD)
    blit(props, door, 64, 0)
    bell = new(16, 16)
    rect(bell, 2, 1, 12, 3, WOOD_D)
    shade_block(bell, 4, 5, 8, 8, GOLD, (255, 233, 160, 255), (196, 146, 42, 255))
    px(bell, 8, 13, WOOD_D)
    blit(props, bell, 80, 0)
    notice = new(16, 16)
    outline_rect(notice, 1, 1, 14, 14, (196, 146, 90, 255))
    rect(notice, 3, 4, 10, 2, CREAM)
    rect(notice, 3, 8, 8, 1, WOOD_D)
    blit(props, notice, 96, 0)
    trophy = new(16, 24)
    shade_block(trophy, 1, 2, 14, 20, WOOD, WOOD_L, WOOD_D)
    shade_block(trophy, 5, 6, 6, 8, GOLD, (255, 233, 160, 255), (196, 146, 42, 255))
    blit(props, trophy, 0, 32)
    props.save(os.path.join(OUT, "props.png"))


def build_furniture():
    facings = ["N", "E", "S", "W"]
    types = ["desk", "whiteboard", "bookshelf", "plant", "espresso", "fan", "divider", "bench"]
    sheet = new(16 * 4, 24 * 8)
    for row, typ in enumerate(types):
        for col, facing in enumerate(facings):
            blit(sheet, FURN_DRAW[typ](facing), col * 16, row * 24)
    sheet.save(os.path.join(OUT, "furniture.png"))


STUDENTS = [
    ("Maya", (241, 194, 155, 255), (59, 36, 28, 255), (58, 139, 104, 255), (246, 216, 135, 255), "braids", True),
    ("Leo", (232, 179, 138, 255), (109, 63, 38, 255), (217, 155, 56, 255), (255, 240, 204, 255), "curls", False),
    ("Pip", (247, 207, 176, 255), (201, 83, 67, 255), (212, 102, 114, 255), (248, 230, 194, 255), "bob", False),
    ("Toby", (198, 136, 91, 255), (44, 30, 25, 255), (76, 127, 176, 255), (244, 198, 106, 255), "spiky", False),
    ("Milo", (243, 201, 164, 255), (72, 59, 92, 255), (129, 116, 176, 255), (214, 208, 240, 255), "fluffy", False),
    ("Zoe", (166, 107, 70, 255), (38, 26, 22, 255), (58, 155, 150, 255), (232, 93, 93, 255), "ponytail", False),
    ("Hana", (245, 207, 168, 255), (35, 32, 46, 255), (72, 102, 155, 255), (240, 124, 124, 255), "bob", True),
    ("Sam", (246, 200, 166, 255), (184, 90, 43, 255), (92, 140, 79, 255), (242, 221, 150, 255), "fluffy", False),
    ("Cleo", (145, 88, 56, 255), (46, 29, 20, 255), (194, 87, 122, 255), (245, 210, 122, 255), "curls", False),
    ("Ben", (236, 192, 154, 255), (201, 147, 66, 255), (217, 122, 65, 255), (255, 242, 209, 255), "spiky", False),
    ("Nora", (247, 213, 188, 255), (156, 120, 92, 255), (103, 153, 156, 255), (247, 229, 198, 255), "braids", False),
    ("Jax", (212, 154, 106, 255), (58, 34, 24, 255), (166, 77, 93, 255), (242, 207, 102, 255), "spiky", False),
]


def build_characters():
    facings = ["N", "E", "S", "W"]
    sheet = new(16 * 16, 32 * 14)
    people = STUDENTS + [
        ("Harper", (241, 194, 155, 255), (90, 50, 30, 255), (90, 70, 140, 255), (240, 200, 120, 255), "bob", True),
        ("Barnaby", (232, 179, 138, 255), (60, 40, 30, 255), (70, 110, 90, 255), (240, 200, 120, 255), "fluffy", True),
    ]
    for row, person in enumerate(people):
        _name, skin, hair, shirt, accent, style, glasses = person
        teacher = row >= 12
        col = 0
        for facing in facings:
            for frame, blink in ((0, False), (1, False), (2, False), (0, True)):
                spr = draw_person(skin, hair, shirt, accent, style, facing, frame, blink, teacher, glasses)
                blit(sheet, spr, col * 16, row * 32)
                col += 1
    sheet.save(os.path.join(OUT, "characters.png"))


def build_ui():
    sheet = new(128, 64)
    shade_block(sheet, 0, 0, 32, 32, PARCH, CREAM, WOOD_L)
    rect(sheet, 2, 2, 28, 2, WOOD)
    shade_block(sheet, 32, 0, 32, 16, WOOD_M, WOOD_H, WOOD_D)
    shade_block(sheet, 32, 16, 32, 16, (47, 138, 82, 255), (90, 180, 110, 255), (30, 90, 50, 255))
    icons = [GOLD, RED, GREEN, BLUE, (240, 208, 96, 255), LEAF, (216, 208, 196, 255), CREAM]
    for i, c in enumerate(icons):
        outline_rect(sheet, i * 10, 40, 8, 8, c)
    sheet.save(os.path.join(OUT, "ui.png"))


def title_cloud(img, x, y):
    rect(img, x + 4, y + 4, 28, 8, (236, 246, 252, 255))
    rect(img, x + 10, y, 16, 6, CREAM)
    rect(img, x, y + 6, 10, 6, CREAM)
    rect(img, x + 26, y + 6, 10, 6, (220, 236, 246, 255))
    px(img, x + 12, y + 2, (255, 255, 255, 255))
    px(img, x + 8, y + 9, (198, 220, 234, 255))


def title_tree(img, x, y):
    rect(img, x + 13, y + 28, 6, 22, WOOD_D)
    rect(img, x + 14, y + 28, 2, 22, WOOD)
    rect(img, x + 16, y + 30, 2, 18, WOOD_L)
    # canopy with light from the upper left and shade on the lower right
    rect(img, x + 2, y + 10, 28, 22, LEAF_D)
    rect(img, x + 4, y + 8, 24, 20, LEAF)
    rect(img, x + 8, y + 2, 16, 14, LEAF)
    rect(img, x + 6, y + 6, 12, 8, LEAF_H)
    rect(img, x + 18, y + 16, 10, 10, LEAF_D)
    px(img, x + 10, y + 8, (168, 214, 120, 255))
    px(img, x + 22, y + 22, (28, 72, 38, 255))
    rect(img, x + 8, y + 48, 16, 3, (46, 104, 52, 255))


def title_flower(img, x, y, petal):
    rect(img, x + 1, y + 3, 1, 4, LEAF_D)
    px(img, x, y + 1, petal)
    px(img, x + 2, y + 1, petal)
    px(img, x + 1, y, petal)
    px(img, x + 1, y + 2, GOLD)
    px(img, x, y + 6, LEAF)


def title_window(img, x, y):
    outline_rect(img, x, y, 22, 18, (92, 58, 32, 255))
    rect(img, x + 2, y + 2, 18, 14, SKY)
    rect(img, x + 2, y + 2, 18, 6, SKY_L)
    rect(img, x + 10, y + 2, 2, 14, WOOD_D)
    rect(img, x + 2, y + 8, 18, 2, WOOD_D)
    rect(img, x + 3, y + 3, 5, 2, CREAM)
    px(img, x + 4, y + 5, (255, 255, 255, 255))
    rect(img, x - 1, y + 18, 24, 2, (120, 72, 40, 255))
    rect(img, x, y + 18, 22, 1, WOOD_H)


def build_title():
    img = new(400, 240)
    # sky bands
    rect(img, 0, 0, 400, 92, (110, 186, 226, 255))
    rect(img, 0, 58, 400, 34, (156, 210, 234, 255))
    # clouds stay at the sides so the logo has a clear sky lane
    title_cloud(img, 18, 18)
    title_cloud(img, 338, 22)
    title_cloud(img, 52, 40)
    title_cloud(img, 312, 44)

    # lawn
    rect(img, 0, 92, 400, 148, (78, 142, 68, 255))
    rect(img, 0, 92, 400, 6, (118, 176, 86, 255))
    for i in range(70):
        gx = (i * 37 + 11) % 400
        gy = 104 + (i * 19) % 128
        px(img, gx, gy, (62, 122, 56, 255) if i % 2 == 0 else (132, 186, 96, 255))

    # path from the door toward the foreground
    rect(img, 178, 128, 44, 112, (168, 132, 78, 255))
    rect(img, 182, 128, 36, 112, (206, 172, 112, 255))
    rect(img, 186, 128, 8, 112, (222, 192, 132, 255))
    for y in range(136, 236, 10):
        rect(img, 184, y, 32, 1, (176, 140, 86, 255))
        px(img, 190, y + 3, (236, 210, 154, 255))
        px(img, 208, y + 6, (150, 114, 66, 255))

    title_tree(img, 16, 78)
    title_tree(img, 352, 80)
    title_tree(img, 58, 96)
    title_tree(img, 318, 98)

    for fx, fy, petal in (
        (96, 150, RED), (112, 168, GOLD), (128, 188, (232, 120, 150, 255)),
        (148, 156, CREAM), (250, 154, GOLD), (268, 172, RED),
        (286, 190, (232, 120, 150, 255)), (300, 158, CREAM),
        (108, 210, GOLD), (292, 214, RED), (70, 176, CREAM), (330, 178, GOLD),
    ):
        title_flower(img, fx, fy, petal)

    # shaded brick school
    rect(img, 92, 46, 216, 86, BRICK_D)
    rect(img, 94, 48, 212, 82, BRICK)
    for y in range(52, 126, 6):
        rect(img, 96, y, 208, 1, BRICK_D)
        ox = 96 if ((y // 6) % 2 == 0) else 104
        for x in range(ox, 302, 16):
            rect(img, x, y, 1, 6, BRICK_D)
            if x + 2 < 300:
                px(img, x + 3, y + 2, BRICK_H)
    # left light, right shade
    rect(img, 94, 48, 3, 82, BRICK_H)
    rect(img, 303, 48, 3, 82, BRICK_D)
    rect(img, 94, 126, 212, 4, BRICK_D)

    # roof trim and ridge
    rect(img, 84, 40, 232, 10, (120, 48, 40, 255))
    rect(img, 86, 38, 228, 6, (168, 72, 58, 255))
    rect(img, 86, 38, 228, 2, (214, 118, 92, 255))
    rect(img, 84, 48, 232, 2, (78, 32, 28, 255))
    rect(img, 188, 34, 24, 8, (120, 48, 40, 255))
    rect(img, 190, 32, 20, 8, GOLD)
    rect(img, 192, 33, 16, 2, (255, 233, 160, 255))

    for wx in (112, 146, 232, 266):
        title_window(img, wx, 62)

    # door with frame, panel, and knob; kept clear of the menu
    shade_block(img, 184, 86, 32, 44, WOOD, WOOD_L, WOOD_D)
    rect(img, 188, 90, 24, 16, WOOD_M)
    rect(img, 188, 108, 24, 18, WOOD_D)
    rect(img, 190, 92, 20, 2, WOOD_H)
    px(img, 208, 108, GOLD)
    rect(img, 180, 128, 40, 3, (150, 114, 66, 255))

    img.save(os.path.join(OUT, "title.png"))


def build_font():
    img = new(128, 60)
    ttf = os.path.join(OUT, "school-pixel.ttf")
    font = None
    if os.path.exists(ttf):
        try:
            font = ImageFont.truetype(ttf, 8)
        except OSError:
            font = None
    draw = ImageDraw.Draw(img)
    for i in range(96):
        ch = chr(32 + i)
        x = (i % 16) * 8
        y = (i // 16) * 10
        if font is not None:
            draw.text((x, y), ch, font=font, fill=(255, 255, 255, 255))
        else:
            # tiny fallback block letters
            if ch != " ":
                rect(img, x + 1, y + 1, 5, 7, (255, 255, 255, 255))
    img.save(os.path.join(OUT, "font.png"))


def write_wav(path, samples, rate=22050):
    with wave.open(path, "w") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        frames = b"".join(struct.pack("<h", max(-32767, min(32767, int(s * 32767)))) for s in samples)
        w.writeframes(frames)


def tone(freq, dur, vol=0.2, rate=22050, kind="sine"):
    n = int(rate * dur)
    out = []
    for i in range(n):
        t = i / rate
        env = min(1.0, i / 200) * max(0.0, 1.0 - i / n)
        if kind == "square":
            v = 1.0 if math.sin(2 * math.pi * freq * t) >= 0 else -1.0
        elif kind == "tri":
            v = 2 * abs(2 * ((t * freq) % 1) - 1) - 1
        else:
            v = math.sin(2 * math.pi * freq * t)
        out.append(v * vol * env)
    return out


def build_audio():
    audio = os.path.join(OUT, "audio")
    os.makedirs(audio, exist_ok=True)
    write_wav(os.path.join(audio, "bell.wav"), tone(880, 0.18, 0.22, kind="tri") + tone(1320, 0.16, 0.12) + tone(880, 0.18, 0.2, kind="tri") + tone(1320, 0.2, 0.1))
    write_wav(os.path.join(audio, "click.wav"), tone(660, 0.06, 0.15, kind="square"))
    write_wav(os.path.join(audio, "place.wav"), tone(420, 0.08, 0.16, kind="tri"))
    write_wav(os.path.join(audio, "dash.wav"), tone(240, 0.08, 0.12, kind="square") + tone(180, 0.06, 0.08))
    write_wav(os.path.join(audio, "quiz.wav"), tone(520, 0.1, 0.16) + tone(390, 0.12, 0.14))
    write_wav(os.path.join(audio, "success.wav"), tone(523, 0.08, 0.14) + tone(659, 0.08, 0.14) + tone(784, 0.12, 0.16))
    write_wav(os.path.join(audio, "fanfare.wav"), tone(392, 0.12, 0.16) + tone(523, 0.12, 0.16) + tone(659, 0.18, 0.18) + tone(784, 0.28, 0.2))
    notes = [262, 330, 392, 330, 294, 349, 392, 330]
    music = []
    for n in notes * 4:
        music.extend(tone(n, 0.28, 0.07, kind="tri"))
        music.extend(tone(n * 2, 0.28, 0.025))
    write_wav(os.path.join(audio, "music.wav"), music)


def main():
    build_tiles()
    build_furniture()
    build_characters()
    build_ui()
    build_title()
    build_font()
    build_audio()
    print("Wrote assets to", OUT)


if __name__ == "__main__":
    main()
