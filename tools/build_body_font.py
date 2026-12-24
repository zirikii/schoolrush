"""Rasterize the HUD body font (JetBrains Mono Bold, SIL OFL 1.1) at every
pixel size the window scales can ask for, with antialiasing off so each size
is native-resolution pixel text rather than a resampled bitmap.

Writes src/SchoolRush/Content/body-font.png and body-font.json.
"""
import json
import os

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "src", "SchoolRush", "Content")
TTF = "/usr/share/fonts/truetype/jetbrains-mono/JetBrainsMono-Bold.ttf"
SIZES = range(8, 25)
GLYPHS = [chr(c) for c in range(32, 128)]
PAD = 1


def main():
    rows = []
    for px in SIZES:
        font = ImageFont.truetype(TTF, px)
        ascent, descent = font.getmetrics()
        advance = max(1, round(font.getlength("M")))
        cell_w = advance + PAD * 2
        cell_h = ascent + descent + PAD * 2
        strip = Image.new("RGBA", (cell_w * len(GLYPHS), cell_h), (0, 0, 0, 0))
        draw = ImageDraw.Draw(strip)
        draw.fontmode = "1"
        for i, ch in enumerate(GLYPHS):
            draw.text((i * cell_w + PAD, PAD), ch, font=font, fill=(255, 255, 255, 255))
        rows.append((px, strip, advance, cell_w, cell_h, ascent + PAD))

    width = max(strip.width for _, strip, *_ in rows)
    height = sum(strip.height for _, strip, *_ in rows)
    atlas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    meta = []
    y = 0
    for px, strip, advance, cell_w, cell_h, baseline in rows:
        atlas.alpha_composite(strip, (0, y))
        meta.append({"px": px, "y": y, "advance": advance, "cellW": cell_w, "cellH": cell_h,
                     "baseline": baseline, "pad": PAD})
        y += strip.height

    atlas.save(os.path.join(OUT, "body-font.png"))
    with open(os.path.join(OUT, "body-font.json"), "w") as f:
        json.dump({"first": 32, "count": len(GLYPHS), "sizes": meta}, f, indent=1)
    print(f"body-font.png {width}x{height}, sizes {SIZES.start}-{SIZES.stop - 1}")


if __name__ == "__main__":
    main()
