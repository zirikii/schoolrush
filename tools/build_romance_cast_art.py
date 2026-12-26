"""Builds the two newest members of staff: Content/act1-romance-cast.png.

Clara Osei, who keeps the School Garden, is on row 0 and Julian Brooks, who runs the Music Room, on row 1. Their
walks come from this project's own cast sheet, recoloured, with their faces, hair, clothes and the things they carry
drawn here. Each row uses the cast sheet's 28 walk frames.
Rows 2 and 3 are the two of them sitting down, in the columns the cast sheet uses for that: two breaths from behind and
two from the front.

Run from the repository root: python3 tools/build_romance_cast_art.py
"""
from pathlib import Path

from PIL import Image, ImageDraw, ImageOps

CONTENT = Path("src/SchoolRush/Content")
W, H, WALK = 32, 64, 7
INK = (42, 24, 16, 255)
MERCER, VIPER = 3, 9
SEATED = dict(N=0, S=10)

cast = Image.open(CONTENT / "act1-characters.png").convert("RGBA")


def rgb(*colors):
    return [tuple(int(c[i:i + 2], 16) for i in (0, 2, 4)) + (255,) for c in colors]


BROWN_SKIN = rgb("5c3220", "7a4529", "98593a", "b26d47", "c98258", "dc9a6c")
TAN_SKIN = rgb("6e3a22", "9a5630", "c07a48", "dc9a66", "eeb684", "f8cc9c")
BLACK_HAIR = rgb("1c120f", "2b1a15", "3c261e", "52352a")
CHESTNUT = rgb("2e1810", "4a2817", "6b3b20", "8c5230", "aa6c42")
FLANNEL = rgb("7a3a1c", "a4562a", "c8783a", "de9850")
SAGE = rgb("3c4c34", "546a46", "70885a", "8ea472", "a8bc8a")
DENIM = rgb("20242e", "2f3644", "414b5c", "56627a")
WELLIES = rgb("3a3018", "5a4c22", "7c6a30", "9c8842")
STRAW = rgb("8a6026", "b88838", "dcb258", "f2d484")
CORDUROY = rgb("4a2812", "6c3e1c", "8e5628", "ae7038", "c88a4c")
KNIT = rgb("a88c62", "cdb488", "e8d6b0", "f8ecd0")
OLIVE = rgb("26241c", "39362a", "4e4a3a", "656050")
LEATHER = rgb("2e1a10", "4c2c18", "6e4224", "8c5a34")
BRASS, BRASS_DARK = rgb("f4cc62", "a87424")
PAPER, NOTES, COFFEE = rgb("f6ead0", "6a5240", "b88650")
WHITE = rgb("f8f0e0")[0]


def luminance(p):
    return 0.3 * p[0] + 0.59 * p[1] + 0.11 * p[2]


def ramp(colors, lum, low, high):
    return colors[int(max(0.0, min(0.999, (lum - low) / (high - low))) * len(colors))]


def solid(im, x, y):
    return 0 <= x < W and 0 <= y < H and im.getpixel((x, y))[3] > 128


def is_ink(p):
    return p[:3] == INK[:3]


def is_skin(p):
    r, g, b, _ = p
    return r > 120 and r > g > b and r - b > 50 and g > 0.42 * r


def is_red(p):
    r, g, b, _ = p
    return r > 60 and r > 2.2 * g and r > 2.2 * b


def head_of(im):
    """Top row and centre column of the head."""
    top = im.getbbox()[1]
    xs = [x for y in range(top + 9, top + 17) for x in range(W) if solid(im, x, y)]
    return top, (min(xs) + max(xs)) // 2


def recolor(im, rule):
    out = im.copy()
    for y in range(H):
        for x in range(W):
            p = im.getpixel((x, y))
            if p[3] > 128 and not is_ink(p) and (new := rule(x, y, p)) is not None:
                out.putpixel((x, y), new)
    return out


def dots(im, color, *places):
    for x, y in places:
        if 0 <= x < W and 0 <= y < H:
            im.putpixel((x, y), color)


def eyes_ahead(d, cx, top):
    for side in (-1, 1):
        d.line((cx + 3 * side, top + 13, cx + 3 * side, top + 14), fill=INK)
        d.line((cx + 4 * side, top + 13, cx + 4 * side, top + 14), fill=WHITE)


