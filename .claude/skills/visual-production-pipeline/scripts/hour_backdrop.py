"""Turn a finished battle backdrop into the same place at another hour: layers 1-4 by night, layer 6 by day.

Usage: python hour_backdrop.py <dir of the finished 1920x1080 backdrops> <out dir> <dir of the day skies and masks> [name ...]

Only the light, the colours and layer 6's sky change: every stone, root and the ground stay where they are, so the fight's
layout holds. The same input gives the same output. Writes <name>-night.png or <name>-day.png.

Per night picture:
  shade, light  the colours the darks and the lights lean to
  lean          how far they lean there (1 = one colour, 0 = the day's own colours)
  dim           brightness kept in the middle tones
  depth         how much faster the darks fall than the lights
  pools         [x, y, half width, half height, hex, share]: cold light that lies on mist and ground, behind the figures
  haze          [x, y, half width, half height, hex, share]: thin banks of coloured mist on the far floor (layer 2's miasma)
  glints        [x, y, radius, hex, share]: small things that shine in the dark
  keep          share of its own colour and light that a saturated violet crystal keeps, so it seems to glow
"""
import sys
from pathlib import Path

import cv2
import numpy as np

from finish_backdrop import H, W, rgb, smooth
from open_backdrop import EARTH, EARTH_AT, EARTH_DARK, HORIZON

YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)
LUMA = np.array([0.299, 0.587, 0.114], np.float32)

NIGHT = {
    "layer-1": dict(
        shade="#0d1e3a", light="#9cc6f6", lean=0.78, dim=0.56, depth=1.35,
        pools=[[1260, 500, 430, 130, "#3f6a86", 0.34], [700, 260, 300, 240, "#5f86ac", 0.16], [760, 640, 520, 70, "#4f7396", 0.2]],
        glints=[[128, 640, 14, "#7fe0cf", 0.8], [300, 590, 10, "#7fe0cf", 0.7], [690, 520, 9, "#7fe0cf", 0.6], [1010, 545, 11, "#7fe0cf", 0.7], [1330, 548, 9, "#7fe0cf", 0.6], [1650, 560, 13, "#7fe0cf", 0.7], [1690, 596, 8, "#7fe0cf", 0.6]],
    ),
    "layer-1-boss": dict(
        shade="#0d1e3a", light="#a8cdf4", lean=0.7, dim=0.7, depth=1.3,
        pools=[[1400, 380, 480, 260, "#4a7390", 0.36], [820, 300, 360, 260, "#5f86ac", 0.2], [1000, 590, 620, 70, "#4f7396", 0.2]],
        glints=[[70, 560, 16, "#7fe0cf", 0.8], [126, 580, 10, "#7fe0cf", 0.6], [330, 520, 12, "#7fe0cf", 0.7], [690, 490, 8, "#7fe0cf", 0.6], [1690, 560, 12, "#7fe0cf", 0.7], [1830, 590, 15, "#7fe0cf", 0.8]],
    ),
    "layer-2": dict(
        shade="#141c3e", light="#b4caf0", lean=0.74, dim=0.5, depth=1.55,
        pools=[[1300, 560, 460, 90, "#6a88c0", 0.26], [1330, 330, 420, 260, "#48609a", 0.14]],
        haze=[[700, 575, 300, 34, "#8a5ad0", 0.3], [1010, 600, 260, 26, "#8a5ad0", 0.24], [250, 590, 260, 40, "#7a4cc0", 0.24]],
        sky=dict(outline=[[1290, 210], [1300, 130], [1350, 60], [1420, 15], [1500, 0], [1700, 0], [1775, 190], [1560, 250], [1290, 265]], above=0.56, colour="#1a2340", stars=46),
    ),
    "layer-2-boss": dict(
        shade="#141c3e", light="#a9c0ea", lean=0.76, dim=0.62, depth=1.45,
        pools=[[960, 440, 340, 260, "#5070ac", 0.24], [1480, 400, 330, 260, "#5a76ac", 0.22], [960, 620, 700, 60, "#5070ac", 0.16]],
        haze=[[960, 590, 330, 34, "#8a5ad0", 0.3], [560, 610, 260, 34, "#7a4cc0", 0.26], [1400, 612, 240, 26, "#7a4cc0", 0.16]],
    ),
    "layer-3": dict(
        shade="#061c34", light="#86d4ee", lean=0.74, dim=0.66, depth=1.4,
        pools=[[1180, 560, 620, 80, "#2c84a8", 0.3], [1300, 420, 420, 200, "#1f6488", 0.24]],
    ),
    "layer-3-boss": dict(
        shade="#061c34", light="#86d4ee", lean=0.74, dim=0.64, depth=1.42,
        pools=[[960, 520, 420, 130, "#2c84a8", 0.24], [900, 640, 800, 60, "#2c84a8", 0.2]],
    ),
    "layer-4": dict(
        shade="#131034", light="#9ca8ff", lean=0.68, dim=0.72, depth=1.25, keep=0.55,
        pools=[[1350, 590, 480, 70, "#5a48b8", 0.3], [1300, 430, 420, 200, "#3c3484", 0.3], [300, 480, 260, 160, "#6a4cc8", 0.2], [960, 500, 200, 120, "#6a4cc8", 0.2]],
    ),
    "layer-4-boss": dict(
        shade="#131034", light="#9ca8ff", lean=0.74, dim=0.66, depth=1.26, keep=0.5,
        pools=[[1020, 480, 420, 180, "#3a46a4", 0.3], [1000, 640, 620, 60, "#4450b8", 0.26], [340, 380, 160, 220, "#6a4cc8", 0.2]],
    ),
}

