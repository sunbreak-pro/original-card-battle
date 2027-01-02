"""共通ヘッダーのアイコン 10 種。python3 header.py <出力先> で svg を書く。
絵柄の決まりと共通の部品は battle-icons/icon_kit.py が持つ(戦闘とアイテムのアイコンと同じ)。
28px(暦・HP・スタミナは 20〜26px)で出すので、アイテムのアイコンより面を減らし、形を大きく取る。"""
import sys, os, math
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', 'battle-icons'))
from icon_kit import *
I={}; NAME={}
def add(id,name,*parts,top=()): I[id]=(list(parts),list(top)); NAME[id]=name
AMBER=('#ffdf9c','#e8a84c','#8a4a1c')
PAGE=('#fbf5e6','#d3c3a4','#7d6a55')
# ---- 右端のボタン
add('map','地図',
    g('-2,12 20,2 20,54 -2,64',PAGE[0]),g('20,2 44,12 44,64 20,54',PAGE[1]),g('44,12 66,2 66,54 44,64',PAGE[0]),g('58,5.600 66,2 66,54 52,60.300',PAGE[1]),
    g('4,50 10,40 15,43 9,53',LEA[2],cut=False),g('16,36 24,29 28,33 20,41',LEA[2],cut=False),g('31,34 39,38 37,43 29,39',LEA[2],cut=False),
    g('43,20 48,15 53,21 59,12 63,17 57.500,26 62,35 57,39 52.500,31 46,42 42,36 48,27',RED[1],cut=False))
add('journal','手記',*rot(7,[
    g('12,-4 58,-4 64,4 64,68 12,68',PAGE[1]),g('16,58 62,58 64,68 12,68',PAGE[2]),g('58,-2 64,4 64,66 58,60',PAGE[0]),
    g('2,-4 54,-4 54,58 2,58','#99583a'),g('54,-4 54,58 24,58','#5e3226'),g('2,-4 54,-4 2,34','#c17f51'),g('2,-4 12,-4 12,58 2,58',LEA[2]),
    g('40,-4 54,-4 54,10',GOLD[1]),g('54,44 54,58 40,58',GOLD[2]),
    g('33,10 44,27 33,44 22,27',GOLD[1]),g('33,10 33,44 22,27',GOLD[0]),g('33,18 38.5,27 33,36 27.500,27',K,cut=False),
    g('17,56 27,56 27,76 22,70 17,76',RED[1]),g('22,56 27,56 27,76 22,70',RED[2])],31,30,.9))
def gear(n,R,r,c,hole):
    P=[]
    for k in range(n):
        a=2*math.pi*k/n-math.pi/2; h=math.pi/n
        for d,q in((-.62*h,r),(-.42*h,R),(.42*h,R),(.62*h,r)): P.append((32+q*math.cos(a+d),32+q*math.sin(a+d)))
    N=len(P); H=[(32+hole*math.cos(math.atan2(y-32,x-32)),32+hole*math.sin(math.atan2(y-32,x-32))) for x,y in P]; out=[]
    for i in range(N):
        a,b,e,f=P[i],P[(i+1)%N],H[(i+1)%N],H[i]; m=math.atan2((a[1]+b[1])/2-32,(a[0]+b[0])/2-32); s=math.cos(m+math.radians(130))
        out.append(p('M'+'L'.join(f'{x:.1f} {y:.1f}' for x,y in(a,b,e,f))+'z',c[0] if s>.45 else c[1] if s>-.45 else c[2]))
    return out
add('settings','設定',*gear(8,37,26,STEEL,17),*gear(8,17.500,17.500,INK,10))
def chev(x,c):
    return [g(f'{x},2 {x+13},2 {x+34},32 {x+21},32',c[0]),g(f'{x+21},32 {x+34},32 {x+13},62 {x},62',c[2]),g(f'{x+8},2 {x+13},2 {x+34},32 {x+27},32',c[1])]
add('speed','速さ',*chev(-3,('#d3f0fa','#7fb9d4','#3a7592')),*chev(29,('#d3f0fa','#7fb9d4','#3a7592')))
add('cards','所持カード',
    *rot(-14,[g('8,2 46,2 46,58 8,58',BLUE[2]),g('8,2 46,2 8,40','#3f7f9f'),g('8,2 16,2 16,58 8,58',BLUE[0])],26,34,.98),
    *rot(10,[g('14,2 54,2 54,62 14,62',PAGE[1]),g('14,2 54,2 14,50',PAGE[0]),g('20,8 48,8 48,34 20,34',INK[2],cut=False),g('34,10 39,22 34,34 29,22',RED[1],cut=False),g('34,10 34,34 29,22',RED[0],cut=False),
     g('20,41 48,41 48,45.500 20,45.500',LEA[1],cut=False),g('20,51 40,51 40,55.500 20,55.500',LEA[1],cut=False)],38,34,1))
