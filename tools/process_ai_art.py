#!/usr/bin/env python3
"""Turn AI source sheets into School Rush runtime atlases.

Source generations stay outside the repo. This script keys the chroma
background, slices grids, downscales to the engine cells, quantizes to a
shared palette, adds a 1px outline, aligns pivots, and packs the atlases
the game already loads.

Character cells stay 16x32 so a student is about one tile wide at the
existing 4x camera. Main still slices that layout.
"""
from __future__ import annotations

import argparse
import os

from PIL import Image, ImageOps

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "src", "SchoolRush", "Content")
DEFAULT_SRC = "/cursor/stores/bc-d882fc27-7600-5e79-a731-5aae020c10cb/internal/ai-art/generations"

CHAR_SHEETS = [
    "char-maya-v2.jpg",
    "char-leo-v2.jpg",
    "char-pip.jpg",
    "char-toby-v2.jpg",
    "char-milo.jpg",
    "char-zoe.jpg",
    "char-hana.jpg",
    "char-sam.jpg",
    "char-cleo.jpg",
    "char-ben.jpg",
    "char-nora.jpg",
    "char-jax.jpg",
    "char-harper-v2.jpg",
    "char-barnaby-v2.jpg",
]

# Generated sheets: row 0 front/S, row 1 back/N, row 2 left/W, row 3 often also left.
# Engine dirs: N=0, E=1, S=2, W=3. East is a mirror of the left-facing row.
ROW_FOR_DIR = {0: 1, 1: 2, 2: 0, 3: 2}
FLIP_DIR = {1}
OUTLINE = (42, 24, 16, 255)
WALL_FILL = (236, 214, 172, 255)
WOOD_FILL = (138, 78, 40, 255)

