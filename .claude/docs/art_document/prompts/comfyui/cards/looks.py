# 「ダサい。もう少しかっこいい見た目や構図に」(2026-12-29 こうだいさん)を受けた、見た目の方向 3 案 × 札 4 種。jobs_looks.json を書き出す。
# 前の絵の弱い所: 物を真ん中に置いただけの構図、テレビアニメ風の若い顔、平らな光。直す向き: 斜めの構図、手前への誇張、逆光と影、差し色 1 つ。
import json
HERO=("a lean adult swordsman with sharp narrow eyes, windswept ash-brown hair, a long torn slate-blue cloak and dark leather armour, tall adult proportions")
READ=" Wide landscape picture. Strong diagonal composition, bold readable silhouette that still reads at thumbnail size, large areas of deep shadow, one single accent colour."
LOOKS={
 "a":"High-end anime game splash art, semi-realistic painterly rendering, thick confident brushwork, dramatic low camera with extreme foreshortening, hard rim light cutting out of darkness, cinematic volumetric light, flying debris in the foreground out of focus. ",
 "b":"Stylish dark graphic illustration, near-black silhouettes against one blazing accent colour, stark chiaroscuro, painterly texture inside the shadows, elegant negative space, sharp edges of light tracing only the blade, the eyes and the folds of cloth, modern poster design. ",
 "c":"Dark ink-wash and thick paint illustration, explosive black sumi brush strokes and ink splatter shaping the motion, semi-realistic anime figure emerging from the ink, dry-brush edges, deep charcoal ground, small areas of thick glowing colour. ",
}
CARDS={
 "kesa_cut":("袈裟斬り",HERO+" seen from a low tilted camera in the middle of a mighty downward diagonal slash toward the viewer, body twisted, cloak torn upward by the force; the sword leaves one huge blazing amber arc of light that crosses the whole picture from the upper right corner to the lower left corner and passes in front of the swordsman; the face is half hidden in shadow, one eye lit by the arc. Accent colour: amber."),
 "observe":("観察","Extreme close-up of the face of "+HERO+", the left half swallowed by black shadow; a polished sword blade is held upright right in front of the face and splits the picture vertically, and the mirror-bright steel reflects the small red silhouette of a horned monster; one cold ice-blue eye stares past the edge of the blade with killing calm. Accent colour: ice blue."),
 "iron_block":("鉄の受け","Low tilted camera behind the shoulder of "+HERO+", one knee driven into the cracked ground, a heavy iron gauntlet arm raised overhead; a colossal black clawed monster hand, larger than the man, crashes down onto the gauntlet from the upper left; a burst of orange sparks at the contact lights the edge of the cloak and the claws, the shock wave blows dust outward. Accent colour: spark orange."),
 "boar_rush":("猪突猛進",HERO+" lunging straight at the viewer, extreme foreshortening, the sword point huge and razor sharp in the foreground at the lower left, the body stretched far behind it along the diagonal, cloak trailing like wings; behind him the crimson dust storm tears open into two burning eyes and the sweeping tusks of a giant phantom boar. Accent colour: crimson."),
}
json.dump({"width":1280,"height":784,"seeds":[1,2],"jobs":[{"id":f"{c}_{k}","name":f"{n} {k}","text":LOOKS[k]+t+READ+""} for k in LOOKS for c,(n,t) in CARDS.items()]},open("jobs_looks.json","w"),ensure_ascii=False,indent=1)
