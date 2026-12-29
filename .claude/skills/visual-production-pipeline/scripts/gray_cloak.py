"""主人公の青い外套と肩の布だけを、くすんだ灰色に塗り替える（#772）。

使い方: python gray_cloak.py <青い外套の絵のフォルダー> <出力フォルダー>
要るもの: numpy、opencv-python-headless

入力は chr_swordsman_idle_stand.png と、cut_swordsman_rig.py が切った chr_swordsman_rig_<部品>.png です。
先に部品へ切ってから塗り替えます。cut_swordsman_rig.py は、鍔に残った布を青さで見分けて外すためです。
"""
import glob, os, sys, numpy as np, cv2

# 塗り替えない紺の胴着の輪郭。1152 x 1536 の立ち絵の px
TUNIC = ((527,663),(617,660),(613,807),(667,1060),(573,1037),(527,1027),(480,1060),(440,1107),(383,1100),(403,1033),(433,940),(460,853),(477,833),(472,753),(490,733))
# 部品の左上の位置。cut_swordsman_rig.py が表示する値と、FigureRig.cs の Parts と同じ
OFFSET = {'sword': (417, 93), 'forel': (372, 675), 'forer': (539, 712), 'upl': (371, 660), 'upr': (599, 664), 'head': (387, 410), 'headhit': (387, 410), 'lantern': (461, 809), 'body': (272, 593)}
LIFT = 1.12   # 青を抜くと沈んで見えるので、少し明るくする
TINT = np.array([.975, 1.0, 1.02], np.float32)   # B, G, R。わずかに温かい灰色

def ramp(x, a, b): return np.clip((x - a) / (b - a), 0, 1)

def gray(im, off=(0, 0)):
    f = im[..., :3].astype(np.float32) / 255
    h = cv2.cvtColor(f, cv2.COLOR_BGR2HSV); hue = cv2.GaussianBlur(h[..., 0], (0, 0), 1)
    blue = ((hue > 165) & (hue < 262)) * ramp(h[..., 1], .05, .12)
    tunic = np.zeros(im.shape[:2], np.float32)
    cv2.fillPoly(tunic, [np.array(TUNIC, np.int32) - np.array(off, np.int32)], 1)
    w = cv2.GaussianBlur((blue * (1 - cv2.GaussianBlur(tunic, (0, 0), 1.2))).astype(np.float32), (0, 0), .8)[..., None]
    luma = (f @ np.array([.114, .587, .299], np.float32))[..., None]
    out = im.copy(); out[..., :3] = (((f * (1 - w) + np.clip(luma * LIFT, 0, 1) * TINT * w) * 255) + .5).clip(0, 255)
    return out

if __name__ == '__main__':
    src, dst = sys.argv[1], sys.argv[2]; os.makedirs(dst, exist_ok=True)
    for p in sorted(glob.glob(f'{src}/chr_swordsman_*.png')):
        name = os.path.basename(p); part = name[len('chr_swordsman_rig_'):-4] if '_rig_' in name else None
        cv2.imwrite(f'{dst}/{name}', gray(cv2.imread(p, cv2.IMREAD_UNCHANGED), OFFSET[part] if part else (0, 0))); print(name)