# Per day picture: the sky is painted anew (ComfyUI, prompts in briefs/backdrops.md), the rock is only relit.
DAY = {
    "layer-6": dict(
        shade="#343f50", light="#e2e5e6", lean=0.8, lift=0.88, gain=1.5, sky_gain=1.18,
        pools=[[520, 560, 560, 90, "#d8d4c4", 0.14], [1300, 560, 700, 90, "#a9b2b0", 0.08]],
    ),
    "layer-6-boss": dict(
        shade="#343f50", light="#e2e5e6", lean=0.8, lift=0.88, gain=1.45, sky_gain=1.16,
        pools=[[930, 470, 420, 200, "#e2dece", 0.16], [950, 600, 800, 80, "#a9b2b0", 0.1]],
    ),
}


def earth(img: np.ndarray, back: bool) -> np.ndarray:
    """Take out (back) or put in what open_backdrop.hide_earth_step adds against the game's dark earth."""
    y = np.arange(H)
    dark = np.interp((y - HORIZON) / (H - HORIZON), EARTH_AT, EARTH_DARK) * (y >= HORIZON)
    eased = np.where(y < HORIZON, 0, dark * smooth((y - HORIZON) / 110))
    dark, eased = dark[:, None, None], eased[:, None, None]
    if back:
        return np.clip((img * (1 - dark) - EARTH * (eased - dark)) / (1 - eased), 0, 255)
    return np.clip((img * (1 - eased) + EARTH * (eased - dark)) / (1 - dark), 0, 255)


def inside(outline: list, fade: float) -> np.ndarray:
    mask = np.zeros((H, W), np.float32)
    cv2.fillPoly(mask, [np.array(outline, np.int32)], 1)
    return cv2.GaussianBlur(mask, (0, 0), fade)


def night_sky(out: np.ndarray, light: np.ndarray, outline: list, above: float, colour: str, stars: int) -> np.ndarray:
    """Where the day shows bright open sky (lighter than `above`) inside the outline: deep blue, with a few stars."""
    open_sky = smooth((cv2.GaussianBlur(light, (0, 0), 2) - above) / 0.06) * inside(outline, 2)
    out = out * (1 - open_sky[..., None]) + rgb(colour) * (0.8 + 0.5 * YY / 260)[..., None] * open_sky[..., None]
    rng = np.random.default_rng(3)
    (x0, y0), (x1, y1) = np.min(outline, 0), np.max(outline, 0)
    for x, y, size in zip(rng.uniform(x0, x1, stars), rng.uniform(y0, y1, stars), rng.uniform(0.7, 1.5, stars)):
        if open_sky[int(y), int(x)] > 0.9:
            out = out + (np.exp(-(((XX - x) ** 2 + (YY - y) ** 2) / size**2)) * 0.5 * size)[..., None] * rgb("#dfe8ff")
    return out


def painted_sky(sky_dir: Path, name: str) -> tuple:
    """The painted sky and where it goes. Stretched and moved down, so that its own cliffs stay behind the real ones."""
    sky = cv2.imread(str(sky_dir / f"{name}-sky.jpg"))[..., ::-1]
    sky = cv2.resize(sky, (W, round(H * 1.1)), interpolation=cv2.INTER_CUBIC)
    sky = cv2.copyMakeBorder(sky, 40, 0, 0, 0, cv2.BORDER_REFLECT)[:H].astype(np.float32) / 255  # behind the header
    mask = cv2.imread(str(sky_dir / f"{name}-mask.png"), cv2.IMREAD_GRAYSCALE)
    # one step into the rock: its edge still carries the glow of the night's lightning
    mask = cv2.dilate(mask, np.ones((3, 3), np.uint8)).astype(np.float32) / 255
    return sky, cv2.GaussianBlur(mask, (0, 0), 1.1)[..., None]


