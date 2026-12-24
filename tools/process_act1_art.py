#!/usr/bin/env python3
"""Turn Act 1 AI source sheets into School Rush runtime atlases.

Implements Section 4.3 of the Act 1 Story Bible & Asset Manifest:
  - src/SchoolRush/Content/act1-tiles.png       (512x256, 16x8 grid of 32x32)
  - src/SchoolRush/Content/act1-props.png       (512x384, 19 props on 16px grid)
  - src/SchoolRush/Content/act1-prop-facings.png (512x384, straight front, back and side views of props)
  - src/SchoolRush/Content/act1-characters.png  (896x1920, 28x30 grid of 32x64)
  - src/SchoolRush/Content/act1-vfx.png         (256x128, 8x4 grid of 32x32)
  - src/SchoolRush/Content/act1-ui.png          (256x128, 16px grid Case Board & HUD)
  - src/SchoolRush/Content/title-act1.png       (800x480, golden-hour exterior)
  - src/SchoolRush/Content/act1-art-bounds.json (exact rect & opaque bounds metadata)
  - src/SchoolRush/Content/act1-art-manifest.md (human-readable index for slices 1-3)
"""
from __future__ import annotations

import argparse
import json
import os
import statistics
from typing import Any

from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT = os.path.join(ROOT, "src", "SchoolRush", "Content")
DEFAULT_SRC = "/cursor/stores/bc-d882fc27-7600-5e79-a731-5aae020c10cb/internal/ai-art/act1-generations"
DEFAULT_MEDIA = "/cursor/stores/bc-d882fc27-7600-5e79-a731-5aae020c10cb/media/native/act1-art"
DEFAULT_PACK = "/cursor/stores/bc-d882fc27-7600-5e79-a731-5aae020c10cb/internal/act1-art-pack"

TILE = 32
CHAR_W, CHAR_H = 32, 64
FEET_MARGIN = 2  # Feet anchored 2px from bottom of 64px cell -> bottom opaque row y = 62 (after 1px outline)
OUTLINE = (42, 24, 16, 255)  # #2A1810

# Engine directions: N=0, E=1, S=2, W=3.
SEAT_COLS = {0: 0, 2: 10, 1: 20, 3: 24}
SEAT_ROW = CHAR_H - 14
HIP_FRACTION = 0.60

# Cast rows 0..9 in exact Section 4.3 C order:
# (slug, display_name, target_height_px, combat_col0_is_idle)
# combat_col0_is_idle=True means combat[0][0] is straight front idle and combat[0][1]
# is a front stride (mirrored for alternating stride); False means combat[0][0] and
# combat[0][1] are already distinct left/right alternating front strides.
ACT1_CAST: list[tuple[str, str, int, bool]] = [
    ("sam", "Sam Reyes", 56, True),
    ("jules", "Jules Park", 55, True),
    ("lou", "Sgt. Lou Morales", 59, True),
    ("mercer", "Ms. Evelyn Mercer", 58, False),
    ("danny", "Danny Okafor", 54, True),
    ("rocco", "Rocco Kowalski", 60, False),
    ("pembrook", "Mr. Arthur Pembrook", 59, False),
    ("tessa", "Tessa Nguyen", 54, False),
    ("nadia", "Nadia Al-Mansoor", 55, False),
    ("viper", "Victor Viper Crane", 58, False),
]

# Shared cozy autumn palette anchors (Section 4.1 + skin/hair/uniform/VFX ramps).
SEED_COLORS: list[tuple[int, int, int]] = [
    # Core Story Bible anchors
    (42, 24, 16),    # #2A1810 Outline / Ink
    (255, 246, 228), # #FFF6E4 Warm Cream / Paper
    (246, 209, 154), # #F6D19A Parchment
    (103, 42, 19),   # #672A13 Willow Wood Dark
    (168, 108, 54),  # #A86C36 Willow Wood Mid
    (232, 184, 84),  # #E8B854 Willow Wood Highlight
    (92, 141, 70),   # #5C8D46 Courtyard Grass Base
    (120, 171, 84),  # #78AB54 Courtyard Grass Lit
    (61, 99, 52),    # #3D6334 Courtyard Grass Shadow
    (104, 156, 76),  # Courtyard Grass Mid-Lit
    (80, 128, 60),   # Courtyard Grass Mid-Shadow
    (138, 186, 94),  # Courtyard Grass Sun-Tip
    (68, 114, 54),   # Courtyard Grass Deep
    (176, 78, 62),   # #B04E3E Autumn Brick / Trim
    (79, 90, 107),   # #4F5A6B Slate Roof / Concrete
    (200, 62, 59),   # #C83E3B Red Chalk Accent
    # Extended cozy skin, hair, blazer, autumn foliage, stone, and VFX ramps
    (72, 40, 24), (112, 56, 34), (140, 82, 44), (192, 128, 64), (218, 158, 86),
    (248, 226, 188), (255, 220, 182), (242, 194, 156), (228, 172, 130),
    (198, 136, 91), (166, 107, 70), (132, 78, 48), (92, 52, 34), (58, 34, 24),
    (36, 48, 78), (52, 72, 114), (78, 106, 152), (118, 152, 194), (176, 208, 232),
    (142, 40, 44), (186, 56, 52), (226, 96, 72), (236, 148, 52), (246, 198, 74),
    (255, 238, 148), (255, 255, 255), (214, 206, 194), (164, 158, 150),
    (118, 116, 118), (82, 82, 88), (52, 52, 60), (28, 26, 32),
    (52, 138, 132), (82, 174, 166), (96, 114, 62), (136, 154, 78),
    (178, 92, 44), (212, 126, 54), (128, 52, 64), (92, 32, 42),
    (74, 96, 136), (116, 138, 172), (194, 156, 98), (156, 118, 72),
    (234, 88, 108), (168, 118, 196), (96, 186, 224), (240, 214, 112),
]


def load_rgb(path: str) -> Image.Image:
    return Image.open(path).convert("RGB")


