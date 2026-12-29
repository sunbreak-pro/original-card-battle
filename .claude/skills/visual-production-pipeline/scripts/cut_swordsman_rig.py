"""八相の立ち絵 1 枚を、FigureRig が動かす 9 つの部品に切る（#772）。

使い方: python cut_swordsman_rig.py <chr_swordsman_idle_stand.png> <出力フォルダー>
要るもの: numpy、opencv-python-headless

座標は 1152 x 1536 の立ち絵の px です。絵を描き直したら、下の輪郭をすべて引き直します。
最後に表示する切り出しの位置と大きさは、FigureRig.cs の Parts と同じでなければなりません。
"""
import sys, numpy as np, cv2
SRC, OUT = sys.argv[1], sys.argv[2]
im = cv2.imread(SRC, cv2.IMREAD_UNCHANGED); H, W = im.shape[:2]
bgr = im[..., :3].astype(np.float32); al = im[..., 3].astype(np.float32) / 255
def poly(*p, f=0, s=4):
    m = np.zeros((H, W), np.uint8)
    cv2.fillPoly(m, [np.round(np.array(p) * 16).astype(np.int32)], 255, cv2.LINE_AA, 4)
    m = m.astype(np.float32) / 255
    return cv2.GaussianBlur(m, (0, 0), f) if f else m
