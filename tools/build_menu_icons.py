"""Draws the menu icons: python3 tools/build_menu_icons.py [preview.png]

Every icon is described once, on a 32 unit square, and drawn again pixel by pixel for each size the game needs. Nothing is
ever resampled, so an icon is as crisp in a small window as on a Retina display. Writes Content/menu-icons.png, and
Content/menu-icons.json, which tells the game where each icon is. The names are those of MenuIcon in SchoolRush.Core.
"""

import json
import math
import sys

from PIL import Image

from cozy_art import (BRASS, BRASS_DARK, BRASS_LIGHT, CONTENT, INK, IRON, IRON_LIGHT, LEAF, LEAF_DARK, LEAF_LIGHT, PAPER, STRAW, STRAW_DARK, STRAW_LIGHT,
                      WOOD, WOOD_DARK, WOOD_LIGHT, WOOD_PALE, outlined, shade)

UNITS = 32
SIZES = (32, 28, 24, 20, 16)
COLUMNS = 14
GAP = 2

WHITE = (255, 250, 236, 255)
RED, RED_DARK = (206, 62, 50, 255), (142, 36, 34, 255)
CLAY = (190, 92, 50, 255)
BLUE, BLUE_DARK, BLUE_PALE = (84, 138, 190, 255), (50, 84, 128, 255), (176, 212, 226, 255)
CORK = (214, 158, 98, 255)
CARROT = (236, 128, 44, 255)
PLUM = (150, 74, 116, 255)
SKIN, SKIN_DEEP = (238, 184, 136, 255), (150, 92, 58, 255)
HAIR, HAIR_DARK = (112, 60, 34, 255), (58, 36, 32, 255)
GOLD_COAT = (238, 180, 62, 255)
PETAL, PETAL_DARK = (244, 150, 172, 255), (206, 88, 124, 255)

ICONS = {}


def icon(draw):
    ICONS["".join(word.capitalize() for word in draw.__name__.split("_"))] = draw
    return draw


class Pen:
    """Draws on one size of an icon. All places and lengths are in units, 32 to the side."""

    def __init__(self, size):
        self.size = size
        self.image = Image.new("RGBA", (size, size), (0, 0, 0, 0))

    def fill(self, inside, color, lit=True):
        """Colours the pixels whose middle is inside. A lit shape is lighter along its top edge and darker along its bottom one."""
        unit = UNITS / self.size
        spots = {(x, y) for x in range(self.size) for y in range(self.size) if inside((x + 0.5) * unit, (y + 0.5) * unit)}
        for x, y in spots:
            tone = 1.0
            if lit and (x, y - 1) not in spots:
                tone = 1.2
            elif lit and (x, y + 1) not in spots:
                tone = 0.78
            self.image.putpixel((x, y), shade(color, tone) if tone != 1.0 else color)

    def box(self, x0, y0, x1, y1, color, lit=False):
        """A rectangle with its edges on whole pixels. It never gets too thin to see."""
        def ends(a, b):
            start = round(a * self.size / UNITS)
            return start, max(start + 1, round(b * self.size / UNITS))
        (left, right), (top, bottom) = ends(x0, x1), ends(y0, y1)
        unit = UNITS / self.size
        self.fill(lambda x, y: left <= x / unit < right and top <= y / unit < bottom, color, lit)

    def round_box(self, x0, y0, x1, y1, radius, color, lit=True):
        def inside(x, y):
            dx, dy = max(x0 + radius - x, x - x1 + radius, 0), max(y0 + radius - y, y - y1 + radius, 0)
            return dx * dx + dy * dy <= radius * radius
        self.fill(inside, color, lit)

    def oval(self, cx, cy, rx, ry, color, lit=True):
        self.fill(lambda x, y: ((x - cx) / rx) ** 2 + ((y - cy) / ry) ** 2 <= 1, color, lit)

    def shape(self, points, color, lit=True):
        def inside(x, y):
            odd = False
            for (ax, ay), (bx, by) in zip(points, points[1:] + points[:1]):
                if (ay > y) != (by > y) and x < (bx - ax) * (y - ay) / (by - ay) + ax:
                    odd = not odd
            return odd
        self.fill(inside, color, lit)

    def line(self, points, width, color, lit=False):
        radius = max(width / 2, 0.52 * UNITS / self.size)

        def inside(x, y):
            for (ax, ay), (bx, by) in zip(points, points[1:]):
                length = (bx - ax) ** 2 + (by - ay) ** 2
                t = max(0, min(1, ((x - ax) * (bx - ax) + (y - ay) * (by - ay)) / length)) if length else 0
                if math.hypot(x - ax - t * (bx - ax), y - ay - t * (by - ay)) <= radius:
                    return True
            return False
        self.fill(inside, color, lit)

    def arc(self, cx, cy, radius, width, start, end, color):
        half = max(width / 2, 0.52 * UNITS / self.size)
        self.fill(lambda x, y: abs(math.hypot(x - cx, y - cy) - radius) <= half and start <= math.degrees(math.atan2(y - cy, x - cx)) <= end, color, lit=False)

    def ink(self):
        """Runs ink round everything drawn so far, so the next thing stands in front of it."""
        self.image = outlined(self.image)


