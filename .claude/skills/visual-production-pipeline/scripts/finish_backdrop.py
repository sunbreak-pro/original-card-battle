"""Turn a wide ComfyUI painting into a layer's 1920x1080 backdrop. No image generation: the same input gives the same output.

Usage: python finish_backdrop.py <source dir> <backdrops.json> <out dir> [name ...]

Per picture in backdrops.json:
  src      file in <source dir>          flip     mirror it, so the open light falls behind the enemies (right)
  view     [left, right] in source pixels: a narrower part of the painting, which brings the scene closer
  ground   y, as a share of the painting, where standing things meet the ground; it lands on the feet line
  top      the y the painting's top edge has to reach (80, under the header band; 0 for layer 7, which the title shows whole)
  lift     brightness exponent (< 1 is lighter)
  tint     [hex, share] laid over everything, to keep the layer's colour
  mist     [hex, share, centre x, half width] in stage pixels: calm mist behind the figures
  cap      brightest the picture may get (0 to 1); layer 7's exploration veil is thin, so its labels need a dark picture
  dusk     share of light taken out of the ground towards the bottom, where layer 7's own glow is laid over it
  stars    layer 7's boss fight: { dust, small, large: how many; band: light of the milky band } laid over the sky
  dye      [colours from dark to light, share]: the same picture in another colouring
  far      [hex, share, top, bottom] in stage pixels: haze across the whole width that pushes what stands on the horizon back
  shear    boxes (source pixels) where thin dark spikes standing up from a skyline are painted over
  recede   a rock too close to the viewer, set farther off: { rock: its outline in source pixels; hole: the box it leaves;
           sky: where the sky that fills the hole is taken from (left, top); to: [centre x, centre y, scale, haze, turn] }
  seat     a floating rock a boss sits on, over the finished scene: { src, box: its place in that painting; at: [left, right,
           top], in stage pixels; haze: [hex, share] }
  cliff    layer 7's hidden place: ground that runs in from the left edge: { src, right: where it ends in the source;
           at: [source y of the ledge, stage y it lands on, scale] }
  arcs     lightning from cloud to cloud: { bolts: [x0, y0, x1, y1, width, light], in stage pixels; forks; seed }
  sun      [x, y, radius, light] in stage pixels: the disc burns, and its glow spreads over the sky and the water below it
  gleam    [share, radius] violet crystals shine: they brighten by the share and spill soft light that far around them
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


def brush(img: np.ndarray, reach: int, share: float) -> np.ndarray:
    """Lay a realistic picture down in small flat strokes: every pixel takes the calmest of the eight patches that touch it."""
    x = img.astype(np.float32)
    grey = x @ np.array([0.299, 0.587, 0.114], np.float32)
    size = (reach, reach)
    mean, light = cv2.blur(x, size), cv2.blur(grey, size)
    spread = np.maximum(cv2.blur(grey * grey, size) - light * light, 0)
    yy, xx = np.mgrid[: img.shape[0], : img.shape[1]].astype(np.float32)
    total, weight = np.zeros_like(x), np.zeros(grey.shape, np.float32)
    for k in range(8):
        dx, dy = (np.float32(reach * 0.62 * f(k * np.pi / 4)) for f in (np.cos, np.sin))
        at = dict(interpolation=cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT_101)
        w = 1 / (1 + cv2.remap(spread, xx + dx, yy + dy, **at)) ** 4
        total += cv2.remap(mean, xx + dx, yy + dy, **at) * w[..., None]
        weight += w
    return np.clip(x * (1 - share) + total / weight[..., None] * share, 0, 255).astype(np.uint8)


def soften(img: np.ndarray, share: float) -> np.ndarray:
    """Take the photograph's finest grain down, so a realistic scene and the painted figures sit in one picture."""
    broad = cv2.bilateralFilter(cv2.bilateralFilter(img, 9, 34, 5), 9, 34, 5).astype(np.float32)
    return (img * (1 - share) + broad * share).astype(np.uint8)


