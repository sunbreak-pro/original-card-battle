# 戦闘の背景の指示文（ComfyUI、Z-Image Turbo）

- **Status**: 試作（2026-12-28、#89）。こうだいさんの確認待ち
- **ワークフロー**: `enemy-zimage` から背景抜きを外したもの。steps 8、cfg 1、`res_multistep` / `simple`、shift 3
- **大きさ**: 2304×960。地平線が上から 70〜80% に来るので、横長に描いてから仕上げで 1920×1080 に合わせます。景色は y 80〜710 に収め、足もとより下は平らな地面にします
- **仕上げ**: `python .claude/skills/visual-production-pipeline/scripts/finish_backdrop.py <絵のフォルダ> .claude/docs/art_document/finish/backdrops.json <出力先>`

## 書き方で分かったこと

- **人を指す語を書かない。** `characters` や `No people` と書くと、小さな人影が入ります。cfg 1 では打ち消しが効きません。
- **岩の浮く虚空に `ring` や `island` と書かない。** 空飛ぶ円盤に見えます。
- 平たいイラストになったときは、`Thick oil brushwork` と `Semi-realistic painterly` を先頭に置きます。
- `Deep dark masses` と `rich shadows` は画面を暗くします。5〜7 層は、色の名前を増やし、影にも色を付けると書くと、暗く沈みませんでした。
- **「骨を不揃いに」は、壊れ方と置き方の両方を書く。** 大きさ・角度・折れ方・間の空き方を 1 つずつ言葉にすると、均等に並びません。
- **6 層に `crystal` と `tree` を書かない。** 書いた層だけに水晶と木が出ます。
- **宙に浮く足場は、絵のままでは下に地面が残りやすい。** 空の絵と足場の絵を別に選び、仕上げで足場を切り抜いて重ねます。
- 光の開く側が左に寄るので、仕上げで左右を反転し、敵の立つ右側を明るくします。

## 共通の文

```
Semi-realistic painterly fantasy environment painting, wide panoramic view of an empty, silent, ancient place. Thick oil brushwork with visible bristle strokes and broken colour, weathered textures, matte surfaces, rich shadows and subtle colour variation, forms modelled with light, mid and shadow tones, no outlines. Deep dark masses frame the far left, the far right and the top; the middle opens into a luminous soft mist with only faint distant shapes. Flat open ground across the lower third.
```

これは 1〜4 層の文です。5〜7 層と 4 層のボス戦の文は、次の節にあります。

## 層ごとの文

| 層 | 種 | 文 |
| --- | --- | --- |
| 1 | 3 | A sunken primeval forest inside a gigantic collapsed cavern: a ragged hole in the dark rock ceiling lets in one broad shaft of pale lemon daylight. Colossal twisted trunks, roots gripping broken carved stone arches, hanging moss and vines, small clusters of faintly glowing pale-teal mushrooms at the edges. Deep forest green and blue-green shadows, muted olive, soft young-green mist, pale lemon light. |
| 1（明るい案） | 3 | A sunken primeval forest inside a gigantic collapsed cavern: a ragged hole in the rock ceiling pours pale lemon daylight. Enormous mossy trunks, roots gripping broken carved stone arches, hanging leaves. Fresh young green, pale lemon, soft moss, deep green shade. |
| 2 | 3 | A buried stone sanctuary half filled with pale drifting sand: rows of colossal weathered pale stone columns carved with coiling dragon reliefs, a broken vault, slanting white daylight from the upper left through dust, small violet crystals at the feet of the nearest columns. Pale cream, bone white, cool grey-violet shadows, touches of violet. |
| 3 | 4 | A vast flooded-with-mist turquoise cavern: gigantic coils of black scaled ridges, thick as towers, are half embedded in the rock of the right wall and across the ceiling, studded with glowing violet crystal spines. Jagged layered teal rock on the left. Turquoise, pale aqua mist, deep teal, black, violet. |
| 4 | 3 | A natural geode cavern as large as a cathedral: towering raw crystal pillars lean across each other, crystal clusters hang from the ceiling and grow from the ground, light glows from within them into white mist. White, pale lavender, icy blue, deep slate-violet shadows. |

