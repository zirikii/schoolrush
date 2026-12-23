#!/usr/bin/env python3
"""Generate School Rush 16x16 pixel-art atlases, bitmap font, and WAV audio."""
from __future__ import annotations

import math
import os
import struct
import sys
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
    tones = [
        (198, 138, 78, 255),
        (186, 124, 68, 255),
        (208, 148, 86, 255),
        (176, 116, 62, 255),
    ]
    base = tones[variant % 4]
    rect(img, 0, 0, 16, 16, base)
    # horizontal boards with a dark seam and a lit top edge
    for y in (0, 5, 10, 15):
        rect(img, 0, y, 16, 1, darker(base, 36))
    for y in (1, 6, 11):
        rect(img, 0, y, 16, 1, lighter(base, 18))
    # staggered end joints
    joints = (3 + variant * 3, 11 - variant, 6 + variant * 2, 14)
    for i, y in enumerate((2, 7, 12)):
        jx = joints[i] % 16
        rect(img, jx, y, 1, 3, darker(base, 28))
        px(img, (jx + 1) % 16, y + 1, lighter(base, 10))
    # grain and a knot
    for x in range(1, 15, 3):
        px(img, (x + variant) % 16, 3, darker(base, 16))
        px(img, (x + 2 + variant) % 16, 8, lighter(base, 12))
        px(img, (x + variant * 2) % 16, 13, darker(base, 12))
    kx, ky = 4 + variant * 2, 7 + (variant % 2)
    px(img, kx, ky, darker(base, 40))
    px(img, kx + 1, ky, darker(base, 22))
    px(img, kx, ky + 1, darker(base, 18))
    return img


def tile_hall(variant: int) -> Image.Image:
    img = new(16, 16)
    a = (214, 196, 164, 255) if variant % 2 == 0 else (196, 176, 142, 255)
    b = (196, 176, 142, 255) if variant % 2 == 0 else (214, 196, 164, 255)
    rect(img, 0, 0, 16, 16, (150, 124, 92, 255))
    rect(img, 1, 1, 6, 6, a)
    rect(img, 9, 1, 6, 6, b)
    rect(img, 1, 9, 6, 6, b)
    rect(img, 9, 9, 6, 6, a)
    rect(img, 1, 1, 6, 1, lighter(a, 16))
    rect(img, 9, 9, 6, 1, lighter(a, 16))
    px(img, 3, 3, lighter(a, 22))
    px(img, 12, 12, darker(b, 16))
    return img


def tile_wall() -> Image.Image:
    img = new(16, 16)
    paper = (232, 206, 164, 255)
    rect(img, 0, 0, 16, 16, paper)
    for y in range(0, 16, 4):
        for x in range(0, 16, 4):
            px(img, x + 1, y + 1, (214, 176, 128, 255))
            px(img, x + 2, y + 2, (244, 222, 184, 255))
    rect(img, 0, 0, 16, 1, (248, 230, 196, 255))
    rect(img, 0, 15, 16, 1, (196, 156, 112, 255))
    return img


def tile_wainscot() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WAIN)
    rect(img, 0, 0, 16, 2, WAIN_H)
    rect(img, 0, 13, 16, 3, WAIN_D)
    rect(img, 1, 3, 14, 9, (168, 104, 52, 255))
    rect(img, 2, 4, 12, 1, WAIN_H)
    rect(img, 2, 10, 12, 1, WAIN_D)
    rect(img, 7, 4, 1, 7, WAIN_D)
    px(img, 4, 6, WAIN_H)
    return img


def tile_window() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, (232, 206, 164, 255))
    # curtains
    rect(img, 0, 0, 3, 16, (168, 72, 64, 255))
    rect(img, 13, 0, 3, 16, (148, 58, 52, 255))
    rect(img, 1, 1, 1, 14, (204, 108, 92, 255))
    rect(img, 14, 1, 1, 14, (120, 46, 42, 255))
    outline_rect(img, 3, 1, 10, 13, SKY)
    rect(img, 4, 2, 8, 5, SKY_L)
    rect(img, 7, 2, 2, 11, WOOD_D)
    rect(img, 4, 7, 8, 1, WOOD_D)
    rect(img, 3, 13, 10, 2, WOOD)
    px(img, 5, 3, CREAM)
    px(img, 6, 4, (255, 255, 255, 255))
    return img


