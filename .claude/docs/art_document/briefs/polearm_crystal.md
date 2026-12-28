# 晶槍の竜兵（polearm_crystal）— 仕様カード

- 作成日: 2026-10-04（#287。こうだいさんが Krita で作った待機の絵を Unity リポへ入れた）/ 更新: 2026-10-10（#287。幅の例外を規約に入れ、枠の幅（#302）と BattleCore の追加に進捗を合わせた）/ 2026-10-11（#287。予兆の札の大きさを実行時の 200 × 98 に直し、コードの行番号を今のコードに合わせた）/ 2026-10-11（#447。崩れの差分を保留に直し、行動の絵の参照を `battle_ui_ux_v2.md` §6.4 に替えた）/ 2026-10-12（#287。攻撃 4 つの威力をロースター v4.21 に合わせ、ずれたコードの行番号を今の行に直した）/ 2026-10-21（#287。画面での大きさを #455 の 226 px の描き方に直し、予兆の札と数字の位置を今の View に合わせた。BattleCore が #498 で威力に追従したこと、§9 の代役で四層の精鋭の枠にも出ること、`.meta` がコミット済みになったことを書いた。閉じた #79 を手触りの確認の参照から外し、ずれたコードの行番号を今の行に直した）/ 2026-10-31（#287。DepictionPlayer.cs と FigureView.cs の行番号を今の行に直した。値と内容は変えていない）/ 2026-11-01（#287。Figure の絵の棚に載せる PR を出し、待機の絵で `style-guide.md` §17 の条件 3〜6 を測り、この絵が映る画面を §6 に書いた）/ 2026-11-02（#287。`style-guide.md` v1.5（#771）の §17 で、影絵の関門の条件 3 と 4 を測り直した）/ 2026-11-03（#287。試遊版の人型でも縦横比を保って穂先を切らないことと、いちばん狭い 8 マスの場でも隣の人型と重ならないことを §2 に書いた。§6 の影絵の関門の条件 5 を `style-guide.md` v1.8（#859）に合わせて判定し直し、§2 の表の大きさの 3 行（表示枠・絵の収まり・基準点）のずれたコードの行番号を今の行に直した）/ 2026-11-04（#287。条件 5 の判定の根拠を `style-guide.md` v1.10 の「暗い層は 7 層だけ」に直した。出る層が v5 の領域への置き換え待ちであることと、体の色は自由で、系統は形で見せるというこうだいさんの決定を書いた）/ 2026-11-22（#287。元の `.kra` の置き場を直し、作り直したことを書いた）/ 工程: 仕様カード（`visual-production-pipeline character polearm_crystal`）
- 正本: `.claude/docs/enemy_document/enemy_roster_v4.md`（§2.7 晶槍の竜兵）/ `.claude/docs/vision/world-v1.md`（§2.2 竜の系統の段）/ `.claude/docs/art_document/style-guide.md`（原本の大きさ・指示文・帯び方）/ `.claude/docs/art_document/asset-intake.md`（書き出しと取り込み）/ `unity-port/unity-project-kit/Assets/View/Depiction/Editor/DepictionPrefabBuilder.cs`（枠と配置）
- 手順書: `docs/reports/2026-09-19-krita-ai-setup-guide.html` 4 章（待機の絵）/ `docs/reports/2026-10-03-enemy-motion.html`（攻撃と倒れの差分の作り方）
- 内部 ID は `polearm_crystal` です。v4.6 で足した敵で、錆槍の竜兵の `polearm_warped` にそろえて `polearm_` で始めています（`enemy_roster_v4.md` §1.8）。ファイル名と asset id もこの ID を使います。`asset-intake.md` §4 も、2026-10-06 にロースターの内部 ID を使う形に直りました（#327）。

