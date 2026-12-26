#!/usr/bin/env python3
"""Draws act1-crops.png: the six crops at every size, what comes off them, and their seed packets.

    python3 tools/build_crop_art.py

Every cell is 32 x 48. A crop has a row: seed, sprout, budding, ready, then its produce and its packet for the windows.
The last row holds the other things that go in the basket. CropArt.cs reads the same grid.
"""

import random

from cozy_art import *

CELL_W, CELL_H = 32, 48
GROUND = 44
SOIL_LIGHT, SOIL_DARK = (142, 94, 60, 255), (62, 36, 26, 255)
STEM = (96, 142, 66, 255)
FLOWER_WHITE, FLOWER_GOLD = (252, 248, 236, 255), (248, 196, 62, 255)


def dots(image, points, color):
    for x, y in points:
        put(image, x, y, color)


def leaf(image, x, y, dx, length, color, droop=0.0):
    """One leaf growing sideways from a stem: thick in the middle, lit along its top."""
    for i in range(length):
        at = i / max(1, length - 1)
        px = x + dx * i
        py = y - round(3 * at * (1 - droop) - droop * 4 * at * at)
        thick = 1 + (0.15 < at < 0.8) + (0.3 < at < 0.65)
        for t in range(thick):
            put(image, px, py + t, shade(color, 1.22 if t == 0 else 0.82 if t == thick - 1 and thick > 1 else 1.0))


def stem(image, x, top, bottom=GROUND, color=STEM):
    for y in range(top, bottom):
        put(image, x, y, color)
        put(image, x + 1, y, shade(color, 0.74))


def tuft(image, cx, base, spread, height, count, colors, seed):
    """A clump of upright blades fanning out from one root."""
    rng = random.Random(seed)
    for i in range(count):
        lean = (i / max(1, count - 1) - 0.5) * 2
        tall = round(height * (1 - 0.35 * lean * lean) * (0.86 + rng.random() * 0.2))
        color = colors[i % len(colors)]
        for h in range(tall):
            at = h / tall
            x = round(cx + lean * spread * at ** 1.4)
            wide = 2 if at < 0.72 else 1
            for w in range(wide):
                put(image, x + w, base - h, shade(color, (0.74 + 0.5 * at) * (1 if w == 0 else 0.82)))