def star(pen, cx, cy, radius, color=BRASS):
    points = []
    for i in range(10):
        reach = radius if i % 2 == 0 else radius * 0.46
        angle = math.radians(i * 36 - 90)
        points.append((cx + math.cos(angle) * reach, cy + math.sin(angle) * reach))
    pen.shape(points, color)


def person(pen, cx, top, skin, hair, coat, wide=9.0):
    """Head and shoulders. About 24 units tall."""
    pen.round_box(cx - wide, top + 14.5, cx + wide, top + 32, 5, coat)
    pen.shape([(cx - 3.4, top + 14), (cx + 3.4, top + 14), (cx, top + 20)], WHITE, lit=False)
    pen.ink()
    pen.oval(cx, top + 8, 6.6, 7, skin, lit=False)
    pen.fill(lambda x, y: ((x - cx) / 7.4) ** 2 + ((y - top - 7.4) / 7.4) ** 2 <= 1 and (y < top + 6 or abs(x - cx) > 5.4 and y < top + 10), hair)
    for eye in (cx - 3.6, cx + 1.6):
        pen.box(eye, top + 8, eye + 2, top + 10.4, INK)
    pen.ink()


def arrow(pen, x, y, reach, turn, color, stem=3.4):
    """A fat arrow round a middle. Turns are quarter circles from pointing right."""
    points = [(-reach, -stem), (0, -stem), (0, -reach), (reach, 0), (0, reach), (0, stem), (-reach, stem)]
    cos, sin = round(math.cos(turn * math.pi / 2)), round(math.sin(turn * math.pi / 2))
    pen.shape([(x + a * cos - b * sin, y + a * sin + b * cos) for a, b in points], color)


def board(pen):
    pen.box(2, 4, 30, 28, WOOD_LIGHT, lit=True)
    pen.box(5, 7, 27, 25, CORK)


def speaker(pen, box, cone):
    pen.box(3, 11, 9, 21, box, lit=True)
    pen.shape([(8, 11.5), (17, 3.5), (17, 28.5), (8, 20.5)], cone)


# The six pages of the journal

@icon
def case_board(pen):
    board(pen)
    pen.box(7, 9, 14, 17, WHITE)
    pen.box(18, 15, 25, 23, WHITE)
    pen.line([(10.5, 10.5), (21.5, 16.5)], 1.6, RED)
    pen.box(9, 9, 12, 12, RED)
    pen.box(20, 15, 23, 18, RED)
    pen.box(8, 14, 13, 15, IRON_LIGHT)
    pen.box(19, 20, 24, 21, IRON_LIGHT)


@icon
def skills(pen):
    star(pen, 16, 17, 14.6)
    pen.line([(16, 8), (12.8, 14)], 1.8, BRASS_LIGHT)


@icon
def people(pen):
    person(pen, 22, 1.5, SKIN_DEEP, HAIR_DARK, BLUE, 8)
    person(pen, 11, 5, SKIN, HAIR, RED, 9)


