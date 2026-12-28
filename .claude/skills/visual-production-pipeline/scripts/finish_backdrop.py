"""Turn a wide ComfyUI painting into a layer's 1920x1080 backdrop. No image generation: the same input gives the same output.

Usage: python finish_backdrop.py <source dir> <backdrops.json> <out dir> [name ...]

Per picture in backdrops.json:
  src      file in <source dir>          flip     mirror it, so the open light falls behind the enemies (right)
  ground   y, as a share of the painting, where standing things meet the ground; it lands on the feet line
  lift     brightness exponent (< 1 is lighter)
  tint     [hex, share] laid over everything, to keep the layer's colour
  mist     [hex, share, centre x, half width] in stage pixels: calm mist behind the figures
  cap      brightest the picture may get (0 to 1); layer 7's exploration veil is thin, so its labels need a dark picture
  dusk     share of light taken out of the ground towards the bottom, where layer 7's own glow is laid over it
  warm     share of amber and orange taken out (amber belongs to the player, world-v1 section 3 rule 4)
"""
import json
import sys
from pathlib import Path

import cv2
import numpy as np

W, H, FEET = 1920, 1080, 560


def rgb(hex_: str) -> np.ndarray:
    return np.array([int(hex_[i : i + 2], 16) for i in (1, 3, 5)], np.float32) / 255


def smooth(x: np.ndarray) -> np.ndarray:
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def calm_specks(img: np.ndarray) -> np.ndarray:
    """Drop the stray dots and colour confetti; strokes wider than the filter stay as painted."""
    lab = cv2.cvtColor(img, cv2.COLOR_RGB2LAB)
    light, a, b = cv2.split(lab)
    flat = cv2.medianBlur(light, 11).astype(np.int16)
    gap = np.abs(light.astype(np.int16) - flat)
    keep = np.clip((60 - gap) / 25, 0, 1)
    keep = cv2.GaussianBlur(keep.astype(np.float32), (0, 0), 1.5)
    light = (light * keep + flat * (1 - keep)).astype(np.uint8)
    out = cv2.cvtColor(cv2.merge([light, cv2.medianBlur(a, 15), cv2.medianBlur(b, 15)]), cv2.COLOR_LAB2RGB)
    ground = smooth((np.arange(img.shape[0], dtype=np.float32) / img.shape[0] - 0.72) / 0.08)[:, None, None]
    quiet = cv2.medianBlur(cv2.medianBlur(out, 21), 21)
    return (out * (1 - 0.65 * ground) + quiet * 0.65 * ground).astype(np.uint8)


def cool_amber(x: np.ndarray, share: float) -> np.ndarray:
    hsv = cv2.cvtColor(x, cv2.COLOR_RGB2HSV)
    hue, sat = hsv[..., 0], hsv[..., 1]
    amber = smooth(1 - np.abs(hue - 32) / 26) * smooth((sat - 0.12) / 0.2)
    grey = (x @ np.array([0.299, 0.587, 0.114], np.float32))[..., None]
    k = (amber * share)[..., None]
    return x * (1 - k) + grey * k


def hold_highlights(x: np.ndarray, cap: float) -> np.ndarray:
    """Bend everything above 60 % of the cap towards it, keeping hue, so the glow stays soft instead of clipped."""
    knee = 0.6 * cap
    light = np.maximum((x @ np.array([0.299, 0.587, 0.114], np.float32))[..., None], 1e-4)
    room = cap - knee
    bent = np.where(light > knee, knee + room * (1 - np.exp(-(light - knee) / room)), light)
    return x * (bent / light)


def fit(img: np.ndarray, ground: float) -> np.ndarray:
    """Put the ground on the feet line, and draw the ground out towards the viewer to fill the stage.

    A wide painting ends above the bottom of the stage. Mirroring its last rows reads as water, so the painted ground is
    stretched instead: least at the feet line, most at the bottom, as a floor seen in perspective would be.
    """
    img = cv2.resize(img, (W, round(img.shape[0] * W / img.shape[1])), interpolation=cv2.INTER_AREA)
    top = max(0, round(img.shape[0] * ground) - FEET)
    img = img[top : top + H]
    have, need = img.shape[0] - 1 - FEET, H - 1 - FEET
    if have >= need:
        return img
    t = np.arange(H - FEET, dtype=np.float32) / need
    rows = FEET + have * (t + 0.55 * t * (1 - t))
    yy = np.concatenate([np.arange(FEET, dtype=np.float32), rows])[:, None].repeat(W, 1)
    # the sides open out by the same measure, so the strokes grow instead of only getting taller
    spread = np.concatenate([np.ones(FEET, np.float32), 1 / (1 + 0.6 * t)])[:, None]
    xx = (np.arange(W, dtype=np.float32) - W / 2) * spread + W / 2
    return cv2.remap(img, xx.astype(np.float32), yy.astype(np.float32), cv2.INTER_CUBIC, borderMode=cv2.BORDER_REPLICATE)


def finish(source: Path, spec: dict) -> np.ndarray:
    img = cv2.cvtColor(cv2.imread(str(source / spec["src"])), cv2.COLOR_BGR2RGB)
    if spec.get("flip"):
        img = img[:, ::-1].copy()
    x = fit(calm_specks(img), spec["ground"]).astype(np.float32) / 255
    x = cool_amber(x, spec.get("warm", 0.7)) ** spec.get("lift", 1.0)
    colour, share = spec["tint"]
    grey = (x @ np.array([0.299, 0.587, 0.114], np.float32))[..., None]
    c = rgb(colour)
    x = x * (1 - share) + grey * (c / (c @ np.array([0.299, 0.587, 0.114], np.float32))) * share
    colour, share, cx, half = spec["mist"]
    yy, xx = np.mgrid[:H, :W].astype(np.float32)
    k = smooth(1 - np.hypot((xx - cx) / half, (yy - 420) / 270)) * share
    # painted unevenness, so the mist does not read as a gradient
    noise = cv2.resize(np.random.default_rng(3).random((9, 24), np.float32), (W, H), interpolation=cv2.INTER_CUBIC)
    k = (k * (0.75 + 0.5 * noise))[..., None]
    x = x * (1 - k) + rgb(colour) * k
    if "cap" in spec:
        x = hold_highlights(x, spec["cap"])
    if "dusk" in spec:
        x = x * (1 - spec["dusk"] * smooth((np.arange(H, dtype=np.float32) - 600) / 260))[:, None, None]
    return (np.clip(x, 0, 1) * 255 + 0.5).astype(np.uint8)


def main() -> None:
    source, config, out = Path(sys.argv[1]), Path(sys.argv[2]), Path(sys.argv[3])
    specs = json.loads(config.read_text(encoding="utf-8"))
    out.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[4:] or specs:
        img = finish(source, specs[name])
        cv2.imwrite(str(out / f"{name}.png"), cv2.cvtColor(img, cv2.COLOR_RGB2BGR))
        print(name, img.shape)


if __name__ == "__main__":
    main()
