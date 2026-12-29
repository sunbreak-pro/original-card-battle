# カードの絵 17 枚の「似せないための表」と ComfyUI の指示文。jobs.json と table.md を書き出す。
import json
# cfg 1 では「No sword」のような打ち消しが効かず、かえって描かれる。場面の文には、描きたい物だけを書く。
# 画風は 3 通りの強さ（2026-12-29 のこうだいさんの一言「アニメ感をより強く」）。使うのは STYLE。1 案目の写実寄りの厚塗りは git の履歴にある。
READ = "Dark fantasy mood, muted dark surroundings, one strong focal point that still reads when the picture is shrunk to a thumbnail. "
STYLES = {
 "s1": "Japanese anime style fantasy illustration, soft painterly colouring with visible brush strokes, simplified anime shapes, smooth skin, faint thin outlines, stylised and hand painted. "+READ,
 "s2": "Japanese anime key visual, hand-drawn 2D animation look, clean thin dark ink outlines around every shape, cel shading with two crisp tones of light and shadow, simplified stylised shapes, painted anime background, vivid glowing accent light. "+READ,
 "p1": "Modern Japanese anime game card illustration, anime character design rendered with rich painterly digital colouring, soft gradients over clear cel shadows, fine coloured line art, luminous rim light, atmospheric painted background, polished and stylish. "+READ,
 "p2": "Digital painting in Japanese light novel cover style, anime face and proportions, almost no outlines, shapes built from broad flat planes of muted colour with crisp edges, a few bold brush marks, cinematic lighting and deep shadow. "+READ,
 "s3": "Screenshot of a 2D Japanese TV anime action scene, bold black line art, completely flat cel colours with one hard-edged shadow tone, strongly simplified shapes, dramatic anime speed lines and impact effects. "+READ,
}
STYLE = STYLES["p1"]
TAIL = " The main subject is large and sits in the middle, the upper left and upper right corners are calm and dark. No text, no letters, no border, no frame."
HERO = "a young anime hero swordsman with spiky messy brown hair, sharp bright blue anime eyes, a ragged slate-blue shawl and long torn cloak, dark leather boots and a straight steel longsword"
# id, 名, 主役, 場面, 見る向き, 距離, 差し色, prompt
C = [
("wrist_cut","小手打ち","敵の手","打たれて開いた竜兵の手から、錆びた槍が落ちる","真横","接写","錆の赤",
 "Extreme close-up, wide landscape picture: an empty scaly green dragon-man hand with all five clawed fingers spread wide open in pain, a sharp white crescent of impact light across its wrist; below the open palm a plain wooden spear with a rust-red iron tip tumbles down through the air, not touching the hand. Rust flakes scatter. Dark brown background."),
("kesa_cut","袈裟斬り","斬撃の跡","闇を右上から左下へ割る、太い一本の光","正面・斜め","抽象","琥珀",
 "Abstract wide landscape picture: pure black darkness split open by one single broad streak of molten amber-gold light, perfectly straight and diagonal from the upper right corner to the lower left corner, thick in the middle and tapering to sharp points at both ends, like a glowing tear in black cloth, ragged edges, tiny embers drifting off it."),
("side_sweep","横薙ぎ","剣士の全身 1","背中から見た剣士が、背の高い草を水平に刈り払う","背後","引き","草の緑",
 "Wide shot from behind: "+HERO+" stands low with legs wide apart, finishing a wide level swing; a long flat horizontal arc cuts through a field of tall bright green grass, a whole row of cut grass tips flying up in a line. Misty pale green forest beyond."),
("observe","観察","目","前髪の間から、相手をじっと見すえる青い瞳","正面","最も近い","青灰",
 "Extreme close-up of one single large anime eye filling the whole wide landscape picture, focused and watchful, thick dark upper lash line, a sharp eyebrow, strands of brown hair falling across the edges; the huge clear blue iris glows with layered light and one thin ring of bright pale light around the pupil. Cold blue-grey light, soft dark edges, still and quiet."),
("brace","呼吸を整える","顔と息","口元から白い息が長く流れる","横顔","胸から上","淡い白",
 "Close side profile of the lower face, messy brown hair and slate-blue shawl of a young anime hero, eyes closed, slowly breathing out a long curling plume of white frosty breath that drifts across the picture. Quiet dark night-blue background, soft pale light from the front."),
("iron_block","鉄の受け","籠手と爪","鉄の籠手をはめた腕が大きな爪を受け止め、火花が散る","正面","近い","火花の橙",
 "Wide landscape picture, seen from the side: a forearm in a heavy riveted dark iron gauntlet is held upright and slanted across the middle of the picture like a shield, elbow at the bottom, clenched fist at the top; from the right a huge scaly black monster hand reaches in, cropped by the right edge, and the sharp tips of its three long claws bite into the iron plate of the forearm and stop there; bright orange sparks spray sideways from the plate where the claws touch it. Dark charcoal background, strong contrast."),
("footwork","足運び","片足","苔の石に、そっと一歩を置く靴","真横・地面の高さ","接写","苔の緑青",
 "Ground-level side close-up of one worn dark leather boot stepping softly onto a round moss-covered stone, only the boot and lower leg visible, small teal glowing mushrooms and ferns around the stone. Soft damp morning light."),
("leap_back","跳び退り","剣士の全身 2","大きな爪から後ろへ跳んで、かかとで地面を削って止まる姿","真横","中くらい","土の黄",
 "Wide landscape picture, side view on a dusty golden brown plain: at the far left edge a gigantic dark monster claw is stuck in the cracked ground where the hero stood a moment ago; at the right "+HERO+" has just leapt backwards away from it and slides backwards to the right, crouching very low, facing left, both heels digging two long straight furrows in the sand that run from the claw to the boots, one hand pressed on the ground, the sword held back behind him pointing right, cloak and hair streaming to the left toward the claw, ochre-yellow dust rolling up in front of the boots."),
("dash_in","駆け込み","走る足","水たまりを踏み抜いて走る足と、高く上がる水しぶき","真横・地面の高さ","低い引き","水の青",
 "Wide landscape picture at ground level in heavy rain: two running legs in dark leather boots and a torn dark cloak hem, cropped at the waist, sprinting from left to right in a very long stride; the front boot smashes into a puddle and throws up a huge wall of bright blue water, droplets streaked sideways by speed. Dark wet stone passage beyond."),
("water_stance","水の構え","景色","鏡のような湖に、遠く小さく立つ人影","正面・左右対称","最も遠い","青緑",
 "Vast still mirror lake at dawn under teal mist, perfectly symmetrical; far away in the exact middle one tiny dark cloaked figure stands on the water, with wide concentric ripple rings spreading out toward the viewer. Turquoise and pale silver, immense empty calm."),
("iron_wall","鉄壁の構え","鉄の壁","画面を埋める、鋲打ちの鉄板の壁","正面・左右対称","近い","鉄の紫",
 "Frontal view of a massive wall of heavy overlapping forged iron plates with thick round rivets filling the whole picture, joined at the middle by a huge iron boss shaped like a closed fist, dents and scratches everywhere, cold violet light raking across the metal."),
("shield_push","盾押し","盾","手前へ突き出される、丸い木の盾","真正面・こちらへ","接写","木の茶",
 "Wide landscape picture: a circular Viking round shield made of brown wooden planks, with a dark iron rim and an iron dome in the centre, rammed straight at the viewer and tilted, so close that its lower edge is cropped by the picture; planks crack, wood splinters and dust burst outward in all directions around the rim, warm brown light, dark radial motion streaks behind it."),
("reach_thrust","伸び突き","剣先","一枚の黄色い葉を貫いて止まる、長い剣先","真横・一直線","接写","葉の黄",
 "Extreme close-up, wide landscape picture: a long thin straight steel blade enters from the left edge and runs perfectly horizontally, its sharp tip piercing through the middle of one single bright yellow maple leaf that hangs in the air at the right; three smaller yellow leaves fall softly out of focus. The background is an empty dark green night forest blurred into soft smooth shadow."),
("feint","牽制","剣の残像","扇のように開く、一本の剣と紫の残像","正面","中くらい","紫",
 "Wide landscape picture: one gloved hand at the bottom centre swings a steel longsword so fast that it leaves a wide open fan of glowing translucent violet afterimages of the same blade, five blades spreading from the one hand like the ribs of a hand fan, the last blade solid bright steel, the others fading into violet light. Black-purple empty background."),
("boar_rush","猪突猛進","剣士の全身 3","砂煙が猪の頭の形になり、剣士と一緒に突っ込む","真正面・こちらへ","中くらい","深紅",
 "Wide landscape picture, low three-quarter front view: "+HERO+" sprinting at full speed toward the viewer, body leaning far forward, one knee driving up, front shoulder first, sword trailing low behind; behind and around the runner a huge rolling cloud of dark crimson dust and smoke swirls into the vague shape of a charging boar's head, two short curved boar tusks of pale glowing smoke beside its snout, its edges dissolving into the cloud. Broken branches flying."),
("step_in_guard","足捌き・前","自分の目線","斜めに構えた剣ごしに、霧の中の敵影へ寄る","一人称","手前と奥","霧の青緑",
 "First-person view: two gloved hands at the bottom hold a longsword slanting diagonally across the foreground as a guard; past the blade, a narrow forest path leads to one dark horned silhouette waiting in glowing pale teal fog between tree trunks."),
("first_aid","応急処置","手当ての手","腕に巻かれた布と、薬草と小瓶","斜め上","接写","布の赤",
 "High-angle close-up, wide landscape picture: a single bare forearm lies across a rough wooden table with its palm up, a crimson-red cloth bandage wrapped neatly around the middle of it, the loose end of the red cloth trailing across the wood to a rolled-up bandage; beside it a small glass bottle of green ointment and a bundle of fresh herbs, warm lantern light from one side."),
]
assert len(C)==17 and len({(c[2],c[4],c[5]) for c in C})==17 and len({c[6] for c in C})==17
W,H=1280,784
json.dump({"width":W,"height":H,"seeds":[1,2,3,4],"jobs":[{"id":c[0],"name":c[1],"text":STYLE+c[7]+TAIL} for c in C]},open("jobs.json","w"),ensure_ascii=False,indent=1)
by={c[0]:c for c in C}
json.dump({"width":W,"height":H,"seeds":[1,2],"jobs":[{"id":i+"_"+k,"name":by[i][1]+" "+k,"text":STYLES[k]+by[i][7]+TAIL} for k in ("p1","p2") for i in ("observe","boar_rush","iron_block")]},open("jobs_style2.json","w"),ensure_ascii=False,indent=1)
with open("table.md","w") as f:
    f.write("# カードの絵 17 枚の違いの表\n\n剣士の全身は 3 枚、遠くの小さな人影が 1 枚です。主役・向き・距離の組と、差し色は、どれも重なりません。\n\n| 札 | 主役 | 場面 | 見る向き | 距離 | 差し色 |\n| --- | --- | --- | --- | --- | --- |\n")
    for c in C: f.write("| "+" | ".join(c[1:7])+" |\n")
