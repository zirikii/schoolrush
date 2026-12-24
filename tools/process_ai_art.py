#!/usr/bin/env python3
"""Turn AI source sheets into School Rush runtime atlases.

Source generations stay outside the repo. This script keys the chroma
background, finds each sprite, downscales it to the engine cell at native
resolution, snaps everything to one shared palette, adds a 1px outline, and
packs the atlases the game loads.

The world uses a 32 px tile drawn at 2x. Characters are 32x64 cells with
Stardew proportions; furniture is 32x48; props are packed at the exact size
the engine blits them, so nothing is rescaled at draw time.
"""
from __future__ import annotations

import argparse
import os
import statistics

from PIL import Image, ImageOps

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "src", "SchoolRush", "Content")
DEFAULT_SRC = "/cursor/stores/bc-d882fc27-7600-5e79-a731-5aae020c10cb/internal/ai-art/generations-hd"

TILE = 32
CHAR_W, CHAR_H = 32, 64
FURN_W, FURN_H = 32, 48
STUDENT_HEIGHT = 54
TEACHER_HEIGHT = 60

# Atlas row order matches Constants.StudentRoster, then the two teachers.
CHAR_SHEETS = [
    ("maya-b", STUDENT_HEIGHT),
    ("leo", STUDENT_HEIGHT),
    ("pip", STUDENT_HEIGHT),
    ("toby", STUDENT_HEIGHT),
    ("milo", STUDENT_HEIGHT),
    ("zoe", STUDENT_HEIGHT),
    ("hana", STUDENT_HEIGHT),
    ("sam", STUDENT_HEIGHT),
    ("cleo", STUDENT_HEIGHT),
    ("ben", STUDENT_HEIGHT),
    ("nora", STUDENT_HEIGHT),
    ("jax", STUDENT_HEIGHT),
    ("harper", TEACHER_HEIGHT),
    ("barnaby", TEACHER_HEIGHT),
]

# Motion sheets: row 0 is the front walk plus a front seated pose, row 1 the
# back walk. A few generations put a back view in the front row, or a side
# seat where the front seat belongs; these tables skip those frames.
FRONT_WALK_COLS = {"pip": [0, 2, 3], "jax": [0, 2, 3]}
BACKWALK_SHEETS = {"pip", "toby", "cleo"}
MAIN_SHEET_FRONT_SEAT = {"toby", "cleo"}

# Seated atlas block (rows 14-27). Columns per engine direction:
# N and S hold idle, breath, write, write, fidget, hand raise, doze, blink,
# then two crouch frames; E and W hold idle, breath and two crouch frames.
SEAT_COLS = {0: 0, 2: 10, 1: 20, 3: 24}
# Cell row of the chair seat: 14 px above the floor line at the cell bottom.
SEAT_ROW = CHAR_H - 14
HIP_FRACTION = 0.60
CHAIR_HEIGHT = 28

# Generated sheets: row 0 front/S, row 1 back/N, row 2 facing left/W.
# Engine dirs: N=0, E=1, S=2, W=3. East mirrors the left-facing row so the
# profile is identical both ways.
ROW_FOR_DIR = {0: 1, 1: 2, 2: 0, 3: 2}
FLIP_DIR = {1}
OUTLINE = (42, 24, 16, 255)
WALL_FILL = (236, 214, 172, 255)
WOOD_FILL = (176, 112, 58, 255)

# Hand-picked ramps so the shared palette keeps skin, hair, cloth, wood, and UI gold.
SEED_COLORS = [
    (42, 24, 16), (72, 40, 24), (112, 52, 32), (138, 78, 40), (181, 106, 52),
    (212, 146, 74), (240, 200, 120), (246, 230, 196), (255, 246, 228),
    (255, 220, 180), (241, 194, 155), (232, 179, 138), (198, 136, 91),
    (166, 107, 70), (145, 88, 56), (90, 52, 36), (59, 36, 28), (35, 32, 46),
    (201, 83, 67), (184, 90, 43), (58, 139, 104), (47, 138, 82), (72, 148, 82),
    (40, 96, 50), (76, 127, 176), (61, 110, 154), (129, 116, 176), (194, 87, 122),
    (217, 155, 56), (217, 122, 65), (58, 155, 150), (103, 153, 156),
    (176, 78, 62), (120, 48, 40), (126, 196, 232), (255, 255, 255),
    (240, 200, 90), (28, 84, 48), (20, 16, 14), (112, 60, 168), (150, 96, 200),
    (40, 110, 120), (96, 168, 216), (180, 210, 230),
]


def load_rgb(path: str) -> Image.Image:
    return Image.open(path).convert("RGB")


def is_key(rgb: tuple[int, int, int], key: tuple[int, int, int]) -> bool:
    r, g, b = rgb
    kr, kg, kb = key
    dist = abs(r - kr) + abs(g - kg) + abs(b - kb)
    # Purple UI fills sit near the magenta key in L1 distance, so key on
    # chroma instead: high red and blue, and green well below both.
    chroma = g < 70 and r > 160 and b > 120 and r > g + 80 and b > g + 60
    # Generated drop shadows are a darker magenta that the distance test misses.
    shadow = g < 90 and r > g + 60 and b > g + 50 and abs(r - b) < 80 and abs(kr - kb) < 120
    return dist <= 80 or chroma or shadow