def fit(img: np.ndarray, ground: float, top: int = HEADER, keep: int = 14) -> np.ndarray:
    """Show the painting from its top edge down to the ground between the header band and the feet line.

    A tall view is pressed a little so its top is not lost under the header. The ground is drawn out below the feet line
    and then turns into one plain painted colour: the panels and the hand stand there, and detail under them is only noise.
    `keep` is how many pixels of real ground stay under the feet, so that the figures stand on something.
    """
    img = cv2.resize(img, (W, round(img.shape[0] * W / img.shape[1])), interpolation=cv2.INTER_AREA)
    line = img.shape[0] * ground
    step = min(max((line - 8) / (FEET - top), 1.0), 1 / SQUEEZE)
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
    k = smooth((y - FEET - keep) / (56 + keep))[:, None, None]
    return np.clip(out * (1 - k) + ground_ * k, 0, 255).astype(np.uint8)


def mend(img: np.ndarray, boxes: list) -> np.ndarray:
    """Paint out stray flat patches (boxes in source pixels: left, top, right, bottom) with what surrounds them."""
    if not boxes:
        return img
    mask = np.zeros(img.shape[:2], np.uint8)
    for left, top, right, bottom in boxes:
        mask[top:bottom, left:right] = 255
    return cv2.inpaint(img, mask, 5, cv2.INPAINT_TELEA)


def bring(img: np.ndarray, source: Path, spec: dict, view: list) -> np.ndarray:
    """Set pieces cut from another painting of the same size at the same place (`cuts`: outlines in source pixels)."""
    other = read(source, spec["src"]).astype(np.float32)
    mask = np.zeros(other.shape[:2], np.uint8)
    for cut in spec["cuts"]:
        cv2.fillPoly(mask, [np.array(cut, np.int32)], 255, cv2.LINE_AA)
    shown = np.s_[:, view[0] : view[1]]
    other, k = other[shown], cv2.GaussianBlur(mask, (0, 0), 1.6)[shown][..., None].astype(np.float32) / 255
    return np.clip(img * (1 - k) + other * k, 0, 255).astype(np.uint8)


def deepen_violet(img: np.ndarray, gain: float) -> np.ndarray:
    """Give the violet crystals their colour back after the brushwork; every other hue stays."""
    hsv = cv2.cvtColor(img, cv2.COLOR_RGB2HSV).astype(np.float32)
    near = np.clip(1 - np.abs(hsv[..., 0] - 132) / 18, 0, 1) * np.clip(hsv[..., 1] / 40, 0, 1)
    hsv[..., 1] = np.clip(hsv[..., 1] * (1 + (gain - 1) * near), 0, 255)
    return cv2.cvtColor(hsv.astype(np.uint8), cv2.COLOR_HSV2RGB)


def shear(img: np.ndarray, boxes: list) -> np.ndarray:
    """Take thin dark spikes off a skyline: whatever a wide brush cannot reach inside each box is painted over with sky."""
    out = img
    for left, top, right, bottom in boxes:
        part = out[top:bottom, left:right]
        light = cv2.GaussianBlur(cv2.cvtColor(part, cv2.COLOR_RGB2LAB)[..., 0], (0, 0), 1)
        sky = cv2.GaussianBlur(cv2.morphologyEx(light, cv2.MORPH_CLOSE, np.ones((61, 61), np.uint8)), (0, 0), 12)
        dark = (sky.astype(np.int16) - light > 7).astype(np.uint8)
        body = cv2.morphologyEx(dark, cv2.MORPH_CLOSE, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (9, 9)))
        body = cv2.morphologyEx(body, cv2.MORPH_OPEN, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (45, 45)))
        body = np.maximum.accumulate(body, axis=0)
        thin = cv2.dilate(dark & (1 - body), np.ones((7, 7), np.uint8)) & (1 - body)
        out = out.copy()
        out[top:bottom, left:right] = cv2.inpaint(part, thin, 7, cv2.INPAINT_TELEA)
    return out


def dye(x: np.ndarray, stops: list, share: float) -> np.ndarray:
    """Give a finished picture (float, 0 to 1) another colouring without touching its drawing: every tone, dark to light, is
    moved to the colour at the same place in the stops; the rest of the share keeps the hue strokes of the original."""
    light = x @ np.array([0.299, 0.587, 0.114], np.float32)
    at = np.linspace(0, 1, len(stops))
    ramp = np.stack([rgb(c) for c in stops])
    toned = np.dstack([np.interp(light, at, ramp[:, i]) for i in range(3)]).astype(np.float32)
    strokes = (x - light[..., None]) * (toned @ np.array([0.299, 0.587, 0.114], np.float32) / np.maximum(light, 0.05))[..., None]
    return np.clip(toned + strokes * (1 - share), 0, 1)