def sample_key(im: Image.Image) -> tuple[int, int, int]:
    px = im.load()
    w, h = im.size
    samples = [px[2, 2], px[w - 3, 2], px[2, h - 3], px[w - 3, h - 3], px[w // 2, 2]]
    samples.sort()
    return samples[len(samples) // 2]


def is_key(rgb: tuple[int, int, int], key: tuple[int, int, int]) -> bool:
    r, g, b = rgb
    kr, kg, kb = key
    dist = abs(r - kr) + abs(g - kg) + abs(b - kb)
    chroma = g < 85 and r > 150 and b > 115 and r > g + 75 and b > g + 55
    shadow = g < 95 and r > g + 55 and b > g + 45 and abs(r - b) < 85 and abs(kr - kb) < 120
    return dist <= 88 or chroma or shadow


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


def defringe_magenta(im: Image.Image, passes: int = 2) -> Image.Image:
    """Remove residual magenta/pink chroma fringe on exposed alpha edges."""
    out = im.copy()
    w, h = out.size
    for _ in range(passes):
        src = out.load()
        to_clear: list[tuple[int, int]] = []
        for y in range(h):
            for x in range(w):
                r, g, b, a = src[x, y]
                if a == 0:
                    continue
                border = False
                for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                    nx, ny = x + dx, y + dy
                    if nx < 0 or ny < 0 or nx >= w or ny >= h or src[nx, ny][3] == 0:
                        border = True
                        break
                if border and r > g + 42 and b > g + 32 and b > 95 and r > 110:
                    to_clear.append((x, y))
        for x, y in to_clear:
            src[x, y] = (0, 0, 0, 0)
    return out


def key_image(im: Image.Image, defringe_passes: int = 2) -> Image.Image:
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
    cleaned = despeckle(out)
    return defringe_magenta(cleaned, passes=defringe_passes) if defringe_passes > 0 else cleaned


def crop_opaque(im: Image.Image) -> Image.Image | None:
    box = im.getchannel("A").getbbox()
    return im.crop(box) if box is not None else None


def bands(counts: list[int], min_gap: int, min_size: int) -> list[tuple[int, int]]:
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


def segment_sheet(keyed: Image.Image, min_gap_y: int = 6, min_gap_x: int = 5, min_h: int = 30) -> list[list[Image.Image]]:
    alpha = keyed.getchannel("A")
    w, h = alpha.size
    ap = alpha.load()
    row_counts = [sum(1 for x in range(0, w, 2) if ap[x, y] > 0) for y in range(h)]
    rows = bands(row_counts, min_gap=min_gap_y, min_size=min_h)
    out: list[list[Image.Image]] = []
    for y0, y1 in rows:
        col_counts = [sum(1 for y in range(y0, y1, 2) if ap[x, y] > 0) for x in range(w)]
        cols = bands(col_counts, min_gap=min_gap_x, min_size=14)
        sprites: list[Image.Image] = []
        for x0, x1 in cols:
            sprite = crop_opaque(keyed.crop((x0, y0, x1, y1)))
            if sprite is not None and sprite.size[1] >= min_h:
                sprites.append(sprite)
        out.append(sprites)
    return out


def slice_even_grid(keyed: Image.Image, cols: int, rows: int, pad: float = 0.02) -> list[list[Image.Image]]:
    """Slice a regularly spaced grid by bounding box so multi-piece VFX stay together."""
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
            cx0 = max(0, int(round(x0 + c * cw - cw * pad)))
            cy0 = max(0, int(round(y0 + r * ch - ch * pad)))
            cx1 = min(keyed.size[0], int(round(x0 + (c + 1) * cw + cw * pad)))
            cy1 = min(keyed.size[1], int(round(y0 + (r + 1) * ch + ch * pad)))
            cell = keyed.crop((cx0, cy0, cx1, cy1))
            row.append(crop_opaque(cell) or cell)
        grid.append(row)
    return grid


def resize_rgba(im: Image.Image, size: tuple[int, int], alpha_cutoff: int = 110) -> Image.Image:
    """BOX-resize without bleeding transparent black or magenta into sprite edges."""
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
    out.putalpha(alpha.point(lambda a: 255 if a >= alpha_cutoff else 0))
    return defringe_magenta(out, passes=1)


def scale_sprite(sprite: Image.Image, scale: float) -> Image.Image:
    sw, sh = sprite.size
    return resize_rgba(sprite, (max(1, int(round(sw * scale))), max(1, int(round(sh * scale)))))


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


def strip_dark_outer_rim(im: Image.Image) -> Image.Image:
    """Keep single crisp 1px #2A1810 outline without double-thick dark halos."""
    return im


def place_char_cell(
    sprite: Image.Image,
    target_h: int,
    allow_stride_squish: bool = True,
    combat_fit: bool = False,
) -> Image.Image:
    """Fit a character sprite into 32x64 with feet strictly at y=62 and ZERO clipping.

    Uses `target_h` (inner pixel height before the 1px #2A1810 outline) so every
    walk direction and stride maintains rock-steady head proportions. For wide
    combat poses, preserves at least 82% of standing stature so characters never
    shrink into mini-sprites when swinging a mop, punching, or dashing.
    """
    cropped = crop_opaque(sprite.convert("RGBA"))
    canvas = Image.new("RGBA", (CHAR_W, CHAR_H), (0, 0, 0, 0))
    if cropped is None:
        return canvas
    sw, sh = cropped.size
    max_w = CHAR_W - 2  # 30px -> 32px after 1px outline
    max_h = CHAR_H - FEET_MARGIN - 2  # 60px -> y=62 bottom after 1px outline

    scale = min(target_h / max(1, sh), max_h / max(1, sh))
    nw = max(1, int(round(sw * scale)))
    nh = max(1, min(max_h, int(round(sh * scale))))

    if combat_fit:
        if nw > max_w:
            # Keep character readable & full-sized (~82% of target_h minimum).
            # If a wide weapon/slash still exceeds 30px after mild horizontal
            # compression, center-crop only the extreme outer margin so the
            # character body, face, legs, and primary action stay bold & legible.
            min_nh = max(36, int(round(target_h * 0.80)))
            s_fit_w = max_w / max(1, sw)
            nh_uniform = int(round(sh * s_fit_w))
            if nh_uniform >= min_nh:
                nw = max_w
                nh = nh_uniform
            else:
                nh = min(max_h, min_nh)
                s_h = nh / max(1, sh)
                raw_nw = int(round(sw * s_h))
                # Allow up to 16% horizontal compression to keep whole weapon/arm inside 30px
                if raw_nw <= int(round(max_w / 0.84)):
                    nw = max_w
                else:
                    # Resize to compressed width and crop gently around visual center of mass
                    comp_w = int(round(raw_nw * 0.86))
                    resized_wide = resize_rgba(cropped, (comp_w, nh))
                    # Find horizontal center of mass of opaque pixels (centers on body, not thin mop stick)
                    alpha = resized_wide.getchannel("A")
                    ap = alpha.load()
                    xs = [x for y in range(nh) for x in range(comp_w) if ap[x, y] >= 16]
                    cx = sum(xs) // max(1, len(xs))
                    x0 = max(0, min(comp_w - max_w, cx - max_w // 2))
                    resized = resized_wide.crop((x0, 0, x0 + max_w, nh))
                    y = (CHAR_H - FEET_MARGIN) - nh
                    canvas.paste(resized, (1, max(1, y)), resized)
                    return outline_sprite(canvas)
    elif nw > max_w:
        if allow_stride_squish:
            # Keep stride height steady (at most 2px contact dip) while keeping full unclipped width
            nh = max(1, int(round(nh * 0.96)))
            nw = max_w
        else:
            s = max_w / max(1, sw)
            nw = max_w
            nh = max(1, int(round(sh * s)))

    resized = resize_rgba(cropped, (nw, nh))
    x = (CHAR_W - nw) // 2
    y = (CHAR_H - FEET_MARGIN) - nh  # bottom opaque pixel at y = 61 -> outlined sole at y = 62
    canvas.paste(resized, (x, max(1, y)), resized)
    return outline_sprite(canvas)


def fit_sprite(sprite: Image.Image, tw: int, th: int, bottom: bool = True, margin: int = 1) -> Image.Image:
    cropped = crop_opaque(sprite.convert("RGBA"))
    canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
    if cropped is None:
        return canvas
    sw, sh = cropped.size
    scale = min((tw - 2 * margin) / max(1, sw), (th - 2 * margin) / max(1, sh))
    nw = max(1, int(round(sw * scale)))
    nh = max(1, int(round(sh * scale)))
    resized = resize_rgba(cropped, (nw, nh))
    x = (tw - nw) // 2
    y = th - nh - margin if bottom else (th - nh) // 2
    canvas.paste(resized, (x, y), resized)
    return canvas


def opaque_bbox(im: Image.Image) -> tuple[int, int, int, int]:
    return im.getchannel("A").getbbox() or (0, 0, im.size[0], im.size[1])


def flatten(im: Image.Image):
    rgba = im.convert("RGBA")
    if hasattr(rgba, "get_flattened_data"):
        return list(rgba.get_flattened_data())
    return list(rgba.getdata())


def collect_palette(images: list[Image.Image], colors: int = 160) -> Image.Image:
    pixels: list[tuple[int, int, int]] = list(SEED_COLORS) * 45
    for im in images:
        data = flatten(im)
        step = max(1, len(data) // 2800)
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


# ---------- Tile Helpers ----------

def inner_crop(im: Image.Image, frac: float) -> Image.Image:
    cropped = crop_opaque(im.convert("RGBA")) or im
    w, h = cropped.size
    dx, dy = int(w * frac), int(h * frac)
    return cropped.crop((dx, dy, w - dx, h - dy))


def opaque_tile(sprite: Image.Image, fill: tuple[int, int, int, int], trim: float = 0.04) -> Image.Image:
    src = inner_crop(sprite, trim) if trim > 0 else (crop_opaque(sprite.convert("RGBA")) or sprite)
    fitted = resize_rgba(src, (TILE, TILE), alpha_cutoff=64)
    bg = Image.new("RGBA", (TILE, TILE), fill)
    bg.paste(fitted, (0, 0), fitted)
    return bg


def seamless_tile(tile: Image.Image) -> Image.Image:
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


def draw_chalk_line(tile: Image.Image, kind: str) -> Image.Image:
    """Draw crisp hand-drawn sparring ring chalk lines onto matching rooftop concrete."""
    out = tile.copy()
    px = out.load()
    chalk_bright = (255, 246, 228, 255)
    chalk_mid = (232, 222, 204, 255)
    red_chalk = (200, 62, 59, 255)

    def dot(x: int, y: int, col: tuple[int, int, int, int]) -> None:
        if 0 <= x < TILE and 0 <= y < TILE:
            px[x, y] = col

    if kind == "corner":
        for x in range(6, TILE):
            dot(x, 6, chalk_bright if (x % 3) != 0 else chalk_mid)
            dot(x, 7, chalk_mid if (x % 2) == 0 else chalk_bright)
        for y in range(6, TILE):
            dot(6, y, chalk_bright if (y % 3) != 0 else chalk_mid)
            dot(7, y, chalk_mid if (y % 2) == 0 else chalk_bright)
        # Small red corner tape mark
        for i in range(4):
            dot(6 + i, 6, red_chalk)
            dot(6, 6 + i, red_chalk)
    elif kind == "horiz":
        for x in range(TILE):
            dot(x, 6, chalk_bright if (x % 4) != 0 else chalk_mid)
            dot(x, 7, chalk_mid if (x % 3) != 0 else chalk_bright)
    elif kind == "vert":
        for y in range(TILE):
            dot(6, y, chalk_bright if (y % 4) != 0 else chalk_mid)
            dot(7, y, chalk_mid if (y % 3) != 0 else chalk_bright)
    elif kind == "center":
        # Center circle / red-chalk spar cross
        cx, cy = 15.5, 15.5
        for y in range(TILE):
            for x in range(TILE):
                d = ((x - cx) ** 2 + (y - cy) ** 2) ** 0.5
                if 10.2 <= d <= 11.8:
                    dot(x, y, chalk_bright if (x + y) % 2 == 0 else chalk_mid)
        for i in range(-4, 5):
            dot(16 + i, 16, red_chalk)
            dot(16, 16 + i, red_chalk)
    return out


def pack_act1_tiles(src: str, extras: list[Image.Image]) -> Image.Image:
    """Pack act1-tiles.png (512x256, 16x8 grid of 32x32) per Section 4.3 A."""
    seamless = segment_sheet(key_image(load_rgb(os.path.join(src, "act1-tiles-seamless.jpg")), defringe_passes=1))
    floors = segment_sheet(key_image(load_rgb(os.path.join(src, "act1-tiles-floors.jpg")), defringe_passes=1))
    walls = segment_sheet(key_image(load_rgb(os.path.join(src, "act1-tiles-walls.jpg")), defringe_passes=1))

    sheet = Image.new("RGBA", (16 * TILE, 8 * TILE), (0, 0, 0, 0))

    def put(tile: Image.Image, col: int, row: int) -> None:
        extras.append(tile)
        sheet.paste(tile, (col * TILE, row * TILE))

    # Row 0: Walkable floors across all 4 zones
    # (0..3, 0) Warm dorm carpet & plank variants
    dorm_carpet_a = seamless_tile(opaque_tile(seamless[0][0], (182, 118, 64, 255), trim=0.05))
    dorm_plank_a = seamless_tile(opaque_tile(seamless[0][1], (176, 114, 58, 255), trim=0.05))
    dorm_plank_b = seamless_tile(opaque_tile(seamless[0][2], (176, 114, 58, 255), trim=0.05))
    dorm_carpet_b = opaque_tile(floors[0][3], (148, 72, 46, 255), trim=0.04)
    put(dorm_carpet_a, 0, 0)
    put(dorm_plank_a, 1, 0)
    put(dorm_plank_b, 2, 0)
    put(dorm_carpet_b, 3, 0)

    # (4..7, 0) Courtyard autumn grass + fallen willow leaves
    grass_base = seamless_tile(opaque_tile(seamless[0][3], (92, 141, 70, 255), trim=0.05))
    grass_lit = shade_tile(grass_base, 6)
    grass_leaves_a = seamless_tile(opaque_tile(floors[1][2], (92, 141, 70, 255), trim=0.05))
    grass_leaves_b = seamless_tile(opaque_tile(floors[1][3], (92, 141, 70, 255), trim=0.05))
    put(grass_base, 4, 0)
    put(grass_lit, 5, 0)
    put(grass_leaves_a, 6, 0)
    put(grass_leaves_b, 7, 0)

    # (8..11, 0) Courtyard cobblestone path & border edges
    cobble_a = seamless_tile(opaque_tile(floors[2][0], (192, 158, 112, 255), trim=0.05))
    cobble_b = seamless_tile(opaque_tile(floors[2][1], (178, 148, 108, 255), trim=0.05))
    cobble_c = seamless_tile(opaque_tile(floors[2][2], (148, 134, 112, 255), trim=0.05))
    cobble_border = opaque_tile(floors[2][3], (144, 130, 110, 255), trim=0.04)
    put(cobble_a, 8, 0)
    put(cobble_b, 9, 0)
    put(cobble_c, 10, 0)
    put(cobble_border, 11, 0)

    # (12..15, 0) Rooftop weathered concrete slab variants
    roof_a = seamless_tile(opaque_tile(seamless[1][0], (124, 126, 130, 255), trim=0.06))
    roof_b = seamless_tile(opaque_tile(seamless[1][1], (124, 126, 130, 255), trim=0.06))
    roof_c = shade_tile(roof_a, -7)
    roof_d = shade_tile(roof_b, 6)
    put(roof_a, 12, 0)
    put(roof_b, 13, 0)
    put(roof_c, 14, 0)
    put(roof_d, 15, 0)

    # Row 1: Boiler floor + all walls + stairs + hedge/gate
    # (0..3, 1) Gang Hangout cracked boiler-room concrete + oil stain
    boiler_a = seamless_tile(opaque_tile(seamless[1][2], (104, 102, 104, 255), trim=0.05))
    boiler_oil = seamless_tile(opaque_tile(seamless[1][3], (104, 102, 104, 255), trim=0.05))
    boiler_dark = ImageOps.mirror(shade_tile(boiler_a, -5))
    boiler_grit = ImageOps.flip(shade_tile(boiler_a, 5))
    put(boiler_a, 0, 1)
    put(boiler_oil, 1, 1)
    put(boiler_dark, 2, 1)
    put(boiler_grit, 3, 1)

    # (4..5, 1) Dorm plaster wall + wood trim
    dorm_wall_plaster = seamless_tile(opaque_tile(walls[0][0], (238, 214, 172, 255), trim=0.05))
    dorm_wall_trim = opaque_tile(walls[0][1], (148, 92, 48, 255), trim=0.04)
    put(dorm_wall_plaster, 4, 1)
    put(dorm_wall_trim, 5, 1)

    # (6..7, 1) Exterior red-brick facade + ivy wall
    brick_wall = seamless_tile(opaque_tile(seamless[2][0], (176, 78, 62, 255), trim=0.05))
    ivy_brick = opaque_tile(walls[0][3], (164, 72, 56, 255), trim=0.04)
    put(brick_wall, 6, 1)
    put(ivy_brick, 7, 1)

    # (8..9, 1) Rooftop parapet wall + chain-link fence top
    parapet = opaque_tile(walls[1][0], (156, 142, 124, 255), trim=0.04)
    chain_fence = opaque_tile(walls[1][1], (138, 176, 214, 255), trim=0.04)
    put(parapet, 8, 1)
    put(chain_fence, 9, 1)

    # (10..11, 1) Corrugated iron shed wall + Red Chalk tag
    shed_wall = opaque_tile(walls[1][2], (116, 108, 102, 255), trim=0.04)
    shed_tag = opaque_tile(walls[1][3], (116, 108, 102, 255), trim=0.04)
    put(shed_wall, 10, 1)
    put(shed_tag, 11, 1)

    # (12..13, 1) Stairwell steps up / down
    stairs_up = opaque_tile(walls[2][0], (152, 98, 52, 255), trim=0.04)
    stairs_down = opaque_tile(walls[2][1], (96, 68, 44, 255), trim=0.04)
    put(stairs_up, 12, 1)
    put(stairs_down, 13, 1)

    # (14..15, 1) Courtyard hedge wall + locked iron gate
    hedge = opaque_tile(walls[2][2], (61, 99, 52, 255), trim=0.04)
    locked_gate = opaque_tile(walls[2][3], (108, 102, 96, 255), trim=0.04)
    put(hedge, 14, 1)
    put(locked_gate, 15, 1)

    # Row 2: Sparring ring chalk lines + Autumn fairground tiles
    # (0..3, 2) Rooftop sparring ring chalk-line corners/edges/center on matching roof concrete
    put(draw_chalk_line(roof_a, "corner"), 0, 2)
    put(draw_chalk_line(roof_a, "horiz"), 1, 2)
    put(draw_chalk_line(roof_a, "vert"), 2, 2)
    put(draw_chalk_line(roof_a, "center"), 3, 2)

    # (4..7, 2) Autumn fairground bunting tiles & dirt lane
    fair_dirt = seamless_tile(opaque_tile(seamless[2][1], (196, 142, 82, 255), trim=0.05))
    fair_confetti = seamless_tile(opaque_tile(seamless[2][2], (196, 142, 82, 255), trim=0.05))
    fair_bunting = opaque_tile(seamless[2][3], (196, 142, 82, 255), trim=0.04)
    fair_leaves = opaque_tile(walls[3][3], (176, 124, 68, 255), trim=0.06)
    put(fair_dirt, 4, 2)
    put(fair_confetti, 5, 2)
    put(fair_bunting, 6, 2)
    put(fair_leaves, 7, 2)

    return sheet


# ---------- Props ----------

def pack_act1_props(src: str, extras: list[Image.Image]) -> tuple[Image.Image, list[dict[str, Any]]]:
    """Pack act1-props.png (512x384) at exact Section 4.3 B rectangles."""
    indoor = segment_sheet(key_image(load_rgb(os.path.join(src, "act1-props-indoor.jpg"))))
    outdoor = segment_sheet(key_image(load_rgb(os.path.join(src, "act1-props-outdoor.jpg"))))

    # (key, sprite, x, y, w, h, bottom_align, zone)
    placements: list[tuple[str, Image.Image, int, int, int, int, bool, str]] = [
        ("dorm_bed", indoor[0][0], 0, 0, 64, 64, True, "DormRoom"),
        ("study_desk", indoor[0][1], 64, 0, 64, 48, True, "DormRoom"),
        ("punching_bag", indoor[0][2], 128, 0, 32, 64, True, "DormRoom, Rooftop"),
        ("clue_corkboard", indoor[0][3], 160, 0, 64, 48, False, "DormRoom"),
        ("secret_stash_trunk", indoor[0][4], 224, 0, 48, 32, True, "DormRoom"),
        ("janitor_closet_door", indoor[1][0], 272, 0, 48, 64, True, "ClassroomsHallway"),
        ("mop_bucket", indoor[1][1], 320, 0, 32, 32, True, "ClassroomsHallway"),
        ("club_signboard", indoor[1][2], 352, 0, 64, 48, False, "ClassroomsHallway"),
        ("vending_machine", indoor[1][3], 416, 0, 48, 64, True, "Courtyard"),
        ("willow_tree", outdoor[0][0], 0, 64, 96, 112, True, "Courtyard"),
        ("fairground_arch", outdoor[0][1], 96, 64, 128, 80, True, "Courtyard"),
        ("bleachers_stash", outdoor[0][2], 224, 64, 96, 64, True, "Courtyard"),
        ("water_tower_base", outdoor[0][3], 320, 64, 96, 96, True, "Rooftop"),
        ("air_vent", outdoor[0][4], 416, 64, 48, 48, True, "Rooftop"),
        ("badge_lockbox", indoor[1][4], 0, 176, 48, 48, True, "GangHangout"),
        ("boiler_furnace", outdoor[1][0], 48, 176, 64, 80, True, "GangHangout"),
        ("wooden_crates", outdoor[1][1], 112, 176, 64, 48, True, "GangHangout"),
        ("red_chalk_banner", outdoor[1][2], 176, 176, 64, 48, False, "GangHangout"),
        ("fair_booth_tent", outdoor[1][3], 240, 176, 96, 80, True, "Courtyard"),
    ]

    sheet = Image.new("RGBA", (512, 384), (0, 0, 0, 0))
    meta: list[dict[str, Any]] = []
    for key, sprite, x, y, w, h, bottom, zone in placements:
        fitted = outline_sprite(fit_sprite(sprite, w, h, bottom=bottom, margin=1))
        extras.append(fitted)
        sheet.paste(fitted, (x, y), fitted)
        ox0, oy0, ox1, oy1 = opaque_bbox(fitted)
        meta.append({
            "key": key,
            "zone": zone,
            "rect": {"x": x, "y": y, "w": w, "h": h},
            "opaqueBounds": {"x": ox0, "y": oy0, "w": ox1 - ox0, "h": oy1 - oy0},
        })
    return sheet, meta


# ---------- Prop Facings ----------

FACINGS_SIZE = (512, 384)


def fit_exact(sprite: Image.Image, w: int, h: int) -> Image.Image:
    """Scale a sprite to exactly w x h including its 1px outline."""
    cropped = crop_opaque(sprite.convert("RGBA")) or sprite
    canvas = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    canvas.paste(resize_rgba(cropped, (w - 2, h - 2)), (1, 1))
    return outline_sprite(canvas)


def cut_rows(sprite: Image.Image, y0: int, lo: int, hi: int) -> Image.Image:
    """Shorten a repeating pattern by removing the row span whose two edges match best."""
    rgb = sprite.convert("RGB")
    w, h = sprite.size

    def cost(cut: int) -> int:
        a = flatten(rgb.crop((0, y0, w, y0 + 6)))
        b = flatten(rgb.crop((0, y0 + cut, w, y0 + cut + 6)))
        return sum(abs(p[i] - q[i]) for p, q in zip(a, b) for i in range(3))

    cut = min(range(lo, hi), key=cost)
    out = Image.new("RGBA", (w, h - cut), (0, 0, 0, 0))
    out.paste(sprite.crop((0, 0, w, y0)), (0, 0))
    out.paste(sprite.crop((0, y0 + cut, w, h)), (0, y0))
    return out


def stack_down(sprite: Image.Image, count: int, dx: int, dy: int) -> Image.Image:
    """Repeat a finished sprite, later copies overlapping earlier ones."""
    w, h = sprite.size
    out = Image.new("RGBA", (w + dx * (count - 1), h + dy * (count - 1)), (0, 0, 0, 0))
    for i in range(count):
        out.alpha_composite(sprite, (dx * i, dy * i))
    return out


def build_bleachers_side(end_frame: Image.Image, plank: Image.Image, w: int, h: int) -> Image.Image:
    """Run a bench plank back from each step of the end frame, for bleachers seen from their short end."""
    fw, fh = end_frame.size
    frame_h = 40
    frame = resize_rgba(end_frame, (w - 2, frame_h))
    run = h - 2 - frame_h
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    steps = 4
    sw = (w - 2) / steps
    fp = frame.load()
    for i in range(steps):
        x0, x1 = 1 + int(round(i * sw)), 1 + int(round((i + 1) * sw))
        mid = min(w - 3, (x0 + x1) // 2 - 1)
        top = next(y for y in range(frame_h) if fp[mid, y][3] > 0)
        y1 = 1 + run + top
        out.paste((72, 40, 24, 255), (x0, y1 - run, x1, y1 + 1))
        out.paste(resize_rgba(plank, (x1 - x0 - 1, run)), (x0, y1 - run))
    out.alpha_composite(frame, (1, 1 + run))
    return outline_sprite(out)


def build_school_desk_side(top: Image.Image, frame: Image.Image, w: int, h: int) -> Image.Image:
    """School desk turned 90 degrees: the front view's top turned, over the side view's leg frame."""
    leg_h = 16
    tw, th = top.size
    surface = top.crop((3, 3, tw - 3, int(th * 0.40))).rotate(90, expand=True)
    fw, fh = frame.size
    legs = resize_rgba(frame, (w - 2, leg_h))
    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    out.paste(resize_rgba(surface, (w - 2, h - 2 - leg_h + 2)), (1, 1))
    out.alpha_composite(legs, (1, h - 1 - leg_h))
    return outline_sprite(out)


def redraw_chain_link(panel: Image.Image) -> Image.Image:
    """Replace mesh that breaks up at 32px with a clean diamond weave inside the same posts and rails."""
    out = panel.copy()
    px = out.load()
    w, h = out.size
    for y in range(6, h - 9):
        for x in range(4, w - 4):
            on_wire = (x + y) % 6 == 0 or (x - y) % 6 == 0
            px[x, y] = (118, 116, 118, 255) if on_wire else (0, 0, 0, 0)
    return out


def build_disguised_corkboard(board: Image.Image, poster: Image.Image, w: int, h: int) -> Image.Image:
    """The case corkboard's own frame with the band poster pinned over the clues."""
    out = fit_exact(board, w, h)
    pw, ph = poster.size
    art = resize_rgba(poster.crop((int(pw * 0.08), int(ph * 0.22), int(pw * 0.92), int(ph * 0.94))), (w - 10, h - 10))
    out.paste(art, (5, 5), art)
    return out


def pack_act1_prop_facings(src: str) -> tuple[Image.Image, list[dict[str, Any]]]:
    """Pack act1-prop-facings.png: every view a prop needs that the older sheets lack.

    These sprites stay out of the shared palette's sample set. Adding them there
    would shift the palette and repaint every other Act 1 atlas.
    """
    def sheet_rows(letter: str) -> list[list[Image.Image]]:
        return segment_sheet(key_image(load_rgb(os.path.join(src, f"act1-facings-{letter}.jpg"))))

    a, b, c, d, e, f, g, h, i, j, k = (sheet_rows(letter) for letter in "abcdefghijk")
    outdoor = segment_sheet(key_image(load_rgb(os.path.join(src, "act1-props-outdoor.jpg"))))

    back = i[0][0]
    bleachers_back = back.crop((0, 0, back.size[0], int(back.size[1] * 0.64)))
    planks = k[0][0]
    fence = redraw_chain_link(fit_exact(h[0][2], 34, 33))
    rug = fit_exact(f[0][2], 62, 62)
    mat = fit_exact(k[0][2], 62, 38)

    views: list[tuple[str, Image.Image]] = [
        ("bed_s", fit_exact(a[0][0], 58, 78)),
        ("bed_n", fit_exact(cut_rows(b[0][3], 120, 85, 125), 58, 82)),
        ("bed_e", fit_exact(j[0][0], 64, 56)),
        ("study_desk_s", fit_exact(c[1][0], 60, 52)),
        ("study_desk_n", fit_exact(c[1][1], 60, 52)),
        ("study_desk_e", fit_exact(j[0][1], 30, 80)),
        ("teacher_desk_s", fit_exact(c[0][0], 62, 49)),
        ("teacher_desk_n", fit_exact(c[0][1], 60, 50)),
        ("teacher_desk_e", fit_exact(j[0][2], 30, 80)),
        ("school_desk_s", fit_exact(j[0][3], 30, 36)),
        ("school_desk_n", fit_exact(k[0][1], 30, 36)),
        ("school_desk_e", build_school_desk_side(k[0][1], c[1][3], 24, 40)),
        ("trunk_s", fit_exact(c[0][2], 44, 34)),
        ("trunk_n", fit_exact(c[0][3], 44, 34)),
        ("trunk_e", fit_exact(b[0][2], 26, 68)),
        ("wardrobe_s", fit_exact(d[0][0], 50, 70)),
        ("wardrobe_e", fit_exact(d[0][1], 30, 76)),
        ("trophy_case_s", fit_exact(d[0][2], 54, 52)),
        ("trophy_case_e", fit_exact(d[0][3], 30, 62)),
        ("locker_s", fit_exact(d[1][0], 30, 66)),
        ("locker_e", fit_exact(d[1][1], 24, 64)),
        ("vending_s", fit_exact(d[1][2], 46, 72)),
        ("vending_e", fit_exact(d[1][3], 28, 74)),
        ("punching_bag_e", fit_exact(e[0][0], 34, 58)),
        ("air_vent_s", fit_exact(e[0][1], 46, 44)),
        ("air_vent_e", fit_exact(e[0][2], 30, 56)),
        ("lockbox_s", fit_exact(e[0][3], 40, 54)),
        ("lockbox_e", fit_exact(e[1][0], 28, 60)),
        ("bleachers_n", fit_exact(bleachers_back, 82, 60)),
        ("bleachers_e", build_bleachers_side(e[1][2], planks.crop((4, 6, 38, 200)), 36, 122)),
        ("fair_arch_s", fit_exact(outdoor[0][1], 126, 112)),
        ("fair_arch_e", fit_exact(e[1][3], 38, 112)),
        ("corkboard_s", fit_exact(f[0][0], 58, 48)),
        ("corkboard_disguised_s", build_disguised_corkboard(f[0][0], f[0][1], 58, 48)),
        ("corkboard_e", fit_exact(f[1][0], 14, 66)),
        ("notice_board_e", fit_exact(f[1][1], 10, 66)),
        ("poster_s", fit_exact(f[0][1], 30, 42)),
        ("poster_e", fit_exact(f[1][2], 7, 44)),
        ("banner_e", fit_exact(f[1][3], 10, 52)),
        ("rug_s", rug),
        ("rug_e", rug.rotate(-90, expand=True)),
        ("lamp", fit_exact(f[0][3], 24, 46)),
        ("dunk_tank_s", fit_exact(g[0][0], 64, 63)),
        ("funhouse_mirror_s", fit_exact(g[0][1], 46, 70)),
        ("funhouse_mirror_e", fit_exact(ImageOps.mirror(g[0][2]), 26, 72)),
        ("confetti_cannon_s", fit_exact(g[0][3], 46, 56)),
        ("confetti_cannon_n", fit_exact(g[1][0], 38, 62)),
        ("confetti_cannon_e", fit_exact(g[1][1], 62, 44)),
        ("shed_gate_s", fit_exact(g[1][2], 64, 57)),
        ("shed_gate_e", fit_exact(g[1][3], 18, 96)),
        ("door_s", fit_exact(h[0][0], 36, 62)),
        ("door_e", fit_exact(i[0][1], 14, 86)),
        ("fence_s", stack_down(fence, 3, 31, 0)),
        ("fence_e", fit_exact(i[0][2], 13, 118)),
        ("sparring_mat_s", mat),
        ("sparring_mat_e", mat.rotate(-90, expand=True)),
    ]

    sheet = Image.new("RGBA", FACINGS_SIZE, (0, 0, 0, 0))
    meta: list[dict[str, Any]] = []
    x = y = shelf = 0
    for key, sprite in sorted(views, key=lambda v: (-v[1].size[1], v[0])):
        w, sh = sprite.size
        if x + w > FACINGS_SIZE[0]:
            x, y, shelf = 0, y + shelf + 2, 0
        if y + sh > FACINGS_SIZE[1]:
            raise RuntimeError(f"act1-prop-facings.png is full at {key}")
        sheet.paste(sprite, (x, y), sprite)
        meta.append({"key": key, "rect": {"x": x, "y": y, "w": w, "h": sh}})
        x += w + 2
        shelf = max(shelf, sh)
    return sheet, sorted(meta, key=lambda m: m["key"])


# ---------- Characters ----------

def head_box(im: Image.Image) -> tuple[int, int, int, int]:
    x0, y0, x1, y1 = opaque_bbox(im)
    head_h = max(6, int((y1 - y0) * 0.30))
    return x0, y0, x1, y0 + head_h


def breath_frame(im: Image.Image) -> Image.Image:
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
            if r > 205 and g > 195 and b > 180:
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
                    r, g, b, _ = px[x, y]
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


def shift_rows(im: Image.Image, y0: int, y1: int, dx: int, dy: int) -> Image.Image:
    w = im.size[0]
    band = im.crop((0, y0, w - dx, y1))
    out = im.copy()
    out.paste((0, 0, 0, 0), (0, y0, w, y1))
    if dy < 0:
        out.alpha_composite(im.crop((0, y1 + dy, w, y1)), (0, y1 + dy))
    out.alpha_composite(band, (dx, max(0, y0 + dy)))
    return out


def crouch(idle: Image.Image, seated_hip: int, t: float) -> Image.Image:
    _, y0, _, y1 = opaque_bbox(idle)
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
    for y in range(max(0, box[1]), min(im.size[1], box[3])):
        for x in range(max(0, box[0]), min(im.size[0], box[2])):
            r, g, b, a = px[x, y]
            if a >= 16 and (r, g, b) != OUTLINE[:3]:
                counts[(r, g, b)] = counts.get((r, g, b), 0) + 1
    return max(counts, key=counts.get) if counts else fallback


def raise_hand(im: Image.Image, sleeve: tuple[int, int, int], skin: tuple[int, int, int], head_top: int, shoulder: int) -> Image.Image:
    out = im.copy()
    px = out.load()
    _, _, x1, _ = opaque_bbox(im)
    ax = min(CHAR_W - 6, max(2, x1 - 5))
    top = max(1, head_top - 6)
    shade = tuple(max(0, c - 36) for c in sleeve)
    for y in range(top + 4, min(CHAR_H - 2, shoulder + 5)):
        for x in range(ax, min(CHAR_W - 1, ax + 4)):
            px[x, y] = (*(shade if x == ax else sleeve), 255)
    for y in range(top, min(CHAR_H - 2, top + 4)):
        for x in range(max(1, ax - 1), min(CHAR_W - 1, ax + 4)):
            px[x, y] = (*skin, 255)
    return outline_sprite(out)


def seated_loop(base: Image.Image, standing_height: int, sleeve, skin, face: bool) -> list[Image.Image]:
    """Idle, breath, write x2, fidget, hand raise, doze, blink."""
    h0, h1 = head_rows(base, standing_height)
    hip = seat_hip(base)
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


def extract_act1_character(
    src: str,
    slug: str,
    target_height: int,
    combat_col0_is_idle: bool,
) -> dict[tuple, Image.Image]:
    """Build all cells (walk, seated, combat) for one Act 1 character."""
    main = segment_sheet(key_image(load_rgb(os.path.join(src, f"act1-char-{slug}.jpg"))))
    comb = segment_sheet(key_image(load_rgb(os.path.join(src, f"act1-combat-{slug}.jpg"))))
    if len(main) < 3 or any(len(r) < 5 for r in main[:3]):
        raise RuntimeError(f"{slug}: expected 3x5 main sheet, got {[len(r) for r in main]}")
    if len(comb) < 2 or any(len(r) < 4 for r in comb[:2]):
        raise RuntimeError(f"{slug}: expected 2x4 combat sheet, got {[len(r) for r in comb]}")

    # Reserve 2px for 1px top/bottom outline so final standing height lands cleanly in 54..60px
    inner_target = target_height - 2
    stride_h = inner_target - 1  # Subtle natural 1-2px stride dip on contact frames
    seat_h = int(round(inner_target * 0.94))  # Real seated posture is slightly shorter than standing
    dash_h = int(round(inner_target * 0.86))  # Low crouching dash

    frames: dict[tuple, Image.Image] = {}

    # ---- SOUTH (Front, dir=2): straight-down idle + alternating knee-lift strides ----
    front_idle_raw = comb[0][0] if combat_col0_is_idle else main[0][0]
    front_idle = place_char_cell(front_idle_raw, inner_target, allow_stride_squish=False)

    if combat_col0_is_idle:
        stride_a = place_char_cell(comb[0][1], stride_h)
        stride_b = ImageOps.mirror(stride_a)
    else:
        stride_a = place_char_cell(comb[0][0], stride_h)
        stride_b = place_char_cell(comb[0][1], stride_h)

    front_passing = breath_frame(front_idle)
    frames[(2, "idle")] = front_idle
    frames[(2, "walk", 0)] = stride_a
    frames[(2, "walk", 1)] = front_passing
    frames[(2, "walk", 2)] = stride_b
    frames[(2, "walk", 3)] = front_idle

    # ---- NORTH (Back, dir=0): crisp back view with alternating heels & arms ----
    back_idle = place_char_cell(main[1][0], inner_target, allow_stride_squish=False)
    back_w0 = place_char_cell(main[1][1], stride_h)
    back_w1 = place_char_cell(main[1][2], inner_target)
    back_w2 = place_char_cell(main[1][3], stride_h)
    back_w3 = breath_frame(back_idle)
    frames[(0, "idle")] = back_idle
    frames[(0, "walk", 0)] = back_w0
    frames[(0, "walk", 1)] = back_w1
    frames[(0, "walk", 2)] = back_w2
    frames[(0, "walk", 3)] = back_w3

    # ---- WEST (Left profile, dir=3) & EAST (Right profile, dir=1 = mirrored West) ----
    west_idle = place_char_cell(comb[0][3], inner_target, allow_stride_squish=False)
    west_stride_a = place_char_cell(comb[0][2], stride_h)
    west_passing_a = place_char_cell(main[2][2], inner_target)
    west_stride_b = place_char_cell(main[2][3], stride_h)
    west_walks = [west_stride_a, west_idle, west_stride_b, west_passing_a]

    frames[(3, "idle")] = west_idle
    for i, w_img in enumerate(west_walks):
        frames[(3, "walk", i)] = w_img
    frames[(1, "idle")] = ImageOps.mirror(west_idle)
    for i, w_img in enumerate(west_walks):
        frames[(1, "walk", i)] = ImageOps.mirror(w_img)

    # ---- SEATED POSES (REAL bent-knee seated poses from col 4 of each main row!) ----
    frames[(2, "seat")] = place_char_cell(main[0][4], seat_h, allow_stride_squish=False)
    frames[(0, "seat")] = place_char_cell(main[1][4], seat_h, allow_stride_squish=False)
    west_seat = place_char_cell(main[2][4], seat_h, allow_stride_squish=True)
    frames[(3, "seat")] = west_seat
    frames[(1, "seat")] = ImageOps.mirror(west_seat)

    # ---- COMBAT / SLAPSTICK / GADGET POSES (full-stature combat_fit, Rocco dash patched) ----
    atk_raw = comb[1][0]
    guard_raw = comb[1][1]
    dash_raw = comb[1][2]
    knock_raw = comb[1][3]
    taunt_raw = None

    if slug == "rocco":
        fix = segment_sheet(key_image(load_rgb(os.path.join(src, "act1-rocco-fix.jpg"))))
        dash_raw = fix[0][0]
        taunt_raw = fix[0][1]

    atk_e = place_char_cell(atk_raw, inner_target - 1, combat_fit=True)
    atk_w = ImageOps.mirror(atk_e)
    guard_s = place_char_cell(guard_raw, inner_target, combat_fit=True)
    guard_n = ImageOps.mirror(guard_s)
    dash_e = place_char_cell(dash_raw, dash_h, combat_fit=True)
    dash_w = ImageOps.mirror(dash_e)
    knock_a = place_char_cell(knock_raw, inner_target - 1, combat_fit=True)
    knock_b = ImageOps.mirror(knock_a)
    emote_a = place_char_cell(taunt_raw, inner_target, combat_fit=True) if taunt_raw is not None else expression_frame(guard_s, 3)
    emote_b = expression_frame(front_idle, 0)

    frames[("combat", 0)] = atk_e      # col 16: attack East (facing right)
    frames[("combat", 1)] = atk_w      # col 17: attack West (facing left)
    frames[("combat", 2)] = guard_s    # col 18: guard / textbook shield
    frames[("combat", 3)] = guard_n    # col 19: guard alt / brace
    frames[("combat", 4)] = dash_e     # col 20: dodge roll / dash East
    frames[("combat", 5)] = dash_w     # col 21: dodge roll / dash West
    frames[("combat", 6)] = knock_a    # col 22: slapstick knockback / bonked A
    frames[("combat", 7)] = knock_b    # col 23: slapstick knockback / bonked B
    frames[("combat", 8)] = emote_a    # col 24: signature emote / gadget ready
    frames[("combat", 9)] = emote_b    # col 25: blush / friendly emote
    frames[("combat", 10)] = breath_frame(atk_e)   # col 26: attack recovery East
    frames[("combat", 11)] = breath_frame(atk_w)   # col 27: attack recovery West

    return frames


def prepare_act1_characters(src: str) -> tuple[list[dict[tuple, Image.Image]], list[Image.Image]]:
    extras: list[Image.Image] = []
    prepared: list[dict[tuple, Image.Image]] = []
    for slug, _, height, col0_idle in ACT1_CAST:
        frames = extract_act1_character(src, slug, height, col0_idle)
        prepared.append(frames)
        for img in frames.values():
            extras.append(img)
    return prepared, extras


def finish_act1_characters(
    prepared: list[dict[tuple, Image.Image]],
    palette: Image.Image,
) -> tuple[Image.Image, list[dict[str, Any]]]:
    """Pack act1-characters.png (896x1920, 28x30 grid of 32x64)."""
    sheet = Image.new("RGBA", (28 * CHAR_W, 30 * CHAR_H), (0, 0, 0, 0))
    char_meta: list[dict[str, Any]] = []

    def put(sprite: Image.Image, col: int, row: int) -> None:
        sheet.alpha_composite(sprite, (col * CHAR_W, row * CHAR_H))

    for row, frames in enumerate(prepared):
        slug, display_name, target_h, _ = ACT1_CAST[row]
        q = {k: quantize_rgba(v, palette) for k, v in frames.items()}
        front_idle = q[(2, "idle")]
        fx0, fy0, fx1, fy1 = opaque_bbox(front_idle)
        standing_height = fy1 - fy0

        # Rows 0..9: Walk cycles (N=0, E=1, S=2, W=3 x 7 frames)
        for direction in range(4):
            idle = q[(direction, "idle")]
            walks = [q[(direction, "walk", i)] for i in range(4)]
            sequence = [idle, breath_frame(idle), walks[0], walks[1], walks[2], walks[3], blink_frame(idle)]
            for frame_idx, sprite in enumerate(sequence):
                put(sprite, direction * 7 + frame_idx, row)
            # Rows 20..29 cols 0..15: Expressions (direction * 4 + expr)
            for expr in range(4):
                put(expression_frame(idle, expr), direction * 4 + expr, 20 + row)

        # Rows 20..29 cols 16..27: Combat / Slapstick / Gadget poses
        for c_idx in range(12):
            put(q[("combat", c_idx)], 16 + c_idx, 20 + row)

        # Rows 10..19: Seated loops (exact SEAT_COLS layout as characters.png)
        fh0, fh1 = head_rows(front_idle, standing_height)
        skin = dominant_color(front_idle, (fx0 + 6, fh0 + (fh1 - fh0) // 2, fx1 - 6, fh1), (241, 194, 155))

        back = q[(0, "seat")]
        bx0, _, bx1, _ = opaque_bbox(back)
        bh0, bh1 = head_rows(back, standing_height)
        sleeve = dominant_color(back, (bx0, bh1 + 2, bx1, min(CHAR_H, bh1 + 10)), (60, 74, 112))
        for col, sprite in enumerate(seated_loop(back, standing_height, sleeve, skin, face=False)):
            put(sprite, SEAT_COLS[0] + col, 10 + row)
        back_hip = seat_hip(back)
        for i, t in enumerate((0.34, 0.68)):
            put(crouch(q[(0, "idle")], back_hip, t), SEAT_COLS[0] + 8 + i, 10 + row)

        front = q[(2, "seat")]
        ffx0, _, ffx1, _ = opaque_bbox(front)
        fsh0, fsh1 = head_rows(front, standing_height)
        front_sleeve = dominant_color(front, (ffx0, fsh1 + 2, ffx1, min(CHAR_H, fsh1 + 10)), sleeve)
        for col, sprite in enumerate(seated_loop(front, standing_height, front_sleeve, skin, face=True)):
            put(sprite, SEAT_COLS[2] + col, 10 + row)
        front_hip = seat_hip(front)
        for i, t in enumerate((0.34, 0.68)):
            put(crouch(front_idle, front_hip, t), SEAT_COLS[2] + 8 + i, 10 + row)

        for direction in (1, 3):
            side = q[(direction, "seat")]
            put(side, SEAT_COLS[direction], 10 + row)
            put(breath_frame(side), SEAT_COLS[direction] + 1, 10 + row)
            side_hip = seat_hip(side)
            for i, t in enumerate((0.34, 0.68)):
                put(crouch(q[(direction, "idle")], side_hip, t), SEAT_COLS[direction] + 2 + i, 10 + row)

        char_meta.append({
            "row": row,
            "slug": slug,
            "name": display_name,
            "targetHeight": target_h,
            "actualStandingHeight": standing_height,
            "feetY": fy1 - 1,
            "idleBounds": {"x": fx0, "y": fy0, "w": fx1 - fx0, "h": standing_height},
        })

    return sheet, char_meta


# ---------- VFX ----------

def pack_act1_vfx(src: str, extras: list[Image.Image]) -> Image.Image:
    """Pack act1-vfx.png (256x128, 8x4 grid of 32x32) per Section 4.3 D."""
    keyed = key_image(load_rgb(os.path.join(src, "act1-vfx-sheet.jpg")))
    grid = slice_even_grid(keyed, cols=8, rows=4, pad=-0.02)
    sheet = Image.new("RGBA", (8 * TILE, 4 * TILE), (0, 0, 0, 0))
    # Use a shared scale for each 4-frame sequence so badges/puffs/stars don't pop in size
    sequences = [
        [(0, 0), (0, 1), (0, 2), (0, 3)],
        [(0, 4), (0, 5), (0, 6), (0, 7)],
        [(1, 0), (1, 1), (1, 2), (1, 3)],
        [(1, 4), (1, 5), (1, 6), (1, 7)],
        [(2, 0), (2, 1)],
        [(2, 2), (2, 3)],
        [(2, 4), (2, 5)],
        [(2, 6), (2, 7)],
        [(3, 0), (3, 1), (3, 2), (3, 3)],
        [(3, 4), (3, 5), (3, 6), (3, 7)],
    ]
    for seq in sequences:
        crops = [crop_opaque(grid[r][c]) or grid[r][c] for r, c in seq]
        max_dim = max(max(im.size[0], im.size[1]) for im in crops)
        seq_scale = (TILE - 2) / max(1, max_dim)
        for (r, c), crop in zip(seq, crops):
            sw, sh = crop.size
            nw = max(1, min(TILE - 2, int(round(sw * seq_scale))))
            nh = max(1, min(TILE - 2, int(round(sh * seq_scale))))
            resized = resize_rgba(crop, (nw, nh))
            cell = Image.new("RGBA", (TILE, TILE), (0, 0, 0, 0))
            cell.paste(resized, ((TILE - nw) // 2, (TILE - nh) // 2), resized)
            extras.append(cell)
            sheet.paste(cell, (c * TILE, r * TILE), cell)
    return sheet


# ---------- UI ----------

def pack_act1_ui(src: str, extras: list[Image.Image]) -> tuple[Image.Image, list[dict[str, Any]]]:
    """Pack act1-ui.png (256x128) per Section 4.3 E."""
    rows = segment_sheet(key_image(load_rgb(os.path.join(src, "act1-ui-sheet.jpg"))), min_h=20)
    if len(rows) < 3 or len(rows[0]) < 8 or len(rows[1]) < 8 or len(rows[2]) < 6:
        raise RuntimeError(f"act1-ui-sheet unexpected layout: {[len(r) for r in rows]}")

    sheet = Image.new("RGBA", (256, 128), (0, 0, 0, 0))
    regions: list[dict[str, Any]] = []

    def place(name: str, sprite: Image.Image, x: int, y: int, w: int, h: int, stretch: bool = False, outline: bool = False) -> None:
        if stretch:
            fitted = resize_rgba(crop_opaque(sprite) or sprite, (w, h))
        else:
            fitted = fit_sprite(sprite, w, h, bottom=False, margin=1 if outline else 0)
        if outline:
            fitted = outline_sprite(fitted)
        extras.append(fitted)
        sheet.paste(fitted, (x, y), fitted)
        regions.append({"name": name, "x": x, "y": y, "w": w, "h": h})

    # Row 0 (y=0..16): 16 crisp 16x16 icons
    icon16_row0 = [
        ("skill_academics", rows[0][0]),
        ("skill_combat", rows[0][1]),
        ("skill_stealth", rows[0][2]),
        ("skill_investigation", rows[0][3]),
        ("skill_charm", rows[0][4]),
        ("suspicion_eye_calm", rows[0][5]),
        ("suspicion_eye_alert", rows[0][6]),
        ("mayors_star_badge", rows[0][7]),
        ("pin_red", rows[1][0]),
        ("pin_gold", rows[1][1]),
        ("red_string_knot", rows[1][2]),
        ("dorm_grid_valid", rows[1][3]),
        ("dorm_rotate", rows[1][4]),
        ("dorm_locked", rows[1][5]),
        ("dorm_remove", rows[1][6]),
        ("red_chalk_emblem", rows[1][7]),
    ]
    for i, (name, sprite) in enumerate(icon16_row0):
        place(name, sprite, i * 16, 0, 16, 16, outline=False)

    # Row 1 (y=16..48): 8 crisp 32x32 larger badges/emblems for Case Board & HUD headers
    icon32_row1 = [
        ("mayors_star_badge_lg", rows[0][7]),
        ("magnifying_glass_lg", rows[0][3]),
        ("pin_red_lg", rows[1][0]),
        ("pin_gold_lg", rows[1][1]),
        ("suspicion_eye_calm_lg", rows[0][5]),
        ("suspicion_eye_alert_lg", rows[0][6]),
        ("red_chalk_emblem_lg", rows[1][7]),
        ("red_string_knot_lg", rows[1][2]),
    ]
    for i, (name, sprite) in enumerate(icon32_row1):
        place(name, sprite, i * 32, 16, 32, 32, outline=True)

    # Row 2 (y=48..128): Case Board frames, cork swatch, meter bars, zone ribbon
    place("polaroid_frame", rows[2][0], 0, 48, 48, 64, outline=True)
    place("clue_card", rows[2][1], 48, 48, 48, 64, outline=True)
    cork = seamless_tile(resize_rgba(inner_crop(rows[2][2], 0.04), (48, 48)))
    extras.append(cork)
    sheet.paste(cork, (96, 48), cork)
    regions.append({"name": "corkboard_swatch", "x": 96, "y": 48, "w": 48, "h": 48})

    place("suspicion_meter_bar", rows[2][3], 144, 48, 112, 24, stretch=True)
    place("friendship_meter_bar", rows[2][4], 144, 72, 112, 24, stretch=True)
    place("zone_ribbon_banner", rows[2][5], 144, 96, 112, 32, stretch=True)

    return sheet, regions


# ---------- Title ----------

def pack_act1_title(src: str) -> Image.Image:
    raw = load_rgb(os.path.join(src, "act1-title-raw.jpg"))
    # Crop 16:9 -> 5:3 (1200x720 -> 800x480) preserving clocktower tip & leaning mop
    rw, rh = raw.size  # 1280x720
    target_w = int(round(rh * (800 / 480)))  # 1200
    dx = (rw - target_w) // 2
    cropped = raw.crop((dx, 0, dx + target_w, rh))
    out = cropped.resize((800, 480), Image.Resampling.BOX).convert("RGBA")
    # Convert the double-headed chalk mark at bottom-center (x~380..452, y~415..438)
    # into a single right-pointing red chalk arrow pointing cleanly toward Uncle Lou's mop.
    patch = out.crop((376, 392, 412, 414))
    out.paste(patch, (376, 416))
    # Draw crisp chalk shaft connecting cleanly into the right-pointing red arrowhead
    px = out.load()
    for x in range(390, 416):
        px[x, 425] = (242, 224, 196, 255)
        px[x, 426] = (200, 62, 59, 255)
        px[x, 427] = (176, 48, 44, 255)
        px[x, 428] = (242, 224, 196, 255)
    return out


# ---------- Metadata & Manifest ----------

def write_manifest_files(
    out_dir: str,
    prop_meta: list[dict[str, Any]],
    char_meta: list[dict[str, Any]],
    ui_regions: list[dict[str, Any]],
    facing_meta: list[dict[str, Any]],
) -> None:
    bounds = {
        "tileSize": TILE,
        "characterCell": {"width": CHAR_W, "height": CHAR_H, "feetAnchorY": CHAR_H - FEET_MARGIN},
        "atlases": {
            "act1-tiles.png": {"width": 512, "height": 256, "cols": 16, "rows": 8},
            "act1-props.png": {"width": 512, "height": 384},
            "act1-prop-facings.png": {"width": FACINGS_SIZE[0], "height": FACINGS_SIZE[1]},
            "act1-characters.png": {"width": 896, "height": 1920, "cols": 28, "rows": 30},
            "act1-vfx.png": {"width": 256, "height": 128, "cols": 8, "rows": 4},
            "act1-ui.png": {"width": 256, "height": 128},
            "title-act1.png": {"width": 800, "height": 480},
        },
        "characters": char_meta,
        "characterCombatColumns": {
            "expressions": {"startCol": 0, "count": 16, "note": "direction*4 + expr (rows 20..29)"},
            "attack_east": 16,
            "attack_west": 17,
            "guard_south": 18,
            "guard_alt": 19,
            "dash_east": 20,
            "dash_west": 21,
            "knockback_a": 22,
            "knockback_b": 23,
            "emote_signature": 24,
            "emote_friendly": 25,
            "attack_recovery_east": 26,
            "attack_recovery_west": 27,
        },
        "props": prop_meta,
        "propFacings": facing_meta,
        "uiRegions": ui_regions,
    }
    with open(os.path.join(out_dir, "act1-art-bounds.json"), "w", encoding="utf-8") as fh:
        json.dump(bounds, fh, indent=2)
        fh.write("\n")

    lines = [
        "# School Rush — Act 1 HD Art Manifest",
        "",
        "Bespoke 32px HD pixel-art atlases for Willow Creek Boarding High (Act 1).",
        "Generated fresh at native resolution with shared warm cozy palette and 1px `#2A1810` outline.",
        "",
        "## Atlases",
        "",
        "| File | Dimensions | Grid / Layout |",
        "| --- | --- | --- |",
        "| `act1-tiles.png` | `512 x 256` | `16 x 8` grid of `32 x 32` tiles (Section 4.3 A) |",
        "| `act1-props.png` | `512 x 384` | 19 props packed on 16px grid (Section 4.3 B) |",
        f"| `act1-prop-facings.png` | `{FACINGS_SIZE[0]} x {FACINGS_SIZE[1]}` | {len(facing_meta)} straight front, back and side views; west views are the east views flipped |",
        "| `act1-characters.png` | `896 x 1920` | `28 x 30` grid of `32 x 64` cells (10 walk rows, 10 seated rows, 10 expression+combat rows) |",
        "| `act1-vfx.png` | `256 x 128` | `8 x 4` grid of `32 x 32` combat, stealth & fairground VFX |",
        "| `act1-ui.png` | `256 x 128` | Case Board pushpins, polaroid, clue card, 5 skill icons, suspicion eye, dorm grid icons |",
        "| `title-act1.png` | `800 x 480` | Willow Creek Boarding High golden-hour exterior |",
        "",
        "## Cast Rows (`act1-characters.png`)",
        "",
        "- Rows `0..9`: Walk cycles (`N=0, E=1, S=2, W=3` x 7 frames: `idle, breath, walk0, walk1, walk2, walk3, blink`).",
        "- Rows `10..19`: Seated loops (`N` cols `0..9`, `S` cols `10..19`, `E` cols `20..23`, `W` cols `24..27`).",
        "- Rows `20..29`: Expressions (`cols 0..15`, `dir*4 + expr`) + Combat/Slapstick/Gadget poses (`cols 16..27`).",
        "",
        "| Row | Slug | Character | Standing Height | Feet Y |",
        "| ---: | --- | --- | ---: | ---: |",
    ]
    for c in char_meta:
        lines.append(f"| `{c['row']}` | `{c['slug']}` | {c['name']} | `{c['actualStandingHeight']}px` | `{c['feetY']}` |")

    lines.extend([
        "",
        "## UI Regions (`act1-ui.png`)",
        "",
        "| Region | x | y | w | h |",
        "| --- | ---: | ---: | ---: | ---: |",
    ])
    for r in ui_regions:
        lines.append(f"| `{r['name']}` | {r['x']} | {r['y']} | {r['w']} | {r['h']} |")
    lines.extend([
        "",
        "## Prop Facings (`act1-prop-facings.png`)",
        "",
        "Used by `PropCatalog` in `SchoolRush.Core`. `_s` is the front, `_n` the back, `_e` the side facing east.",
        "",
        "| View | x | y | w | h |",
        "| --- | ---: | ---: | ---: | ---: |",
    ])
    for m in facing_meta:
        r = m["rect"]
        lines.append(f"| `{m['key']}` | {r['x']} | {r['y']} | {r['w']} | {r['h']} |")
    lines.append("")

    with open(os.path.join(out_dir, "act1-art-manifest.md"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(lines))


# ---------- Contact Sheets ----------

def checker_bg(w: int, h: int, cell: int = 16, c1=(46, 40, 48, 255), c2=(58, 50, 60, 255)) -> Image.Image:
    im = Image.new("RGBA", (w, h), c1)
    draw = ImageDraw.Draw(im)
    for y in range(0, h, cell):
        for x in range(0, w, cell):
            if ((x // cell) + (y // cell)) % 2 == 1:
                draw.rectangle([x, y, x + cell - 1, y + cell - 1], fill=c2)
    return im


def build_contact_sheets(
    media_dir: str,
    characters: Image.Image,
    tiles: Image.Image,
    props: Image.Image,
    vfx: Image.Image,
    ui: Image.Image,
    title: Image.Image,
) -> None:
    os.makedirs(media_dir, exist_ok=True)
    font = ImageFont.load_default()

    # 1. Cast lineup + walk strides + seated + combat poses (3x integer zoom)
    # Show 12 key frames per character across all 10 characters:
    # S_idle, S_walk0, S_walk2, W_idle, W_walk0, W_walk2, N_idle, N_walk0, S_seat, W_seat, Attack, Guard, Dash, Knockback
    cols_spec = [
        ("S-Idle", 2 * 7 + 0, 0),
        ("S-W0", 2 * 7 + 2, 0),
        ("S-W2", 2 * 7 + 4, 0),
        ("W-Idle", 3 * 7 + 0, 0),
        ("W-W0", 3 * 7 + 2, 0),
        ("W-W2", 3 * 7 + 4, 0),
        ("N-Idle", 0 * 7 + 0, 0),
        ("N-W0", 0 * 7 + 2, 0),
        ("S-Seat", 10, 10),
        ("W-Seat", 24, 10),
        ("Attack", 16, 20),
        ("Guard", 18, 20),
        ("Dash", 20, 20),
        ("Bonk", 22, 20),
    ]
    scale = 2
    cw, ch = CHAR_W * scale, CHAR_H * scale
    label_w = 136
    header_h = 28
    pad = 4
    w_cast = label_w + len(cols_spec) * (cw + pad) + 12
    h_cast = header_h + 10 * (ch + pad) + 12
    cast_img = checker_bg(w_cast, h_cast, cell=16, c1=(40, 34, 42, 255), c2=(48, 42, 50, 255))
    draw = ImageDraw.Draw(cast_img)
    draw.rectangle([0, 0, w_cast, header_h - 1], fill=(30, 22, 20, 255))
    for i, (lbl, _, _) in enumerate(cols_spec):
        draw.text((label_w + i * (cw + pad) + 6, 8), lbl, fill=(255, 240, 204, 255), font=font)

    for r, (slug, name, _, _) in enumerate(ACT1_CAST):
        y = header_h + r * (ch + pad) + 4
        draw.rectangle([4, y, label_w - 6, y + ch - 1], fill=(32, 24, 22, 230))
        draw.text((10, y + 48), f"{r}: {name}", fill=(255, 246, 228, 255), font=font)
        # Draw subtle feet-anchor reference line at y + 62*scale
        feet_line_y = y + (CHAR_H - FEET_MARGIN) * scale
        draw.line([(label_w, feet_line_y), (w_cast - 8, feet_line_y)], fill=(232, 184, 84, 90))
        for i, (_, col_idx, row_off) in enumerate(cols_spec):
            x = label_w + i * (cw + pad)
            cell = characters.crop((col_idx * CHAR_W, (row_off + r) * CHAR_H, (col_idx + 1) * CHAR_W, (row_off + r + 1) * CHAR_H))
            big = cell.resize((cw, ch), Image.Resampling.NEAREST)
            cast_img.alpha_composite(big, (x, y))
    cast_img.save(os.path.join(media_dir, "contact-cast-lineup.png"))

    # 2. Zone tiles + 2x2 seamless strips + all 19 props (2x integer zoom)
    t_scale = 2
    tiles_crop = tiles.crop((0, 0, 512, 96)).resize((512 * t_scale, 96 * t_scale), Image.Resampling.NEAREST)
    props_crop = props.crop((0, 0, 480, 264)).resize((480 * t_scale, 264 * t_scale), Image.Resampling.NEAREST)

    # Build 2x2 tiled swatch strip for the 6 main walkable ground types
    ground_swatches = [
        ("Dorm", (1, 0)),
        ("Grass", (4, 0)),
        ("Leaves", (6, 0)),
        ("Cobble", (8, 0)),
        ("Roof", (12, 0)),
        ("Boiler", (0, 1)),
        ("Fair", (4, 2)),
    ]
    sw_h = 64 * t_scale + 24
    w_tp = max(tiles_crop.width, props_crop.width) + 32
    h_tp = 36 + tiles_crop.height + 32 + sw_h + 36 + props_crop.height + 24
    tp = checker_bg(w_tp, h_tp, cell=16, c1=(36, 32, 38, 255), c2=(46, 40, 48, 255))
    td = ImageDraw.Draw(tp)
    y = 12
    td.text((16, y), "ACT 1 TILESET (act1-tiles.png rows 0-2 @ 2x)", fill=(255, 240, 204, 255), font=font)
    y += 20
    tp.alpha_composite(tiles_crop, (16, y))
    y += tiles_crop.height + 16
    td.text((16, y), "2x2 SEAMLESS TILING CHECK", fill=(255, 240, 204, 255), font=font)
    y += 18
    for idx, (lbl, (tc, tr)) in enumerate(ground_swatches):
        sx = 16 + idx * (64 * t_scale + 16)
        tile_im = tiles.crop((tc * TILE, tr * TILE, (tc + 1) * TILE, (tr + 1) * TILE))
        block = Image.new("RGBA", (TILE * 2, TILE * 2))
        for by in range(2):
            for bx in range(2):
                block.paste(tile_im, (bx * TILE, by * TILE))
        tp.alpha_composite(block.resize((TILE * 2 * t_scale, TILE * 2 * t_scale), Image.Resampling.NEAREST), (sx, y))
        td.text((sx, y + TILE * 2 * t_scale + 4), lbl, fill=(246, 209, 154, 255), font=font)
    y += sw_h + 12
    td.text((16, y), "ACT 1 PROPS (act1-props.png - all 19 props @ 2x)", fill=(255, 240, 204, 255), font=font)
    y += 20
    tp.alpha_composite(props_crop, (16, y))
    tp.save(os.path.join(media_dir, "contact-tiles-props.png"))

    # 3. Combat VFX + UI sheet at crisp 3x integer zoom
    v_scale = 3
    vfx_big = vfx.resize((vfx.width * v_scale, vfx.height * v_scale), Image.Resampling.NEAREST)
    ui_big = ui.resize((ui.width * v_scale, ui.height * v_scale), Image.Resampling.NEAREST)
    w_vu = max(vfx_big.width, ui_big.width) + 32
    h_vu = 36 + vfx_big.height + 36 + ui_big.height + 24
    vu = checker_bg(w_vu, h_vu, cell=16, c1=(38, 32, 40, 255), c2=(50, 44, 52, 255))
    vd = ImageDraw.Draw(vu)
    vd.text((16, 12), "ACT 1 COMBAT & EVENT VFX (act1-vfx.png 8x4 @ 3x)", fill=(255, 240, 204, 255), font=font)
    vu.alpha_composite(vfx_big, (16, 32))
    y_ui = 32 + vfx_big.height + 20
    vd.text((16, y_ui), "ACT 1 CASE BOARD & HUD UI (act1-ui.png @ 3x)", fill=(255, 240, 204, 255), font=font)
    vu.alpha_composite(ui_big, (16, y_ui + 20))
    vu.save(os.path.join(media_dir, "contact-vfx-ui.png"))

    # 4. Title screen preview
    title.save(os.path.join(media_dir, "preview-title-act1.png"))


def main() -> None:
    parser = argparse.ArgumentParser()
    parser.add_argument("--src", default=DEFAULT_SRC)
    parser.add_argument("--out", default=OUT)
    parser.add_argument("--media", default=DEFAULT_MEDIA)
    parser.add_argument("--pack", default=DEFAULT_PACK)
    args = parser.parse_args()

    os.makedirs(args.out, exist_ok=True)
    os.makedirs(args.media, exist_ok=True)
    os.makedirs(args.pack, exist_ok=True)

    extras: list[Image.Image] = []
    prepared, char_extras = prepare_act1_characters(args.src)
    extras.extend(char_extras)

    tiles = pack_act1_tiles(args.src, extras)
    props, prop_meta = pack_act1_props(args.src, extras)
    vfx = pack_act1_vfx(args.src, extras)
    ui, ui_regions = pack_act1_ui(args.src, extras)
    facings, facing_meta = pack_act1_prop_facings(args.src)
    title = pack_act1_title(args.src)
    extras.append(title)

    # Single unified warm cozy palette across all Act 1 atlases
    palette = collect_palette(extras, colors=192)
    characters, char_meta = finish_act1_characters(prepared, palette)
    tiles_q = quantize_rgba(tiles, palette)
    props_q = quantize_rgba(props, palette)
    vfx_q = quantize_rgba(vfx, palette)
    ui_q = quantize_rgba(ui, palette)
    # Keep title vibrant and cohesive in the same palette family (224 colors preserves golden-hour gradient)
    title_palette = collect_palette([title] + extras[:20], colors=224)
    title_q = quantize_rgba(title, title_palette)

    outputs = {
        "act1-tiles.png": tiles_q,
        "act1-props.png": props_q,
        "act1-prop-facings.png": quantize_rgba(facings, palette),
        "act1-characters.png": characters,
        "act1-vfx.png": vfx_q,
        "act1-ui.png": ui_q,
        "title-act1.png": title_q,
    }
    for fname, im in outputs.items():
        im.save(os.path.join(args.out, fname))
        im.save(os.path.join(args.pack, fname))

    write_manifest_files(args.out, prop_meta, char_meta, ui_regions, facing_meta)
    for extra_doc in ("act1-art-bounds.json", "act1-art-manifest.md"):
        with open(os.path.join(args.out, extra_doc), "rb") as rf, open(os.path.join(args.pack, extra_doc), "wb") as wf:
            wf.write(rf.read())

    build_contact_sheets(args.media, characters, tiles_q, props_q, vfx_q, ui_q, title_q)

    print("Packed Act 1 atlases into:", args.out)
    for fname, im in outputs.items():
        print(f"  {fname:22s} {im.size[0]}x{im.size[1]}")
    print("Character standing heights & feet anchors:")
    for c in char_meta:
        print(f"  row {c['row']}: {c['name']:20s} h={c['actualStandingHeight']}px feetY={c['feetY']}")


if __name__ == "__main__":
    main()
