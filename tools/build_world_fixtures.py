#!/usr/bin/env python3
"""Builds act1-fixtures.png: the parts of a building that a single 32 px tile cannot show.

Wall tops, wide doors, one staircase instead of four, the homeroom chalkboard, soft shadows and the ragged edges where
grass meets a path. Pieces are cut from the shipped sheets where one fits, and drawn in the same palette where none does.

    python3 tools/build_world_fixtures.py

The regions here are repeated in Act1Fixtures.cs and, for the water tower, in PropSprites.cs.
Colours that are only partly see-through are saved premultiplied, because that is how SpriteBatch blends them.
"""

import random
from pathlib import Path

from PIL import Image, ImageDraw

CONTENT = Path(__file__).resolve().parent.parent / "src" / "SchoolRush" / "Content"
T = 32
INK = (42, 24, 16, 255)
WOOD_DARK, WOOD, WOOD_LIGHT = (74, 40, 20, 255), (122, 66, 32, 255), (168, 98, 48, 255)
STONE_DARK, STONE, STONE_LIGHT = (104, 88, 76, 255), (158, 138, 112, 255), (204, 184, 148, 255)

TILES = Image.open(CONTENT / "act1-tiles.png").convert("RGBA")
SCHOOL_TILES = Image.open(CONTENT / "tiles.png").convert("RGBA")
PROPS = Image.open(CONTENT / "act1-props.png").convert("RGBA")
FACINGS = Image.open(CONTENT / "act1-prop-facings.png").convert("RGBA")
SHEET = Image.new("RGBA", (512, 256), (0, 0, 0, 0))


def act1(col, row):
    return TILES.crop((col * T, row * T, col * T + T, row * T + T))


def shade(color, amount):
    return tuple(max(0, min(255, round(c * amount))) for c in color[:3]) + (color[3] if len(color) > 3 else 255,)


def canvas(w, h, fill=(0, 0, 0, 0)):
    image = Image.new("RGBA", (w, h), fill)
    return image, ImageDraw.Draw(image)


def box(draw, x, y, w, h, fill, outline=None):
    draw.rectangle((x, y, x + w - 1, y + h - 1), fill=fill, outline=outline)


def shadow():
    """A soft pool in four steps, black so that it needs no premultiplying."""
    image, _ = canvas(64, 32)
    for y in range(32):
        for x in range(64):
            d = ((x - 31.5) / 32) ** 2 + ((y - 15.5) / 16) ** 2
            alpha = 92 if d < 0.42 else 66 if d < 0.62 else 40 if d < 0.82 else 18 if d < 1 else 0
            image.putpixel((x, y), (0, 0, 0, alpha))
    return image


