"""Joins the painted hero cards with the parts of the layout that the paint pass spoiled. usage: finish_k.py CAND_DIR LAYOUT_DIR"""
import sys,os
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
from PIL import ImageChops
from cut import grey,hero
P,L=sys.argv[1:3]; W,H=960,588
def cand(n): return Image.open(os.path.join(P,n+'.jpg')).convert('RGB').resize((W,H),Image.LANCZOS)
def lay(n): return Image.open(f'{L}/{n}_k.png').convert('RGB').resize((W,H),Image.LANCZOS)
def save(im,n): im.save(os.path.join(P,n+'_k_fin.jpg'),quality=95)
yy,xx=np.mgrid[0:H,0:W]
def mix(a,b,m): m=np.clip(m,0,1)[...,None]; return Image.fromarray((np.asarray(a)*(1-m)+np.asarray(b)*m).astype('uint8'))
def zone(pts,blur=8):
    m=Image.new('L',(W,H),0); ImageDraw.Draw(m).polygon(pts,fill=255); return m.filter(ImageFilter.GaussianBlur(blur))
def body(n,k,x,y,a=0):   # where the layout put the hero, so that the scene behind keeps its own colour
    c=hero(n).getchannel('A'); c=c.resize((round(c.width*k),round(c.height*k)),Image.LANCZOS); c=c.rotate(a,expand=True) if a else c
    m=Image.new('L',(W,H),0); m.paste(c,(x,y)); return m.filter(ImageFilter.MaxFilter(7)).filter(ImageFilter.GaussianBlur(2.5))
save(mix(cand('leap_back_k_s45_1'),lay('leap_back'),(xx-395)/90),'leap_back')              # the stag's face melted
save(lay('water_stance'),'water_stance'); save(lay('mow_down'),'mow_down')                  # the small figures turned round or lost their shapes
d=cand('dash_in_k_s45_1'); q=Image.fromarray(np.roll(np.asarray(d),(26,0),(0,1))); d=mix(d,q,1.6-np.hypot(xx-197,yy-164)/12); save(grey(d,ImageChops.multiply(body('act_cut',.62,250,-10,-13),zone([(300,160),(560,185),(600,120),(690,60),(740,130),(770,190),(765,240),(700,250),(640,300),(560,310),(480,400),(300,400)],6)),.42,185,235,lift=1.12),'dash_in')   # a stray gold spark
o=cand('observe_k_s55_2'); a=np.asarray(o)*(1-.8*np.clip(1.3-np.hypot((xx-770)/110,(yy-560)/90),0,1))[...,None]; save(Image.fromarray(a.astype('uint8')),'observe')
save(grey(cand('brace_k_s45_2'),ImageChops.multiply(body('act_high',.8,81,34),zone([(60,150),(420,140),(560,140),(900,300),(900,588),(620,588),(560,330),(540,250),(470,260),(430,330),(330,588),(60,588)],8)),.12,180,245,lift=1.05),'brace')
save(grey(cand('feint_k_s45_2'),zone([(440,310),(600,310),(660,360),(560,470),(520,588),(380,588)],8),.25,190,258,lift=1.1),'feint')
save(grey(cand('boar_rush_k_s45_1'),zone([(300,220),(560,220),(560,320),(440,480),(300,500)],8),.2,185,300),'boar_rush')
save(grey(cand('first_aid_k_s50_1'),ImageChops.lighter(zone([(0,-20),(330,-20),(200,60),(120,150),(0,240)],12),zone([(440,-20),(980,-20),(980,260),(800,230),(690,110),(560,60)],12)),.15,180,250),'first_aid')
