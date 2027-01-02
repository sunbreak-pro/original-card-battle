"""Layouts for the cards the hero is on, put together from his reference pictures (player/turnaround) so that he is the same man on every card.
The model only paints over them. usage: comp_h.py CAND_DIR OUT_DIR [id ...]"""
import sys,os,math
import numpy as np
from PIL import Image,ImageDraw,ImageFilter,ImageChops
from cut import hero,relight,BLADE,T
P,O=sys.argv[1:3]; ONLY=sys.argv[3:]; E='/mnt/project-files/enemies/'; W,H,K=1280,784,4/3
def cand(n): return Image.open(os.path.join(P,n+'.jpg')).convert('RGB').resize((W,H),Image.LANCZOS)
def poly(pts,blur=3):
    m=Image.new('L',(W,H),0); ImageDraw.Draw(m).polygon([(x*K,y*K) for x,y in pts],fill=255); return m.filter(ImageFilter.GaussianBlur(blur*K))
def dark(c=(22,22,24),seed=3):
    n=np.random.default_rng(seed).normal(0,1,(H//30,W//30)); n=(n-n.min())/np.ptp(n)*255
    a=np.asarray(Image.fromarray(n.astype('uint8')).resize((W,H),Image.BICUBIC).filter(ImageFilter.GaussianBlur(26))).astype(float)/255
    return Image.fromarray((np.array(c)*(.6+.8*a[...,None])).astype('uint8'))
def glow(im,x,y,r,c,sy=1.):
    yy,xx=np.mgrid[0:H,0:W]/np.float64(K); g=np.exp(-(np.hypot(xx-x,(yy-y)/sy)/r)**2*2.2)[...,None]*np.array(c)
    return Image.fromarray(((1-(1-np.asarray(im)/255.)*(1-np.clip(g,0,1)))*255).astype('uint8'))
def size(c,k): return c.resize((round(c.width*k*K),round(c.height*k*K)),Image.LANCZOS)
def put(im,c,x,y): im.paste(c,(round(x*K),round(y*K)),c); return im
def turn(c,a): return c.rotate(a,expand=True,resample=Image.BICUBIC)
def smear(im,c,x,y,dx,dy,tint,n=24,k=.8):
    l=np.zeros((H,W,3))
    for i in range(1,n):
        q=Image.new('RGBA',(W,H)); q.paste(c,(round((x+dx*i/n)*K),round((y+dy*i/n)*K)),c); a=np.asarray(q).astype(float); l+=a[...,:3]*(a[...,3:]/255)*(1-i/n)
    l=l.mean(2,keepdims=True)/(n*.35)*np.array(tint)*k; return ImageChops.screen(im,Image.fromarray(np.clip(l,0,255).astype('uint8')).filter(ImageFilter.GaussianBlur(4)))
def foe(p,h,flip=False):
    c=Image.open(E+p).convert('RGBA'); c=c.crop(c.getchannel('A').point(lambda v:255*(v>40)).getbbox()); c=size(c,h/c.height); return c.transpose(Image.FLIP_LEFT_RIGHT) if flip else c
C={}
def card(f): C[f.__name__]=f; return f

@card
def brace():
    im=glow(dark((20,22,30)),490,125,330,(.20,.24,.34)); m=cand('brace_d18_2'); d=Image.new('L',(W,H),0); ImageDraw.Draw(d).ellipse([v*K for v in (388,12,612,236)],fill=255)
    big=m.crop([round(v*K) for v in (394,18,606,230)]).resize((round(250*K),)*2,Image.LANCZOS); q=Image.new('L',(big.width*2,)*2,0); ImageDraw.Draw(q).ellipse((4,4,big.width*2-4,big.width*2-4),fill=255); im.paste(big,(round(362*K),round(2*K)),q.resize(big.size,Image.LANCZOS))
    c=relight(size(hero('act_high'),.8),(.78,.86,1.),0,-1,key=1.15,rim=1.1,gamma=1.25,own=.8); return put(im,c,81,34)
@card
def dash_in():
    m=cand('dash_in_d17_2'); im=Image.composite(dark((17,21,30)),m,poly([(215,60),(720,60),(720,480),(420,500),(400,390),(300,350),(215,300)],16)); im=glow(im,250,430,300,(.02,.2,.6))
    c=turn(relight(size(hero('act_cut'),.62),(.25,.55,1.),-1,.25,key=1.5,rim=1.3),-13); im=smear(im,c,250,-10,-230,14,(.25,.6,1.)); return put(im,c,250,-10)
@card
def leap_back():
    m=cand('leap_back_d17_1').transpose(Image.FLIP_LEFT_RIGHT); im=Image.composite(dark((34,22,10)),m,poly([(-40,120),(400,120),(420,420),(400,640),(-40,640)],30))
    s=Image.open(E+'oojika/oojika_body.png').convert('RGBA').crop((130,90,1000,900)); a=np.asarray(s).copy(); yy,xx=np.mgrid[0:a.shape[0],0:a.shape[1]]; a[...,3]=(a[...,3]*np.clip((900-xx)/220.,0,1)*np.clip((800-yy)/200.,0,1)).astype('uint8')
    s=turn(size(Image.fromarray(a),.86),38); s=relight(s,(1.,.62,.2),-1,.3,key=1.5,rim=1.6,own=.55); im=glow(im,560,430,210,(1.,.55,.15)); put(im,s,385,-70); im=glow(im,520,480,120,(1.,.7,.3))
    c=turn(relight(size(hero('act_behind'),.44),(1.,.62,.22),1,.2,key=1.5,rim=1.4),27); im=smear(im,c,-30,-8,230,95,(1.,.55,.2),k=.45); im=glow(im,300,545,120,(.75,.42,.12),.3); return put(im,c,-30,-8)
@card
def water_stance():
    im=cand('water_stance_d17_1'); c=relight(size(hero('full_front'),.125),(.3,1.,.8),0,1,key=1.5,rim=1.2,width=3); im=Image.composite(dark((12,20,20)),im,poly([(462,205),(508,205),(506,280),(464,280)],7))
    r=c.transpose(Image.FLIP_TOP_BOTTOM); a=np.asarray(r).astype(float); a[...,3]*=np.linspace(.5,0,r.height)[:,None]; put(im,Image.fromarray(a.astype('uint8')),455,312); put(im,c,455,157); return glow(im,467,250,26,(1.,.6,.2))
@card
def feint():
    im=glow(dark((22,19,28)),520,330,430,(.24,.10,.42)); k=.72; hx,hy=600,345; b=Image.open(T+'act_low.png').convert('RGB'); m=Image.new('L',b.size,0); ImageDraw.Draw(m).polygon(BLADE['act_low']+[(480,166),(600,186),(604,160)],fill=255); m=Image.new('L',b.size,0); ImageDraw.Draw(m).polygon([(101,89),(151,82),(615,158),(612,192),(151,111)],fill=255)
    lum=np.asarray(b.convert('L')).astype(float)/255; L=Image.new('L',b.size,0); d=ImageDraw.Draw(L); d.polygon([(101,89),(151,82),(615,158),(612,192),(151,111)],fill=150); d.line([(101,89),(151,82),(615,158)],fill=255,width=5); d.line([(151,96),(612,176)],fill=235,width=4)
    for i,a in enumerate((-32,-64,-98,-132,-166)):
        q=L.rotate(a,center=(640,190),resample=Image.BICUBIC,expand=False); pad=Image.new('L',(2600,2600),0); pad.paste(L,(1300-640,1300-190)); q=pad.rotate(a,resample=Image.BICUBIC); q=size(q,k); f=Image.new('L',(W,H),0); f.paste(q,(round(hx*K-q.width/2),round(hy*K-q.height/2)))
        s=np.asarray(ImageChops.lighter(f,f.filter(ImageFilter.GaussianBlur(9)).point(lambda v:v*.8))).astype(float)[...,None]/255*np.array([.68,.34,1.])*(1-i*.15); im=Image.fromarray(((1-(1-np.asarray(im)/255.)*(1-s))*255).astype('uint8'))
    h=hero('act_low'); bx=(88,14); c=relight(size(h,k),(.66,.42,1.),.3,-1,key=1.5,rim=1.3); return put(im,c,hx-(640-bx[0])*k,hy-(190-bx[1])*k)
@card
def boar_rush():
    m=cand('boar_rush_d_2'); im=Image.composite(dark((70,14,14)),m,poly([(395,275),(580,275),(700,540),(380,560)],16)); im=glow(im,490,500,200,(.9,.12,.06),.5)
    h=hero('act_low'); h=h.crop((0,0,h.width,h.height-34)); c=relight(size(h,.33),(1.,.24,.16),0,1,key=1.5,rim=1.5,width=6); return put(im,c,322,218)
@card
def observe():
    x,y,w=222,246,350; f=Image.open(T+'head_front.png').convert('RGB').crop((x,y,x+w,round(y+w*H/W))).resize((W,H),Image.LANCZOS); a=np.asarray(f).astype(float)/255; l=a.mean(2,keepdims=True); yy,xx=np.mgrid[0:H,0:W]; s=np.clip((xx/W-.12)*1.5,.1,1.)[...,None]
    s=s*np.clip((905-xx/K+.35*np.abs(yy/K-120)*(yy/K<120))/130,.06,1)[...,None]; o=(a**1.7*.55+l**1.7*.45*np.array([.45,.85,1.25]))*s*1.05; im=Image.fromarray((np.clip(o,0,1)*255).astype('uint8'))
    ex,ey=(439-x)/w*960,(346-y)/w*960; d=foe('sprout_stag/chr_sprout_stag_idle_stand.png',250); d=d.crop((0,0,round(d.width*.40),round(d.height*.42))); q=np.asarray(d).astype(float); p=np.linspace(0,1,d.width)[None,:]; v=np.linspace(0,1,d.height)[:,None]; q[...,3]*=np.clip((1-p)*6,0,1)*np.clip((1-v)*4,0,1); q[...,:3]=np.clip(q[...,:3]*1.35,0,255); d=size(Image.fromarray(q.astype('uint8')),76/d.height); im=glow(im,ex,ey,75,(.05,.42,.7)); return im,(ex,ey),d
@card
def first_aid():
    m=cand('first_aid_d18_2'); a=np.asarray(m).astype(float)
    k=np.asarray(poly([(175,95),(265,60),(300,110),(225,160)],8)).astype(float)/255+np.asarray(poly([(500,110),(560,60),(665,90),(600,190)],8)).astype(float)/255; a=a*(1-.8*np.clip(k,0,1)[...,None])
    b=np.asarray(poly([(70,-20),(980,-20),(900,260),(760,300),(640,220),(660,80),(300,60),(200,90),(60,220)],14)).astype(float)[...,None]/255; a=a*(1-b)+(a.mean(2,keepdims=True)*np.array([.55,.95,1.35])*1.25)*b; return Image.fromarray(np.clip(a,0,255).astype('uint8'))
@card
def footwork():
    m=cand('footwork_d17_1'); im=Image.composite(dark((22,23,22)),m,poly([(60,-40),(900,-40),(850,380),(660,420),(640,480),(330,478),(300,400),(240,260),(60,200)],16)); c=hero('act_behind').crop((330,700,810,1093)); a=np.asarray(c).copy(); yy=np.arange(a.shape[0])[:,None]; a[...,3]=(a[...,3]*np.clip(yy/90.,0,1)).astype('uint8')
    c=relight(size(Image.fromarray(a),1.35),(.7,1.,.12),-1,.5,key=1.0,rim=1.2,gamma=1.4,own=.92,width=6); put(im,c,215,-42); return glow(im,250,430,150,(.45,.8,.05),.45)
@card
def mow_down():
    im=dark((26,23,18)); yy,xx=np.mgrid[0:H,0:W]/np.float64(K); u,v=(xx-480)/360,(yy-335)/165; r=np.hypot(u,v); th=np.arctan2(v,u); wd=.035+.05*np.clip((np.cos(th-.5)+1)/2,0,1); g=np.exp(-((r-1)/wd)**2)+.45*np.exp(-np.abs(r-1)/.16)
    im=Image.fromarray(((1-(1-np.asarray(im)/255.)*(1-np.clip(g[...,None]*np.array([1.,.86,.55]),0,1)))*255).astype('uint8')); t=(1.,.86,.55)
    for p,h,x,y,fl,dx,dy,a in (('forest_slime/chr_forest_slime_idle_stand.png',150,625,20,False,-.5,1,-24),('mushroom_folk/chr_mushroom_folk_idle_stand.png',165,125,12,True,.5,1,30),('shadow_hound/chr_shadow_hound_idle_stand.png',180,585,350,False,-.5,-1,-20),('sprout_stag/chr_sprout_stag_idle_stand.png',265,30,262,True,.7,-.8,27)):
        c=relight(turn(foe(p,h,fl),a),t,dx,dy,key=1.1,rim=1.7,own=.5); im=smear(im,c,x,y,(480-x-c.width/K/2)*.28,(300-y-c.height/K/2)*.28,t,k=.5); put(im,c,x,y)   # thrown outward by the cut
    return put(im,relight(size(hero('act_cut'),.27),t,0,1,key=1.7,rim=1.2,width=5),345,180)
if __name__=='__main__':
    os.makedirs(O,exist_ok=True)
    for n,f in C.items():
        if ONLY and n not in ONLY: continue
        r=f()
        if isinstance(r,tuple):   # the fawn in the eye goes in small, clipped to the iris
            im,(x,y),d=r; q=im.copy(); put(q,d,x-d.width/K/2+3,y-36); k=Image.new('L',(W,H),0); ImageDraw.Draw(k).ellipse([v*K for v in (x-46,y-40,x+46,y+44)],fill=255); r=Image.composite(q,im,k.filter(ImageFilter.GaussianBlur(3)))
        r.convert('RGB').save(f'{O}/{n}_k.png')