> **2026-12-28 から、絵は手元の ComfyUI で作ります**（`style-guide.md` §1）。この仕様カードに残る Krita の手順とタグの指示文は、旧い待機の絵を作ったときの記録です。差分を作るときは、待機の絵を見せて `pose-klein4b` で作ります。待機を新しい絵柄に塗り直すかは、まだ決まっていません（`style-guide.md` §19.3）。

## 1. この敵が何者か

階層 3〜4 の通常敵です。錆槍の竜兵の上位で、竜の系統（`world-v1.md` §2.2）では同じ眷属の **竜人** です（`enemy_roster_v4.md` §1.8・§2.7）。ロースターの記述は「錆槍の竜兵と同じ種で、鱗の縁に結晶が育っている。槍の穂先が大きな結晶に育ち、体ごと前のめりに構える」です。名前の「晶」は、結晶が育った段の帯び方を指します（`style-guide.md` §15）。

得意な間合いは 1〜2 です。届く間合い 1〜2 で重い突きを出すところは錆槍と同じで、間合いの動かし方が逆になります。錆槍は相手を押し返しますが、晶槍は相手を動かさず、攻撃のたびに自分が前後へ動きます。間合い 3 以上の相手には突き進みながら当てて 2 マス詰めます。隣のマス（間合い 0）の相手には、突いてから 2 マス退きます。HP 90 / 最大スタミナ 10 / 回復 2 / 大きさ 1 / 開始の間合い 3 で、状態は使いません。

出現表（`enemy_roster_v4.md` §9）では、三層と四層の通常戦闘に出ます。四層の精鋭の枠は、通常 4 体から別の 2 体を選ぶ 2 連戦の代役で埋めます。このため、晶槍の竜兵は四層の精鋭のノードにも出ることがあります（v4.23、#464、`unity-port/DungeonCore/LayerEncounters.cs:219-220`）。

絵では、長柄の武器を持っていることと、体ごと前のめりに構えて自分から間合いを詰めたり空けたりする槍兵であることを伝えます。錆槍と同じ種なので、二足・長柄・尻尾・角という影絵の基本形はそろえます。眷属なので翼は描きません。

**鱗の色と結晶（要判断）**: 待機の絵は鱗が土色で、結晶を描いていません。生成に使った指示文が錆槍の竜兵と同じもの（`rust` と `brown theme` を含む。§4）だったためです。ロースターは、鱗の縁に結晶が育ち、穂先も大きな結晶に育つと書いています。`style-guide.md` §15 の「晶」は、鱗の縁・背・肩から菫の結晶を生やして、体の塗りの 10〜25% を占めさせると決めています。このまま使うか、「加筆とパーツ分け」の工程の加筆で鱗の縁と穂先に結晶を足すかは、こうだいさんが決めます。差分は待機の絵を見本にして作るので、決めるのは差分を作る前です。

**構え（決着、#326）**: 前のめりの構えを残し、今の待機の絵をそのまま使います。2026-10-07 にこうだいさんが決めました。前のめりの構えはロースターの記述に従ったものです。#326 の前の `style-guide.md` §16.2 は、深い層の上位種の持ち物と構えを据え置くと決めていました。これがロースターと食い違っていました。#326 の決定で、§16.2 に構えの例外が入りました。構えは行動の性格に合わせて変えてかまいません。二足・長柄・尻尾・角の基本形は、錆槍の竜兵とそろえたままです。

**出る層は見直し待ちです（2026-11-04）。** `world-v1.md` v5 では第 3〜6 層が竜・寄生・亡霊の 3 つの領域に分かれ、竜の敵は主に竜の領域（大黒蛇の住処・獄雷峡など）に出ます（§2.1、§4）。ロースターの出現表（`enemy_roster_v4.md` §9）はまだ一本道の七層のままで、この敵の出る四層の輝晶の間は、v5 では亡霊の領域です。どの層に出るかは cards と dungeon が決めます（#887、#890）。出る層が変わると、§1 の帯び方と §6 の条件 5 の判定を見直します。

## 2. 画面での大きさと基準点

