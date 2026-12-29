"""The hero cards with the hooded hero (2026-12-30), laid out so that his hood and the action stay clear of the cost and the type badge.
usage: comp_p.py CAND_DIR OUT_DIR [id ...]"""
import cut
cut.T='/mnt/project-files/player/hood/'
from comp_n import *
from comp_n import P,O,ONLY
R={}
def card(f): R[f.__name__]=f; return f
def moon(im,x,y,r):
    n=round(2*r*K); g=np.random.default_rng(11); f=np.zeros((n,n))
    for k,w in ((5,1.),(11,.5),(26,.25)): f+=w*np.asarray(Image.fromarray((g.random((k,k))*255).astype('uint8')).resize((n,n),Image.BICUBIC)).astype(float)/255
    f=(f-f.min())/np.ptp(f); yy,xx=np.mgrid[0:n,0:n]/(n/2)-1; e=np.sqrt(np.clip(1-np.hypot(xx,yy)**2,0,1)); v=(.62+.38*np.clip((f-.28)*3.2,0,1))*(.72+.28*e)
    m=Image.fromarray(np.clip(v[...,None]*np.array([212,220,232]),0,255).astype('uint8')); q=Image.new('L',(n*2,n*2),0); ImageDraw.Draw(q).ellipse((6,6,n*2-6,n*2-6),fill=255); im.paste(m,(round((x-r)*K),round((y-r)*K)),q.resize(m.size,Image.LANCZOS)); return im
@card
def brace():
    im=glow(dark((20,22,30)),690,170,330,(.20,.24,.34)); moon(im,690,165,150); c=relight(size(hero('act_high'),.74),(.78,.86,1.),0,-1,key=1.35,rim=1.1,gamma=1.1,own=.8); return put(im,c,690-c.width/K/2-6,72)
@card
def iron_block():
    im=cand('iron_block_n_s38_1'); im=Image.composite(dark((24,23,22)),im,poly([(600,-40),(1000,-40),(1000,420),(900,400),(760,420),(690,400),(600,380)],10)); im=Image.fromarray(np.pad(np.asarray(im)[:,:-round(56*K)],((0,0),(round(56*K),0),(0,0)),mode='edge')); im=Image.composite(dark((22,20,19)),im,poly([(-60,-60),(64,-60),(64,660),(-60,660)],10))
    h=hero('head_left'); h=relight(size(h,.92),(1.,.6,.25),-1,0,key=1.25,rim=1.,gamma=1.25,own=.75,width=7); return put(im,h,590,12)
@card
def observe():
    im=glow(dark((16,22,30)),360,360,330,(.10,.26,.42)); im=glow(im,350,350,160,(.12,.34,.5))
    d=relight(foe('sprout_stag/chr_sprout_stag_idle_stand.png',300,True),(.55,.85,1.),.3,-1,key=2.2,rim=1.1,gamma=1.1,own=.85,width=5); put(im,d,250,236)
    h=relight(size(hero('head_q_back'),1.0),(.5,.8,1.),-1,-.2,key=1.0,rim=1.2,gamma=1.3,own=.75,width=7); return put(im,h.transpose(Image.FLIP_LEFT_RIGHT),520,10)
