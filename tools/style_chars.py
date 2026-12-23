"""Original school characters. Drawn at 16x32, shipped on a 32x64 canvas."""
from __future__ import annotations

import os
from PIL import Image

# Sheet contract, also used by the renderer:
# Walk rows 0-13, 7 frames per direction: idle, breath, walk0-3, blink.
# Sit rows 14-27, 4 sit + 4 sit-blink.
# Expression rows 28-41, standing: 4 directions x happy, sleepy, chatty, confused.
# Expression rows 42-55, seated: same order.
WALK_FRAMES = 7
SIT_ROW = 14
EXPR_ROW = 28
SIT_EXPR_ROW = 42
CELL_W = 32
CELL_H = 64

INK_SHADOW = (72, 42, 28, 70)


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def px(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height and c is not None:
        img.putpixel((x, y), c)


def rect(img, x, y, w, h, c):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            px(img, xx, yy, c)


def darker(c, n=28):
    return tuple(max(0, v - n) if i < 3 else v for i, v in enumerate(c))


def lighter(c, n=22):
    return tuple(min(255, v + n) if i < 3 else v for i, v in enumerate(c))


def hue_shift(c, dr, dg, db):
    return (
        max(0, min(255, c[0] + dr)),
        max(0, min(255, c[1] + dg)),
        max(0, min(255, c[2] + db)),
        255,
    )


def hue_outline(c):
    r, g, b = c[0], c[1], c[2]
    return (max(52, int(r * 0.46)), max(32, int(g * 0.40)), max(28, int(b * 0.42)), 255)


def outline_sprite(img):
    src = img.copy()
    sp = src.load()
    dp = img.load()
    for y in range(img.height):
        for x in range(img.width):
            if sp[x, y][3] != 0:
                continue
            neigh = None
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < img.width and 0 <= ny < img.height and sp[nx, ny][3] > 200:
                    neigh = sp[nx, ny]
                    break
            if neigh is not None:
                dp[x, y] = hue_outline(neigh)
    return img


def ramp(base):
    """Four hue-shifted tones: shadow, base, mid, highlight."""
    shadow = hue_shift(darker(base, 36), -8, -4, 6)
    mid = hue_shift(lighter(base, 18), 6, 4, -4)
    hi = hue_shift(lighter(base, 40), 10, 8, -6)
    return shadow, base, mid, hi


# name, skin, hair, shirt, accent, hair, outfit, glasses, height, build, shoe
# height: 0 tall, 1 regular, 2 short. build: 0 slim, 1 regular, 2 broad.
LOOKS = [
    ("Maya", (241, 194, 155, 255), (59, 36, 28, 255), (58, 139, 104, 255), (246, 216, 135, 255), "braids", "cardigan", True, 1, 0, (92, 52, 40, 255)),
    ("Leo", (232, 179, 138, 255), (109, 63, 38, 255), (217, 155, 56, 255), (255, 240, 204, 255), "curls", "hoodie", False, 1, 1, (64, 48, 40, 255)),
    ("Pip", (247, 207, 176, 255), (201, 83, 67, 255), (212, 102, 114, 255), (248, 230, 194, 255), "bob", "skirt", False, 2, 0, (120, 64, 72, 255)),
    ("Toby", (198, 136, 91, 255), (44, 30, 25, 255), (76, 127, 176, 255), (244, 198, 106, 255), "spiky", "overalls", False, 0, 2, (48, 40, 36, 255)),
    ("Milo", (243, 201, 164, 255), (72, 59, 92, 255), (129, 116, 176, 255), (214, 208, 240, 255), "buns", "vest", False, 2, 0, (70, 58, 78, 255)),
    ("Zoe", (166, 107, 70, 255), (38, 26, 22, 255), (58, 155, 150, 255), (232, 93, 93, 255), "ponytail", "collar", False, 1, 1, (56, 40, 32, 255)),
    ("Hana", (245, 207, 168, 255), (35, 32, 46, 255), (72, 102, 155, 255), (240, 124, 124, 255), "sidepart", "cardigan", True, 1, 0, (60, 48, 64, 255)),
    ("Sam", (246, 200, 166, 255), (184, 90, 43, 255), (92, 140, 79, 255), (242, 221, 150, 255), "sidepart", "hoodie", False, 0, 1, (72, 52, 36, 255)),
    ("Cleo", (145, 88, 56, 255), (46, 29, 20, 255), (194, 87, 122, 255), (245, 210, 122, 255), "curls", "skirt", False, 1, 1, (88, 44, 52, 255)),
    ("Ben", (236, 192, 154, 255), (201, 147, 66, 255), (217, 122, 65, 255), (255, 242, 209, 255), "spiky", "collar", False, 1, 1, (52, 44, 40, 255)),
    ("Nora", (247, 213, 188, 255), (156, 120, 92, 255), (103, 153, 156, 255), (247, 229, 198, 255), "braids", "vest", False, 2, 0, (80, 60, 48, 255)),
    ("Jax", (212, 154, 106, 255), (58, 34, 24, 255), (166, 77, 93, 255), (242, 207, 102, 255), "buns", "overalls", False, 0, 2, (44, 36, 32, 255)),
    ("Harper", (241, 194, 155, 255), (90, 50, 30, 255), (90, 70, 140, 255), (240, 200, 120, 255), "bob", "blazer", True, 0, 1, (48, 32, 28, 255)),
    ("Barnaby", (232, 179, 138, 255), (60, 40, 30, 255), (70, 110, 90, 255), (240, 200, 120, 255), "sidepart", "blazer", True, 0, 2, (42, 30, 26, 255)),
]


def clump(img, x, y, w, h, tones):
    """Solid hair mass. No checkerboard edges; those read as noise."""
    shadow, base, mid, hi = tones
    for yy in range(h):
        for xx in range(w):
            px(img, x + xx, y + yy, base)
    if w > 1 and h > 1:
        px(img, x + 1, y + 1, hi)
        px(img, x, y + 1, mid)
        px(img, x + 1, y, mid)
        if w > 2:
            px(img, x + 2, y + 1, hi)
        px(img, x + w - 1, y + h - 1, shadow)
        if h > 2:
            px(img, x + w - 1, y + h - 2, shadow)


def draw_hair(img, style, tones, accent, facing, top, glasses_shift=0):
    shadow, base, mid, hi = tones
    # crown clumps shared, then style breaks the silhouette
    clump(img, 4, top, 4, 3, tones)
    clump(img, 7, top - 1, 4, 3, (shadow, mid, base, hi))
    clump(img, 5, top + 2, 6, 3, tones)
    if facing == "N":
        clump(img, 3, top + 2, 4, 5, tones)
        clump(img, 9, top + 2, 4, 5, (shadow, shadow, base, mid))
        clump(img, 5, top + 6, 6, 3, tones)
    elif facing == "S":
        # bangs leave a face window
        px(img, 4, top + 4, base)
        px(img, 5, top + 5, shadow)
        px(img, 10, top + 4, shadow)
        px(img, 11, top + 5, base)
        px(img, 6, top + 4, mid)
        px(img, 8, top + 4, base)
    else:
        back = 3 if facing == "E" else 9
        clump(img, back, top + 2, 4, 6, tones)
        px(img, 7 if facing == "E" else 8, top + 4, base)

    if style == "bob":
        clump(img, 2, top + 4, 3, 5, tones)
        clump(img, 11, top + 4, 3, 5, (shadow, shadow, base, mid))
    elif style == "ponytail":
        side = 12 if facing != "W" else 1
        clump(img, side, top + 3, 3, 4, tones)
        rect(img, side + (1 if facing != "W" else 0), top + 6, 2, 5, base)
        px(img, side + 1, top + 7, hi)
        px(img, side, top + 10, shadow)
        px(img, side + 1, top + 4, accent)
    elif style == "curls":
        for cx, cy in ((2, top + 2), (12, top + 2), (1, top + 5), (13, top + 5), (3, top + 8), (11, top + 8), (6, top - 2)):
            clump(img, cx, cy, 3, 3, tones)
    elif style == "braids":
        rect(img, 2, top + 5, 2, 8, base)
        rect(img, 12, top + 5, 2, 8, shadow)
        px(img, 2, top + 6, hi)
        px(img, 3, top + 8, mid)
        px(img, 12, top + 9, base)
        px(img, 2, top + 13, accent)
        px(img, 13, top + 13, accent)
    elif style == "buns":
        clump(img, 2, top - 2, 4, 4, tones)
        clump(img, 10, top - 2, 4, 4, (shadow, mid, base, hi))
        px(img, 3, top - 1, hi)
    elif style == "spiky":
        for sx, sy in ((4, top - 2), (6, top - 3), (8, top - 2), (10, top - 3), (11, top - 1)):
            px(img, sx, sy, base)
            px(img, sx, sy + 1, hi if sx < 8 else shadow)
        px(img, 7, top - 3, hi)
    elif style == "sidepart":
        # part line and a swept fringe
        rect(img, 6, top, 1, 4, shadow)
        clump(img, 3, top + 1, 4, 3, tones)
        clump(img, 8, top + 2, 5, 3, (shadow, base, mid, hi))
        px(img, 4, top + 4, hi)
        px(img, 11, top + 5, shadow)
    # bright rim on the upper-left of the hair mass
    px(img, 5, top, hi)
    px(img, 6, top, hi)
    px(img, 4, top + 1, mid)
    _ = glasses_shift


def draw_face(img, skin, facing, blink, expression, glasses, top):
    skin_sh = darker(skin, 22)
    brow = darker(skin, 48)
    white = (255, 252, 248, 255)
    iris = (42, 86, 72, 255)
    pupil = (22, 32, 28, 255)
    cheek = (214, 132, 120, 255)
    mouth = (168, 84, 78, 255)
    eye_y = top + 8

    if facing == "N":
        return

    def eye(x, closed=False, sleepy=False):
        if closed or blink:
            px(img, x, eye_y + 1, skin_sh)
            px(img, x + 1, eye_y + 1, brow)
            return
        if sleepy:
            px(img, x, eye_y + 1, white)
            px(img, x + 1, eye_y + 1, iris)
            px(img, x, eye_y, brow)
            return
        px(img, x, eye_y, white)
        px(img, x + 1, eye_y, iris)
        px(img, x, eye_y + 1, iris)
        px(img, x + 1, eye_y + 1, pupil)
        px(img, x, eye_y, (255, 255, 255, 255))
        px(img, x + 1, eye_y, lighter(iris, 40))

    sleepy = expression == "sleepy"
    if facing == "S":
        px(img, 5, eye_y - 1, brow)
        px(img, 6, eye_y - 1, brow)
        px(img, 9, eye_y - 1, brow)
        px(img, 10, eye_y - 1, brow)
        if expression == "confused":
            px(img, 5, eye_y - 2, brow)
            px(img, 10, eye_y - 1, brow)
        eye(5, sleepy=sleepy)
        eye(9, sleepy=sleepy)
        px(img, 4, eye_y + 2, cheek)
        px(img, 11, eye_y + 2, cheek)
        if expression == "happy":
            px(img, 7, eye_y + 3, mouth)
            px(img, 8, eye_y + 3, mouth)
            px(img, 6, eye_y + 2, mouth)
            px(img, 9, eye_y + 2, mouth)
        elif expression == "chatty":
            rect(img, 7, eye_y + 3, 2, 2, mouth)
            px(img, 7, eye_y + 4, darker(mouth, 20))
        elif expression == "confused":
            px(img, 6, eye_y + 3, mouth)
            px(img, 7, eye_y + 3, mouth)
            px(img, 8, eye_y + 2, mouth)
            px(img, 9, eye_y + 3, mouth)
        elif expression == "sleepy":
            rect(img, 7, eye_y + 3, 2, 1, skin_sh)
            px(img, 8, eye_y + 4, skin_sh)
        else:
            px(img, 7, eye_y + 3, mouth)
            px(img, 8, eye_y + 3, mouth)
        if glasses and not blink:
            for gx in (4, 5, 6, 9, 10, 11):
                px(img, gx, eye_y - 1, (78, 52, 40, 255))
            px(img, 4, eye_y, (78, 52, 40, 255))
            px(img, 11, eye_y, (78, 52, 40, 255))
            px(img, 7, eye_y, (78, 52, 40, 255))
            px(img, 8, eye_y, (78, 52, 40, 255))
    else:
        ex = 9 if facing == "E" else 5
        px(img, ex, eye_y - 1, brow)
        px(img, ex + 1, eye_y - 1, brow)
        eye(ex, sleepy=sleepy)
        px(img, 11 if facing == "E" else 4, eye_y + 1, skin)
        px(img, 10 if facing == "E" else 5, eye_y + 3, mouth if expression != "sleepy" else skin_sh)
        if glasses and not blink:
            px(img, ex - 1, eye_y, (78, 52, 40, 255))
            px(img, ex + 2, eye_y, (78, 52, 40, 255))


def draw_outfit(img, look, facing, walk, breath, seated):
    _name, skin, _hair, shirt, accent, _style, outfit, _glasses, height, build, shoe = look
    shirt_t = ramp(shirt)
    skin_sh = darker(skin, 18)
    pants = (62, 48, 58, 255) if outfit == "blazer" else (58, 46, 42, 255)
    pants_t = ramp(pants)
    shoe_hi = lighter(shoe, 24)
    top = 6 + height
    torso = top + 10 - (1 if breath else 0)
    slim = build == 0
    broad = build == 2
    left = 4 if not slim else 5
    right = 11 if not slim else 10
    if broad:
        left, right = 3, 12

    # legs and shoes, feet stay on y 29
    if seated:
        rect(img, 4, 24, 3, 3, pants_t[1])
        rect(img, 9, 24, 3, 3, pants_t[0])
        rect(img, 3, 27, 4, 2, shoe)
        rect(img, 9, 27, 4, 2, shoe)
        px(img, 3, 27, shoe_hi)
        if outfit == "skirt":
            rect(img, 3, 22, 10, 3, shirt_t[0])
            rect(img, 4, 22, 8, 1, shirt_t[2])
    else:
        # 4-frame walk: contact, pass, opposite contact, pass
        if walk == 0:
            rect(img, 4, 23, 3, 5, pants_t[1])
            rect(img, 9, 24, 3, 4, pants_t[0])
            rect(img, 3, 28, 4, 2, shoe)
            rect(img, 9, 28, 3, 2, shoe)
        elif walk == 2:
            rect(img, 4, 24, 3, 4, pants_t[0])
            rect(img, 9, 23, 3, 5, pants_t[1])
            rect(img, 4, 28, 3, 2, shoe)
            rect(img, 8, 28, 4, 2, shoe)
        else:
            rect(img, 5, 23, 2, 5, pants_t[1])
            rect(img, 9, 23, 2, 5, pants_t[0])
            rect(img, 4, 28, 3, 2, shoe)
            rect(img, 9, 28, 3, 2, shoe)
        px(img, 4, 28, shoe_hi)
        if outfit == "skirt":
            rect(img, 3, 21, 10, 3, shirt_t[0])
            rect(img, 4, 21, 8, 1, shirt_t[2])
            rect(img, 5, 24, 2, 3, skin)
            rect(img, 9, 24, 2, 3, skin_sh)

    # torso
    width = right - left + 1
    rect(img, left, torso, width, 6, shirt_t[1])
    rect(img, left, torso, width, 1, shirt_t[2])
    rect(img, left, torso + 5, width, 1, shirt_t[0])
    px(img, left + 1, torso + 1, shirt_t[3])
    px(img, right - 1, torso + 3, shirt_t[0])

    if outfit == "cardigan":
        rect(img, left, torso, 2, 6, shirt_t[0])
        rect(img, right - 1, torso, 2, 6, shirt_t[2])
        rect(img, 7, torso, 2, 5, accent)
        px(img, 7, torso + 2, lighter(accent, 20))
    elif outfit == "hoodie":
        rect(img, 5, torso - 1, 6, 2, shirt_t[0])
        rect(img, 6, torso + 3, 4, 2, shirt_t[0])
        px(img, 7, torso + 1, accent)
    elif outfit == "overalls":
        rect(img, left + 1, torso, 1, 4, accent)
        rect(img, right - 1, torso, 1, 4, accent)
        rect(img, left + 1, torso + 3, width - 2, 3, shirt_t[0])
        px(img, 7, torso + 4, GOLD)
    elif outfit == "collar":
        rect(img, 6, torso, 4, 1, (255, 246, 228, 255))
        px(img, 7, torso + 1, shirt_t[0])
        px(img, 8, torso + 2, shirt_t[0])
    elif outfit == "vest":
        rect(img, left + 1, torso, width - 2, 5, shirt_t[0])
        rect(img, left, torso + 1, 1, 4, (255, 246, 228, 255))
        rect(img, right, torso + 1, 1, 4, (236, 226, 206, 255))
        px(img, 7, torso + 2, accent)
    elif outfit == "blazer":
        rect(img, left, torso, 2, 6, shirt_t[0])
        rect(img, right - 1, torso, 2, 6, shirt_t[2])
        rect(img, 7, torso, 2, 6, accent)
        px(img, 7, torso + 1, lighter(accent, 24))
        rect(img, 6, torso, 4, 1, (255, 246, 228, 255))
    elif outfit == "skirt":
        rect(img, 7, torso + 1, 2, 3, accent)

    # belt
    if outfit in ("collar", "overalls", "blazer") and not seated:
        rect(img, left + 1, torso + 5, width - 2, 1, (92, 58, 36, 255))
        px(img, 8, torso + 5, (214, 164, 56, 255))

    # arms and sleeves, swing on walk frames
    swing = 0
    if walk == 0:
        swing = 1
    elif walk == 2:
        swing = -1
    arm_y = torso + 1 + (0 if swing >= 0 else 1)
    sleeve = shirt_t[0] if outfit in ("cardigan", "hoodie", "blazer", "collar") else skin
    if facing in ("E", "W"):
        ax = 11 if facing == "E" else 3
        rect(img, ax, arm_y, 2, 4, sleeve)
        px(img, ax, arm_y + 4, skin)
    else:
        rect(img, left - 1, arm_y + max(swing, 0), 2, 4, sleeve)
        rect(img, right, arm_y + max(-swing, 0), 2, 4, sleeve if outfit != "vest" else skin_sh)
        px(img, left - 1, arm_y + 4 + max(swing, 0), skin)
        px(img, right, arm_y + 4 + max(-swing, 0), skin_sh)

    # neck and head
    rect(img, 7, top + 9, 2, 2, skin)
    head_w = 8
    rect(img, 4, top + 3, head_w, 7, skin)
    rect(img, 5, top + 2, 6, 1, lighter(skin, 16))
    rect(img, 5, top + 9, 6, 1, skin_sh)
    px(img, 4, top + 4, lighter(skin, 10))
    px(img, 11, top + 8, skin_sh)
    return top


GOLD = (214, 164, 56, 255)


def soften_hair_edges(img):
    """Light fringe on hair-edge pixels so clusters are not hard stairs."""
    src = img.copy()
    sp = src.load()
    dp = img.load()
    for y in range(img.height):
        for x in range(img.width):
            c = sp[x, y]
            if c[3] < 200:
                continue
            # hair tends to sit in the upper half and is darker than skin
            if y > 28 or c[0] > 180:
                continue
            edge = False
            for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
                nx, ny = x + dx, y + dy
                if not (0 <= nx < img.width and 0 <= ny < img.height) or sp[nx, ny][3] < 40:
                    edge = True
                    break
            if edge:
                dp[x, y] = (c[0], c[1], c[2], 210)
    return img


def lift_to_canvas(small):
    """2x nearest scale keeps the full figure. Canvas is 32x64."""
    return small.resize((CELL_W, CELL_H), Image.NEAREST)


def draw_person(look, facing, frame, blink=False, seated=False, expression="neutral"):
    img = new(16, 32)
    skin = look[1]
    hair = ramp(look[2])
    height = look[8]
    breath = frame == 1 and not seated
    walk = -1
    if not seated and 2 <= frame <= 5:
        walk = frame - 2
    top = draw_outfit(img, look, facing, walk, breath, seated)
    draw_hair(img, look[5], hair, look[4], facing, top)
    draw_face(img, skin, facing, blink, expression, look[7], top)
    outline_sprite(img)
    rect(img, 4, 30, 8, 1, INK_SHADOW)
    rect(img, 5, 31, 6, 1, (72, 42, 28, 40))
    canvas = lift_to_canvas(img)
    paint_large_face(canvas, look, facing, blink, expression)
    rim_hair(canvas, look[2])
    soften_hair_edges(canvas)
    return canvas


def rim_hair(img, hair_base):
    """Bright upper-left rim on the enlarged hair mass."""
    hi = lighter(hair_base, 48)
    mid = lighter(hair_base, 22)
    src = img.copy()
    sp = src.load()
    for y in range(2, 30):
        for x in range(1, img.width - 1):
            c = sp[x, y]
            if c[3] < 200 or c[0] > 190:
                continue
            above = sp[x, y - 1]
            if above[3] < 40:
                px(img, x, y, hi)
            elif sp[x - 1, y][3] < 40:
                px(img, x, y, mid)


def paint_large_face(img, look, facing, blink, expression):
    if facing == "N":
        return
    skin = look[1]
    white = (255, 252, 248, 255)
    iris = (36, 92, 84, 255)
    pupil = (18, 28, 26, 255)
    brow = darker(skin, 50)
    # Face sits in the upper half of the 32x48 canvas after the lift crop.
    eye_y = 22
    if facing == "S":
        spots = (8, 18)
    elif facing == "E":
        spots = (18,)
    else:
        spots = (8,)
    for x in spots:
        if blink or expression == "sleepy":
            rect(img, x, eye_y + 2, 4, 1, brow)
            continue
        rect(img, x, eye_y, 4, 4, white)
        rect(img, x + 1, eye_y + 1, 2, 2, iris)
        px(img, x + 2, eye_y + 2, pupil)
        px(img, x, eye_y, (255, 255, 255, 255))
        px(img, x + 1, eye_y, lighter(iris, 50))
        rect(img, x, eye_y - 2, 4, 1, brow)
        if expression == "confused":
            px(img, x, eye_y - 3, brow)
        if expression == "happy":
            px(img, x + 1, eye_y + 4, (196, 96, 90, 255))


def build_character_sheet(out_dir):
    facings = ["N", "E", "S", "W"]
    expressions = ["happy", "sleepy", "chatty", "confused"]
    sheet = new(WALK_FRAMES * 4 * CELL_W, (SIT_EXPR_ROW + len(LOOKS)) * CELL_H)
    for row, look in enumerate(LOOKS):
        col = 0
        for facing in facings:
            frames = (
                (0, False, "neutral"),
                (1, False, "neutral"),
                (2, False, "neutral"),
                (3, False, "neutral"),
                (4, False, "neutral"),
                (5, False, "neutral"),
                (0, True, "neutral"),
            )
            for frame, blink, expr in frames:
                sheet.alpha_composite(draw_person(look, facing, frame, blink, False, expr), (col * CELL_W, row * CELL_H))
                col += 1
        for fi, facing in enumerate(facings):
            sheet.alpha_composite(draw_person(look, facing, 0, False, True), (fi * CELL_W, (SIT_ROW + row) * CELL_H))
            sheet.alpha_composite(draw_person(look, facing, 0, True, True), ((4 + fi) * CELL_W, (SIT_ROW + row) * CELL_H))
        for fi, facing in enumerate(facings):
            for ei, expr in enumerate(expressions):
                sheet.alpha_composite(
                    draw_person(look, facing, 0, False, False, expr),
                    ((fi * 4 + ei) * CELL_W, (EXPR_ROW + row) * CELL_H),
                )
                sheet.alpha_composite(
                    draw_person(look, facing, 0, False, True, expr),
                    ((fi * 4 + ei) * CELL_W, (SIT_EXPR_ROW + row) * CELL_H),
                )
    sheet.save(os.path.join(out_dir, "characters.png"))