| 項目 | 値 | 出典 |
| --- | --- | --- |
| 表示枠 | 既定は 210 × 450（Canvas の参照単位で、比は 0.467）。この絵を着ると 234.4 × 450 に広がります（#302）。戦闘では枠を 226 / 450 に縮めて描くので、画面での大きさは高さ 226 × 幅 117.7 です（#455）。実画素は 1080p で 226、1440p で約 301、4K で約 452 です。通常の敵を一律 226 で描くかは #590 で決めます | `DepictionPrefabBuilder.cs:220`、`:476-478`（`ScaleWithScreenSize`、参照 1920 × 1080、`matchWidthOrHeight = 0.5`）、`FigureView.cs:487-502`（`FitFrame`）、`:174-182`（`StandTall`）、`FigureMotion.cs:95-99`（`FigureFrame.Width`）、`:119`（`StandardHeight = 226`）、`DepictionPlayer.Hand.cs:42`、`:48`、`battle-visual-v1.md` §4.3 |
| 絵の収まり | `preserveAspect = true` です。800 × 1536（比 0.521）の絵は既定の枠より横長ですが、枠が絵の比に合わせて広がるので、高さ 450 いっぱいに足元の線から立ちます。#302 の前は幅 210 に合わせて縮み、高さ 403.2 で足元から 23.4 浮いていました | `DepictionPrefabBuilder.cs:223-224`、`FigureView.cs:487-502`（`FitFrame`）、#302 |
| 基準点 | 足元の中央（枠の pivot は (0.5, 0)） | `DepictionPrefabBuilder.cs:220` |
| 左右の向き | 左向きで描きます。Unity は反転しません。実戦では床の敵のマスに立ち（撮影用のプレハブでは画面右の x = +400）、左のプレイヤーをそのまま向きます | `FigureMotion.cs:62-67`（`FigureFacing.HomeScaleX`）、`FigureView.cs:64-68`、`DepictionPlayer.cs:521`、`DepictionPrefabBuilder.cs:508`、`:512-513` |
| 頭上の空き | 予兆の札は、実行時に 200 × 98 になります。床を出す実戦では、札の下端が人型の頭（足元から 226）の 14 単位上に来ます。枠の中は上端まで描いてかまいません | `OmenBadgeView.cs:32`、`:141`（札の大きさ。プレハブの 270 × 68（`DepictionPrefabBuilder.cs:368`）は実行時に置き換わる）、`DepictionPlayer.cs:555-556`、`:621`（`OmenOverHead = 14`）、`battle-visual-v1.md` §4.3 |
| 数字と文字の位置 | 浮かぶ数字は、人型の胸（足元から高さの 65%、226 の人型で約 147）から頭（84%、約 190）へ上がり、予兆の札には入りません（`battle_ui_ux_v2.md` §5.0）。いまの View は、数字を足元から約 176（胸の点 270 × 226 / 450 + 40）から出して 96 上げるので、§5.0 とずれています（2026-10-21 に main へ申し送り）。ラベルは足元から約 206（頭の点 470 × 226 / 450 − 30）に出ます | `battle_ui_ux_v2.md` §5.0、`DepictionPrefabBuilder.cs:228-229`、`DepictionPlayer.cs:819-820`、`DepictionFx.cs:214`（`rise = 96`） |
| 原本の大きさ | **800 × 1536** です。決まりの 640 × 1536 より 160 広く、書き出しも 800 × 1536 のままです。800 は 4 の倍数なので BC7 が効きます | `style-guide.md` §2、`asset-intake.md` §1.2・§3 |

幅の例外（晶槍の竜兵の 800 と不退の槍竜の 900）は、`style-guide.md` §2 と `asset-intake.md` §1.2 に書きました（2026-10-10、#287）。

**利き手**: 下の刃と伸ばした爪が画面左（プレイヤー側）に来ています。原本と画面で向きは同じです。

