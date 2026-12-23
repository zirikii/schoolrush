"""Original School Rush pixel art. 16px tiles, 16x32 characters, hue outlines."""
from __future__ import annotations

import os
from PIL import Image

OUT = os.path.join(os.path.dirname(__file__), "..", "src", "SchoolRush", "Content")

# Shared ramps. Light comes from the upper left.
INK = (42, 24, 16, 255)
WOOD = ((92, 52, 28, 255), (138, 82, 40, 255), (181, 112, 56, 255), (214, 156, 86, 255), (240, 200, 128, 255))
PLANK = ((168, 108, 58, 255), (186, 124, 68, 255), (204, 142, 80, 255), (220, 160, 96, 255))
SEAM = (120, 72, 36, 255)
WALL = ((214, 176, 128, 255), (232, 206, 164, 255), (246, 228, 196, 255))
WAIN = ((120, 72, 36, 255), (156, 96, 48, 255), (188, 122, 64, 255), (220, 162, 96, 255))
HALL = ((168, 148, 118, 255), (196, 176, 142, 255), (220, 202, 168, 255), (140, 120, 94, 255))
LEAF = ((28, 72, 38, 255), (46, 112, 52, 255), (72, 148, 72, 255), (118, 184, 96, 255), (168, 214, 120, 255))
SKY = ((126, 186, 220, 255), (176, 220, 240, 255), (232, 246, 252, 255))
CREAM = (255, 246, 228, 255)
PARCH = (246, 230, 196, 255)
GOLD = ((168, 112, 32, 255), (214, 164, 56, 255), (240, 200, 90, 255), (255, 233, 160, 255))
BRICK = ((96, 40, 34, 255), (140, 58, 48, 255), (176, 78, 62, 255), (204, 108, 84, 255))
GRASS = ((46, 104, 48, 255), (62, 128, 56, 255), (86, 154, 68, 255), (124, 184, 88, 255))
PATH = ((140, 104, 62, 255), (176, 138, 84, 255), (206, 172, 112, 255), (228, 198, 140, 255))


def new(w, h):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def px(img, x, y, c):
    if 0 <= x < img.width and 0 <= y < img.height:
        img.putpixel((x, y), c)


def rect(img, x, y, w, h, c):
    for yy in range(y, y + h):
        for xx in range(x, x + w):
            px(img, xx, yy, c)


def blit(dst, src, x, y):
    dst.alpha_composite(src, (x, y))


def darker(c, n=28):
    return tuple(max(0, v - n) if i < 3 else v for i, v in enumerate(c))


def lighter(c, n=22):
    return tuple(min(255, v + n) if i < 3 else v for i, v in enumerate(c))


def hue_outline(c):
    r, g, b = c[0], c[1], c[2]
    return (max(24, r // 3), max(14, g // 4), max(12, b // 5), 255)


def outline_sprite(img, fallback=INK):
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
                dp[x, y] = hue_outline(neigh) if neigh[3] > 200 else fallback
    return img


def tile_plank(variant: int) -> Image.Image:
    img = new(16, 16)
    base = PLANK[variant % 4]
    rect(img, 0, 0, 16, 16, base)
    # horizontal boards; seams continue across tiles
    for y in (0, 5, 10, 15):
        rect(img, 0, y, 16, 1, SEAM)
    for y in (1, 6, 11):
        rect(img, 0, y, 16, 1, lighter(base, 16))
    joints = ((4, 2), (12, 7), (7, 12), (2, 2))
    jx, jy = joints[variant % 4]
    rect(img, jx, jy, 1, 3, darker(base, 28))
    px(img, (jx + 1) % 16, jy + 1, lighter(base, 10))
    for x in range(1, 15, 4):
        px(img, (x + variant) % 16, 3, darker(base, 14))
        px(img, (x + 2) % 16, 8, lighter(base, 8))
    kx, ky = 5 + variant, 8
    px(img, kx, ky, darker(base, 36))
    px(img, kx + 1, ky, darker(base, 18))
    return img


def tile_hall(variant: int) -> Image.Image:
    img = new(16, 16)
    a = HALL[1] if variant % 2 == 0 else HALL[0]
    b = HALL[0] if variant % 2 == 0 else HALL[1]
    rect(img, 0, 0, 16, 16, HALL[3])
    rect(img, 1, 1, 6, 6, a)
    rect(img, 9, 1, 6, 6, b)
    rect(img, 1, 9, 6, 6, b)
    rect(img, 9, 9, 6, 6, a)
    rect(img, 1, 1, 6, 1, HALL[2])
    rect(img, 9, 9, 6, 1, HALL[2])
    px(img, 3, 3, lighter(a, 14))
    px(img, 12, 12, darker(b, 12))
    return img


def tile_wall() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL[1])
    for y in range(1, 16, 4):
        rect(img, 0, y, 16, 1, WALL[0])
        px(img, 3, y + 1, WALL[2])
        px(img, 11, y + 2, WALL[2])
    rect(img, 0, 0, 16, 1, WALL[2])
    rect(img, 0, 15, 16, 1, WALL[0])
    return img


def tile_wainscot() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WAIN[2])
    rect(img, 0, 0, 16, 2, WAIN[3])
    rect(img, 0, 2, 16, 1, WAIN[1])
    rect(img, 1, 4, 14, 8, WAIN[1])
    rect(img, 2, 5, 12, 1, WAIN[3])
    rect(img, 2, 10, 12, 1, WAIN[0])
    rect(img, 7, 5, 1, 6, WAIN[0])
    rect(img, 0, 13, 16, 3, WAIN[0])
    rect(img, 0, 13, 16, 1, WAIN[2])
    return img


def tile_window() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL[1])
    rect(img, 0, 1, 2, 13, (148, 62, 54, 255))
    rect(img, 14, 1, 2, 13, (120, 48, 42, 255))
    px(img, 1, 2, (196, 96, 82, 255))
    rect(img, 2, 1, 12, 12, WOOD[1])
    rect(img, 3, 2, 10, 10, SKY[0])
    rect(img, 3, 2, 10, 4, SKY[1])
    rect(img, 7, 2, 2, 10, WOOD[0])
    rect(img, 3, 6, 10, 1, WOOD[0])
    px(img, 4, 3, SKY[2])
    px(img, 5, 4, CREAM)
    rect(img, 2, 13, 12, 2, WOOD[2])
    rect(img, 2, 13, 12, 1, WOOD[4])
    return img