## 5〜7 層と、4 層のボス戦の文

共通の文を含む全文です。7 層は、通常の戦闘では足場を 2 つ、ボス戦では左に 1 つだけ置きます。ボスが右端と下からはみ出すので、そこを空けるためです。

| 層 | 種 | 文 |
| --- | --- | --- |
| 5 | 1 | Semi-realistic painterly dark fantasy environment painting, wide panoramic view of an empty, silent, ancient place. Thick oil brushwork with visible bristle strokes and broken colour, matte surfaces, deep saturated colours, low-key dramatic lighting, heavy oppressive mood, forms modelled with light, mid and shadow tones, no outlines. The lower third is plain, bare, dark ground with very little detail. A dead dried-up sea under a dark blood-red sky with a dull crimson glow low in the distance. Colossal broken fossil ribs jut from the ground at uneven heights and wild angles, twisted, warped and gnarled, some snapped to jagged stumps, some leaning and crossing each other, some half buried, scattered in irregular clumps with wide empty gaps between them. Heavy dark red haze hangs low. Deep crimson, oxblood, wine red, near-black maroon, bone grey, touches of dusty rose and pale salt white. |
| 6 | 2 | Semi-realistic painterly dark fantasy environment painting, wide panoramic view of an empty, silent, ancient place. Thick oil brushwork with visible bristle strokes and broken colour, matte surfaces, dark, heavy, brooding, muted but still coloured, coloured shadows, forms modelled with light, mid and shadow tones, no outlines. The scenery fills the upper four fifths; only a narrow strip along the bottom edge is plain, bare, level ground. The right half is open and simple, with few shapes. A colossal gorge under black-indigo thunderclouds: a gigantic branching violet-white lightning bolt splits the sky from the top edge down to the gorge, thick and blinding, with fierce crooked forks and smaller secondary bolts behind it. Its light spills on wet cobalt cliffs, jagged rock faces rise at the far left and lower ones at the far right, deep navy shadows, thin blue mist in the gorge. Black indigo, navy, cobalt, electric violet, white. |
| 7（通常とボス戦） | 空 1、足場 3 | Semi-realistic painterly dark fantasy environment painting, wide panoramic view of an empty, silent, ancient place. Thick oil brushwork with visible bristle strokes and broken colour, matte surfaces, dark, heavy, brooding, muted but still coloured, coloured shadows, forms modelled with light, mid and shadow tones, no outlines. The right half is open and simple, with few shapes. A hollow without floor or ceiling at the edge of the world: a vast night of near-black navy shading into deep violet, countless small stars, faint nebula haze, a pale violet light rising from low in the middle. A single broad flat-topped slab of black rock floating in the void at the left, its underside broken and crumbling into falling fragments, its top a level ledge three quarters of the way down. Everything to the right and below is empty deep starry space and thin violet mist. Near-black navy, indigo, deep violet, pale violet, hints of teal and dusty rose. |
| 4（ボス戦） | 2 | Semi-realistic painterly fantasy environment painting, wide panoramic view of an empty, silent, ancient place. Thick oil brushwork with visible bristle strokes and broken colour, weathered textures, matte surfaces, rich shadows and subtle colour variation, forms modelled with light, mid and shadow tones, no outlines. Deep dark masses frame the far left and the top. The scenery fills the upper four fifths; only a narrow strip along the bottom edge is level, bare rock. The deepest end of a natural geode cavern as large as a cathedral. At the left, gigantic raw crystal pillars, many cracked, snapped and leaning toward the left as if something colossal had forced its way through, their broken lower parts heavy and dark. Huge parallel gouges rake across the dark rock wall at the far left. The right half opens into pale lavender-white glowing mist, plain and empty, with only faint distant crystal shapes; the ground at the right dissolves into featureless mist. Cold light falls from crystals high in the far upper left. White, pale lavender, icy blue, deep slate-violet shadows. |