**穂先の長さの判断（済み、2026-10-04）**: 描いた幅 800 のまま入れました。640 に切ると、いちばん良い位置（左端 x = 137）でも下の刃と伸ばした爪が欠け、絵の画素の 4.7% を失うためです。#302 で枠が絵に合わせて 234.4 × 450 に広がるようになり、高さいっぱいに立ちます（2026-10-08）。

**試遊版でも同じ幅で映します（2026-11-03、#287）。** 試遊版の Unity 版の人型へ立ち絵を差し込むとき（#772）も、絵の縦横比を保ったまま高さ 226 px に縮め、穂先を切りません。画面での幅は 117.7 px で、絵の中心から左の端まで 51.5 px、右の端まで 58.4 px です。場のマスがいちばん狭い 8 マス（165 px）でも、隣の人型とは重なりません。晶槍の竜兵と不退の槍竜に同じ決まりを当てていて、元になる文書は `style-guide.md` §2 の幅の例外です。

影絵を高さ 450 px に縮めて確かめた値は次のとおりです。穂先は上端から 8 px（原本で 27 px）、下の刃は左端から 12 px（原本で 41 px）の内側にあります。尾の棘は原本で x = 797 まで届きます。右端との空きは原本で 2 px、450 px では 1 px 未満で、ほぼ接します。同じ縮尺（450 / 1536）で影絵の高さは 442 px で、錆槍の竜兵は 446 px です。

**接地**: 絵を 13 px 下、18 px 右へ動かしました。下の穂先と、その下に描かれた地面の線が最下行（y = 1535）に乗っています。爪の裏は最下行の約 12 px 上で終わり、足の下の影は下 8 行が切れています。爪を最下行に置かなかったのは、置くと穂先が約 9 px 欠けるためです。足の中心は x = 378 前後で、キャンバスの中央（400）から 22 px 左にあります。`asset-intake.md` §1.2 は足の裏を最下行に接地させ、足の中心をキャンバスの中央に置くと決めていますが、この絵はどちらも満たしません。尾の棘が右端に届いているので、これ以上右へは寄せられません。#302 は枠の幅を広げただけで、足の左右のずれは扱っていません。ずれは画面の高さ 226 で約 3.2 単位（22 × 226 / 1536）で、マスの中で足が少し左へ寄って見えます。直すかは画面で見てから決めます。

## 3. 行動と、絵が要る場面

`enemy_roster_v4.md` §2.7 の 5 行動です。差分は「待機 / 行動 / 被弾 / 倒れ」の 4 種で、`battle_ui_ux_v2.md` §6.4 と View の口（`FigureMotion.cs` の `FigurePose`）にそろえます。崩れの差分は保留です。台本に崩しの拍が入り、View に崩れの口が入るまで作りません（§6.4、#309）。体勢（構え）の差分は作りません（skill 命名節、2026-09-14 決定）。表の「届く」は届く間合いで、敵のマスから数えます。

| 行動 id | 名前 | 絵で見せること | asset_id |
| --- | --- | --- | --- |
| `great_thrust` | 大穂の突き | 前のめりのまま、穂先を真っ直ぐ突き出す。主力（列 3、届く 1〜2、威力 15） | `chr.polearm_crystal.act.great_thrust` |
| `crystal_rush` | 晶穂の突進 | 穂先を前に据えて突き進む。当ててから前へ 2（列 2、届く 2〜4、威力 6。間合い 3 以上で +3） | `chr.polearm_crystal.act.crystal_rush` |
| `recoil_thrust` | 引き突き | 突いた直後に後ろへ退く。当ててから後ろへ 2（列 2、届く 0、威力 6。相手の Guard が 0 なら +3） | `chr.polearm_crystal.act.recoil_thrust` |
| `short_jab` | 短い突き | 柄を短く持って小さく突く。削り（列 1、届く 0〜2、威力 5） | `chr.polearm_crystal.act.short_jab` |
| `haft_guard` | 柄を立てる | 柄を縦に立てて受ける（列 1、自分にだけ効く、Guard 3） | `chr.polearm_crystal.act.haft_guard` |

