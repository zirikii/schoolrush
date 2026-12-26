#!/usr/bin/env python3
"""Draws act1-cozy-props.png: the three tiers of dorm desk and punching bag, the dorm decor that school life earns,
the hallway planters and the Honor Roll plaque.

    python3 tools/build_cozy_art.py

The table it prints is repeated in PropCatalog.Cozy.cs.
"""

import random

from cozy_art import *

PINE, PINE_DARK = (216, 168, 106, 255), (164, 112, 62, 255)
WALNUT, WALNUT_DARK, WALNUT_LIGHT = (124, 70, 42, 255), (80, 42, 26, 255), (164, 102, 62, 255)
OAK, OAK_DARK, OAK_LIGHT = (188, 122, 58, 255), (126, 74, 34, 255), (226, 166, 92, 255)
SHADE = (52, 30, 20, 255)
LEATHER, LEATHER_LIGHT = (44, 92, 72, 255), (70, 126, 98, 255)
CRIMSON, NAVY, CANVAS = (178, 42, 44, 255), (44, 58, 104, 255), (206, 184, 144, 255)
CREAM, ROSE = (248, 234, 206, 255), (226, 150, 150, 255)
TERRACOTTA = (198, 106, 66, 255)
BOOKS = ((166, 58, 48, 255), (62, 104, 132, 255), (206, 154, 62, 255), (84, 122, 74, 255), (116, 74, 120, 255), (214, 196, 160, 255))
MARIGOLDS = ((250, 172, 46, 255), (240, 128, 34, 255), (255, 206, 84, 255))
LAVENDERS = ((156, 124, 204, 255), (190, 160, 228, 255), (122, 92, 176, 255))

# Three wide and five tall. Read left to right, one string for each row.
LETTERS = {
    "A": "010 101 111 101 101", "B": "110 101 110 101 110", "C": "011 100 100 100 011", "D": "110 101 101 101 110",
    "E": "111 100 110 100 111", "F": "111 100 110 100 100", "G": "011 100 101 101 011", "H": "101 101 111 101 101",
    "I": "111 010 010 010 111", "J": "001 001 001 101 010", "K": "101 101 110 101 101", "L": "100 100 100 100 111",
    "M": "101 111 111 101 101", "N": "110 101 101 101 101", "O": "010 101 101 101 010", "P": "110 101 110 100 100",
    "Q": "010 101 101 110 011", "R": "110 101 110 101 101", "S": "011 100 010 001 110", "T": "111 010 010 010 010",
    "U": "101 101 101 101 111", "V": "101 101 101 101 010", "W": "101 101 111 111 101", "X": "101 101 010 101 101",
    "Y": "101 101 010 010 010", "Z": "111 001 010 100 111", "0": "111 101 101 101 111", "1": "010 110 010 010 111",
    "2": "110 001 010 100 111", "3": "110 001 010 001 110", "4": "101 101 111 001 001", "5": "111 100 110 001 110",
    "6": "011 100 111 101 111", "7": "111 001 010 010 010", "8": "111 101 111 101 111", "9": "111 101 111 001 110",
    ".": "000 000 000 000 010", "-": "000 000 111 000 000", "'": "010 010 000 000 000", "!": "010 010 010 000 010",
}
LETTER_ORDER = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789.-'!"


def words(image, text, x, y, color):
    for letter in text:
        if letter in LETTERS:
            for row, bits in enumerate(LETTERS[letter].split()):
                for column, bit in enumerate(bits):
                    if bit == "1":
                        put(image, x + column, y + row, color)
        x += 4


def letters():
    """White, so the game can ink them in any color."""
    image, _ = canvas(len(LETTER_ORDER) * 4, 5)
    words(image, LETTER_ORDER, 0, 0, (255, 255, 255, 255))
    return image


# ---------------------------------------------------------------------------------------------------------------------
# Things that lie about on desks
# ---------------------------------------------------------------------------------------------------------------------

def open_book(draw, x, y):
    box(draw, x, y + 1, 18, 9, (112, 60, 40, 255), INK)
    for page in (x + 1, x + 9):
        box(draw, page, y, 8, 8, PAPER, (176, 146, 108, 255))
        for line in range(y + 2, y + 7, 2):
            box(draw, page + 2, line, 5, 1, (178, 154, 122, 255))
    box(draw, x + 9, y, 1, 8, (150, 118, 84, 255))


def pencil_cup(draw, x, y):
    for i, color in enumerate(((236, 178, 62, 255), (190, 66, 54, 255), (84, 128, 150, 255))):
        box(draw, x + 1 + i * 2, y + (i * 2) % 3, 1, 7, color)
        box(draw, x + 1 + i * 2, y + (i * 2) % 3, 1, 1, INK)
    box(draw, x, y + 5, 7, 7, (150, 166, 174, 255), INK)
    box(draw, x + 1, y + 6, 1, 5, (206, 218, 222, 255))


def book_stack(draw, x, y, colors, w=14):
    for i, color in enumerate(colors):
        dx = (0, 1, -1)[i % 3]
        top = y + i * 4
        box(draw, x + dx, top, w, 5, color, INK)
        box(draw, x + dx + 1, top + 1, w - 2, 1, shade(color, 1.3))
        box(draw, x + dx + w - 4, top + 1, 2, 3, PAPER)


