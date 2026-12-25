"""Brushes and sheet packing shared by the scripts that draw the School Garden and the Music Room."""

import random
from pathlib import Path

from PIL import Image, ImageDraw

CONTENT = Path(__file__).resolve().parent.parent / "src" / "SchoolRush" / "Content"
T = 32
INK = (42, 24, 16, 255)
WOOD_DARK, WOOD, WOOD_LIGHT, WOOD_PALE = (74, 40, 20, 255), (122, 66, 32, 255), (168, 98, 48, 255), (206, 142, 80, 255)
STRAW, STRAW_LIGHT, STRAW_DARK = (226, 178, 84, 255), (248, 214, 128, 255), (172, 122, 48, 255)
LEAF, LEAF_LIGHT, LEAF_DARK = (84, 128, 58, 255), (128, 168, 82, 255), (50, 84, 42, 255)
BRASS, BRASS_LIGHT, BRASS_DARK = (206, 158, 60, 255), (250, 220, 126, 255), (138, 94, 34, 255)
IRON, IRON_LIGHT = (70, 66, 74, 255), (128, 124, 134, 255)
PAPER = (250, 238, 206, 255)


def shade(color, amount):
    return tuple(max(0, min(255, round(c * amount))) for c in color[:3]) + (255,)


def canvas(w, h):
    image = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image)


def box(draw, x, y, w, h, fill, outline=None):
    draw.rectangle((x, y, x + w - 1, y + h - 1), fill=fill, outline=outline)


def plank(draw, x, y, w, h, color, seed=0, upright=False, ink=True):
    """One sawn board: lit along its top or left edge, dark along the other, with a few lines of grain."""
    rng = random.Random(seed * 977 + x * 31 + y * 17)
    box(draw, x, y, w, h, color, INK if ink else None)
    edge = 1 if ink else 0
    x, y, w, h = x + edge, y + edge, w - edge * 2, h - edge * 2
    if w <= 0 or h <= 0:
        return
    if upright:
        box(draw, x, y, 1, h, shade(color, 1.25))
        if w > 2:
            box(draw, x + w - 1, y, 1, h, shade(color, 0.74))
    else:
        box(draw, x, y, w, 1, shade(color, 1.25))
        if h > 2:
            box(draw, x, y + h - 1, w, 1, shade(color, 0.74))
    for _ in range(w * h // 26):
        length = rng.randrange(3, 9)
        tone = shade(color, rng.choice((0.84, 0.9, 1.1)))
        gx, gy = rng.randrange(x, x + w), rng.randrange(y, y + h)
        if upright:
            box(draw, gx, gy, 1, min(length, y + h - gy), tone)
        else:
            box(draw, gx, gy, min(length, x + w - gx), 1, tone)


def leaves(image, spots, seed, colors=(LEAF, LEAF_LIGHT, LEAF_DARK), flowers=()):
    """A tangle of small leaves round each spot, given as (x, y, spread, how many)."""
    rng = random.Random(seed)
    for cx, cy, spread, count in spots:
        for _ in range(count):
            x, y = cx + rng.randint(-spread, spread), cy + rng.randint(-spread, spread)
            color = rng.choice(colors)
            for dx, dy, tone in ((0, 0, 1.12), (1, 0, 1.0), (0, 1, 1.0), (1, 1, 0.74)):
                put(image, x + dx, y + dy, shade(color, tone))
        for _ in range(count // 9 if flowers else 0):
            x, y = cx + rng.randint(-spread, spread), cy + rng.randint(-spread, spread)
            petal = rng.choice(flowers)
            for dx, dy in ((0, 0), (1, 0), (0, 1), (1, 1)):
                put(image, x + dx, y + dy, petal)


def put(image, x, y, color):
    if 0 <= x < image.width and 0 <= y < image.height:
        image.putpixel((x, y), color)


def outlined(image):
    """Runs a line of ink round anything that hasn't got one."""
    result = image.copy()
    for y in range(image.height):
        for x in range(image.width):
            if image.getpixel((x, y))[3]:
                continue
            around = ((x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1))
            if any(0 <= a < image.width and 0 <= b < image.height and image.getpixel((a, b))[3] and image.getpixel((a, b)) != INK for a, b in around):
                result.putpixel((x, y), INK)
    return result


def save_sheet(name, size, art):
    """Lays pictures out in rows with a clear pixel round each, saves the sheet, and prints its table for the C# side."""
    sheet = Image.new("RGBA", size, (0, 0, 0, 0))
    x = y = row = 0
    for key, image in sorted(art.items(), key=lambda a: (-a[1].height, a[0])):
        if x + image.width > sheet.width:
            x, y, row = 0, y + row + 2, 0
        assert y + image.height <= sheet.height, f"{name} is full at {key}"
        sheet.paste(image, (x, y))
        print(f'["{key}"] = ({x}, {y}, {image.width}, {image.height})')
        x, row = x + image.width + 2, max(row, image.height)
    sheet.save(CONTENT / name, optimize=True)
