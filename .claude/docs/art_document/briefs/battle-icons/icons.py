"""戦闘のアイコン(予兆・状態)。64x64 の座標、光は左上。python3 icons.py <出力先> で svg を書く。"""
import sys, os, math, colorsys
K='#0d1019'
E=4.6   # 外の暗い縁(片側)
def p(d,f,s=None,w=0,o=1,t=''): return dict(d=d,f=f,s=s,w=w,o=o,t=t)
def c(x,y,r,f,**k): return p(f'M{x-r} {y}a{r} {r} 0 1 0 {2*r} 0a{r} {r} 0 1 0 {-2*r} 0z',f,**k)
def ln(d,s,w,o=1,t=''): return p(d,'none',s,w,o,t)
def rot(a,items,x=32,y=32,sc=1):
    t=f'translate({x} {y}) rotate({a}) scale({sc}) translate({-32} {-32})'
    return [dict(i,t=t+' '+i['t']) for i in items]
I={}; NAME={}
def add(id,name,*parts,top=()): I[id]=(list(parts),list(top)); NAME[id]=name

def sword(a='#eef0ff',b='#a99be6',e='#6b5aa8',g='#e0a94f',g2='#9a6a2b'):
    return [p('M32 -3L25 8V42H32z',a),p('M32 -3L39 8V42H32z',b),p('M35.5 11L39 8V42H35.5z',e),ln('M32 9V40','#5b4c92',1.6),
            p('M15 41Q32 46 49 41L47 48Q32 52 17 48z',g),p('M32 44Q42 43.500 49 41L47 48Q40 50 32 50z',g2),
            p('M28 49.500H36V60H28z','#7a4a35'),p('M33 49.500H36V60H33z','#4d2c22'),ln('M28 53L36 51M28 57.500L36 55.500','#c98d5a',1.6),
            c(32,63,4.6,g),c(33.500,64.500,2.6,g2)]
add('attack','攻撃',*rot(45,sword(),31,33,.98))

def shield(l,d,rim,rd,mark):
    o='M32 2L57 10V30C57 46 47 56 32 63C17 56 7 46 7 30V10z'; n='M32 9L50.500 15V30C50.500 42 43 50 32 55.500C21 50 13.500 42 13.500 30V15z'
    return [p(o,rim),p('M32 2L57 10V30C57 46 47 56 32 63z',rd),p(n,l),p('M32 9L50.500 15V30C50.500 42 43 50 32 55.500z',d),
            p('M32 17L41 31L32 47L23 31z',mark),p('M32 17L41 31L32 47z',rd),ln('M15.500 17.500L30 12.500','#ffffff',2,.75)]
add('guard','防御',*shield('#a9d8ea','#5b94b0','#e3f3f8','#38647c','#f3fbff'))

def boot(a,b,sole,cuff):
    return [p('M27 6H46L45 33Q46 40 50 44V52H11Q7 47 11 42Q24 39 27 30z',a),p('M38 6H46L45 33Q46 40 50 44V52H36Q40 40 38 26z',b),
            p('M9 50H51V57H9Q7 53 9 50z',sole),p('M24.500 3H48.500V12H24.500z',cuff),p('M39 3H48.500V12H39z','#b98a55'),
            ln('M27 22L36 25M25.500 29L35 32.500','#f0d3a0',2.2),ln('M14 45Q21 42.500 26 40','#ffffff',1.8,.45)]
add('move','移動',*rot(34,boot('#5d4a4a','#3d3038','#241d25','#84705f'),43,25,.72),*rot(-6,boot('#b9744a','#7c4530','#3a2430','#ecd2a2'),24,35,.86),
    ln('M53 44H63M50 52H61M55 60H64','#f3ead6',3.4))

def star(x,y,R,r,cols):
    out=[]; pts=[]
    for i in range(8):
        a=math.radians(-90+45*i); q=R if i%2==0 else r; pts.append((x+q*math.cos(a),y+q*math.sin(a)))
    for i in range(8):
        (x1,y1),(x2,y2)=pts[i],pts[(i+1)%8]; out.append(p(f'M{x} {y}L{x1:.1f} {y1:.1f}L{x2:.1f} {y2:.1f}z',cols[0] if i in(7,6) else cols[1] if i in(0,5) else cols[2]))
    return out
