"""Finish the opened boss backdrops: the pictures that show a wider place behind a large boss. Also layer 1's forest above ground.

Usage: python open_backdrop.py <painting dir> <reference dir> <out dir> [name ...]

<painting dir>   the ComfyUI paintings, <name>.jpg or .png, 1920x1088
<reference dir>  the backdrops these replace, <name>.png: brightness, contrast and colour are matched to them

No image generation: the same input gives the same output. The prompts and seeds are in art_document/briefs/backdrops.md.
"""
import sys
from pathlib import Path

import cv2
import numpy as np

from finish_backdrop import brush, mend, smooth, soften

W, H = 1920, 1080
YY, XX = np.mgrid[0:H, 0:W].astype(np.float32)
LUMA = np.array([0.299, 0.587, 0.114], np.float32)
SCENE = slice(80, 600)  # the rows the tone is matched over
HORIZON = 736  # where the battle's dark earth begins (BattleLayout.HorizonY)
EARTH = np.array([16, 20, 29], np.float32)
EARTH_AT, EARTH_DARK = [0, 0.16, 0.42, 1], [0.12, 0.40, 0.78, 0.92]  # BackdropArt.cs, the plain layers

# mend: small specks to paint out. across: larger blots on plain ground, redrawn from what lies left and right of them.
PICTURES = {
    "layer-1": {
        "mend": [[1352, 68, 1382, 142], [284, 14, 306, 162], [1424, 564, 1540, 616], [550, 544, 606, 564], [556, 624, 586, 640], [142, 702, 170, 720], [720, 650, 766, 664], [750, 732, 800, 754], [1606, 638, 1634, 652]],
        "across": [(600, 762, 850, 842), (452, 572, 540, 628), (770, 648, 860, 684), (1160, 830, 1300, 890), (1740, 672, 1880, 712), (795, 712, 1050, 760)],
    },
    "layer-1-boss": {
        "mend": [[1868, 674, 1888, 688], [1485, 750, 1520, 764], [1790, 768, 1802, 778], [1250, 64, 1262, 78], [886, 346, 898, 358]],
    },
    "layer-2-boss": {
        "mend": [[640, 775, 668, 800], [1780, 640, 1836, 672], [1488, 680, 1580, 706]],
        "across": [(870, 150, 1020, 350), (0, 716, 545, 870)],
    },
    "layer-3-boss": {"mend": [[122, 476, 148, 548]], "across": [(585, 725, 1190, 850)]},
    "layer-4-boss": {"mend": [[676, 648, 766, 680]], "across": [(600, 752, 745, 845)]},
    "layer-6-boss": {"mend": [[1280, 232, 1306, 256], [964, 612, 986, 624], [1694, 16, 1710, 32]]},
}


def blur(img: np.ndarray, reach: float) -> np.ndarray:
    return cv2.GaussianBlur(img, (0, 0), reach)


def grey(img: np.ndarray) -> np.ndarray:
    return (img @ LUMA)[..., None]


def relight(img: np.ndarray, light: np.ndarray) -> np.ndarray:
    return img * (light / np.maximum(grey(img), 1))


def carry_across(img: np.ndarray, x0: int, y0: int, x1: int, y1: int, fade: int = 30) -> np.ndarray:
    a = img.astype(np.float32)
    right = a[:, x1 : x1 + 24].mean(1, keepdims=True)
    from_edge = x0 <= 10
    left = right if from_edge else blur(a[:, max(0, x0 - 24) : x0 + 1], 3).mean(1, keepdims=True)
    if from_edge:
        k = smooth((x1 + fade - XX) / fade) * smooth((YY - y0 + fade) / fade) * smooth((y1 + fade - YY) / fade)
    else:
        k = smooth(np.minimum.reduce([XX - x0 + fade, x1 + fade - XX, YY - y0 + fade, y1 + fade - YY]) / fade)
    t = np.clip((XX - x0) / (x1 - x0), 0, 1)[..., None]
    fill = blur((left * (1 - t) + right * t).astype(np.float32), 2)
    grain = np.random.default_rng(1).normal(0, 1, (H, W, 1)).astype(np.float32) * 1.2
    k = k[..., None]
    return np.clip(a * (1 - k) + (fill + grain) * k, 0, 255).astype(np.uint8)


def cool_red_twigs(img: np.ndarray) -> np.ndarray:
    a = img.astype(np.float32)
    red = np.clip((a[..., 0] - a[..., 2] - 2) / 10, 0, 1) * (XX < 240) * (YY > 400)
    k = blur(cv2.dilate(red.astype(np.float32), np.ones((9, 9), np.uint8)), 3)[..., None]
    return np.clip(a * (1 - k) + blur(a, 14) * 0.9 * k, 0, 255).astype(np.uint8)


