# カードの絵 17 枚の「似せないための表」と ComfyUI の指示文。jobs.json と table.md を書き出す。
import json
STYLE = ("Dark fantasy oil painting for a trading card illustration, thick visible opaque brush strokes, no outlines, forms built from clear planes of light, "
         "middle tone and shadow, muted dark surroundings, one strong focal point that still reads when the picture is shrunk to a thumbnail. ")
TAIL = " The main subject is large and sits in the middle, the upper left and upper right corners are calm and dark. No text, no letters, no border, no frame."
HERO = "a lean young traveller-swordsman with messy brown hair, a ragged slate-blue shawl and long torn cloak, dark leather boots and a straight steel longsword"
# id, 名, 主役, 場面, 見る向き, 距離, 差し色, prompt
C = [
("wrist_cut","小手打ち","敵の手","刃が竜兵の手首を打ち、錆びた槍が手から離れる","真横","接写","錆の赤",
 "Extreme close-up of a scaly green clawed dragon-man hand and wrist being struck by the edge of a steel blade coming in from the left; the claws spring open and a rust-red spear shaft slips out of the grip. A few red-brown rust flakes fly. Side view, dark brown background."),
("kesa_cut","袈裟斬り","斬撃の跡","闇を右上から左下へ割る、太い一本の光","正面・斜め","抽象","琥珀",
 "No person. A single huge diagonal sword slash tearing through darkness from the upper right to the lower left, a thick crescent of molten amber-gold light with ragged brush-stroke edges and drifting embers. Nothing else in the picture, near-black background, bold simple graphic shape."),
("side_sweep","横薙ぎ","剣士の全身 1","背中から見た剣士が、背の高い草を水平に刈り払う","背後","引き","草の緑",
 "Wide shot from behind: "+HERO+" stands low with legs wide apart, finishing a wide level swing; a long flat horizontal arc cuts through a field of tall bright green grass, a whole row of cut grass tips flying up in a line. Misty pale green forest beyond."),
("observe","観察","目","刀身に映る片目","正面","最も近い","青灰",
 "Extreme macro of a polished horizontal sword blade filling the picture; in the steel is reflected one single calm wide-open human eye with a clear blue iris. Cold blue-grey light, dark edges, still and quiet."),
("brace","呼吸を整える","顔と息","口元から白い息が長く流れる","横顔","胸から上","淡い白",
 "Close side profile of the lower face, chin and slate-blue shawl of a young traveller, eyes closed, slowly breathing out a long curling plume of white frosty breath that drifts across the picture. Quiet dark night-blue background, soft pale light from the front."),
("iron_block","鉄の受け","剣と爪","剣の腹が大きな爪を受け止め、火花が散る","正面","近い","火花の橙",
 "Close-up of a broad steel sword held flat and horizontal, stopping three huge black curved monster claws that press down on it from above; a fierce burst of bright orange sparks exactly where they meet. Dark charcoal background, strong contrast."),
("footwork","足運び","片足","苔の石に、そっと一歩を置く靴","真横・地面の高さ","接写","苔の緑青",
 "Ground-level side close-up of one worn dark leather boot stepping softly onto a round moss-covered stone, only the boot and lower leg visible, small teal glowing mushrooms and ferns around the stone. Soft damp morning light."),
("leap_back","跳び退り","剣士の全身 2","宙に浮いて跳び退く姿と、足元に残る爪跡","真横","中くらい","土の黄",
 "Side view: "+HERO+" caught in mid-air leaping backwards, body curled, cloak streaming forward, feet high above the ground; below, three deep claw gouges and a burst of ochre-yellow dust where the person stood a moment ago. Dusty golden brown background."),
("dash_in","駆け込み","足跡","濡れた泥に続く足跡と、跳ねる水","真上","俯瞰","水の青",
 "Top-down bird's-eye view straight down on wet dark mud: a line of running boot prints races from the bottom edge to the top edge, each print filled with bright blue rain water, splashes and droplets thrown up beside the freshest print. No person."),
("water_stance","水の構え","景色","鏡のような湖に、遠く小さく立つ人影","正面・左右対称","最も遠い","青緑",
 "Vast still mirror lake at dawn under teal mist, perfectly symmetrical; far away in the exact middle one tiny dark cloaked figure stands on the water, with wide concentric ripple rings spreading out toward the viewer. Turquoise and pale silver, immense empty calm."),
("iron_wall","鉄壁の構え","鉄の壁","画面を埋める、鋲打ちの鉄板の壁","正面・左右対称","近い","鉄の紫",
 "Frontal view of a massive wall of heavy overlapping forged iron plates with thick round rivets filling the whole picture, joined at the middle by a huge iron boss shaped like a closed fist, dents and scratches everywhere, cold violet light raking across the metal. No person, no sword."),
("shield_push","盾押し","盾","手前へ突き出される、丸い木の盾","真正面・こちらへ","接写","木の茶",
 "A round battered wooden shield with an iron rim and iron centre boss rammed straight toward the viewer, strongly foreshortened and filling the picture, splinters and dust bursting outward around its rim. Warm brown wood, dark background with radial motion streaks."),
("reach_thrust","伸び突き","剣先","一枚の黄色い葉を貫いて止まる、長い剣先","真横・一直線","接写","葉の黄",
 "A very long thin straight sword blade enters from the left edge and runs perfectly horizontally across the picture, its point piercing exactly through the centre of one single bright yellow autumn leaf hanging in the air. Dark plain deep green background, precise and still. No person."),
("feint","牽制","剣の残像","扇のように開く、三本の剣の残像","正面","中くらい","紫",
 "Three ghostly afterimages of the same upright longsword fanned out from one low point like an open hand fan: the middle one solid steel, the left and right ones translucent glowing violet and fading into smoke. Black-purple background. No person."),
("boar_rush","猪突猛進","剣士の全身 3","砂煙が猪の形になり、こちらへ突っ込む","真正面・こちらへ","中くらい","煉瓦の赤",
 "Head-on front view: "+HERO+" charging straight toward the viewer, shoulder low, sword trailing; behind and around the runner the brick-red dust cloud takes the shape of an enormous charging wild boar's head with curved tusks. Broken branches flying, red-brown haze."),
("step_in_guard","足捌き・前","自分の目線","斜めに構えた剣ごしに、霧の中の敵影へ寄る","一人称","手前と奥","霧の青緑",
 "First-person view: two gloved hands at the bottom hold a longsword slanting diagonally across the foreground as a guard; past the blade, a narrow forest path leads to one dark horned silhouette waiting in glowing pale teal fog between tree trunks."),
("first_aid","応急処置","手当ての手","腕に布を巻く手と、薬草と小瓶","斜め上","接写","布の赤",
 "High-angle close-up of a hand winding a long crimson-red cloth bandage around a bare forearm resting on a rough wooden table, beside it a small glass bottle of green ointment and crushed herbs, warm lantern light from one side."),
]
assert len(C)==17 and len({(c[2],c[4],c[5]) for c in C})==17 and len({c[6] for c in C})==17
W,H=1280,784
json.dump({"width":W,"height":H,"seeds":[1,2,3,4],"jobs":[{"id":c[0],"name":c[1],"text":STYLE+c[7]+TAIL} for c in C]},open("jobs.json","w"),ensure_ascii=False,indent=1)
with open("table.md","w") as f:
    f.write("# カードの絵 17 枚の違いの表\n\n剣士の全身は 3 枚、遠くの小さな人影が 1 枚です。主役・向き・距離の組と、差し色は、どれも重なりません。\n\n| 札 | 主役 | 場面 | 見る向き | 距離 | 差し色 |\n| --- | --- | --- | --- | --- | --- |\n")
    for c in C: f.write("| "+" | ".join(c[1:7])+" |\n")