@icon
def campus_map(pen):
    pen.shape([(2, 6), (11, 3), (21, 7), (30, 4), (30, 26), (21, 29), (11, 25), (2, 28)], PAPER)
    pen.shape([(11, 3), (21, 7), (21, 29), (11, 25)], shade(PAPER, 0.86), lit=False)
    pen.oval(8, 11, 4, 3.4, LEAF_LIGHT, lit=False)
    pen.shape([(21, 19), (30, 16), (30, 22), (21, 25)], BLUE, lit=False)
    for x, y in ((6, 22), (11, 20), (15, 16)):
        pen.box(x, y, x + 2.4, y + 2.4, RED)
    pen.line([(20, 8), (25, 13)], 2.6, RED)
    pen.line([(25, 8), (20, 13)], 2.6, RED)


@icon
def bag(pen):
    pen.arc(16, 8, 4.6, 2.6, -180, 0, WOOD_DARK)
    pen.box(3, 16, 7, 26, shade(CLAY, 0.74), lit=True)
    pen.box(25, 16, 29, 26, shade(CLAY, 0.74), lit=True)
    pen.round_box(6, 7, 26, 30, 6, CLAY)
    pen.box(6, 15, 26, 16.5, WOOD_DARK)
    pen.round_box(9.5, 19, 22.5, 28, 2.5, shade(CLAY, 1.26))
    pen.box(14, 13, 18, 19, BRASS_LIGHT)


@icon
def settings(pen):
    def gear(x, y):
        dx, dy = x - 16, y - 16
        reach = math.hypot(dx, dy)
        turn = (math.degrees(math.atan2(dy, dx)) + 22.5) % 45
        return 4.4 < reach <= (14.4 if 10 <= turn <= 35 else 10.6)
    pen.fill(gear, BRASS)
    pen.arc(16, 16, 7.4, 1.4, -180, 180, BRASS_DARK)


# Things to do in the menus

@icon
def save(pen):
    pen.shape([(3, 3), (25, 3), (29, 7), (29, 29), (3, 29)], BLUE)
    pen.box(9, 3, 22, 12, IRON_LIGHT)
    pen.box(17, 4.5, 20, 10.5, INK)
    pen.box(7, 16, 25, 29, WHITE)
    pen.box(9, 19, 23, 20.5, CLAY)
    pen.box(9, 23, 23, 24.5, CLAY)


@icon
def load(pen):
    pen.shape([(3, 5), (12, 5), (15, 9), (27, 9), (27, 27), (3, 27)], STRAW_DARK)
    pen.box(7, 7, 24, 20, WHITE)
    pen.ink()
    pen.shape([(6, 14), (30, 14), (26, 29), (2, 29)], STRAW)
    pen.ink()
    pen.shape([(12, 16.5), (22, 21.5), (12, 26.5)], RED, lit=False)


@icon
def leave(pen):
    pen.box(3, 3, 21, 30, WOOD_LIGHT, lit=True)
    pen.box(6, 6, 18, 30, STRAW_LIGHT)
    pen.shape([(3, 3), (12, 6.5), (12, 30), (3, 30)], WOOD)
    pen.box(9, 17, 11, 19.5, BRASS_LIGHT)
    pen.ink()
    pen.shape([(14, 14.5), (21, 14.5), (21, 9), (30, 17.5), (21, 26), (21, 20.5), (14, 20.5)], WHITE)


@icon
def customize(pen):
    pen.shape([(10, 4), (22, 4), (30, 10), (27, 17), (23, 15), (23, 29), (9, 29), (9, 15), (5, 17), (2, 10)], BLUE_DARK)
    pen.shape([(10, 4), (22, 4), (16, 16)], WHITE, lit=False)
    pen.shape([(14, 6), (18, 6), (19, 17), (16, 20), (13, 17)], RED, lit=False)
    pen.box(19, 18, 21.5, 20.5, BRASS_LIGHT)
    pen.box(15, 23, 17, 25, BRASS_LIGHT)


