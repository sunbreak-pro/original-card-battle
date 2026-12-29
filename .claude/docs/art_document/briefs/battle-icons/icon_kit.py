"""アイコンの共通部品。戦闘のアイコン(battle-icons)とアイテムのアイコンが、どちらもこれを読む。
64x64 の座標、光は左上。

絵柄の決まり
- 外の縁は暗い色で片側 2.4。角と線の端は丸めない(明るい層の背景でも、28px で形が切れない細さ)。
- 面は直線で折った切り子。1 つの塊は 明・中・暗 の 3 面までで、暗い面を必ず置く。
- 色は 1 つずつ書けばよい。塗るときに、面ごとに左上が明るく右下が暗いグラデーションになる。
- 暗い土台 + 差し色 1 つ。金具の金は差し色に数えない。
- 照りは hi() の細い線を、光の当たる縁に 1〜2 本だけ。面の中に白い線や丸い照りは置かない。
- 形は細長く、先を尖らせる。漫画の記号(汗、Z、にこやかな顔)は使わない。
- 28px で見分けられない細部は描かない。
"""
import colorsys, math
K='#080a11'; E=2.4; BOX=76
# 明・中・暗
STEEL=('#f1f4fa','#93a0b6','#3a4459'); INK=('#5d647c','#333850','#171a2a')
VIO=('#ece5ff','#a48bdf','#46337f'); BLUE=('#d3f0fa','#5fa3c2','#1d4a62'); ICE=('#f2fcff','#7cc6ea','#255f8d')
LEA=('#c08555','#764432','#331d28'); GOLD=('#ffe09a','#cf9038','#6c401c'); RED=('#ff7259','#bd2433','#4f0d21')
GRN=('#b9f7c6','#3fa877','#114238'); MIA=('#dcbcf8','#8342b4','#311650'); BONE=('#f6eedc','#b5a48b','#51423f'); FIRE=('#ffe9a6','#f28631','#8f2119')

def p(d,f,s=None,w=0,t='',cut=True): return dict(d=d,f=f,s=s,w=w,t=t,cut=cut)
def g(pts,f,**k):
    "多角形。pts は 'x,y x,y …'"
    return p('M'+'L'.join(q.replace(',',' ') for q in pts.split())+'z',f,**k)
def hi(d,w=1.4,s='#ffffff'):
    "光の当たる縁の細い照り。外の縁は付けない"
    return p(d,'none',s,w,cut=False)
def tr(t,items): return [dict(i,t=(t+' '+i['t']).strip()) for i in items]
def rot(a,items,x=32,y=32,sc=1): return tr(f'translate({x} {y}) rotate({a}) scale({sc}) translate(-32 -32)',items)
def star(x,y,rx,ry,k,c):
    P=[(x,y-ry),(x+k,y-k),(x+rx,y),(x+k,y+k),(x,y+ry),(x-k,y+k),(x-rx,y),(x-k,y-k)]; F=(1,1,2,2,1,1,0,0)
    return [p(f'M{x} {y}L{P[i][0]} {P[i][1]}L{P[(i+1)%8][0]} {P[(i+1)%8][1]}z',c[F[i]]) for i in range(8)]
def _shift(h,v):
    r,gr,b=[int(h[i:i+2],16)/255 for i in (1,3,5)]; H,L,S=colorsys.rgb_to_hls(r,gr,b)
    return '#%02x%02x%02x'%tuple(round(255*q) for q in colorsys.hls_to_rgb(H,max(0,min(1,L*v)),S))
def svg(parts,top=(),box=BOX,fit=(1,0,0)):
    """parts の後ろに縁を敷いて描く。top は縁より前に重ねる分(K の色なら縁を付けない)。fit=(倍率, x, y) は枠に収める直し"""
    m=(box-64)/2; st='stroke-linejoin="miter" stroke-miterlimit="3"'; defs={}
    def paint(f):
        if f in ('none',K): return f
        i=defs.setdefault(f,'c'+f[1:]); return f'url(#{i})'
    def el(i):
        t=f' transform="{i["t"]}"' if i['t'] else ''; f=paint(i['f'])
        return f'<path d="{i["d"]}" fill="{f}" stroke="{i["s"] or f}" stroke-width="{i["w"] or .4}" {st}{t}/>'
    def sil(i):
        t=f' transform="{i["t"]}"' if i['t'] else ''
        return f'<path d="{i["d"]}" fill="{K if i["f"]!="none" else "none"}" stroke="{K}" stroke-width="{i["w"]+2*E}" {st}{t}/>'
    body=''.join(sil(i) for i in [*parts,*top] if i['cut'] and not (i in top and i['f']==K))+''.join(el(i) for i in [*parts,*top])
    d=''.join(f'<linearGradient id="{i}" x1=".1" y1="0" x2=".8" y2="1"><stop offset="0" stop-color="{_shift(c,1.14)}"/><stop offset="1" stop-color="{_shift(c,.74)}"/></linearGradient>' for c,i in defs.items())
    s,x,y=fit
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{-m} {-m} {box} {box}"><defs>{d}</defs><g transform="translate({x} {y}) scale({s})">{body}</g></svg>'