def tile_board_wall() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, (232, 206, 164, 255))
    outline_rect(img, 0, 1, 16, 13, (36, 78, 58, 255), WOOD_D)
    rect(img, 1, 2, 14, 1, (78, 128, 96, 255))
    rect(img, 2, 5, 8, 1, CREAM)
    rect(img, 2, 8, 10, 1, GOLD)
    rect(img, 2, 11, 6, 1, (126, 200, 224, 255))
    px(img, 12, 6, (232, 120, 110, 255))
    px(img, 13, 7, (232, 120, 110, 255))
    rect(img, 1, 13, 14, 2, WOOD)
    return img


def tile_poster(kind: int) -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, (232, 206, 164, 255))
    colors = [RED, BLUE, (212, 160, 74, 255)]
    outline_rect(img, 3, 1, 10, 13, colors[kind % 3], WOOD_D)
    rect(img, 5, 4, 6, 1, CREAM)
    rect(img, 5, 7, 4, 1, CREAM)
    px(img, 8, 10, GOLD)
    px(img, 4, 2, CREAM)
    return img


def tile_clock() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, (232, 206, 164, 255))
    outline_rect(img, 3, 2, 10, 10, CREAM, WOOD_D)
    rect(img, 4, 3, 8, 1, (255, 255, 255, 255))
    px(img, 8, 7, INK)
    rect(img, 8, 4, 1, 3, INK)
    rect(img, 8, 7, 3, 1, INK)
    px(img, 8, 2, WOOD_D)
    return img


def tile_locker(kind: int) -> Image.Image:
    img = new(16, 24)
    colors = [RED, BLUE, GREEN, (200, 144, 56, 255)]
    his = [(224, 112, 96, 255), (90, 144, 188, 255), (90, 154, 108, 255), (232, 184, 88, 255)]
    c, h = colors[kind % 4], his[kind % 4]
    shade_block(img, 1, 0, 14, 23, c, h, darker(c, 36))
    rect(img, 3, 3, 10, 1, h)
    rect(img, 3, 8, 10, 1, darker(c, 22))
    rect(img, 3, 16, 10, 1, darker(c, 22))
    rect(img, 11, 11, 2, 3, GOLD)
    px(img, 12, 12, (255, 233, 160, 255))
    rect(img, 2, 22, 12, 1, darker(c, 40))
    return img


def tile_rug() -> Image.Image:
    img = new(32, 16)
    outline_rect(img, 0, 1, 32, 14, (140, 52, 52, 255), (90, 36, 32, 255))
    rect(img, 2, 3, 28, 10, (188, 84, 72, 255))
    rect(img, 4, 5, 24, 6, (156, 64, 64, 255))
    rect(img, 8, 6, 16, 4, GOLD)
    rect(img, 10, 7, 12, 2, (255, 220, 120, 255))
    px(img, 16, 8, CREAM)
    return img


def furniture_desk(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 2, 21, 12, 2, (42, 24, 16, 90))
    # chair sits behind or in front depending on facing
    chair_y = 1 if facing == "S" else 15 if facing == "N" else 8
    shade_block(img, 5, chair_y, 6, 7, (150, 92, 48, 255), WOOD_L, WOOD_D)
    rect(img, 6, chair_y + 1, 4, 2, WOOD_H)
    rect(img, 6, chair_y + 5, 1, 2, WOOD_D)
    rect(img, 9, chair_y + 5, 1, 2, WOOD_D)
    # desk top and front face
    rect(img, 1, 8, 14, 5, (214, 156, 86, 255))
    rect(img, 1, 8, 14, 1, (240, 196, 120, 255))
    rect(img, 1, 12, 14, 1, (168, 108, 56, 255))
    rect(img, 1, 13, 14, 5, (150, 92, 48, 255))
    rect(img, 2, 14, 12, 1, (176, 112, 58, 255))
    rect(img, 2, 18, 2, 3, WOOD_D)
    rect(img, 12, 18, 2, 3, WOOD_D)
    # paper, pencil, ink
    rect(img, 3, 9, 5, 3, CREAM)
    px(img, 4, 10, (180, 180, 190, 255))
    rect(img, 9, 10, 4, 1, (90, 70, 40, 255))
    px(img, 12, 9, BLUE)
    if facing == "E":
        rect(img, 13, 9, 2, 6, WOOD_H)
    elif facing == "W":
        rect(img, 1, 9, 2, 6, WOOD_H)
    return img


