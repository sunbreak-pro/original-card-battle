"""The seven cards redone after the notes of 2026-12-29 22:27. usage: comp_n.py CAND_DIR OUT_DIR [id ...]"""
from comp_h import *
from comp_h import P,O,ONLY
def shift(im,dx,dy): return im.transform((W,H),Image.AFFINE,(1,0,-dx*K,0,1,-dy*K),Image.BICUBIC)
def part(im,pts,blur=1.5): c=im.convert('RGBA'); c.putalpha(poly(pts,blur)); return c
N={}
def card(f): N[f.__name__]=f; return f
@card
def iron_block():
    """The bite is on the raised forearm, the fist stands clear above the snout, and the hero is seen behind his arm."""
    a=cand('iron_block_h_s35_2'); b=cand('iron_block_f2_1'); im=dark((24,24,25)); dy=52
    h=hero('head_left'); h=size(h,.72); h=relight(h,(1.,.6,.25),-1,-.1,key=.85,rim=1.1,gamma=1.6,own=.7,width=7); put(im,h,615,30)
    im=Image.composite(im,dark((20,20,21)),poly([(560,-40),(1000,-40),(1000,640),(560,640)],26).point(lambda v:v))
    hd=part(a,[(-40,-40),(500,-40),(505,190),(500,205),(478,250),(462,310),(440,330),(470,470),(470,600),(-40,600)],5); s=Image.new('RGBA',(W,H)); s.paste(hd,(0,round(dy*K)),hd); im.paste(s,(0,0),s)
    up=Image.new('L',(W,H),0); d=ImageDraw.Draw(up); d.line([(v[0]*K,v[1]*K) for v in ((452,530),(560,560),(700,570))],fill=255,width=round(104*K),joint='curve'); d.polygon([(v[0]*K,v[1]*K) for v in ((600,500),(660,500),(760,470),(960,470),(960,600),(560,600))],fill=255)
    cl=glow(dark((40,38,36),7),470,440,190,(.42,.22,.08)); cl=np.asarray(cl).astype(float); yy,xx=np.mgrid[0:H,0:W]/K; f=.82+.3*np.sin(xx*.035+yy*.09+2*np.sin(yy*.03)); im.paste(Image.fromarray(np.clip(cl*f[...,None],0,255).astype('uint8')),(0,0),up.filter(ImageFilter.GaussianBlur(3)))
    arm=part(b,[(606,196),(640,150),(690,146),(752,176),(758,300),(748,330),(758,430),(778,500),(772,546),(620,500),(640,420),(660,340),(650,300),(650,262),(612,250)],2).crop([round(v*K) for v in (596,140,790,552)])
    arm=arm.resize((round(arm.width*1.12),round(arm.height*1.12)),Image.LANCZOS); arm=turn(arm,4); put(im,arm,352,46)
    for pts in ([(330,150),(360,162),(400,161),(440,158),(470,154),(488,160),(498,176),(500,196),(496,206),(486,232),(474,212),(462,226),(450,212),(438,232),(424,214),(410,232),(394,218),(376,236),(330,230)],[(330,262),(372,262),(390,290),(404,276),(420,298),(436,282),(452,302),(470,284),(480,292),(476,312),(462,322),(440,318),(410,318),(380,322),(350,330)]):
        j=part(a if pts[0][1]<200 else b,pts,1.2); s=Image.new('RGBA',(W,H)); s.paste(j,(0,round(dy*K)),j); im.paste(s,(0,0),s)
    im=glow(im,450,300,120,(.9,.42,.12)); return glow(im,446,262+dy-20,34,(1,.85,.5))
C_='/mnt/project-files/cards/parts/cut/'
def piece(n): c=Image.open(C_+n+'.png').convert('RGBA'); return c.crop(c.getchannel('A').point(lambda v:255*(v>60)).getbbox())
def screen(im,a): return Image.fromarray(((1-(1-np.asarray(im)/255.)*(1-np.clip(a,0,1)))*255).astype('uint8'))
def ghost(im,c,x,y,tint,k):
    """An afterimage: the folds in one colour, brighter at the outline."""
    q=Image.new('RGBA',(W,H)); q.paste(c,(round(x*K),round(y*K)),c); a=np.asarray(q).astype(float)/255; al=a[...,3:]; l=a[...,:3].mean(2,keepdims=True)
    A=q.getchannel('A'); e=np.asarray(ImageChops.subtract(A,A.filter(ImageFilter.GaussianBlur(7)))).astype(float)[...,None]/255; return screen(im,(l*al*.85+e*1.5+al*.06)*np.array(tint)*k)
def burst(im,x,y,c,a0,a1,n,r0,r1,seed,w=7,k=.5):
    import random
    rnd=random.Random(seed); l=Image.new('L',(W,H),0); d=ImageDraw.Draw(l)
    for _ in range(n):
        a=math.radians(rnd.uniform(a0,a1)); s=rnd.uniform(.2,.5)*r0; e=rnd.uniform(r0,r1); b=rnd.uniform(.3,1)*w/e; d.polygon([((x+math.cos(a)*s)*K,(y+math.sin(a)*s)*K),((x+math.cos(a-b)*e*.6)*K,(y+math.sin(a-b)*e*.6)*K),((x+math.cos(a)*e)*K,(y+math.sin(a)*e)*K),((x+math.cos(a+b)*e*.6)*K,(y+math.sin(a+b)*e*.6)*K)],fill=rnd.randint(90,255))
    return screen(im,np.asarray(l.filter(ImageFilter.GaussianBlur(2.2))).astype(float)[...,None]/255*np.array(c)*k)