@card
def water_stance():
    im=cand('water_stance_d17_1'); im=Image.composite(dark((12,20,20)),im,poly([(462,205),(508,205),(506,280),(464,280)],7)); w=round(190*K); a=np.asarray(im); l=np.concatenate([a[:,:w//2],a[:,:w-w//2][:,::-1]],1); im=Image.fromarray(np.concatenate([l,a[:,:-w]],1))
    im=Image.composite(dark((13,15,15)),im,poly([(20,275),(170,275),(170,372),(20,372)],14))
    c=relight(size(hero('full_front'),.185),(.3,1.,.8),0,1,key=1.9,rim=1.2,gamma=1.1,width=3); x,y=676-c.width/K/2,292-c.height/K; r=c.transpose(Image.FLIP_TOP_BOTTOM); a=np.asarray(r).astype(float); a[...,3]*=np.linspace(.5,0,r.height)[:,None]; put(im,Image.fromarray(a.astype('uint8')),x,288); put(im,c,x,y); return glow(im,660,190,34,(1.,.6,.2))
@card
def dash_in():
    im=glow(dark((17,21,30)),330,430,330,(.02,.2,.6)); c=turn(relight(size(hero('act_cut'),.53),(.3,.6,1.),-1,.1,key=1.8,rim=1.2,gamma=1.15,own=.75),-13); im=smear(im,c,330,76,-330,18,(.25,.6,1.)); return put(im,c,330,76)
def man(n,k,t,dx,dy,a=0,**o): c=size(piece(n),k); return relight(turn(c,a) if a else c,t,dx,dy,**{**dict(key=1.8,rim=1.2,gamma=1.15,own=.78,width=6),**o})
@card
def feint():
    im=glow(dark((22,19,28)),640,300,430,(.20,.08,.36)); im=floor(im,535,(.10,.05,.18)); v=(.66,.36,1.)
    for n,k,x,y,b in (('hood_charge',.54,-140,222,.7),('hood_over',.58,48,192,.85)):   # the nearer pose hides the one before it
        q=size(piece(n),k); m=Image.new('L',(W,H),0); m.paste(q.getchannel('A').point(lambda v:round(v*.85)),(round(x*K),round(y*K))); im=ghost(Image.composite(glow(dark((22,19,28)),640,300,430,(.20,.08,.36)),im,m),q,x,y,v,b)
    c=man('hood_thrust',.64,(.8,.64,1.),.6,-.8); im=smear(im,c,306,56,-70,8,v,k=.35); put(im,c,306,56); return glow(im,930,188,46,(.75,.5,1.),.5)
@card
def boar_rush():
    im=cand('bg_boar_4'); im=Image.composite(im,dark((40,10,10)),poly([(-40,-40),(1000,-40),(1000,420),(700,450),(-40,430)],40)); im=shift(im,60,-10) if 0 else im; t=(1.,.34,.2)
    c=man('hood_charge',.52,t,-.9,-.5,-6,rim=1.5); im=smear(im,c,215,205,-190,-6,t,k=.5); put(im,c,215,205); return im
@card
def leap_back():
    t=(1.,.62,.22); im=glow(dark((34,22,10)),720,470,330,(.75,.38,.10)); m=cand('leap_back_d17_1').transpose(Image.FLIP_LEFT_RIGHT); im=Image.composite(m,im,poly([(700,40),(1000,-40),(1000,640),(560,640)],50))
    s=turn(size(piece('foe_stag_f2'),.66),24); s=relight(s,t,-1,.3,key=1.7,rim=1.4,gamma=1.2,own=.75,width=7); put(im,s,560,165); im=glow(im,610,500,110,(1.,.75,.4)); im=burst(im,610,515,(1.,.72,.3),190,340,28,70,230,8,w=9,k=.8)
    c=man('hood_leap',.44,t,1,.2)
    for x,y,k in ((400,52,.20),(352,26,.32)): im=ghost(im,c,x,y,t,k)
    return put(im,c,296,2)
@card
def shield_push():
    t=(1.,.55,.28); im=glow(dark((26,22,20)),620,330,340,(.42,.18,.07)); f=turn(size(piece('foe_mushroom_e1'),.56),-16); f=relight(f,t,-1,.2,key=2.3,rim=1.3,gamma=1.15,own=.85,width=8); im=smear(im,f,566,10,-90,40,t,k=.5); put(im,f,566,10); im=glow(im,610,330,120,(1.,.6,.3)); im=burst(im,600,330,(1.,.7,.4),-95,60,34,90,300,5,w=8,k=.9)
    c=man('hood_bash',.70,t,1,-.1); im=smear(im,c,-45,216,-110,20,t,k=.35); put(im,c,-45,216); return glow(im,618,350,46,(1.,.85,.6))
@card
def thrust_away():
    t=(.35,.9,1.); im=glow(dark((20,23,25)),640,350,380,(.03,.30,.36)); f=turn(size(piece('foe_soldier_e3'),.47),-14); f=relight(f,t,-1,.3,key=2.3,rim=1.2,gamma=1.15,own=.85,width=7); im=smear(im,f,580,60,-110,60,t,k=.4); im=burst(im,610,385,(.35,.95,1.),-68,14,40,110,420,4,w=9,k=.75); put(im,f,572,4)
    c=man('hood_palm',.68,t,1,-.1); im=smear(im,c,-60,232,-100,10,t,k=.3); put(im,c,-60,232); im=glow(im,600,390,110,(.1,.7,.8)); return glow(im,604,388,38,(.8,1.,1.))
@card
def mow_down():
    im=dark((26,23,18)); yy,xx=np.mgrid[0:H,0:W]/np.float64(K); u,v=(xx-560)/345,(yy-345)/150; r=np.hypot(u,v); th=np.arctan2(v,u); wd=.035+.05*np.clip((np.cos(th-.5)+1)/2,0,1); g=np.exp(-((r-1)/wd)**2)+.45*np.exp(-np.abs(r-1)/.16); t=(1.,.86,.55); im=screen(im,g[...,None]*np.array(t))
    for p,h,x,y,fl,dx,dy,a in (('forest_slime/chr_forest_slime_idle_stand.png',190,735,10,False,-.5,1,-22),('mushroom_folk/chr_mushroom_folk_idle_stand.png',225,96,236,True,.7,.1,30),('shadow_hound/chr_shadow_hound_idle_stand.png',185,680,330,False,-.5,-1,-14)):
        c=relight(turn(foe(p,h,fl),a),t,dx,dy,key=1.6,rim=1.6,gamma=1.2,own=.6); im=smear(im,c,x,y,(560-x-c.width/K/2)*.28,(320-y-c.height/K/2)*.28,t,k=.5); put(im,c,x,y)
    return put(im,relight(size(hero('act_cut'),.36),t,.6,-.6,key=1.9,rim=1.1,gamma=1.15,own=.8,width=5),392,92)
if __name__=='__main__':
    for n,f in R.items():
        if not ONLY or n in ONLY: f().convert('RGB').save(f'{O}/{n}_p.png')
