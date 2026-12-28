# 戦闘の背景の指示文（ComfyUI、Z-Image Turbo）

- **Status**: 試作（2026-12-28、#89）。こうだいさんの確認待ち
- **ワークフロー**: `enemy-zimage` から背景抜きを外したもの。steps 8、cfg 1、`res_multistep` / `simple`、shift 3
- **大きさ**: 2304×960。地平線が上から 70〜80% に来るので、横長に描いてから仕上げで 1920×1080 に合わせます
- **仕上げ**: `python .claude/skills/visual-production-pipeline/scripts/finish_backdrop.py <絵のフォルダ> .claude/docs/art_document/finish/backdrops.json <出力先>`

## 書き方で分かったこと

- **人を指す語を書かない。** `characters` や `No people` と書くと、小さな人影が入ります。cfg 1 では打ち消しが効きません。
- **岩の浮く虚空に `ring` や `island` と書かない。** 空飛ぶ円盤に見えます。
- 平たいイラストになったときは、`Thick oil brushwork` と `Semi-realistic painterly` を先頭に置きます。
- 光の開く側が左に寄るので、仕上げで左右を反転し、敵の立つ右側を明るくします。

## 共通の文

```
Semi-realistic painterly fantasy environment painting, wide panoramic view of an empty, silent, ancient place. Thick oil brushwork with visible bristle strokes and broken colour, weathered textures, matte surfaces, rich shadows and subtle colour variation, forms modelled with light, mid and shadow tones, no outlines. Deep dark masses frame the far left, the far right and the top; the middle opens into a luminous soft mist with only faint distant shapes. Flat open ground across the lower third.
```

7 層だけは、最後の一文を `A level dark glassy plain across the lower third.` に替えます。

## 層ごとの文

| 層 | 種 | 文 |
| --- | --- | --- |
| 1 | 3 | A sunken primeval forest inside a gigantic collapsed cavern: a ragged hole in the dark rock ceiling lets in one broad shaft of pale lemon daylight. Colossal twisted trunks, roots gripping broken carved stone arches, hanging moss and vines, small clusters of faintly glowing pale-teal mushrooms at the edges. Deep forest green and blue-green shadows, muted olive, soft young-green mist, pale lemon light. |
| 1（明るい案） | 3 | A sunken primeval forest inside a gigantic collapsed cavern: a ragged hole in the rock ceiling pours pale lemon daylight. Enormous mossy trunks, roots gripping broken carved stone arches, hanging leaves. Fresh young green, pale lemon, soft moss, deep green shade. |
| 2 | 3 | A buried stone sanctuary half filled with pale drifting sand: rows of colossal weathered pale stone columns carved with coiling dragon reliefs, a broken vault, slanting white daylight from the upper left through dust, small violet crystals at the feet of the nearest columns. Pale cream, bone white, cool grey-violet shadows, touches of violet. |
| 3 | 4 | A vast flooded-with-mist turquoise cavern: gigantic coils of black scaled ridges, thick as towers, are half embedded in the rock of the right wall and across the ceiling, studded with glowing violet crystal spines. Jagged layered teal rock on the left. Turquoise, pale aqua mist, deep teal, black, violet. |
| 4 | 3 | A natural geode cavern as large as a cathedral: towering raw crystal pillars lean across each other, crystal clusters hang from the ceiling and grow from the ground, light glows from within them into white mist. White, pale lavender, icy blue, deep slate-violet shadows. |
| 5 | 4 | A dried-up crimson sea bed: gigantic curved fossil rib bones of a colossal skeleton rise in rows from both sides and arch overhead like a gate, paler ribs far away in the haze, jagged white salt crusts and salt spires on the cracked ground. Deep crimson, wine red, dusty rose haze, salt white. |
| 6 | 4 | A sheer narrow gorge of cobalt rock: towering jagged dark navy cliffs with thin violet and blue light glowing in their cracks, far needle-like stone spires fading into pale blue mist, heavy storm clouds with a faint violet lightning. Cobalt blue, periwinkle mist, navy, violet. |
| 7 | 6 | A boundless night void full of stars: great soft nebula clouds of deep violet, teal and dusty rose drift across the sky. Craggy broken boulders and jagged splinters of black rock hang weightless in the air at the far left and far right, natural rough stone, edges touched with pale lilac light. A soft pale violet glow wells up along the horizon in the middle and reflects in the plain. Near-black navy, violet, muted teal, dusty rose, pale lilac. |