def standing_books(draw, x, y, w, h, seed):
    """A row of spines, none of them quite the same height."""
    rng = random.Random(seed)
    end, last = x + w, None
    while x < end:
        width = min(rng.choice((3, 4, 4, 5)), end - x)
        if width < 3:
            box(draw, x, y + 2, width, h - 2, SHADE)
            break
        color = last = rng.choice([c for c in BOOKS if c != last])
        top = y + rng.choice((0, 1, 1, 3))
        box(draw, x, top, width, y + h - top, color, INK)
        box(draw, x + 1, top + 1, 1, y + h - top - 2, shade(color, 1.28))
        if width > 3:
            box(draw, x + 1, top + 3, width - 2, 1, BRASS_LIGHT)
        x += width - 1


def brass_lamp(draw, x, y):
    """A banker's lamp with a green glass shade. 17 px wide and 19 tall."""
    draw.ellipse((x + 4, y + 14, x + 12, y + 18), fill=BRASS_DARK, outline=INK)
    box(draw, x + 6, y + 15, 5, 1, BRASS_LIGHT)
    box(draw, x + 7, y + 6, 3, 10, BRASS, INK)
    box(draw, x + 8, y + 7, 1, 8, BRASS_LIGHT)
    draw.polygon(((x + 4, y), (x + 12, y), (x + 16, y + 7), (x, y + 7)), fill=(62, 134, 92, 255), outline=INK)
    box(draw, x + 5, y + 1, 7, 1, (142, 206, 150, 255))
    box(draw, x + 3, y + 3, 2, 3, (112, 182, 128, 255))
    box(draw, x + 2, y + 7, 13, 1, (255, 236, 160, 255))


def globe(draw, x, y):
    """On a brass arm. 15 px wide and 20 tall."""
    draw.ellipse((x + 3, y + 16, x + 11, y + 19), fill=BRASS_DARK, outline=INK)
    box(draw, x + 6, y + 13, 3, 4, BRASS, INK)
    draw.ellipse((x, y, x + 14, y + 14), fill=INK)
    draw.arc((x, y, x + 14, y + 14), 300, 120, fill=BRASS_LIGHT)
    draw.ellipse((x + 1, y + 1, x + 12, y + 13), fill=(76, 136, 178, 255), outline=INK)
    for px, py, w, h in ((4, 3, 3, 3), (3, 5, 3, 2), (5, 7, 2, 3), (8, 4, 3, 2), (9, 6, 2, 3), (7, 10, 3, 1)):
        box(draw, x + px, y + py, w, h, (126, 170, 90, 255))
    box(draw, x + 3, y + 3, 2, 1, (190, 226, 240, 255))


def ledger(draw, x, y):
    """The case file, in a dust jacket that says ALGEBRA to anyone who only glances at it. Red thread hangs out of it."""
    box(draw, x, y, 14, 10, (58, 74, 116, 255), INK)
    box(draw, x + 1, y + 1, 12, 1, (112, 132, 176, 255))
    box(draw, x + 3, y + 3, 8, 4, PAPER)
    for i in range(3):
        box(draw, x + 4 + i * 2, y + 4 + i % 2, 1, 2, INK)
    box(draw, x + 1, y + 8, 12, 1, PAPER)
    box(draw, x + 11, y + 9, 1, 5, (206, 52, 46, 255))
    box(draw, x + 10, y + 13, 1, 2, (206, 52, 46, 255))


# ---------------------------------------------------------------------------------------------------------------------
# The study desk. Every tier stands on the same patch of floor, so an upgrade never shuts anybody in.
# ---------------------------------------------------------------------------------------------------------------------

def desk_top(draw, y, h, color, w=60, seed=0):
    """The boards of the top as seen from a little above, with a lit back edge and a thick front one."""
    draw.polygon(((3, y), (w - 4, y), (w - 1, y + h), (0, y + h)), fill=color, outline=INK)
    rng = random.Random(seed)
    for row in range(y + 1, y + h):
        inset = 3 - (row - y) * 3 // h
        box(draw, inset + 1, row, w - 2 - inset * 2, 1, shade(color, 1.12 - 0.16 * (row - y) / h))
        for _ in range(3):
            length = rng.randrange(4, 14)
            gx = rng.randrange(inset + 2, w - inset - 2 - length)
            box(draw, gx, row, length, 1, shade(color, rng.choice((0.86, 0.94, 1.18))))
    box(draw, 0, y + h, w, 4, shade(color, 0.9), INK)
    box(draw, 1, y + h + 1, w - 2, 1, shade(color, 1.3))


