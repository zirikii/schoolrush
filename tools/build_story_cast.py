"""Builds the people and set pieces that only appear in the story: Content/act1-story.png and Content/act1-crew.png.

Everything is recoloured from this project's own cast and prop sheets, with the dog suit, band hats, instruments
and set pieces drawn here. In act1-story.png, rows 0-8 use the cast sheet's 28 walk frames and the last row holds
64x64 set pieces. In act1-crew.png, Viper's crew walk in the first rows and fight in the rows after those.
Run from the repository root: python3 tools/build_story_cast.py
"""
import colorsys
from pathlib import Path

from PIL import Image, ImageDraw

CONTENT = Path("src/SchoolRush/Content")
W, H, FRAMES = 32, 64, 28
SIDES = "NESW"
INK = (42, 24, 20, 255)

cast = Image.open(CONTENT / "act1-characters.png").convert("RGBA")
extras = Image.open(CONTENT / "characters.png").convert("RGBA")
props = Image.open(CONTENT / "act1-props.png").convert("RGBA")
icons = Image.open(CONTENT / "act1-ui.png").convert("RGBA")


def frame_of(sheet, row, i):
    return sheet.crop((i * W, row * H, i * W + W, row * H + H))


def luminance(p):
    return 0.3 * p[0] + 0.59 * p[1] + 0.11 * p[2]


def ramp(colors, lum, low=30, high=200):
    at = max(0.0, min(0.999, (lum - low) / (high - low)))
    return colors[int(at * len(colors))] + (255,)


def is_skin(p):
    r, g, b, _ = p
    return r > 150 and r > g > b and 25 < r - g < 110 and g - b > 14 and r - b > 60


def is_red(p):
    r, g, b, _ = p
    return r > 90 and r - g > 50 and r - b > 45


def head_box(im):
    """Top row and centre column of the head."""
    top = im.getbbox()[1]
    xs = [x for y in range(top + 4, top + 14) for x in range(W) if im.getpixel((x, y))[3] > 128]
    return top, (min(xs) + max(xs)) // 2


def recolor(im, rule):
    out = im.copy()
    for y in range(H):
        for x in range(W):
            p = im.getpixel((x, y))
            if p[3] < 128:
                continue
            new = rule(x, y, p)
            if new is not None:
                out.putpixel((x, y), new)
    return out


FUR = [(84, 48, 30), (112, 68, 40), (142, 92, 54), (168, 114, 68), (190, 136, 84)]
CREAM = [(170, 128, 84), (206, 166, 116), (232, 200, 150)]
COP = [(26, 34, 66), (38, 52, 96), (56, 76, 130)]
BAND = [(92, 22, 30), (134, 32, 38), (176, 46, 46), (206, 70, 58)]
NAVY = [(18, 22, 44), (28, 36, 68), (40, 52, 94), (58, 74, 124)]
GOLD = (240, 190, 74, 255)
GOLD_DARK = (176, 118, 40, 255)
WHITE = (244, 236, 218, 255)


