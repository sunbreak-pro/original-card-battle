"""Add small colour accents to a finished sprite and keep its dark base. No image generation, same result every run.

The alpha channel is never changed, so size, position and outline stay the same.

Usage:
  python accent.py <in.png> <out.png> --config <enemy.json> [--lift]

enemy.json per-enemy settings; this script reads:
  accents  list of colour rules, all measured in CIE Lab on in.png:
    part        name for people, not used
    where       "patch" smooths the matching area into one patch (cloth),
                "rim" keeps only pixels brighter than their surroundings (edges of scales),
                "all" takes every matching pixel
    hue         [from, to] in degrees, 0-360
    chroma_min  weaker colours are left alone
    light_min, light_max  optional limits on L*
    edge_hue, edge_chroma_min  "patch" only: wider limits that the patch may not cross
    shift       [L*, a*, b*] added at full strength
  lift     used only with --lift, for dark stages:
    amount      L* added to the middle values
    limb_below  surroundings darker than this L* get more
    limb_share  how much more, per L* below limb_below
"""

from __future__ import annotations

import argparse
import json
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage as ndi

# sRGB with a D65 white point
TO_XYZ = np.array(
    [
        [0.4124564, 0.3575761, 0.1804375],
        [0.2126729, 0.7151522, 0.0721750],
        [0.0193339, 0.1191920, 0.9503041],
    ]
)
WHITE = np.array([0.95047, 1, 1.08883])

MASK_BLUR = 1.5
PATCH_BLUR = 5
RIM_BLUR = 5
RIM_RANGE = 3.5
LIMB_BLUR = 22
# Strong warm colours belong to the player, so the lift may not make them more vivid than this.
WARM_HUE = (72, 340)
WARM_GAIN_MAX = 1.06


def to_lab(rgb: np.ndarray) -> np.ndarray:
    c = rgb / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    x = c @ TO_XYZ.T / WHITE
    f = np.where(x > 0.008856, np.cbrt(x), 7.787 * x + 16 / 116)
    return np.stack(
        [116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])], -1
    )


def to_rgb(lab: np.ndarray) -> np.ndarray:
    y = (lab[..., 0] + 16) / 116
    f = np.stack([y + lab[..., 1] / 500, y, y - lab[..., 2] / 200], -1)
    x = np.where(f**3 > 0.008856, f**3, (f - 16 / 116) / 7.787) * WHITE
    c = x @ np.linalg.inv(TO_XYZ).T
    c = np.where(c <= 0.0031308, 12.92 * c, 1.055 * np.maximum(c, 0) ** (1 / 2.4) - 0.055)
    return c.clip(0, 1) * 255


def ramp(x: np.ndarray, start: float, end: float) -> np.ndarray:
    t = np.clip((x - start) / (end - start), 0, 1)
    return t * t * (3 - 2 * t)


def around(x: np.ndarray, body: np.ndarray, sigma: float) -> np.ndarray:
    """Local average that ignores the transparent outside."""
    weight = np.maximum(ndi.gaussian_filter(body, sigma), 0.02)
    return ndi.gaussian_filter(x * body, sigma) / weight


def hue_chroma(a: np.ndarray, b: np.ndarray) -> tuple[np.ndarray, np.ndarray]:
    return np.degrees(np.arctan2(b, a)) % 360, np.hypot(a, b)


def between(hue: np.ndarray, limits: list[float]) -> np.ndarray:
    return (hue > limits[0]) & (hue < limits[1])


def soft(mask: np.ndarray) -> np.ndarray:
    return ndi.gaussian_filter(mask.astype(float), MASK_BLUR)


def accent_mask(rule: dict, lab: np.ndarray, body: np.ndarray) -> np.ndarray:
    light = lab[..., 0]
    hue, chroma = hue_chroma(lab[..., 1], lab[..., 2])
    hit = between(hue, rule["hue"]) & (chroma > rule["chroma_min"])
    hit &= (light > rule.get("light_min", -1)) & (light < rule.get("light_max", 101))
    if rule["where"] == "patch":
        edge = between(hue, rule["edge_hue"]) & (chroma > rule["edge_chroma_min"])
        return np.clip(around(hit.astype(float), body, PATCH_BLUR) * 1.5, 0, 1) * soft(edge)
    if rule["where"] == "rim":
        return np.clip((light - around(light, body, RIM_BLUR)) / RIM_RANGE, 0, 1) * soft(hit)
    if rule["where"] == "all":
        return soft(hit)
    raise SystemExit(f"unknown where: {rule['where']!r}")


def add_accents(lab: np.ndarray, rules: list[dict], body: np.ndarray) -> np.ndarray:
    out = lab.copy()
    for rule in rules:
        out += accent_mask(rule, lab, body)[..., None] * np.array(rule["shift"], float)
    return out


def lift_middle(lab: np.ndarray, cfg: dict, body: np.ndarray) -> np.ndarray:
    light, a, b = lab[..., 0], lab[..., 1], lab[..., 2]
    # Black lines and the lightest planes stay, so the gloss does not come back.
    up = light + cfg["amount"] * ramp(light, 5, 20) * (1 - ramp(light, 34, 56))
    short = np.clip(cfg["limb_below"] - around(light, body, LIMB_BLUR), 0, 11)
    up = up + cfg["limb_share"] * short * ramp(light, 5, 16) * (1 - ramp(light, 30, 48))

    hue, chroma = hue_chroma(a, b)
    gain = np.clip(up / np.maximum(light, 1), 1, 1.7) ** 0.8
    limit = np.maximum(chroma * WARM_GAIN_MAX, 8)
    warm = (hue < WARM_HUE[0]) | (hue > WARM_HUE[1])
    after = chroma * gain
    gain = np.where(warm & (after > limit), gain * limit / np.maximum(after, 1e-3), gain)
    return np.stack([up, a * gain, b * gain], -1)


def main() -> None:
    ap = argparse.ArgumentParser(
        description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter
    )
    ap.add_argument("src", type=Path)
    ap.add_argument("out", type=Path)
    ap.add_argument("--config", type=Path, required=True)
    ap.add_argument("--lift", action="store_true", help="also lift the middle values (dark stages)")
    a = ap.parse_args()

    cfg = json.loads(a.config.read_text(encoding="utf-8"))
    src = np.array(Image.open(a.src).convert("RGBA"))
    visible = src[..., 3] > 0
    body = visible.astype(float)
    lab = add_accents(to_lab(src[..., :3].astype(float)), cfg["accents"], body)
    if a.lift:
        lab = lift_middle(lab, cfg["lift"], body)
    out = src.copy()
    out[..., :3] = np.where(visible[..., None], to_rgb(lab).round(), 0)
    Image.fromarray(out).save(a.out)


if __name__ == "__main__":
    main()
