"""押し流し and 血風: the painted wave and whirlwind with the first layer's enemies carried off in them. usage: comp_m.py CAND_DIR OUT_DIR"""
from comp_h import *
from comp_h import P
import random
def save(im,n): im.convert('RGB').resize((960,588),Image.LANCZOS).save(os.path.join(P,n+'_m_fin.jpg'),quality=95)
def over(im,src,pts,blur): return Image.composite(src,im,poly(pts,blur))
def drops(im,x,y,c,n,seed,r0,r1,bend):   # tapered drops flying along the spiral
    rnd=random.Random(seed); l=Image.new('RGB',(W*2,H*2)); d=ImageDraw.Draw(l); k=K*2
    for _ in range(n):
        a=rnd.uniform(0,6.283); r=rnd.uniform(r0,r1); s=rnd.uniform(8,34); w=rnd.uniform(1,2.6); px,py=x+math.cos(a)*r*1.3,y+math.sin(a)*r; t=a+math.pi/2-bend; u,v=math.cos(t),math.sin(t)
        d.polygon([(px*k,py*k),((px+u*s*.8-v*w)*k,(py+v*s*.8+u*w)*k),((px+u*s)*k,(py+v*s)*k),((px+u*s*.8+v*w)*k,(py+v*s*.8-u*w)*k)],fill=c)
    l=l.resize((W,H),Image.LANCZOS); return ImageChops.screen(ImageChops.screen(im,l),l.filter(ImageFilter.GaussianBlur(5)))
b=cand('wash_back_m_3'); im=b.copy(); t=(.55,.78,1.)
for p,h,x,y,fl,a in (('forest_slime/chr_forest_slime_idle_stand.png',190,735,60,False,-24),('mushroom_folk/chr_mushroom_folk_idle_stand.png',300,520,85,True,-52)):
    c=relight(turn(foe(p,h,fl),a),t,-1,.1,key=3.2,rim=1.7,own=.75,gamma=1.25); im=smear(im,c,x,y,-90,20,t,k=.4); put(im,c,x,y)
im=over(im,b,[(-40,-40),(500,-40),(560,120),(560,250),(470,300),(560,360),(760,415),(1000,375),(1000,640),(-40,640)],7); save(im,'wash_back')   # the crest and the foam stand in front
b=cand('blood_gale_m_4'); im=Image.composite(dark((26,8,10)),b,poly([(330,120),(560,110),(640,260),(540,400),(330,400),(260,260)],50).point(lambda v:round(v*.55))); t=(1.,.34,.42)
c=relight(turn(foe('shadow_hound/chr_shadow_hound_idle_stand.png',330,True),24),t,-.3,-1,key=1.3,rim=1.9,own=.45,width=12); im=smear(im,c,150,-30,-70,60,t,k=.45); put(im,c,150,-30)
im=drops(im,400,250,(255,70,80),46,4,120,330,.25); save(im,'blood_gale')