def tile_board_wall() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL[1])
    rect(img, 0, 1, 16, 13, WOOD[0])
    rect(img, 1, 2, 14, 11, (36, 84, 58, 255))
    rect(img, 1, 2, 14, 1, (62, 118, 82, 255))
    rect(img, 2, 5, 8, 1, CREAM)
    rect(img, 2, 8, 10, 1, GOLD[2])
    rect(img, 2, 11, 6, 1, SKY[1])
    px(img, 12, 6, (220, 96, 88, 255))
    rect(img, 1, 13, 14, 2, WOOD[2])
    return img


def tile_poster(kind: int) -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL[1])
    colors = [(176, 72, 62, 255), (52, 96, 148, 255), (196, 140, 56, 255)]
    c = colors[kind % 3]
    rect(img, 3, 1, 10, 13, WOOD[0])
    rect(img, 4, 2, 8, 11, c)
    rect(img, 5, 4, 6, 1, CREAM)
    rect(img, 5, 7, 4, 1, CREAM)
    px(img, 8, 10, GOLD[3])
    return img


def tile_clock() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL[1])
    rect(img, 3, 2, 10, 10, WOOD[0])
    rect(img, 4, 3, 8, 8, CREAM)
    rect(img, 4, 3, 8, 1, (255, 255, 255, 255))
    px(img, 8, 7, INK)
    rect(img, 8, 4, 1, 3, INK)
    rect(img, 8, 7, 3, 1, INK)
    px(img, 8, 1, WOOD[0])
    return img


def tile_rug_half(right: bool) -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 2, 16, 12, (112, 40, 40, 255))
    rect(img, 0, 3, 16, 10, (168, 68, 60, 255))
    rect(img, 0, 5, 16, 6, (140, 52, 52, 255))
    if not right:
        rect(img, 2, 6, 14, 4, GOLD[2])
        rect(img, 4, 7, 12, 2, GOLD[3])
    else:
        rect(img, 0, 6, 14, 4, GOLD[2])
        rect(img, 0, 7, 12, 2, GOLD[3])
        px(img, 8, 8, CREAM)
    return img


def shadow(img, x, y, w):
    rect(img, x, y, w, 1, (42, 24, 16, 70))
    rect(img, x + 1, y + 1, max(1, w - 2), 1, (42, 24, 16, 40))


def furniture_desk(facing: str) -> Image.Image:
    img = new(16, 24)
    shadow(img, 2, 21, 12)
    # chair sits with the desk; the backrest shows on the far side of the facing
    chair_y = 4 if facing == "S" else 14 if facing == "N" else 8
    rect(img, 5, chair_y, 6, 5, WOOD[0])
    rect(img, 6, chair_y + 1, 4, 3, WOOD[2])
    rect(img, 6, chair_y + 1, 4, 1, WOOD[4])
    # top plane and front apron
    rect(img, 1, 9, 14, 4, WOOD[3])
    rect(img, 1, 9, 14, 1, WOOD[4])
    rect(img, 1, 13, 14, 5, WOOD[1])
    rect(img, 2, 14, 12, 1, WOOD[2])
    rect(img, 2, 18, 2, 3, WOOD[0])
    rect(img, 12, 18, 2, 3, WOOD[0])
    rect(img, 3, 10, 5, 2, CREAM)
    px(img, 4, 10, (170, 170, 180, 255))
    rect(img, 9, 11, 4, 1, WOOD[0])
    px(img, 12, 10, (52, 96, 148, 255))
    if facing == "E":
        rect(img, 13, 10, 2, 6, WOOD[4])
    elif facing == "W":
        rect(img, 1, 10, 2, 6, WOOD[4])
    return outline_sprite(img)


def furniture_board(facing: str) -> Image.Image:
    img = new(16, 24)
    shadow(img, 2, 21, 12)
    rect(img, 1, 1, 14, 16, WOOD[0])
    rect(img, 2, 2, 12, 13, (32, 78, 54, 255))
    rect(img, 2, 2, 12, 1, (64, 120, 84, 255))
    rect(img, 3, 5, 7, 1, CREAM)
    rect(img, 3, 8, 9, 1, GOLD[2])
    rect(img, 3, 11, 5, 1, SKY[1])
    px(img, 11, 6, (220, 96, 88, 255))
    rect(img, 2, 15, 12, 2, WOOD[2])
    rect(img, 3, 15, 3, 1, CREAM)
    if facing == "E":
        rect(img, 13, 6, 2, 6, WOOD[3])
    elif facing == "W":
        rect(img, 1, 6, 2, 6, WOOD[3])
    return outline_sprite(img)


def furniture_books(facing: str) -> Image.Image:
    img = new(16, 24)
    shadow(img, 2, 21, 12)
    rect(img, 1, 2, 14, 18, WOOD[0])
    rect(img, 2, 3, 12, 16, WOOD[1])
    rect(img, 2, 3, 12, 1, WOOD[3])
    books = [(176, 72, 62, 255), (52, 96, 148, 255), GOLD[2], (62, 128, 72, 255), (122, 80, 136, 255), (90, 144, 188, 255)]
    for i, c in enumerate(books):
        x = 3 + i * 2
        h = 5 + (i % 3)
        rect(img, x, 5, 1, h, c)
        px(img, x, 5, lighter(c, 28))
    rect(img, 3, 12, 10, 1, WOOD[0])
    for i, c in enumerate(books[:5]):
        rect(img, 3 + i * 2, 14, 2, 4, c)
        px(img, 3 + i * 2, 14, lighter(c, 20))
    if facing in ("E", "W"):
        rect(img, 2 if facing == "W" else 13, 3, 1, 15, WOOD[3])
    return outline_sprite(img)


def furniture_plant() -> Image.Image:
    img = new(16, 24)
    shadow(img, 3, 21, 10)
    rect(img, 4, 15, 8, 6, (140, 72, 40, 255))
    rect(img, 5, 15, 6, 1, (196, 112, 64, 255))
    rect(img, 5, 19, 6, 1, (96, 48, 28, 255))
    rect(img, 7, 11, 2, 5, LEAF[1])
    # leaf clusters, not rectangles
    for x, y, c in (
        (4, 8, LEAF[2]), (5, 7, LEAF[2]), (6, 8, LEAF[3]), (3, 9, LEAF[1]),
        (8, 6, LEAF[3]), (9, 5, LEAF[3]), (10, 6, LEAF[2]), (11, 7, LEAF[1]),
        (6, 4, LEAF[2]), (7, 3, LEAF[3]), (8, 4, LEAF[4]), (5, 5, LEAF[2]),
        (9, 8, LEAF[2]), (7, 7, LEAF[4]), (4, 6, LEAF[1]), (10, 9, LEAF[0]),
    ):
        px(img, x, y, c)
        px(img, x + 1, y, c)
        px(img, x, y + 1, darker(c, 16))
    return outline_sprite(img)


