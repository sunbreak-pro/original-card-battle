# 札の絵に、ゲームに出る敵を登場させる(2026-12-29 21:19 こうだいさん)。敵は 1 層で姿が決まっているものだけを使う。
# ここにあるのは、主人公の顔や全身を出さない札だけ。主人公の出る札は、全方向の見本を待って描き直す。
import json
from looks import LOOKS
from cards_d import TAIL
FOE={
"dragon_soldier":"a lean dragon-headed lizard soldier with olive-green scales, two curved horns, a short spiny mane, a dented steel shoulder plate and brown leather straps",
"shadow_hound":"a long low black wingless dragon-hound with blue-black scales, a row of tall blade-like spines on its back, two thin swept-back horns and small violet eyes",
"mushroom_folk":"a hunched mushroom pilgrim, a huge drooping violet cap over a dark hollow face with two small glowing mint-green eyes, a twisted grey root body and a crooked wooden staff",
}
F={
"wrist_cut_f1":("小手打ち","Action close-up, tilted camera: "+FOE["dragon_soldier"]+" has just been struck on the wrist; its arm is flung up and back, the scaly clawed hand has burst wide open with all fingers spread, and its long spear with a red-brown shaft flies out of the hand spinning through the air, nothing holds it; one thick blazing rust-red slash runs from the lower left corner up through the wrist and ends in a huge starburst of red sparks; the soldier's head is thrown back, teeth bared in shock. Accent colour: rust red."),
"wrist_cut_f2":("小手打ち","Macro close-up: one big olive-green scaly clawed hand in the centre right of the picture, fingers flung wide open by a violent blow, a broken steel bracer bursting off the wrist in pieces; a thick rust-red arc of light smashes upward through the wrist with an explosion of red sparks; a long spear tumbles away at the upper left; behind the hand, out of focus, the snarling horned dragon head of the soldier. Accent colour: rust red."),
"iron_block_f1":("鉄の受け","Tight side view: "+FOE["shadow_hound"]+" lunges in from the left and bites down with open jaws on a massive battered iron gauntlet and forearm that is held up crosswise in the right half of the picture; the fangs stop dead on the iron; a white-orange burst of sparks at the contact lights the teeth, the violet eye and the rivets. Only the armoured forearm enters the picture from the right edge. Accent colour: spark orange."),
"shield_push_f1":("盾押し","Side view, tilted camera: a battered round wooden shield with an iron rim and a dented iron boss rams in from the left edge, huge and close; it slams into "+FOE["mushroom_folk"]+", which is knocked backwards off its roots at the right, cap whipped back, staff flying; a glowing copper shock wave, splinters and spores burst out between them. Accent colour: copper."),
"thrust_away_f1":("突き飛ばし","Side view, tilted camera: from the left edge one outstretched arm in a dark leather bracer with an open palm, huge and close, has just struck; at the right "+FOE["dragon_soldier"]+" is hurled backwards through the air, bent double, both feet off the ground, tail and spear trailing; a wide cone of bright cyan shock wave and broken stones between them. Accent colour: cyan."),
}
if __name__=="__main__":
    json.dump({"width":1280,"height":784,"seeds":[1,2],"jobs":[{"id":k,"name":n,"text":LOOKS["d"]+t+TAIL} for k,(n,t) in F.items()]},open("jobs_f.json","w"),ensure_ascii=False,indent=1)

# 2 回目(f1 の 10 枚を見て)。小手打ちは f1 の種 1 に決めた。cone は図形として、staff は突き返す武器として描かれるので書かない。
G={
"iron_block_f2":("鉄の受け","Extreme close-up in side view: the head of "+FOE["shadow_hound"]+" fills the left half of the picture, its jaws are clamped shut around the middle of a massive battered iron vambrace; the upper fangs press into the top of the iron and the lower fangs into its underside, the metal bends but holds; the armoured forearm crosses the picture from the lower right corner and ends in a clenched iron fist at the upper centre; white-orange sparks spray sideways from every fang. Accent colour: spark orange."),
"shield_push_f2":("盾押し","Side view, tilted camera, the instant of impact: a battered round wooden shield with an iron rim, huge at the left, is rammed deep into the huge smooth plain dark-violet cap of a hunched mushroom creature; the cap is crushed and folded back by the shield, the creature topples over backwards to the right with its thin root legs torn off the ground and kicking in the air, two small mint-green eyes wide in the dark under the cap; dust, wood splinters and torn roots fly to the right, lit by hot copper light from the point of impact. Accent colour: copper."),
"thrust_away_f2":("突き飛ばし","Low camera behind an outstretched arm in a dark leather bracer, its open palm in the near foreground at the left; far away at the right "+FOE["dragon_soldier"]+" has been blown off its feet and flies backwards, its body folded in the middle with arms and legs trailing forward, jaws wide open in a cry; paving stones, dust and gravel are torn up along the ground in one long straight furrow between the palm and the soldier, the flying dust glowing cyan from inside. Accent colour: cyan."),
}
if __name__=="__main__":
    json.dump({"width":1280,"height":784,"seeds":[1,2],"jobs":[{"id":k,"name":n,"text":LOOKS["d"]+t+TAIL} for k,(n,t) in G.items()]},open("jobs_f2.json","w"),ensure_ascii=False,indent=1)