前へ 2 と後ろへ 2 は、画面の側で人型をマスごと動かして見せます（`battle_ui_ux_v2.md` §5.7）。移動だけの絵は作りません。

2026-10-12 に、攻撃 4 つの威力を 13・5・5・4 から 15・6・6・5 に直しました。ロースター v4.19（#353）が、通常敵 7 体の攻撃を約 7 割へ上げたためです（`enemy_roster_v4.md:1044`）。BattleCore も #498（2026-10-17 に閉じた）で追従し、`Enemies.cs:282`、`:286`、`:291`、`:296` は 15・6・6・5 です。威力が上がっても構えと動きは変わらないので、下の差分の案はそのまま使えます。

待機は `chr.polearm_crystal.idle.stand`、被弾・倒れは `chr.polearm_crystal.react.*` です。ファイル名は `Assets/Art/Characters/polearm_crystal/chr_polearm_crystal_<category>_<label>.png` です（`asset-intake.md` §4、`FigureMotion.cs:40-43`）。View の口は待機 / 行動 / 被弾 / 倒れの 4 つで、崩れの口はありません（`FigureMotion.cs:15-21` の `FigurePose`、`battle_ui_ux_v2.md` §6.4）。保留の崩れの名前は、口が入るときに決めます。

**差分は攻撃 1 枚と倒れ 1 枚から作ります**（`docs/reports/2026-10-03-enemy-motion.html` の 2 段目）。行動の絵は、`act_` で始まるファイルのうち名前順で最初の 1 枚が全ての行動に出ます（`battle_ui_ux_v2.md` §6.4、`FigureArtCollector.cs` の `FirstAct`）。そこで 1 枚で 5 行動を代表させます。`act_crystal_rush` は名前順で `act_great_thrust` より前なので、View が行動（または系統）ごとに絵を引くようになるまで Unity に置きません（§6.4 の「いま Unity に置かない絵」）。

| 順 | 差分 | asset_id | ファイル名 | 見せること |
| --- | --- | --- | --- | --- |
| 1 | 攻撃 | `chr.polearm_crystal.act.great_thrust` | `chr_polearm_crystal_act_great_thrust.png` | 大穂の突き。前のめりの体から、穂先を画面左へ真っ直ぐ伸ばす |
| 2 | 倒れ | `chr.polearm_crystal.react.down` | `chr_polearm_crystal_react_down.png` | 膝をつき、上体が前へ倒れ込み、槍が手から離れて床に落ちる |

被弾（`react.hit`）と、残りの行動の差分（`act_crystal_rush` を除く）は、手触りの確認（#60）で 1 枚で足りるかを見てから足します。差分は待機の絵と同じ 800 × 1536 で作り、足の位置も待機の絵にそろえます。絵が切り替わったときに足元が跳ねないようにするためです。突きの穂先が左端からはみ出しそうなら、穂先をやや下へ向けて枠の中に収めます。

**絵柄**: 線・塗り・色・光と、瘴気の帯び方（晶）・竜の系統の段（眷属・竜人）の描き分けは、`art_document/style-guide.md` の第 2 部（§12〜§19）に従います。影絵は同 §17 の関門を通してから差分の生成へ進みます。

**体の色は自由です（2026-11-04 こうだいさん決定、#891）。** 系統は色ではなく、形と姿で見せます。待機の絵の銅色から赤茶（明るい画素の色相の中央値 17.8°）は、このまま使います。Krita で差分を描くときも、竜の系統だと分かる印は角・爪・尻尾・鱗の形で出します（`style-guide.md` §16）。

## 4. 生成の条件（待機の絵は作成済み）

待機の絵は、こうだいさんが Krita で生成して選んだものです。この敵のための指示文は新しく作っていません。条件は `.kra` の履歴（`ui.json`）から読み、Unity リポの `Docs/art/recipes/chr.polearm_crystal.idle.stand.workflow.json` に写しました（RPG-by-card PR #9）。

