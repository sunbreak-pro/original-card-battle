// Writes js-oracle.json: what the command battle prototype's rules (engine.js) give for each technique and chain.
// Usage: node js-oracle.mjs <path to engine.js>. The prototype is not in this repository, so the JSON is what the tests read.
import { createRequire } from "node:module";
import { writeFileSync } from "node:fs";
import { resolve } from "node:path";

const { CB } = createRequire(import.meta.url)(resolve(process.argv[2]));
const target = { name: "的", hp: 500, size: 1, acts: 1, a: { wait: { name: "待つ" }, hit: { name: "打つ", pow: 10, reach: [0, 7] }, near: { name: "突く", pow: 10, reach: [0, 2] }, shove: { name: "押す", pow: 10, reach: [0, 7], push: 2 }, step: { name: "寄る", move: 1 } } };
for (const id of ["wait", "hit", "near", "shove", "step"]) CB.ENEMIES[id] = { ...target, tree: [[id], [id], [id], [id]] };

const rows = [];
function run(name, omen, cell, seq, { rank = {}, stance = null, guard = 0, twin = false, then = [], at = 5 } = {}) {
  const s = CB.start({ foes: twin ? [omen, omen] : [omen], skills: [], rank, stance });
  s.st = 6;
  s.cell = cell;
  s.en[0].cell = at;
  if (twin) s.en[1].cell = at + 1;
  s.en.forEach((e) => (e.guard = guard));
  const start = s.en.length;
  for (const id of seq) if (CB.look(s, id, 0).why) return;
    else CB.use(s, id, 0);
  const row = { name, omen, cell, seq, rank, stance, guard, foes: start, then, at };
  Object.assign(row, {
    foeHp: s.en.map((e) => e.hp), foeCell: s.en.map((e) => e.cell), foeGuard: s.en.map((e) => e.guard), dulled: s.en.map((e) => e.weak),
    slowed: s.en.map((e) => e.slow), stalled: s.en.map((e) => e.stun), playerCell: s.cell, playerGuard: s.guard, focus: s.focus, riposte: s.counter,
    stamina: s.st, cracks: s.en.map((e) => e.crack), drops: s.en.map((e) => e.drops), sewn: s.en.map((e) => e.sewn), chains: Object.keys(s.rest).sort(),
  });
  s.st = 0; // 烈火の構え reads what is left; the C# side spends it to keep the core's 構え out
  CB.end(s);
  Object.assign(row, { hpAfterTurn: s.hp, foeHpAfterTurn: s.en.map((e) => e.hp), foeCellAfterTurn: s.en.map((e) => e.cell), bank: s.bank, echo: s.echo, blunted: s.en.map((e) => e.chip * CB.R.CHIP), playerCellAfterTurn: s.cell, tide: s.tide, guardNextTurn: s.guard });
  s.st = 6;
  for (const id of then) if (CB.look(s, id, 0).why) return;
    else CB.use(s, id, 0);
  Object.assign(row, { foeHpAtLast: s.en.map((e) => e.hp), bankAtLast: s.bank });
  rows.push(row);
}

const basics = CB.SKILLS.map((k) => k.id);
for (const omen of ["wait", "hit", "step"]) for (const id of basics) for (const cell of [1, 2, 3, 4]) run(`${id}@${cell}/${omen}`, omen, cell, [id]);
for (const seq of [["iron", "knot"], ["iron", "parry", "knot"], ["iron", "parry", "walk", "knot"], ["iron", "parry", "walk", "deflect", "knot"], ["yield", "knot"], ["yield", "kesa"]])
  for (const stance of [null, "wall", "change"]) for (const cell of [2, 4]) run(`${stance} ${seq}@${cell}`, "hit", cell, seq, { stance, rank: { knot: 2 } });
for (const c of CB.SOLOS) for (const cell of [2, 4]) for (const guard of [0, 7]) run(`learned ${c.id}@${cell}/${guard}`, "hit", cell, [c.id], { guard });
for (const c of [...CB.COMBOS, ...CB.GRANDS]) {
  const seq = CB.flat(c);
  for (const cell of [1, 2, 3, 4]) for (const guard of [0, 7]) run(`${c.id}@${cell}/${guard}`, "hit", cell, seq, { guard });
  run(`${c.id} ranked`, "wait", 3, seq, { rank: Object.fromEntries(seq.map((id, i) => [id, (i % 3) + 1])) });
  run(`${c.id} two foes`, "hit", 3, seq, { twin: true });
  if (c.seq.every((id) => CB.S[id]) && CB.SOLOS.some((k) => k.id === c.seq[0])) for (const cell of [2, 3, 4]) run(`${c.id} of learned@${cell}`, "hit", cell, c.seq);
}
for (const stance of ["water", "wall", "change", "moon"]) for (const seq of [["iron", "parry"], ["shadow", "kesa"], ["kesa"], ["leap", "throw"], ["trip", "press"], ["trip", "kindle"], ["kindle", "over"], ["still", "throw"], ["remain", "veil"], ["walk", "thrust", "over"], ["rise", "sweep"]])
  for (const cell of [2, 3, 4]) run(`${stance} ${seq}@${cell}`, "hit", cell, seq, { stance });