def floor(im,y,c): 
    yy,xx=np.mgrid[0:H,0:W]/np.float64(K); g=np.clip((yy-y)/40,0,1)*np.exp(-np.clip(yy-y,0,None)/130)*(.5+.5*np.exp(-((xx-480)/420)**2)); return screen(im,g[...,None]*np.array(c))
@card
def feint():
    im=glow(dark((22,19,28)),560,300,430,(.20,.08,.36)); im=floor(im,520,(.10,.05,.18)); v=(.66,.36,1.)
    for n,k,x,y,b in (('pose_over_4',.58,-46,8,.62),('pose_charge_e2',.60,118,22,.8)): im=ghost(im,size(piece(n),k),x,y,v,b)
    c=size(piece('pose_thrust_w2'),.72); im=smear(im,relight(c,v,1,-.3),295,98,-70,-8,v,k=.35); c=relight(c,(.78,.6,1.),.6,-.8,key=1.75,rim=1.0,gamma=1.35,own=.8,width=6); put(im,c,295,98); return glow(im,945,200,46,(.75,.5,1.),.5)
@card
def boar_rush():
    im=cand('bg_boar_4'); im=Image.composite(im,dark((40,10,10)),poly([(-40,-40),(1000,-40),(1000,420),(700,450),(-40,430)],40)); im=im.point(lambda v:round(v*.92)); im=shift(im,-30,-22) if 0 else im
    t=(1.,.30,.18); c=turn(size(piece('pose_charge_4'),.50),-10); c=relight(c,t,-.9,-.5,key=1.5,rim=1.5,gamma=1.4,own=.7,width=7); im=smear(im,c,205,150,-190,-6,t,k=.5); put(im,c,205,150); return im
@card
def leap_back():
    m=cand('leap_back_d17_1').transpose(Image.FLIP_LEFT_RIGHT); im=Image.composite(dark((34,22,10)),m,poly([(-40,-40),(420,-40),(480,300),(420,640),(-40,640)],40)); t=(1.,.62,.22)
    s=turn(size(piece('foe_stag_f2'),.78),24); s=relight(s,t,-1,.3,key=1.5,rim=1.4,gamma=1.25,own=.75,width=7); im=glow(im,500,470,230,(.9,.5,.15)); put(im,s,430,70); im=glow(im,485,478,110,(1.,.75,.4)); im=burst(im,490,500,(1.,.72,.3),195,345,30,70,240,8,w=9,k=.8)
    c=turn(size(piece('pose_leap_3'),.52),14); c=relight(c,t,1,.2,key=1.6,rim=1.2,gamma=1.35,own=.72,width=6)
    for i,(x,y,k) in enumerate(((128,64,.20),(70,28,.32))): im=ghost(im,c,x,y,t,k)
    return put(im,c,4,0)
@card
def shield_push():
    t=(1.,.55,.28); im=glow(dark((26,22,20)),560,250,360,(.42,.18,.07)); im=floor(im,520,(.16,.09,.05))
    f=turn(size(piece('foe_mushroom_e1'),.52),-14); f=relight(f,t,-1,.05,key=2.3,rim=1.3,gamma=1.15,own=.85,width=8); im=smear(im,f,512,62,-90,10,t,k=.5); put(im,f,512,62); im=glow(im,560,215,120,(1.,.6,.3)); im=burst(im,548,215,(1.,.7,.4),-75,75,34,90,300,5,w=8,k=.9)
    c=size(piece('pose_bash_1'),.62); c=relight(c,t,1,-.1,key=1.6,rim=1.2,gamma=1.4,own=.75,width=6); im=smear(im,c,32,20,-110,0,t,k=.35); put(im,c,32,20); return glow(im,556,215,48,(1.,.85,.6))
@card
def thrust_away():
    t=(.35,.9,1.); im=glow(dark((20,23,25)),540,190,380,(.03,.30,.36)); im=floor(im,520,(.04,.13,.15))
    f=turn(size(piece('foe_soldier_e3'),.52),-8); f=relight(f,t,-1,.1,key=2.3,rim=1.2,gamma=1.15,own=.85,width=7); im=smear(im,f,505,78,-120,8,t,k=.4); im=burst(im,520,165,(.35,.95,1.),-32,48,40,110,420,4,w=9,k=.75); put(im,f,505,78)
    c=size(piece('pose_palm_e1'),.62); c=relight(c,t,1,-.1,key=1.6,rim=1.2,gamma=1.4,own=.75,width=6); im=smear(im,c,-32,30,-100,0,t,k=.3); put(im,c,-32,30); im=glow(im,520,160,110,(.1,.7,.8)); return glow(im,522,160,40,(.8,1.,1.))
if __name__=='__main__':
    for n,f in N.items():
        if not ONLY or n in ONLY: f().convert('RGB').save(f'{O}/{n}_n.png')