add('skill','技',*star(28,35,27,9,('#fff6cf','#ffd06a','#c9832f')),*star(52,12,10,3.4,('#fff6cf','#ffd06a','#d9943a')))
add('stance','構え',p('M11 2H17V63H11z','#c79a63'),p('M14.500 2H17V63H14.500z','#7b5534'),c(14,3,4,'#ffd98a'),
    p('M17 8Q30 2 40 9T61 9Q56 20 61 34Q50 41 40 34T17 35z','#c94b45'),p('M40 9Q50 15 61 9Q56 20 61 34Q50 41 40 34Q45 21 40 9z','#8e2c39'),p('M17 8Q24 5 30 5Q27 20 29 32Q23 32 17 35z','#e9776a'),
    c(39,21.500,6.500,'#ffe2a6'),c(41,20,5,'#b23c40'))
add('rest','休み',p('M36 6C17 9 8 26 15 42C22 57 42 61 54 47C38 50 25 38 27 23C28 15 31 10 36 6z','#d9dff0'),p('M15 42C22 57 42 61 54 47C44 52 24 52 15 42z','#8791b2'),
    p('M40 9H55V14L46.500 23H55V28H39V23L47.500 14H40z','#c7cfe6'),p('M52 32H62V36L57 41H62V45H51V41L56 36H52z','#9aa4c4'))
add('inflict','状態付与',p('M25 4H39V9H37V22L54 49Q58 61 46 62H18Q6 61 10 49L27 22V9H25z','#dfe6f5'),p('M20 37H44L52 50Q55 59 46 59.500H18Q9 59 12 50z','#8f4fc9'),p('M34 37H44L52 50Q55 59 46 59.500H34Q44 48 34 37z','#5c2b91'),
    p('M23 2H41V10H23z','#a9744a'),p('M33 2H41V10H33z','#6d452e'),c(24,48,4,'#d9a4ff'),c(34,53,3,'#c58af5'),c(36,30,3,'#c58af5'),ln('M27 27L17 44','#ffffff',2.4,.8))

drop='M{x} {y}C{a} {b} {c} {d} {c} {e}A{r} {r} 0 1 1 {f} {e}C{f} {d} {g} {b} {x} {y}z'
def dr(x,y,h,r,f,f2,hi='#ffffff'):
    e=y+h-r; d=f'M{x} {y}C{x+r*.45} {y+h*.28} {x+r} {e-r*.7} {x+r} {e}A{r} {r} 0 1 1 {x-r} {e}C{x-r} {e-r*.7} {x-r*.45} {y+h*.28} {x} {y}z'
    d2=f'M{x} {y}C{x+r*.45} {y+h*.28} {x+r} {e-r*.7} {x+r} {e}A{r} {r} 0 0 1 {x} {e+r}C{x+r*.7} {e+r*.2} {x+r*.35} {e-r*.7} {x} {y}z'
    return [p(d,f),p(d2,f2),ln(f'M{x-r*.55} {e-r*.1}Q{x-r*.6} {e+r*.45} {x-r*.15} {e+r*.6}',hi,max(1.8,r*.2),.85)]