@icon
def close(pen):
    pen.oval(16, 16, 14, 14, RED)
    pen.line([(10.5, 10.5), (21.5, 21.5)], 4, WHITE)
    pen.line([(21.5, 10.5), (10.5, 21.5)], 4, WHITE)


@icon
def new_game(pen):
    person(pen, 13, 3, SKIN, HAIR, RED, 10.5)
    star(pen, 23, 23.5, 7.6)


@icon
def host_room(pen):
    pen.box(6, 16, 26, 30, STRAW_LIGHT, lit=True)
    pen.box(9, 19, 14, 24, BLUE)
    pen.box(17, 20, 23, 30, WOOD)
    pen.shape([(16, 9), (30, 18), (2, 18)], RED)
    pen.ink()
    pen.arc(16, 11, 8.4, 2, -140, -40, BRASS_LIGHT)
    pen.box(14.6, 5.4, 17.4, 9, BRASS_LIGHT)


@icon
def join_room(pen):
    person(pen, 21, 1.5, SKIN_DEEP, HAIR_DARK, CLAY, 8)
    person(pen, 10, 4, SKIN, HAIR, BLUE, 8.5)
    pen.oval(24, 24, 7.4, 7.4, INK, lit=False)
    pen.box(22.4, 18.4, 25.6, 29.6, LEAF_LIGHT)
    pen.box(18.4, 22.4, 29.6, 25.6, LEAF_LIGHT)


# The rows of the settings page

@icon
def volume(pen):
    speaker(pen, WOOD_LIGHT, BRASS)
    pen.arc(15, 16, 7, 2.6, -48, 48, CLAY)
    pen.arc(15, 16, 13, 2.6, -48, 48, CLAY)


@icon
def mute(pen):
    speaker(pen, IRON, IRON_LIGHT)
    pen.ink()
    pen.line([(20.5, 11), (28.5, 21)], 3.4, RED)
    pen.line([(28.5, 11), (20.5, 21)], 3.4, RED)


@icon
def window_size(pen):
    pen.box(2, 4, 30, 28, WHITE)
    pen.box(2, 4, 30, 10, CLAY, lit=True)
    pen.box(5, 6, 7.5, 8.5, STRAW_LIGHT)
    pen.box(9.5, 6, 12, 8.5, LEAF_LIGHT)
    pen.line([(11, 23.5), (21, 14.5)], 2.6, BLUE_DARK)
    pen.shape([(16.5, 11.8), (25.2, 11.8), (25.2, 20.5)], BLUE_DARK, lit=False)
    pen.shape([(6.8, 17.5), (6.8, 26.2), (15.5, 26.2)], BLUE_DARK, lit=False)


@icon
def full_screen(pen):
    pen.box(13, 23, 19, 27, WOOD)
    pen.box(8, 27, 24, 30, WOOD_LIGHT, lit=True)
    pen.box(2, 3, 30, 24, WOOD_LIGHT, lit=True)
    pen.box(5, 6, 27, 21, BLUE_DARK)
    for x, y, dx, dy in ((7, 8, 1, 1), (25, 8, -1, 1), (7, 19, 1, -1), (25, 19, -1, -1)):
        pen.box(min(x, x + 6 * dx), min(y, y + 2 * dy), max(x, x + 6 * dx), max(y, y + 2 * dy), STRAW_LIGHT)
        pen.box(min(x, x + 2 * dx), min(y, y + 5 * dy), max(x, x + 2 * dx), max(y, y + 5 * dy), STRAW_LIGHT)


@icon
def move_up(pen):
    arrow(pen, 16, 16, 13.5, 3, LEAF_LIGHT, 5)


@icon
def move_down(pen):
    arrow(pen, 16, 16, 13.5, 1, LEAF_LIGHT, 5)


@icon
def move_left(pen):
    arrow(pen, 16, 16, 13.5, 2, LEAF_LIGHT, 5)


@icon
def move_right(pen):
    arrow(pen, 16, 16, 13.5, 0, LEAF_LIGHT, 5)