def furniture_espresso(facing: str) -> Image.Image:
    img = new(16, 24)
    shadow(img, 2, 21, 12)
    rect(img, 1, 12, 14, 3, WOOD[3])
    rect(img, 1, 12, 14, 1, WOOD[4])
    rect(img, 1, 15, 14, 5, WOOD[1])
    rect(img, 2, 19, 2, 2, WOOD[0])
    rect(img, 12, 19, 2, 2, WOOD[0])
    rect(img, 3, 4, 7, 8, (214, 206, 190, 255))
    rect(img, 3, 4, 7, 1, CREAM)
    rect(img, 5, 6, 3, 3, WOOD[0])
    rect(img, 11, 8, 3, 4, (196, 132, 64, 255))
    px(img, 12, 7, CREAM)
    px(img, 6, 2, (236, 230, 220, 255))
    px(img, 7, 1, (236, 230, 220, 180))
    if facing in ("E", "W"):
        rect(img, 2, 13, 12, 1, WOOD[4])
    return outline_sprite(img)


def furniture_fan(facing: str) -> Image.Image:
    img = new(16, 24)
    shadow(img, 3, 21, 10)
    rect(img, 7, 14, 2, 6, (90, 110, 128, 255))
    rect(img, 5, 19, 6, 2, (70, 86, 102, 255))
    rect(img, 2, 3, 12, 12, (90, 104, 118, 255))
    rect(img, 3, 4, 10, 10, (206, 200, 188, 255))
    rect(img, 7, 8, 2, 2, (70, 86, 102, 255))
    if facing in ("E", "W"):
        rect(img, 4, 8, 8, 2, (122, 144, 164, 255))
    else:
        rect(img, 7, 5, 2, 8, (122, 144, 164, 255))
    px(img, 5, 6, (160, 176, 190, 255))
    return outline_sprite(img)


def furniture_divider(facing: str) -> Image.Image:
    img = new(16, 24)
    shadow(img, 2, 21, 12)
    if facing in ("N", "S"):
        rect(img, 1, 3, 14, 17, WOOD[0])
        rect(img, 2, 4, 12, 15, WOOD[2])
        rect(img, 2, 4, 12, 1, WOOD[4])
        rect(img, 5, 5, 1, 13, WOOD[0])
        rect(img, 10, 5, 1, 13, WOOD[0])
        rect(img, 3, 7, 2, 3, WALL[2])
        rect(img, 6, 7, 3, 3, WALL[2])
        rect(img, 11, 7, 2, 3, WALL[2])
    else:
        rect(img, 5, 2, 6, 18, WOOD[0])
        rect(img, 6, 3, 4, 16, WOOD[2])
        rect(img, 6, 3, 4, 1, WOOD[4])
        rect(img, 7, 5, 2, 12, WOOD[0])
    return outline_sprite(img)


def furniture_bench(facing: str) -> Image.Image:
    img = new(16, 24)
    shadow(img, 1, 21, 14)
    rect(img, 1, 9, 14, 3, WOOD[3])
    rect(img, 1, 9, 14, 1, WOOD[4])
    rect(img, 1, 12, 14, 4, WOOD[1])
    rect(img, 2, 16, 2, 4, WOOD[0])
    rect(img, 12, 16, 2, 4, WOOD[0])
    rect(img, 3, 6, 4, 3, CREAM)
    rect(img, 9, 6, 4, 3, CREAM)
    if facing in ("E", "W"):
        rect(img, 2, 10, 12, 1, WOOD[4])
    return outline_sprite(img)


FURN = {
    "desk": furniture_desk,
    "whiteboard": furniture_board,
    "bookshelf": furniture_books,
    "plant": lambda facing: furniture_plant(),
    "espresso": furniture_espresso,
    "fan": furniture_fan,
    "divider": furniture_divider,
    "bench": furniture_bench,
}


def oval(img, x, y, w, h, c):
    for yy in range(h):
        inset = 1 if yy in (0, h - 1) else 0
        if h > 6 and yy in (1, h - 2):
            inset = 0
        rect(img, x + inset, y + yy, w - inset * 2, 1, c)


def _stamp(img, rows, pal, oy=0):
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != "." and ch in pal:
                px(img, x, y + oy, pal[ch])


