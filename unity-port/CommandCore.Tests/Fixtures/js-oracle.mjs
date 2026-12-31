// Writes js-oracle.json: what the command battle prototype's rules (engine.js) give for each technique and chain.
// Usage: node js-oracle.mjs <path to engine.js>. The prototype is not in this repository, so the JSON is what the tests read.
import { createRequire } from "node:module";
import { writeFileSync } from "node:fs";
import { resolve } from "node:path";

const { CB } = createRequire(import.meta.url)(resolve(process.argv[2]));
const target = { name: "的", hp: 500, size: 1, acts: 1, a: { wait: { name: "待つ" }, hit: { name: "打つ", pow: 10, reach: [0, 7] }, step: { name: "寄る", move: 1 } } };
for (const id of ["wait", "hit", "step"]) CB.ENEMIES[id] = { ...target, tree: [[id], [id], [id]] };

const rows = [];
function run(name, omen, cell, seq, { rank = {}, stance = null, guard = 0, twin = false } = {}) {
  const s = CB.start({ foes: twin ? [omen, omen] : [omen], skills: [], rank, stance });
  s.st = 6;
  s.cell = cell;
  s.en[0].cell = 5;
  if (twin) s.en[1].cell = 6;
  s.en.forEach((e) => (e.guard = guard));
  const start = s.en.length;
  for (const id of seq) if (CB.look(s, id, 0).why) return;
    else CB.use(s, id, 0);
  const row = { name, omen, cell, seq, rank, stance, guard, foes: start };
  Object.assign(row, {
    foeHp: s.en.map((e) => e.hp), foeCell: s.en.map((e) => e.cell), foeGuard: s.en.map((e) => e.guard), dulled: s.en.map((e) => e.weak),
    slowed: s.en.map((e) => e.slow), stalled: s.en.map((e) => e.stun), playerCell: s.cell, playerGuard: s.guard, focus: s.focus, riposte: s.counter,
    stamina: s.st, chains: Object.keys(s.rest).sort(),
  });
  CB.end(s);
  Object.assign(row, { hpAfterTurn: s.hp, foeHpAfterTurn: s.en.map((e) => e.hp), foeCellAfterTurn: s.en.map((e) => e.cell) });
  rows.push(row);
}

const basics = CB.SKILLS.map((k) => k.id);
for (const omen of ["wait", "hit", "step"]) for (const id of basics) for (const cell of [1, 2, 3, 4]) run(`${id}@${cell}/${omen}`, omen, cell, [id]);
for (const c of CB.SOLOS) for (const cell of [2, 4]) for (const guard of [0, 7]) run(`learned ${c.id}@${cell}/${guard}`, "hit", cell, [c.id], { guard });
for (const c of [...CB.COMBOS, ...CB.GRANDS]) {
  const seq = CB.flat(c);
  for (const cell of [1, 2, 3, 4]) for (const guard of [0, 7]) run(`${c.id}@${cell}/${guard}`, "hit", cell, seq, { guard });
  run(`${c.id} ranked`, "wait", 3, seq, { rank: Object.fromEntries(seq.map((id, i) => [id, (i % 3) + 1])) });
  run(`${c.id} two foes`, "hit", 3, seq, { twin: true });
  if (c.seq[0] in Object.fromEntries(CB.SOLOS.map((k) => [k.id, 1]))) for (const cell of [2, 3, 4]) run(`${c.id} of learned@${cell}`, "hit", cell, c.seq);
}
for (const stance of ["water", "wall", "change", "moon"]) for (const seq of [["iron", "parry"], ["shadow", "kesa"], ["kesa"], ["leap", "throw"], ["walk", "thrust", "over"], ["rise", "sweep"]])
  for (const cell of [2, 3, 4]) run(`${stance} ${seq}@${cell}`, "hit", cell, seq, { stance });
for (const l of CB.LINES) for (const id of l.has) {
  run(`${l.id} ${id}`, "hit", 3, CB.flat([...CB.COMBOS, ...CB.GRANDS].find((c) => c.id === id)), { stance: l.stance });
  if (CB.SOLOS.some((k) => k.id === id)) run(`${l.id} learned ${id}`, "hit", 4, [id], { stance: l.stance });
}

writeFileSync(new URL("./js-oracle.json", import.meta.url), `[\n${rows.map((r) => JSON.stringify(r)).join(",\n")}\n]\n`);
console.log(rows.length, "rows");