@icon
def sprint(pen):
    pen.shape([(10, 7), (18, 7), (20, 13), (28, 17), (30, 22), (30, 24), (9, 24)], RED)
    pen.box(9, 23, 30, 27, WHITE, lit=True)
    pen.box(10, 7, 18, 10, WHITE)
    pen.line([(17, 15.5), (20, 12.5)], 1.6, WHITE)
    pen.line([(20.5, 18), (23.5, 15)], 1.6, WHITE)
    pen.box(3, 11, 8, 13, BRASS)
    pen.box(1.8, 16, 7, 18, BRASS)
    pen.box(3, 21, 7, 23, BRASS)


@icon
def talk(pen):
    pen.shape([(7, 20), (16, 20), (7, 30)], WHITE)
    pen.round_box(2, 4, 30, 23, 6, WHITE)
    for x in (8, 14.5, 21):
        pen.box(x, 12, x + 3, 15, CLAY)


@icon
def gadget(pen):
    pen.box(18, 2, 21, 12, IRON)
    pen.round_box(8, 9, 24, 30, 2.5, IRON_LIGHT)
    pen.box(11, 12, 21, 18, LEAF_LIGHT)
    for y in (21, 24, 27):
        pen.box(11, y, 17, y + 1.2, INK)
    pen.box(18.6, 20.6, 21.4, 23.4, RED)


@icon
def sidekick(pen):
    person(pen, 12, 3, SKIN_DEEP, HAIR_DARK, GOLD_COAT, 9.8)
    arrow(pen, 23, 23, 7, 0, LEAF_LIGHT, 2.8)


@icon
def quick_case_board(pen):
    board(pen)
    pen.box(7, 9, 13, 16, WHITE)
    pen.box(9, 9, 11, 11, RED)
    pen.box(7, 19, 12, 23, WHITE)
    pen.ink()
    bolt = [(21, 3), (12, 18), (18, 18), (15, 30), (28, 13), (21, 13), (25, 3)]
    pen.line(bolt + bolt[:1], 3.2, INK)
    pen.shape(bolt, STRAW_LIGHT, lit=False)


@icon
def journal(pen):
    pen.box(6, 3, 28, 29, WHITE)
    pen.box(4, 2.5, 26, 27, RED_DARK, lit=True)
    pen.box(4, 2.5, 8, 27, shade(RED_DARK, 0.7))
    pen.box(6, 27, 28, 28.4, STRAW)
    star(pen, 17, 14.5, 7)


# Headings on the pages

@icon
def milestones(pen):
    pen.round_box(4, 4, 28, 30, 2, WOOD_LIGHT)
    pen.box(7, 7, 25, 27, WHITE)
    pen.box(11, 2, 21, 8, IRON_LIGHT, lit=True)
    pen.line([(9, 13), (11.2, 15.4), (15, 10.6)], 2.2, LEAF)
    pen.line([(9, 21), (11.2, 23.4), (15, 18.6)], 2.2, LEAF)
    pen.box(17, 12.5, 23, 14.2, IRON_LIGHT)
    pen.box(17, 20.5, 23, 22.2, IRON_LIGHT)


@icon
def clues(pen):
    pen.line([(19.5, 19.5), (27.4, 27.4)], 5, WOOD_LIGHT)
    pen.ink()
    pen.oval(13, 13, 11, 11, BRASS)
    pen.oval(13, 13, 7.6, 7.6, BLUE_PALE, lit=False)
    pen.line([(9.6, 12.6), (12.6, 9.6)], 2, WHITE)


@icon
def dorm(pen):
    pen.box(2, 6, 6, 30, WOOD_LIGHT, lit=True)
    pen.box(26, 14, 30, 30, WOOD_LIGHT, lit=True)
    pen.box(6, 22, 26, 27, WOOD, lit=True)
    pen.round_box(6, 12, 15, 19, 2.6, WHITE)
    pen.box(6, 18, 26, 23, WHITE)
    pen.shape([(12, 16), (26, 16), (26, 24), (12, 24)], RED)
    pen.box(16, 16, 18, 24, STRAW_LIGHT)
    pen.box(21, 16, 23, 24, STRAW_LIGHT)


