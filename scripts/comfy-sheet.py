"""Contact sheet of one run: every seed at 768 px, and again at its in-game height (226 px).

  python scripts/comfy-sheet.py <run folder>

Reads results.jsonl and images/ in the folder and writes sheet.png next to them.
Normally called by scripts/comfy.mjs.
"""
import json
import pathlib
import sys

from PIL import Image, ImageDraw, ImageFont

FONT = "C:/Windows/Fonts/meiryo.ttc"
BACKGROUND, TEXT = (150, 150, 150), (20, 20, 20)
GAP = 16
CAPTION_SIZE = 26
BANDS = (("高さ 768 px", 768, 22), ("ゲームの中の高さ 226 px", 226, 14))


def pick_image(names):
    """The cut-out if there is one, else the raw picture; a workflow may use neither suffix."""
    for mark in ("_cut", "_raw", ""):
        for name in names:
            if mark in name:
                return name
    return None


def read_items(folder):
    items = []
    for line in (folder / "results.jsonl").read_text(encoding="utf-8").splitlines():
        row = json.loads(line)
        # Pictures may have been deleted by hand before the sheet is rebuilt.
        name = pick_image([n for n in row["images"] if (folder / "images" / n).is_file()])
        if row["status"] != "success" or name is None:
            continue
        seconds = "" if row["seconds"] is None else f"（{row['seconds']:.1f} 秒）"
        items.append((f"種 {row['seed']}{seconds}", folder / "images" / name))
    return items


def flatten(path, height):
    with Image.open(path) as source:
        picture = source.convert("RGBA")
    width = max(1, round(picture.width * height / picture.height))
    picture = picture.resize((width, height), Image.Resampling.LANCZOS)
    base = Image.new("RGBA", picture.size, BACKGROUND + (255,))
    base.alpha_composite(picture)
    return base.convert("RGB")


def draw_band(items, caption, height, title_size):
    title_font = ImageFont.truetype(FONT, title_size)
    cells = []
    for title, path in items:
        picture = flatten(path, height)
        cells.append((title, picture, max(picture.width, round(title_font.getlength(title)))))
    top = CAPTION_SIZE * 2 + title_size * 2
    width = GAP + sum(cell_width + GAP for _, _, cell_width in cells)
    caption_font = ImageFont.truetype(FONT, CAPTION_SIZE)
    width = max(width, GAP * 2 + round(caption_font.getlength(caption)))
    band = Image.new("RGB", (width, top + height + GAP), BACKGROUND)
    draw = ImageDraw.Draw(band)
    draw.text((GAP, CAPTION_SIZE // 4), caption, fill=TEXT, font=caption_font)
    x = GAP
    for title, picture, cell_width in cells:
        draw.text((x, CAPTION_SIZE * 2), title, fill=TEXT, font=title_font)
        band.paste(picture, (x + (cell_width - picture.width) // 2, top))
        x += cell_width + GAP
    return band


def main():
    if len(sys.argv) != 2:
        sys.exit("使い方: python scripts/comfy-sheet.py <結果のフォルダ>")
    folder = pathlib.Path(sys.argv[1])
    if not (folder / "results.jsonl").is_file():
        sys.exit(f"記録（results.jsonl）がありません: {folder}")
    items = read_items(folder)
    if not items:
        sys.exit(f"並べられる絵がありません: {folder}")
    bands = [draw_band(items, *band) for band in BANDS]
    result = Image.new("RGB", (max(b.width for b in bands), sum(b.height for b in bands)), BACKGROUND)
    y = 0
    for band in bands:
        result.paste(band, (0, y))
        y += band.height
    result.save(folder / "sheet.png")


if __name__ == "__main__":
    main()