def daylight(x: np.ndarray, spec: dict, gain: float) -> tuple:
    light = (x @ LUMA)[..., None]
    high = np.clip(gain * light ** spec["lift"], 0, 1)
    t = smooth(high / 0.85)
    tone = rgb(spec["shade"]) * (1 - t) + rgb(spec["light"]) * t
    tone = tone / np.maximum((tone @ LUMA)[..., None], 1e-3) * high
    return tone * spec["lean"] + x / np.maximum(light, 1e-3) * high * (1 - spec["lean"]), high


def day(img: np.ndarray, spec: dict, sky: np.ndarray, where: np.ndarray) -> np.ndarray:
    x = img / 255
    out, high = daylight(x, spec, spec["gain"])
    for px, py, half_w, half_h, colour, share in spec["pools"]:
        k = np.exp(-(((XX - px) / half_w) ** 2) - ((YY - py) / half_h) ** 2)[..., None] * share
        out = out * (1 - k) + k * rgb(colour) * (0.4 + high)
    out = out * (1 - where) + daylight(sky, spec, spec["sky_gain"])[0] * where
    # the ground below the feet stays as dark as at night: the panels and the buttons stand there
    down = smooth((YY - 640) / 260)[..., None]
    return np.clip(out * (1 - down) + (x * 1.1) * down, 0, 1) * 255


def night(img: np.ndarray, spec: dict) -> np.ndarray:
    x = img / 255
    light = (x @ LUMA)[..., None]
    # the eye in the dark: middle tones fall, the brightest spots stay, colour drains towards blue
    low = spec["dim"] * light ** spec["depth"] * (1 + 0.45 * light)
    shade, glow = rgb(spec["shade"]), rgb(spec["light"])
    tone = shade * (1 - smooth(low / 0.7)) + glow * smooth(low / 0.7)
    tone = tone / np.maximum((tone @ LUMA)[..., None], 1e-3) * low
    own = x / np.maximum(light, 1e-3) * low
    out = tone * spec["lean"] + own * (1 - spec["lean"])
    if "keep" in spec:
        violet = smooth((np.minimum(x[..., 0], x[..., 2]) - x[..., 1] - 0.07) / 0.14)[..., None] * smooth((light - 0.2) / 0.3)
        out = out + (x * (1 - 0.35 * smooth((light - 0.5) / 0.4)) - out) * violet * spec["keep"]
    if "sky" in spec:
        out = night_sky(out, light[..., 0], **spec["sky"])
    for px, py, half_w, half_h, colour, share in spec["pools"]:
        k = np.exp(-(((XX - px) / half_w) ** 2) - ((YY - py) / half_h) ** 2)[..., None] * share
        out = out + k * rgb(colour) * (0.35 + 1.6 * low)
    for px, py, half_w, half_h, colour, share in spec.get("haze", []):
        # torn by a slow wave, so it reads as drifting mist and not as a lamp on the floor
        torn = 0.62 + 0.38 * np.sin(XX / 61 + py) * np.sin(XX / 143 + 1.3) * np.cos((YY - py) / 15 + XX / 210)
        k = (np.exp(-(((XX - px) / half_w) ** 2) - ((YY - py) / half_h) ** 2) * torn)[..., None] * share
        out = out * (1 - k) + k * rgb(colour) * (0.5 + 1.2 * low)
    for px, py, radius, colour, share in spec.get("glints", []):
        d = np.hypot(XX - px, YY - py)
        k = (np.exp(-((d / (radius * 0.35)) ** 2)) + 0.28 * np.exp(-((d / (radius * 2.4)) ** 2)))[..., None] * share
        out = 1 - (1 - out) * (1 - k * rgb(colour))
    return np.clip(out, 0, 1) * 255


def main() -> None:
    source, target, sky_dir = map(Path, sys.argv[1:4])
    target.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[4:] or [*NIGHT, *DAY]:
        img = cv2.imread(str(source / f"{name}.png"))[..., ::-1].astype(np.float32)
        eased = name.endswith("-boss") and name != "layer-1-boss"  # finished by hide_earth_step
        if eased:
            img = earth(img, back=True)
        hour = "night" if name in NIGHT else "day"
        out = night(img, NIGHT[name]) if hour == "night" else day(img, DAY[name], *painted_sky(sky_dir, name))
        if eased:
            out = earth(out, back=False)
        cv2.imwrite(str(target / f"{name}-{hour}.png"), np.round(out).astype(np.uint8)[..., ::-1])


if __name__ == "__main__":
    main()
