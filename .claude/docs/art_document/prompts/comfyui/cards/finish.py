"""usage: finish.py CAND_DIR : two pictures finished by hand. leap_back_f.jpg = leap_back_1 without the grip under the chin;
kesa_cut_f.jpg = a slash of light drawn here over the soft dark of kesa_cut_1."""
import sys,os,numpy as np,cv2
D=sys.argv[1]; P=lambda n:os.path.join(D,n+'.jpg'); rng=np.random.default_rng(7)
a=cv2.imread(P('leap_back_1')); m=np.zeros(a.shape[:2],np.uint8)
cv2.fillPoly(m,[np.array([[508,252],[518,240],[540,233],[549,231],[554,238],[552,249],[530,268],[516,272],[508,264]])],255)
b=cv2.inpaint(a,m,4,cv2.INPAINT_TELEA); cv2.imwrite(P('leap_back_f'),b,[1,94])
W,H=1920,1176
bg=cv2.imread(P('kesa_cut_1')).astype(np.float32); hot=(bg.max(2)>70).astype(np.uint8)*255
bg=cv2.inpaint(bg.astype(np.uint8),cv2.dilate(hot,np.ones((25,25))),5,cv2.INPAINT_TELEA)
bg=cv2.resize(cv2.GaussianBlur(bg,(0,0),9),(W,H),interpolation=cv2.INTER_CUBIC).astype(np.float32)*.8
y,x=np.mgrid[0:H,0:W].astype(np.float32)
A,B=np.array([1790.,70.]),np.array([130.,1090.]); L=np.linalg.norm(B-A); u=(B-A)/L; n=np.array([-u[1],u[0]])   # n: to the lower right? sign below
s=((x-A[0])*u[0]+(y-A[1])*u[1])/L; d=(x-A[0])*n[0]+(y-A[1])*n[1]
if n[1]<0: d=-d
t=np.clip(s,0,1); inside=((s>0)&(s<1)).astype(np.float32)
mid=150*np.sin(np.pi*t)**1.0-75; prof=np.clip(np.sin(np.pi*t**.85),0,1)**1.25
out=mid+62*prof; inn=mid-62*prof            # the sharp outer edge and the inner edge
aa=lambda v:np.clip(v+.5,0,1)
body=aa(out-d)*aa(d-inn)*inside
k=np.clip((d-inn)/np.maximum(out-inn,1e-3),0,1)       # 0 inner … 1 outer
def noise1(sc,seed):
    r=np.random.default_rng(seed).random(400); q=(d*sc)%399; i=q.astype(int); f=q-i; return r[i]*(1-f)+r[i+1]*f
C=lambda r,g,b:np.array([b,g,r],np.float32)
col=np.where((k>.62)[...,None],C(255,252,236),np.where((k>.36)[...,None],C(255,214,120),C(232,150,48)))
im=bg.copy()
# trailing cel streaks on the inner side
tr=np.clip((inn-d)/(190*prof+1e-3),0,1); streak=(noise1(.11,3)>.35+.6*tr)&(d<inn)&(tr<1)&(s>.08)&(s<.97)
st=cv2.GaussianBlur(streak.astype(np.float32)*(1-tr)**1.3*.75,(0,0),1.2); im=im*(1-st[...,None])+C(214,122,34)*st[...,None]
g=cv2.GaussianBlur(body,(0,0),70)*1.0+cv2.GaussianBlur(body,(0,0),22)*.55
im=im+C(255,160,60)*g[...,None]*.55
im=im*(1-body[...,None])+col*body[...,None]
# sparks: small slivers along the cut
for i in range(46):
    q=rng.uniform(.06,.94); off=rng.choice([-1,1])*rng.uniform(40,210)*np.sin(np.pi*q); c=A+u*L*q+np.array([-u[1],u[0]])*(75*0+off)
    ln=rng.uniform(8,38); ang=np.arctan2(u[1],u[0])+rng.normal(0,.22); v=np.array([np.cos(ang),np.sin(ang)]); w=np.array([-v[1],v[0]])*rng.uniform(1.5,4.5)
    p=np.array([c-v*ln,c+w,c+v*ln,c-w]); cv2.fillPoly(im,[np.round(p*8).astype(np.int32)],tuple(float(z) for z in (C(255,226,150) if i%3 else C(255,170,70))),cv2.LINE_AA,3)
im=cv2.resize(np.clip(im,0,255).astype(np.uint8),(960,588),interpolation=cv2.INTER_AREA); cv2.imwrite(P('kesa_cut_f'),im,[1,95])