add('bleed','出血',*dr(26,2,57,18,'#e2413f','#8d1a2c'),*dr(52,31,30,8.500,'#e2413f','#8d1a2c'))
s=shield('#d6b98d','#8f7049','#efe0bd','#6b5136','#b79868')
add('brittle','脆化',*s[:4],top=[p('M36 -6L27 15L38 25L25 38L34 49L28 70L34 70L40 48L31 38L45 24L34 14L43 -6z',K),ln('M27 22L15 27M41 31L51 36M29 44L20 48',K,2.8)])
def ring(x,y,a,f='#aeb7cb',w=4.4): return ln(f'M-6 0a6 4 0 1 0 12 0a6 4 0 1 0 -12 0z',f,w,1,f'translate({x} {y}) rotate({a})')
add('slow','鈍足',c(38,41,21,'#646d84'),p('M38 20a21 21 0 1 1 -17 33q26 6 33 -14q2 -12 -16 -19z','#353b50'),c(30,33,5,'#c9d2e6'),ring(20,18,50),ring(10,8,40,'#808aa3'))
add('intimidate','威圧',p('M32 4C50 4 60 16 59 33C58 47 49 54 46 62H18C15 54 6 47 5 33C4 16 14 4 32 4z','#54305f'),p('M32 4C50 4 60 16 59 33C58 47 49 54 46 62H32z','#331b42'),
    p('M9 22L29 32Q27 43 18 41Q10 38 9 22z','#ffd35c'),p('M55 22L35 32Q37 43 46 41Q54 38 55 22z','#ff9d3c'),p('M17 29L23 32Q22 38 19 37z','#5a1020'),p('M47 29L41 32Q42 38 45 37z','#5a1020'),
    p('M18 50L23 46L28 51L32 46L36 51L41 46L46 50L43 57H21z','#f4ead9'))
add('fatigue','疲労',c(28,36,24,'#cfd6c2'),p('M28 12a24 24 0 1 1 -18 40q30 4 32 -18q0 -14 -14 -22z','#8d977f'),top=[ln('M13 31Q18 37 24 33M33 33Q39 37 44 31','#262b35',3.6),p('M20 47Q29 39 38 47Q36 55 29 55Q22 55 20 47z','#3a2a38'),*dr(53,4,27,8,'#a9e1fb','#4d9cc9')])
add('empower','強化',p('M31 1C35 13 50 20 53 37C56 53 45 62 32 62C18 62 8 53 11 38C13 29 19 27 20 17C26 20 28 25 28 29C32 21 33 11 31 1z','#e8602c'),p('M53 37C56 53 45 62 32 62C44 54 46 40 38 20C46 26 52 31 53 37z','#a42f25'),
    p('M32 27C35 35 45 39 44 49C43 57 38 60 32 60C25 60 20 56 20 49C20 42 25 41 26 35C29 37 30 39 31 41C32 36 32 32 32 27z','#ffb23e'),p('M32 42C34 47 39 48 38 53C37 57 35 59 32 59C29 59 26 57 26 53C26 49 30 48 32 42z','#fff0b0'))
add('focus','集中',*rot(0,[c(32,32,28,'#f3dfae'),c(32,32,22,'#8a5a2b'),c(32,32,16,'#f3dfae'),c(32,32,9.500,'#d6543f'),p('M32 4a28 28 0 0 1 0 56q17 -28 0 -56z','#3a2418',o=.28),c(32,32,4,'#fff4cf'),ln('M32 -1V12M32 52V65M-1 32H12M52 32H65','#ffe39a',5)],sc=.9))
add('insight','見切り',*rot(45,sword('#f4fbff','#9fc6dd','#5f8aa5'),33,30,.9),*rot(-45,sword('#f4fbff','#9fc6dd','#5f8aa5'),31,30,.9),top=star(32,22,13,4,('#ffffff','#fff2b5','#ffd56b')))
add('agile','俊敏',p('M4 55C8 28 24 9 61 4C60 14 56 20 49 24C54 24 54 25 56 25C52 34 46 37 39 38C43 39 45 39 47 39C41 47 32 49 24 48C17 48 10 50 4 55z','#d8f6ee'),p('M4 55C16 36 34 26 49 24C54 24 54 25 56 25C52 34 46 37 39 38C43 39 45 39 47 39C41 47 32 49 24 48C17 48 10 50 4 55z','#73c3b4'),
    p('M4 55C14 44 26 39 39 38C43 39 45 39 47 39C41 47 32 49 24 48C17 48 10 50 4 55z','#3b8a86'),ln('M4 57C13 38 26 25 42 17','#ffffff',2.4,.8))