def mascot(i):
    im, side = frame_of(cast, 0, i), SIDES[i // 7]
    top, cx = head_box(im)

    def fur(x, y, p):
        lum = luminance(p)
        if lum < 34:
            return INK
        if y >= 55:
            return ramp(CREAM, lum)
        belly = side == "S" and abs(x - cx) <= 4 and 34 <= y <= 46
        return ramp(CREAM if belly else FUR, lum, 34, 190)

    out = recolor(im, fur)
    d = ImageDraw.Draw(out)
    d.rectangle((0, 0, 31, top + 21), fill=(0, 0, 0, 0))
    y = max(top - 3, 1)
    light, mid, dark = FUR[3] + (255,), FUR[2] + (255,), FUR[0] + (255,)
    # A head two sizes too big, which is the whole joke
    d.rounded_rectangle((cx - 10, y + 4, cx + 10, y + 25), 6, fill=mid, outline=INK)
    d.rectangle((cx - 7, y + 7, cx + 5, y + 9), fill=light)
    if side == "S":
        for ear in (cx - 13, cx + 9):
            d.rounded_rectangle((ear, y + 7, ear + 4, y + 20), 2, fill=dark, outline=INK)
        d.rounded_rectangle((cx - 6, y + 15, cx + 6, y + 23), 3, fill=CREAM[2] + (255,), outline=CREAM[0] + (255,))
        d.rectangle((cx - 2, y + 14, cx + 2, y + 16), fill=INK)
        d.line((cx, y + 17, cx, y + 19), fill=INK)
        d.rectangle((cx - 1, y + 20, cx + 1, y + 22), fill=(214, 92, 96, 255))
        for eye in (cx - 6, cx + 4):
            d.rectangle((eye, y + 10, eye + 2, y + 13), fill=INK)
            d.point((eye, y + 10), fill=WHITE)
    elif side == "N":
        for ear in (cx - 13, cx + 9):
            d.rounded_rectangle((ear, y + 7, ear + 4, y + 19), 2, fill=dark, outline=INK)
        d.line((cx, y + 12, cx, y + 23), fill=dark)
    else:
        ahead = 1 if side == "E" else -1
        def span(a, b):
            return tuple(sorted((cx + a * ahead, cx + b * ahead)))
        a, b = span(5, 14)
        d.rounded_rectangle((a, y + 14, b, y + 22), 2, fill=CREAM[2] + (255,), outline=INK)
        a, b = span(12, 14)
        d.rectangle((a, y + 13, b, y + 15), fill=INK)
        a, b = span(3, 5)
        d.rectangle((a, y + 10, b, y + 13), fill=INK)
        a, b = span(-7, -2)
        d.rounded_rectangle((a, y + 8, b, y + 21), 2, fill=dark, outline=INK)
    # Police cap and a collar with a tag
    d.rounded_rectangle((cx - 8, y, cx + 8, y + 5), 2, fill=COP[1] + (255,), outline=INK)
    if side != "N":
        brim = (cx - 9, cx + 9) if side == "S" else ((cx, cx + 12) if side == "E" else (cx - 12, cx))
        d.rectangle((brim[0], y + 5, brim[1], y + 6), fill=INK)
        d.rectangle((cx - 1, y + 2, cx + 1, y + 4), fill=GOLD)
    d.rectangle((cx - 7, y + 25, cx + 7, y + 26), fill=(178, 46, 46, 255))
    if side == "S":
        d.rectangle((cx - 1, y + 26, cx + 1, y + 28), fill=GOLD)
    return out


def bandsman(sheet, row, i, instrument):
    im, side = frame_of(sheet, row, i), SIDES[i // 7]
    dark_clothes = sheet is cast
    top, cx = head_box(im)

    def uniform(x, y, p):
        if y < top + (18 if dark_clothes else 24) or is_skin(p):
            return None
        lum = luminance(p)
        if dark_clothes:
            lum = lum * 2.2
        if lum < 32:
            return INK
        if y >= 57:
            return ramp([(30, 26, 30), (54, 48, 54)], lum)
        if y >= 44:
            return ramp([(150, 140, 128), (204, 194, 176), (238, 230, 212)], lum, 30, 150)
        return ramp(BAND, lum, 32, 180)

    out = recolor(im, uniform)
    d = ImageDraw.Draw(out)
    if side in "SN":
        d.line((cx - 5, top + 25, cx + 4, top + 36), fill=WHITE)
        d.line((cx + 5, top + 25, cx - 4, top + 36), fill=WHITE)
        d.point([(cx, top + 27), (cx, top + 34)], fill=GOLD)
    hat = max(top - 5, 0)
    d.rectangle((cx - 7, hat + 2, cx + 7, top + 6), fill=BAND[1] + (255,), outline=INK)
    d.rectangle((cx - 6, top + 4, cx + 6, top + 5), fill=GOLD)
    d.rectangle((cx - 1, hat, cx + 1, hat + 4), fill=WHITE)
    if side != "N":
        brim = {"S": (cx - 8, cx + 8), "E": (cx - 2, cx + 11), "W": (cx - 11, cx + 2)}[side]
        d.rectangle((brim[0], top + 7, brim[1], top + 8), fill=INK)
    instrument(d, out, side, cx, top)
    return out


def tuba_case(d, out, side, cx, top):
    # The brim hides the eyes and the case hides the rest.
    if side != "N":
        shade = {"S": (cx - 6, cx + 6), "E": (cx - 1, cx + 8), "W": (cx - 8, cx + 1)}[side]
        d.rectangle((shade[0], top + 9, shade[1], top + 13), fill=(58, 34, 32, 255))
        d.rectangle((shade[0], top + 16, shade[1], top + 21), fill=BAND[2] + (255,))
    x = {"N": 8, "S": 2, "E": 0, "W": 17}[side]
    d.rounded_rectangle((x, 30, x + 14, 55), 5, fill=(40, 36, 46, 255), outline=INK)
    d.rounded_rectangle((x + 2, 32, x + 12, 42), 4, fill=(62, 56, 70, 255))
    d.rectangle((x + 2, 46, x + 12, 47), fill=(88, 80, 96, 255))
    d.rectangle((x + 6, 44, x + 8, 48), fill=GOLD)
    d.rectangle((x + 10, 50, x + 12, 52), fill=(214, 70, 60, 255))


def tuba(d, out, side, cx, top):
    if side == "N":
        return
    d.ellipse((cx - 11, top + 21, cx + 9, top + 41), outline=GOLD_DARK, width=4)
    d.ellipse((cx - 10, top + 22, cx + 8, top + 40), outline=GOLD, width=2)
    d.polygon([(cx + 4, top + 14), (cx + 15, top + 10), (cx + 14, top + 22), (cx + 7, top + 24)], fill=GOLD, outline=GOLD_DARK)
    d.ellipse((cx + 10, top + 11, cx + 14, top + 20), fill=GOLD_DARK)


def drum(d, out, side, cx, top):
    if side == "N":
        return
    d.rounded_rectangle((cx - 11, top + 26, cx + 11, top + 42), 4, fill=(196, 52, 48, 255), outline=INK)
    d.rectangle((cx - 11, top + 28, cx + 11, top + 30), fill=WHITE)
    d.rectangle((cx - 11, top + 39, cx + 11, top + 40), fill=WHITE)
    d.line((cx - 13, top + 22, cx - 5, top + 29), fill=(202, 150, 92, 255), width=2)
    d.line((cx + 13, top + 22, cx + 5, top + 29), fill=(202, 150, 92, 255), width=2)


def trumpet(d, out, side, cx, top):
    if side == "N":
        return
    ahead = -1 if side == "W" else 1
    xs = sorted((cx + 2 * ahead, cx + 12 * ahead))
    d.rectangle((xs[0], top + 18, xs[1], top + 20), fill=GOLD, outline=GOLD_DARK)
    bell = cx + 12 * ahead
    d.polygon([(bell, top + 19), (bell + 4 * ahead, top + 14), (bell + 4 * ahead, top + 24)], fill=GOLD, outline=GOLD_DARK)


def vance(i):
    im, side = frame_of(extras, 12, i), SIDES[i // 7]
    top, cx = head_box(im)

    def chief(x, y, p):
        lum = luminance(p)
        if y >= 43 and lum > 60 and p[0] > p[2] and abs(x - cx) < 8:
            return ramp(NAVY, lum, 32, 220)
        if is_skin(p):
            return None
        if lum < 32:
            return INK
        if y < top + 20 or (y < top + 30 and abs(x - cx) > 6 and lum < 110 and p[0] > p[2] + 20):
            return ramp([(70, 66, 76), (112, 108, 120), (160, 158, 170), (198, 198, 208)], lum, 32, 140)
        if y >= 57:
            return ramp([(24, 24, 32), (44, 44, 56)], lum)
        return ramp(NAVY, lum, 32, 150) if lum < 170 else None

    out = recolor(im, chief)
    d = ImageDraw.Draw(out)
    if side == "S":
        d.polygon([(cx - 2, top + 20), (cx + 2, top + 20), (cx + 2, top + 29), (cx - 2, top + 29)], fill=WHITE)
        d.rectangle((cx + 3, top + 26, cx + 5, top + 28), fill=GOLD)
        d.rectangle((cx - 8, top + 22, cx - 5, top + 23), fill=GOLD)
        d.rectangle((cx + 5, top + 22, cx + 8, top + 23), fill=GOLD)
        d.rectangle((cx - 1, top + 21, cx, top + 29), fill=(24, 28, 46, 255))
    cap = max(top - 4, 0)
    d.rounded_rectangle((cx - 9, cap, cx + 9, top + 4), 3, fill=NAVY[2] + (255,), outline=INK)
    d.rectangle((cx - 8, top + 3, cx + 8, top + 5), fill=NAVY[0] + (255,))
    if side != "N":
        brim = {"S": (cx - 8, cx + 8), "E": (cx - 1, cx + 11), "W": (cx - 11, cx + 1)}[side]
        d.rectangle((brim[0], top + 5, brim[1], top + 6), fill=INK)
        d.rectangle((cx - 1, cap + 2, cx + 1, cap + 5), fill=GOLD)
    return out


def victor(i):
    """Viper Crane in a pressed school blazer, before anyone knows better."""
    im = frame_of(cast, 9, i)
    side = SIDES[i // 7]
    top, cx = head_box(im)

    def pressed(x, y, p):
        if y < top + 14 and not is_red(p):
            return None
        if is_skin(p):
            return None
        lum = luminance(p)
        if is_red(p):
            # The gang's bandana becomes a school tie, and disappears from behind
            if side == "S" and abs(x - cx) <= 1:
                return ramp([(140, 98, 34), (206, 156, 62)], lum, 40, 120)
            if side == "S":
                return WHITE
            return ramp(NAVY, lum, 30, 120)
        if lum < 16:
            return INK
        if y >= 57:
            return ramp([(72, 40, 26), (110, 66, 40)], lum, 16, 70)
        if y >= 47:
            return ramp([(70, 66, 70), (100, 94, 98), (128, 122, 124)], lum, 16, 80)
        return ramp(NAVY, lum, 16, 80)

    out = recolor(im, pressed)
    d = ImageDraw.Draw(out)
    if side == "S":
        d.line((cx, top + 25, cx, top + 31), fill=(206, 156, 62, 255))
        d.point([(cx + 5, top + 28), (cx + 6, top + 28), (cx + 5, top + 29)], fill=GOLD)
    return out


def child(i, row=11):
    """Someone small: a student with rows of leg and torso taken out."""
    im = frame_of(extras, row, i)
    keep = [y for y in range(H) if y not in (31, 34, 37, 40, 43, 46, 48, 50, 52)]
    out = Image.new("RGBA", (W, H))
    for n, y in enumerate(keep):
        out.paste(im.crop((0, y, W, y + 1)), (0, H - len(keep) + n))
    return out


def badge_stand(with_badge):
    im = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(im)
    d.rectangle((14, 54, 49, 61), fill=(112, 66, 38, 255), outline=INK)
    d.rectangle((18, 34, 45, 54), fill=(142, 88, 50, 255), outline=INK)
    d.rectangle((20, 36, 24, 52), fill=(168, 110, 64, 255))
    d.rectangle((26, 41, 38, 47), fill=GOLD, outline=GOLD_DARK)
    d.rounded_rectangle((14, 28, 49, 36), 3, fill=(122, 30, 46, 255), outline=INK)
    d.rectangle((17, 30, 46, 31), fill=(168, 52, 66, 255))
    if with_badge:
        im.alpha_composite(icons.crop((0, 16, 32, 48)), (16, 2))
    else:
        for x, y in ((21, 29), (24, 32), (29, 30), (33, 33), (38, 29), (42, 32), (26, 27), (35, 27)):
            d.rectangle((x, y, x + 1, y + 1), fill=(226, 74, 62, 255))
    return im


def fallen_mascot():
    im = mascot(14).rotate(90, expand=True)
    out = Image.new("RGBA", (64, 64))
    out.alpha_composite(im, (0, 30))
    return out


def chalk(*strokes):
    """Red chalk on the ground: thick, broken lines."""
    im = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(im)
    for stroke in strokes:
        d.line(stroke, fill=(150, 26, 30, 255), width=5)
    for stroke in strokes:
        d.line(stroke, fill=(232, 66, 58, 255), width=3)
    for y in range(64):
        for x in range(64):
            if (x * 7 + y * 13) % 11 == 0:
                im.putpixel((x, y), (0, 0, 0, 0))
    return im


CHALK_ARROW = [[(14, 50), (46, 50)], [(36, 41), (47, 50), (36, 59)]]
CHALK_SNAKE = [[(12, 56), (18, 48), (25, 48), (30, 56), (37, 56), (42, 47), (49, 45)], [(49, 45), (54, 41)], [(49, 45), (55, 47)]]
CHALK_TALLY = [[(x, 40), (x - 1, 59)] for x in (13, 22, 31, 40, 57)] + [[(6, 55), (47, 44)]]


def trunk():
    im = Image.new("RGBA", (64, 64))
    art = props.crop((224, 0, 270, 34))
    box = art.getbbox()
    art = art.crop(box)
    im.alpha_composite(art, ((64 - art.width) // 2, 62 - art.height))
    return im


def star(cx, cy, size, color, shade):
    """The Mayor's Star, or its dent, at any size."""
    im = icons.crop((0, 16, 32, 48)).resize((size, size), Image.NEAREST)
    flat = Image.new("RGBA", (size, size))
    for y in range(size):
        for x in range(size):
            p = im.getpixel((x, y))
            if p[3] > 128:
                flat.putpixel((x, y), color if luminance(p) > 120 else shade)
    out = Image.new("RGBA", (64, 64))
    out.alpha_composite(flat, (cx - size // 2, cy - size // 2))
    return out


def empty_case():
    """A velvet box with its lid up and nothing on the cushion but a star-shaped dent."""
    im = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((12, 14, 51, 38), 3, fill=(66, 24, 40, 255), outline=INK)
    d.rounded_rectangle((16, 18, 47, 36), 2, fill=(112, 32, 54, 255))
    d.rectangle((16, 18, 47, 20), fill=(142, 46, 68, 255))
    d.rounded_rectangle((8, 36, 55, 61), 3, fill=(66, 24, 40, 255), outline=INK)
    d.rounded_rectangle((12, 38, 51, 54), 3, fill=(156, 44, 66, 255), outline=(92, 26, 44, 255))
    d.rectangle((15, 40, 48, 41), fill=(192, 72, 92, 255))
    im.alpha_composite(star(32, 47, 14, (92, 26, 44, 255), (72, 20, 36, 255)))
    d.rectangle((29, 55, 34, 59), fill=GOLD, outline=GOLD_DARK)
    return im


def full_case():
    """The same velvet box, with the star back where the dent was."""
    im = empty_case()
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((12, 38, 51, 54), 3, fill=(156, 44, 66, 255), outline=(92, 26, 44, 255))
    d.rectangle((15, 40, 48, 41), fill=(192, 72, 92, 255))
    im.alpha_composite(icons.crop((0, 16, 32, 48)).resize((22, 22), Image.LANCZOS).point(lambda v: v), (21, 34))
    out = Image.new("RGBA", (64, 64))
    for y in range(64):
        for x in range(64):
            p = im.getpixel((x, y))
            if p[3] > 128:
                out.putpixel((x, y), p[:3] + (255,))
    return out


def lantern(paper):
    """A round paper lantern on its loop, five shades of paper from the lit middle to the ribs. It hangs from (32, 40)."""
    im = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(im)
    deep, dark, mid, light, core = paper
    d.line((32, 40, 32, 43), fill=INK)
    d.ellipse((23, 44, 40, 59), fill=deep, outline=INK)
    d.ellipse((24, 45, 39, 58), fill=dark)
    d.ellipse((25, 46, 38, 57), fill=mid)
    d.ellipse((27, 47, 36, 56), fill=light)
    d.ellipse((29, 49, 34, 54), fill=core)
    for x0, x1, y in ((27, 36, 47), (25, 38, 50), (25, 38, 53), (27, 36, 56)):
        for x in range(x0, x1 + 1):
            p = im.getpixel((x, y))
            im.putpixel((x, y), dark if p in (mid, dark) else mid if p == light else light)
    d.rectangle((28, 43, 35, 44), fill=GOLD_DARK, outline=INK)
    d.rectangle((29, 59, 34, 60), fill=GOLD_DARK, outline=INK)
    d.line((31, 61, 31, 62), fill=deep)
    d.line((32, 61, 32, 63), fill=dark)
    return im


AMBER = ((158, 66, 28, 255), (206, 98, 36, 255), (240, 150, 56, 255), (252, 204, 104, 255), (255, 244, 196, 255))
ROSE = ((122, 30, 46, 255), (170, 48, 60, 255), (218, 84, 80, 255), (246, 146, 118, 255), (255, 226, 190, 255))
UNLIT = ((84, 58, 52, 255), (112, 80, 66, 255), (140, 104, 82, 255), (160, 124, 98, 255), (174, 140, 112, 255))


def police_badge():
    """A detective's wallet, open on the floor."""
    im = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(im)
    d.rounded_rectangle((8, 36, 55, 61), 3, fill=(38, 34, 44, 255), outline=INK)
    d.line((32, 37, 32, 60), fill=(20, 18, 26, 255), width=2)
    d.rectangle((11, 39, 29, 40), fill=(74, 68, 84, 255))
    d.rectangle((35, 39, 52, 40), fill=(74, 68, 84, 255))
    d.rectangle((36, 43, 51, 56), fill=(226, 232, 240, 255), outline=(120, 132, 156, 255))
    d.rectangle((38, 45, 42, 51), fill=(206, 158, 124, 255))
    d.rectangle((38, 45, 42, 46), fill=(84, 54, 40, 255))
    d.rectangle((44, 46, 49, 46), fill=(56, 76, 130, 255))
    d.rectangle((44, 49, 49, 49), fill=(120, 132, 156, 255))
    d.rectangle((38, 54, 49, 54), fill=(120, 132, 156, 255))
    im.alpha_composite(star(20, 49, 18, (236, 200, 96, 255), (164, 112, 40, 255)))
    d.rectangle((18, 48, 21, 51), fill=(56, 76, 130, 255))
    return im


def lost_tuba_case():
    im = Image.new("RGBA", (64, 64))
    d = ImageDraw.Draw(im)
    dark, mid, edge = (40, 34, 42, 255), (62, 54, 64, 255), (150, 112, 60, 255)
    d.rounded_rectangle((20, 6, 43, 34), 8, fill=dark, outline=INK)
    d.ellipse((8, 22, 55, 61), fill=dark, outline=INK)
    d.rounded_rectangle((24, 10, 39, 34), 5, fill=mid)
    d.ellipse((14, 28, 49, 56), fill=mid)
    d.line((32, 9, 32, 58), fill=dark, width=2)
    for y in (18, 32, 48):
        d.rectangle((29, y, 35, y + 3), fill=edge, outline=GOLD_DARK)
    d.rectangle((46, 36, 50, 46), fill=edge, outline=INK)
    return im


def shade_of(p):
    h, s, v = colorsys.rgb_to_hsv(p[0] / 255, p[1] / 255, p[2] / 255)
    return h * 360, s, v


CHARCOAL = [(22, 20, 26), (40, 37, 46), (58, 54, 66), (80, 74, 88)]
OXBLOOD = [(56, 14, 22), (92, 22, 30), (128, 32, 40), (164, 50, 52)]
SLATE = [(34, 38, 46), (50, 56, 66), (70, 78, 90), (94, 102, 114)]
SILVER = [(92, 92, 108), (136, 138, 154), (178, 182, 194), (214, 218, 226)]


def bruiser(p, in_hair, below_belt):
    """Rocco's build in black, with a red scarf over his head."""
    h, s, v = shade_of(p)
    if v < 0.13:
        return None
    if in_hair and not is_skin(p):
        return ramp(OXBLOOD, luminance(p), 14, 80)
    if 170 < h < 290:
        return ramp(SLATE, luminance(p), 20, 90)
    if (h < 16 or h > 345) and s > 0.6 and v < 0.75:
        return ramp(CHARCOAL, luminance(p), 20, 90)
    if v > 0.55 and s < 0.5:
        return ramp(CHARCOAL, luminance(p), 120, 250)
    return None


def enforcer(p, in_hair, below_belt):
    """Danny's build in a red hoodie, a dark vest and a grey cap."""
    h, s, v = shade_of(p)
    if v < 0.13:
        return None
    if in_hair and not is_skin(p):
        return ramp(SLATE, luminance(p), 14, 70)
    if 170 < h < 320:
        return ramp(CHARCOAL, luminance(p), 16, 70)
    if 26 < h < 50 and s > 0.72 and v > 0.4:
        return ramp(OXBLOOD, luminance(p), 60, 190)
    if 20 < h < 50 and s <= 0.8 and v > 0.3 and below_belt:
        return ramp(CHARCOAL, luminance(p), 60, 190)
    return None


def lieutenant(p, in_hair, below_belt):
    """The one who gives the orders: silver hair and a red blazer."""
    h, s, v = shade_of(p)
    if v < 0.13:
        return None
    if in_hair and not is_skin(p) and v < 0.62:
        return ramp(SILVER, luminance(p), 14, 90)
    if 170 < h < 330:
        return ramp(OXBLOOD, luminance(p), 16, 80)
    return None


def crew_frame(base, hair, rule, i):
    """A crouching fighter is shorter, and so is their hair."""
    im = frame_of(cast, base, i)
    top = im.getbbox()[1]
    hair_ends = top + hair * (H - top) / 58
    return recolor(im, lambda x, y, p: rule(p, y < hair_ends, y > top + (H - top) * 0.62))


rows = [
    mascot,
    lambda i: bandsman(cast, 9, i, tuba_case),
    lambda i: bandsman(extras, 9, i, tuba),
    lambda i: bandsman(extras, 7, i, drum),
    lambda i: bandsman(extras, 5, i, trumpet),
    vance,
    victor,
    child,
    lambda i: child(i, 4),
]
pieces = [badge_stand(True), badge_stand(False), fallen_mascot(), trunk(), chalk(*CHALK_ARROW), chalk(*CHALK_SNAKE), chalk(*CHALK_TALLY),
          empty_case(), police_badge(), lost_tuba_case(), lantern(AMBER), lantern(ROSE), lantern(UNLIT), full_case()]
crew = [(5, 7, bruiser), (4, 8, enforcer), (1, 17, lieutenant)]
FIGHTING = 20

sheet = Image.new("RGBA", (FRAMES * W, (len(rows) + 1) * H))
for r, draw in enumerate(rows):
    for i in range(FRAMES):
        sheet.paste(draw(i), (i * W, r * H))
for n, piece in enumerate(pieces):
    sheet.paste(piece, (n * 64, len(rows) * H))
sheet.save(CONTENT / "act1-story.png", optimize=True)
print("act1-story.png", sheet.size)

sheet = Image.new("RGBA", (FRAMES * W, 2 * len(crew) * H))
for r, (base, hair, rule) in enumerate(crew):
    for i in range(FRAMES):
        sheet.paste(crew_frame(base, hair, rule, i), (i * W, r * H))
        sheet.paste(crew_frame(FIGHTING + base, hair, rule, i), (i * W, (len(crew) + r) * H))
sheet.save(CONTENT / "act1-crew.png", optimize=True)
print("act1-crew.png", sheet.size)