@icon
def report_card(pen):
    pen.box(5, 2, 27, 30, WHITE, lit=True)
    pen.box(5, 2, 27, 7, BLUE, lit=True)
    pen.line([(10.5, 21), (14.5, 10.5), (18.5, 21)], 2.4, RED)
    pen.box(11.5, 16.4, 17.5, 18.4, RED)
    pen.box(20, 13, 25, 14.8, RED)
    pen.box(21.6, 11.4, 23.4, 16.4, RED)
    pen.box(9, 24, 23, 25.6, IRON_LIGHT)


@icon
def incidents(pen):
    pen.shape([(16, 1.5), (31, 29.5), (1, 29.5)], GOLD_COAT)
    pen.box(14.2, 11, 17.8, 20.5, INK)
    pen.box(14.2, 23, 17.8, 26.4, INK)


# Places on the campus map

@icon
def classrooms(pen):
    pen.box(2, 4, 30, 25, WOOD_LIGHT, lit=True)
    pen.box(5, 7, 27, 22, LEAF_DARK)
    pen.box(8, 10, 19, 11.6, WHITE)
    pen.box(8, 14, 16, 15.6, WHITE)
    pen.line([(18, 19), (21, 14.5), (24, 17)], 1.6, STRAW_LIGHT)
    pen.box(4, 25, 28, 28, WOOD, lit=True)
    pen.box(19, 23.4, 25, 25.4, WHITE)


@icon
def rooftop(pen):
    pen.oval(16, 13, 10, 10, BRASS)
    pen.oval(16, 13, 6, 6, STRAW_LIGHT, lit=False)
    pen.ink()
    pen.box(2, 19, 30, 30, CLAY)
    pen.box(2, 17, 30, 20, PAPER, lit=True)
    for x in (9, 21):
        pen.box(x, 20, x + 1.2, 25, RED_DARK)
    pen.box(15, 25, 16.2, 30, RED_DARK)
    pen.box(2, 24.4, 30, 25.6, RED_DARK)


@icon
def courtyard(pen):
    pen.box(13.4, 18, 18.6, 30, WOOD, lit=False)
    pen.box(13.4, 18, 15, 30, WOOD_LIGHT)
    pen.ink()
    for x, y, r in ((9, 15, 6.8), (23, 15, 6.8), (16, 9.4, 7.4)):
        pen.oval(x, y, r, r, LEAF)
    pen.box(9, 12, 23, 19, LEAF)
    for x, y in ((8, 11), (13, 6), (19, 11), (24, 13)):
        pen.box(x, y, x + 3, y + 2, LEAF_LIGHT)
    for x, y in ((11, 17), (20, 18)):
        pen.box(x, y, x + 3, y + 2, LEAF_DARK)


@icon
def hangout(pen):
    pen.box(5, 12, 27, 30, WOOD)
    for x in (9, 23):
        pen.box(x, 12, x + 1.2, 30, WOOD_DARK)
    pen.box(11, 16, 21, 30, WOOD_PALE)
    pen.shape([(16, 2), (30, 13), (2, 13)], IRON)
    pen.line([(18.6, 18), (14, 18), (14, 22), (18, 22), (18, 26.4), (13.4, 26.4)], 2, RED)


@icon
def garden(pen):
    for tip in ((17, 3), (24, 3.5), (28.5, 9)):
        pen.line([(20, 12), tip], 3.4, LEAF_LIGHT, lit=True)
    pen.ink()
    pen.shape([(14, 9), (20, 9), (23, 12), (23, 18), (14, 25), (3.5, 29), (2.6, 28), (7, 17)], CARROT)
    pen.line([(12, 13), (15.4, 16)], 1.4, shade(CARROT, 0.7))
    pen.line([(9, 19), (12, 22)], 1.4, shade(CARROT, 0.7))
    pen.line([(17, 18), (19, 20)], 1.4, shade(CARROT, 0.7))


@icon
def music_room(pen):
    pen.box(10, 5, 13, 24, PLUM)
    pen.box(25, 3, 28, 21, PLUM)
    pen.shape([(10, 5), (28, 2.5), (28, 8), (10, 10.5)], shade(PLUM, 1.2))
    pen.oval(8, 24.5, 5.4, 4.4, PLUM)
    pen.oval(23, 21.5, 5.4, 4.4, PLUM)