| 項目 | 値 |
| --- | --- |
| 元の `.kra` | `C:\Users\user\OneDrive\画像\card-battle-image\竜の上級槍兵.kra`（800 × 1536）。待機の絵は、最初の `.kra` の写しから書き出しました。その `.kra` はフォルダごと失われ、2026-11-22 に、この表の種と指示文で作り直しました。取り込み済みの PNG の不透明な画素は、作り直した絵とすべて一致します |
| 使ったレイヤー | 生成のレイヤーは 1 枚だけ（`[Generated] ... (662526091)`）で、統合画像（`mergedimage.png`）と全画素で一致し、全面が不透明です |
| 使わなかったもの | 「ペイントレイヤー 1」は空（最初の `.kra` ではタイル 1 枚、不透明の画素 0）で、加筆はありません。「背景」（白）は捨てました |
| 履歴 | `ui.json` の履歴は 1 件です |
| モデルとスタイル | `animagine-xl-4.0-opt`、スタイルは `anime-illustrious.json`（`card-battle Animagine` ではありません） |
| sampler / 段数 / cfg | Euler A / 28 / 5 |
| 種 | 662526091 |
| 指示文 | 錆槍の竜兵の §4 と同じ文です。ワイルドカード `{torn clothes\|torn cape\|vambraces}` は `vambraces` が選ばれました |
| 負の指示文 | 入力した文は `style-guide.md` §4.4 の「全被写体で使う文字列」と同じです |

差分も待機の絵と同じスタイル `anime-illustrious.json` で作ります。このスタイルは文の末尾に `masterpiece, high score, great score, absurdres` を足し、負の指示文にも自前の語を足します（`chr.polearm_crystal.idle.stand.workflow.json` の `prompt_final` / `negative_prompt_final`）。

**差分の指示文（攻撃）**: 待機の絵の文から `standing` と `polearm held upright` を抜き、ワイルドカードを `vambraces` に固定して、動きの語を足したものです。

```
1other, solo, safe, full body, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, holding polearm, rust, shoulder armor, vambraces, attack, lunging, leaning forward, dynamic pose, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

足した語は `attack`（Danbooru 5,482 件）、`lunging`（132 件）、`leaning forward`（164,943 件）、`dynamic pose`（4,093 件）です。`lunging` は件数が少なく効きが弱いので、`leaning forward` で前のめりを支えます。動きの作り方の HTML が挙げる `attacking` は 0 件で、`swinging polearm` はタグにありません（`swinging` は廃止）。件数は 2026-10-04 に Danbooru の公開 API で引いた値です。

**差分の指示文（倒れ）**: 同じく待機の文から `standing` `holding polearm` `polearm held upright` を抜き、倒れの語を足したものです。

```
1other, solo, safe, full body, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, polearm, rust, shoulder armor, vambraces, on one knee, head down, exhausted, weapon on floor, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

足した語は `on one knee`（19,054 件）、`head down`（3,833 件）、`exhausted`（3,815 件）、`weapon on floor`（252 件）、`polearm`（75,355 件）です。HTML の `defeated` は 0 件、`dropped polearm` はタグにないので、`on one knee` と `weapon on floor` に替えました。HTML の `kneeling` の代わりには、片膝の `on one knee` を使います。`weapon on floor` は 252 件と少ないので `polearm` で支えます。

**結晶を足すと決めたとき**: 両方の文で `rust` を `crystal`（36,580 件）と `purple gem`（9,016 件）に替えます。待機の絵も同じ見た目に加筆してから差分を作ります。差分は待機の絵を Reference にするので、待機の絵が土色のままだと結晶はそろいません。

負の指示文は待機の絵と同じです。竜人は人型なので、竜・亜竜・小竜用の追加の語は足しません。