H='M32 60C8 44 3 32 4 21C5 9 20 3 32 15C44 3 59 9 60 21C61 32 56 44 32 60z'
add('regen','再生',p(H,'#5fbf6a'),p('M32 60C56 44 61 32 60 21C59 13 53 8 46 8C56 24 46 44 32 60z','#2c7a50'),ln('M11 23Q11 14 19 13','#e4ffe0',3.4,.85),p('M27.500 20H36.500V28.500H45V37.500H36.500V46H27.500V37.500H19V28.500H27.500z','#f6ffe9'))
def gloom(x,y,w=9): return [ln(f'M{x} 5V{y}','#dbe4ff',w),ln(f'M{x+w*.24:.1f} 5V{y}','#8093e0',w*.46)]
add('broken','崩し中',*gloom(12,41),*gloom(32,59),*gloom(52,30))
# ---- ボス専用
add('miasma-cloak','瘴気纏い',p('M12 54C2 50 3 37 12 35C6 24 16 14 25 18C28 4 48 4 49 18C60 18 63 32 54 37C64 43 58 56 47 54C42 64 22 64 12 54z','#8a55b5'),p('M49 18C60 18 63 32 54 37C64 43 58 56 47 54C42 64 22 64 12 54C30 58 46 48 44 34C52 32 52 24 49 18z','#4b2a72'),
    p('M32 20C42 20 47 27 46 35C46 40 42 41 42 47H22C22 41 18 40 18 35C17 27 22 20 32 20z','#ecdff7'),top=[p('M22 32Q28 29 30 36Q27 41 23 39zM42 32Q36 29 34 36Q37 41 41 39z','#2a1240'),p('M32 38L34 43H30z','#2a1240'),ln('M28 47V43.500M32 47V44M36 47V43.500','#2a1240',1.8)])
def chain(a): 
    return [ln(f'M-7 0a7 4.600 0 1 0 14 0a7 4.600 0 1 0 -14 0z',('#e2d3ee','#9a78bd')[i%2],4.6,1,f'translate(32 32) rotate({a}) translate({-26+13*i} 0)') for i in range(5)]
add('binding','呪縛',*chain(45),*chain(-45),top=[c(32,32,9,'#5b2d86'),c(32,32,4.500,'#f0c4ff')])
add('hook','鉤爪',ln('M36 14V38A13 13 0 1 1 10 40','#c4ccdd',9),ln('M39 14V38A16 16 0 0 1 24 54','#6d7690',3.4),p('M2 43L11 24L20 42z','#eef2fa'),p('M11 24L20 42H12z','#8e97b0'),c(36,9,7.500,'#d8a85a'),c(36,9,3,K))
add('depths','深み',p('M2 40C6 14 28 2 46 10C58 16 60 30 50 34C54 24 42 18 34 24C27 30 32 40 42 40C50 41 56 40 62 36V54Q58 62 50 62H12Q2 60 2 40z','#4f93c7'),p('M34 24C27 30 32 40 42 40C50 41 56 40 62 36V54Q58 62 50 62H12C30 58 22 44 24 34C26 26 30 24 34 24z','#1f4a80'),
    ln('M7 38C11 20 28 9 44 14','#dff4ff',3.6,.9),c(56,14,3.600,'#dff4ff'),ln('M12 53Q22 47 31 53T51 52','#8fd0f0',3))
