"""Layouts for the cards where an enemy and the hero's gear touch: the model mixes up whose arm is whose, so the parts are put together here and the
model only paints over them (img2img). usage: comp_f.py CAND_DIR OUT_DIR"""
import sys,os,random,math
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageChops
P,O=sys.argv[1:3]; E='/mnt/project-files/enemies/'; W,H=960,588
def cand(n): return Image.open(os.path.join(P,n+'.jpg')).convert('RGB')
def poly(pts,blur=3,size=(W,H)):
    m=Image.new('L',size,0); ImageDraw.Draw(m).polygon(pts,fill=255); return m.filter(ImageFilter.GaussianBlur(blur))
def dark(): 
    n=np.random.default_rng(3).normal(0,1,(H//12,W//12)); n=(n-n.min())/np.ptp(n)*255
    a=np.asarray(Image.fromarray(n.astype('uint8')).resize((W,H),Image.BICUBIC).filter(ImageFilter.GaussianBlur(14))).astype(float)/255
    return Image.fromarray(np.stack([17+15*a,17+15*a,18+15*a],2).astype('uint8'))
def glow(im,x,y,r,c,k=1.):
    yy,xx=np.mgrid[0:H,0:W]; d=np.hypot(xx-x,yy-y)/r
    a=np.asarray(im).astype(float)/255; g=np.exp(-d**2*2.2)[...,None]*np.array(c)*k
    return Image.fromarray((np.clip(1-(1-a)*(1-np.clip(g,0,1)),0,1)*255).astype('uint8'))
# no sparks here: the paint pass turns hard thin lines into screws and rough dots; finish_f.py adds them afterwards
def shade(im,pts,k,blur=40):
    return Image.composite(dark(),im,poly(pts,blur).point(lambda v:round(v*k)))
os.makedirs(O,exist_ok=True)

# 鉄の受け: the hound's head, the arm from the right goes between its jaws
h=cand('iron_block_f2_1'); im=dark()
im.paste(h,(0,0),poly([(0,0),(520,0),(520,300),(470,320),(440,420),(520,470),(520,588),(0,588)],10))
g=cand('iron_block_f1_1'); arm=g.copy(); arm.putalpha(poly([(596,238),(650,192),(715,186),(735,120),(800,55),(850,0),(960,0),(960,120),(880,200),(800,285),(765,335),(700,345),(640,325),(604,290)],2))
arm=arm.crop((580,0,960,360)).resize((570,540),Image.LANCZOS).rotate(-50,expand=True,resample=Image.BICUBIC)
im.paste(arm,(330,-72),arm)
im.paste(h,(0,0),poly([(300,120),(440,140),(505,150),(505,185),(490,250),(470,222),(455,262),(440,222),(420,250),(400,225),(380,240),(365,232),(300,260)],1.5))  # the upper jaw over the iron
im.paste(h,(0,0),poly([(300,250),(368,262),(400,300),(425,298),(440,280),(455,305),(478,275),(488,320),(420,345),(300,330)],1.5))
im=shade(im,[(120,430),(540,400),(560,588),(60,588)],.92); im=shade(im,[(-60,150),(110,190),(130,588),(-60,588)],.8)
im=glow(im,455,240,150,(1,.45,.12),.8); im=glow(im,455,240,45,(1,.9,.6),.9)
im.save(O+'/iron_block_g.png')

# 盾押し: the game's mushroom pilgrim, without its staff, tipped over by the shield
s=cand('shield_push_f1_1'); im=dark(); im.paste(s,(0,0),poly([(0,0),(430,0),(420,588),(0,588)],16))
m=Image.open(E+'mushroom_folk/chr_mushroom_folk_idle_stand.png').convert('RGBA'); a=m.getchannel('A'); d=ImageDraw.Draw(a)
for q in ([(0,0),(150,0),(160,330),(160,398),(110,398),(0,398)],[(0,398),(108,398),(118,500),(150,492),(190,600),(300,890),(0,890)],[(150,480),(178,480),(255,790),(235,840),(150,840)]): d.polygon(q,fill=0)
m.putalpha(a.filter(ImageFilter.GaussianBlur(1)))
m=m.rotate(-32,expand=True,resample=Image.BICUBIC); m=m.resize((round(m.width*.6),round(m.height*.6)),Image.LANCZOS)
r=np.asarray(m).astype(float); r[...,:3]*=.8; x=np.linspace(1,0,m.width)[None,:]**2; r[...,0]+=80*x; r[...,1]+=30*x; m=Image.fromarray(np.clip(r,0,255).astype('uint8'))
im.paste(m,(262,-40),m); im.paste(s,(0,0),poly([(170,60),(215,75),(300,190),(345,330),(340,480),(300,535),(200,440),(140,300)],3))
im=shade(im,[(-60,120),(130,150),(150,588),(-60,588)],.95); im=shade(im,[(100,520),(480,520),(480,640),(100,640)],.9)
im=glow(im,375,250,230,(1,.45,.2),.75); im=glow(im,370,250,60,(1,.9,.7),1)
im.save(O+'/shield_push_g.png')

# 突き飛ばし: the dragon soldier thrown back, the blast as streaks instead of a shape
t=cand('thrust_away_f1_1'); im=dark(); im.paste(ImageChops.lighter(im,t.point(lambda v:min(255,round(v*2)))),(0,0),poly([(0,90),(230,110),(330,185),(350,290),(330,330),(230,320),(0,300)],4))
c=t.copy(); c.putalpha(poly([(560,235),(640,230),(680,60),(860,60),(880,200),(870,360),(800,440),(930,480),(900,560),(620,560),(540,460),(500,380),(545,330),(550,290)],5))
c=c.rotate(-30,center=(720,300),resample=Image.BICUBIC,translate=(30,-10)); im.paste(ImageChops.lighter(im,c.convert('RGB')),(0,0),c)
im=glow(im,400,275,210,(.1,.75,.85),.8); im=glow(im,355,270,55,(.8,1,1),1)
d=ImageDraw.Draw(im); rnd=random.Random(5)
for _ in range(12):
    a=math.radians(rnd.uniform(-32,38)); q=rnd.uniform(120,430); x,y=340+math.cos(a)*q,275+math.sin(a)*q; z=rnd.uniform(4,15)
    d.polygon([(x+math.cos(b)*z*rnd.uniform(.6,1),y+math.sin(b)*z*rnd.uniform(.6,1)) for b in (0,1.3,2.5,3.9,5.1)],fill=(30,42,48))
im.save(O+'/thrust_away_g.png')