def smile(d, cx, y, color):
    d.point([(cx - 2, y), (cx + 2, y)], fill=color)
    d.line((cx - 1, y + 1, cx + 1, y + 1), fill=color)


def behind(im, draw):
    """Draws something the body stands in front of."""
    back = Image.new("RGBA", (W, H))
    draw(ImageDraw.Draw(back))
    back.alpha_composite(im)
    return back


def frame_of(row, side, step, seated=False):
    """One frame of somebody on the cast sheet. Their seated frames are ten rows further down."""
    column = SEATED[side] + step if seated else dict(N=0, E=WALK, S=2 * WALK)[side] + step
    row += 10 if seated else 0
    return cast.crop((column * W, row * H, (column + 1) * W, (row + 1) * H))


def clara(side, step, seated=False):
    im = frame_of(MERCER, side, step, seated)
    top, cx = head_of(im)
    if seated and side == "S":
        # Ms. Mercer sits half turned away, with her bun on the other side, so the middle of her face is further along.
        cx += 2
    neck, waist, boots = top + 19, top + 34, top + (40 if seated else 52)
    skin = {(x, y) for y in range(waist - 3, H) for x in range(W) if solid(im, x, y) and is_skin(im.getpixel((x, y)))}
    legs = {(x, y) for x, y in skin if y > waist + 9}
    while grown := {(x, y) for x, y in skin - legs if {(x, y + 1), (x - 1, y), (x + 1, y)} & legs}:
        legs |= grown
    hands = [at for at in skin - legs if luminance(im.getpixel(at)) > 120]

    def dressed(x, y, p):
        lum = luminance(p)
        if y < neck:
            return ramp(BROWN_SKIN, lum, 50, 205) if is_skin(p) and lum > 78 else ramp(BLACK_HAIR, lum, 14, 90)
        if (x, y) in legs:
            return ramp(DENIM, lum, 40, 190)
        if y > waist + 9 and p[0] > p[2] + 12:
            return ramp(DENIM, lum, 40, 190) if y < boots - 3 else ramp(WELLIES, lum, 20, 110)
        if (x, y) in hands or is_skin(p) and y > neck + 4 and lum > 90 and any(abs(x - a) + abs(y - b) <= 2 for a, b in hands):
            return ramp(BROWN_SKIN, lum, 60, 205)
        if is_red(p):
            # Sleeves rolled to the elbow
            if any(abs(x - a) <= 1 and 0 < b - y <= 5 for a, b in hands):
                return ramp(BROWN_SKIN, lum, 14, 62)
            check = (x + y // 4) % 4 == 0 or y % 4 == 1
            return ramp(FLANNEL, lum - (12 if check else 0), 8, 58)
        if y < neck + 3 and is_skin(p):
            return ramp(BROWN_SKIN, lum, 50, 205)
        # The blouse becomes the bib of the apron and the skirt becomes the rest of it
        return ramp(SAGE, lum, 60, 250) if y < waist and lum > 70 else ramp(SAGE, lum, 14, 78)

    out = recolor(im, dressed)
    d = ImageDraw.Draw(out)
    bun = {"N": (cx, top + 4), "E": (cx - 7, top + 4), "S": (cx, top + 3)}[side]
    d.ellipse((bun[0] - 5, bun[1] - 4, bun[0] + 5, bun[1] + 4), fill=BLACK_HAIR[1], outline=INK)
    dots(out, BLACK_HAIR[3], (bun[0] - 2, bun[1] - 2), (bun[0] + 1, bun[1] - 2), (bun[0] - 1, bun[1]), (bun[0] + 2, bun[1]))
    dots(out, BLACK_HAIR[2], (bun[0] - 3, bun[1]), (bun[0], bun[1] - 1), (bun[0] + 1, bun[1] + 1), (bun[0] - 2, bun[1] + 2))

    if side == "S":
        # Her band, her eyes without Ms. Mercer's glasses, and the freckles
        d.line((cx - 6, top + 7, cx + 6, top + 7), fill=FLANNEL[2])
        d.line((cx - 5, top + 6, cx + 5, top + 6), fill=FLANNEL[3])
        d.rectangle((cx - 4, top + 12, cx + 4, top + 16), fill=BROWN_SKIN[4])
        d.line((cx - 3, top + 11, cx + 3, top + 11), fill=BROWN_SKIN[3])
        eyes_ahead(d, cx, top)
        dots(out, BROWN_SKIN[2], (cx - 4, top + 16), (cx - 2, top + 16), (cx + 2, top + 16), (cx + 4, top + 16))
        smile(d, cx, top + 17, rgb("7a3026")[0])
        # Straps and a pocket with a trowel in it
        for x in (cx - 4, cx + 4):
            d.line((x, neck + 2, x, waist - 6), fill=SAGE[1])
        d.rectangle((cx - 4, waist - 6, cx + 4, waist + 1), fill=SAGE[2])
        d.line((cx - 4, waist - 6, cx + 4, waist - 6), fill=SAGE[4])
        d.rectangle((cx - 3, waist + 3, cx + 3, waist + 7), fill=SAGE[3], outline=SAGE[0])
        d.line((cx + 1, waist, cx + 1, waist + 3), fill=LEATHER[2])
        return behind(out, lambda b: b.ellipse((cx - 11, top + 14, cx + 11, top + 27), fill=STRAW[2], outline=INK))
    if side == "E":
        front = max(x for x in range(W) if solid(im, x, top + 16))
        d.line((cx - 3, top + 6, front - 4, top + 7), fill=FLANNEL[2])
        d.rectangle((front - 5, top + 12, front - 1, top + 16), fill=BROWN_SKIN[4])
        d.line((front - 2, top + 13, front - 2, top + 14), fill=INK)
        dots(out, WHITE, (front - 3, top + 13), (front - 3, top + 14))
        dots(out, BROWN_SKIN[2], (front - 3, top + 16), (front - 5, top + 16))
        dots(out, rgb("8a3a2c")[0], (front - 2, top + 18))
        back = min(x for x in range(W) if solid(im, x, neck + 6))
        return behind(out, lambda b: b.ellipse((back - 3, neck, back + 3, neck + 15), fill=STRAW[1], outline=INK))
    # From behind, the hat hangs between her shoulders and the apron is tied under it
    d.line((cx - 7, waist, cx + 7, waist), fill=SAGE[1])
    d.line((cx - 1, waist + 1, cx - 2, waist + 5), fill=SAGE[4])
    d.line((cx + 1, waist + 1, cx + 2, waist + 5), fill=SAGE[4])
    d.ellipse((cx - 7, neck + 1, cx + 7, neck + 14), fill=STRAW[1], outline=INK)
    d.ellipse((cx - 5, neck + 2, cx + 5, neck + 12), fill=STRAW[2])
    d.ellipse((cx - 3, neck + 4, cx + 3, neck + 10), fill=STRAW[3], outline=FLANNEL[1])
    return out


def julian(side, step, seated=False):
    im = frame_of(VIPER, side, step, seated)
    top, cx = head_of(im)
    neck, belt, coat, shoes = top + 18, top + 33, top + (44 if step == 0 else 41), top + 51

    if side == "E":
        # Viper's knot of red silk sticks out behind his neck. Julian doesn't wear one.
        for y in range(neck - 5, neck + 7):
            knot = [x for x in range(W // 2) if solid(im, x, y) and is_red(im.getpixel((x, y))) and x < cx - 2]
            for x in range(max(knot, default=-1) + 1):
                im.putpixel((x, y), INK if x == max(knot) else (0, 0, 0, 0))

    def dressed(x, y, p):
        lum = luminance(p)
        if seated and side == "S" and y > belt - 2 and abs(x - cx) > 8 and p[0] > p[2] + 14:
            return None  # The chair he sits on
        if y < neck and not is_red(p):
            return ramp(TAN_SKIN, lum, 60, 205) if is_skin(p) and lum > 80 else ramp(CHESTNUT, lum, 6, 70)
        if is_red(p) and side == "N":
            return ramp(CHESTNUT if y < neck else CORDUROY, lum, 0, 70)
        if is_red(p):
            return ramp(KNIT if y <= belt else OLIVE, lum, 10, 62)
        if is_skin(p):
            return ramp(TAN_SKIN, lum, 60, 205)
        if y >= shoes:
            return ramp(LEATHER, lum, 14, 62)
        middle = side == "S" and abs(x - cx) <= 3 and neck < y
        if middle and y <= belt:
            return ramp(KNIT, lum + (14 if (x + y) % 3 else 0), 6, 60)
        if y >= coat or middle:
            return ramp(OLIVE, lum, 10, 58)
        # The ribs of the corduroy
        return ramp(CORDUROY, lum - (9 if x % 2 else 0), 2, 58)

    out = recolor(im, dressed)
    d = ImageDraw.Draw(out)
    beard = CHESTNUT[2]
    if side == "S":
        d.rectangle((cx - 4, top + 12, cx + 4, top + 15), fill=TAN_SKIN[4])
        d.line((cx - 4, top + 11, cx - 3, top + 11), fill=CHESTNUT[2])
        d.line((cx + 3, top + 11, cx + 4, top + 11), fill=CHESTNUT[2])
        eyes_ahead(d, cx, top)
        d.line((cx - 5, top + 15, cx - 5, top + 17), fill=beard)
        d.line((cx + 5, top + 15, cx + 5, top + 17), fill=beard)
        dots(out, beard, (cx - 4, top + 17), (cx + 4, top + 17))
        d.line((cx - 4, top + 18, cx + 4, top + 18), fill=beard)
        d.line((cx - 3, top + 19, cx + 3, top + 19), fill=CHESTNUT[1])
        smile(d, cx, top + 16, rgb("9a4a34")[0])
        # Sheet music in his pocket, with this morning's coffee on it
        d.rectangle((cx - 9, belt + 1, cx - 6, belt + 6), fill=PAPER, outline=NOTES)
        dots(out, COFFEE, (cx - 8, belt + 3), (cx - 7, belt + 4))
        # The tuning fork on his pocket
        d.line((cx + 7, neck + 6, cx + 7, neck + 9), fill=BRASS)
        d.line((cx + 9, neck + 6, cx + 9, neck + 9), fill=BRASS)
        dots(out, BRASS_DARK, (cx + 8, neck + 10), (cx + 8, neck + 11), (cx + 8, neck + 9))
    elif side == "E":
        front = max(x for x in range(W) if solid(im, x, top + 15))
        d.rectangle((front - 5, top + 11, front - 1, top + 15), fill=TAN_SKIN[4])
        d.line((front - 3, top + 11, front - 2, top + 11), fill=CHESTNUT[2])
        d.line((front - 2, top + 13, front - 2, top + 14), fill=INK)
        dots(out, WHITE, (front - 3, top + 13), (front - 3, top + 14))
        d.line((front - 6, top + 14, front - 6, top + 17), fill=beard)
        d.line((front - 5, top + 17, front - 2, top + 17), fill=beard)
        d.line((front - 5, top + 18, front - 3, top + 18), fill=beard)
    # Loose waves where Viper's hair was combed flat
    for x, y in ((-6, 1), (-3, -1), (1, -1), (5, 0), (7, 3)):
        d.ellipse((cx + x - 2, top + y, cx + x + 2, top + y + 3), fill=CHESTNUT[2], outline=INK)
    d.rectangle((cx - 6, top + 2, cx + 6, top + 4), fill=CHESTNUT[2])
    dots(out, CHESTNUT[3], (cx - 4, top + 2), (cx - 3, top + 3), (cx, top + 1), (cx + 1, top + 2), (cx + 4, top + 2), (cx + 5, top + 3))
    return out


sheet = Image.new("RGBA", (4 * WALK * W, 4 * H))
for row, person in enumerate((clara, julian)):
    for step in range(WALK):
        north, east, south = (person(side, step) for side in "NES")
        for column, frame in enumerate((north, east, south, ImageOps.mirror(east))):
            sheet.paste(frame, ((column * WALK + step) * W, row * H))
    for side, column in SEATED.items():
        for breath in range(2):
            sheet.paste(person(side, breath, seated=True), ((column + breath) * W, (row + 2) * H))
sheet.save(CONTENT / "act1-romance-cast.png", optimize=True)
print("act1-romance-cast.png", sheet.size)