add('rooting','根張り',p('M22 2H43L41 26Q44 38 60 45L62 53L46 49L50 63L38 52L32 64L26 52L13 63L17 49L2 53L4 45Q21 38 23 26z','#a4774a'),p('M34 2H43L41 26Q44 38 60 45L62 53L46 49L50 63L38 52L32 64Q36 40 34 2z','#5e3d2a'),ln('M28 8L28 30Q26 42 16 47','#e0b67c',2.6,.8),p('M20 0H45V8H20z','#dcb883'))
leaf='M55 5C30 4 8 16 8 38C8 46 12 52 18 54C40 56 56 36 55 5z'
add('withering','枯らし',p(leaf,'#c08a45'),p('M55 5C56 36 40 56 18 54Q36 34 55 5z','#74481f'),ln('M6 62Q22 40 48 13','#4b2c17',3.600),top=[p('M8 28L20 27L14 35zM42 48L37 38L33 50z',K),ln('M25 39V26M33 31V18M27 38L39 38',"#4b2c17",2.4)])
add('sprouting','芽吹き',p('M35 62C33 48 33 40 31 30L26 31C28 42 29 50 28 62z','#4f8a3a'),p('M30 32C8 34 2 22 3 8C22 6 32 14 30 32z','#a4dd6a'),p('M30 32C8 34 2 22 3 8Q18 16 30 32z','#5aa445'),p('M31 27C31 8 44 1 61 4C62 22 50 32 31 27z','#c4ef84'),p('M31 27Q46 18 61 4C62 22 50 32 31 27z','#5aa445'),p('M12 63Q32 46 52 63z','#7a5238'))
add('festering','爛れ',p('M10 20C14 4 48 2 55 18C63 30 56 38 54 44V56Q51 62 48 56V46C44 48 42 48 40 48V60Q36 66 32 60V49C27 49 25 48 22 46V53Q18 58 15 52V42C6 36 7 28 10 20z','#b0476a'),p('M55 18C63 30 56 38 54 44V56Q51 62 48 56V46C44 48 42 48 40 48V60Q36 66 32 60V49C48 44 52 32 45 8Q52 11 55 18z','#6c2149'),c(22,22,7,'#f0c65e'),c(20,20,2.600,'#fff3c2'),c(41,30,6,'#e2a94a'),c(25,37,4,'#e2a94a'))
sp='M33 33C35 29 29 27 27 32C24 39 34 44 40 38C48 30 40 18 29 19C14 21 11 39 21 48C33 58 53 51 56 35C58 21 50 9 38 5'
add('bewildered','惑い',ln(sp,'#b98cf0',7.500),ln(sp,'#ecdcff',2.6,.85),c(10,11,4.500,'#ffe08a'),c(58,57,3.800,'#ffe08a'))
def flake():
    o=[]
    for a in range(0,360,60): o+=[p('M32 32L28 24V6L32 0L36 6V24z','#dff6ff',t=f'rotate({a} 32 32)'),p('M32 32V0L36 6V24z','#6fb4dc',t=f'rotate({a} 32 32)'),ln('M23 7L32 15L41 7','#bfe9fb',4,1,f'rotate({a} 32 32)')]
    return o+[c(32,32,5.500,'#ffffff')]
add('frost','凍て',*flake())
add('shadowstitch','影縫い',p('M2 53Q14 42 32 46Q52 41 62 53Q52 65 32 62Q12 65 2 53z','#564277'),p('M12 54Q30 49 52 54Q32 60 12 54z','#221735'),*[dict(i) for i in rot(200,sword('#f2ecff','#a797c9','#6d5c93','#8f6fc0','#573f86'),35,25,.78)],top=[p('M18 52Q30 46 45 53Q30 59 18 52z','#221735')])

BOX=76
def tone(h,s=.86,v=.95):
    # 背景の絵の抑えた色調に合わせて、彩度と明るさを少し落とす
    if not h.startswith('#') or h==K: return h
    a,b,c_=[int(h[i:i+2],16)/255 for i in (1,3,5)]; H,L,S=colorsys.rgb_to_hls(a,b,c_); return '#%02x%02x%02x'%tuple(round(255*q) for q in colorsys.hls_to_rgb(H,L*v,S*s))
def svg(id,box=BOX):
    parts,top=I[id]; m=(box-64)/2
    def el(i,sil=False):
        t=f' transform="{i["t"]}"' if i['t'].strip() else ''
        st='stroke-linecap="round" stroke-linejoin="round"'
        if sil: return f'<path d="{i["d"]}" fill="{K if i["f"]!="none" else "none"}" stroke="{K}" stroke-width="{i["w"]+2*E}" {st}{t}/>'
        s=f'stroke="{tone(i["s"])}" stroke-width="{i["w"]}" {st}' if i['s'] else ''
        return f'<path d="{i["d"]}" fill="{tone(i["f"])}" {s} opacity="{i["o"]}"{t}/>'
    body=''.join(el(i,True) for i in parts+[x for x in top if x['f']!=K and x['s']!=K and x['o']==1])+''.join(el(i) for i in parts+top)
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="{-m} {-m} {box} {box}">{body}</svg>'
if __name__=='__main__':
    out=sys.argv[1]; os.makedirs(out,exist_ok=True)
    for k in I: open(f'{out}/{k}.svg','w').write(svg(k))
    print(len(I))
