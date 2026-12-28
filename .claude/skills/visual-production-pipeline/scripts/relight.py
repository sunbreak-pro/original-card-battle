"""Tone down glossy highlights and add soft shadows to a cut-out sprite. No image generation, same result every run.

Usage:
  python relight.py <raw.png> <alpha.png> <out.png> --config <enemy.json>

raw.png    opaque picture on its flat background
alpha.png  RGBA picture of the same size; only its alpha is used
enemy.json per-enemy settings; this script reads the "relight" block:
  level       "weak" or "mid"
  shift_down  rows to move the figure down so that the feet reach the canvas bottom (default 0)
  shadows     [{"part": str, "polygon": [[x, y], ...], "blur": px, "weight": 0-1}, ...]
              polygon points are pixels of raw.png, before shift_down
"""

from __future__ import annotations

import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

LUMA = np.array([0.299, 0.587, 0.114])

# knee: brightness where compression starts / ratio: share kept above it
# mid: max darkening of broad lit planes / shade: max darkening inside the shadow shapes
LEVELS = {
    "weak": {"knee": 0.52, "ratio": 0.50, "mid": 0.08, "shade": 0.28},
    "mid": {"knee": 0.44, "ratio": 0.38, "mid": 0.13, "shade": 0.30},
}

# Shadows lean slightly cool: red drops most, blue rises a little.
COOL = np.array([0.10, 0.05, -0.06])


def blur(x: np.ndarray, radius: float) -> np.ndarray:
    img = Image.fromarray((np.clip(x, 0, 1) * 255).astype("uint8"))
    return np.array(img.filter(ImageFilter.GaussianBlur(radius))) / 255.0


def shadow_map(shapes: list[dict], size: tuple[int, int]) -> np.ndarray:
    out = np.zeros((size[1], size[0]))
    for s in shapes:
        mask = Image.new("L", size, 0)
        ImageDraw.Draw(mask).polygon([tuple(p) for p in s["polygon"]], fill=255)
        out = np.maximum(out, blur(np.array(mask) / 255.0, s["blur"]) * s["weight"])
    return out


def relight(rgb: np.ndarray, alpha: np.ndarray, shadow: np.ndarray, level: str) -> np.ndarray:
    p = LEVELS[level]
    luma = rgb @ LUMA
    tone = np.where(luma > p["knee"], p["knee"] + (luma - p["knee"]) * p["ratio"], luma)
    # The broad brightness ignores the background, so the outline does not darken or glow.
    broad = blur(luma * alpha, 10) / np.maximum(blur(alpha, 10), 0.05)
    tone = tone * (1 - p["mid"] * np.clip((broad - 0.38) / 0.3, 0, 1))
    tone = tone * (1 - p["shade"] * shadow)
    safe = np.maximum(luma, 1e-3)
    drop = np.clip((luma - tone) / safe, 0, 1)[..., None]
    return np.clip(rgb * (tone / safe)[..., None] * (1 - drop * COOL), 0, 1)


def move_down(rgba: np.ndarray, rows: int) -> np.ndarray:
    if rows and rgba[-rows:, :, 3].any():
        raise SystemExit(f"shift_down {rows} would cut off the figure")
    out = np.zeros_like(rgba)
    out[rows:] = rgba[: rgba.shape[0] - rows]
    return out


def main() -> None:
    ap = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    for name in ("raw", "alpha", "out"):
        ap.add_argument(name, type=Path)
    ap.add_argument("--config", type=Path, required=True)
    a = ap.parse_args()

    cfg = json.loads(a.config.read_text(encoding="utf-8"))["relight"]
    src = Image.open(a.raw).convert("RGB")
    cut = Image.open(a.alpha).convert("RGBA")
    if src.size != cut.size:
        ap.error(f"raw is {src.size}, alpha is {cut.size}")

    alpha = np.array(cut)[..., 3]
    shadow = shadow_map(cfg["shadows"], src.size)
    rgb = relight(np.array(src) / 255.0, alpha / 255.0, shadow, cfg["level"])
    out = np.dstack([(rgb * 255).round().astype("uint8"), alpha])
    out = move_down(out, cfg.get("shift_down", 0))
    # Hidden colours under full transparency would bleed when the sprite is scaled.
    out[out[..., 3] == 0] = 0
    Image.fromarray(out).save(a.out)


if __name__ == "__main__":
    main()
