"""Joins the repainted cards of 2026-12-29 with the parts of the layout that the paint pass spoiled. usage: finish_n.py CAND_DIR LAYOUT_DIR"""
import sys,os
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
P,L=sys.argv[1:3]; W,H=960,588
def cand(n): return Image.open(os.path.join(P,n+'.jpg')).convert('RGB').resize((W,H),Image.LANCZOS)
def lay(n): return Image.open(f'{L}/{n}_n.png').convert('RGB').resize((W,H),Image.LANCZOS)
def zone(pts,blur=8):
    m=Image.new('L',(W,H),0); ImageDraw.Draw(m).polygon(pts,fill=255); return m.filter(ImageFilter.GaussianBlur(blur))
def save(im,n): im.save(os.path.join(P,n+'_n_fin.jpg'),quality=95)
def clear(im):   # the paint pass leaves a small mark in the lower right corner
    a=np.asarray(im).copy(); a[564:588,920:960]=a[564:588,870:910]; return Image.composite(Image.fromarray(a),im,zone([(926,568),(980,568),(980,620),(926,620)],3))
save(clear(cand('feint_n_s50_2')),'feint'); save(clear(cand('boar_rush_n_s50_2')),'boar_rush'); save(clear(cand('leap_back_n_s50_2')),'leap_back'); save(cand('iron_block_n_s38_1'),'iron_block')
s=cand('shield_push_n_s38_1'); save(Image.composite(lay('shield_push'),s,zone([(585,215),(735,215),(775,250),(785,345),(770,470),(790,530),(520,530),(515,340),(600,320)],7)),'shield_push')   # two eyes on the stalk, a loose hand
t=cand('thrust_away_n_s38_1'); l=lay('thrust_away'); t=Image.composite(l,t,zone([(80,175),(165,175),(170,235),(140,262),(60,300),(0,360),(-40,360),(-40,300),(70,235)],5)); save(Image.composite(l,t,zone([(455,95),(530,95),(530,185),(455,185)],6)),'thrust_away')   # the sword hand was lost
