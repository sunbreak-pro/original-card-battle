"""Last touches on the painted layouts: light, embers and debris that the paint pass can not keep. usage: finish_f.py CAND_DIR"""
import sys,os,math,random
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageChops
P=sys.argv[1]; W,H=960,588
def cand(n): return Image.open(os.path.join(P,n+'.jpg')).convert('RGB')
def poly(pts,blur):
    m=Image.new('L',(W,H),0); ImageDraw.Draw(m).polygon(pts,fill=255); return m.filter(ImageFilter.GaussianBlur(blur))
def glow(im,x,y,r,c):
    yy,xx=np.mgrid[0:H,0:W]; g=np.exp(-(np.hypot(xx-x,yy-y)/r)**2*2.2)[...,None]*np.array(c)
    return Image.fromarray(((1-(1-np.asarray(im)/255.)*(1-np.clip(g,0,1)))*255).astype('uint8'))
def embers(im,x,y,c,n,a0,a1,r0,r1,seed):
    """Tapered embers drawn at 4x: long and bright near the hit, short and dim far from it."""
    rnd=random.Random(seed); k=4; l=Image.new('RGB',(W*k,H*k)); d=ImageDraw.Draw(l)
    for _ in range(n):
        a=math.radians(rnd.uniform(a0,a1)); t=rnd.random()**1.5; s=r0+(r1-r0)*t; e=s+(1-t)*rnd.uniform(14,46)+3; w=(1.1+1.5*rnd.random())*(1-.45*t); b=1-.6*t
        p=lambda q,o:((x+math.cos(a)*q-math.sin(a)*o)*k,(y+math.sin(a)*q+math.cos(a)*o+(q/r1)**2*22)*k)
        d.polygon([p(s,0),p(e*.85+s*.15,w),p(e,0),p(e*.85+s*.15,-w)],fill=tuple(int(v*b) for v in c))
    l=l.resize((W,H),Image.LANCZOS)
    return ImageChops.screen(ImageChops.screen(im,l),l.filter(ImageFilter.GaussianBlur(4)))
def save(im,n): im.save(os.path.join(P,n+'.jpg'),quality=95)

im=cand('iron_block_h_s35_2'); save(embers(im,470,235,(255,176,90),34,-88,20,40,300,4),'iron_block_h_fin')

s=cand('shield_push_h_s50_2'); soft=s.filter(ImageFilter.GaussianBlur(16))
s=Image.composite(soft,s,poly([(345,180),(400,170),(440,230),(440,350),(400,390),(350,390)],9))   # the hit had set into a star shape
s=glow(s,362,285,60,(1,.82,.55)); s=glow(s,352,285,120,(.55,.24,.08)); save(embers(s,350,285,(255,190,120),70,-78,62,30,430,8),'shield_push_h_fin')

t=cand('thrust_away_h_s50_1'); bg=t.copy()
fill=Image.new('RGB',(W,H),(24,24,25)); fill=glow(fill,395,275,205,(.09,.55,.62)); bg=Image.composite(fill,bg,poly([(455,-40),(1000,-40),(1000,640),(455,640)],14))
t=Image.fromarray(np.clip((np.asarray(t).astype(float)-np.asarray(fill)*.96)*1.35,0,255).astype('uint8'))   # the light behind the body stays where it is
f=Image.composite(t,Image.new('RGB',(W,H)),poly([(478,170),(600,150),(760,150),(770,90),(1000,80),(1000,480),(690,480),(640,440),(478,460)],12))
f=f.rotate(-26,center=(720,280),resample=Image.BICUBIC,translate=(0,-25))
a=np.asarray(f).astype(float); tr=np.zeros_like(a); n=26    # the trail: the body smeared back toward the hand
for i in range(1,n):
    z=1-i*.011; q=f.transform((W,H),Image.AFFINE,(1/z,0,345*(1-1/z),0,1/z,272*(1-1/z)),Image.BICUBIC); tr+=np.asarray(q).astype(float)*(1-i/n)
tr=Image.fromarray(np.clip((tr/(n*.5)-6)*1.1*np.array([.45,1.05,1.1]),0,255).astype('uint8')).filter(ImageFilter.GaussianBlur(3))
im=ImageChops.screen(ImageChops.screen(bg,tr),f); im=embers(im,345,272,(120,235,245),60,-30,34,60,560,3)
rnd=random.Random(12); k=4; l=Image.new('RGBA',(W*k,H*k)); d=ImageDraw.Draw(l)
for _ in range(17):   # broken stone, lit from the hand's side
    a=math.radians(rnd.uniform(-34,40)); q=rnd.uniform(150,520); x,y=345+math.cos(a)*q,272+math.sin(a)*q; z=rnd.uniform(3,11); v=[(x+math.cos(b)*z*rnd.uniform(.6,1.1),y+math.sin(b)*z*rnd.uniform(.6,1.1)) for b in (0,1.1,2.3,3.5,4.9)]
    L=1-q/900; d.polygon([(p*k,r*k) for p,r in v],fill=(26,34,38,255)); d.polygon([(p*k,r*k) for p,r in (v[2],v[3],(x+z*.15,y))],fill=(int(50*L),int(170*L),int(180*L),255))
l=l.resize((W,H),Image.LANCZOS); im.paste(l,(0,0),l); save(im,'thrust_away_h_fin')