U = np.maximum
blade = poly((421,90),(431,90),(452,150),(486,372),(497,440),(508,497),(518,560),(528,628),(532,640),(500,641),(497,612),(484,545),(478,497),(470,440),(452,340),(416,150))
blade = cv2.GaussianBlur(cv2.erode(blade, np.ones((3, 3))), (0, 0), .6)
guard = poly((474,642),(480,640),(512,632),(516,624),(530,624),(534,633),(553,632),(557,638),(550,643),(533,647),(532,660),(510,662),(505,650),(484,653),(476,651))
grip = poly((508,658),(531,657),(534,682),(516,684))
hands = poly((531,664),(539,667),(540,674),(535,680),(545,683),(546,712),(541,719),(546,738),(544,763),(523,764),(516,748),(516,741),(511,733),(512,725),(520,719),(519,702),(513,684),(532,680))
pommel = poly((529,760),(546,760),(550,787),(558,792),(558,804),(550,812),(536,812),(530,800),(533,787))
blue = (bgr[..., 0] > bgr[..., 2] + 4).astype(np.float32)   # 鍔の縁に残る布の青
guard = guard * (1 - blue); hands = hands * (1 - blue)
sword = U.reduce([blade, guard, grip, hands, pommel])
wide = lambda m, n: cv2.GaussianBlur(cv2.dilate((m > .02).astype(np.uint8), np.ones((n, n))).astype(np.float32), (0, 0), .7)
swordW = wide(poly((421,90),(431,90),(452,150),(486,372),(497,440),(508,497),(518,560),(528,620),(557,632),(557,642),(533,650),(532,662),(505,662),(500,654),(476,653),(474,642),(500,634),(484,545),(470,440),(416,150)), 7)
foreL = poly((400,722),(414,713),(430,706),(480,702),(486,686),(500,679),(512,682),(521,702),(522,716),(514,724),(513,734),(500,737),(488,734),(462,742),(440,762),(428,772),(405,777),(384,762),(376,748),(380,728))
upL = poly((398,676),(430,664),(442,664),(458,672),(462,680),(462,704),(430,714),(412,722),(404,745),(410,777),(384,762),(374,746),(377,716),(388,706))
foreR = poly((540,716),(558,716),(566,724),(600,724),(630,720),(652,716),(672,726),(678,744),(670,762),(655,774),(634,778),(616,768),(598,761),(572,762),(558,772),(545,766),(546,738))
upR = poly((603,668),(618,668),(642,678),(648,700),(660,712),(677,732),(676,756),(655,774),(640,776),(648,745),(636,724),(614,722),(606,722),(608,700))
cowl = poly((390,684),(401,652),(420,610),(424,590),(440,580),(450,575),(420,560),(420,400),(630,400),(630,560),(600,590),(640,660),(648,690),(636,682),(616,680),(604,664),(580,660),(553,648),(530,656),(505,650),(484,656),(463,665),(462,684),(455,684),(440,668),(418,670),(405,678))
lantern = poly((502,814),(512,818),(515,830),(530,842),(541,870),(546,892),(547,960),(543,984),(540,1008),(528,1016),(480,1016),(470,1004),(466,972),(466,900),(474,888),(478,850),(488,832),(494,822), f=.7)
def save(name, m, c=None, a=None):
    a = (al if a is None else a) * m; c = bgr if c is None else c
    p = np.dstack([c, a * 255]).round().clip(0, 255).astype(np.uint8)
    ys, xs = np.where(p[..., 3] > 3); x, y = xs.min() - 3, ys.min() - 3
    # 4 の倍数でないと、Unity が絵を圧縮できない
    w, h = -(-(xs.max() + 4 - x) // 4) * 4, -(-(ys.max() + 4 - y) // 4) * 4
    cv2.imwrite(f'{OUT}/chr_swordsman_rig_{name.lower()}.png', p[y:y + h, x:x + w]); print(name.lower(), x, y, w, h)
def fill(known, want, r=9):
    """known の色を外へのばして want を塗る。小さい絵で広い所を埋め、筆の面に寄せてから境目をなじませる"""
    k = (known > .97).astype(np.uint8); k = cv2.erode(k, np.ones((3, 3)))
    base = np.where(k[..., None] > 0, bgr, 0).astype(np.uint8)
    ys, xs = np.where((want > 0) | (k > 0)); y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    hole = ((want > 0) & (k == 0)).astype(np.uint8)
    # 絵の外の黒を拾わないように、使える画素だけの重み付き平均を粗い順に重ねる
    acc = np.zeros((H, W, 3), np.float32); got = np.zeros((H, W), np.float32)
    for s in (2, 4, 8, 16, 32, 64):
        w = cv2.GaussianBlur(k.astype(np.float32), (0, 0), s); c = cv2.GaussianBlur(base.astype(np.float32), (0, 0), s) / np.maximum(w, 1e-4)[..., None]
        t = np.clip(w / .12, 0, 1) * (1 - got); acc += c * t[..., None]; got += t
    acc /= np.maximum(got, 1e-4)[..., None]
    rng = np.random.default_rng(3); n = cv2.GaussianBlur(rng.standard_normal((H, W)).astype(np.float32), (0, 0), 14, sigmaY=30); n /= n.std()
    acc *= (1 + .05 * np.round(n * 1.5) / 1.5)[..., None]
    e = cv2.GaussianBlur(k.astype(np.float32), (0, 0), 1.5)[..., None]
    return np.where(hole[..., None] > 0, acc, bgr)
arms = U.reduce([foreL, upL, foreR, upR]); front = U(sword, arms)
save('sword', sword); save('foreL', foreL * (1 - hands)); save('foreR', foreR * (1 - hands)); save('upL', upL); save('upR', upR)
# 頭と肩布: 刃の後ろの髪と布
ch = cowl * (1 - swordW)
hairfix = poly((470,452),(484,441),(500,433),(522,431),(522,536),(516,548),(512,566),(480,560),(478,520), f=.6); clothfix = poly((468,562),(496,556),(515,562),(540,572),(565,630),(565,648),(530,655),(505,650),(484,655),(470,655), f=.6)
hk = al * ch * poly((420,430),(500,430),(560,430),(545,480),(510,500),(508,530),(420,560)); ck = al * ch * poly((380,560),(500,560),(530,574),(560,594),(660,700),(380,700))
ho = swordW * hairfix * (1 - clothfix); co = swordW * clothfix
c1 = fill(hk, ho); c2 = fill(ck, co)
c = bgr + (c1 - bgr) * (swordW * hairfix > .01)[..., None]; c = np.where((co > .01)[..., None], c2 * clothfix[..., None] + c * (1 - clothfix[..., None]), c)
st = np.zeros((H, W), np.uint8)   # 髪の束
for a, b, d in (((512,436),(486,470),(470,528)), ((520,446),(500,490),(482,548)), ((522,462),(508,505),(496,556)), ((498,440),(478,470),(468,500))):
    t = np.linspace(0, 1, 30)[:, None]; q = (1-t)**2*np.array(a) + 2*t*(1-t)*np.array(b) + t*t*np.array(d)
    cv2.polylines(st, [np.round(q * 16).astype(np.int32)], False, 255, 3, cv2.LINE_AA, 4)
c = c * (1 - .28 * cv2.GaussianBlur(st.astype(np.float32) / 255, (0, 0), 1.2) * hairfix * (swordW > .01))[..., None]
save('head', np.ones((H, W)), c, U(al * ch, U(hairfix, clothfix) * (wide(swordW, 5) > .3)))
# 打たれたときの顔: 目を閉じ、歯を食いしばる
def paint(c, m, col): return c + (np.array(col, np.float32) - c) * m[..., None]
skin = bgr[522:534, 566:582].reshape(-1, 3).mean(0); dark = (38, 42, 56)
ch2 = paint(c, poly((556,499),(566,497),(584,498),(586,506),(580,517),(562,515),(557,508), f=1.2), skin)
def line(c, pts, w, col):
    m = np.zeros((H, W), np.uint8); cv2.polylines(m, [np.round(np.array(pts) * 16).astype(np.int32)], False, 255, w, cv2.LINE_AA, 4); return paint(c, m.astype(np.float32) / 255, col)
ch2 = line(ch2, ((560,502),(567,508),(575,510),(584,508)), 3, dark); ch2 = line(ch2, ((562,511),(568,513),(574,513)), 1, (90, 100, 130))
ch2 = paint(ch2, poly((574,542),(585,538),(584,547),(576,549), f=.5), (52, 48, 84)); ch2 = line(ch2, ((576,544),(584,541)), 2, (190, 200, 210))
save('headhit', np.ones((H, W)), ch2, U(al * ch, U(hairfix, clothfix) * (wide(swordW, 5) > .3)))
save('lantern', lantern)
# 体: 腕・剣・頭の下とランタンの後ろ
torso = poly((432,640),(470,612),(590,612),(622,660),(616,700),(606,760),(603,830),(470,830),(462,790),(440,776),(400,790),(404,760),(436,700), f=.8)
strap = poly((548,716),(566,716),(580,742),(572,772),(556,800),(544,800),(556,764))   # 手袋から柄の先へ垂れるひも
bm = (1 - wide(U(front, strap), 9)) * (1 - cowl); known = al * bm * (1 - lantern) * poly((380,640),(660,640),(660,1040),(380,1040))
want = np.clip(U(torso, lantern * al) , 0, 1); cb = fill(known, (want > .01) * 1. * (U(U(U(front, strap), cowl), lantern) > .01))
belt = poly((452,828),(480,828),(532,828),(548,826),(548,844),(532,846),(480,846),(455,842), f=.7) * U(lantern, 0)
cb = cb + (np.array([30, 40, 66], np.float32) * (1 + .12 * np.sin(np.arange(W) / 9))[None, :, None] - cb) * belt[..., None]
ba = U(al * bm, U(torso * (np.arange(H) > 600)[:, None], al * lantern))
save('body', np.ones((H, W)), cb, ba)