**生成のしかた**は `docs/reports/2026-10-03-enemy-motion.html` の「2 段目の絵を Krita で作る手順」に従います。棒人間の Scribble と、待機の絵の Reference を Control layer に置きます。名前が `noob` で始まる Pose と Reference のモデルは使いません。一部を描き直す Refine は強度 80% 以下にします。

禁止事項: 既存の作品名・作者名を入れない。流血を描かない。購入素材や他作品の画像を参照に入れない。`style-guide.md` §5 の使わない語（`soldier` `corrupted soldier` `japanese dark fantasy` など）を入れない。

## 5. 時間の予算

800 × 1536 は 1,228,800 画素で、Krita の上限（1,050,000 画素、`style-guide.md` §2 の B）を超えます。超えた文書は、縮めて生成してから超解像で戻す経路を通ります。待機の絵がこの経路を通ったかは、ログで確かめていません。生成の時間も測っていません。差分の手間は 1 体につき 30〜60 分の見込みです（`docs/reports/2026-10-03-enemy-motion.html`）。

## 6. 進捗

| 工程 | 状態 | 備考 |
| --- | --- | --- |
| 仕様カード | 済み | このファイル（2026-10-04、#287）。2026-10-12 に攻撃 4 つの威力をロースター v4.21 に合わせた（#287） |
| 影絵 | 一部 | SVG の影絵は作っていない。待機の絵を黒で塗って高さ 450 px で見て、穂先は上端から 8 px、下の刃は左端から 12 px の内側にあり、尾の棘は右端にほぼ接する（原本で 2 px）と確かめた（2026-10-04）。§17 の関門のほかの条件は下の「影絵の関門の結果」に書いた（2026-11-01）。条件 1 は未確認。条件 3 と 4 は 2026-11-02 に §17 v1.5 で測り直した |
| 依頼パックと台帳 | 済み | 錆槍の竜兵の指示文をそのまま使った（§4）。台帳 `Docs/art/asset-ledger.csv` に行を足した（RPG-by-card PR #9） |
| 生成と一次選別 | 済み | こうだいさんが Krita で生成した（`竜の上級槍兵.kra`、生成のレイヤー 1 枚） |
| 比較と選定 | 済み | こうだいさんがこの絵を #286 の通常の上位に当てた（2026-10-03、#287） |
| 後処理と類似確認 | 一部 | 背景の灰色と、右下の角の薄い灰色のにじみを抜いた。類似確認（台帳の `similarity_check`）はまだ |
| 加筆とパーツ分け | 未着手 | 加筆はせずに待機の絵を先に入れた。結晶を足すかはこうだいさんが決める（§1）。差分（攻撃・倒れ）は待機の絵が画面に入ってから |
| 動かす | 未着手 | — |
| Unity への取り込み | 一部 | 待機の絵（800 × 1536、左向き、背景透明）を Unity リポに置いた（RPG-by-card PR #9）。枠の幅は #302 で入った。Unity が書いた `.meta` は 2026-10-19 に Unity リポへコミットした（RPG-by-card `41ce6ef4`）。中身は `asset-intake.md` §3 の値（Pivot (0.5, 0)、Full Rect、ミップマップ on、Trilinear、Windows の BC7 の上書き on）と一致する（2026-10-21 に確かめた）。Figure の絵の棚への登録は RPG-by-card#15 で PR にした（2026-11-01、open。Editor を開かず YAML を書いたので、Unity Editor での確認はまだ）。main の `Figure.prefab` の棚は、この PR が merge されるまで `polearm_warped` だけ |

**影絵の関門の結果（2026-11-01、条件 3 と 4 は 2026-11-02 に測り直し）**: Unity リポの `chr_polearm_crystal_idle_stand.png` を、不透明度 50% 以上の画素を影絵として測りました。Krita の目視ではなくスクリプトの実測です（`style-guide.md` §17 の表の測り方とは別の手段です）。 条件 3 と 4 は、`style-guide.md` v1.5（#771）の判定の大きさ（1080p で高さ 226 px、原本の 0.147 倍）で、`scripts/silhouette.py` を当てて測り直しました。

