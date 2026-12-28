"""Turn glossy AI shading into matte, opaque paint. No image generation, same result every run.

The alpha channel is never changed, so size, position and outline stay the same.

Usage:
  python matte_paint.py <in.png> <out.png> --config <enemy.json> --pose <pose>

enemy.json per-enemy settings; this script reads paint.<pose>:
  level    "weak", "mid" or "strong"
  protect  boxes [x0, y0, x1, y1] in pixels of in.png that stay close to the original, such as the eye

A 1664x1536 sprite takes a few minutes with "strong"; the brush-plane filter is plain numpy.
"""

from __future__ import annotations

import argparse
import json
from pathlib import Path
from typing import NamedTuple

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

LUMA = np.array([0.299, 0.587, 0.114], np.float32)


class Level(NamedTuple):
    speck_radius: int  # opening radius that finds bright specks
    speck_cut: float  # how much brighter than its surroundings a speck is
    sheen_kept: float  # share of the metal glow that stays
    plane_radius: float  # size of the painted planes
    steps: int  # number of value steps; 0 turns them off
    step_mix: float  # how far values are pulled to the steps
    brush: float  # brush grain strength
    line_return: float  # share of the dark lines put back after the planes


LEVELS = {
    "weak": Level(6, 0.05, 0.55, 2.5, 0, 0.0, 0.0, 0.6),
    "mid": Level(6, 0.04, 0.38, 3.6, 10, 0.45, 0.012, 0.6),
    "strong": Level(7, 0.035, 0.28, 5.2, 8, 0.65, 0.02, 0.5),
}

# Longer bright shapes are buckles, rims and cords, not specks.
SPECK_MAX_SIDE = 11
# Metal keeps at least this much room before its glow counts as too bright.
METAL_BASE_MAX = 0.36
# Lift for the darks only, so that the figure does not sink into dark stages.
DARK_LIFT = 0.035
PROTECT_SHARE = 0.8
MARGIN = 20


def gauss(x: np.ndarray, sigma: float) -> np.ndarray:
    return ndi.gaussian_filter(x, sigma, mode="nearest")


def disk(r: int) -> np.ndarray:
    y, x = np.mgrid[-r : r + 1, -r : r + 1]
    return x * x + y * y <= r * r


def scale_to(rgb: np.ndarray, target: np.ndarray, luma: np.ndarray) -> np.ndarray:
    return rgb * (target / np.maximum(luma, 1e-3))[..., None]


def flow(luma: np.ndarray, sigma: float = 3.0) -> tuple[np.ndarray, np.ndarray]:
    """Direction along the forms, and how clear that direction is (0-1)."""
    gx, gy = ndi.sobel(luma, 1), ndi.sobel(luma, 0)
    e, f, g = gauss(gx * gx, sigma), gauss(gx * gy, sigma), gauss(gy * gy, sigma)
    d = np.sqrt((e - g) ** 2 + 4 * f * f)
    clear = np.where(e + g > 1e-9, d / (e + g + 1e-9), 0)
    return 0.5 * np.arctan2(2 * f, e - g) + np.pi / 2, clear


def paint_planes(rgb: np.ndarray, radius: float, sharpness: float = 8.0) -> np.ndarray:
    """Anisotropic Kuwahara filter (Kyprianidis 2009) with 8 soft sectors."""
    luma = rgb @ LUMA
    phi, clear = (v.astype(np.float32) for v in flow(luma))
    long, short = radius * (1 + clear) ** 0.8, radius / (1 + clear) ** 0.8
    co, si = np.cos(phi), np.sin(phi)
    reach = int(np.ceil(radius * 1.75))
    h, w = luma.shape
    weight = np.zeros((8, h, w), np.float32)
    mean = np.zeros((8, h, w, 3), np.float32)
    square = np.zeros_like(weight)
    padded = np.pad(rgb, ((reach, reach), (reach, reach), (0, 0)), "edge")

    for dy in range(-reach, reach + 1):
        for dx in range(-reach, reach + 1):
            u, v = (dx * co + dy * si) / long, (-dx * si + dy * co) / short
            dist = u * u + v * v
            inside = dist <= 1
            if not inside.any():
                continue
            px = padded[reach + dy : reach + dy + h, reach + dx : reach + dx + w]
            fall = np.exp(-2 * dist) * inside
            px_luma = px @ LUMA
            sector = np.arctan2(v, u) * 4 / np.pi
            for i in range(8):
                gap = np.abs((sector - i + 4) % 8 - 4)
                centre = dx == 0 and dy == 0
                k = fall / 8 if centre else fall * np.clip(1 - gap * 0.9, 0, 1)
                k = k.astype(np.float32)
                weight[i] += k
                mean[i] += k[..., None] * px
                square[i] += k * px_luma * px_luma

    weight = np.maximum(weight, 1e-6)
    mean /= weight[..., None]
    spread = np.sqrt(np.maximum(square / weight - (mean @ LUMA) ** 2, 0))
    calm = 1 / (1 + (spread * 255 / 2) ** sharpness)
    return (mean * calm[..., None]).sum(0) / calm.sum(0)[..., None]


def brush_grain(luma: np.ndarray, seed: int = 7, length: int = 14) -> np.ndarray:
    """Noise smeared along the forms, scaled to a standard deviation of 1."""
    rng = np.random.default_rng(seed)
    noise = gauss(rng.standard_normal(luma.shape).astype(np.float32), 1.1)
    phi, _ = flow(luma, 6.0)
    out = noise.copy()
    yy, xx = np.mgrid[: luma.shape[0], : luma.shape[1]].astype(np.float32)
    for sign in (1, -1):
        y, x = yy.copy(), xx.copy()
        step_y, step_x = np.sin(phi) * sign, np.cos(phi) * sign
        for _ in range(length):
            y += step_y
            x += step_x
            ny = ndi.map_coordinates(np.sin(phi), [y, x], order=0, mode="nearest")
            nx = ndi.map_coordinates(np.cos(phi), [y, x], order=0, mode="nearest")
            turn = np.where(ny * step_y + nx * step_x < 0, -1, 1)
            step_y, step_x = ny * turn, nx * turn
            out += ndi.map_coordinates(noise, [y, x], order=1, mode="nearest")
    return out / out.std()