def row_colour(tile, y):
    pixels = [tile.getpixel((x, y)) for x in range(T)]
    return tuple(sum(p[i] for p in pixels) // T for i in range(3)) + (255,)


def wall_upper():
    """Plain plaster under a picture rail. The tile it comes from has a glow and a floor strip that repeat with it."""
    image, draw = canvas(T, T)
    plaster = act1(4, 1)
    for y in range(T):
        box(draw, 0, y, T, 1, row_colour(plaster, 4 + y * 8 // T))
    box(draw, 0, 0, T, 2, WOOD_DARK)
    box(draw, 0, 2, T, 2, WOOD)
    box(draw, 0, 4, T, 1, shade(row_colour(plaster, 4), 0.82))
    return image


def wall_lower():
    """The same plaster down to the panelling."""
    image, draw = canvas(T, T)
    plaster, panel = act1(4, 1), act1(5, 1)
    for y in range(14):
        box(draw, 0, y, T, 1, row_colour(plaster, 12))
    image.paste(panel.crop((0, 15, T, T)), (0, 15))
    box(draw, 0, 13, T, 1, WOOD_LIGHT)
    box(draw, 0, 14, T, 1, WOOD_DARK)
    return image


def cap_wood(base):
    """The top of a wall, seen from above."""
    rng = random.Random(7)
    image, draw = canvas(T, T, base)
    for _ in range(26):
        x, y = rng.randrange(T), rng.randrange(T)
        box(draw, x, y, min(rng.randrange(2, 7), T - x), 1, shade(base, rng.choice((0.9, 1.1))))
    return image


def cap_hedge():
    """Leaves only. The hedge tile's stone footing would repeat up a side wall like a flight of steps."""
    leaves = act1(14, 1).crop((0, 3, T, 19))
    image, _ = canvas(T, T)
    image.paste(leaves, (0, 0))
    image.paste(leaves.transpose(Image.Transpose.FLIP_TOP_BOTTOM), (0, 16))
    for y in range(T):
        for x in range(T):
            image.putpixel((x, y), tuple((a + b * 2) // 3 for a, b in zip(image.getpixel((x, y))[:3], (54, 66, 34))) + (255,))
    return image


def cap_stone():
    rng = random.Random(11)
    image, draw = canvas(T, T, (150, 146, 140, 255))
    for _ in range(40):
        image.putpixel((rng.randrange(T), rng.randrange(T)), rng.choice(((138, 134, 130, 255), (164, 160, 152, 255))))
    box(draw, 0, 0, T, 1, (122, 118, 114, 255))
    box(draw, 0, 0, 1, T, (122, 118, 114, 255))
    return image


def grass_fringe():
    """Blades that lean over the edge of a path, for the side with grass above it."""
    rng = random.Random(5)
    image, draw = canvas(T, 8)
    grass, dark = (117, 173, 92, 255), (92, 144, 74, 255)
    x = 0
    while x < T:
        w, h = rng.randrange(2, 5), rng.randrange(1, 6)
        box(draw, x, 0, min(w, T - x), h, grass)
        box(draw, x, h, min(w, T - x), 1, dark)
        x += w
    return image


def leaves(count, seed):
    """Loose leaves on nothing, cut from the litter tiles so that the grass shows between them."""
    rng = random.Random(seed)
    image, _ = canvas(T, T)
    colours = [(216, 122, 40), (232, 160, 58), (190, 88, 34), (242, 186, 84), (158, 74, 32)]
    for _ in range(count):
        x, y = rng.randrange(1, T - 5), rng.randrange(1, T - 4)
        c = rng.choice(colours)
        for dx, dy, tone in ((0, 1, 0.86), (1, 0, 1.0), (1, 1, 1.0), (2, 0, 1.12), (2, 1, 1.0), (1, 2, 0.8), (3, 1, 0.7)):
            image.putpixel((x + dx, y + dy), shade(c + (255,), tone))
    return image


def chalkboard():
    image, draw = canvas(98, 44)
    box(draw, 0, 0, 98, 40, WOOD, INK)
    box(draw, 1, 1, 96, 1, WOOD_LIGHT)
    box(draw, 4, 4, 90, 31, (30, 62, 46, 255), INK)
    rng = random.Random(2)
    for _ in range(60):
        x, y = rng.randrange(6, 90), rng.randrange(6, 32)
        box(draw, x, y, rng.randrange(2, 5), 1, (38, 74, 56, 255))
    chalk, faint = (226, 232, 214, 255), (150, 176, 152, 255)
    for y, runs in ((9, ((9, 4), (15, 7), (24, 3), (29, 8))), (15, ((9, 9), (20, 5), (27, 4))), (21, ((9, 3), (14, 10), (26, 6)))):
        for x, w in runs:
            box(draw, x, y, w, 1, chalk)
            box(draw, x, y + 2, max(1, w - 2), 1, faint)
    draw.line((52, 29, 52, 9), fill=chalk)
    draw.line((52, 29, 84, 29), fill=chalk)
    draw.line((53, 27, 62, 22, 70, 24, 82, 11), fill=(240, 196, 96, 255))
    box(draw, 2, 40, 94, 3, WOOD_LIGHT, INK)
    for x, c in ((20, chalk), (26, (240, 196, 96, 255)), (70, (206, 92, 72, 255))):
        box(draw, x, 39, 4, 1, c)
    return image


def clock():
    """The wall clock without the square of wall it was painted on."""
    source = SCHOOL_TILES.crop((13 * T, 0, 14 * T, T))
    image, _ = canvas(T, T)
    for y in range(T):
        for x in range(T):
            if (x - 14.6) ** 2 + (y - 15.4) ** 2 <= 12.9 ** 2:
                image.putpixel((x, y), source.getpixel((x, y)))
            elif (x - 14.6) ** 2 + (y - 15.4) ** 2 <= 13.9 ** 2:
                image.putpixel((x, y), INK)
    return image


def door_leaf():
    """The brown door without the little broom that hangs on the janitor's."""
    leaf = FACINGS.crop((396 + 3, 124 + 4, 396 + 33, 124 + 61))
    for y in range(38, 54):
        for x in range(1, 13):
            leaf.putpixel((x, y), leaf.getpixel((25 - x + 1, y)))
    return leaf


def double_door():
    """The school's front doors, in a stone surround with a lintel."""
    image, draw = canvas(76, 62)
    box(draw, 0, 0, 76, 62, STONE, INK)
    box(draw, 1, 1, 74, 2, STONE_LIGHT)
    for y in range(7, 61, 9):
        box(draw, 1, y, 6, 1, STONE_DARK)
        box(draw, 69, y, 6, 1, STONE_DARK)
    leaf = door_leaf()
    box(draw, 7, 5, 62, 57, INK)
    image.alpha_composite(leaf, (8, 5))
    image.alpha_composite(leaf.transpose(Image.Transpose.FLIP_LEFT_RIGHT), (38, 5))
    box(draw, 37, 5, 2, 57, INK)
    for x in (33, 41):
        box(draw, x, 33, 2, 6, (246, 212, 118, 255))
    return image


def inside_exit():
    """The way out of a room whose front wall we look over: the gap in the wall, the sill, and daylight on the floor."""
    image, draw = canvas(96, 32)
    box(draw, 0, 0, 96, 32, WOOD_DARK)
    box(draw, 6, 0, 84, 32, (196, 170, 128, 255))
    for y in range(32):
        box(draw, 6, y, 84, 1, shade((236, 214, 164, 255), 0.84 + y * 0.005))
    for x in (6, 34, 62, 89):
        box(draw, x, 0, 1, 32, shade((236, 214, 164, 255), 0.7))
    for x in (0, 90):
        box(draw, x, 0, 6, 32, WOOD, INK)
        box(draw, x + 1, 1, 1, 30, WOOD_LIGHT)
    return image


def stairs_up():
    """One flight, wide enough for the two tiles that lead up it, going through the back wall."""
    w, h, step = 64, 92, 8
    image, draw = canvas(w, h, INK)
    rng = random.Random(4)
    for y in range(h - step, 4, -step):
        light = 0.5 + 0.55 * min(1, y / (h * 0.8))
        box(draw, 6, y, w - 12, 5, shade((186, 116, 60, 255), light))
        box(draw, 6, y, w - 12, 1, shade((232, 170, 96, 255), light))
        for _ in range(4):
            box(draw, rng.randrange(7, 48), y + rng.randrange(1, 5), rng.randrange(3, 9), 1, shade((160, 94, 46, 255), light))
        box(draw, 6, y + 5, w - 12, 3, shade((86, 48, 26, 255), light))
    for x in (0, w - 6):
        box(draw, x, 0, 6, h, WOOD, INK)
        box(draw, x + 1, 0, 1, h, WOOD_LIGHT)
    box(draw, 0, 0, w, 5, WOOD, INK)
    box(draw, 1, 1, w - 2, 1, WOOD_LIGHT)
    for x in (0, w - 7):
        box(draw, x, h - 14, 7, 14, WOOD_LIGHT, INK)
    return image


def stairs_down():
    """An open stairwell in the roof. People come up it from the west, so the steps drop away that way."""
    image, draw = canvas(64, 64, (122, 118, 116, 255))
    box(draw, 0, 0, 64, 64, (150, 146, 140, 255), INK)
    box(draw, 1, 1, 62, 1, (184, 180, 170, 255))
    box(draw, 0, 5, 60, 54, INK)
    steps = 8
    for i in range(steps):
        light = 0.2 + 0.8 * ((i + 1) / steps) ** 1.2
        x = 1 + i * 7
        box(draw, x, 6, 7, 52, shade((146, 118, 88, 255), light))
        box(draw, x + 5, 6, 2, 52, shade((206, 172, 124, 255), light))
        box(draw, x, 6, 7, 4, shade((60, 46, 38, 255), light))
    return image


def bunting():
    """The flags without the dirt they were painted on."""
    source = act1(6, 2)
    image, draw = canvas(T, 22)
    for y in range(18):
        for x in range(T):
            r, g, b, _ = source.getpixel((x, y))
            dirt = r > 190 and 120 < g < 178 and 50 < b < 100
            if not dirt:
                image.putpixel((x, y), (r, g, b, 255))
    return image


def mirror_wall():
    """One length of the mirror maze: a lit mirror on the side facing us, 34 px tall."""
    image, draw = canvas(T, 34)
    gold, gold_light = (176, 116, 46, 255), (232, 178, 84, 255)
    box(draw, 0, 0, T, 34, gold, INK)
    box(draw, 1, 1, T - 2, 1, gold_light)
    box(draw, 3, 4, 26, 25, INK)
    for y in range(23):
        for x in range(24):
            band = (x + y * 2 // 3) % 24
            c = (232, 232, 204, 255) if band < 4 else (190, 194, 170, 255) if band < 9 else (150, 152, 150, 255) if y < 14 else (132, 130, 138, 255)
            image.putpixel((x + 4, y + 5), c)
    for x in range(3, T, 5):
        box(draw, x, 2, 2, 1, (255, 240, 190, 255))
        box(draw, x, 30, 2, 1, (255, 240, 190, 255))
    return image


def mirror_top():
    """The painted boards along the top of the maze."""
    image, draw = canvas(T, T)
    for i in range(4):
        box(draw, i * 8, 0, 8, T, (184, 66, 50, 255) if i % 2 == 0 else (238, 214, 164, 255))
        box(draw, i * 8, 0, 1, T, (134, 46, 36, 255))
    return image


def water_tower():
    """The old platform with the tank it was built to hold."""
    base = PROPS.crop((326, 64, 326 + 83, 64 + 96))
    lift = 40
    image, draw = canvas(83, 96 + lift)
    image.alpha_composite(base, (0, lift))
    left, right, top, bottom = 14, 68, 17, 54
    for x in range(left, right + 1):
        across = (x - left) / (right - left)
        light = 0.62 + 0.62 * (1 - abs(across - 0.34) * 1.5)
        curve = round(4 * (1 - (2 * across - 1) ** 2))
        stave = shade(WOOD_LIGHT, max(0.5, light) * (0.8 if (x - left) % 6 == 0 else 1))
        draw.line((x, top, x, bottom + curve), fill=stave)
        image.putpixel((x, bottom + curve), INK)
        for hoop in (24, 38, 50):
            draw.line((x, hoop + curve, x, hoop + 1 + curve), fill=shade((112, 112, 118, 255), max(0.55, light)))
    draw.line((left, top, left, bottom), fill=INK)
    draw.line((right, top, right, bottom), fill=INK)
    for y in range(0, 19):
        half = 3 + round(28 * y / 18)
        for x in range(41 - half, 42 + half):
            across = (x - (41 - half)) / (2 * half)
            tone = 1.14 - 0.6 * across
            image.putpixel((x, y), INK if x in (41 - half, 41 + half) or y in (0, 18) else shade((132, 74, 44, 255), tone * (0.88 if y % 5 == 4 else 1)))
    return image


# name: (x, y, art). The order is the order on the sheet.
REGIONS = {
    "Shadow": (0, 0, shadow),
    "WallUpper": (64, 0, wall_upper),
    "WallLower": (96, 0, wall_lower),
    "CapWood": (128, 0, lambda: cap_wood((94, 56, 32, 255))),
    "CapShed": (160, 0, lambda: cap_wood((66, 56, 52, 255))),
    "CapHedge": (192, 0, cap_hedge),
    "CapStone": (224, 0, cap_stone),
    "LeavesThick": (256, 0, lambda: leaves(40, 1)),
    "LeavesThin": (288, 0, lambda: leaves(16, 2)),
    "LeavesStray": (320, 0, lambda: leaves(4, 9)),
    "MirrorTop": (352, 0, mirror_top),
    "MirrorWall": (384, 0, mirror_wall),
    "Clock": (416, 0, clock),
    "Bunting": (448, 0, bunting),
    "GrassFringe": (480, 0, grass_fringe),
    "Chalkboard": (0, 40, chalkboard),
    "DoubleDoor": (100, 40, double_door),
    "InsideExit": (180, 40, inside_exit),
    "StairsUp": (280, 40, stairs_up),
    "StairsDown": (348, 40, stairs_down),
    "WaterTower": (420, 40, water_tower),
}


def main():
    taken = []
    for name, (x, y, draw) in REGIONS.items():
        art = draw()
        area = (x, y, x + art.width, y + art.height)
        assert area[2] <= SHEET.width and area[3] <= SHEET.height, f"{name} is off the sheet"
        assert not any(area[0] < b[2] and b[0] < area[2] and area[1] < b[3] and b[1] < area[3] for b in taken), f"{name} overlaps another region"
        taken.append(area)
        SHEET.paste(art, (x, y))
        print(f"{name}: new({x}, {y}, {art.width}, {art.height})")
    SHEET.save(CONTENT / "act1-fixtures.png", optimize=True)


if __name__ == "__main__":
    main()