def drawer(draw, x, y, w, h, color, brass=True):
    box(draw, x, y, w, h, shade(color, 1.06), INK)
    box(draw, x + 1, y + 1, w - 2, 1, shade(color, 1.32))
    box(draw, x + 1, y + h - 2, w - 2, 1, shade(color, 0.74))
    pull = x + w // 2 - 2
    box(draw, pull, y + h // 2 - 1, 5, 2, BRASS_LIGHT if brass else INK)
    if brass:
        box(draw, pull, y + h // 2, 5, 1, BRASS_DARK)


def panel(draw, x, y, w, h, color):
    """A framed panel let into the wood."""
    box(draw, x, y, w, h, shade(color, 0.82), shade(color, 0.55))
    box(draw, x + 1, y + h - 1, w - 1, 1, shade(color, 1.22))
    box(draw, x + w - 1, y + 1, 1, h - 1, shade(color, 1.12))


def desk_1_s():
    """Plain pine on four legs. Somebody has carved a heart into it, and somebody else has crossed it out."""
    image, draw = canvas(60, 46)
    for x in (3, 52):
        plank(draw, x, 21, 5, 25, PINE_DARK, x, upright=True)
    box(draw, 8, 33, 44, 3, shade(PINE_DARK, 0.7), INK)
    plank(draw, 4, 20, 52, 9, PINE, 4)
    drawer(draw, 19, 20, 22, 9, PINE, brass=False)
    desk_top(draw, 5, 12, PINE, seed=1)
    box(draw, 45, 12, 3, 1, PINE_DARK)
    box(draw, 46, 11, 1, 3, PINE_DARK)
    open_book(draw, 11, 6)
    pencil_cup(draw, 40, 0)
    box(draw, 33, 11, 5, 4, (236, 142, 128, 255), INK)
    return image


def desk_1_n():
    """From behind: a low board to kick, and daylight under it."""
    image, draw = canvas(60, 46)
    for x in (2, 53):
        plank(draw, x, 21, 5, 25, PINE_DARK, x, upright=True)
    plank(draw, 6, 20, 48, 15, PINE, 6)
    box(draw, 7, 27, 46, 1, PINE_DARK)
    desk_top(draw, 5, 12, PINE, seed=2)
    open_book(draw, 28, 6)
    pencil_cup(draw, 10, 0)
    return image


def side_top(draw, h, color, seed, w=30):
    """The top seen end-on: long, with the grain running away from us."""
    plank(draw, 0, 0, w, h, color, seed, upright=True)
    for x in (w // 3, w * 2 // 3):
        box(draw, x, 1, 1, h - 2, shade(color, 0.8))
    box(draw, 0, h - 1, w, 4, shade(color, 0.9), INK)
    box(draw, 1, h, w - 2, 1, shade(color, 1.3))


def desk_1_e():
    image, draw = canvas(30, 76)
    for x in (1, 24):
        plank(draw, x, 56, 5, 20, PINE_DARK, x, upright=True)
    plank(draw, 5, 56, 20, 10, PINE, 3)
    side_top(draw, 54, PINE, 5)
    box(draw, 7, 17, 12, 18, (112, 60, 40, 255), INK)
    for y in (18, 26):
        box(draw, 8, y, 10, 8, PAPER, (176, 146, 108, 255))
        for line in range(3):
            box(draw, 10 + line * 2, y + 2, 1, 4, (178, 154, 122, 255))
    pencil_cup(draw, 5, 2)
    box(draw, 20, 40, 4, 5, (236, 142, 128, 255), INK)
    return image


def desk_2_s():
    """Walnut, with drawers down both sides and a bookshelf along the back."""
    image, draw = canvas(60, 66)
    plank(draw, 3, 5, 54, 21, WALNUT_DARK, 1)
    box(draw, 6, 8, 48, 14, SHADE)
    standing_books(draw, 7, 9, 29, 13, 5)
    box(draw, 36, 9, 2, 13, WALNUT, INK)
    book_stack(draw, 40, 13, (BOOKS[1], BOOKS[0]), 12)
    plank(draw, 1, 2, 58, 5, WALNUT_LIGHT, 2)
    for x in (3, 42):
        plank(draw, x, 39, 15, 26, WALNUT, x)
        drawer(draw, x + 1, 42, 13, 10, WALNUT)
        drawer(draw, x + 1, 52, 13, 10, WALNUT)
    box(draw, 18, 40, 24, 21, SHADE)
    drawer(draw, 18, 40, 24, 7, WALNUT)
    for x in (3, 13, 42, 52):
        box(draw, x, 63, 5, 3, WALNUT_DARK, INK)
    desk_top(draw, 24, 12, WALNUT, seed=3)
    open_book(draw, 13, 26)
    brass_lamp(draw, 39, 15)
    return image


def desk_2_n():
    """From behind the bookshelf is one more panelled board, with the lamp showing over it."""
    image, draw = canvas(60, 58)
    brass_lamp(draw, 6, 0)
    standing_books(draw, 28, 7, 24, 9, 8)
    plank(draw, 1, 12, 58, 43, WALNUT, 9)
    for x in (4, 31):
        panel(draw, x, 18, 25, 32, WALNUT)
    plank(draw, 0, 11, 60, 5, WALNUT_LIGHT, 8)
    for x in (1, 54):
        box(draw, x, 54, 5, 4, WALNUT_DARK, INK)
    return image


def desk_2_e():
    """The shelf runs along the wall side, seen from above over the tops of the books."""
    image, draw = canvas(30, 80)
    plank(draw, 1, 57, 28, 21, WALNUT, 4)
    panel(draw, 11, 62, 15, 13, WALNUT)
    for x in (1, 24):
        box(draw, x, 76, 5, 4, WALNUT_DARK, INK)
    side_top(draw, 56, WALNUT, 6)
    plank(draw, 0, 0, 11, 74, WALNUT_DARK, 7, upright=True)
    box(draw, 2, 3, 7, 50, SHADE)
    rng, y = random.Random(3), 4
    last = None
    while y < 50:
        h = rng.choice((4, 5, 5, 6))
        last = rng.choice([c for c in BOOKS if c != last])
        box(draw, 2, y, 7, h, last, INK)
        box(draw, 3, y + 1, 3, h - 2, PAPER)
        box(draw, 6, y + 1, 2, h - 2, last)
        y += h - 1
    box(draw, 0, 55, 11, 3, WALNUT_LIGHT, INK)
    box(draw, 13, 25, 13, 17, (112, 60, 40, 255), INK)
    for y in (26, 33):
        box(draw, 14, y, 11, 8, PAPER, (176, 146, 108, 255))
        for line in range(3):
            box(draw, 16 + line * 2, y + 2, 1, 4, (178, 154, 122, 255))
    brass_lamp(draw, 12, 1)
    return image


def desk_3_s():
    """The scholar's desk: carved oak, a leather top, a globe, and one book that isn't what it says it is."""
    image, draw = canvas(62, 62)
    for x in (2, 42):
        plank(draw, x, 34, 18, 26, OAK, x)
        drawer(draw, x + 2, 37, 14, 9, OAK)
        drawer(draw, x + 2, 47, 14, 10, OAK)
    box(draw, 20, 35, 22, 21, SHADE)
    drawer(draw, 20, 35, 22, 7, OAK)
    draw.arc((20, 40, 41, 58), 180, 360, fill=OAK_DARK)
    for x in (2, 14, 42, 54):
        box(draw, x, 57, 6, 5, OAK_DARK, INK)
        box(draw, x + 1, 58, 4, 1, BRASS_LIGHT)
    desk_top(draw, 16, 15, OAK, w=62, seed=4)
    draw.polygon(((8, 18), (53, 18), (56, 29), (5, 29)), fill=LEATHER, outline=BRASS)
    box(draw, 9, 19, 43, 1, LEATHER_LIGHT)
    for x in range(4, 60, 6):
        box(draw, x, 33, 3, 1, OAK_DARK)
    globe(draw, 44, 5)
    book_stack(draw, 5, 9, (BOOKS[3], BOOKS[0], BOOKS[2]), 13)
    ledger(draw, 24, 18)
    draw.line((40, 14, 36, 23), fill=INK)
    draw.line((41, 12, 38, 19), fill=CREAM)
    box(draw, 34, 24, 5, 4, (46, 44, 62, 255), INK)
    return image


def desk_3_n():
    image, draw = canvas(62, 60)
    plank(draw, 2, 31, 58, 25, OAK, 11)
    for x in (5, 23, 41):
        panel(draw, x, 36, 16, 16, OAK)
    draw.ellipse((26, 38, 35, 49), fill=OAK_LIGHT, outline=OAK_DARK)
    leaves(image, [(30, 43, 2, 7)], 4, colors=(BRASS, BRASS_LIGHT, BRASS_DARK))
    for x in (2, 54):
        box(draw, x, 54, 6, 6, OAK_DARK, INK)
        box(draw, x + 1, 55, 4, 1, BRASS_LIGHT)
    desk_top(draw, 14, 15, OAK, w=62, seed=5)
    draw.polygon(((8, 16), (53, 16), (56, 27), (5, 27)), fill=LEATHER, outline=BRASS)
    globe(draw, 5, 3)
    book_stack(draw, 43, 7, (BOOKS[2], BOOKS[4], BOOKS[3]), 13)
    ledger(draw, 24, 16)
    return image


def desk_3_e():
    image, draw = canvas(30, 82)
    plank(draw, 1, 58, 28, 21, OAK, 12)
    panel(draw, 5, 62, 20, 13, OAK)
    for x in (1, 23):
        box(draw, x, 77, 6, 5, OAK_DARK, INK)
        box(draw, x + 1, 78, 4, 1, BRASS_LIGHT)
    side_top(draw, 57, OAK, 8)
    box(draw, 5, 5, 20, 47, LEATHER, BRASS)
    box(draw, 6, 6, 1, 45, LEATHER_LIGHT)
    globe(draw, 7, 0)
    ledger(draw, 9, 24)
    book_stack(draw, 7, 39, (BOOKS[0], BOOKS[3]), 13)
    return image


# ---------------------------------------------------------------------------------------------------------------------
# The punching bag
# ---------------------------------------------------------------------------------------------------------------------

def bag(image, x, y, w, h, color):
    """A stuffed cylinder with rounded ends, lit from the upper left."""
    lit = (0.62, 0.86, 1.14, 1.32, 1.2, 1.06, 0.98, 0.9, 0.8, 0.7, 0.58)
    for row in range(h):
        end = min(row, h - 1 - row)
        inset = (3, 1, 1)[end] if end < 3 else 0
        for column in range(inset, w - inset):
            edge = column in (inset, w - 1 - inset) or row in (0, h - 1) or (end < 2 and column in (inset + 1, w - 2 - inset))
            tone = INK if edge else shade(color, lit[column * len(lit) // w])
            put(image, x + column, y + row, tone)


def band(image, x, y, w, color):
    lit = (0.7, 0.9, 1.1, 1.25, 1.1, 1.0, 0.95, 0.88, 0.8, 0.7)
    for column in range(1, w - 1):
        put(image, x + column, y, shade(color, lit[column * len(lit) // w]))
        put(image, x + column, y + 1, shade(color, lit[column * len(lit) // w] * 0.86))


def chain(draw, x, y, h):
    for link in range(y, y + h, 3):
        box(draw, x, link, 3, 3, INK)
        box(draw, x + 1, link + 1, 1, 1, IRON_LIGHT)


def canvas_bag(image, draw, x, y):
    bag(image, x, y, 16, 27, CANVAS)
    for tape in (y + 7, y + 19):
        band(image, x, tape, 16, (158, 132, 96, 255))
    box(draw, x + 8, y + 11, 5, 6, (150, 122, 88, 255), (104, 78, 54, 255))
    for sx, sy in ((3, 11), (4, 14), (3, 16), (6, 22)):
        box(draw, x + sx, y + sy, 2, 1, (140, 116, 86, 255))


def bag_1_s():
    """Sailcloth stuffed with old gym socks, roped to a timber frame."""
    image, draw = canvas(36, 56)
    for x in (2, 29):
        plank(draw, x, 3, 5, 50, WOOD, x, upright=True)
        plank(draw, x - 2, 51, 9, 5, WOOD_DARK, x)
    plank(draw, 0, 0, 36, 6, WOOD_LIGHT, 2)
    box(draw, 16, 4, 4, 11, STRAW_DARK, INK)
    box(draw, 17, 6, 1, 8, STRAW)
    canvas_bag(image, draw, 10, 13)
    return image


def bag_1_e():
    image, draw = canvas(34, 56)
    plank(draw, 3, 3, 6, 49, WOOD, 1, upright=True)
    plank(draw, 0, 51, 32, 5, WOOD_DARK, 3)
    draw.line((8, 18, 18, 6), fill=INK, width=5)
    draw.line((8, 18, 18, 6), fill=WOOD, width=3)
    plank(draw, 0, 0, 31, 6, WOOD_LIGHT, 2)
    box(draw, 22, 4, 4, 11, STRAW_DARK, INK)
    box(draw, 23, 6, 1, 8, STRAW)
    canvas_bag(image, draw, 16, 13)
    return image


def iron_post(draw, x, y, w, h):
    box(draw, x, y, w, h, IRON, INK)
    box(draw, x + 1, y + 1, 1, h - 2, IRON_LIGHT)


def leather_bag(image, draw, x, y, w, h, color):
    bag(image, x, y, w, h, color)
    band(image, x, y + 4, w, BRASS)
    band(image, x, y + h - 6, w, BRASS)
    box(draw, x + w // 2 + 2, y + 7, 1, h - 14, shade(color, 0.62))
    for stitch in range(y + 8, y + h - 8, 3):
        put(image, x + w // 2 + 3, stitch, shade(color, 1.3))


def bag_2_s():
    """Crimson leather on chains, from an iron frame that doesn't walk across the room when it is hit."""
    image, draw = canvas(36, 62)
    for x in (2, 29):
        iron_post(draw, x, 3, 5, 55)
        box(draw, x - 1, 55, 7, 7, IRON, INK)
        box(draw, x, 56, 5, 1, IRON_LIGHT)
    box(draw, 0, 0, 36, 6, IRON, INK)
    box(draw, 1, 1, 34, 1, IRON_LIGHT)
    for x in (3, 30):
        box(draw, x, 2, 2, 2, BRASS_LIGHT)
    chain(draw, 11, 5, 9)
    chain(draw, 21, 5, 9)
    leather_bag(image, draw, 9, 13, 18, 37, CRIMSON)
    return image


def bag_2_e():
    image, draw = canvas(34, 62)
    iron_post(draw, 3, 3, 6, 54)
    box(draw, 0, 55, 32, 7, IRON, INK)
    box(draw, 1, 56, 30, 1, IRON_LIGHT)
    for x in (12, 21):
        box(draw, x, 50, 8, 6, (92, 88, 98, 255), INK)
    draw.line((8, 20, 19, 6), fill=INK, width=5)
    draw.line((8, 20, 19, 6), fill=IRON_LIGHT, width=2)
    box(draw, 0, 0, 31, 6, IRON, INK)
    box(draw, 1, 1, 29, 1, IRON_LIGHT)
    box(draw, 4, 2, 2, 2, BRASS_LIGHT)
    chain(draw, 22, 5, 9)
    leather_bag(image, draw, 14, 13, 18, 36, CRIMSON)
    return image


def star(image, x, y, color):
    for dx, dy in ((3, 0), (3, 1), (0, 2), (1, 2), (2, 2), (3, 2), (4, 2), (5, 2), (6, 2), (1, 3), (2, 3), (3, 3), (4, 3), (5, 3), (2, 4), (3, 4), (4, 4), (1, 5), (2, 5), (4, 5), (5, 5), (1, 6), (5, 6)):
        put(image, x + dx, y + dy, color)


def speed_bag(image, draw, x, y):
    """A leather teardrop under its little drum. 11 px wide and 17 tall."""
    box(draw, x - 1, y, 13, 4, OAK, INK)
    box(draw, x, y + 1, 11, 1, OAK_LIGHT)
    box(draw, x + 4, y + 3, 3, 3, IRON, INK)
    draw.ellipse((x + 1, y + 6, x + 9, y + 16), fill=(196, 104, 48, 255), outline=INK)
    box(draw, x + 4, y + 5, 3, 3, (150, 76, 36, 255))
    box(draw, x + 3, y + 9, 2, 3, (236, 156, 92, 255))
    box(draw, x + 6, y + 9, 1, 6, (132, 64, 32, 255))


def chalk_bucket(draw, x, y):
    """10 px wide and 12 tall, with more chalk outside it than in."""
    draw.ellipse((x, y, x + 9, y + 5), fill=(246, 246, 240, 255), outline=INK)
    draw.polygon(((x, y + 3), (x + 9, y + 3), (x + 8, y + 11), (x + 1, y + 11)), fill=(134, 154, 166, 255), outline=INK)
    box(draw, x + 2, y + 4, 2, 6, (190, 206, 214, 255))
    box(draw, x + 2, y + 1, 5, 2, (252, 252, 250, 255))
    box(draw, x + 6, y + 5, 1, 2, (246, 246, 240, 255))


def bag_3_s():
    """The professional rig: a navy bag with the Willow star, a speed bag, and chalk for the hands."""
    image, draw = canvas(40, 68)
    for x in (3, 32):
        iron_post(draw, x, 3, 5, 60)
        box(draw, x - 1, 60, 7, 8, IRON, INK)
        box(draw, x, 61, 5, 2, BRASS)
    box(draw, 0, 0, 40, 6, IRON, INK)
    box(draw, 1, 1, 38, 1, IRON_LIGHT)
    for x in (0, 34):
        box(draw, x, 0, 6, 6, BRASS, INK)
        box(draw, x + 1, 1, 4, 1, BRASS_LIGHT)
    chain(draw, 9, 5, 9)
    chain(draw, 16, 5, 9)
    leather_bag(image, draw, 6, 13, 17, 42, NAVY)
    band(image, 6, 31, 17, CREAM)
    band(image, 6, 33, 17, CRIMSON)
    star(image, 11, 21, BRASS_LIGHT)
    speed_bag(image, draw, 25, 14)
    chalk_bucket(draw, 23, 55)
    return image


def bag_3_e():
    image, draw = canvas(40, 68)
    iron_post(draw, 6, 3, 6, 59)
    box(draw, 3, 60, 34, 8, IRON, INK)
    box(draw, 4, 61, 32, 1, IRON_LIGHT)
    for x in (4, 31):
        box(draw, x, 63, 5, 2, BRASS)
    draw.line((11, 22, 22, 6), fill=INK, width=5)
    draw.line((11, 22, 22, 6), fill=IRON_LIGHT, width=2)
    box(draw, 0, 0, 38, 6, IRON, INK)
    box(draw, 1, 1, 36, 1, IRON_LIGHT)
    for x in (0, 32):
        box(draw, x, 0, 6, 6, BRASS, INK)
        box(draw, x + 1, 1, 4, 1, BRASS_LIGHT)
    chain(draw, 26, 5, 9)
    leather_bag(image, draw, 19, 13, 17, 41, NAVY)
    band(image, 19, 31, 17, CREAM)
    band(image, 19, 33, 17, CRIMSON)
    star(image, 24, 21, BRASS_LIGHT)
    speed_bag(image, draw, 1, 14)
    chalk_bucket(draw, 11, 50)
    return image


# ---------------------------------------------------------------------------------------------------------------------
# Dorm decor
# ---------------------------------------------------------------------------------------------------------------------

def daisy(image, x, y):
    for dx, dy in ((1, 0), (0, 1), (2, 1), (1, 2)):
        put(image, x + dx, y + dy, (255, 252, 240, 255))
    put(image, x + 1, y + 1, (246, 190, 52, 255))


def chamomile_pot():
    image, draw = canvas(28, 40)
    leaves(image, [(9, 18, 6, 32), (18, 17, 6, 32), (13, 11, 6, 34), (14, 23, 7, 28)], 14)
    for x, y in ((5, 12), (11, 4), (17, 7), (21, 14), (9, 17), (15, 13), (3, 19), (20, 21), (13, 21)):
        daisy(image, x, y)
    image = outlined(image)
    draw = ImageDraw.Draw(image)
    draw.polygon(((5, 28), (22, 28), (20, 39), (7, 39)), fill=TERRACOTTA, outline=INK)
    box(draw, 8, 30, 2, 8, shade(TERRACOTTA, 1.25))
    box(draw, 18, 30, 2, 8, shade(TERRACOTTA, 0.78))
    box(draw, 3, 25, 22, 5, shade(TERRACOTTA, 1.08), INK)
    box(draw, 4, 26, 20, 1, shade(TERRACOTTA, 1.35))
    return image


def recital_poster_s():
    """The first recital, framed: a lantern, a guitar, and everybody's name spelled right for once."""
    image, draw = canvas(30, 42)
    box(draw, 0, 0, 30, 42, WALNUT, INK)
    box(draw, 1, 1, 28, 1, WALNUT_LIGHT)
    box(draw, 1, 1, 1, 40, WALNUT_LIGHT)
    box(draw, 3, 3, 24, 36, BRASS_LIGHT, INK)
    box(draw, 4, 4, 22, 34, (56, 48, 92, 255))
    for x, y in ((6, 6), (22, 8), (8, 13), (20, 15), (12, 6)):
        put(image, x, y, (255, 240, 180, 255))
    draw.ellipse((10, 7, 19, 16), fill=(255, 204, 104, 255), outline=(236, 144, 60, 255))
    box(draw, 14, 11, 2, 9, WOOD_DARK)
    draw.ellipse((11, 17, 18, 23), fill=(226, 142, 66, 255), outline=INK)
    draw.ellipse((9, 20, 20, 29), fill=(226, 142, 66, 255), outline=INK)
    box(draw, 14, 21, 2, 6, CREAM)
    draw.ellipse((13, 22, 16, 25), fill=INK)
    box(draw, 4, 30, 22, 8, CREAM)
    words(image, "BRAVO", 6, 31, (150, 52, 48, 255))
    box(draw, 7, 37, 16, 1, (150, 120, 92, 255))
    return image


def edge_on(h, wood, extras=()):
    """Whatever hangs on a side wall shows only its frame."""
    image, draw = canvas(8, h)
    plank(draw, 0, 0, 6, h, wood, h, upright=True)
    for y, color in extras:
        box(draw, 4, y, 4, 5, color, INK)
    return image


def rosette(draw, x, y, color):
    """A prize ribbon. 9 px wide and 17 tall."""
    for tail in (x + 1, x + 5):
        draw.polygon(((tail, y + 7), (tail + 3, y + 7), (tail + 3, y + 16), (tail + 1, y + 14), (tail, y + 16)), fill=shade(color, 0.8), outline=INK)
    draw.ellipse((x, y, x + 8, y + 8), fill=color, outline=INK)
    draw.ellipse((x + 2, y + 2, x + 6, y + 6), fill=CREAM)
    box(draw, x + 4, y + 3, 1, 3, BRASS_DARK)


def honor_shelf_s():
    image, draw = canvas(60, 40)
    plank(draw, 2, 15, 56, 13, WALNUT, 1)
    for i, color in enumerate(((198, 58, 54, 255), (62, 108, 158, 255), (232, 178, 58, 255), (92, 142, 78, 255), (146, 92, 158, 255))):
        rosette(draw, 5 + i * 10, 21 + i % 2, color)
    plank(draw, 0, 13, 60, 5, WALNUT_LIGHT, 2)
    draw.ellipse((6, 1, 16, 9), fill=BRASS, outline=INK)
    box(draw, 7, 0, 9, 4, BRASS, INK)
    box(draw, 8, 1, 2, 5, BRASS_LIGHT)
    box(draw, 10, 8, 3, 3, BRASS_DARK, INK)
    box(draw, 7, 10, 9, 4, WOOD_DARK, INK)
    box(draw, 22, 2, 15, 12, WALNUT_LIGHT, INK)
    box(draw, 24, 4, 11, 8, PAPER)
    star(image, 26, 4, BRASS_DARK)
    standing_books(draw, 42, 3, 13, 11, 12)
    return image


def bunny_cushion():
    """A lop-eared plush the size of a real one. It has been sat on, and it has forgiven everybody."""
    image, draw = canvas(32, 28)
    fur, light, fold = (240, 222, 192, 255), (255, 246, 226, 255), (206, 172, 134, 255)
    draw.ellipse((3, 11, 28, 27), fill=fur, outline=INK)
    draw.arc((4, 12, 27, 26), 20, 150, fill=fold)
    for x in (6, 19):
        draw.ellipse((x, 22, x + 6, 27), fill=light, outline=INK)
        box(draw, x + 2, 24, 3, 2, ROSE)
    draw.ellipse((7, 1, 24, 18), fill=fur, outline=INK)
    draw.arc((9, 3, 22, 16), 200, 320, fill=light)
    for x, tip in ((3, -1), (22, 1)):
        draw.polygon(((x + 2 - tip, 3), (x + 4 - tip, 3), (x + 6, 8), (x + 6, 17), (x + 3, 20), (x, 17), (x, 8)), fill=fold, outline=INK)
        box(draw, x + 2, 9, 3, 8, ROSE)
    for x in (11, 19):
        box(draw, x, 8, 2, 3, INK)
        put(image, x, 8, (255, 255, 255, 255))
    draw.ellipse((13, 10, 18, 15), fill=light)
    box(draw, 15, 11, 2, 1, (208, 104, 104, 255))
    for x, y in ((14, 13), (15, 12), (16, 12), (17, 13)):
        put(image, x, y, (128, 84, 62, 255))
    for x in (10, 20):
        box(draw, x, 12, 2, 1, (244, 176, 160, 255))
    for tip in (11, 20):
        draw.polygon(((tip, 17), (15, 19), (16, 19), (tip, 21)), fill=(196, 72, 62, 255), outline=INK)
    return image


FAIRY_BULBS = [(6, 9), (14, 13), (22, 14), (31, 10), (39, 14), (47, 14), (55, 9)]


def fairy_lights_s():
    image, draw = canvas(62, 20)
    wire = (74, 92, 56, 255)
    for start, end in ((2, 31), (31, 60)):
        for x in range(start, end):
            t = (x - start) / (end - start)
            y = 3 + round(7.5 * 4 * t * (1 - t))
            box(draw, x, y, 1, 2, wire)
    for x in (0, 29, 58):
        box(draw, x, 0, 4, 5, BRASS, INK)
    for i, (x, y) in enumerate(FAIRY_BULBS):
        color = ((255, 214, 116, 255), (255, 176, 108, 255), (255, 236, 170, 255))[i % 3]
        box(draw, x, y - 2, 3, 2, (92, 70, 40, 255))
        draw.ellipse((x - 1, y, x + 3, y + 5), fill=color, outline=INK)
        put(image, x + 1, y + 2, (255, 255, 236, 255))
    return image


def fairy_lights_e():
    image, draw = canvas(9, 58)
    for y in range(2, 56):
        sag = round(4 * abs(((y - 2) % 27) / 13.5 - 1))
        box(draw, 1 + (4 - sag) // 2, y, 1, 1, (74, 92, 56, 255))
    for y in (0, 27, 54):
        box(draw, 0, y, 4, 4, BRASS, INK)
    for i, y in enumerate((8, 17, 34, 44)):
        draw.ellipse((3, y, 7, y + 5), fill=((255, 214, 116, 255), (255, 176, 108, 255))[i % 2], outline=INK)
        put(image, 5, y + 2, (255, 255, 236, 255))
    return image


# ---------------------------------------------------------------------------------------------------------------------
# The hallway
# ---------------------------------------------------------------------------------------------------------------------

def planter_box(image, y, color=(150, 88, 50, 255)):
    """A cedar trough with iron corners, 32 px wide and 22 tall."""
    draw = ImageDraw.Draw(image)
    x = (image.width - 32) // 2
    for foot in (x + 2, x + 25):
        box(draw, foot, y + 19, 5, 3, WOOD_DARK, INK)
    plank(draw, x + 1, y + 3, 30, 9, color, 1)
    plank(draw, x + 1, y + 11, 30, 9, shade(color, 0.92), 2)
    for corner in (x + 1, x + 26):
        box(draw, corner, y + 3, 5, 17, IRON, INK)
        for rivet in (y + 6, y + 15):
            box(draw, corner + 2, rivet, 1, 1, IRON_LIGHT)
    plank(draw, x, y, 32, 5, shade(color, 1.18), 3)


def planter_bare():
    """Raked soil and a card on a stick, asking."""
    image, draw = canvas(34, 38)
    rng = random.Random(6)
    box(draw, 3, 13, 28, 6, (84, 54, 36, 255), INK)
    for _ in range(22):
        box(draw, rng.randrange(4, 28), rng.randrange(14, 17), 2, 1, rng.choice(((112, 74, 48, 255), (62, 40, 28, 255))))
    box(draw, 16, 9, 2, 8, WOOD_LIGHT, INK)
    box(draw, 9, 0, 16, 11, PAPER, INK)
    for y, w in ((3, 11), (5, 8), (7, 10)):
        box(draw, 11, y, w, 1, (150, 118, 88, 255))
    planter_box(image, 16)
    return image


def planter_marigold():
    image, _ = canvas(38, 44)
    leaves(image, [(8, 18, 6, 34), (18, 16, 7, 40), (29, 18, 6, 34)], 21)
    for x, y in ((3, 11), (10, 6), (17, 9), (24, 4), (30, 10), (6, 18), (14, 15), (21, 14), (28, 18)):
        rng = random.Random(x * 31 + y)
        for dy in range(6):
            for dx in range(6):
                if (dx in (0, 5)) + (dy in (0, 5)) < 2:
                    put(image, x + dx, y + dy, rng.choice(MARIGOLDS))
        for dx, dy in ((1, 4), (2, 5), (3, 5), (4, 4), (5, 3)):
            put(image, x + dx, y + dy, (196, 92, 28, 255))
        put(image, x + 2, y + 2, (255, 232, 140, 255))
    image = outlined(image)
    planter_box(image, 22)
    return image


def planter_lavender():
    image, draw = canvas(38, 50)
    rng = random.Random(11)
    leaves(image, [(9, 26, 6, 30), (19, 25, 7, 34), (28, 26, 6, 30)], 23, colors=((112, 142, 98, 255), (146, 172, 124, 255), (76, 106, 76, 255)))
    for i, x in enumerate((4, 8, 12, 16, 20, 24, 28, 32)):
        top = (9, 3, 7, 1, 5, 2, 8, 6)[i]
        box(draw, x + 1, top + 10, 1, 16, (96, 128, 84, 255))
        for y in range(top, top + 13, 3):
            spread = 1 if y == top else 0
            for dx in range(spread, 4 - spread):
                for dy in range(2):
                    put(image, x + dx - (y // 3) % 2, y + dy, rng.choice(LAVENDERS))
    image = outlined(image)
    planter_box(image, 28, (136, 92, 66, 255))
    return image


def honor_plaque():
    """Walnut and brass. The two dark strips are left clear for the game to letter with whoever is being honored."""
    image, draw = canvas(64, 48)
    for x in (12, 49):
        box(draw, x, 0, 3, 5, BRASS_DARK, INK)
    plank(draw, 0, 3, 64, 45, WALNUT, 1)
    box(draw, 2, 5, 60, 41, BRASS_DARK)
    box(draw, 3, 6, 58, 39, WALNUT_DARK)
    box(draw, 4, 7, 56, 11, BRASS, INK)
    box(draw, 5, 8, 54, 1, BRASS_LIGHT)
    words(image, "HONOR ROLL", 13, 10, INK)
    for side in (0, 1):
        for i in range(4):
            x = 6 + i * 2 if side == 0 else 57 - i * 2
            put(image, x, 15 - i * 2, (72, 96, 48, 255))
            put(image, x, 14 - i * 2, (104, 132, 62, 255))
    for y in (20, 32):
        box(draw, 5, y, 54, 10, (38, 46, 40, 255), BRASS)
    for x, y in ((3, 6), (59, 6), (3, 43), (59, 43)):
        box(draw, x, y, 2, 2, BRASS_LIGHT)
    return image


def gold_star():
    """Pinned beside a name on the Dean's List."""
    image, _ = canvas(9, 9)
    star(image, 1, 1, (255, 214, 88, 255))
    image = outlined(image)
    put(image, 4, 3, (255, 248, 200, 255))
    return image


if __name__ == "__main__":
    save_sheet("act1-cozy-props.png", (512, 192), {
        **{f"desk_{tier}_{side}": globals()[f"desk_{tier}_{side}"]() for tier in (1, 2, 3) for side in "sne"},
        **{f"bag_{tier}_{side}": globals()[f"bag_{tier}_{side}"]() for tier in (1, 2, 3) for side in "se"},
        "chamomile_pot": chamomile_pot(), "bunny_cushion": bunny_cushion(),
        "recital_poster_s": recital_poster_s(), "recital_poster_e": edge_on(42, WALNUT),
        "honor_shelf_s": honor_shelf_s(), "honor_shelf_e": edge_on(60, WALNUT, ((6, BRASS), (18, (198, 58, 54, 255)), (30, (62, 108, 158, 255)), (42, (232, 178, 58, 255)))),
        "fairy_lights_s": fairy_lights_s(), "fairy_lights_e": fairy_lights_e(),
        "planter_bare": planter_bare(), "planter_marigold": planter_marigold(), "planter_lavender": planter_lavender(),
        "honor_plaque": honor_plaque(), "gold_star": gold_star(), "letters": letters(),
    })