def kindle(x: np.ndarray, spec: list) -> np.ndarray:
    """Make a painted sun shine (float, 0 to 1): a hot disc, two rings of glow, and a broken streak on the water under it."""
    cx, cy, radius, light = spec
    yy, xx = np.mgrid[:H, :W].astype(np.float32)
    away = np.hypot(xx - cx, yy - cy) / radius
    grey = x @ np.array([0.299, 0.587, 0.114], np.float32)
    # what stands in front of the disc is darker than it, and stays dark
    disc = smooth((1.04 - away) / 0.1) * smooth((x[..., 0] - 0.22) / 0.2)
    near, wide = np.exp(-((away / 2.0) ** 2)), np.exp(-away / 3.6)
    sky = smooth((cy + radius * 1.1 - yy) / (radius * 0.6)) * 0.7 + 0.3
    streak = np.exp(-(((xx - cx) / (radius * (0.8 + 0.004 * np.maximum(yy - cy, 0)))) ** 2))
    streak *= smooth((yy - cy - radius) / 40) * smooth((FEET + 10 - yy) / 160) * smooth((grey - 0.1) / 0.16)
    lit = (disc * 0.62)[..., None] * np.array([1, 0.36, 0.24], np.float32)
    lit = lit + ((near * 0.42 + wide * 0.3) * sky)[..., None] * np.array([0.9, 0.12, 0.12], np.float32)
    lit = lit + (streak * 0.5)[..., None] * np.array([1, 0.24, 0.18], np.float32)
    return 1 - (1 - np.clip(x, 0, 1)) * (1 - np.clip(lit * light, 0, 1))


def gleam(x: np.ndarray, share: float, radius: float) -> np.ndarray:
    """Let the violet crystals of a picture (float, 0 to 1) give off light."""
    hsv = cv2.cvtColor(np.clip(x, 0, 1).astype(np.float32), cv2.COLOR_RGB2HSV)
    k = smooth(1 - np.abs(hsv[..., 0] - 265) / 32) * smooth((hsv[..., 1] - 0.16) / 0.2) * smooth((hsv[..., 2] - 0.3) / 0.25)
    k = cv2.GaussianBlur(cv2.morphologyEx(k, cv2.MORPH_OPEN, np.ones((5, 5), np.uint8)), (0, 0), 1)
    spill = cv2.GaussianBlur(k, (0, 0), radius) * 1.6 + cv2.GaussianBlur(k, (0, 0), radius * 3) * 2.4
    lit = (k * 0.35)[..., None] * np.array([0.9, 0.8, 1], np.float32) + spill[..., None] * np.array([0.52, 0.34, 0.9], np.float32)
    return 1 - (1 - np.clip(x, 0, 1)) * (1 - np.clip(lit * share, 0, 1))


def bare_stone(rock: np.ndarray) -> np.ndarray:
    """Take painted colour off a rock (0 to 255): violet strokes sink into the stone around them, the rest turns a cool grey."""
    r = np.clip(rock, 0, 255).astype(np.uint8)
    lab = cv2.cvtColor(r, cv2.COLOR_RGB2LAB).astype(np.float32)
    violet = smooth((lab[..., 1] - 132) / 6) * smooth((124 - lab[..., 2]) / 8)
    # only what stands out in light as well is a stroke; a dim violet is the stone's own shade
    around = cv2.medianBlur(r, 61)
    base = cv2.cvtColor(around, cv2.COLOR_RGB2LAB)[..., 0].astype(np.float32)
    stroke = violet * smooth((lab[..., 0] - base + 2) / 14)
    stroke = cv2.GaussianBlur(cv2.dilate(stroke, np.ones((5, 5), np.uint8)), (0, 0), 1.5)[..., None]
    grain = r - cv2.GaussianBlur(r, (0, 0), 6).astype(np.float32)
    grain = grain.mean(axis=2, keepdims=True) * 0.35
    out = r * (1 - stroke) + (around + grain) * stroke
    grey = out @ np.array([0.299, 0.587, 0.114], np.float32)
    return out * 0.25 + grey[..., None] * np.array([0.96, 0.99, 1.1], np.float32) * 0.75