def furniture_board(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 2, 21, 12, 2, (42, 24, 16, 90))
    shade_block(img, 1, 1, 14, 17, (36, 78, 58, 255), (62, 112, 82, 255), WOOD_D)
    rect(img, 2, 2, 12, 1, (78, 128, 96, 255))
    # doodles
    rect(img, 3, 5, 7, 1, CREAM)
    rect(img, 3, 8, 9, 1, GOLD)
    rect(img, 3, 11, 5, 1, (126, 200, 224, 255))
    px(img, 11, 6, (232, 120, 110, 255))
    px(img, 12, 7, (232, 120, 110, 255))
    px(img, 10, 12, CREAM)
    rect(img, 2, 16, 12, 2, WOOD)
    rect(img, 3, 16, 3, 1, CREAM)
    rect(img, 8, 16, 2, 1, GOLD)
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
    rect(img, 2, 3, 12, 1, WOOD_H)
    books = [RED, BLUE, GOLD, GREEN, (122, 80, 136, 255), (90, 144, 188, 255), (196, 96, 72, 255)]
    for i, c in enumerate(books):
        x = 3 + (i % 6)
        h = 5 + (i % 3)
        rect(img, x, 5 + (i // 6) * 8, 1, h, c)
        px(img, x, 5 + (i // 6) * 8, lighter(c, 30))
    rect(img, 3, 12, 10, 1, WOOD_D)
    for i, c in enumerate(books[:5]):
        rect(img, 3 + i * 2, 14, 2, 5, c)
        px(img, 3 + i * 2, 14, lighter(c, 24))
    if facing in ("E", "W"):
        rect(img, 2, 3, 1, 16, WOOD_H)
    return img


def furniture_plant() -> Image.Image:
    img = new(16, 24)
    rect(img, 3, 21, 10, 2, (42, 24, 16, 90))
    shade_block(img, 4, 15, 8, 6, (176, 92, 52, 255), (214, 128, 74, 255), (120, 60, 32, 255))
    rect(img, 5, 15, 6, 1, (224, 148, 88, 255))
    rect(img, 7, 9, 2, 7, LEAF_D)
    rect(img, 2, 6, 6, 5, LEAF)
    rect(img, 8, 4, 6, 6, LEAF_H)
    rect(img, 4, 2, 7, 5, LEAF)
    rect(img, 5, 3, 3, 2, LEAF_H)
    px(img, 10, 7, LEAF_D)
    px(img, 3, 8, (168, 214, 120, 255))
    px(img, 11, 5, LEAF_D)
    return img


def furniture_espresso(facing: str) -> Image.Image:
    img = new(16, 24)
    rect(img, 2, 21, 12, 2, (42, 24, 16, 90))
    rect(img, 1, 12, 14, 4, (214, 156, 86, 255))
    rect(img, 1, 12, 14, 1, WOOD_H)
    rect(img, 1, 16, 14, 5, WOOD)
    rect(img, 2, 20, 2, 2, WOOD_D)
    rect(img, 12, 20, 2, 2, WOOD_D)
    shade_block(img, 3, 4, 7, 8, (244, 239, 226, 255), CREAM, (216, 200, 176, 255))
    rect(img, 5, 6, 3, 3, (90, 50, 24, 255))
    rect(img, 11, 8, 3, 4, (224, 160, 80, 255))
    px(img, 12, 7, CREAM)
    px(img, 6, 2, (247, 239, 224, 255))
    px(img, 7, 1, (247, 239, 224, 180))
    if facing in ("E", "W"):
        rect(img, 2, 13, 12, 1, WOOD_H)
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
    rect(img, 1, 9, 14, 4, (214, 156, 86, 255))
    rect(img, 1, 9, 14, 1, WOOD_H)
    rect(img, 1, 13, 14, 4, (150, 92, 48, 255))
    rect(img, 2, 17, 2, 4, WOOD_D)
    rect(img, 12, 17, 2, 4, WOOD_D)
    rect(img, 3, 6, 4, 3, CREAM)
    rect(img, 9, 6, 4, 3, CREAM)
    if facing in ("E", "W"):
        rect(img, 2, 10, 12, 1, WOOD_H)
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


def outline_sprite(img, color=OUTL):
    src = img.copy()
    pxls = img.load()
    srcp = src.load()
    for y in range(img.height):
        for x in range(img.width):
            if srcp[x, y][3] != 0:
                continue
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < img.width and 0 <= ny < img.height and srcp[nx, ny][3] > 200:
                    pxls[x, y] = color
                    break
    return img


def draw_person(skin, hair, shirt, accent, style, facing, frame, blink, teacher=False, glasses=False, seated=False) -> Image.Image:
    img = new(16, 32)
    bob = 1 if frame % 2 == 1 and not blink else 0
    pants = (62, 48, 42, 255) if not teacher else (48, 42, 58, 255)
    shoe = (36, 24, 18, 255)
    skin_hi = lighter(skin, 18)
    skin_sh = darker(skin, 24)
    # legs / walk / sit
    if seated:
        rect(img, 4, 24, 3, 4, pants)
        rect(img, 9, 24, 3, 4, pants)
        rect(img, 3, 27, 4, 2, shoe)
        rect(img, 9, 27, 4, 2, shoe)
    elif frame == 1:
        rect(img, 4, 23 + bob, 3, 6, pants)
        rect(img, 9, 24 + bob, 3, 5, pants)
        rect(img, 4, 28, 3, 2, shoe)
        rect(img, 9, 28, 3, 2, shoe)
    elif frame == 2:
        rect(img, 4, 24 + bob, 3, 5, pants)
        rect(img, 9, 23 + bob, 3, 6, pants)
        rect(img, 4, 28, 3, 2, shoe)
        rect(img, 9, 28, 3, 2, shoe)
    else:
        rect(img, 5, 23 + bob, 2, 6, pants)
        rect(img, 9, 23 + bob, 2, 6, pants)
        rect(img, 5, 28, 2, 2, shoe)
        rect(img, 9, 28, 2, 2, shoe)
    # body with 3-tone cloth
    rect(img, 4, 15 + bob, 8, 9, shirt)
    rect(img, 4, 15 + bob, 8, 1, accent)
    rect(img, 4, 22 + bob, 8, 2, darker(shirt, 28))
    rect(img, 5, 16 + bob, 2, 5, lighter(shirt, 16))
    # arms
    arm = 1 if frame == 1 else 0
    rect(img, 2, 16 + bob + arm, 2, 6, skin)
    rect(img, 12, 16 + bob + (1 - arm), 2, 6, skin)
    px(img, 2, 21 + bob + arm, skin_sh)
    px(img, 13, 21 + bob + (1 - arm), skin_sh)
    # big head
    rect(img, 3, 5 + bob, 10, 10, skin)
    rect(img, 4, 5 + bob, 8, 1, skin_hi)
    rect(img, 3, 13 + bob, 10, 2, skin_sh)
    px(img, 3, 6 + bob, skin_hi)
    # hair
    hy = 3 + bob
    hair_hi = lighter(hair, 22)
    if style == "spiky":
        rect(img, 3, hy + 1, 10, 4, hair)
        px(img, 4, hy, hair)
        px(img, 7, hy - 1, hair)
        px(img, 10, hy, hair)
        px(img, 8, hy, hair_hi)
    elif style == "braids":
        rect(img, 3, hy + 1, 10, 4, hair)
        rect(img, 2, 7 + bob, 2, 8, hair)
        rect(img, 12, 7 + bob, 2, 8, hair)
        px(img, 2, 14 + bob, accent)
        px(img, 13, 14 + bob, accent)
        px(img, 6, hy + 1, hair_hi)
    elif style == "ponytail":
        rect(img, 3, hy + 1, 10, 4, hair)
        rect(img, 12, 7 + bob, 3, 8, hair)
        px(img, 13, 8 + bob, hair_hi)
    elif style == "curls":
        rect(img, 2, hy + 1, 12, 5, hair)
        px(img, 2, 8 + bob, hair)
        px(img, 13, 8 + bob, hair)
        px(img, 4, hy, hair)
        px(img, 11, hy, hair_hi)
    elif style == "fluffy":
        rect(img, 2, hy, 12, 5, hair)
        px(img, 3, hy - 1, hair)
        px(img, 12, hy - 1, hair)
        px(img, 7, hy, hair_hi)
    else:
        rect(img, 3, hy + 1, 10, 4, hair)
        rect(img, 2, 6 + bob, 2, 6, hair)
        rect(img, 12, 6 + bob, 2, 6, hair)
        px(img, 6, hy + 1, hair_hi)
    # face
    if facing == "N":
        rect(img, 3, 5 + bob, 10, 8, hair)
        rect(img, 4, 6 + bob, 8, 2, hair_hi)
    else:
        eye_y = 9 + bob
        if blink:
            rect(img, 5, eye_y, 2, 1, INK)
            rect(img, 9, eye_y, 2, 1, INK)
        else:
            rect(img, 5, eye_y, 2, 2, (255, 255, 255, 255))
            rect(img, 9, eye_y, 2, 2, (255, 255, 255, 255))
            px(img, 6, eye_y + 1, INK)
            px(img, 10, eye_y + 1, INK)
            if facing == "E":
                px(img, 11, eye_y + 1, INK)
                rect(img, 3, 6 + bob, 3, 7, hair)
            if facing == "W":
                px(img, 5, eye_y + 1, INK)
                rect(img, 10, 6 + bob, 3, 7, hair)
        if glasses:
            outline_rect(img, 4, eye_y - 1, 4, 4, (80, 90, 110, 30), (54, 48, 42, 230))
            outline_rect(img, 8, eye_y - 1, 4, 4, (80, 90, 110, 30), (54, 48, 42, 230))
        px(img, 8, 12 + bob, (176, 86, 78, 255))
        px(img, 6, 12 + bob, skin_sh)
    if teacher:
        rect(img, 4, 15 + bob, 8, 2, accent)
        rect(img, 7, 17 + bob, 2, 6, darker(accent, 18))
        px(img, 7, 17 + bob, lighter(accent, 20))
    outline_sprite(img)
    # soft oval shadow under the outlined body
    rect(img, 4, 30, 8, 1, (42, 24, 16, 80))
    rect(img, 5, 31, 6, 1, (42, 24, 16, 50))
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

    props = new(128, 160)
    for i, lk in enumerate(tile_locker(i) for i in range(4)):
        blit(props, lk, i * 16, 0)
    door = new(16, 32)
    shade_block(door, 1, 0, 14, 32, WOOD, WOOD_L, WOOD_D)
    rect(door, 3, 3, 10, 10, WOOD_M)
    rect(door, 3, 16, 10, 12, WOOD_D)
    rect(door, 4, 4, 8, 1, WOOD_H)
    rect(door, 11, 16, 2, 2, GOLD)
    blit(props, door, 64, 0)
    bell = new(16, 16)
    rect(bell, 2, 1, 12, 3, WOOD_D)
    shade_block(bell, 4, 5, 8, 8, GOLD, (255, 233, 160, 255), (196, 146, 42, 255))
    px(bell, 8, 13, WOOD_D)
    blit(props, bell, 80, 0)
    notice = new(16, 24)
    outline_rect(notice, 0, 0, 16, 22, (168, 112, 64, 255), WOOD_D)
    rect(notice, 2, 3, 12, 4, CREAM)
    rect(notice, 2, 9, 10, 2, (232, 196, 120, 255))
    rect(notice, 2, 13, 8, 2, (196, 80, 64, 255))
    px(notice, 4, 4, WOOD_D)
    blit(props, notice, 96, 0)
    trophy = new(32, 24)
    shade_block(trophy, 0, 0, 32, 24, WOOD, WOOD_L, WOOD_D)
    rect(trophy, 2, 2, 28, 16, (92, 58, 36, 255))
    rect(trophy, 3, 3, 26, 2, (140, 96, 56, 255))
    shade_block(trophy, 6, 6, 8, 10, GOLD, (255, 233, 160, 255), (196, 146, 42, 255))
    shade_block(trophy, 18, 8, 7, 8, (196, 196, 204, 255), CREAM, (120, 120, 130, 255))
    blit(props, trophy, 0, 32)
    globe = new(16, 24)
    rect(globe, 4, 21, 8, 2, (42, 24, 16, 90))
    rect(globe, 7, 16, 2, 5, WOOD_D)
    rect(globe, 5, 20, 6, 2, WOOD)
    outline_rect(globe, 3, 4, 10, 12, (70, 130, 176, 255), WOOD_D)
    rect(globe, 5, 7, 4, 3, LEAF)
    rect(globe, 8, 10, 3, 3, (90, 150, 80, 255))
    px(globe, 6, 6, SKY_L)
    blit(props, globe, 32, 32)
    lamp = new(16, 24)
    rect(lamp, 5, 21, 6, 2, (42, 24, 16, 90))
    rect(lamp, 7, 12, 2, 9, WOOD_D)
    rect(lamp, 5, 20, 6, 2, WOOD)
    shade_block(lamp, 3, 4, 10, 8, GOLD, (255, 236, 170, 255), (196, 146, 42, 255))
    blit(props, lamp, 48, 32)
    teacher = new(32, 24)
    rect(teacher, 2, 21, 28, 2, (42, 24, 16, 90))
    rect(teacher, 1, 8, 30, 6, (214, 156, 86, 255))
    rect(teacher, 1, 8, 30, 1, WOOD_H)
    rect(teacher, 1, 14, 30, 6, WOOD)
    rect(teacher, 3, 20, 3, 2, WOOD_D)
    rect(teacher, 26, 20, 3, 2, WOOD_D)
    rect(teacher, 4, 9, 8, 4, CREAM)
    rect(teacher, 14, 10, 6, 2, (90, 70, 40, 255))
    outline_rect(teacher, 23, 6, 5, 5, RED, (120, 40, 32, 255))
    px(teacher, 25, 5, LEAF_D)
    blit(props, teacher, 64, 32)
    hall_win = new(16, 32)
    rect(hall_win, 0, 0, 16, 32, (214, 188, 148, 255))
    outline_rect(hall_win, 2, 2, 12, 26, SKY, WOOD_D)
    rect(hall_win, 3, 3, 10, 10, SKY_L)
    rect(hall_win, 7, 3, 2, 24, WOOD_D)
    rect(hall_win, 3, 14, 10, 2, WOOD_D)
    px(hall_win, 4, 5, CREAM)
    blit(props, hall_win, 96, 32)
    cubby = new(32, 24)
    rect(cubby, 1, 21, 30, 2, (42, 24, 16, 90))
    shade_block(cubby, 0, 2, 32, 20, WOOD, WOOD_L, WOOD_D)
    for i, c in enumerate((RED, BLUE, GOLD, GREEN)):
        outline_rect(cubby, 2 + i * 7, 5, 6, 7, c, WOOD_D)
        outline_rect(cubby, 2 + i * 7, 13, 6, 6, lighter(c, 10), WOOD_D)
    blit(props, cubby, 0, 64)
    art = new(32, 24)
    rect(art, 2, 21, 28, 2, (42, 24, 16, 90))
    rect(art, 1, 8, 30, 5, (214, 156, 86, 255))
    rect(art, 1, 8, 30, 1, WOOD_H)
    rect(art, 1, 13, 30, 6, WOOD)
    rect(art, 3, 19, 3, 2, WOOD_D)
    rect(art, 26, 19, 3, 2, WOOD_D)
    rect(art, 4, 9, 8, 3, CREAM)
    px(art, 6, 10, RED)
    px(art, 8, 10, BLUE)
    rect(art, 16, 9, 6, 3, (232, 196, 120, 255))
    outline_rect(art, 24, 6, 5, 5, (90, 144, 188, 255), WOOD_D)
    blit(props, art, 32, 64)
    wallart = new(16, 16)
    rect(wallart, 0, 0, 16, 16, (232, 206, 164, 255))
    outline_rect(wallart, 2, 2, 12, 12, (90, 144, 188, 255), WOOD_D)
    rect(wallart, 4, 5, 8, 5, (126, 196, 232, 255))
    px(wallart, 6, 6, CREAM)
    blit(props, wallart, 64, 64)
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
    sheet = new(16 * 16, 32 * 28)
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
        for fi, facing in enumerate(facings):
            sit = draw_person(skin, hair, shirt, accent, style, facing, 0, False, teacher, glasses, seated=True)
            blit(sheet, sit, fi * 16, (14 + row) * 32)
            blink = draw_person(skin, hair, shirt, accent, style, facing, 0, True, teacher, glasses, seated=True)
            blit(sheet, blink, (4 + fi) * 16, (14 + row) * 32)
    sheet.save(os.path.join(OUT, "characters.png"))


def icon_energy() -> Image.Image:
    img = new(16, 16)
    outline_rect(img, 1, 1, 14, 14, (62, 42, 28, 255), OUTL)
    rect(img, 7, 3, 3, 6, GOLD)
    rect(img, 5, 7, 6, 3, GOLD)
    rect(img, 6, 9, 3, 4, (255, 233, 160, 255))
    return img


def icon_stress() -> Image.Image:
    img = new(16, 16)
    outline_rect(img, 1, 1, 14, 14, (62, 42, 28, 255), OUTL)
    rect(img, 4, 5, 8, 6, (196, 80, 64, 255))
    rect(img, 6, 3, 4, 2, (196, 80, 64, 255))
    px(img, 6, 7, CREAM)
    px(img, 9, 7, CREAM)
    rect(img, 6, 10, 4, 1, (120, 40, 32, 255))
    return img


def icon_gold() -> Image.Image:
    img = new(16, 16)
    outline_rect(img, 1, 1, 14, 14, (62, 42, 28, 255), OUTL)
    outline_rect(img, 3, 3, 10, 10, GOLD, (168, 112, 32, 255))
    rect(img, 6, 6, 4, 4, (255, 233, 160, 255))
    return img


def icon_prestige() -> Image.Image:
    img = new(16, 16)
    outline_rect(img, 1, 1, 14, 14, (62, 42, 28, 255), OUTL)
    rect(img, 7, 3, 2, 8, GOLD)
    rect(img, 4, 6, 8, 2, GOLD)
    px(img, 5, 4, GOLD)
    px(img, 10, 4, GOLD)
    px(img, 5, 10, GOLD)
    px(img, 10, 10, GOLD)
    return img


def build_ui():
    sheet = new(128, 64)
    shade_block(sheet, 0, 0, 32, 32, PARCH, CREAM, WOOD_L)
    rect(sheet, 2, 2, 28, 2, WOOD)
    shade_block(sheet, 32, 0, 32, 16, WOOD_M, WOOD_H, WOOD_D)
    shade_block(sheet, 32, 16, 32, 16, (47, 138, 82, 255), (90, 180, 110, 255), (30, 90, 50, 255))
    blit(sheet, icon_energy(), 0, 40)
    blit(sheet, icon_stress(), 16, 40)
    blit(sheet, icon_gold(), 32, 40)
    blit(sheet, icon_prestige(), 48, 40)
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
    # Title, font, and audio stay as they are unless a full rebuild is requested.
    if "--all" in sys.argv:
        build_title()
        build_font()
        build_audio()
    print("Wrote assets to", OUT)


if __name__ == "__main__":
    main()