# ---- 左の数値と、いまの場所
STONE=('#b9c1d2','#717b93','#363e54')
add('layer','階層',
    g('-4,2 18,2 18,17 34,17 34,33 50,33 50,49 68,49 68,66 -4,66',STONE[2]),
    g('-4,2 18,2 18,9 -4,9',STONE[0]),g('18,17 34,17 34,24 18,24',STONE[0]),g('34,33 50,33 50,40 34,40',STONE[0]),g('50,49 68,49 68,56 50,56',STONE[0]),
    g('-4,9 18,9 18,24 34,24 34,40 50,40 50,56 68,56 68,66 32,66 -4,30',STONE[1]),
    g('46,-2 60,-2 60,14 68,14 53,32 38,14 46,14',AMBER[1]),
    g('53,-2 60,-2 60,14 68,14 53,32',AMBER[2]))
add('base','拠点',
    g('-2,66 -2,28 10,8 32,-4 54,8 66,28 66,66 48,66 48,34 41,22 32,17 23,22 16,34 16,66',STONE[1]),g('32,-4 54,8 66,28 66,66 48,66 48,34 41,22 32,17',STONE[2]),g('-2,66 -2,28 10,8 32,-4 32,2 14,13 5,31 5,66',STONE[0]),
    g('16,66 16,34 23,22 32,17 41,22 48,34 48,66',K,cut=False),g('32,30 40,46 36,60 28,60 24,46',AMBER[1],cut=False),g('32,42 36,52 34,60 30,60 28,52',AMBER[0],cut=False))
add('calendar','残りの日数',
    g('13,8 51,8 48,20 36,32 48,44 51,56 13,56 16,44 28,32 16,20',ICE[2]),g('13,8 32,8 32,56 13,56 16,44 28,32 16,20',ICE[1]),
    g('18,18 46,18 32,31',BONE[0],cut=False),g('32,38 46,49 47,56 17,56 18,49',BONE[0],cut=False),
    g('4,-4 60,-4 60,9 4,9',GOLD[1]),g('36,-4 60,-4 60,9 36,9',GOLD[2]),g('4,-4 36,-4 36,0 4,0',GOLD[0]),
    g('4,55 60,55 60,68 4,68',GOLD[1]),g('36,55 60,55 60,68 36,68',GOLD[2]),g('4,55 36,55 36,59 4,59',GOLD[0]))
add('hp','HP',
    g('32,14 22,1 8,1 -3,14 0,34 32,68',RED[1]),g('32,14 42,1 56,1 67,14 64,34 32,68',RED[2]),g('32,14 22,1 8,1 -3,14 0,34 12,20',RED[0]),g('32,14 42,1 56,1 52,16 32,42','#d93a3f'))
def bead():
    P=[(32+34*math.cos(math.radians(22.5+45*k)),32+34*math.sin(math.radians(22.5+45*k))) for k in range(8)]; Q=[(32+17*math.cos(math.radians(22.5+45*k)),32+17*math.sin(math.radians(22.5+45*k))) for k in range(8)]
    out=[]
    for k in range(8):
        a,b,e,f=P[k],P[(k+1)%8],Q[(k+1)%8],Q[k]; s=math.cos(math.radians(45+45*k)+math.radians(130)); out.append(p('M'+'L'.join(f'{x:.1f} {y:.1f}' for x,y in(a,b,e,f))+'z',AMBER[0] if s>.45 else AMBER[1] if s>-.45 else AMBER[2]))
    return out+[p('M'+'L'.join(f'{x:.1f} {y:.1f}' for x,y in Q)+'z','#ffc765')]
add('stamina','スタミナ',*bead())
# 枠に収める直し(倍率, x, y)
FIT={}
def svg_of(id): return svg(*I[id],fit=FIT.get(id,(1,0,0)))
if __name__=='__main__':
    out=sys.argv[1]; os.makedirs(out,exist_ok=True)
    for k in I: open(f'{out}/{k}.svg','w').write(svg_of(k))