def sample_key(im: Image.Image) -> tuple[int, int, int]:
    px = im.load()
    w, h = im.size
    samples = [px[2, 2], px[w - 3, 2], px[2, h - 3], px[w - 3, h - 3], px[w // 2, 2]]
    samples.sort()
    return samples[len(samples) // 2]


def key_image(im: Image.Image) -> Image.Image:
    key = sample_key(im)
    src = im.load()
    out = Image.new("RGBA", im.size, (0, 0, 0, 0))
    dst = out.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            rgb = src[x, y]
            if not is_key(rgb, key):
                dst[x, y] = (rgb[0], rgb[1], rgb[2], 255)
    return despeckle(out)


def despeckle(im: Image.Image) -> Image.Image:
    """Drop isolated JPEG fringe pixels left around keyed sprites."""
    px = im.load()
    w, h = im.size
    out = im.copy()
    dst = out.load()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            if px[x, y][3] == 0:
                continue
            n = sum(1 for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)) if px[x + dx, y + dy][3] > 0)
            if n <= 1:
                dst[x, y] = (0, 0, 0, 0)
    return out


def crop_opaque(im: Image.Image) -> Image.Image | None:
    box = im.getchannel("A").getbbox()
    if box is None:
        return None
    return im.crop(box)


def slice_grid(im: Image.Image, cols: int, rows: int, inset: float = 0.04) -> list[list[Image.Image]]:
    keyed = key_image(im)
    box = keyed.getchannel("A").getbbox()
    if box is None:
        raise RuntimeError("sheet has no keyed content")
    x0, y0, x1, y1 = box
    cw = (x1 - x0) / cols
    ch = (y1 - y0) / rows
    grid: list[list[Image.Image]] = []
    for r in range(rows):
        row: list[Image.Image] = []
        for c in range(cols):
            cx0 = int(x0 + c * cw + cw * inset)
            cy0 = int(y0 + r * ch + ch * inset)
            cx1 = int(x0 + (c + 1) * cw - cw * inset)
            cy1 = int(y0 + (r + 1) * ch - ch * inset)
            row.append(keyed.crop((cx0, cy0, cx1, cy1)))
        grid.append(row)
    return grid


def bands(counts: list[int], min_gap: int, min_size: int) -> list[tuple[int, int]]:
    """Split a projection profile into runs of content separated by empty gaps."""
    runs: list[tuple[int, int]] = []
    start = None
    gap = 0
    for i, c in enumerate(counts):
        if c > 0:
            if start is None:
                start = i
            gap = 0
        elif start is not None:
            gap += 1
            if gap >= min_gap:
                runs.append((start, i - gap + 1))
                start = None
                gap = 0
    if start is not None:
        runs.append((start, len(counts)))
    return [r for r in runs if r[1] - r[0] >= min_size]


def segment_sheet(keyed: Image.Image) -> list[list[Image.Image]]:
    """Rows of sprites, left to right, found from alpha projections."""
    alpha = keyed.getchannel("A")
    w, h = alpha.size
    ap = alpha.load()
    row_counts = [sum(1 for x in range(0, w, 2) if ap[x, y] > 0) for y in range(h)]
    rows = bands(row_counts, min_gap=6, min_size=40)
    out: list[list[Image.Image]] = []
    for y0, y1 in rows:
        col_counts = [sum(1 for y in range(y0, y1, 2) if ap[x, y] > 0) for x in range(w)]
        cols = bands(col_counts, min_gap=5, min_size=16)
        sprites = []
        for x0, x1 in cols:
            sprite = crop_opaque(keyed.crop((x0, y0, x1, y1)))
            if sprite is not None and sprite.size[1] >= 30:
                sprites.append(sprite)
        out.append(sprites)
    return out


def resize_rgba(im: Image.Image, size: tuple[int, int]) -> Image.Image:
    """BOX-resize without bleeding keyed black into the sprite.

    Transparent pixels are stored as (0, 0, 0, 0). A plain RGBA BOX resize
    averages that black into neighboring wood and cloth, so flood the
    transparent area with the sprite's mean color first.
    """
    rgba = im.convert("RGBA")
    px = rgba.load()
    w, h = rgba.size
    opaque = [px[x, y][:3] for y in range(0, h, 2) for x in range(0, w, 2) if px[x, y][3] >= 16]
    if not opaque:
        return Image.new("RGBA", size, (0, 0, 0, 0))
    fill = tuple(sum(c[i] for c in opaque) // len(opaque) for i in range(3))
    flooded = Image.new("RGB", (w, h), fill)
    flooded.paste(rgba.convert("RGB"), mask=rgba.getchannel("A").point(lambda a: 255 if a >= 16 else 0))
    rgb = flooded.resize(size, Image.Resampling.BOX)
    alpha = rgba.getchannel("A").resize(size, Image.Resampling.BOX)
    out = rgb.convert("RGBA")
    out.putalpha(alpha.point(lambda a: 255 if a >= 110 else 0))
    return out


def scale_sprite(sprite: Image.Image, scale: float) -> Image.Image:
    sw, sh = sprite.size
    return resize_rgba(sprite, (max(1, int(round(sw * scale))), max(1, int(round(sh * scale)))))


def place_bottom(sprite: Image.Image, tw: int, th: int, margin: int = 1) -> Image.Image:
    canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    sw, sh = sprite.size
    if sw > tw - 2 * margin:
        cut = (sw - (tw - 2 * margin)) // 2
        sprite = sprite.crop((cut, 0, cut + tw - 2 * margin, sh))
        sw = sprite.size[0]
    if sh > th - margin:
        sprite = sprite.crop((0, sh - (th - margin), sw, sh))
        sh = sprite.size[1]
    canvas.paste(sprite, ((tw - sw) // 2, th - sh - margin), sprite)
    return canvas


def fit_sprite(sprite: Image.Image, tw: int, th: int, bottom: bool = True) -> Image.Image:
    cropped = crop_opaque(sprite.convert("RGBA"))
    canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    if cropped is None:
        return canvas
    sw, sh = cropped.size
    scale = min((tw - 2) / max(1, sw), (th - 2) / max(1, sh))
    nw = max(1, int(round(sw * scale)))
    nh = max(1, int(round(sh * scale)))
    resized = resize_rgba(cropped, (nw, nh))
    x = (tw - nw) // 2
    y = th - nh - 1 if bottom else (th - nh) // 2
    canvas.paste(resized, (x, y), resized)
    return canvas


def outline_sprite(im: Image.Image, color: tuple[int, int, int, int] = OUTLINE) -> Image.Image:
    src = im.load()
    out = im.copy()
    dst = out.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            if src[x, y][3] >= 16:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] >= 16:
                    dst[x, y] = color
                    break
    return out


def flatten(im: Image.Image):
    rgba = im.convert("RGBA")
    if hasattr(rgba, "get_flattened_data"):
        return list(rgba.get_flattened_data())
    return list(rgba.getdata())


def collect_palette(images: list[Image.Image], colors: int) -> Image.Image:
    pixels: list[tuple[int, int, int]] = list(SEED_COLORS) * 60
    for im in images:
        data = flatten(im)
        step = max(1, len(data) // 3000)
        for i in range(0, len(data), step):
            pix = data[i]
            if len(pix) == 4:
                r, g, b, a = pix
                if a >= 16:
                    pixels.append((r, g, b))
            else:
                pixels.append(pix[:3])
    mosaic = Image.new("RGB", (len(pixels), 1))
    mosaic.putdata(pixels)
    return mosaic.quantize(colors=colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)


def quantize_rgba(im: Image.Image, palette: Image.Image) -> Image.Image:
    rgba = im.convert("RGBA")
    alpha = rgba.getchannel("A")
    rgb = Image.new("RGB", rgba.size, (0, 0, 0))
    rgb.paste(rgba.convert("RGB"), mask=alpha)
    q = rgb.quantize(palette=palette, dither=Image.Dither.NONE).convert("RGB")
    out = q.convert("RGBA")
    out.putalpha(alpha.point(lambda a: 255 if a >= 16 else 0))
    return out


def opaque_bbox(im: Image.Image) -> tuple[int, int, int, int]:
    return im.getchannel("A").getbbox() or (0, 0, im.size[0], im.size[1])


def head_box(im: Image.Image) -> tuple[int, int, int, int]:
    x0, y0, x1, y1 = opaque_bbox(im)
    head_h = max(6, int((y1 - y0) * 0.30))
    return x0, y0, x1, y0 + head_h


def breath_frame(im: Image.Image) -> Image.Image:
    """Idle breath: drop the upper body one pixel and keep the legs planted."""
    src = im.convert("RGBA")
    out = Image.new("RGBA", src.size, (0, 0, 0, 0))
    w, h = src.size
    _, y0, _, y1 = opaque_bbox(src)
    legs = y0 + int((y1 - y0) * 0.62)
    out.paste(src.crop((0, 0, w, legs)), (0, 1))
    out.paste(src.crop((0, legs, w, h)), (0, legs))
    return out


def eye_band(im: Image.Image) -> tuple[int, int, int, int]:
    x0, y0, x1, y1 = head_box(im)
    hh = y1 - y0
    return x0 + 2, y0 + int(hh * 0.45), x1 - 2, y0 + int(hh * 0.80)


def blink_frame(im: Image.Image) -> Image.Image:
    out = im.copy()
    px = out.load()
    x0, y0, x1, y1 = eye_band(out)
    for y in range(y0, y1):
        for x in range(x0, x1):
            r, g, b, a = px[x, y]
            if a < 16:
                continue
            if r > 200 and g > 200 and b > 190:
                px[x, y] = (72, 40, 32, 255)
    return out


def expression_frame(im: Image.Image, kind: int) -> Image.Image:
    out = im.copy()
    px = out.load()
    hx0, hy0, hx1, hy1 = head_box(out)
    hw, hh = hx1 - hx0, hy1 - hy0
    if kind == 1:
        out = blink_frame(out)
    elif kind == 0:
        for cx in (hx0 + int(hw * 0.28), hx0 + int(hw * 0.68)):
            cy = hy0 + int(hh * 0.82)
            for dx in range(2):
                x, y = cx + dx, cy
                if 0 <= x < out.size[0] and 0 <= y < out.size[1] and px[x, y][3] >= 16:
                    r, g, b, a = px[x, y]
                    px[x, y] = (min(255, r + 26), max(0, g - 22), max(0, b - 18), 255)
    elif kind == 2:
        x, y = hx0 + hw // 2, hy0 + int(hh * 0.92)
        for dx in range(2):
            if 0 <= x + dx < out.size[0] and 0 <= y < out.size[1] and px[x + dx, y][3] >= 16:
                px[x + dx, y] = (120, 48, 40, 255)
    elif kind == 3:
        x, y = min(out.size[0] - 2, hx1), max(1, hy0 + 2)
        for dx, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            if 0 <= x + dx < out.size[0] and 0 <= y + dy < out.size[1]:
                px[x + dx, y + dy] = (255, 236, 180, 255)
    return out


def pick_walk_cycle(frames: list[Image.Image]) -> list[Image.Image]:
    """Four walk frames; a three-pose source closes the loop with the first pose mirrored."""
    if len(frames) >= 4:
        return frames[:4]
    if len(frames) == 3:
        return [frames[0], frames[1], frames[2], ImageOps.mirror(frames[0])]
    if len(frames) == 2:
        return [frames[0], frames[1], ImageOps.mirror(frames[0]), ImageOps.mirror(frames[1])]
    raise RuntimeError("walk cycle needs at least two frames")


def sheet_scale(sprites: list[Image.Image], target_height: int) -> float:
    return target_height / statistics.median(s.size[1] for s in sprites)


def extract_character(src: str, name: str, target_height: int) -> dict[tuple, Image.Image]:
    """Scaled, uncelled sprites for one character.

    Side views come from the main sheet. Front and back walk cycles and the
    front seated pose come from the motion sheet, which has exaggerated
    strides; a few characters get their back walk from a dedicated sheet.
    """
    main_rows = segment_sheet(key_image(load_rgb(os.path.join(src, f"hd-char-{name}.jpg"))))
    if len(main_rows) < 3:
        raise RuntimeError(f"{name}: expected 4 sprite rows, found {len(main_rows)}")
    parsed = []
    standing_heights = []
    for sprites in main_rows[:4]:
        tallest = max(s.size[1] for s in sprites)
        standing = [s for s in sprites if s.size[1] >= tallest * 0.86]
        seated = [s for s in sprites if s.size[1] < tallest * 0.86]
        standing_heights.append(standing[0].size[1])
        parsed.append((standing, seated))
    scale = target_height / statistics.median(standing_heights)

    name = name.split("-")[0]
    motion = segment_sheet(key_image(load_rgb(os.path.join(src, f"hd-motion-{name}.jpg"))))
    front_cols = FRONT_WALK_COLS.get(name, [0, 1, 2, 3])
    front_walk = [motion[0][c] for c in front_cols]
    if name in BACKWALK_SHEETS:
        back_walk = segment_sheet(key_image(load_rgb(os.path.join(src, f"hd-backwalk-{name}.jpg"))))[0][:4]
    else:
        back_walk = motion[1][:4]
    front_scale = sheet_scale(front_walk, target_height)
    back_scale = sheet_scale(back_walk, target_height)

    frames: dict[tuple, Image.Image] = {}
    for direction in range(4):
        standing, _ = parsed[min(ROW_FOR_DIR[direction], len(parsed) - 1)]
        idle = standing[0]
        if direction == 0:
            walks = [scale_sprite(w, back_scale) for w in pick_walk_cycle(back_walk)]
        elif direction == 2:
            walks = [scale_sprite(w, front_scale) for w in pick_walk_cycle(front_walk)]
        else:
            side = standing[1:] or [idle]
            walks = [scale_sprite(side[min(i, len(side) - 1)], scale) for i in (0, 1, 2, 1)]
            if direction in FLIP_DIR:
                walks = [ImageOps.mirror(w) for w in walks]
        if direction in FLIP_DIR:
            idle = ImageOps.mirror(idle)
        frames[(direction, "idle")] = scale_sprite(idle, scale)
        for i, walk in enumerate(walks):
            frames[(direction, "walk", i)] = walk

    if name in MAIN_SHEET_FRONT_SEAT:
        front_seat = scale_sprite(main_rows[0][-1], scale)
    else:
        front_seat = scale_sprite(motion[0][4], front_scale)
    frames[(2, "seat")] = front_seat
    side_seat = scale_sprite(main_rows[2][-1], scale)
    frames[(3, "seat")] = side_seat
    frames[(1, "seat")] = ImageOps.mirror(side_seat)
    return frames


def prepare_characters(src: str) -> tuple[list[dict[tuple, Image.Image]], list[Image.Image]]:
    extras: list[Image.Image] = []
    prepared: list[dict[tuple, Image.Image]] = []
    for name, height in CHAR_SHEETS:
        frames = extract_character(src, name, height)
        row_frames: dict[tuple, Image.Image] = {}
        for key, sprite in frames.items():
            fitted = outline_sprite(place_bottom(sprite, CHAR_W, CHAR_H, margin=2))
            row_frames[key] = fitted
            extras.append(fitted)
        prepared.append(row_frames)
    return prepared, extras


def shift_rows(im: Image.Image, y0: int, y1: int, dx: int, dy: int) -> Image.Image:
    """Move the band of rows [y0, y1) by (dx, dy) over the rest of the sprite."""
    w = im.size[0]
    band = im.crop((0, y0, w - dx, y1))
    out = im.copy()
    out.paste((0, 0, 0, 0), (0, y0, w, y1))
    if dy < 0:
        # Lifting the band would open a gap above the rows below it; keep them.
        out.alpha_composite(im.crop((0, y1 + dy, w, y1)), (0, y1 + dy))
    out.alpha_composite(band, (dx, max(0, y0 + dy)))
    return out


def back_seated(idle: Image.Image) -> Image.Image:
    """Seen from behind a seated body is the upper half resting on the seat;
    the chair, drawn in front, covers the hips and the legs point away."""
    x0, y0, x1, y1 = opaque_bbox(idle)
    hip = y0 + int(round((y1 - y0) * HIP_FRACTION))
    upper = idle.crop((0, y0, CHAR_W, hip + 2))
    out = Image.new("RGBA", (CHAR_W, CHAR_H), (0, 0, 0, 0))
    out.alpha_composite(upper, (0, SEAT_ROW - (hip - y0)))
    return out


def crouch(idle: Image.Image, seated_hip: int, t: float) -> Image.Image:
    """Sink the upper body toward the seat and fold the legs into what is left."""
    x0, y0, x1, y1 = opaque_bbox(idle)
    hip = y0 + int(round((y1 - y0) * HIP_FRACTION))
    target = int(round(hip + (seated_hip - hip) * t))
    drop = target - hip
    out = Image.new("RGBA", (CHAR_W, CHAR_H), (0, 0, 0, 0))
    legs = idle.crop((0, hip, CHAR_W, y1))
    leg_h = max(2, y1 - target)
    out.alpha_composite(legs.resize((CHAR_W, leg_h), Image.Resampling.NEAREST), (0, target))
    out.alpha_composite(idle.crop((0, y0, CHAR_W, hip)), (0, y0 + drop))
    return out


def head_rows(im: Image.Image, standing_height: int) -> tuple[int, int]:
    _, y0, _, _ = opaque_bbox(im)
    return y0, y0 + int(standing_height * 0.34)


def seat_hip(im: Image.Image) -> int:
    _, y0, _, y1 = opaque_bbox(im)
    return y0 + int(round((y1 - y0) * 0.62))


def dominant_color(im: Image.Image, box: tuple[int, int, int, int], fallback: tuple[int, int, int]) -> tuple[int, int, int]:
    counts: dict[tuple[int, int, int], int] = {}
    px = im.load()
    for y in range(box[1], box[3]):
        for x in range(box[0], box[2]):
            r, g, b, a = px[x, y]
            if a >= 16 and (r, g, b) != OUTLINE[:3]:
                counts[(r, g, b)] = counts.get((r, g, b), 0) + 1
    return max(counts, key=counts.get) if counts else fallback


def raise_hand(im: Image.Image, sleeve: tuple[int, int, int], skin: tuple[int, int, int], head_top: int, shoulder: int) -> Image.Image:
    out = im.copy()
    px = out.load()
    _, _, x1, _ = opaque_bbox(im)
    ax = min(CHAR_W - 6, x1 - 5)
    top = max(1, head_top - 8)
    shade = tuple(max(0, c - 36) for c in sleeve)
    for y in range(top + 5, shoulder + 5):
        for x in range(ax, ax + 4):
            px[x, y] = (*(shade if x == ax else sleeve), 255)
    for y in range(top, top + 5):
        for x in range(ax - 1, ax + 4):
            px[x, y] = (*skin, 255)
    px[ax - 1, top] = (0, 0, 0, 0)
    px[ax + 3, top] = (0, 0, 0, 0)
    return outline_sprite(out)


def seated_loop(base: Image.Image, standing_height: int, sleeve, skin, face: bool) -> list[Image.Image]:
    """Idle, breath, write x2, fidget, hand raise, doze, blink."""
    h0, h1 = head_rows(base, standing_height)
    hip = SEAT_ROW if not face else seat_hip(base)
    chest = min(hip, h1 + 6)
    breath = shift_rows(base, h0, chest, 0, -1)
    write1 = shift_rows(base, h0, h1, 0, 1)
    write2 = shift_rows(shift_rows(base, h0, chest, 0, 1), h0, h1, 0, 1)
    fidget = shift_rows(shift_rows(base, h0, chest, 1, 0), h0, h1, 1, 0)
    hand = raise_hand(base, sleeve, skin, h0, h1 + 2)
    doze_src = blink_frame(base) if face else base
    doze = shift_rows(shift_rows(doze_src, h0, chest, 0, 1), h0, h1, 0, 2)
    blink = blink_frame(base) if face else breath
    return [base, breath, write1, write2, fidget, hand, doze, blink]


def finish_characters(prepared, palette: Image.Image) -> Image.Image:
    sheet = Image.new("RGBA", (28 * CHAR_W, 42 * CHAR_H), (0, 0, 0, 0))

    def put(sprite: Image.Image, col: int, row: int) -> None:
        sheet.alpha_composite(sprite, (col * CHAR_W, row * CHAR_H))

    for row, frames in enumerate(prepared):
        q = {k: quantize_rgba(v, palette) for k, v in frames.items()}
        standing_height = opaque_bbox(q[(2, "idle")])[3] - opaque_bbox(q[(2, "idle")])[1]
        for direction in range(4):
            idle = q[(direction, "idle")]
            walks = [q[(direction, "walk", i)] for i in range(4)]
            sequence = [idle, breath_frame(idle), walks[0], walks[1], walks[2], walks[3], blink_frame(idle)]
            for frame, sprite in enumerate(sequence):
                put(sprite, direction * 7 + frame, row)
            for expr in range(4):
                put(expression_frame(idle, expr), direction * 4 + expr, 28 + row)

        front_idle = q[(2, "idle")]
        fx0, fy0, fx1, _ = opaque_bbox(front_idle)
        fh0, fh1 = head_rows(front_idle, standing_height)
        skin = dominant_color(front_idle, (fx0 + 8, fh0 + (fh1 - fh0) // 2, fx1 - 8, fh1), (241, 194, 155))

        back = back_seated(q[(0, "idle")])
        bx0, _, bx1, _ = opaque_bbox(back)
        bh0, bh1 = head_rows(back, standing_height)
        sleeve = dominant_color(back, (bx0, bh1 + 2, bx1, min(CHAR_H, bh1 + 10)), (120, 72, 36))
        for col, sprite in enumerate(seated_loop(back, standing_height, sleeve, skin, face=False)):
            put(sprite, SEAT_COLS[0] + col, 14 + row)
        for i, t in enumerate((0.34, 0.68)):
            put(crouch(q[(0, "idle")], SEAT_ROW, t), SEAT_COLS[0] + 8 + i, 14 + row)

        front = q[(2, "seat")]
        ffx0, _, ffx1, _ = opaque_bbox(front)
        fsh0, fsh1 = head_rows(front, standing_height)
        front_sleeve = dominant_color(front, (ffx0, fsh1 + 2, ffx1, min(CHAR_H, fsh1 + 10)), sleeve)
        for col, sprite in enumerate(seated_loop(front, standing_height, front_sleeve, skin, face=True)):
            put(sprite, SEAT_COLS[2] + col, 14 + row)
        front_hip = seat_hip(front)
        for i, t in enumerate((0.34, 0.68)):
            put(crouch(front_idle, front_hip, t), SEAT_COLS[2] + 8 + i, 14 + row)

        for direction in (1, 3):
            side = q[(direction, "seat")]
            put(side, SEAT_COLS[direction], 14 + row)
            put(breath_frame(side), SEAT_COLS[direction] + 1, 14 + row)
            side_hip = seat_hip(side)
            for i, t in enumerate((0.34, 0.68)):
                put(crouch(q[(direction, "idle")], side_hip, t), SEAT_COLS[direction] + 2 + i, 14 + row)
    return sheet


def find_blobs(im: Image.Image, min_area: int = 80) -> list[tuple[int, int, int, int, Image.Image]]:
    keyed = key_image(im) if im.mode != "RGBA" else im
    w, h = keyed.size
    px = keyed.load()
    seen = [[False] * w for _ in range(h)]
    blobs: list[tuple[int, int, int, int, Image.Image]] = []
    for y in range(h):
        for x in range(w):
            if seen[y][x] or px[x, y][3] < 16:
                continue
            stack = [(x, y)]
            seen[y][x] = True
            minx = maxx = x
            miny = maxy = y
            area = 0
            while stack:
                cx, cy = stack.pop()
                area += 1
                minx, maxx = min(minx, cx), max(maxx, cx)
                miny, maxy = min(miny, cy), max(maxy, cy)
                for nx, ny in ((cx - 1, cy), (cx + 1, cy), (cx, cy - 1), (cx, cy + 1)):
                    if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and px[nx, ny][3] >= 16:
                        seen[ny][nx] = True
                        stack.append((nx, ny))
            if area >= min_area:
                crop = keyed.crop((minx, miny, maxx + 1, maxy + 1))
                blobs.append((minx, miny, maxx - minx + 1, maxy - miny + 1, crop))
    return blobs


def nearest_blob(blobs, cx: float, cy: float, min_w: int = 20, min_h: int = 20) -> Image.Image:
    best = None
    best_d = 1e18
    for x, y, w, h, crop in blobs:
        if w < min_w or h < min_h:
            continue
        dx = (x + w / 2) - cx
        dy = (y + h / 2) - cy
        d = dx * dx + dy * dy
        if d < best_d:
            best_d = d
            best = crop
    if best is None:
        return Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    return best


def seamless_tile(tile: Image.Image) -> Image.Image:
    """Copy the inner ring onto the border so a repeating wall or hall tile has no frame."""
    out = tile.copy()
    px = out.load()
    w, h = out.size
    for x in range(w):
        px[x, 0] = px[x, 1]
        px[x, h - 1] = px[x, h - 2]
    for y in range(h):
        px[0, y] = px[1, y]
        px[w - 1, y] = px[w - 2, y]
    return out


def shade_tile(tile: Image.Image, delta: int) -> Image.Image:
    out = tile.copy()
    px = out.load()
    for y in range(out.size[1]):
        for x in range(out.size[0]):
            r, g, b, a = px[x, y]
            px[x, y] = (max(0, min(255, r + delta)), max(0, min(255, g + delta)), max(0, min(255, b + delta)), a)
    return out


def inner_crop(im: Image.Image, frac: float) -> Image.Image:
    cropped = crop_opaque(im.convert("RGBA")) or im
    w, h = cropped.size
    dx, dy = int(w * frac), int(h * frac)
    return cropped.crop((dx, dy, w - dx, h - dy))


def opaque_tile(sprite: Image.Image, fill: tuple[int, int, int, int], size: int = TILE, trim: float = 0.0) -> Image.Image:
    src = inner_crop(sprite, trim) if trim > 0 else (crop_opaque(sprite.convert("RGBA")) or sprite)
    fitted = resize_rgba(src, (size, size))
    bg = Image.new("RGBA", (size, size), fill)
    bg.paste(fitted, (0, 0), fitted)
    return bg


def stamp_on(sprite: Image.Image, fill: tuple[int, int, int, int], tw: int, th: int) -> Image.Image:
    canvas = Image.new("RGBA", (tw, th), fill)
    fitted = outline_sprite(fit_sprite(sprite, tw - 2, th - 2, bottom=False))
    canvas.paste(fitted, (1, 1), fitted)
    return canvas


def lift_floor(tile: Image.Image, target: tuple[int, int, int] = (182, 120, 64)) -> Image.Image:
    """Warm the plank tile so the classroom floor reads as daylight wood."""
    src = tile.convert("RGBA")
    data = [p for p in flatten(src) if p[3] >= 16]
    avg = tuple(sum(p[i] for p in data) // len(data) for i in range(3))
    out = src.copy()
    px = src.load()
    dst = out.load()
    for y in range(src.size[1]):
        for x in range(src.size[0]):
            r, g, b, a = px[x, y]
            dst[x, y] = (
                max(0, min(255, r + (target[0] - avg[0]))),
                max(0, min(255, g + (target[1] - avg[1]))),
                max(0, min(255, b + (target[2] - avg[2]))),
                a,
            )
    return out


def pack_tiles(src: str, extras: list[Image.Image]) -> Image.Image:
    grid = slice_grid(load_rgb(os.path.join(src, "hd-env-tileset-b.jpg")), 4, 4, inset=0.02)
    sheet = Image.new("RGBA", (16 * TILE, 4 * TILE), (0, 0, 0, 0))
    # One plank tile with a one-step value shift on the odd slots keeps the
    # floor varied without reading as a checkerboard.
    base_floor = lift_floor(opaque_tile(grid[0][0], WOOD_FILL, trim=0.03))
    floors = [base_floor, shade_tile(base_floor, 5), base_floor, shade_tile(base_floor, -4)]
    halls = [
        seamless_tile(opaque_tile(grid[1][0], (216, 188, 140, 255), trim=0.03)),
        seamless_tile(opaque_tile(grid[1][1], (216, 188, 140, 255), trim=0.03)),
    ]
    wall = seamless_tile(opaque_tile(grid[1][2], WALL_FILL, trim=0.05))
    wain = seamless_tile(opaque_tile(grid[1][3], (120, 72, 36, 255), trim=0.03))
    window = stamp_on(grid[2][0], WALL_FILL, TILE, TILE)
    board = stamp_on(grid[2][1], WALL_FILL, TILE, TILE)
    poster_a = stamp_on(grid[2][2], WALL_FILL, TILE, TILE)
    poster_b = stamp_on(grid[2][3], WALL_FILL, TILE, TILE)
    clock = stamp_on(grid[3][0].crop((int(grid[3][0].size[0] * 0.12), int(grid[3][0].size[1] * 0.06), int(grid[3][0].size[0] * 0.88), int(grid[3][0].size[1] * 0.86))), WALL_FILL, TILE, TILE)
    brick = opaque_tile(grid[3][3], (176, 78, 62, 255), trim=0.03)
    # Rug tiles 14 and 15 are drawn side by side, so cut both halves from one rug.
    rug = resize_rgba(inner_crop(grid[3][1], 0.02), (2 * TILE, TILE))
    rug_bg = Image.new("RGBA", rug.size, (120, 48, 40, 255))
    rug_bg.paste(rug, (0, 0), rug)
    rug_l = rug_bg.crop((0, 0, TILE, TILE))
    rug_r = rug_bg.crop((TILE, 0, 2 * TILE, TILE))
    # Engine indices: 0-3 floor, 4-5 hall, 6 wall, 7 wainscot, 8 window, 9 board,
    # 10-12 posters, 13 clock, 14-15 rug. Row 1 holds brick and the 64x64 classroom window.
    tiles = floors + halls + [wall, wain, window, board, poster_a, poster_b, poster_a, clock, rug_l, rug_r]
    for i, tile in enumerate(tiles[:16]):
        extras.append(tile)
        sheet.paste(tile, ((i % 16) * TILE, (i // 16) * TILE))
    extras.append(brick)
    sheet.paste(brick, (0, TILE))
    window_prop = outline_sprite(fit_sprite(grid[2][0], 2 * TILE, 2 * TILE, bottom=True))
    extras.append(window_prop)
    sheet.paste(window_prop, (TILE, TILE), window_prop)
    return sheet


def facing_variants(front: Image.Image, side: Image.Image | None = None) -> list[Image.Image]:
    front_fit = outline_sprite(fit_sprite(front, FURN_W, FURN_H, bottom=True))
    side_src = side if side is not None else front
    east = outline_sprite(fit_sprite(side_src, FURN_W, FURN_H, bottom=True))
    west = ImageOps.mirror(east)
    return [front_fit, east, front_fit, west]


def chair_views(src: str) -> list[Image.Image]:
    """Chair cells in engine facing order N, E, S, W.

    The facing is the seated student's: a student facing N shows the viewer
    the chair's back, one facing E sits with the backrest on the left.
    """
    blobs = find_blobs(load_rgb(os.path.join(src, "hd-chair-views.jpg")), min_area=400)
    views = sorted(sorted(blobs, key=lambda b: -b[2] * b[3])[:4], key=lambda b: b[0])
    rear, front, backrest_left, backrest_right = (b[4] for b in views)
    scale = CHAIR_HEIGHT / rear.size[1]
    cells = []
    for sprite in (rear, backrest_left, front, backrest_right):
        cells.append(outline_sprite(place_bottom(scale_sprite(sprite, scale), FURN_W, FURN_H, margin=1)))
    return cells


def write_art_bounds(path: str, furniture: Image.Image) -> None:
    """Opaque bounds of each furniture cell, relative to the cell, for collider tests."""
    names = ["Desk", "Whiteboard", "Bookshelf", "Plant", "Espresso", "Fan", "Divider", "Bench", "Chair"]
    facings = ["N", "E", "S", "W"]
    entries = []
    for r, name in enumerate(names):
        for c, facing in enumerate(facings):
            cell = furniture.crop((c * FURN_W, r * FURN_H, (c + 1) * FURN_W, (r + 1) * FURN_H))
            x0, y0, x1, y1 = cell.getchannel("A").getbbox() or (0, 0, 0, 0)
            entries.append(f'    {{ "type": "{name}", "facing": "{facing}", "x": {x0}, "y": {y0}, "w": {x1 - x0}, "h": {y1 - y0} }}')
    with open(path, "w", encoding="utf-8") as fh:
        fh.write('{\n  "cellWidth": %d,\n  "cellHeight": %d,\n  "furniture": [\n' % (FURN_W, FURN_H))
        fh.write(",\n".join(entries))
        fh.write("\n  ]\n}\n")


def pack_furniture(src: str, extras: list[Image.Image]) -> tuple[Image.Image, Image.Image]:
    blobs = find_blobs(load_rgb(os.path.join(src, "hd-env-furniture-b.jpg")), min_area=400)
    desk = nearest_blob(blobs, 151, 141)
    bookshelf = nearest_blob(blobs, 627, 130)
    plant = nearest_blob(blobs, 871, 138)
    espresso = nearest_blob(blobs, 1112, 144)
    fan = nearest_blob(blobs, 128, 353)
    divider = nearest_blob(blobs, 365, 355)
    bench = nearest_blob(blobs, 612, 384)
    teacher_desk = nearest_blob(blobs, 869, 374)
    board = nearest_blob(blobs, 1123, 370)
    desk_side = nearest_blob(blobs, 140, 577)
    fan_side = nearest_blob(blobs, 614, 573)
    divider_side = nearest_blob(blobs, 861, 577)
    bench_side = nearest_blob(blobs, 1111, 617)
    rows = [
        facing_variants(desk, desk_side),
        facing_variants(board, board),
        facing_variants(bookshelf, bookshelf),
        facing_variants(plant, plant),
        facing_variants(espresso, espresso),
        facing_variants(fan, fan_side),
        facing_variants(divider, divider_side),
        facing_variants(bench, bench_side),
    ]
    rows.append(chair_views(src))
    sheet = Image.new("RGBA", (4 * FURN_W, len(rows) * FURN_H), (0, 0, 0, 0))
    for r, variants in enumerate(rows):
        for c, sprite in enumerate(variants):
            extras.append(sprite)
            sheet.paste(sprite, (c * FURN_W, r * FURN_H), sprite)
    return sheet, teacher_desk


def pack_props(src: str, teacher_desk: Image.Image, extras: list[Image.Image]) -> Image.Image:
    blobs = find_blobs(load_rgb(os.path.join(src, "hd-env-props.jpg")), min_area=300)
    locker_bank = nearest_blob(blobs, 189, 141, min_w=80)
    lw, lh = locker_bank.size
    red = locker_bank.crop((0, 0, lw // 2, lh))
    blue = locker_bank.crop((lw // 2, 0, lw, lh))
    green = nearest_blob(blobs, 426, 141)
    gold = nearest_blob(blobs, 640, 141)
    door = nearest_blob(blobs, 866, 140)
    bell = nearest_blob(blobs, 1104, 143)
    notice = nearest_blob(blobs, 172, 360)
    trophy = nearest_blob(blobs, 419, 360)
    globe = nearest_blob(blobs, 652, 358)
    lamp = nearest_blob(blobs, 864, 357)
    hall_window = nearest_blob(blobs, 1104, 355)
    cubby = nearest_blob(blobs, 185, 570)
    easel = nearest_blob(blobs, 429, 568)
    wall_art = nearest_blob(blobs, 658, 568)
    fern = nearest_blob(blobs, 879, 574)

    # Cell rectangles match the Prop* constants in SchoolRushGame.cs.
    sheet = Image.new("RGBA", (256, 192), (0, 0, 0, 0))
    placements = [(locker, i * 32, 0, 32, 48, True) for i, locker in enumerate((red, blue, green, gold))]
    placements += [
        (door, 128, 0, 32, 64, True),
        (bell, 160, 0, 32, 32, False),
        (notice, 192, 0, 32, 48, True),
        (trophy, 0, 64, 48, 36, True),
        (globe, 48, 64, 24, 32, True),
        (lamp, 72, 64, 24, 36, True),
        (teacher_desk, 96, 64, 48, 36, True),
        (hall_window, 144, 64, 32, 64, True),
        (cubby, 176, 64, 48, 36, True),
        (wall_art, 224, 64, 24, 24, False),
        (easel, 0, 128, 64, 48, True),
        (fern, 64, 128, 32, 48, True),
    ]
    for sprite, x, y, w, h, bottom in placements:
        fitted = outline_sprite(fit_sprite(sprite, w, h, bottom=bottom))
        extras.append(fitted)
        sheet.paste(fitted, (x, y), fitted)
    return sheet


def pack_title(src: str) -> Image.Image:
    title = load_rgb(os.path.join(src, "hd-title-exterior.jpg"))
    return title.resize((800, 480), Image.Resampling.BOX).convert("RGBA")


def pack_ui_kit(src: str, extras: list[Image.Image]) -> tuple[Image.Image, list[tuple[str, tuple[int, int, int, int]]]]:
    blobs = find_blobs(load_rgb(os.path.join(src, "hd-ui-kit.jpg")), min_area=150)
    sheet = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    regions: list[tuple[str, tuple[int, int, int, int]]] = []

    def paste_fit(name: str, sprite: Image.Image, x: int, y: int, w: int, h: int, stretch: bool = False) -> None:
        if stretch:
            fitted = resize_rgba(crop_opaque(sprite) or sprite, (w, h))
        else:
            fitted = fit_sprite(sprite, w, h, bottom=False)
        extras.append(fitted)
        sheet.paste(fitted, (x, y), fitted)
        regions.append((name, (x, y, w, h)))

    paste_fit("window-frame", nearest_blob(blobs, 193, 169, 80, 80), 0, 0, 64, 64, stretch=True)
    paste_fit("tooltip-frame", nearest_blob(blobs, 501, 163, 60, 60), 64, 0, 48, 48, stretch=True)
    paste_fit("dialogue-box", nearest_blob(blobs, 794, 169, 80, 60), 112, 0, 80, 48, stretch=True)
    paste_fit("bar-energy", nearest_blob(blobs, 1108, 75, 80, 20), 192, 0, 64, 12, stretch=True)
    paste_fit("bar-stress", nearest_blob(blobs, 1108, 131, 80, 20), 192, 12, 64, 12, stretch=True)
    paste_fit("bar-gold", nearest_blob(blobs, 1108, 188, 80, 20), 192, 24, 64, 12, stretch=True)
    paste_fit("bar-prestige", nearest_blob(blobs, 1108, 244, 80, 20), 192, 36, 64, 12, stretch=True)
    paste_fit("icon-energy", nearest_blob(blobs, 80, 390), 0, 64, 16, 16)
    paste_fit("icon-stress", nearest_blob(blobs, 168, 390), 16, 64, 16, 16)
    paste_fit("icon-gold", nearest_blob(blobs, 257, 391), 32, 64, 16, 16)
    paste_fit("icon-prestige", nearest_blob(blobs, 343, 388), 48, 64, 16, 16)
    paste_fit("tab-map", nearest_blob(blobs, 753, 588), 64, 64, 16, 16)
    paste_fit("tab-bag", nearest_blob(blobs, 896, 591), 80, 64, 16, 16)
    paste_fit("tab-people", nearest_blob(blobs, 1038, 589), 96, 64, 16, 16)
    paste_fit("tab-gear", nearest_blob(blobs, 1173, 590), 112, 64, 16, 16)
    paste_fit("tab-idle", nearest_blob(blobs, 78, 517, 40, 40), 0, 80, 32, 16, stretch=True)
    paste_fit("tab-selected", nearest_blob(blobs, 175, 518, 40, 40), 32, 80, 32, 16, stretch=True)
    paste_fit("slot-idle", nearest_blob(blobs, 751, 389, 40, 40), 64, 80, 24, 24, stretch=True)
    paste_fit("slot-hot", nearest_blob(blobs, 890, 389, 40, 40), 88, 80, 24, 24, stretch=True)
    paste_fit("button-green", nearest_blob(blobs, 200, 626, 80, 40), 112, 80, 48, 16, stretch=True)
    paste_fit("button-red", nearest_blob(blobs, 443, 625, 80, 40), 160, 80, 48, 16, stretch=True)
    paste_fit("button-gold", nearest_blob(blobs, 329, 518, 80, 40), 208, 80, 48, 16, stretch=True)

    frame = sheet.crop((0, 0, 64, 64))
    corners = [
        ("corner-tl", frame.crop((0, 0, 16, 16)), 0, 112),
        ("corner-tr", frame.crop((48, 0, 64, 16)), 16, 112),
        ("corner-bl", frame.crop((0, 48, 16, 64)), 32, 112),
        ("corner-br", frame.crop((48, 48, 64, 64)), 48, 112),
    ]
    for name, sprite, x, y in corners:
        sheet.paste(sprite, (x, y), sprite)
        regions.append((name, (x, y, 16, 16)))
    return sheet, regions


def write_ui_readme(path: str, regions: list[tuple[str, tuple[int, int, int, int]]]) -> None:
    lines = [
        "# UI kit atlas",
        "",
        "`ui-kit.png` is 256x256. `UiSkin` slices these regions. Coordinates are x, y, w, h.",
        "The HUD draws frames 1:1 in screen pixels and snaps icons to whole multiples of 16 px.",
        "",
        "9-slice the window and tooltip with a 12 px corner. Draw labels in code.",
        "",
        "| Region | x | y | w | h |",
        "| --- | ---: | ---: | ---: | ---: |",
    ]
    for name, (x, y, w, h) in regions:
        lines.append(f"| `{name}` | {x} | {y} | {w} | {h} |")
    lines.extend(
        [
            "",
            "Suggested 9-slice insets: window-frame 12, tooltip-frame 10, dialogue-box 10.",
            "Menu-tab icons: tab-map, tab-bag, tab-people, tab-gear.",
            "Stat icons: icon-energy, icon-stress, icon-gold, icon-prestige.",
            "",
        ]
    )
    with open(path, "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines))


def save_preview(sheet: Image.Image, path: str, scale: int = 4) -> None:
    sheet.resize((sheet.width * scale, sheet.height * scale), Image.Resampling.NEAREST).save(path)


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--src", default=DEFAULT_SRC)
    parser.add_argument("--preview", default="/tmp/sr-ai-preview")
    args = parser.parse_args()
    os.makedirs(OUT, exist_ok=True)
    os.makedirs(args.preview, exist_ok=True)

    prepared, extras = prepare_characters(args.src)
    tiles = pack_tiles(args.src, extras)
    furniture, teacher_desk = pack_furniture(args.src, extras)
    props = pack_props(args.src, teacher_desk, extras)
    title = pack_title(args.src)
    ui_kit, regions = pack_ui_kit(args.src, extras)
    extras.append(title)

    palette = collect_palette(extras, colors=128)
    characters = finish_characters(prepared, palette)
    tiles = quantize_rgba(tiles, palette)
    furniture = quantize_rgba(furniture, palette)
    props = quantize_rgba(props, palette)
    title_q = quantize_rgba(title, palette)
    ui_kit = quantize_rgba(ui_kit, palette)

    characters.save(os.path.join(OUT, "characters.png"))
    tiles.save(os.path.join(OUT, "tiles.png"))
    furniture.save(os.path.join(OUT, "furniture.png"))
    props.save(os.path.join(OUT, "props.png"))
    title_q.save(os.path.join(OUT, "title.png"))
    ui_kit.save(os.path.join(OUT, "ui-kit.png"))
    write_ui_readme(os.path.join(OUT, "ui-kit.README.md"), regions)
    write_art_bounds(os.path.join(OUT, "art-bounds.json"), furniture)

    lineup = Image.new("RGBA", (14 * 36, 72), (255, 0, 255, 255))
    for i in range(14):
        cell = characters.crop(((2 * 7) * CHAR_W, i * CHAR_H, (2 * 7 + 1) * CHAR_W, (i + 1) * CHAR_H))
        lineup.paste(cell, (i * 36 + 2, 4), cell)
    save_preview(lineup, os.path.join(args.preview, "lineup.png"), 3)
    save_preview(characters.crop((0, 0, 28 * CHAR_W, CHAR_H)), os.path.join(args.preview, "chars-top.png"), 2)
    save_preview(characters.crop((0, 14 * CHAR_H, 28 * CHAR_W, 17 * CHAR_H)), os.path.join(args.preview, "seated.png"), 2)
    save_preview(characters.crop((0, 0, 28 * CHAR_W, 4 * CHAR_H)), os.path.join(args.preview, "walks.png"), 2)
    save_preview(tiles, os.path.join(args.preview, "tiles.png"), 3)
    save_preview(furniture, os.path.join(args.preview, "furniture.png"), 3)
    save_preview(props, os.path.join(args.preview, "props.png"), 3)
    save_preview(ui_kit, os.path.join(args.preview, "ui-kit.png"), 2)
    title_q.save(os.path.join(args.preview, "title.png"))
    print("packed atlases into", OUT)


if __name__ == "__main__":
    main()