def remove_specks(rgb: np.ndarray, p: Level) -> np.ndarray:
    foot = disk(p.speck_radius)
    luma = rgb @ LUMA
    labels, _ = ndi.label(luma - ndi.grey_opening(luma, footprint=foot) > p.speck_cut)
    small = np.zeros(labels.max() + 1, np.float32)
    for i, (rows, cols) in enumerate(ndi.find_objects(labels), 1):
        small[i] = max(rows.stop - rows.start, cols.stop - cols.start) <= SPECK_MAX_SIDE
    mask = np.clip(gauss(small[labels], 0.9) * 1.6, 0, 1)[..., None]
    around = np.stack([ndi.grey_opening(rgb[..., i], footprint=foot) for i in range(3)], -1)
    return rgb * (1 - mask) + around * mask


def flatten_metal(rgb: np.ndarray, kept: float) -> np.ndarray:
    luma = rgb @ LUMA
    chroma = rgb.max(-1) - rgb.min(-1)
    metal = gauss(((chroma < 0.10) & (luma > 0.16)).astype(np.float32), 2.5)
    metal = metal * np.clip((luma - 0.2) / 0.1, 0, 1)
    # Half resolution keeps the wide median fast.
    h, w = luma.shape
    base = ndi.zoom(ndi.median_filter(luma[::2, ::2], 25), 2, order=1)[:h, :w]
    if base.shape != luma.shape:
        base = np.pad(base, ((0, h - base.shape[0]), (0, w - base.shape[1])), "edge")
    base = np.minimum(base, METAL_BASE_MAX)
    flat = np.where(luma > base, base + (luma - base) * kept, luma)
    return scale_to(rgb, luma * (1 - metal) + flat * metal, luma)


def step_values(rgb: np.ndarray, steps: int, mix: float) -> np.ndarray:
    luma = rgb @ LUMA
    n = steps * 1.6
    # Square-root spacing gives the darks as many steps as the lights.
    t = np.sqrt(np.clip(luma, 0, 1)) * steps * 1.6
    whole = np.floor(t)
    edge = np.clip((t - whole - 0.5) * 4 + 0.5, 0, 1)
    return scale_to(rgb, luma * (1 - mix) + ((whole + edge) / n) ** 2 * mix, luma)


def paint(sprite: Image.Image, level: str, protect: list[list[int]]) -> Image.Image:
    p = LEVELS[level]
    src = np.array(sprite.convert("RGBA"))
    alpha = src[..., 3]
    ys, xs = np.where(alpha > 0)
    y0, x0 = max(ys.min() - MARGIN, 0), max(xs.min() - MARGIN, 0)
    box = np.s_[y0 : ys.max() + MARGIN + 1, x0 : xs.max() + MARGIN + 1]

    # Fill the outside with the nearest body colour, so the filters never mix in the background.
    inner = ndi.binary_erosion((alpha > 128)[box], iterations=2)
    rgb = src[box][..., :3].astype(np.float32) / 255
    near = ndi.distance_transform_edt(~inner, return_distances=False, return_indices=True)
    rgb = rgb[near[0], near[1]]
    original = rgb.copy()

    rgb = flatten_metal(remove_specks(rgb, p), p.sheen_kept)

    before = rgb @ LUMA
    rgb = paint_planes(rgb.astype(np.float32), p.plane_radius).astype(np.float32)
    lines = np.minimum(before - gauss(before, 2.2), 0) * p.line_return
    luma = rgb @ LUMA
    rgb = scale_to(rgb, np.maximum(luma + lines, 0.02), luma)

    if p.steps:
        rgb = step_values(rgb, p.steps, p.step_mix)
    if p.brush:
        rgb = rgb * (1 + p.brush * np.clip(brush_grain(rgb @ LUMA), -2, 2))[..., None]

    luma = rgb @ LUMA
    lift = DARK_LIFT * np.clip(1 - luma / 0.35, 0, 1) * np.clip(luma / 0.06, 0, 1)
    rgb = scale_to(rgb, luma + lift, luma)

    keep = np.zeros(luma.shape, np.float32)
    for bx0, by0, bx1, by1 in protect:
        keep[by0 - y0 : by1 - y0, bx0 - x0 : bx1 - x0] = 1
    keep = gauss(keep, 3)[..., None] * PROTECT_SHARE
    rgb = rgb * (1 - keep) + original * keep

    full = np.zeros(src.shape[:2] + (3,))
    full[box] = rgb
    out = src.copy()
    out[..., :3] = np.where((alpha > 0)[..., None], (full.clip(0, 1) * 255).round(), 0)
    return Image.fromarray(out)


def main() -> None:
    ap = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    ap.add_argument("src", type=Path)
    ap.add_argument("out", type=Path)
    ap.add_argument("--config", type=Path, required=True)
    ap.add_argument("--pose", required=True)
    a = ap.parse_args()

    poses = json.loads(a.config.read_text(encoding="utf-8"))["paint"]
    if a.pose not in poses:
        ap.error(f"no paint settings for {a.pose!r}; found {sorted(poses)}")
    cfg = poses[a.pose]
    paint(Image.open(a.src), cfg["level"], cfg.get("protect", [])).save(a.out)


if __name__ == "__main__":
    main()