# Hand-picked ramps so a shared palette keeps skin, hair, cloth, wood, and UI gold.
SEED_COLORS = [
    (42, 24, 16), (72, 40, 24), (112, 52, 32), (138, 78, 40), (181, 106, 52),
    (212, 146, 74), (240, 200, 120), (246, 230, 196), (255, 246, 228),
    (255, 220, 180), (241, 194, 155), (232, 179, 138), (198, 136, 91),
    (166, 107, 70), (145, 88, 56), (90, 52, 36), (59, 36, 28), (35, 32, 46),
    (201, 83, 67), (184, 90, 43), (58, 139, 104), (47, 138, 82), (72, 148, 82),
    (40, 96, 50), (76, 127, 176), (61, 110, 154), (129, 116, 176), (194, 87, 122),
    (217, 155, 56), (217, 122, 65), (58, 155, 150), (103, 153, 156),
    (176, 78, 62), (120, 48, 40), (126, 196, 232), (255, 255, 255),
    (240, 200, 90), (28, 84, 48), (20, 16, 14),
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
    return dist <= 70 or chroma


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
    return out


def crop_opaque(im: Image.Image) -> Image.Image | None:
    box = im.getbbox()
    if box is None:
        return None
    return im.crop(box)


def slice_grid(im: Image.Image, cols: int, rows: int, inset: float = 0.04) -> list[list[Image.Image]]:
    keyed = key_image(im)
    box = keyed.getbbox()
    if box is None:
        raise RuntimeError("sheet has no keyed content")
    x0, y0, x1, y1 = box
    pad_x = max(4, int((x1 - x0) * 0.01))
    pad_y = max(4, int((y1 - y0) * 0.01))
    x0 = max(0, x0 - pad_x)
    y0 = max(0, y0 - pad_y)
    x1 = min(keyed.width, x1 + pad_x)
    y1 = min(keyed.height, y1 + pad_y)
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


def resize_rgba(im: Image.Image, size: tuple[int, int]) -> Image.Image:
    """BOX-resize without bleeding keyed black into the sprite.

    Transparent pixels are stored as (0, 0, 0, 0). A plain RGBA BOX resize
    averages that black into neighboring wood and cloth, which is why the
    first furniture pack went muddy.
    """
    rgba = im.convert("RGBA")
    px = rgba.load()
    w, h = rgba.size
    opaque = [px[x, y][:3] for y in range(h) for x in range(w) if px[x, y][3] >= 16]
    if not opaque:
        return Image.new("RGBA", size, (0, 0, 0, 0))
    fill = tuple(sum(c[i] for c in opaque) // len(opaque) for i in range(3))
    flooded = Image.new("RGB", (w, h), fill)
    flooded.paste(rgba.convert("RGB"), mask=rgba.getchannel("A").point(lambda a: 255 if a >= 16 else 0))
    rgb = flooded.resize(size, Image.Resampling.BOX)
    alpha = rgba.getchannel("A").resize(size, Image.Resampling.BOX)
    out = rgb.convert("RGBA")
    out.putalpha(alpha.point(lambda a: 255 if a >= 96 else 0))
    return out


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


def collect_palette(images: list[Image.Image], colors: int = 96) -> Image.Image:
    pixels: list[tuple[int, int, int]] = list(SEED_COLORS) * 40
    for im in images:
        data = flatten(im)
        step = max(1, len(data) // 2500)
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


def breath_frame(im: Image.Image) -> Image.Image:
    """Idle breath: drop the upper body one pixel and keep the feet planted."""
    src = im.convert("RGBA")
    out = Image.new("RGBA", src.size, (0, 0, 0, 0))
    w, h = src.size
    feet = max(1, h // 8)
    out.paste(src.crop((0, 0, w, h - feet)), (0, 1))
    out.paste(src.crop((0, h - feet, w, h)), (0, h - feet))
    return out


def blink_frame(im: Image.Image) -> Image.Image:
    out = im.copy()
    px = out.load()
    w, h = out.size
    y0, y1 = int(h * 0.28), int(h * 0.48)
    x0, x1 = int(w * 0.28), int(w * 0.72)
    for y in range(y0, y1):
        for x in range(x0, x1):
            r, g, b, a = px[x, y]
            if a < 16:
                continue
            if r > 180 and g > 180 and b > 180:
                px[x, y] = (42, 28, 22, 255)
    return out


def expression_frame(im: Image.Image, kind: int) -> Image.Image:
    out = im.copy()
    px = out.load()
    w, h = out.size
    if kind == 1:
        for y in range(int(h * 0.30), int(h * 0.46)):
            for x in range(int(w * 0.3), int(w * 0.7)):
                r, g, b, a = px[x, y]
                if a >= 16 and r > 160 and g > 160:
                    px[x, y] = (60, 40, 32, 255)
    elif kind == 0:
        for x, y in ((int(w * 0.28), int(h * 0.46)), (int(w * 0.70), int(h * 0.46))):
            if 0 <= x < w and 0 <= y < h and px[x, y][3] >= 16:
                r, g, b, a = px[x, y]
                px[x, y] = (min(255, r + 30), max(0, g - 10), max(0, b - 8), 255)
    elif kind == 2:
        x, y = int(w * 0.62), int(h * 0.50)
        if 0 <= x < w and 0 <= y < h and px[x, y][3] >= 16:
            px[x, y] = (90, 40, 40, 255)
    elif kind == 3:
        x, y = int(w * 0.72), int(h * 0.22)
        if 0 <= x < w and 0 <= y < h:
            px[x, y] = (255, 236, 180, 255)
    return out


def extract_character(path: str) -> dict[tuple[int, str, int], Image.Image]:
    grid = slice_grid(load_rgb(path), 6, 4, inset=0.03)
    frames: dict[tuple[int, str, int], Image.Image] = {}
    for direction in range(4):
        src_row = grid[ROW_FOR_DIR[direction]]
        flip = direction in FLIP_DIR
        idle = src_row[0]
        walks = src_row[1:5]
        seated = src_row[5]
        if flip:
            idle = ImageOps.mirror(idle)
            walks = [ImageOps.mirror(w) for w in walks]
            seated = ImageOps.mirror(seated)
        frames[(direction, "idle", 0)] = idle
        for i, walk in enumerate(walks):
            frames[(direction, "walk", i)] = walk
        frames[(direction, "sit", 0)] = seated
    return frames


def prepare_characters(src: str) -> tuple[list[dict[tuple[int, str, int], Image.Image]], list[Image.Image]]:
    extras: list[Image.Image] = []
    prepared: list[dict[tuple[int, str, int], Image.Image]] = []
    for name in CHAR_SHEETS:
        frames = extract_character(os.path.join(src, name))
        row_frames: dict[tuple[int, str, int], Image.Image] = {}
        for key, sprite in frames.items():
            fitted = outline_sprite(fit_sprite(sprite, 16, 32, bottom=True))
            row_frames[key] = fitted
            extras.append(fitted)
        prepared.append(row_frames)
    return prepared, extras


def finish_characters(prepared, palette: Image.Image) -> Image.Image:
    sheet = Image.new("RGBA", (448, 1792), (0, 0, 0, 0))
    for row, frames in enumerate(prepared):
        q = {k: quantize_rgba(v, palette) for k, v in frames.items()}
        for direction in range(4):
            idle = q[(direction, "idle", 0)]
            walks = [q[(direction, "walk", i)] for i in range(4)]
            sit = q[(direction, "sit", 0)]
            sequence = [idle, breath_frame(idle), walks[0], walks[1], walks[2], walks[3], blink_frame(idle)]
            for frame, sprite in enumerate(sequence):
                sheet.paste(sprite, ((direction * 7 + frame) * 16, row * 32), sprite)
            sheet.paste(sit, (direction * 16, (14 + row) * 32), sit)
            blinked = blink_frame(sit)
            sheet.paste(blinked, ((4 + direction) * 16, (14 + row) * 32), blinked)
            for expr in range(4):
                stand = expression_frame(idle, expr)
                seated = expression_frame(sit, expr)
                sheet.paste(stand, ((direction * 4 + expr) * 16, (28 + row) * 32), stand)
                sheet.paste(seated, ((direction * 4 + expr) * 16, (42 + row) * 32), seated)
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
            px[x, y] = (
                max(0, min(255, r + delta)),
                max(0, min(255, g + delta)),
                max(0, min(255, b + delta)),
                a,
            )
    return out


def opaque_tile(sprite: Image.Image, fill: tuple[int, int, int, int], size: int = 16) -> Image.Image:
    rgba = sprite.convert("RGBA")
    cropped = crop_opaque(rgba) or rgba
    fitted = resize_rgba(cropped, (size, size))
    bg = Image.new("RGBA", (size, size), fill)
    bg.paste(fitted, (0, 0), fitted)
    return bg


def stamp_on(sprite: Image.Image, fill: tuple[int, int, int, int], tw: int, th: int) -> Image.Image:
    canvas = Image.new("RGBA", (tw, th), fill)
    fitted = fit_sprite(sprite, tw, th, bottom=False)
    canvas.paste(fitted, (0, 0), fitted)
    return canvas


def classroom_window() -> Image.Image:
    """One 32x32 classroom window with curtains, panes, and a sill."""
    im = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    px = im.load()
    wood = (112, 52, 32, 255)
    wood_d = (72, 40, 24, 255)
    wood_l = (181, 106, 52, 255)
    glass = (156, 198, 210, 255)
    glass_l = (214, 232, 236, 255)
    curtain = (232, 196, 120, 255)
    curtain_d = (184, 124, 52, 255)
    sill = (138, 78, 40, 255)
    for y in range(2, 26):
        for x in range(0, 6):
            px[x, y] = curtain_d if x in (0, 5) or y % 5 == 0 else curtain
        for x in range(26, 32):
            px[x, y] = curtain_d if x in (26, 31) or y % 5 == 0 else curtain
    for x in range(32):
        px[x, 1] = wood_d
        px[x, 2] = wood_l
    for y in range(3, 25):
        for x in range(5, 27):
            frame = x in (5, 26) or y in (3, 24) or x == 15 or y == 13
            if frame:
                px[x, y] = wood
            else:
                px[x, y] = glass_l if x in (8, 9, 19, 20) and y in (6, 7, 16, 17) else glass
    for y in range(25, 29):
        for x in range(3, 29):
            px[x, y] = wood_l if y == 25 else sill
    return outline_sprite(im)


def lift_floor(tile: Image.Image, target: tuple[int, int, int] = (176, 112, 58)) -> Image.Image:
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
    grid = slice_grid(load_rgb(os.path.join(src, "env-tileset.jpg")), 4, 4, inset=0.05)
    sheet = Image.new("RGBA", (256, 128), (0, 0, 0, 0))
    # One plank tile, with a one-step value shift on the odd slots.
    # Mixing the smoother generated variants made the room checkerboard.
    base_floor = opaque_tile(grid[0][0], WOOD_FILL)
    floors = [base_floor, shade_tile(base_floor, 6), base_floor, shade_tile(base_floor, -4)]
    # Keep the four floor variants close in value so the room does not read as a checkerboard.
    floor_avg = []
    for tile in floors:
        data = [p for p in flatten(tile) if p[3] >= 16]
        floor_avg.append(tuple(sum(p[i] for p in data) // len(data) for i in range(3)))
    target = tuple(sum(avg[i] for avg in floor_avg) // len(floor_avg) for i in range(3))
    lifted = []
    for tile, avg in zip(floors, floor_avg):
        px = tile.load()
        out = tile.copy()
        dst = out.load()
        for y in range(16):
            for x in range(16):
                r, g, b, a = px[x, y]
                dst[x, y] = (
                    max(0, min(255, r + (target[0] - avg[0]))),
                    max(0, min(255, g + (target[1] - avg[1]))),
                    max(0, min(255, b + (target[2] - avg[2]))),
                    a,
                )
        lifted.append(out)
    # The lift equalizes the four slots; reapply a small shade so the floor
    # still has a quiet plank variation without a checkerboard.
    floors = [lifted[0], shade_tile(lifted[0], 5), lifted[0], shade_tile(lifted[0], -4)]
    halls = [
        seamless_tile(opaque_tile(grid[1][0], (216, 188, 140, 255))),
        seamless_tile(opaque_tile(grid[1][1], (216, 188, 140, 255))),
    ]
    # The generated wall cell includes a wainscot band. The engine draws tile 6
    # on both back-wall rows and tile 7 as the separate wainscot, so keep only
    # the cream plaster for tile 6.
    wall_cell = grid[1][2]
    wall = seamless_tile(opaque_tile(wall_cell.crop((0, 0, wall_cell.size[0], max(1, int(wall_cell.size[1] * 0.40)))), WALL_FILL))
    wain = seamless_tile(opaque_tile(grid[1][3], WOOD_FILL))
    window = stamp_on(grid[2][0], WALL_FILL, 16, 16)
    board = stamp_on(grid[2][1], WALL_FILL, 16, 16)
    poster_a = stamp_on(grid[2][2], WALL_FILL, 16, 16)
    poster_b = stamp_on(grid[2][3], WALL_FILL, 16, 16)
    clock = stamp_on(grid[3][0], WALL_FILL, 16, 16)
    brick = opaque_tile(grid[3][3], (176, 78, 62, 255))
    rug_l = opaque_tile(grid[3][1], (120, 48, 40, 255))
    rug_r = opaque_tile(grid[3][2], (120, 48, 40, 255))
    # Engine indices: 0-3 floor, 4-5 hall, 6 wall, 7 wainscot, 8 window, 9 board,
    # 10-12 posters, 13 clock, 14-15 rug. Brick is packed into row 1 for later use.
    tiles = floors + halls + [wall, wain, window, board, poster_a, poster_b, poster_a, clock, rug_l, rug_r]
    for i, tile in enumerate(tiles[:16]):
        extras.append(tile)
        sheet.paste(tile, ((i % 16) * 16, (i // 16) * 16))
    extras.append(brick)
    sheet.paste(brick, (0, 16))
    window_prop = classroom_window()
    extras.append(window_prop)
    sheet.paste(window_prop, (16, 16), window_prop)
    return sheet


def facing_variants(front: Image.Image, side: Image.Image | None = None) -> list[Image.Image]:
    front_fit = outline_sprite(fit_sprite(front, 16, 24, bottom=True))
    side_src = side if side is not None else front
    east = outline_sprite(fit_sprite(side_src, 16, 24, bottom=True))
    west = ImageOps.mirror(east)
    north = front_fit
    return [north, east, front_fit, west]


def pack_furniture(src: str, extras: list[Image.Image]) -> Image.Image:
    blobs = find_blobs(load_rgb(os.path.join(src, "env-furniture.jpg")), min_area=400)
    desk = nearest_blob(blobs, 157, 162)
    bookshelf = nearest_blob(blobs, 626, 141)
    plant = nearest_blob(blobs, 858, 143)
    espresso = nearest_blob(blobs, 1108, 152)
    fan = nearest_blob(blobs, 146, 357)
    divider = nearest_blob(blobs, 378, 364)
    bench = nearest_blob(blobs, 625, 386)
    board = nearest_blob(blobs, 1114, 365)
    desk_side = nearest_blob(blobs, 382, 564)
    # The generated side views drifted; keep the readable front fan and divider
    # for every facing rather than packing a mismatched side sprite.
    fan_side = fan
    divider_side = divider
    bench_side = nearest_blob(blobs, 1111, 592)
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
    sheet = Image.new("RGBA", (64, 192), (0, 0, 0, 0))
    for r, variants in enumerate(rows):
        for c, sprite in enumerate(variants):
            extras.append(sprite)
            sheet.paste(sprite, (c * 16, r * 24), sprite)
    return sheet


def pack_props(src: str, extras: list[Image.Image]) -> Image.Image:
    blobs = find_blobs(load_rgb(os.path.join(src, "env-props.jpg")), min_area=300)
    furn_blobs = find_blobs(load_rgb(os.path.join(src, "env-furniture.jpg")), min_area=400)
    locker_bank = nearest_blob(blobs, 178, 141, min_w=80)
    green = nearest_blob(blobs, 354, 141)
    gold = nearest_blob(blobs, 446, 141)
    # Split the red/blue bank in half.
    lw, lh = locker_bank.size
    red = locker_bank.crop((0, 0, lw // 2, lh))
    blue = locker_bank.crop((lw // 2, 0, lw, lh))
    door = nearest_blob(blobs, 641, 140)
    bell = nearest_blob(blobs, 869, 144)
    notice = nearest_blob(blobs, 1115, 137)
    trophy = nearest_blob(blobs, 401, 355)
    globe = nearest_blob(blobs, 646, 353)
    lamp = nearest_blob(blobs, 869, 363)
    hall_window = nearest_blob(blobs, 1115, 357)
    cubby = nearest_blob(blobs, 404, 577)
    art = nearest_blob(blobs, 646, 575)
    wall_art = nearest_blob(blobs, 884, 573)
    plant = nearest_blob(blobs, 1110, 572)
    teacher = nearest_blob(furn_blobs, 870, 373)

    sheet = Image.new("RGBA", (128, 160), (0, 0, 0, 0))
    for i, locker in enumerate((red, blue, green, gold)):
        sprite = outline_sprite(fit_sprite(locker, 16, 24, bottom=True))
        extras.append(sprite)
        sheet.paste(sprite, (i * 16, 0), sprite)
    placements = [
        (outline_sprite(fit_sprite(door, 16, 32, bottom=True)), 64, 0),
        (outline_sprite(fit_sprite(bell, 16, 16, bottom=False)), 80, 0),
        (outline_sprite(fit_sprite(notice, 16, 24, bottom=True)), 96, 0),
        (outline_sprite(fit_sprite(trophy, 32, 24, bottom=True)), 0, 32),
        (outline_sprite(fit_sprite(globe, 16, 24, bottom=True)), 32, 32),
        (outline_sprite(fit_sprite(lamp, 16, 24, bottom=True)), 48, 32),
        (outline_sprite(fit_sprite(teacher, 32, 24, bottom=True)), 64, 32),
        (outline_sprite(fit_sprite(hall_window, 16, 32, bottom=True)), 96, 32),
        (outline_sprite(fit_sprite(cubby, 32, 24, bottom=True)), 0, 64),
        (outline_sprite(fit_sprite(art, 32, 24, bottom=True)), 32, 64),
        (outline_sprite(fit_sprite(wall_art, 16, 16, bottom=False)), 64, 64),
        (outline_sprite(fit_sprite(plant, 16, 24, bottom=True)), 80, 64),
    ]
    for sprite, x, y in placements:
        extras.append(sprite)
        sheet.paste(sprite, (x, y), sprite)
    return sheet


def pack_title(src: str) -> Image.Image:
    title = load_rgb(os.path.join(src, "title-exterior.jpg"))
    return title.resize((400, 240), Image.Resampling.BOX).convert("RGBA")


def pack_ui_kit(src: str, extras: list[Image.Image]) -> tuple[Image.Image, list[tuple[str, tuple[int, int, int, int]]]]:
    blobs = find_blobs(load_rgb(os.path.join(src, "ui-kit.jpg")), min_area=180)
    sheet = Image.new("RGBA", (256, 256), (0, 0, 0, 0))
    regions: list[tuple[str, tuple[int, int, int, int]]] = []

    def paste_fit(name: str, sprite: Image.Image, x: int, y: int, w: int, h: int) -> None:
        fitted = fit_sprite(sprite, w, h, bottom=False)
        extras.append(fitted)
        sheet.paste(fitted, (x, y), fitted)
        regions.append((name, (x, y, w, h)))

    paste_fit("window-frame", nearest_blob(blobs, 213, 202, 80, 80), 0, 0, 64, 64)
    paste_fit("tooltip-frame", nearest_blob(blobs, 517, 149, 60, 60), 64, 0, 48, 48)
    paste_fit("dialogue-box", nearest_blob(blobs, 807, 162, 80, 60), 112, 0, 80, 48)
    paste_fit("bar-energy", nearest_blob(blobs, 1105, 91, 80, 20), 192, 0, 64, 12)
    paste_fit("bar-stress", nearest_blob(blobs, 1105, 159, 80, 20), 192, 12, 64, 12)
    paste_fit("bar-gold", nearest_blob(blobs, 1105, 232, 80, 20), 192, 24, 64, 12)
    paste_fit("bar-prestige", nearest_blob(blobs, 1105, 304, 80, 20), 192, 36, 64, 12)
    paste_fit("icon-energy", nearest_blob(blobs, 461, 303, 20, 20), 0, 64, 16, 16)
    paste_fit("icon-stress", nearest_blob(blobs, 554, 304, 20, 20), 16, 64, 16, 16)
    paste_fit("icon-gold", nearest_blob(blobs, 649, 306, 20, 20), 32, 64, 16, 16)
    paste_fit("icon-prestige", nearest_blob(blobs, 765, 309, 20, 20), 48, 64, 16, 16)
    paste_fit("tab-map", nearest_blob(blobs, 738, 597, 20, 20), 64, 64, 16, 16)
    paste_fit("tab-bag", nearest_blob(blobs, 889, 583, 20, 20), 80, 64, 16, 16)
    paste_fit("tab-people", nearest_blob(blobs, 1024, 598, 20, 20), 96, 64, 16, 16)
    paste_fit("tab-gear", nearest_blob(blobs, 1163, 597, 20, 20), 112, 64, 16, 16)
    paste_fit("tab-idle", nearest_blob(blobs, 110, 619, 40, 20), 0, 80, 32, 16)
    paste_fit("tab-selected", nearest_blob(blobs, 247, 619, 40, 20), 32, 80, 32, 16)
    paste_fit("slot-idle", nearest_blob(blobs, 110, 502, 40, 40), 64, 80, 24, 24)
    paste_fit("slot-hot", nearest_blob(blobs, 782, 441, 40, 40), 88, 80, 24, 24)
    paste_fit("button-green", nearest_blob(blobs, 1105, 91, 80, 20), 112, 80, 48, 16)
    paste_fit("button-red", nearest_blob(blobs, 1105, 159, 80, 20), 160, 80, 48, 16)
    paste_fit("button-gold", nearest_blob(blobs, 1105, 232, 80, 20), 208, 80, 48, 16)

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
        "`ui-kit.png` is 256x256. It is not loaded by the current HUD.",
        "A later full-screen HUD can slice these regions. Coordinates are x, y, w, h.",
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
    furniture = pack_furniture(args.src, extras)
    props = pack_props(args.src, extras)
    title = pack_title(args.src)
    ui_kit, regions = pack_ui_kit(args.src, extras)

    palette = collect_palette(extras, colors=96)
    characters = finish_characters(prepared, palette)
    tiles = quantize_rgba(tiles, palette)
    # Palette snapping can turn a one-step floor shade into a checkerboard.
    # Keep the classroom floor on one quantized plank tile.
    floor = lift_floor(tiles.crop((0, 0, 16, 16)))
    for i in range(4):
        tiles.paste(floor, (i * 16, 0))
    # Keep the composed classroom window crisp after the shared palette pass.
    window_prop = classroom_window()
    tiles.paste(window_prop, (16, 16), window_prop)
    furniture = quantize_rgba(furniture, palette)
    props = quantize_rgba(props, palette)
    # Leave the UI kit unquantized so the prestige purple and gold frames
    # keep their source hues for the later HUD swap-in.
    title_q = title.convert("RGB").quantize(colors=96, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGBA")

    characters.save(os.path.join(OUT, "characters.png"))
    tiles.save(os.path.join(OUT, "tiles.png"))
    furniture.save(os.path.join(OUT, "furniture.png"))
    props.save(os.path.join(OUT, "props.png"))
    title_q.save(os.path.join(OUT, "title.png"))
    ui_kit.save(os.path.join(OUT, "ui-kit.png"))
    write_ui_readme(os.path.join(OUT, "ui-kit.README.md"), regions)

    lineup = Image.new("RGBA", (14 * 20, 40), (255, 0, 255, 255))
    for i in range(14):
        cell = characters.crop(((2 * 7) * 16, i * 32, (2 * 7 + 1) * 16, i * 32 + 32))
        lineup.paste(cell, (i * 20 + 2, 4), cell)
    save_preview(lineup, os.path.join(args.preview, "lineup.png"), 4)
    save_preview(characters.crop((0, 0, 448, 128)), os.path.join(args.preview, "chars-top.png"), 3)
    save_preview(tiles, os.path.join(args.preview, "tiles.png"), 6)
    save_preview(furniture, os.path.join(args.preview, "furniture.png"), 6)
    save_preview(props, os.path.join(args.preview, "props.png"), 4)
    save_preview(ui_kit, os.path.join(args.preview, "ui-kit.png"), 2)
    title_q.save(os.path.join(args.preview, "title.png"))
    print("packed atlases into", OUT)


if __name__ == "__main__":
    main()