def draw_person(skin, hair, shirt, accent, style, facing, frame, blink, teacher=False, glasses=False, seated=False):
    """Original 16x32 school sprite. Fill stays inside the outline margin."""
    img = new(16, 32)
    skin_hi = lighter(skin, 18)
    skin_sh = darker(skin, 24)
    hair_hi = lighter(hair, 32)
    hair_sh = darker(hair, 28)
    shirt_hi = lighter(shirt, 22)
    shirt_sh = darker(shirt, 28)
    pants = (62, 48, 58, 255) if teacher else (54, 42, 40, 255)
    pants_sh = darker(pants, 20)
    shoe = (56, 34, 24, 255)
    shoe_hi = lighter(shoe, 22)
    iris = (36, 72, 64, 255)
    pupil = (16, 24, 22, 255)
    pal = {
        "s": skin, "h": skin_hi, "d": skin_sh,
        "t": shirt, "u": shirt_hi, "v": shirt_sh, "a": accent,
        "p": pants, "q": pants_sh, "e": shoe, "f": shoe_hi,
        "w": (255, 252, 248, 255), "i": iris, "k": pupil,
        "c": (214, 132, 120, 255), "m": (168, 84, 78, 255),
        "H": hair, "D": hair_sh, "L": hair_hi, "g": (48, 36, 32, 255),
    }
    step = 0 if seated else frame

    if facing == "S":
        body = [
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            ".....ssssss.....",
            "....shhhhhhs....",
            "....shssssds....",
            "....ssssssss....",
            "....ssssssss....",
            "....sdssssds....",
            ".....ssssss.....",
            "......ssss......",
            ".....tttttt.....",
            "....uttttttv....",
            "...stuttttvts...",
            "...sdttttttvs...",
            "....tvvvvvvt....",
            ".....pp..pp.....",
            ".....pp..pp.....",
            ".....pq..qp.....",
            ".....ee..ee.....",
            ".....ff..ff.....",
            "................",
            "................",
        ]
        # body rows 16 and 17 are the arms; keep them joined to the torso
        body[16] = "...sstttttttss.."
        body[17] = "...sdttttttvvs.."
        if seated:
            body[19] = "....ppp..ppp...."
            body[20] = "...ppp....ppp..."
            body[21] = "..eeee....eeee.."
            body[22] = "..ffff....ffff.."
            body[23] = "................"
        elif step == 1:
            body[16] = "..ssstttttttss.."
            body[17] = "...sdttttttvsss."
            body[19] = "....ppp..pp....."
            body[20] = "....pp....qq...."
            body[21] = "....pq.....q...."
            body[22] = "...eee....ee...."
            body[23] = "...ff.....ff...."
        elif step == 2:
            body[16] = "...sstttttttsss."
            body[17] = "..sssdttttttvs.."
            body[19] = ".....pp..ppp...."
            body[20] = ".....qq....pp..."
            body[21] = ".....q.....qp..."
            body[22] = ".....ee....eee.."
            body[23] = ".....ff.....ff.."
        _stamp(img, body, pal, oy=6)
        # face sits in the head window
        if blink:
            px(img, 5, 15, skin_sh)
            px(img, 6, 15, skin_sh)
            px(img, 9, 15, skin_sh)
            px(img, 10, 15, skin_sh)
        else:
            px(img, 5, 14, pal["w"])
            px(img, 6, 14, iris)
            px(img, 5, 15, pal["w"])
            px(img, 6, 15, pupil)
            px(img, 9, 14, pal["w"])
            px(img, 10, 14, iris)
            px(img, 9, 15, pal["w"])
            px(img, 10, 15, pupil)
            px(img, 4, 16, pal["c"])
            px(img, 11, 16, pal["c"])
            px(img, 7, 17, pal["m"])
            px(img, 8, 17, pal["m"])
        if glasses and not blink:
            # thin rims; the iris stays visible
            px(img, 4, 13, pal["g"])
            px(img, 5, 13, pal["g"])
            px(img, 6, 13, pal["g"])
            px(img, 9, 13, pal["g"])
            px(img, 10, 13, pal["g"])
            px(img, 11, 13, pal["g"])
            px(img, 4, 14, pal["g"])
            px(img, 11, 14, pal["g"])
            px(img, 7, 14, pal["g"])
            px(img, 8, 14, pal["g"])
        if teacher:
            rect(img, 6, 20, 4, 1, accent)
            rect(img, 7, 21, 2, 3, darker(accent, 18))
        _hair_front(img, style, pal, accent, facing)
    elif facing == "N":
        body = [
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            ".....HHHHHH.....",
            "....HHHHHHHH....",
            "....HHHHHHHH....",
            "....HHHHHHHH....",
            "....HHHHHHHH....",
            ".....HHHHHH.....",
            "......ssss......",
            ".....tttttt.....",
            "....uttttttv....",
            "...stttttttts...",
            "...sdttttttvs...",
            "....tvvvvvvt....",
            ".....pp..pp.....",
            ".....pp..pp.....",
            ".....pq..qp.....",
            ".....ee..ee.....",
            ".....ff..ff.....",
            "................",
            "................",
            "................",
        ]
        if seated:
            body[18] = "....ppp..ppp...."
            body[19] = "....pp....pp...."
            body[20] = "...eee....eee..."
            body[21] = "...fff....fff..."
            body[22] = "................"
        elif step == 1:
            body[15] = "..sstttttttts..."
            body[18] = "....ppp..pp....."
            body[19] = "....pp....qq...."
            body[21] = "...eee....ee...."
        elif step == 2:
            body[15] = "...sttttttttss.."
            body[18] = ".....pp..ppp...."
            body[19] = ".....qq....pp..."
            body[21] = ".....ee....eee.."
        _stamp(img, body, pal, oy=6)
        _hair_back(img, style, pal, accent)
    else:
        east = facing == "E"
        body = [
            "................",
            "................",
            "................",
            "................",
            "................",
            "................",
            "......sssss.....",
            ".....shhhhds....",
            ".....shsssds....",
            ".....sssssss....",
            ".....sssssds....",
            "......sssdd.....",
            ".......ss.......",
            "......tttt......",
            ".....uttttv.....",
            ".....stttvs.....",
            ".....stttvs.....",
            "......vvvv......",
            "......pp.p......",
            "......pp.p......",
            "......pq.q......",
            "......ee.e......",
            "......ff.f......",
            "................",
            "................",
            "................",
        ]
        if seated:
            body[18] = ".....pppppp....."
            body[19] = "....ppp..ppp...."
            body[20] = "...eeee..eeee..."
            body[21] = "...ffff...fff..."
            body[22] = "................"
        elif step == 1:
            body[15] = "....sstttvs....."
            body[18] = ".....ppp.p......"
            body[20] = ".....pq..q......"
            body[21] = "....eee..e......"
        elif step == 2:
            body[15] = ".....stttvss...."
            body[18] = "......p.ppp....."
            body[20] = "......q..qp....."
            body[21] = "......e..eee...."
        if not east:
            body = [row[::-1] for row in body]
        _stamp(img, body, pal, oy=6)
        eye_x = 9 if east else 6
        if blink:
            px(img, eye_x, 15, skin_sh)
            px(img, eye_x + (1 if east else -1), 15, skin_sh)
        else:
            px(img, eye_x, 14, pal["w"] if east else iris)
            px(img, eye_x + (1 if east else -1), 14, iris if east else pal["w"])
            px(img, eye_x, 15, pal["w"] if east else pupil)
            px(img, eye_x + (1 if east else -1), 15, pupil if east else pal["w"])
            px(img, 10 if east else 5, 16, pal["c"])
            # nose and chin so the profile reads at game scale
            px(img, 11 if east else 4, 15, skin)
            px(img, 11 if east else 4, 16, skin_sh)
            px(img, 9 if east else 6, 17, skin_sh)
        if glasses and not blink:
            px(img, eye_x - (1 if east else -1), 14, pal["g"])
            px(img, eye_x + (2 if east else -2), 14, pal["g"])
            px(img, eye_x, 13, pal["g"])
        if teacher:
            px(img, 8, 20, accent)
            px(img, 7, 21, accent)
        _hair_side(img, style, pal, accent, east)

    outline_sprite(img)
    rect(img, 4, 30, 8, 1, (42, 24, 16, 70))
    rect(img, 5, 31, 6, 1, (42, 24, 16, 40))
    return img


