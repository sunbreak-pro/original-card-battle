"""Enlarge finished backdrops by 1.5 (1920x1080 to 2880x1620) without moving or recolouring anything.

Usage: python enlarge_backdrop.py <source dir> <weights.pth> <out dir> <name> [name ...]
Weights: realesr-general-x4v3.pth from the Real-ESRGAN v0.2.5.0 release on GitHub (BSD-3-Clause).
Needs numpy, opencv-python, onnx and onnxruntime.
"""

import collections
import pickle
import sys
import zipfile
from pathlib import Path

import cv2
import numpy as np
import onnx
import onnxruntime as ort
from onnx import TensorProto, helper, numpy_helper

W, H = 2880, 1620
TILE, PAD = 320, 24
# How much of the network's fine detail replaces plain resampling; all of it turns brushwork into plastic.
SHARE = 0.75


def rebuild(storage, offset, size, stride, *_):
    assert list(stride) == [int(np.prod(size[i + 1 :])) for i in range(len(size))]
    return storage[offset : offset + int(np.prod(size))].reshape(size).astype(np.float32)


class TensorsOnly(pickle.Unpickler):
    """A .pth file is a pickle, which can run code; this accepts nothing but tensors."""

    allowed = {
        ("torch._utils", "_rebuild_tensor_v2"): rebuild,
        ("collections", "OrderedDict"): collections.OrderedDict,
        ("torch", "FloatStorage"): np.float32,
        ("torch", "HalfStorage"): np.float16,
    }

    def __init__(self, archive: zipfile.ZipFile, root: str):
        super().__init__(archive.open(root))
        self.archive, self.base = archive, root.removesuffix("data.pkl")

    def find_class(self, module, name):
        return self.allowed[(module, name)]

    def persistent_load(self, pid):
        return np.frombuffer(self.archive.read(f"{self.base}data/{pid[2]}"), pid[1])


def load_net(weights: Path) -> ort.InferenceSession:
    """The network is a chain of convolutions and PReLUs, so ONNX can hold it without PyTorch."""
    with zipfile.ZipFile(weights) as archive:
        root = next(n for n in archive.namelist() if n.endswith("data.pkl"))
        state = TensorsOnly(archive, root).load()
    state = state.get("params_ema", state.get("params", state))
    held, nodes, x = [], [], "in"
    for i in sorted({int(k.split(".")[1]) for k in state}):
        w = state[f"body.{i}.weight"]
        if w.ndim == 4:
            held += [numpy_helper.from_array(w, f"w{i}"), numpy_helper.from_array(state[f"body.{i}.bias"], f"b{i}")]
            nodes.append(helper.make_node("Conv", [x, f"w{i}", f"b{i}"], [f"x{i}"], pads=[1] * 4))
        else:
            held.append(numpy_helper.from_array(w.reshape(-1, 1, 1), f"w{i}"))
            nodes.append(helper.make_node("PRelu", [x, f"w{i}"], [f"x{i}"]))
        x = f"x{i}"
    held.append(numpy_helper.from_array(np.array([1, 1, 4, 4], np.float32), "scale"))
    nodes += [
        helper.make_node("DepthToSpace", [x], ["fine"], blocksize=4, mode="CRD"),
        helper.make_node(
            "Resize", ["in", "", "scale"], ["flat"],
            mode="nearest", nearest_mode="floor", coordinate_transformation_mode="asymmetric",
        ),
        helper.make_node("Add", ["fine", "flat"], ["out"]),
    ]
    ends = [helper.make_tensor_value_info(n, TensorProto.FLOAT, [1, 3, None, None]) for n in ("in", "out")]
    graph = helper.make_graph(nodes, "upscale", ends[:1], ends[1:], held)
    model = helper.make_model(graph, opset_imports=[helper.make_opsetid("", 17)], ir_version=9)
    return ort.InferenceSession(model.SerializeToString(), providers=["CPUExecutionProvider"])


def detail(net, img: np.ndarray) -> np.ndarray:
    """The network's fourfold picture, tile by tile, brought down to the output size."""
    h, w = img.shape[:2]
    big = np.zeros((h * 4, w * 4, 3), np.float32)
    edge = cv2.copyMakeBorder(img, PAD, PAD, PAD, PAD, cv2.BORDER_REFLECT_101)
    for y in range(0, h, TILE):
        for x in range(0, w, TILE):
            th, tw = min(TILE, h - y), min(TILE, w - x)
            part = edge[y : y + th + 2 * PAD, x : x + tw + 2 * PAD]
            out = net.run(None, {"in": part.transpose(2, 0, 1)[None]})[0][0].transpose(1, 2, 0)
            big[y * 4 : (y + th) * 4, x * 4 : (x + tw) * 4] = out[PAD * 4 : (PAD + th) * 4, PAD * 4 : (PAD + tw) * 4]
    return cv2.resize(big, (W, H), interpolation=cv2.INTER_AREA)


def enlarge(net, img: np.ndarray) -> np.ndarray:
    plain = cv2.resize(img, (W, H), interpolation=cv2.INTER_CUBIC)
    fine = detail(net, img)
    # Broad light and colour come from the finished picture; only the fine part comes from the network.
    fine += cv2.GaussianBlur(plain - fine, (0, 0), 5)
    out = plain * (1 - SHARE) + fine * SHARE
    # The network takes canvas grain and faint stars for noise; put back whatever the smaller picture still has.
    small = (img.shape[1], img.shape[0])
    for _ in range(2):
        lost = img - cv2.resize(out, small, interpolation=cv2.INTER_AREA)
        out = out + cv2.resize(lost, (W, H), interpolation=cv2.INTER_CUBIC)
    return np.clip(out, 0, 1)


def main() -> None:
    source, target = Path(sys.argv[1]), Path(sys.argv[3])
    target.mkdir(parents=True, exist_ok=True)
    net = load_net(Path(sys.argv[2]))
    for name in sys.argv[4:]:
        img = cv2.imread(str(source / f"{name}.png"))[..., ::-1].astype(np.float32) / 255
        out = (enlarge(net, img) * 255 + 0.5).astype(np.uint8)
        cv2.imwrite(str(target / f"{name}.png"), out[..., ::-1])
        print(name, out.shape)


if __name__ == "__main__":
    main()
