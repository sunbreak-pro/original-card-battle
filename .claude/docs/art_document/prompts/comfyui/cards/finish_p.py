"""Mends the spots the paint pass spoiled on the hooded hero's cards (2026-12-30). usage: finish_p.py CAND_DIR LAYOUT_DIR"""
import sys,os,random
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageChops
P,L=sys.argv[1:3]; W,H=960,588
def cand(n): return Image.open(os.path.join(P,n+'.jpg')).convert('RGB').resize((W,H),Image.LANCZOS)
def lay(n): return Image.open(f'{L}/{n}_p.png').convert('RGB').resize((W,H),Image.LANCZOS)
def zone(pts,blur=4):
    m=Image.new('L',(W,H),0); ImageDraw.Draw(m).polygon(pts,fill=255); return m.filter(ImageFilter.GaussianBlur(blur))
def box(a,b,c,d): return [(a,b),(c,b),(c,d),(a,d)]
def patch(im,pts,dx,dy,blur=4): return Image.composite(ImageChops.offset(im,-dx,-dy),im,zone(pts,blur))   # fills the zone with what lies (dx,dy) away
def mark(im): return patch(im,box(926,568,980,620),-60,-4,3)   # the small mark in the lower right corner
def save(im,n): im.save(os.path.join(P,n+'_p_fin.jpg'),quality=95)
save(cand('brace_p_s38_1'),'brace'); save(mark(cand('iron_block_p_s38_2')),'iron_block'); save(mark(cand('feint_p_s38_2')),'feint'); save(cand('shield_push_p_s38_1'),'shield_push'); save(cand('water_stance_p_s38_1'),'water_stance')
o=cand('observe_p_s38_1'); save(Image.composite(lay('observe'),o,ImageChops.lighter(zone(box(326,316,392,362)),zone(box(362,386,390,412)))),'observe')
save(patch(mark(cand('boar_rush_p_s38_2')),box(734,302,759,326),-26,-14,3),'boar_rush')
l=mark(cand('leap_back_p_s38_2')); q=patch(l,[(676,262),(790,262),(806,330),(780,346),(745,352),(722,348),(676,330)],0,-92,6); save(Image.composite(l,q,zone([(630,205),(655,195),(735,300),(728,312),(710,298)],2)),'leap_back')
t=cand('thrust_away_p_s38_1'); save(patch(t,box(864,142,902,186),42,48,4),'thrust_away')
m=cand('mow_down_p_s38_1'); g=np.zeros((H,W)); yy,xx=np.mgrid[0:H,0:W]
for x,y in ((206,364),(222,362)): g+=np.exp(-(np.hypot(xx-x,yy-y)/3.2)**2)+.35*np.exp(-(np.hypot(xx-x,yy-y)/9)**2)
save(Image.fromarray(((1-(1-np.asarray(m)/255.)*(1-np.clip(g[...,None]*np.array([.55,1.,.75]),0,1)))*255).astype('uint8')),'mow_down')
d=cand('dash_in_p_s38_1'); s=Image.new('L',(W,H),0); w=ImageDraw.Draw(s); r=random.Random(4)
for _ in range(26):
    y=r.uniform(285,575); x=r.uniform(330,470); n=r.uniform(140,400); b=r.uniform(1.,4.); w.polygon([(x,y-b),(x+18,y),(x,y+b),(x-n,y+r.uniform(-3,3))],fill=r.randint(60,190))
k=np.asarray(s.filter(ImageFilter.GaussianBlur(1.6))).astype(float)[...,None]/255; a=np.asarray(d)/255.; b=1-(1-a)*(1-np.clip(k*np.array([.35,.68,1.])*.8,0,1)); save(Image.composite(Image.fromarray((b*255).astype('uint8')),d,zone([(0,260),(402,260),(410,420),(490,450),(505,500),(410,588),(0,588)],10)),'dash_in')