def bare_rocks(img: np.ndarray, outlines: list) -> np.ndarray:
    """The same for rocks inside a painting, each given by its outline."""
    k = np.zeros(img.shape[:2], np.uint8)
    for outline in outlines:
        cv2.fillPoly(k, [np.array(outline, np.int32)], 255, cv2.LINE_AA)
    k = cv2.GaussianBlur(k, (0, 0), 2)[..., None].astype(np.float32) / 255
    return np.clip(img * (1 - k) + bare_stone(img) * k, 0, 255).astype(np.uint8)


def recede(img: np.ndarray, spec: dict) -> np.ndarray:
    """Take a near rock out, fill its place with sky from elsewhere in the painting, and set it back small and hazy."""
    outline = np.array(spec["rock"], np.int32)
    solid = np.zeros(img.shape[:2], np.uint8)
    cv2.fillPoly(solid, [outline], 255, cv2.LINE_AA)
    near = img.copy()
    left, top, right, bottom = spec["hole"]
    sx, sy = spec["sky"]
    # the hole touches the painting's top edge, so both are mirrored there to give the clone a border on every side
    pad = 60
    tall = cv2.copyMakeBorder(img, pad, 0, 0, 0, cv2.BORDER_REFLECT_101)
    patch = tall[sy : sy + bottom - top + pad, sx : sx + right - left]
    tall[: pad] = cv2.blur(tall[: pad], (31, 31))
    mask = np.full(patch.shape[:2], 255, np.uint8)
    mask[:3], mask[-3:], mask[:, :3], mask[:, -3:] = 0, 0, 0, 0
    centre = (left + patch.shape[1] // 2, top + patch.shape[0] // 2)
    out = cv2.seamlessClone(patch, tall, mask, centre, cv2.NORMAL_CLONE)[pad:]
    cx, cy, scale, haze, turn = spec["to"]
    mid = outline.mean(axis=0)
    move = cv2.getRotationMatrix2D((float(mid[0]), float(mid[1])), turn, scale)
    move[:, 2] += np.array([cx, cy]) - mid
    size = (img.shape[1], img.shape[0])
    far = cv2.warpAffine(near, move, size, flags=cv2.INTER_AREA).astype(np.float32)
    k = cv2.GaussianBlur(cv2.warpAffine(solid, move, size, flags=cv2.INTER_AREA), (0, 0), 0.8)[..., None] / 255
    air = cv2.GaussianBlur(out, (0, 0), 40).astype(np.float32)
    far = far * (1 - haze) + air * haze
    return np.clip(out * (1 - k) + far * k, 0, 255).astype(np.uint8)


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
    solid = np.isin(labels, [i for i in range(1, count) if stats[i, 4] > 60]).astype(np.uint8)
    # a pale stroke inside the rock is rock, not sky showing through
    outlines, _ = cv2.findContours(solid, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    cv2.drawContours(solid, outlines, -1, 1, cv2.FILLED)
    solid = solid.astype(np.float32)
    return rock, cv2.GaussianBlur(solid, (0, 0), 1.2)


def sow_stars(sky: np.ndarray, spec: dict) -> np.ndarray:
    """More starlight over a night sky (float, 0 to 255): dust along a slanted band, small stars, a few large ones with a glow."""
    rng = np.random.default_rng(spec.get("seed", 7))
    light = np.zeros((H, W, 3), np.float32)
    hues = np.array([[255, 255, 255], [214, 204, 255], [178, 210, 255], [168, 232, 226], [244, 200, 226]], np.float32)
    # the band runs from the lower left to the upper right, behind where the boss flies
    along, across = rng.random(spec["dust"]), rng.normal(0, 110, spec["dust"])
    xs = np.concatenate([along * W, rng.random(spec["small"]) * W]).astype(int)
    ys = np.concatenate([780 - along * 640 + across, rng.random(spec["small"]) * H]).astype(int)
    seen = (ys >= 0) & (ys < H)
    glint = np.concatenate([rng.random(spec["dust"]) ** 3 * 0.55 + 0.08, rng.random(spec["small"]) ** 3 * 0.9 + 0.15])
    colour = hues[rng.integers(0, len(hues), xs.size)]
    np.add.at(light, (ys[seen], xs[seen]), (colour * glint[:, None])[seen])
    light = light + cv2.GaussianBlur(light, (0, 0), 1.1) * 3
    halo = np.zeros_like(light)
    for x, y, r, c in zip(rng.random(spec["large"]) * W, rng.random(spec["large"]) * 640 + 90, rng.uniform(1.8, 3.6, spec["large"]), hues[rng.integers(0, len(hues), spec["large"])]):
        cv2.circle(light, (int(x), int(y)), round(r), c.tolist(), -1, cv2.LINE_AA)
        cv2.circle(halo, (int(x), int(y)), round(r * 2.4), (c * 0.9).tolist(), -1, cv2.LINE_AA)
    light = cv2.GaussianBlur(light, (0, 0), 0.7) + cv2.GaussianBlur(halo, (0, 0), 5) + cv2.GaussianBlur(halo, (0, 0), 22) * 1.6
    # the band itself: broad uneven light under the dust
    yy, xx = np.mgrid[:H, :W].astype(np.float32)
    off = (yy - (780 - xx / W * 640)) / 190
    cloud = sum(cv2.resize(rng.random((r, r * 2), np.float32), (W, H), interpolation=cv2.INTER_CUBIC) * a for r, a in ((9, 0.4), (24, 0.3), (60, 0.2), (150, 0.1)))
    band = (np.exp(-off * off) * smooth((cloud - 0.25) * 1.7) * spec["band"])[..., None]
    lit = sky + band * np.array([150, 130, 230], np.float32)
    return lit + light * (1 - np.clip(lit, 0, 255) / 255)


def cloud_lightning(img: np.ndarray, spec: dict) -> np.ndarray:
    """Bolts that run from cloud to cloud (float, 0 to 1): a jagged path with side forks, fading where it dips into a cloud."""
    rng = np.random.default_rng(spec.get("seed", 11))
    core = np.zeros((H, W), np.float32)

    def bolt(a: np.ndarray, b: np.ndarray, width: float, light: float, forks: int) -> None:
        points = [a, b]
        sway = np.hypot(*(b - a)) * 0.1
        for _ in range(6):
            mid = [(p + q) / 2 + rng.normal(0, sway, 2) for p, q in zip(points, points[1:])]
            points = [p for pair in zip(points, mid) for p in pair] + [points[-1]]
            sway *= 0.52
        dips = cv2.resize(rng.random((1, 6), np.float32), (len(points), 1), interpolation=cv2.INTER_CUBIC)[0]
        for i, (p, q) in enumerate(zip(points, points[1:])):
            ends = min(1.0, 5 * min(i + 1, len(points) - 1 - i) / len(points))
            glint = light * ends * float(np.clip(dips[i] * 1.6 - 0.1, 0.12, 1))
            cv2.line(core, (int(p[0] * 16), int(p[1] * 16)), (int(q[0] * 16), int(q[1] * 16)), glint, max(1, round(width * ends)), cv2.LINE_8, 4)
        for _ in range(forks):
            at = points[rng.integers(len(points) // 5, len(points) * 4 // 5)]
            bolt(at, at + np.array([rng.normal(0, 90), rng.uniform(40, 120)]), max(1, width * 0.45), light * 0.6, 0)

    for x0, y0, x1, y1, width, light in spec["bolts"]:
        bolt(np.array([x0, y0], float), np.array([x1, y1], float), width, light, spec.get("forks", 3))
    core = cv2.GaussianBlur(core, (0, 0), 0.8)
    glow = cv2.GaussianBlur(core, (0, 0), 6) * 1.5 + cv2.GaussianBlur(core, (0, 0), 28) * 3 + cv2.GaussianBlur(core, (0, 0), 90) * 4
    lit = core[..., None] * np.array([1, 0.95, 1], np.float32) + glow[..., None] * np.array([0.62, 0.45, 0.95], np.float32)
    return 1 - (1 - np.clip(img, 0, 1)) * (1 - np.clip(lit, 0, 1))


def strikes(img: np.ndarray, spec: dict) -> np.ndarray:
    """Bolts that strike down behind the cliffs (float, 0 to 1), and more light in the ones the painting already has.

    `skyline` is the cliffs' upper edge in output pixels: nothing is drawn below it, only the light spills over.
    """
    rng = np.random.default_rng(spec.get("seed", 5))
    core = np.zeros((H, W), np.float32)

    def fall(a: np.ndarray, b: np.ndarray, width: float, light: float, forks: int) -> None:
        points = [a, b]
        sway = np.hypot(*(b - a)) * 0.085
        for _ in range(6):
            mid = [(p + q) / 2 + rng.normal(0, sway, 2) * (1, 0.45) for p, q in zip(points, points[1:])]
            points = [p for pair in zip(points, mid) for p in pair] + [points[-1]]
            sway *= 0.56
        for i, (p, q) in enumerate(zip(points, points[1:])):
            left = 1 - i / len(points) if forks == 0 else 1.0
            cv2.line(core, (int(p[0] * 16), int(p[1] * 16)), (int(q[0] * 16), int(q[1] * 16)), light * (0.35 + 0.65 * left), max(1, round(width * left)), cv2.LINE_AA, 4)
        for i in range(forks):
            at = points[int(len(points) * rng.uniform(0.15, 0.85))]
            side = 1 if i % 2 else -1
            reach = np.hypot(*(b - a)) * rng.uniform(0.2, 0.42)
            fall(at, at + np.array([side * reach * rng.uniform(0.5, 0.9), reach * 0.8]), max(1, width * 0.4), light * 0.55, 0)

    for x0, y0, x1, y1, width, light in spec["bolts"]:
        fall(np.array([x0, y0], float), np.array([x1, y1], float), width, light, spec.get("forks", 6))
    line = np.array(spec["skyline"], np.float32)
    edge = np.interp(np.arange(W), line[:, 0], line[:, 1])
    sky = np.clip((edge[None] - np.arange(H)[:, None]) / 3, 0, 1).astype(np.float32)
    grey = img.mean(axis=2)
    fine = np.clip((grey - cv2.GaussianBlur(grey, (0, 0), 9) - 0.05) * 5, 0, 1)
    for left, top, right, bottom in spec.get("kindle", []):
        part = np.s_[top:bottom, left:right]
        core[part] = np.maximum(core[part], fine[part])
    core = cv2.GaussianBlur(core, (0, 0), 0.7) * sky
    glow = cv2.GaussianBlur(core, (0, 0), 5) * 1.3 + cv2.GaussianBlur(core, (0, 0), 24) * 2.2 + cv2.GaussianBlur(core, (0, 0), 95) * 3.2
    # the clouds take the light whole, the cliffs only a little of it
    glow *= 0.35 + 0.65 * cv2.GaussianBlur(sky, (0, 0), 6)
    lit = core[..., None] * np.array([1, 0.97, 1], np.float32) + glow[..., None] * np.array([0.62, 0.48, 0.95], np.float32)
    yy, xx = np.mgrid[:H, :W].astype(np.float32)
    for x, y, rx, ry, share in spec.get("wet", []):
        k = np.exp(-(((xx - x) / rx) ** 2 + ((yy - y) / ry) ** 2)) * share * np.clip(grey * 3.2, 0, 1)
        lit += k[..., None] * np.array([0.72, 0.62, 1], np.float32)
    return 1 - (1 - np.clip(img, 0, 1)) * (1 - np.clip(lit, 0, 1))


def lay_cliff(sky: np.ndarray, source: Path, spec: dict) -> np.ndarray:
    """Set a cliff, painted against plain pale haze, into a night sky (float, 0 to 255)."""
    img = read(source, spec["src"])[:, : spec["right"]]
    light = cv2.GaussianBlur(cv2.cvtColor(img, cv2.COLOR_RGB2LAB)[..., 0], (0, 0), 1.5)
    solid = cv2.morphologyEx((light < 108).astype(np.uint8), cv2.MORPH_OPEN, np.ones((5, 5), np.uint8))
    outlines, _ = cv2.findContours(solid, cv2.RETR_EXTERNAL, cv2.CHAIN_APPROX_NONE)
    mask = np.zeros_like(solid)
    cv2.drawContours(mask, [max(outlines, key=cv2.contourArea)], -1, 1, cv2.FILLED)
    # the light cracks open to the side are rock too, and a thin rim of haze is not
    mask = cv2.erode(cv2.morphologyEx(mask, cv2.MORPH_CLOSE, np.ones((25, 25), np.uint8)), np.ones((3, 3), np.uint8))
    line, land, scale = spec["at"]
    move = np.array([[scale, 0, 0], [0, scale, land - line * scale]], np.float32)
    r = cv2.warpAffine(img, move, (W, H), flags=cv2.INTER_AREA, borderMode=cv2.BORDER_REFLECT_101).astype(np.float32)
    k = cv2.GaussianBlur(cv2.warpAffine(mask.astype(np.float32), move, (W, H)), (0, 0), 0.9)
    edge = cv2.GaussianBlur(np.clip(k - np.roll(k, 5, axis=0), 0, 1), (0, 0), 2)[..., None]
    r = bare_stone(r) + edge * np.array([46, 50, 66], np.float32)
    return sky * (1 - k[..., None]) + r * k[..., None]


def over_void(source: Path, spec: dict) -> np.ndarray:
    """A sky without a ground, and floating rocks whose tops meet the feet line."""
    left, top, right, bottom = spec["sky"]
    out = cv2.resize(read(source, spec["src"])[top:bottom, left:right], (W, H), interpolation=cv2.INTER_CUBIC)
    out = out.astype(np.float32)
    if "stars" in spec:
        out = sow_stars(out, spec["stars"])
    if "cliff" in spec:
        out = lay_cliff(out, source, spec["cliff"])
    if "rock" not in spec:
        return np.clip(out, 0, 255).astype(np.uint8)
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


def floating_seat(x: np.ndarray, source: Path, spec: dict) -> np.ndarray:
    """Hang a rock cut from another painting in the scene (float, 0 to 1), with the scene's haze gathering on its underside."""
    rock, mask = cut_out(read(source, spec["src"]), spec["box"])
    left, right, top = spec["at"]
    size = (right - left, round(rock.shape[0] * (right - left) / rock.shape[1]))
    r, m = (cv2.resize(p, size, interpolation=cv2.INTER_CUBIC) for p in (rock, mask))
    r, m = r[:, ::-1].astype(np.float32) / 255, np.clip(m[:, ::-1], 0, 1)
    edge = cv2.GaussianBlur(np.clip(m - np.roll(m, 5, axis=0), 0, 1), (0, 0), 2)[..., None]
    r = bare_stone(r * 255).astype(np.float32) / 255
    r = np.clip(r * 1.6 + 0.03, 0, 1) + edge * np.array([0.2, 0.22, 0.29], np.float32)
    colour, share = spec["haze"]
    depth = share * (0.5 + 0.5 * np.linspace(0, 1, size[1], dtype=np.float32))[:, None, None]
    r = r * (1 - depth) + rgb(colour) * depth
    rows, cols = min(size[1], H - top), min(size[0], W - left)
    part, k = x[top : top + rows, left : left + cols], m[:rows, :cols, None]
    part[:] = part * (1 - k) + r[:rows, :cols] * k
    return x


def flood(x: np.ndarray, spec: dict) -> np.ndarray:
    """Turn everything below the horizon into still water that mirrors the painting above it (float, 0 to 1).

    The ripples live on a flat plane seen in perspective, so they are fine at the horizon and broad at the feet, and they
    smear the mirror mostly up and down, as real water does. The mirror weakens toward the viewer into the water's own colour.
    """
    horizon = spec["horizon"]
    rng = np.random.default_rng(spec.get("seed", 4))
    below = np.arange(H - horizon, dtype=np.float32)[:, None] + 1.5
    depth = 9000 / below
    across = (np.arange(W, dtype=np.float32)[None] - W / 2) * depth / 420

    def ripples(size_x: float, size_z: float) -> np.ndarray:
        """Smooth noise on the water plane, about -1 to 1; it fades where a ripple is finer than a pixel row."""
        n = 256
        tile = cv2.GaussianBlur(np.tile(rng.normal(0, 1, (n, n)).astype(np.float32), (3, 3)), (0, 0), 1.6)[n : 2 * n, n : 2 * n]
        tile /= tile.std() * 2
        u, v = across / size_x, np.repeat(depth / size_z, W, axis=1)
        value = cv2.remap(tile, np.mod(u, n).astype(np.float32), np.mod(v, n).astype(np.float32), cv2.INTER_LINEAR, borderMode=cv2.BORDER_WRAP)
        return value * np.clip(size_z * below**2 / 9000 / 0.6, 0, 1)

    long, short = ripples(9.0, 1.1), ripples(3.0, 0.35)
    wave = (0.65 * long + 0.35 * short) * spec.get("swell", 1.0)
    xx = np.repeat(np.arange(W, dtype=np.float32)[None], H - horizon, axis=0)
    mirror = np.zeros((H - horizon, W, 3), np.float32)
    shifts = np.linspace(-1, 1, 7, dtype=np.float32)
    for shift in shifts:
        rows = horizon - (1 + wave * 0.30 + shift * 0.05) * spec.get("squash", 1.0) * below - 2
        mirror += cv2.remap(x, xx + wave * 0.05 * below, np.clip(np.abs(rows), 0, horizon - 1), cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT_101)
    mirror /= len(shifts)
    colour, near, far = spec["water"]
    strength = near + (far - near) * np.exp(-below / 90)
    water = mirror * strength[..., None] + rgb(colour) * (1 - strength[..., None])
    # each ripple's far slope catches the bright haze over the horizon
    colour, share = spec["glint"]
    crest = np.clip(wave - 0.35, 0, 1) * share * np.exp(-below / 170)
    water = water * (1 - crest[..., None]) + rgb(colour) * crest[..., None]
    out = x.copy()
    y = np.arange(H, dtype=np.float32)
    # a painting that already has water keeps it down to `join`; the computed water carries it on under the feet
    start, full = spec.get("join", [horizon - 1, horizon])
    k = smooth((y[horizon:] - start) / (full - start))[:, None, None]
    out[horizon:] = out[horizon:] * (1 - k) + water * k
    colour, share = spec["haze"]
    k = (share * np.where(y < horizon, np.exp((y - horizon) / 26), np.exp((horizon - y) / 15)))[:, None, None]
    return out * (1 - k) + rgb(colour) * k


def finish(source: Path, spec: dict) -> np.ndarray:
    if "sky" in spec:
        x = over_void(source, spec).astype(np.float32) / 255
    else:
        img = mend(read(source, spec["src"]), spec.get("mend", []))
        img = shear(img, spec.get("shear", []))
        if "bare" in spec:
            img = bare_rocks(img, spec["bare"])
        for rock in spec.get("recede", []):
            img = recede(img, rock)
        if "view" in spec:
            img = img[:, spec["view"][0] : spec["view"][1]]
        if spec.get("flip"):
            img = img[:, ::-1].copy()
        if "soften" in spec:
            img = soften(img, spec["soften"])
        if "brush" in spec:
            img = brush(img, *spec["brush"])
        if "violet" in spec:
            img = deepen_violet(img, spec["violet"])
        if "bring" in spec:
            # after the brushwork, so that a fine pattern such as scales survives
            img = bring(img, source, spec["bring"], spec.get("view", [0, img.shape[1]]))
        x = fit(calm_specks(img), spec["ground"], spec.get("top", HEADER), spec.get("keep", 14)).astype(np.float32) / 255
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
    if "dye" in spec:
        x = dye(x, *spec["dye"])
    if "far" in spec:
        colour, share, top, bottom = spec["far"]
        y = np.arange(H, dtype=np.float32)
        k = (smooth((y - top) / 120) * smooth((bottom - y) / 30) * share)[:, None, None]
        x = x * (1 - k) + rgb(colour) * k
    if "strikes" in spec:
        x = strikes(x, spec["strikes"])
    if "arcs" in spec:
        x = cloud_lightning(x, spec["arcs"])
    if "seat" in spec:
        x = floating_seat(x, source, spec["seat"])
    if "patch" in spec:
        # stray pieces left at the top by the mirrored edge, in output pixels; the lake must not mirror them either
        x = mend((np.clip(x, 0, 1) * 255).astype(np.uint8), spec["patch"]).astype(np.float32) / 255
    if "lake" in spec:
        x = flood(x, spec["lake"])
    if "cap" in spec:
        x = hold_highlights(x, spec["cap"])
    if "gleam" in spec:
        x = gleam(x, *spec["gleam"])
    if "sun" in spec:
        x = kindle(x, spec["sun"])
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
