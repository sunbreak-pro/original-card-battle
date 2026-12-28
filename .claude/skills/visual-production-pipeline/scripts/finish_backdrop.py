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

W, H = 1920, 1080
FEET = 710  # the top of the battle's floor tiles
HEADER = 80  # the band along the top of the stage covers this much
SQUEEZE = 0.86  # how far a tall view may be pressed down to fit between the two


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
    """Show the painting from its top edge down to the ground between the header band and the feet line.

    A tall view is pressed a little so its top is not lost under the header. The ground is drawn out below the feet line
    and then turns into one plain painted colour: the panels and the hand stand there, and detail under them is only noise.
    """
    img = cv2.resize(img, (W, round(img.shape[0] * W / img.shape[1])), interpolation=cv2.INTER_AREA)
    line = img.shape[0] * ground
    step = min(max((line - 8) / (FEET - HEADER), 1.0), 1 / SQUEEZE)
    y = np.arange(H, dtype=np.float32)
    t = np.clip((y - FEET) / (H - 1 - FEET), 0, 1)
    have = img.shape[0] - 1 - line
    rows = np.where(y < FEET, line - (FEET - y) * step, line + have * (t + 0.55 * t * (1 - t)))
    xx, yy = np.meshgrid(np.arange(W, dtype=np.float32), rows.astype(np.float32))
    out = cv2.remap(img, xx, yy, cv2.INTER_CUBIC, borderMode=cv2.BORDER_REFLECT_101)
    below = out[FEET + 20 :]
    plain = np.median(below[:160].reshape(-1, 3), axis=0).astype(np.float32)
    # broad, faint strokes keep the plain ground painted instead of flat grey
    small = np.random.default_rng(5).normal(0, 1, (14, 10)).astype(np.float32)
    strokes = cv2.GaussianBlur(cv2.resize(small, (W, H), interpolation=cv2.INTER_CUBIC), (0, 0), 9)[..., None]
    ground_ = plain * (1 + 0.035 * strokes)
    k = smooth((y - FEET - 14) / 70)[:, None, None]
    return np.clip(out * (1 - k) + ground_ * k, 0, 255).astype(np.uint8)


def mend(img: np.ndarray, boxes: list) -> np.ndarray:
    """Paint out stray flat patches (boxes in source pixels: left, top, right, bottom) with what surrounds them."""
    if not boxes:
        return img
    mask = np.zeros(img.shape[:2], np.uint8)
    for left, top, right, bottom in boxes:
        mask[top:bottom, left:right] = 255
    return cv2.inpaint(img, mask, 5, cv2.INPAINT_TELEA)


def read(source: Path, name: str) -> np.ndarray:
    return cv2.cvtColor(cv2.imread(str(source / name)), cv2.COLOR_BGR2RGB)


def cut_out(img: np.ndarray, box: list) -> tuple[np.ndarray, np.ndarray]:
    """Lift a dark rock off the lighter haze behind it: its pixels and a soft mask."""
    left, top, right, bottom = box
    rock = img[top:bottom, left:right]
    light, _, blue = cv2.split(cv2.cvtColor(rock, cv2.COLOR_RGB2LAB))
    light = cv2.GaussianBlur(light, (0, 0), 2)
    mask = np.full(light.shape, cv2.GC_PR_BGD, np.uint8)
    mask[light < 46] = cv2.GC_PR_FGD
    mask[light < 28] = cv2.GC_FGD
    mask[:6] = mask[-4:] = cv2.GC_BGD
    mask[:, :6] = mask[:, -6:] = cv2.GC_BGD
    mask[(light > 75) & (blue < 118)] = cv2.GC_BGD
    cv2.grabCut(rock[..., ::-1].copy(), mask, None, np.zeros((1, 65)), np.zeros((1, 65)), 6, cv2.GC_INIT_WITH_MASK)
    solid = np.isin(mask, (cv2.GC_FGD, cv2.GC_PR_FGD)).astype(np.uint8)
    solid = cv2.morphologyEx(solid, cv2.MORPH_CLOSE, np.ones((13, 13), np.uint8))
    count, labels, stats, _ = cv2.connectedComponentsWithStats(solid)
    solid = np.isin(labels, [i for i in range(1, count) if stats[i, 4] > 60]).astype(np.float32)
    return rock, cv2.GaussianBlur(solid, (0, 0), 1.2)


def over_void(source: Path, spec: dict) -> np.ndarray:
    """A sky without a ground, and floating rocks whose tops meet the feet line."""
    left, top, right, bottom = spec["sky"]
    out = cv2.resize(read(source, spec["src"])[top:bottom, left:right], (W, H), interpolation=cv2.INTER_CUBIC)
    out = out.astype(np.float32)
    rock, mask = cut_out(read(source, spec["rock"]), spec["rockBox"])
    for x0, x1, flip in spec["rocks"]:
        scale = (x1 - x0) / rock.shape[1]
        size = (x1 - x0, round(rock.shape[0] * scale))
        r, m = (cv2.resize(p, size, interpolation=cv2.INTER_CUBIC) for p in (rock, mask))
        if flip:
            r, m = r[:, ::-1], m[:, ::-1]
        m = np.clip(m, 0, 1)
        # light from the haze on the upper edge, so the ledge reads against the night
        edge = np.clip(m - np.roll(m, 5, axis=0), 0, 1)
        edge = cv2.GaussianBlur(edge, (0, 0), 2)[..., None]
        r = np.clip(r.astype(np.float32) * 1.5 + 8, 0, 255) + edge * np.array([70, 62, 120], np.float32)
        y0 = FEET - round(28 * scale)
        rows = min(size[1], H - y0)
        part, k = out[y0 : y0 + rows, x0:x1], m[:rows, :, None]
        part[:] = part * (1 - k) + r[:rows] * k
    return np.clip(out, 0, 255).astype(np.uint8)


def finish(source: Path, spec: dict) -> np.ndarray:
    if "rock" in spec:
        x = over_void(source, spec).astype(np.float32) / 255
    else:
        img = mend(read(source, spec["src"]), spec.get("mend", []))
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
    k = smooth(1 - np.hypot((xx - cx) / half, (yy - 560) / 300)) * share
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
