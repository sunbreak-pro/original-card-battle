"""Shared by the layouts: cutting the hero's reference pictures out of their light ground, and lighting a cut-out for a dark scene."""
import os
import numpy as np
from scipy.ndimage import label
from PIL import Image,ImageDraw,ImageFilter,ImageChops
T='/mnt/project-files/player/turnaround/'
BLADE={'act_behind':[(796,671),(817,658),(1085,1048),(1102,1092),(1064,1048)],'act_cut':[(813,494),(1092,220),(1129,192),(1112,250),(848,508)],
  'act_high':[(584,655),(621,655),(617,1086),(604,1119),(591,1086)],'act_low':[(101,89),(151,82),(480,138),(480,166),(151,111)]}   # the steel is as light as the ground
def grey(im,zone=None,left=.16,lo=182,hi=222,soft=10,lift=1.):
    """The cloak is a dull grey (the reference pictures were first painted blue): takes the colour out of the cloak's blue, not out of the navy tunic."""
    a=np.asarray(im.convert('RGB')).astype(float); mx,mn=a.max(2),a.min(2); c=np.maximum(mx-mn,1e-6); r,g,b=a[...,0],a[...,1],a[...,2]
    h=np.where(mx==b,240+60*(r-g)/c,np.where(mx==g,120+60*(b-r)/c,0)); m=np.clip((h-lo)/soft,0,1)*np.clip((hi-h)/soft,0,1)*np.clip((c/np.maximum(mx,1)-.06)*12,0,1)
    m=np.asarray(Image.fromarray((m*255).astype('uint8')).filter(ImageFilter.MedianFilter(5)).filter(ImageFilter.GaussianBlur(1.5))).astype(float)/255
    if zone is not None: m=m*np.asarray(zone).astype(float)/255
    l=(a@np.array([.3,.5,.2]))[...,None]*lift; m=m[...,None]; return Image.fromarray(np.clip(a*(1-m)+(a*left+l*np.array([1.0,.99,.97])*(1-left))*m,0,255).astype('uint8'))
def hero(name,box=None):
    im=grey(Image.open(T+name+'.png').convert('RGB')); a=np.asarray(im).astype(int); g=np.median(np.concatenate([a[:8].reshape(-1,3),a[:,:8].reshape(-1,3)]),0)
    near=(np.abs(a-g).max(2)<26)&(np.ptp(a,axis=2)<16); lab=Image.fromarray((near*255).astype('uint8')).convert('L')
    w,h=lab.size; pad=Image.new('L',(w+2,h+2),255); pad.paste(lab,(1,1)); ImageDraw.floodfill(pad,(0,0),128)
    f=np.asarray(pad)[1:-1,1:-1]!=128; n,k=label(near&f); size=np.bincount(n.ravel()); f&=~((size>700)&(np.arange(k+1)>0))[n]   # the ground between the legs
    f=Image.fromarray((f*255).astype('uint8')).filter(ImageFilter.MinFilter(3)).filter(ImageFilter.GaussianBlur(.8))
    if name in BLADE:
        b=Image.new('L',(w*2,h*2)); ImageDraw.Draw(b).polygon([(x*2,y*2) for x,y in BLADE[name]],fill=255); f=ImageChops.lighter(f,b.resize((w,h),Image.LANCZOS))
    im=im.convert('RGBA'); im.putalpha(f); return im.crop(box) if box else im.crop(im.getchannel('A').point(lambda v:255*(v>128)).getbbox())
def relight(c,tint,dx,dy,key=1.3,rim=1.,gamma=1.5,own=.6,width=9):
    """tint: the scene's light 0..1; (dx,dy): where it comes from; own: how much of the clothes' own colour stays."""
    a=np.asarray(c).astype(float); rgb=a[...,:3]/255; al=a[...,3:]/255; l=rgb.mean(2,keepdims=True); t=np.array(tint)
    A=c.getchannel('A'); far=ImageChops.offset(A,round(-dx*width),round(-dy*width)).filter(ImageFilter.GaussianBlur(width*.45)); r=np.clip(np.asarray(A).astype(float)-np.asarray(far),0,255)[...,None]/255
    w,h=c.size; yy,xx=np.mgrid[0:h,0:w]; s=((xx/w-.5)*dx+(yy/h-.5)*dy)[...,None]; side=np.clip(.55+s*.9,.12,1.1)
    out=((rgb**gamma)*own+(l**gamma)*(1-own)*t*1.3)*key*side*(.55+.45*t/max(tint)*1.0)+r*t*rim*(.35+l)
    fire=np.clip((rgb[...,:1]-rgb[...,2:]-.33)*4,0,1)*np.clip((l-.42)*5,0,1)*(yy/h>.38)[...,None]
    m=Image.fromarray((fire[...,0]*255).astype('uint8')).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.MinFilter(9)).filter(ImageFilter.GaussianBlur(3)); fire=np.asarray(m)[...,None]/255*np.clip((l-.3)*5,0,1); out=out*(1-fire)+rgb*fire   # the lantern keeps its own light
    return Image.fromarray((np.concatenate([np.clip(out,0,1),al],2)*255).astype('uint8'))