def bush(image, cx, cy, rx, ry, seed, colors=(LEAF, LEAF_LIGHT, LEAF_DARK)):
    """A round, leafy bush, light on top and dark underneath."""
    rng = random.Random(seed)
    for y in range(cy - ry, cy + ry + 1):
        for x in range(cx - rx, cx + rx + 1):
            d = ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2
            if d > 1 - rng.random() * 0.22:
                continue
            lit = 1.2 - 0.62 * (y - cy + ry) / (2 * ry)
            put(image, x, y, shade(colors[(x // 3 + y // 2 * 2 + rng.randrange(2)) % len(colors)], lit))


def mound(image, seed):
    draw = ImageDraw.Draw(image)
    draw.ellipse((9, GROUND - 6, 22, GROUND + 1), fill=SOIL_LIGHT)
    draw.ellipse((9, GROUND - 3, 22, GROUND + 1), fill=shade(SOIL_LIGHT, 0.8))
    rng = random.Random(seed)
    for _ in range(9):
        put(image, rng.randrange(10, 22), rng.randrange(GROUND - 4, GROUND + 1), SOIL_DARK)


def seeded(color, seed):
    """A tidy mound with a marker stick, painted the colour of what is under it."""
    image, draw = canvas(CELL_W, CELL_H)
    mound(image, seed)
    dots(image, ((13, GROUND - 4), (17, GROUND - 5), (19, GROUND - 3)), (238, 214, 162, 255))
    box(draw, 24, GROUND - 13, 2, 14, WOOD_PALE)
    box(draw, 22, GROUND - 15, 6, 7, INK)
    box(draw, 23, GROUND - 14, 4, 5, color)
    return image


def sprout(color, seed, tall=9):
    image, _ = canvas(CELL_W, CELL_H)
    mound(image, seed)
    stem(image, 15, GROUND - tall, GROUND - 3, color)
    leaf(image, 14, GROUND - tall + 1, -1, 6, color)
    leaf(image, 17, GROUND - tall, 1, 7, color)
    if tall > 9:
        leaf(image, 14, GROUND - tall + 5, -1, 5, shade(color, 0.86))
        leaf(image, 17, GROUND - tall + 4, 1, 5, shade(color, 0.86))
    return outlined(image)


def radish(stage):
    image, draw = canvas(CELL_W, CELL_H)
    ready = stage == 3
    if ready:
        draw.ellipse((9, GROUND - 9, 22, GROUND + 2), fill=(206, 50, 78, 255), outline=INK)
        draw.ellipse((11, GROUND - 8, 16, GROUND - 4), fill=(238, 112, 130, 255))
        box(draw, 12, GROUND, 8, 2, (246, 226, 220, 255))
        for x in (8, 11, 19, 22):
            put(image, x, GROUND + 1, SOIL_LIGHT)
    else:
        mound(image, 11)
        draw.ellipse((12, GROUND - 5, 19, GROUND), fill=(206, 62, 86, 255))
    base = GROUND - (9 if ready else 4)
    tuft(image, 15, base, 11 if ready else 8, 21 if ready else 13, 9 if ready else 7, ((96, 156, 66, 255), (132, 188, 84, 255), (74, 128, 58, 255)), 4)
    return outlined(image)


def sun_berry(stage):
    image, draw = canvas(CELL_W, CELL_H)
    ready = stage == 3
    box(draw, 15, GROUND - (32 if ready else 24), 2, 32 if ready else 24, WOOD)
    if ready:
        bush(image, 15, GROUND - 14, 12, 13, 21)
        berries = ((7, 16), (12, 20), (18, 22), (22, 15), (10, 10), (16, 13), (21, 9), (14, 5), (6, 21 - 14))
    else:
        bush(image, 15, GROUND - 9, 9, 9, 22)
        berries = ()
        for x, up in ((9, 11), (15, 15), (20, 9), (13, 6)):
            dots(image, ((x, GROUND - up), (x + 1, GROUND - up)), FLOWER_WHITE)
            put(image, x, GROUND - up + 1, FLOWER_GOLD)
    for x, up in berries:
        y = GROUND - up
        box(draw, x - 1, y - 1, 4, 4, (232, 96, 46, 255))
        dots(image, ((x - 1, y - 1), (x + 2, y - 1), (x - 1, y + 2), (x + 2, y + 2)), (148, 48, 34, 255))
        put(image, x, y - 1, (255, 206, 110, 255))
        put(image, x, y, (250, 158, 70, 255))
    return outlined(image)


def daisy(image, x, y, big):
    petals = ((-2, 0), (2, 0), (0, -2), (0, 2), (-1, -1), (1, -1), (-1, 1), (1, 1)) if big else ((-1, 0), (1, 0), (0, -1), (0, 1))
    for dx, dy in petals:
        put(image, x + dx, y + dy, FLOWER_WHITE if dy < 1 else (222, 216, 214, 255))
    for dx, dy in ((0, 0), (0, -1), (1, 0)) if big else ((0, 0),):
        put(image, x + dx, y + dy, FLOWER_GOLD)


def chamomile(stage):
    image, _ = canvas(CELL_W, CELL_H)
    ready = stage == 3
    heads = ((7, 20), (12, 26), (18, 23), (24, 19), (15, 17), (21, 28)) if ready else ((9, 13), (15, 17), (21, 12))
    green = (112, 158, 84, 255)
    for x, up in heads:
        for h in range(up):
            at = h / up
            put(image, round(15 + (x - 15) * at), GROUND - h, shade(green, 0.7 + 0.4 * at))
    tuft(image, 15, GROUND, 10 if ready else 7, 11 if ready else 8, 11, (green, (142, 188, 108, 255), (84, 126, 66, 255)), 6)
    for x, up in heads:
        if ready:
            daisy(image, x, GROUND - up, True)
        else:
            dots(image, ((x, GROUND - up), (x + 1, GROUND - up)), (226, 226, 188, 255))
            dots(image, ((x, GROUND - up + 1), (x + 1, GROUND - up + 1)), (156, 186, 108, 255))
    return outlined(image)


def pompom(image, x, y, r):
    for dy in range(-r, r + 1):
        for dx in range(-r, r + 1):
            if dx * dx + dy * dy > r * r + 1:
                continue
            tone = (252, 186, 56, 255) if (dx + dy) % 2 else (240, 142, 34, 255)
            put(image, x + dx, y + dy, shade(tone, 1.12 - 0.12 * (dy + r) / max(1, r)))
    put(image, x, y, (196, 92, 26, 255))


def marigold(stage):
    image, _ = canvas(CELL_W, CELL_H)
    ready = stage == 3
    green = (76, 122, 62, 255)
    heads = ((8, 18, 4), (22, 20, 4), (15, 27, 5)) if ready else ((10, 14, 1), (20, 15, 1), (15, 19, 2))
    for x, up, _ in heads:
        for h in range(up):
            put(image, round(15 + (x - 15) * h / up), GROUND - h, green)
    bush(image, 15, GROUND - 7, 11 if ready else 9, 7, 31, (green, (104, 154, 78, 255), (54, 92, 48, 255)))
    for x, up, r in heads:
        pompom(image, x, GROUND - up, r)
    return outlined(image)


def peppermint(stage):
    image, _ = canvas(CELL_W, CELL_H)
    ready = stage == 3
    mint, bright = (74, 158, 112, 255), (128, 206, 150, 255)
    stalks = ((15, 32), (7, 23), (23, 25)) if ready else ((15, 20), (9, 13), (21, 14))
    for x, up in stalks:
        stem(image, x, GROUND - up, GROUND, (132, 92, 104, 255))
        for i, h in enumerate(range(3, up, 5)):
            size = max(3, round((7 if ready else 5) * (1 - h / up * 0.45)))
            leaf(image, x - 1, GROUND - h, -1, size, mint if i % 2 else bright)
            leaf(image, x + 2, GROUND - h, 1, size, bright if i % 2 else mint)
        dots(image, ((x, GROUND - up - 1), (x + 1, GROUND - up - 1)), (232, 216, 244, 255) if ready else bright)
        if ready:
            dots(image, ((x, GROUND - up - 2), (x + 1, GROUND - up - 3)), (196, 164, 222, 255))
    return outlined(image)


def lavender(stage):
    image, _ = canvas(CELL_W, CELL_H)
    ready = stage == 3
    rng = random.Random(9)
    grey_green = (122, 152, 122, 255)
    stalks = ((5, 25), (9, 32), (13, 28), (17, 36), (21, 30), (25, 26)) if ready else ((9, 18), (15, 22), (21, 17))
    for x, up in stalks:
        for h in range(up):
            put(image, round(15 + (x - 15) * (h / up) ** 1.2), GROUND - h, shade(grey_green, 0.72 + 0.4 * h / up))
    tuft(image, 15, GROUND, 11 if ready else 8, 13 if ready else 9, 11, (grey_green, (152, 182, 144, 255), (92, 122, 98, 255)), 12)
    for x, up in stalks:
        length = 13 if ready else 6
        for h in range(length):
            y = GROUND - up + h
            wide = 1 if h < 2 else 2
            for dx in range(-1, wide):
                if ready:
                    tone = rng.choice(((150, 112, 214, 255), (178, 142, 236, 255), (120, 88, 184, 255)))
                else:
                    tone = rng.choice(((142, 142, 170, 255), (166, 150, 196, 255)))
                put(image, x + dx, y, tone)
        if ready:
            put(image, x, GROUND - up, (238, 226, 255, 255))
    return outlined(image)


def packet(color, draw_crop):
    """A paper packet with a window showing what is meant to come up."""
    image, draw = canvas(CELL_W, CELL_H)
    box(draw, 4, 12, 24, 32, PAPER, INK)
    box(draw, 5, 13, 22, 5, shade(color, 1.0))
    box(draw, 5, 18, 22, 1, shade(color, 0.7))
    box(draw, 7, 21, 18, 17, (190, 216, 196, 255), INK)
    picture = draw_crop(3)
    top = picture.getbbox()[1]
    small = picture.crop((0, top, CELL_W, GROUND + 2))
    scale = min(16 / small.width, 15 / small.height)
    small = small.resize((max(1, round(small.width * scale)), max(1, round(small.height * scale))), Image.Resampling.BOX)
    small.putalpha(small.getchannel("A").point(lambda a: 255 if a > 90 else 0))
    image.alpha_composite(small, (16 - small.width // 2, 37 - small.height))
    for x in range(8, 24, 3):
        put(image, x, 41, WOOD)
    return image


def bunch(kind):
    """What a picked crop looks like in the hand. It is shown at the bottom of a cell, 26 px high at most."""
    image, draw = canvas(CELL_W, CELL_H)
    if kind == "sweet_radish":
        for x, y in ((6, 30), (15, 33)):
            draw.ellipse((x, y, x + 10, y + 10), fill=(206, 50, 78, 255), outline=INK)
            draw.ellipse((x + 2, y + 2, x + 5, y + 5), fill=(240, 126, 142, 255))
            draw.line((x + 5, y + 10, x + 4, y + 13), fill=(246, 226, 220, 255))
        tuft(image, 11, 31, 7, 13, 6, ((96, 156, 66, 255), (132, 188, 84, 255)), 3)
        tuft(image, 20, 33, 6, 13, 5, ((96, 156, 66, 255), (132, 188, 84, 255)), 4)
    elif kind == "sun_berry":
        for x, y in ((6, 31), (15, 34), (13, 26)):
            draw.ellipse((x, y, x + 9, y + 9), fill=(234, 100, 46, 255), outline=INK)
            draw.ellipse((x + 2, y + 1, x + 5, y + 4), fill=(255, 206, 110, 255))
        leaf(image, 18, 26, 1, 8, LEAF_LIGHT)
        leaf(image, 14, 25, -1, 7, LEAF)
    else:
        tint = {"willow_chamomile": (112, 158, 84, 255), "golden_marigold": (76, 122, 62, 255), "peppermint_leaf": (74, 158, 112, 255), "moonlight_lavender": (122, 152, 122, 255)}[kind]
        for x in (8, 12, 16, 20, 24):
            for h in range(20):
                put(image, round(16 + (x - 16) * h / 19), 44 - h, shade(tint, 0.74 + h / 50))
        if kind == "willow_chamomile":
            for x, y in ((7, 25), (13, 21), (19, 22), (25, 26), (16, 28)):
                daisy(image, x, y, True)
        elif kind == "golden_marigold":
            for x, y in ((9, 26), (22, 26), (16, 20)):
                pompom(image, x, y, 4)
        elif kind == "peppermint_leaf":
            for i, (x, y) in enumerate(((15, 38), (15, 33), (15, 28), (15, 23))):
                leaf(image, x, y, -1, 9 - i, tint if i % 2 else (128, 206, 150, 255))
                leaf(image, x + 2, y, 1, 9 - i, (128, 206, 150, 255) if i % 2 else tint)
        else:
            rng = random.Random(2)
            for x in (8, 12, 16, 20, 24):
                for h in range(11):
                    for dx in (-1, 0, 1):
                        put(image, x + dx, 17 + h + abs(x - 16) // 3, rng.choice(((150, 112, 214, 255), (178, 142, 236, 255), (120, 88, 184, 255))))
        if kind != "peppermint_leaf":
            box(draw, 13, 36, 7, 3, STRAW)
            box(draw, 13, 38, 7, 1, STRAW_DARK)
    return outlined(image)


def egg():
    image, draw = canvas(CELL_W, CELL_H)
    for x, y, color in ((5, 27, (246, 226, 196, 255)), (15, 28, (222, 170, 124, 255))):
        draw.ellipse((x, y, x + 12, y + 15), fill=color, outline=INK)
        draw.ellipse((x + 3, y + 3, x + 6, y + 7), fill=shade(color, 1.16))
        draw.arc((x + 1, y + 2, x + 11, y + 14), 20, 120, fill=shade(color, 0.8))
    return image


def clover_bundle():
    image, draw = canvas(CELL_W, CELL_H)
    for x in (9, 13, 16, 19, 23):
        for h in range(17):
            put(image, round(16 + (x - 16) * h / 16), 44 - h, (90, 146, 74, 255))
    for x, y in ((8, 27), (14, 22), (20, 23), (25, 28), (17, 29), (11, 32)):
        for dx, dy in ((-2, 0), (1, 0), (0, -2)):
            box(draw, x + dx, y + dy, 3, 3, (112, 178, 92, 255))
            put(image, x + dx, y + dy, (170, 220, 140, 255))
    box(draw, 12, 37, 8, 3, (248, 238, 226, 255))
    box(draw, 12, 39, 8, 1, (206, 190, 176, 255))
    return outlined(image)


def hay_bale():
    image, draw = canvas(CELL_W, CELL_H)
    rng = random.Random(5)
    box(draw, 3, 25, 26, 18, STRAW, INK)
    for _ in range(60):
        x, y = rng.randrange(4, 25), rng.randrange(26, 42)
        draw.line((x, y, x + rng.randrange(1, 4), y + rng.randrange(-1, 2)), fill=rng.choice((STRAW_LIGHT, STRAW_DARK, STRAW)))
    for x in (10, 20):
        box(draw, x, 25, 2, 18, (150, 62, 48, 255))
    return image


def watering_can():
    image, draw = canvas(CELL_W, CELL_H)
    tin, light = (92, 148, 142, 255), (150, 204, 194, 255)
    draw.arc((9, 19, 23, 35), 180, 360, fill=INK, width=3)
    draw.arc((10, 20, 22, 34), 180, 360, fill=light, width=1)
    draw.line((22, 37, 29, 27), fill=INK, width=4)
    draw.line((22, 37, 29, 27), fill=tin, width=2)
    box(draw, 26, 24, 6, 4, light, INK)
    box(draw, 6, 28, 18, 16, tin, INK)
    box(draw, 8, 29, 3, 13, light)
    box(draw, 7, 33, 16, 1, shade(tin, 0.7))
    return image


CROPS = (
    ("sweet_radish", (206, 50, 78, 255), (96, 156, 66, 255), 9, radish),
    ("sun_berry", (234, 100, 46, 255), (96, 142, 66, 255), 11, sun_berry),
    ("willow_chamomile", (246, 240, 214, 255), (142, 188, 108, 255), 10, chamomile),
    ("golden_marigold", (248, 172, 48, 255), (76, 122, 62, 255), 10, marigold),
    ("peppermint_leaf", (96, 190, 138, 255), (86, 176, 124, 255), 12, peppermint),
    ("moonlight_lavender", (160, 122, 224, 255), (138, 168, 134, 255), 12, lavender),
)

if __name__ == "__main__":
    sheet = Image.new("RGBA", (CELL_W * 6, CELL_H * 7), (0, 0, 0, 0))
    for row, (key, color, green, tall, draw_crop) in enumerate(CROPS):
        cells = (seeded(color, row), sprout(green, row, tall), draw_crop(2), draw_crop(3), bunch(key), packet(color, draw_crop))
        for column, cell in enumerate(cells):
            sheet.paste(cell, (column * CELL_W, row * CELL_H))
    for column, cell in enumerate((egg(), clover_bundle(), hay_bale(), watering_can())):
        sheet.paste(cell, (column * CELL_W, 6 * CELL_H))
    sheet.save(CONTENT / "act1-crops.png", optimize=True)