# The belt along the bottom of the screen

@icon
def walk(pen):
    for x, y in ((9, 5), (22, 9)):
        pen.oval(x, y + 5.5, 5, 7, STRAW)
        pen.round_box(x - 3.6, y + 14, x + 3.6, y + 20, 2.4, STRAW)

# The student planner

@icon
def planner(pen):
    pen.round_box(3, 4, 29, 29, 2.4, LEAF_DARK)
    pen.box(5, 6, 15.4, 26, WHITE)
    pen.box(16.6, 6, 27, 26, PAPER)
    pen.box(15.4, 5, 16.6, 27, shade(LEAF_DARK, 0.7))
    pen.line([(7, 11.6), (9, 13.8), (12.8, 9)], 2, LEAF)
    pen.box(7, 17.4, 13.4, 19, IRON_LIGHT)
    pen.box(7, 21.4, 12, 23, IRON_LIGHT)
    pen.box(18.4, 10, 24.8, 11.6, IRON_LIGHT)
    pen.box(18.4, 14, 23.6, 15.6, IRON_LIGHT)
    pen.box(20, 18, 24, 31, RED, lit=True)


@icon
def today(pen):
    pen.box(4, 5, 28, 30, WHITE, lit=True)
    pen.box(4, 5, 28, 12, RED, lit=True)
    pen.line([(9.6, 20.4), (14.4, 25.6), (23, 15.6)], 3.4, LEAF)
    pen.ink()
    for x in (8, 21):
        pen.box(x, 1.6, x + 3, 8, IRON_LIGHT, lit=True)


@icon
def notebook(pen):
    pen.box(5, 5, 24, 30, STRAW_LIGHT, lit=True)
    for y in (12, 16.4, 20.8, 25.2):
        pen.box(8, y, 21, y + 1.4, BLUE)
    pen.box(5, 5, 24, 8.6, WOOD_DARK)
    for x in (7, 12, 17, 21.4):
        pen.box(x, 2, x + 1.8, 8, IRON_LIGHT)
    pen.ink()
    pen.line([(29, 11), (20.4, 26)], 4.4, BRASS)
    pen.shape([(18.4, 24.8), (22.4, 27.2), (17.6, 30.6)], INK, lit=False)


@icon
def gift(pen):
    pen.box(4, 15, 28, 30, RED, lit=True)
    pen.box(2.4, 10.4, 29.6, 16, shade(RED, 1.12), lit=True)
    pen.box(13.4, 10.4, 18.6, 30, BRASS_LIGHT)
    pen.ink()
    pen.oval(10.6, 6.8, 5, 3.6, BRASS)
    pen.oval(21.4, 6.8, 5, 3.6, BRASS)
    pen.box(14, 5, 18, 10, BRASS_LIGHT)


@icon
def animals(pen):
    pen.line([(13, 26), (13, 30.4)], 2, BRASS)
    pen.line([(19, 26), (19, 30.4)], 2, BRASS)
    for x, y in ((18.6, 4.4), (22, 3.2), (25.2, 5)):
        pen.oval(x, y, 2.4, 2.8, RED)
    pen.shape([(27, 9), (31, 11.4), (27, 13.4)], BRASS)
    pen.shape([(2, 8), (9, 12), (12, 22), (5, 20)], shade(WHITE, 0.84))
    pen.oval(15, 20, 10.4, 7.6, WHITE)
    pen.oval(22.4, 10.6, 5.6, 5.8, WHITE)
    pen.shape([(18, 9), (26.6, 13), (24.6, 22), (14, 20)], WHITE, lit=False)
    pen.oval(13.6, 20, 5, 3.4, STRAW_LIGHT)
    pen.box(23, 8.4, 25.2, 10.8, INK)
    pen.box(25, 14, 27.4, 18, RED)


@icon
def upgrades(pen):
    pen.line([(8, 27), (20, 12)], 4.6, WOOD_LIGHT)
    pen.ink()
    pen.shape([(9.6, 6), (15, 2), (29, 13.4), (24.6, 19), (18.4, 14), (15.4, 14)], IRON_LIGHT)
    pen.shape([(24, 9.4), (29, 13.4), (24.6, 19), (20, 15.2)], IRON, lit=False)