def match(img: np.ndarray, reference: np.ndarray) -> np.ndarray:
    a, b = img.astype(np.float32), reference.astype(np.float32)
    here, there = grey(a[SCENE]), grey(b[SCENE])
    gain = min(1.5, there.std() / here.std())
    light = np.clip((grey(a) - here.mean()) * gain + here.mean() * 0.6 + there.mean() * 0.4, 2, 255)
    lit = relight(a, np.where(light > 205, 205 + (light - 205) * 0.5, light))
    colour = lambda i: (i.max(2) - i.min(2))[SCENE].mean()
    base = grey(lit)
    lit = base + (lit - base) * np.clip(colour(b) / max(1, colour(lit)), 0.85, 1.3)
    up = np.clip((660 - YY) / 130, 0, 1)[..., None]
    return np.clip(a * (1 - up) + lit * up, 0, 255).astype(np.uint8)


def hide_earth_step(img: np.ndarray) -> np.ndarray:
    """The game's dark earth starts at 12 % at once, which shows as a line across mist: lighten the picture to fade it in."""
    y = np.arange(H)
    dark = np.interp((y - HORIZON) / (H - HORIZON), EARTH_AT, EARTH_DARK) * (y >= HORIZON)
    eased = np.where(y < HORIZON, 0, dark * smooth((y - HORIZON) / 110))
    dark, eased = dark[:, None, None], eased[:, None, None]
    return np.clip((img * (1 - eased) + EARTH * (eased - dark)) / (1 - dark), 0, 255).astype(np.uint8)


def finish_first(img: np.ndarray) -> np.ndarray:
    a = soften(brush(img, 7, 0.45), 0.4).astype(np.float32)
    light = np.clip((grey(a) - 22) * 1.36 + 3, 0, 255)
    lit = relight(a, np.where(light > 150, 150 + (light - 150) * 0.8, light))
    base = grey(lit)
    lit = base + (lit - base) * 0.96
    up = np.clip((640 - YY) / 120, 0, 1)[..., None]
    return np.clip(a * (1 - up) + lit * up, 0, 255).astype(np.uint8)


def finish(name: str, painting: np.ndarray, reference: np.ndarray) -> np.ndarray:
    img = painting[:H].copy()
    for box in PICTURES[name].get("across", []):
        img = carry_across(img, *box)
    img = mend(img, PICTURES[name]["mend"])
    if name == "layer-1-boss":  # approved before the matching and the earth step were worked out
        return finish_first(img)
    if name == "layer-1":  # the paint as thick as in the boss picture of the same forest
        a = match(soften(brush(img, 9, 0.5), 0.3), reference).astype(np.float32)
        light = np.clip((grey(a) - 30) * 1.42 + 20, 2, 255)  # clear daylight: the sun and the sky between the trunks carry it
        lit = relight(a, np.where(light > 200, 200 + (light - 200) * 0.5, light))
        lit *= 1 + smooth((light - 110) / 90) * np.array([0.05, 0.03, -0.05], np.float32)
        up = np.clip((690 - YY) / 150, 0, 1)[..., None]
        # no hide_earth_step: this fight is shown nearer (BattleCamera), and the steps would no longer lie on each other
        return np.clip(a * (1 - up) + lit * up, 0, 255).astype(np.uint8)
    if name == "layer-4-boss":
        img = cool_red_twigs(img)
    out = match(soften(brush(img, 7, 0.4), 0.3), reference).astype(np.float32)
    if name == "layer-2-boss":  # warm the stone and let the near columns stand out from the haze
        up = np.clip((700 - YY) / 130, 0, 1)[..., None]
        out = out * (1 - up) + relight(out, np.clip((grey(out) - 88) * 1.28 + 86, 4, 225)) * up
        out *= np.array([1.0, 0.995, 0.955], np.float32)
    if name == "layer-4-boss":  # the violet light on the ground of the picture it replaces
        glow = np.exp(-(((XX - 1000) / 620) ** 2) - ((YY - 625) / 75) ** 2)[..., None]
        out += glow * np.array([30, 14, 42], np.float32) * (0.5 + grey(out) / 110)
    return hide_earth_step(out)


def main() -> None:
    paintings, references, target = (Path(p) for p in sys.argv[1:4])
    target.mkdir(parents=True, exist_ok=True)
    for name in sys.argv[4:] or PICTURES:
        source = next(p for p in (paintings / f"{name}.jpg", paintings / f"{name}.png") if p.exists())
        painting, reference = (cv2.imread(str(p))[..., ::-1] for p in (source, references / f"{name}.png"))
        cv2.imwrite(str(target / f"{name}.png"), finish(name, painting, reference)[..., ::-1])


if __name__ == "__main__":
    main()