def _hair_front(img, style, pal, accent, facing):
    H, D, L = pal["H"], pal["D"], pal["L"]
    # crown and bangs; clusters break the head edge
    crown = [
        (5, 6, L), (6, 5, H), (7, 5, L), (8, 5, H), (9, 5, H), (10, 6, D),
        (4, 7, H), (5, 7, L), (6, 6, L), (7, 6, H), (8, 6, L), (9, 6, H), (10, 7, D), (11, 7, D),
        (3, 8, H), (4, 8, L), (5, 8, H), (10, 8, D), (11, 8, D), (12, 8, D),
        (3, 9, H), (4, 9, H), (11, 9, D), (12, 9, D),
        (3, 10, H), (12, 10, D),
        (4, 11, H), (5, 11, H), (6, 11, D), (9, 11, H), (10, 11, D), (11, 11, D),
        (5, 12, H), (6, 12, H), (9, 12, D), (10, 12, D),
    ]
    for x, y, c in crown:
        px(img, x, y, c)
    if style == "spiky":
        for x, y, c in ((4, 4, H), (6, 3, L), (7, 4, H), (9, 3, H), (11, 4, D), (8, 4, L)):
            px(img, x, y, c)
    elif style == "braids":
        rect(img, 2, 12, 2, 7, H)
        rect(img, 12, 12, 2, 7, D)
        px(img, 2, 13, L)
        px(img, 3, 16, D)
        px(img, 12, 16, H)
        px(img, 2, 19, accent)
        px(img, 13, 19, accent)
    elif style == "ponytail":
        rect(img, 12, 8, 2, 3, H)
        rect(img, 13, 10, 2, 6, D)
        px(img, 13, 11, L)
        px(img, 14, 15, H)
    elif style == "curls":
        for x, y, c in ((2, 8, H), (2, 10, D), (3, 12, H), (13, 8, D), (13, 10, H), (12, 12, D), (4, 5, L), (11, 5, H), (7, 4, L)):
            px(img, x, y, c)
        px(img, 2, 9, L)
        px(img, 13, 9, D)
    elif style == "fluffy":
        for x, y, c in ((3, 6, H), (2, 8, L), (12, 6, D), (13, 8, H), (4, 4, L), (8, 4, H), (11, 4, D), (6, 4, L)):
            px(img, x, y, c)
    else:
        rect(img, 3, 11, 1, 3, H)
        rect(img, 12, 11, 1, 3, D)
        px(img, 4, 13, H)
        px(img, 11, 13, D)


def _hair_back(img, style, pal, accent):
    H, D, L = pal["H"], pal["D"], pal["L"]
    rect(img, 5, 6, 6, 1, L)
    rect(img, 4, 7, 8, 2, H)
    rect(img, 4, 9, 3, 4, L)
    rect(img, 9, 9, 3, 5, D)
    rect(img, 5, 13, 6, 2, H)
    px(img, 6, 8, L)
    px(img, 10, 12, D)
    if style == "braids":
        rect(img, 2, 11, 2, 8, H)
        rect(img, 12, 11, 2, 8, D)
        px(img, 2, 19, accent)
        px(img, 13, 19, accent)
    elif style == "ponytail":
        rect(img, 7, 14, 3, 6, H)
        px(img, 8, 15, L)
        px(img, 9, 19, D)
    elif style == "spiky":
        px(img, 5, 4, H)
        px(img, 7, 3, L)
        px(img, 9, 4, H)
        px(img, 11, 5, D)
    elif style == "curls":
        px(img, 3, 8, H)
        px(img, 12, 8, D)
        px(img, 2, 10, L)
        px(img, 13, 11, D)
        px(img, 3, 13, H)
        px(img, 12, 13, D)
    elif style == "fluffy":
        px(img, 3, 7, H)
        px(img, 12, 7, D)
        px(img, 4, 5, L)
        px(img, 11, 5, H)
        px(img, 7, 4, L)
    else:
        rect(img, 4, 12, 1, 3, H)
        rect(img, 11, 12, 1, 3, D)


def _hair_side(img, style, pal, accent, east):
    H, D, L = pal["H"], pal["D"], pal["L"]

    def put(x, y, c):
        px(img, x if east else 15 - x, y, c)

    for x, y, c in (
        (6, 5, L), (7, 5, H), (8, 5, H), (9, 6, D),
        (5, 6, H), (6, 6, L), (7, 6, L), (8, 6, H), (10, 7, D),
        (4, 7, H), (5, 7, L), (6, 7, H), (10, 8, D), (11, 8, D),
        (4, 8, H), (5, 8, H), (11, 9, D),
        (4, 9, H), (5, 9, D), (10, 10, D),
        (5, 10, H), (6, 11, H), (9, 11, D),
        (7, 12, H), (8, 12, D),
    ):
        put(x, y, c)
    # bang over the forehead, face stays open toward the facing edge
    put(8, 11, H)
    put(9, 12, D)
    if style == "spiky":
        put(6, 3, L)
        put(8, 3, H)
        put(10, 4, D)
    elif style == "braids":
        put(4, 12, H)
        put(3, 14, D)
        put(4, 16, H)
        put(3, 18, accent)
    elif style == "ponytail":
        put(3, 9, H)
        put(2, 11, D)
        put(3, 14, H)
        put(2, 16, D)
    elif style == "curls":
        put(3, 7, H)
        put(3, 9, L)
        put(4, 11, D)
        put(11, 6, D)
    elif style == "fluffy":
        put(4, 5, L)
        put(3, 8, H)
        put(11, 5, D)
        put(7, 4, L)
    else:
        put(4, 11, H)
        put(5, 12, D)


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