for (const stance of [null, "change"]) for (const seq of [["haze"], ["haze", "rise"], ["haze", "flurry"]]) for (const cell of [3, 4]) run(`${stance} ${seq}@${cell} then`, "near", cell, seq, { stance, then: ["shadow", "sweep"] });
for (const l of CB.LINES) for (const id of l.has) {
  run(`${l.id} ${id}`, "hit", 3, CB.flat([...CB.COMBOS, ...CB.GRANDS].find((c) => c.id === id)), { stance: l.stance });
  if (CB.SOLOS.some((k) => k.id === id)) run(`${l.id} learned ${id}`, "hit", 4, [id], { stance: l.stance });
}

// What the stances add to the cuts: moves before a chain, chains of learned techniques, weakened enemies, and what they keep for the next turn.
for (const stance of ["water", "wall", "change", "moon"]) for (const cell of [1, 2, 3, 4]) {
  for (const c of [...CB.COMBOS, ...CB.GRANDS]) run(`${stance} ${c.id}@${cell}`, "hit", cell, CB.flat(c), { stance });
  for (const c of CB.GRANDS) if (c.seq.every((id) => CB.S[id])) run(`${stance} ${c.id} of learned@${cell}`, "hit", cell, c.seq, { stance });
  for (const id of ["c_shadow", "c_swallow", "c_retreat", "c_whirl", "kesa", "throw"]) run(`${stance} leap focus ${id}@${cell}`, "hit", cell, ["leap", "focus", id], { stance, guard: 7 });
  run(`${stance} 朔夜 by 弧月@${cell}`, "hit", cell, ["shadow", "kesa", "c_arc", "kesa", "shadow", "breath"], { stance, twin: true });
  for (const [name, seq] of [["明鏡 by 一閃", ["c_flash", "leap", "throw", "still", "breath", "throw"]], ["金剛 by 後の先", ["c_after", "deflect", "brush", "iron", "walk", "kesa"]], ["日輪 by 兜割り", ["c_split", "step", "over", "trip", "focus", "kesa"]]])
    for (const guard of [0, 7]) run(`${stance} ${name}@${cell}/${guard}`, "hit", cell, seq, { stance, guard });
  run(`${stance} weakened 旋風@${cell}`, "hit", cell, ["trip", "shadow", "sweep"], { stance, twin: true });
  for (const then of [["over"], ["throw"], ["shadow", "kesa"], ["leap", "throw"], ["focus"], ["walk"]]) run(`${stance} iron walk, then ${then}@${cell}`, "hit", cell, ["iron", "walk"], { stance, then });
}

// What the gap and Guard answer to an attack: 残像, 影縫い, 刃こぼれ and the limit on a push, and what they give the next turn.
// 影縫い against a push is left out: the core's 鈍足 takes a cell off the push as well.
for (const stance of ["water", "wall", "change", "moon", null]) for (const cell of [1, 2, 3, 4]) for (const omen of ["near", "shove"])
  for (const seq of [["sew"], ["iron"], ["iron", "parry"], ["leap"], ["ford"], ["root"], ["iron", "root", "kesa"], ["step", "kindle", "focus"], ["close", "over"]])
    for (const then of [["kesa"], ["throw", "kesa"], ["rise", "skip"]]) if (omen !== "shove" || seq[0] !== "sew") run(`${stance} ${seq}@${cell}/${omen}, then ${then}`, omen, cell, seq, { stance, then, rank: { root: 2 } });

// The far gaps, and what the techniques found on the road read: しずく, 残像, what Guard took, 集中.
for (const cell of [0, 1, 2, 3]) for (const id of [...basics, ...CB.SOLOS.map((k) => k.id)]) run(`${id}@${cell} from afar`, "hit", cell, [id], { at: 8 });
for (const c of [...CB.COMBOS, ...CB.GRANDS]) for (const cell of [0, 2]) run(`${c.id}@${cell} from afar`, "hit", cell, CB.flat(c), { at: 8 });
for (const cell of [0, 1, 2, 3]) {
  run(`雨垂れ on しずく@${cell}`, "hit", cell, ["rain", "skip", "rain", "throw", "rain"], { stance: "water", at: cell + 5 });
  for (const then of [["rain"], ["skip", "rain"], ["eddy", "rain", "skip", "rain"]]) run(`しずく kept for ${then}@${cell}`, "hit", cell, ["rain"], { stance: "water", at: cell + 5, then });
}
for (const stance of ["change", "wall", "moon", "water"]) for (const cell of [1, 2, 3, 4]) {
  for (const [seq, then] of [[["leap"], ["flurry", "fang"]], [["haze"], ["fang", "flurry"]], [["iron", "parry"], ["drop"]], [["iron"], ["drop", "kesa", "drop"]], [["focus", "ember"], ["spark"]], [["focus", "ember", "kindle"], ["spark", "scorch", "spark"]], [["float", "eddy"], ["rain"]]])
    for (const omen of ["near", "hit"]) run(`${stance} ${seq}@${cell}/${omen}, then ${then}`, omen, cell, seq, { stance, then });
}

writeFileSync(new URL("./js-oracle.json", import.meta.url), `[\n${rows.map((r) => JSON.stringify(r)).join(",\n")}\n]\n`);
console.log(rows.length, "rows");