# The Hearts page of the planner

@icon
def hearts(pen):
    def heart(x, y):
        dx, dy = (x - 16) / 11.6, (18.2 - y) / 11.6
        return (dx * dx + dy * dy - 1) ** 3 - dx * dx * dy ** 3 <= 0
    pen.fill(heart, RED)
    pen.oval(9.6, 10.6, 2.8, 2.2, PETAL, lit=False)


@icon
def police_badge(pen):
    pen.shape([(16, 1.6), (20, 5), (28.6, 5), (28.6, 16), (25, 24), (16, 30.6), (7, 24), (3.4, 16), (3.4, 5), (12, 5)], BRASS)
    pen.shape([(16, 6.4), (24.8, 8.4), (24.8, 15.6), (22, 21.6), (16, 26.4), (10, 21.6), (7.2, 15.6), (7.2, 8.4)], BLUE_DARK, lit=False)
    star(pen, 16, 15.6, 7, BRASS_LIGHT)


@icon
def blossom_pin(pen):
    pen.line([(17, 17), (28.4, 28.6)], 2.6, IRON_LIGHT)
    pen.ink()
    pen.shape([(17, 24), (24, 18), (30, 18), (27, 24)], LEAF_LIGHT)
    pen.ink()
    for turn in range(5):
        angle = math.radians(turn * 72 - 90)
        pen.oval(13.4 + math.cos(angle) * 6.6, 13.6 + math.sin(angle) * 6.6, 5.2, 5.2, PETAL)
    for turn in range(5):
        angle = math.radians(turn * 72 - 54)
        pen.line([(13.4, 13.6), (13.4 + math.cos(angle) * 7, 13.6 + math.sin(angle) * 7)], 1.2, PETAL_DARK)
    pen.oval(13.4, 13.6, 3.4, 3.4, BRASS_LIGHT)


def main(preview=None):
    drawn = {}
    for size in SIZES:
        for name, draw in ICONS.items():
            pen = Pen(size)
            draw(pen)
            drawn[name, size] = outlined(pen.image)

    rows = math.ceil(len(ICONS) / COLUMNS)
    width = COLUMNS * (max(SIZES) + GAP)
    sheet = Image.new("RGBA", (width, sum(rows * (size + GAP) for size in SIZES)), (0, 0, 0, 0))
    blocks, top = [], GAP // 2
    for size in SIZES:
        blocks.append({"px": size, "y": top})
        for i, name in enumerate(ICONS):
            sheet.paste(drawn[name, size], (GAP // 2 + i % COLUMNS * (size + GAP), top + i // COLUMNS * (size + GAP)))
        top += rows * (size + GAP)
    sheet.save(CONTENT / "menu-icons.png", optimize=True)
    layout = {"columns": COLUMNS, "gap": GAP, "sizes": blocks, "icons": list(ICONS)}
    (CONTENT / "menu-icons.json").write_text(json.dumps(layout, indent=2) + "\n", encoding="utf-8", newline="\n")
    print(f"{len(ICONS)} icons at {len(SIZES)} sizes, {sheet.width}x{sheet.height}")

    if preview:
        cell, zoom = 40, 4
        grounds = ((246, 209, 154, 255), (103, 50, 24, 255))
        picture = Image.new("RGBA", (10 * cell * zoom, math.ceil(len(ICONS) / 10) * cell * zoom * 2))
        for i, name in enumerate(ICONS):
            for half, size in enumerate((32, 16)):
                tile = Image.new("RGBA", (cell, cell), grounds[half])
                art = drawn[name, size]
                tile.alpha_composite(art, ((cell - size) // 2, (cell - size) // 2))
                picture.paste(tile.resize((cell * zoom, cell * zoom), Image.NEAREST), (i % 10 * cell * zoom, (i // 10 * 2 + half) * cell * zoom))
        picture.save(preview)


if __name__ == "__main__":
    main(*sys.argv[1:2])