| # | 条件 | 結果 | 値 |
| --- | --- | --- | --- |
| 1 | 影絵だけで段と持ち物を言い当てられる | 未確認 | 名前を伏せて人に見せる条件なので、Claude だけでは判定できません |
| 2 | 同じ段の敵と区別でき、持ち物か角が外周にはみ出す | 満たす（Claude の目視） | 前のめりの体と背の棘で錆槍の竜兵と分かれます。下の穂先、角、尾の棘が外周へ出ています |
| 3 | 抜けが原本で 41 px 以上 | 満たす | 閉じた抜けの最大は 133 px で、2 番目は 114 px です（1080p の高さ 226 で 20 px と 17 px） |
| 4 | 太さ 14 px 以上の部分が、外周から原本で 21 px 以上はみ出す | 満たす | `_gate.png` で、角・下の穂先・伸ばした爪・尾の棘の根元の側が灰のまま外周から出ています。赤（2 px 未満）は先端だけです |
| 5 | 体の基本の段が L\* 35 以上 | 対象外 | この敵が出る三層と四層は、`style-guide.md` v1.8（#859）で明るい層になりました。v1.10（2026-11-04）で、暗い層は星空の 7 層だけになりました（`world-v1.md` v5.2 §3 の規則 3、#916）。条件 5 は暗い層の地のための条件で、明るい層には使えません（`style-guide.md` §17 の注と §19.3）。このため、この絵には条件 5 を当てず、明るい層での条件が決まったら測り直します。2026-11-01 の値は、L\* 20 以上の画素の中央値が 51.2、下位 25% の値が 38.7 です。3 体で最も暗い絵で、L\* 20 未満の黒が影絵の 71% を占めます |
| 6 | 武器と顔がプレイヤーの側を向く | 満たす（Claude の目視） | 顔、下の穂先、伸ばした爪が左を向いています |

**この絵が映る画面（2026-11-01 に確かめた）**: 映るのは `Battle.unity` と `BattleDepiction.unity` の人型（`FigureView`）だけです。試遊版の Unity 版（`Assets/View/Trial/`、Unity リポの `Trial.unity`）は、人型を `Trial/Battle/FieldArt.cs` のベクターの影絵で描き、`Assets/Art/Characters/` を読みません。

**絵の行き先（2026-11-01 こうだいさん決定）**: 立ち絵を試遊版の人型へ差し込みます（申し送り `2026-11-01-design-trial-art-insert.md`）。差分は、差し込みが入ってから作ります。差し込みが入るまで、絵が映るのは上の 2 つのシーンだけです。

**人に渡したもの**: Unity リポの PR #9（https://github.com/sunbreak-pro/RPG-by-card/pull/9。待機の絵・台帳・生成条件の写し）と PR #15（https://github.com/sunbreak-pro/RPG-by-card/pull/15。Figure の絵の棚への登録）。**次に人がすること**: こうだいさんがメインの作業場所で Unity を開き、PR #15 のブランチで `Tools > Depiction > Collect Character Art` を実行して `Figure.prefab` に差分が出ないことを確かめ、merge します。`.meta` はコミット済みで、`asset-intake.md` §3 の値が入っています。敵は BattleCore に入ったので（`unity-port/BattleCore/Enemies.cs:272`）、`Battle.unity` の `BattleBootstrap` の敵 id を `polearm_crystal` にすれば、晶槍の竜兵と戦って見え方を確かめられます。映ったら、試遊版への差し込みが入ってから、差分（攻撃・倒れ）を §3 の順で Krita で作ります。

**前提**: 絵柄の規約（`style-guide.md`）と取り込み規約（`asset-intake.md`）はあります。#287 の本文にある「右向きに反転する」は、2026-10-03 の決定（#287 のコメント、#85）で外れました。敵は左向きのまま使います。