def build_tiles():
    sheet = new(256, 128)
    makers = [
        tile_plank(0), tile_plank(1), tile_plank(2), tile_plank(3),
        tile_hall(0), tile_hall(1), tile_wall(), tile_wainscot(),
        tile_window(), tile_board_wall(), tile_poster(0), tile_poster(1),
        tile_poster(2), tile_clock(), tile_rug_half(False), tile_rug_half(True),
    ]
    for i, t in enumerate(makers):
        blit(sheet, t, (i % 16) * 16, (i // 16) * 16)
    sheet.save(os.path.join(OUT, "tiles.png"))

    props = new(128, 160)
    for i in range(4):
        blit(props, locker(i), i * 16, 0)
    blit(props, door(), 64, 0)
    blit(props, bell(), 80, 0)
    blit(props, notice(), 96, 0)
    blit(props, trophy(), 0, 32)
    blit(props, globe(), 32, 32)
    blit(props, lamp(), 48, 32)
    blit(props, teacher_desk(), 64, 32)
    blit(props, hall_window(), 96, 32)
    blit(props, cubby(), 0, 64)
    blit(props, art_table(), 32, 64)
    blit(props, wall_art(), 64, 64)
    props.save(os.path.join(OUT, "props.png"))


def locker(kind: int) -> Image.Image:
    img = new(16, 24)
    colors = [(176, 72, 62, 255), (52, 96, 148, 255), (52, 120, 78, 255), (196, 140, 56, 255)]
    c = colors[kind % 4]
    rect(img, 1, 0, 14, 23, darker(c, 30))
    rect(img, 2, 1, 12, 21, c)
    rect(img, 2, 1, 12, 1, lighter(c, 28))
    rect(img, 3, 4, 10, 1, lighter(c, 16))
    rect(img, 4, 6, 6, 1, darker(c, 22))
    rect(img, 4, 8, 6, 1, darker(c, 22))
    rect(img, 3, 10, 10, 1, darker(c, 18))
    rect(img, 3, 16, 10, 1, darker(c, 18))
    rect(img, 4, 18, 8, 1, lighter(c, 10))
    rect(img, 11, 11, 2, 3, GOLD[2])
    px(img, 12, 12, GOLD[3])
    rect(img, 2, 21, 12, 1, darker(c, 36))
    return outline_sprite(img)


def door() -> Image.Image:
    img = new(16, 32)
    rect(img, 1, 0, 14, 32, WOOD[0])
    rect(img, 2, 1, 12, 30, WOOD[2])
    rect(img, 3, 3, 10, 10, WOOD[3])
    rect(img, 4, 4, 8, 1, WOOD[4])
    rect(img, 3, 16, 10, 12, WOOD[1])
    rect(img, 4, 17, 8, 1, WOOD[2])
    rect(img, 11, 16, 2, 2, GOLD[2])
    px(img, 12, 16, GOLD[3])
    return outline_sprite(img)


def bell() -> Image.Image:
    img = new(16, 16)
    rect(img, 3, 1, 10, 2, WOOD[0])
    rect(img, 4, 4, 8, 7, GOLD[1])
    rect(img, 5, 4, 6, 2, GOLD[3])
    rect(img, 5, 9, 6, 2, GOLD[0])
    px(img, 8, 12, WOOD[0])
    return outline_sprite(img)


def notice() -> Image.Image:
    img = new(16, 24)
    rect(img, 0, 0, 16, 22, WOOD[0])
    rect(img, 1, 1, 14, 20, WOOD[2])
    rect(img, 2, 3, 12, 5, CREAM)
    rect(img, 2, 10, 10, 3, PARCH)
    rect(img, 2, 15, 8, 3, (176, 72, 62, 255))
    px(img, 4, 4, WOOD[0])
    return outline_sprite(img)


def trophy() -> Image.Image:
    img = new(32, 24)
    rect(img, 0, 0, 32, 24, WOOD[0])
    rect(img, 1, 1, 30, 22, WOOD[1])
    rect(img, 2, 2, 28, 16, (72, 46, 32, 255))
    rect(img, 3, 3, 26, 2, WOOD[2])
    rect(img, 6, 6, 8, 8, GOLD[1])
    rect(img, 7, 6, 6, 2, GOLD[3])
    rect(img, 8, 14, 4, 2, GOLD[0])
    rect(img, 18, 8, 7, 6, (176, 180, 188, 255))
    rect(img, 19, 8, 5, 2, CREAM)
    return outline_sprite(img)


def globe() -> Image.Image:
    img = new(16, 24)
    shadow(img, 4, 21, 8)
    rect(img, 7, 16, 2, 4, WOOD[0])
    rect(img, 5, 19, 6, 2, WOOD[2])
    rect(img, 3, 4, 10, 12, (48, 96, 148, 255))
    rect(img, 4, 5, 8, 10, (70, 130, 176, 255))
    rect(img, 5, 7, 4, 3, LEAF[2])
    rect(img, 8, 10, 3, 3, LEAF[3])
    px(img, 6, 6, SKY[2])
    return outline_sprite(img)


def lamp() -> Image.Image:
    img = new(16, 24)
    shadow(img, 4, 21, 8)
    rect(img, 7, 12, 2, 8, WOOD[0])
    rect(img, 5, 19, 6, 2, WOOD[2])
    rect(img, 3, 4, 10, 8, GOLD[1])
    rect(img, 4, 4, 8, 2, GOLD[3])
    rect(img, 4, 10, 8, 1, GOLD[0])
    return outline_sprite(img)


def teacher_desk() -> Image.Image:
    img = new(32, 24)
    shadow(img, 2, 21, 28)
    rect(img, 1, 8, 30, 4, WOOD[3])
    rect(img, 1, 8, 30, 1, WOOD[4])
    rect(img, 1, 12, 30, 6, WOOD[1])
    rect(img, 3, 18, 3, 3, WOOD[0])
    rect(img, 26, 18, 3, 3, WOOD[0])
    rect(img, 4, 9, 8, 2, CREAM)
    rect(img, 14, 10, 6, 1, WOOD[0])
    rect(img, 23, 6, 5, 5, (176, 72, 62, 255))
    px(img, 25, 5, LEAF[1])
    return outline_sprite(img)


def hall_window() -> Image.Image:
    img = new(16, 32)
    rect(img, 0, 0, 16, 32, WALL[0])
    rect(img, 1, 1, 14, 28, WOOD[0])
    rect(img, 2, 2, 12, 26, SKY[0])
    rect(img, 2, 2, 12, 10, SKY[1])
    rect(img, 7, 2, 2, 26, WOOD[1])
    rect(img, 2, 14, 12, 2, WOOD[1])
    px(img, 4, 4, SKY[2])
    px(img, 5, 5, CREAM)
    rect(img, 1, 29, 14, 2, WOOD[3])
    return outline_sprite(img)


def cubby() -> Image.Image:
    img = new(32, 24)
    shadow(img, 1, 21, 30)
    rect(img, 0, 2, 32, 19, WOOD[0])
    rect(img, 1, 3, 30, 17, WOOD[2])
    colors = [(176, 72, 62, 255), (52, 96, 148, 255), GOLD[2], (52, 120, 78, 255)]
    for i, c in enumerate(colors):
        rect(img, 2 + i * 7, 5, 6, 6, darker(c, 20))
        rect(img, 3 + i * 7, 6, 4, 4, c)
        rect(img, 2 + i * 7, 13, 6, 5, darker(c, 10))
        rect(img, 3 + i * 7, 14, 4, 3, lighter(c, 12))
    return outline_sprite(img)


def art_table() -> Image.Image:
    img = new(32, 24)
    shadow(img, 2, 21, 28)
    rect(img, 1, 8, 30, 4, WOOD[3])
    rect(img, 1, 8, 30, 1, WOOD[4])
    rect(img, 1, 12, 30, 6, WOOD[1])
    rect(img, 3, 18, 3, 3, WOOD[0])
    rect(img, 26, 18, 3, 3, WOOD[0])
    rect(img, 4, 9, 8, 2, CREAM)
    px(img, 6, 9, (176, 72, 62, 255))
    px(img, 8, 10, (52, 96, 148, 255))
    rect(img, 16, 9, 6, 2, PARCH)
    rect(img, 24, 6, 5, 5, (70, 130, 176, 255))
    return outline_sprite(img)


def wall_art() -> Image.Image:
    img = new(16, 16)
    rect(img, 0, 0, 16, 16, WALL[1])
    rect(img, 2, 2, 12, 12, WOOD[0])
    rect(img, 3, 3, 10, 10, (70, 130, 176, 255))
    rect(img, 4, 5, 8, 4, SKY[1])
    px(img, 6, 6, CREAM)
    return img


def build_furniture():
    facings = ["N", "E", "S", "W"]
    types = ["desk", "whiteboard", "bookshelf", "plant", "espresso", "fan", "divider", "bench"]
    sheet = new(64, 192)
    for row, typ in enumerate(types):
        for col, facing in enumerate(facings):
            blit(sheet, FURN[typ](facing), col * 16, row * 24)
    sheet.save(os.path.join(OUT, "furniture.png"))


def build_characters():
    facings = ["N", "E", "S", "W"]
    sheet = new(256, 896)
    people = STUDENTS + [
        ("Harper", (241, 194, 155, 255), (90, 50, 30, 255), (90, 70, 140, 255), (240, 200, 120, 255), "bob", True),
        ("Barnaby", (232, 179, 138, 255), (60, 40, 30, 255), (70, 110, 90, 255), (240, 200, 120, 255), "fluffy", True),
    ]
    for row, person in enumerate(people):
        _name, skin, hair, shirt, accent, style, glasses = person
        teacher = row >= 12
        col = 0
        for facing in facings:
            # idle, stride A, stride B, blink. Walk uses A/B; idle uses column 0.
            for frame, blink in ((0, False), (1, False), (2, False), (0, True)):
                blit(sheet, draw_person(skin, hair, shirt, accent, style, facing, frame, blink, teacher, glasses), col * 16, row * 32)
                col += 1
        for fi, facing in enumerate(facings):
            blit(sheet, draw_person(skin, hair, shirt, accent, style, facing, 0, False, teacher, glasses, True), fi * 16, (14 + row) * 32)
            blit(sheet, draw_person(skin, hair, shirt, accent, style, facing, 0, True, teacher, glasses, True), (4 + fi) * 16, (14 + row) * 32)
    sheet.save(os.path.join(OUT, "characters.png"))


def icon(kind: str) -> Image.Image:
    img = new(16, 16)
    rect(img, 1, 1, 14, 14, WOOD[0])
    rect(img, 2, 2, 12, 12, WOOD[1])
    if kind == "energy":
        rect(img, 7, 3, 3, 6, GOLD[2])
        rect(img, 5, 7, 6, 3, GOLD[2])
        rect(img, 6, 9, 3, 3, GOLD[3])
    elif kind == "stress":
        rect(img, 4, 5, 8, 6, (176, 72, 62, 255))
        rect(img, 6, 3, 4, 2, (176, 72, 62, 255))
        px(img, 6, 7, CREAM)
        px(img, 9, 7, CREAM)
    elif kind == "gold":
        rect(img, 4, 4, 8, 8, GOLD[0])
        rect(img, 5, 5, 6, 6, GOLD[2])
        rect(img, 7, 7, 2, 2, GOLD[3])
    else:
        rect(img, 7, 3, 2, 8, GOLD[2])
        rect(img, 4, 6, 8, 2, GOLD[2])
        px(img, 5, 4, GOLD[3])
        px(img, 10, 4, GOLD[3])
    return img


def build_ui():
    sheet = new(128, 64)
    # parchment panel swatch and two button states; labels stay code-native
    rect(sheet, 0, 0, 32, 32, WOOD[0])
    rect(sheet, 2, 2, 28, 28, PARCH)
    rect(sheet, 3, 3, 26, 2, CREAM)
    rect(sheet, 32, 0, 32, 16, WOOD[0])
    rect(sheet, 33, 1, 30, 14, WOOD[2])
    rect(sheet, 34, 2, 28, 2, WOOD[4])
    rect(sheet, 32, 16, 32, 16, (28, 84, 48, 255))
    rect(sheet, 33, 17, 30, 14, (47, 138, 82, 255))
    rect(sheet, 34, 18, 28, 2, (90, 180, 110, 255))
    blit(sheet, icon("energy"), 0, 40)
    blit(sheet, icon("stress"), 16, 40)
    blit(sheet, icon("gold"), 32, 40)
    blit(sheet, icon("prestige"), 48, 40)
    sheet.save(os.path.join(OUT, "ui.png"))


def title_cloud(img, x, y):
    rect(img, x + 4, y + 4, 28, 8, (220, 236, 246, 255))
    rect(img, x + 10, y, 16, 6, CREAM)
    rect(img, x, y + 6, 10, 6, CREAM)
    rect(img, x + 26, y + 6, 10, 6, (198, 220, 234, 255))
    px(img, x + 12, y + 2, (255, 255, 255, 255))


def title_tree(img, x, y):
    rect(img, x + 4, y + 44, 18, 3, GRASS[0])
    rect(img, x + 12, y + 28, 4, 18, WOOD[0])
    rect(img, x + 13, y + 28, 2, 18, WOOD[2])
    px(img, x + 15, y + 32, WOOD[3])
    px(img, x + 11, y + 36, WOOD[1])
    clusters = (
        (6, 14, 9, 9, LEAF[1]),
        (13, 12, 10, 10, LEAF[2]),
        (3, 18, 8, 8, LEAF[2]),
        (15, 20, 8, 8, LEAF[1]),
        (8, 6, 10, 9, LEAF[2]),
        (10, 8, 5, 4, LEAF[3]),
        (6, 16, 3, 3, LEAF[4]),
        (16, 22, 4, 3, LEAF[0]),
        (11, 18, 4, 3, LEAF[3]),
        (8, 22, 3, 2, LEAF[0]),
    )
    for cx, cy, cw, ch, col in clusters:
        oval(img, x + cx, y + cy, cw, ch, col)
    # leaf flecks so the canopy is not a flat blob
    for fx, fy, col in ((9, 10, LEAF[4]), (14, 15, LEAF[3]), (7, 20, LEAF[0]), (17, 18, LEAF[1]), (12, 13, LEAF[4])):
        px(img, x + fx, y + fy, col)
        px(img, x + fx + 1, y + fy, col)


def title_flower(img, x, y, petal):
    rect(img, x + 1, y + 3, 1, 4, LEAF[1])
    px(img, x, y + 1, petal)
    px(img, x + 2, y + 1, petal)
    px(img, x + 1, y, petal)
    px(img, x + 1, y + 2, GOLD[2])


def title_window(img, x, y):
    rect(img, x, y, 22, 18, WOOD[0])
    rect(img, x + 2, y + 2, 18, 14, SKY[0])
    rect(img, x + 2, y + 2, 18, 6, SKY[1])
    rect(img, x + 10, y + 2, 2, 14, WOOD[1])
    rect(img, x + 2, y + 8, 18, 2, WOOD[1])
    rect(img, x + 3, y + 3, 5, 2, CREAM)
    px(img, x + 4, y + 5, (255, 255, 255, 255))
    rect(img, x - 1, y + 18, 24, 2, WOOD[1])
    rect(img, x, y + 18, 22, 1, WOOD[4])


def build_title():
    img = new(400, 240)
    rect(img, 0, 0, 400, 58, (110, 186, 226, 255))
    rect(img, 0, 58, 400, 34, (156, 210, 234, 255))
    title_cloud(img, 18, 18)
    title_cloud(img, 338, 22)
    title_cloud(img, 52, 40)
    title_cloud(img, 312, 44)

    rect(img, 0, 92, 400, 148, GRASS[1])
    rect(img, 0, 92, 400, 4, GRASS[3])
    for i in range(90):
        gx = (i * 37 + 11) % 400
        gy = 104 + (i * 19) % 128
        px(img, gx, gy, GRASS[0] if i % 2 == 0 else GRASS[3])
        if i % 5 == 0:
            px(img, gx + 1, gy, GRASS[2])

    # path with a darker edge against the lawn
    rect(img, 176, 128, 48, 112, PATH[0])
    rect(img, 180, 128, 40, 112, PATH[2])
    rect(img, 184, 128, 10, 112, PATH[3])
    for y in range(136, 236, 10):
        rect(img, 182, y, 36, 1, PATH[1])
        px(img, 190, y + 3, PATH[3])
        px(img, 176, y + 2, GRASS[0])
        px(img, 223, y + 4, GRASS[0])

    title_tree(img, 4, 86)
    title_tree(img, 368, 88)
    title_tree(img, 28, 104)
    title_tree(img, 348, 106)
    for fx, fy, petal in (
        (96, 150, (176, 72, 62, 255)), (112, 168, GOLD[2]), (128, 188, (220, 110, 140, 255)),
        (148, 156, CREAM), (250, 154, GOLD[2]), (268, 172, (176, 72, 62, 255)),
        (286, 190, (220, 110, 140, 255)), (300, 158, CREAM),
        (108, 210, GOLD[2]), (292, 214, (176, 72, 62, 255)), (70, 176, CREAM), (330, 178, GOLD[2]),
    ):
        title_flower(img, fx, fy, petal)

    # building shadow on the lawn
    rect(img, 96, 128, 214, 6, GRASS[0])

    # brick school, lit left, shaded right
    rect(img, 92, 46, 216, 86, BRICK[0])
    rect(img, 94, 48, 212, 82, BRICK[2])
    for y in range(52, 126, 6):
        rect(img, 96, y, 208, 1, BRICK[1])
        ox = 96 if ((y // 6) % 2 == 0) else 104
        for x in range(ox, 302, 16):
            rect(img, x, y, 1, 6, BRICK[1])
            if x + 3 < 300:
                px(img, x + 3, y + 2, BRICK[3])
    rect(img, 94, 48, 3, 82, BRICK[3])
    rect(img, 303, 48, 3, 82, BRICK[0])
    rect(img, 94, 124, 212, 6, (120, 112, 104, 255))
    rect(img, 94, 124, 212, 1, (168, 160, 148, 255))

    # roof courses and eave
    rect(img, 84, 40, 232, 10, BRICK[0])
    rect(img, 86, 36, 228, 8, BRICK[1])
    for y, c in ((36, BRICK[3]), (39, BRICK[2]), (42, BRICK[1])):
        rect(img, 86, y, 228, 1, c)
    rect(img, 84, 48, 232, 2, (64, 28, 24, 255))
    rect(img, 188, 30, 24, 8, BRICK[0])
    rect(img, 190, 28, 20, 8, GOLD[2])
    rect(img, 192, 29, 16, 2, GOLD[3])

    for wx in (112, 146, 232, 266):
        title_window(img, wx, 62)

    rect(img, 182, 84, 36, 46, WOOD[0])
    rect(img, 184, 86, 32, 42, WOOD[2])
    rect(img, 188, 90, 24, 14, WOOD[3])
    rect(img, 190, 92, 20, 2, WOOD[4])
    rect(img, 188, 108, 24, 16, WOOD[1])
    px(img, 208, 112, GOLD[2])
    rect(img, 180, 128, 40, 3, PATH[1])

    img.save(os.path.join(OUT, "title.png"))


def build_all_art():
    os.makedirs(OUT, exist_ok=True)
    build_tiles()
    build_furniture()
    build_characters()
    build_ui()
    build_title()
