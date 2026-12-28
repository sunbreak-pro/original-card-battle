# 錆槍の竜兵（polearm_warped）— 仕様カード

- 作成日: 2026-09-20 / 更新: 2026-09-23（#146。寸法・生成時間・指示文を直し、題材を #128 の竜人へ寄せた）/ 2026-10-03（#85。向きを左向きに変え、待機の絵を Unity リポへ入れた）/ 2026-10-04（#85。行動をロースター v4.6 の 5 つに揃え、間合いをマスの語に直し、差分の指示文を足した）/ 2026-10-10（#85。取り込み設定と画面での確認が済んだので、進捗を差分の作成待ちに直した）/ 2026-10-11（#85。技名をロースター v4.7 の言い換えに、行動と階層を v4.16 に合わせ、枠の幅（#302）と予兆の札の大きさを今のコードに合わせた）/ 2026-10-11（#447。崩れの差分を保留に直し、行動の絵と踏み込みの扱いを `battle_ui_ux_v2.md` §6.4 に合わせた）/ 2026-10-12（#85。攻撃 3 つの威力をロースター v4.21 に合わせ、ずれたコードとロースターの行番号を今の行に直した）/ 2026-10-21（#85。#455 で人型が画面で高さ 226 px に縮んだことを §2 の大きさ・予兆の札・数字の位置に入れ、BattleCore の威力が 9・6・5 に追従したこと（#498）と、2 体の組が精鋭の枠にだけ出ること（ロースター v4.23）を書き、ずれたコードとロースターの行番号を今の行に直した）/ 2026-10-31（#85。DepictionPlayer.cs・FigureView.cs・CoreScriptWriter.cs の行番号を今の行に直した。値と内容は変えていない）/ 2026-11-01（#85。待機の絵で `style-guide.md` §17 の条件 3〜6 を測り、この絵が映る画面を §6 に書いた）/ 2026-11-02（#85。`style-guide.md` v1.5（#771）の §17 で、影絵の関門の条件 3 と 4 を測り直した）/ 2026-11-03（#85。試遊版の人型でも縦横比を保って穂先を切らないことを §2 に書いた。§6 の影絵の関門の条件 5 を `style-guide.md` v1.8（#859）に合わせて判定し直し、§2 の表の大きさの 4 行（表示枠・画面での高さ・絵の収まり・基準点）のずれたコードの行番号を今の行に直した）/ 2026-11-04（#85。条件 5 の判定の根拠を `style-guide.md` v1.10 の「暗い層は 7 層だけ」に直した。v5 の層と領域でも出る層が読めることと、体の色は自由で、系統は形で見せるというこうだいさんの決定を書いた）/ 工程: 仕様カード（`visual-production-pipeline character polearm_warped`）
- 正本: `.claude/docs/enemy_document/enemy_roster_v4.md`（錆槍の竜兵の節）/ `.claude/docs/vision/world-v1.md`（§2.2 竜の系統の段）/ `.claude/docs/battle_document/battle_core_v4.md` §7（マスと間合い）/ `.claude/docs/battle_document/battle_ui_ux_v2.md`（床のマス・届くマス・狙うマス）/ `.claude/docs/art_document/style-guide.md`（原本の大きさと指示文）/ `.claude/docs/art_document/asset-intake.md`（書き出しと取り込み）/ `unity-port/unity-project-kit/Assets/View/Depiction/Editor/DepictionPrefabBuilder.cs`（枠と配置）/ `unity-port/unity-project-kit/Assets/View/Depiction/Script/FigureMotion.cs`（差分の絵の名前と動き）
- 作り方: `style-guide.md` §1（流れ）と §6（仕上げ）
- 内部 ID は `polearm_warped` のままです。ロースターが ID を替えないと決めているので、ファイル名と asset id もこの ID を使います（`enemy_roster_v4.md` §1.8）。

> **2026-12-28 から、絵は手元の ComfyUI で作ります**（`style-guide.md` §1）。この仕様カードに残る Krita の手順とタグの指示文は、旧い待機の絵を作ったときの記録です。いまの待機と払い斬りは、下の「4.0」の条件で作った新しい絵です。

## 1. この敵が何者か

階層 1〜3 の通常敵です（1 体で出るのは 1〜2、灰弩の竜兵との 2 体の組で出るのは 2〜3。`enemy_roster_v4.md` §2.1 と §9）。2 体の組は、二層と三層の精鋭の枠にだけ出て、通常戦闘には出ません。一層の精鋭の枠は、錆槍の竜兵 → 瘴牙の走竜の 2 連戦です（ロースター v4.23、#464）。竜の系譜では眷属の段にいる **竜人** で、二足で立って武器を持ちます（`world-v1.md` §2.1）。ロースターの記述は「土色の鱗を持ち、槍の穂先が瘴気に侵されて赤く錆びている」です。名前の「錆」は、瘴気の帯び方がいちばん浅い段階を指します（`world-v1.md` §7.1）。

相手が間合い 1〜2 にいると払い斬りを振ります。隣（間合い 0）へ入られたら、柄尻で 2 マス押し返します。離れた相手（間合い 3 以上）には、踏み込んで 1 マス寄ります。この押し引きを最初に教える役です。HP 60 / 最大スタミナ 10 / 回復 2 / 大きさ 1 / 開始の間合い 3 / 得意な間合い 1〜2 で、状態（出血・鈍足など）は使いません（`enemy_roster_v4.md` §2.1）。

絵では、長い柄の武器を持っていることと、その柄の長さで相手を槍の届くマスに留める構えでいることを伝えます。どの敵も床のマスに立ち、マスの移動は View が人型ごと動かして見せます（`battle_core_v4.md` §7.1、`battle_ui_ux_v2.md` §1.1 A2・§5.7）。絵では立ち位置を描き分けず、性格は構えと武器の長さで見せます。眷属は系譜の最下段なので、竜らしさは鱗・角・尻尾・爪に留め、翼は描きません。ロースターの記述に翼が無いためです。

**出る層は v5 の形でもそのまま読めます（2026-11-04）。** `world-v1.md` v5 では、第 1〜2 層（燦光の樹海・■■の秘跡）が共通の層で、第 3〜6 層が竜・寄生・亡霊の 3 つの領域に分かれます（§4）。ロースターの出現表（`enemy_roster_v4.md` §9）はまだ一本道の七層のままですが、この敵の出る三層の大黒蛇の住処は v5 でも竜の領域なので、竜の敵が出ることと食い違いません。帯び方の「錆」も、v5 §7.1 で「共通の層」に出る語です。層の並びを決め直すのは cards と dungeon です（#887、#890）。

## 2. 画面での大きさと基準点

| 項目 | 値 | 出典 |
| --- | --- | --- |
| 表示枠 | 210 × 450（Canvas の参照単位で、比は 0.467）。枠は絵を着ると「高さ 450 × 絵の幅 ÷ 1536」まで横へ広がりますが（#302）、640 × 1536 の絵では 187.5 で 210 を下回るので、210 のままです | `DepictionPrefabBuilder.cs:220`、`:476-478`（`ScaleWithScreenSize`、参照 1920 × 1080、`matchWidthOrHeight = 0.5`）。幅の決め方は `FigureMotion.cs:95-99`（`FigureFrame.Width`）と `FigureView.cs:487-502`（`FitFrame`） |
| 画面での高さ | 枠は足元を軸に 226 ÷ 450（約 0.50）倍に縮めて描きます（#455）。人型の高さは、参照の 1920 × 1080 で 226 単位です。実画素は 1080p で 226、1440p で約 301、4K で約 452 です。原本の 1536 px は、1080p で約 6.8 分の 1 に縮んで映ります | `battle-visual-v1.md` §4.3、`FigureMotion.cs:119`（`StandardHeight`）、`FigureView.cs:174-182`（`StandTall`）、`DepictionPlayer.Hand.cs:48` |
| 絵の収まり | `preserveAspect = true` です。640 × 1536（比 0.417）の絵は高さいっぱいに収まり、幅は約 188 単位になります | `DepictionPrefabBuilder.cs:224` |
| 基準点 | 足元の中央（pivot は (0.5, 0)） | `DepictionPrefabBuilder.cs:220` |
| 左右の向き | 左向きで描きます。Unity は反転せず、画面右から左のプレイヤーをそのまま向きます。プレハブの置き場は x = +400 で、床のマスを出す戦闘では立っているマスの中心に立ちます | `DepictionPrefabBuilder.cs:508`、`:512-513`、`battle-visual-v1.md` §4.3。向きは `FigureFacing`（`FigureMotion.cs:57-67`）が決めます（#288、PR #293） |
| 頭上の空き | 予兆の札は、実行時に 200 × 98 になります。床のマスを出す戦闘では、札の下端が人型の頭の 14 単位上に来ます。頭は足元から 226 単位なので、札は枠の外に出ます。枠の中は上端まで描いてかまいません | `battle-visual-v1.md` §4.4、`OmenBadgeView.cs:32`、`:141`（札の大きさ。プレハブの 270 × 68 は実行時に置き換わる。`DepictionPrefabBuilder.cs:368`）、`DepictionPlayer.cs:555-556`、`:621`（`OmenOverHead`） |
| 数字と文字の位置 | 数字は胸の点の 40 単位上、ラベルは頭の点の 30 単位下に出ます。胸と頭の点は枠の 270 と 470 単位にあり、枠ごと約 0.50 倍に縮むので、足元から約 136 と約 236 単位です。数字は足元から約 176 単位、ラベルは約 206 単位に出ます | `DepictionPrefabBuilder.cs:228-229`、`DepictionPlayer.cs:819-820` |
| 原本の大きさ | **640 × 1536** の文書です。書き出しも 640 × 1536 のままにして、縮小しません | `style-guide.md` §2、`asset-intake.md` §1.2 |

**利き手**: 武器が画面左（プレイヤー側）へ来るように描きます。原本と画面で向きは同じです。

**穂先の長さの制約（2026-10-03 に決着）**: 原本の幅は 640 px で、高さの 0.42 倍しかありません。長柄を身長の 1.4 倍（身長 1.7 m に 2.4 m）で描くと、縦に立てても原本の高さを超え、横に構えると幅を大きく超えます。採用した待機の絵を高さ 450 px の影絵で確かめたところ、穂先は枠の上端から 4 px、下の刃は左端から 6 px の内側に収まっていました（#85 の 2026-10-03 のコメント）。そこで原本は 640 × 1536 のままにし、表示枠を広げる実装は入れません。差分の絵も同じ大きさで描き、柄が原本の端で切れない構えにします（§4.2）。

**試遊版でも同じ幅で映します（2026-11-03、#85）。** 試遊版の Unity 版の人型へ立ち絵を差し込むとき（#772）も、絵の縦横比を保ったまま高さ 226 px に縮め、穂先を切りません。画面での幅は 94.2 px で、絵の中心から左の端まで 46.2 px、右の端まで 47.1 px です。Unity リポの待機の絵で、不透明度 50% 以上の画素を囲む矩形を測りました。場のマスがいちばん狭い 8 マス（165 px、`FloorSpec.CellWidth`）でも、隣の人型とは重なりません。上級の槍の竜兵 2 体（800 と 900）にも同じ決まりを当てます。その決まりは #287 の PR #879 で `style-guide.md` §2 の幅の例外に足しています。

## 3. 行動と、絵が要る場面

`enemy_roster_v4.md` §2.1（v4.23。v4.22 と v4.23 は、この敵の値と行動を変えていません）にある 5 行動です。「届く」は届く間合いで、敵のマスから数えて相手との間合い N がこの範囲にあるときに当たります（`battle_core_v4.md` §7.2）。「—」は自分にだけ効く行動です。

| 行動 id | 名前 | 届く | 数値（属性・列） | 絵で見せること | asset_id |
| --- | --- | --- | --- | --- | --- |
| `sweep` | 払い斬り | 1〜2 | 攻撃・列 2。威力 9。間合い 2 以上なら威力 +3 | 柄を寝かせて振り抜く。主力 | `chr.polearm_warped.act.sweep` |
| `shove` | 柄尻の押し込み | 0 | 攻撃・列 2。威力 6、相手を 2 マス押す。無防備（相手の Guard が 0）なら威力 +3 | 柄の尻で隣の相手を突き放す | `chr.polearm_warped.act.shove` |
| `reach_thrust` | 穂先の突き | 0〜2 | 攻撃・列 1。威力 5 | 腰だめから前へ伸ばす。削り | `chr.polearm_warped.act.reach_thrust` |
| `guard_up` | 柄で受ける | — | 防御・列 1。Guard 3 | 柄を斜めに立てて受ける | `chr.polearm_warped.act.guard_up` |
| `step_forward` | 踏み込み | — | 防御・列 1。前へ 1 マス、Guard 2。予兆は「移動」 | 絵は作らない。View が体を前へ運ぶ | — |

決定木は、間合い 0 で shove / guard_up / reach_thrust、1〜2 で sweep / reach_thrust / guard_up、3 以上で step_forward / guard_up です（`enemy_roster_v4.md` §2.1）。間合い 1〜2 の枝で最初に挙がるのは払い斬りで、2 以上に留まる相手には威力 +3 で当たります（`enemy_roster_v4.md:235`、`:237`）。

2026-10-04 に `step_forward`（踏み込み）を足し、`sweep` と `shove` の条件をマスの語に直しました。前の版にあった 2 値の距離の条件は「間合い 2 以上なら +3」に、位置を反転する押しは「相手を 2 マス押す」に、ロースター v4.3 で替わっています（`enemy_roster_v4.md` §1.1 の `:106` と、§11 の 2026-09-23 v4.3 の `:1288`）。旧版にあった `reposition`（間合い取り直し）はロースターから消えたので外しました。

2026-10-11 に `guard_up`（柄で受ける）の温存の特性を外しました。ロースター v4.15（#396）が、一度も成り立たない特性として外したためです（`enemy_roster_v4.md:1148`）。BattleCore の `Enemies.cs` からも #446 で外れています（`Enemies.cs:97-101`）。絵で見せることは変わりません。

2026-10-12 に、払い斬り・柄尻の押し込み・穂先の突きの威力を 8・5・4 から 9・6・5 に直しました。ロースター v4.19（#353）が、通常敵 7 体の攻撃を約 7 割へ上げたためです（`enemy_roster_v4.md:1050`）。BattleCore の `Enemies.cs:82`、`:88`、`:94` も #498 で 9・6・5 に追従しました。威力が上がっても構えと動きは変わらないので、§4.2 の指示文はそのまま使えます。

**技名はロースター v4.7 の言い換えに合わせました。** `world-v1.md` §7.2 と §7.3 が和の武術語と日本語の部位名を避けると決めたので、ロースターは「薙ぎ払い」を「払い斬り」に、「石突きの押し込み」を「柄尻の押し込み」に替えました（#172、`enemy_roster_v4.md` §11 の 2026-10-04 v4.7）。行動 id は変わらないので、asset id とファイル名には影響しません。

### 3.1 差分の一覧と作る順

差分は「待機 / 行動 / 被弾 / 倒れ」の 4 種で、`battle_ui_ux_v2.md` §6.4 と View の口（`FigureMotion.cs` の `FigurePose`）にそろえます。崩れの差分は保留です。台本に崩しの拍が入り、View に崩れの口が入るまで作りません（§6.4、#309）。体勢（構え）の差分は作りません（skill 命名節、2026-09-14 決定）。#85 が挙げる 8 枚を、作る順に並べました。崩れは保留の行として残しています。ファイル名は `Assets/Art/Characters/polearm_warped/chr_polearm_warped_<category>_<label>.png` です（`asset-intake.md` §4）。

| 差分 | asset_id | View の口 | 順 | 状態 |
| --- | --- | --- | --- | --- |
| 待機 | `chr.polearm_warped.idle.stand` | 待機 | — | 済み。新しい絵柄に差し替え（§4.0） |
| 払い斬り | `chr.polearm_warped.act.sweep` | 行動 | 1 | 済み。「攻撃 1」（§4.0） |
| 倒れ | `chr.polearm_warped.react.down` | 倒れ | 1 | 未作成。指示文は §4.2 の 2 |
| 被弾 | `chr.polearm_warped.react.hit` | 被弾 | 2 | 未作成。指示文は §4.2 の 3 |
| 突き | `chr.polearm_warped.act.reach_thrust` | 行動 | 3 | 未作成。指示文は §4.2 の 4 |
| 押し込み | `chr.polearm_warped.act.shove` | 行動 | 3 | 未作成。指示文は §4.2 の 5 |
| 受け | `chr.polearm_warped.act.guard_up` | 行動 | 3 | 未作成。指示文は §4.2 の 6 |
| 崩れ | `chr.polearm_warped.react.<未定>` | なし | 保留 | 保留。台本に崩しの拍が入り、View に崩れの口が入るまで作りません。§4.2 の 7 は、そのとき使う下書きです。名前は未定です |

順 2 以降と、保留の崩れの構えは、この版で置いた仮の案です。手触りの確認（#60）の結果で見直します。#79 は 2026-10-07 に閉じましたが、その感想は差分の枚数と順に触れていません。

- **順 1 は 2 枚です。** 攻撃 1 枚と倒れ 1 枚を先に作り、1 枚で足りるかを手触りの確認で見てから増やします（`docs/reports/2026-10-03-enemy-motion.html`）。作り始めるのは、待機の絵が `Battle.unity` に映ったのを確かめてからです（§6）。
- **View の口は 4 つです。** 待機 / 行動 / 被弾 / 倒れで、崩れの口はありません（`FigureMotion.cs:15-21` の `FigurePose`、`battle_ui_ux_v2.md` §6.4）。保留のあいだ、崩れは絵を替えず、いまの絵を傾ける動きだけで見せます（§6.4）。崩れの名前（`react.` の後ろ）は、View に崩れの口が入るときに、`asset-intake.md` §4 の付け方で決めます。
- **行動の口は 1 つだけです。** `chr_polearm_warped_act_*.png` のうち、名前順で最初の 1 枚を全ての行動に使います（`battle_ui_ux_v2.md` §6.4、`FigureArtCollector.cs` の `FirstAct`）。敵が予兆を実行する瞬間は、受けと踏み込みも行動の絵に替わります（`DepictionPlayer.cs:928`、`:1103` の `EnemyMotion`）。台本は、敵の全ての行動の実行に `EnemyWindup` の拍を書きます（`Bridge/CoreScriptWriter.cs:522`）。
- **順 3 の 3 枚は、View が行動（または系統）ごとに絵を引くようになるまで Unity に置きません**（`battle_ui_ux_v2.md` §6.4 の「いま Unity に置かない絵」）。`act_guard_up` / `act_reach_thrust` / `act_shove` はどれも名前順で `act_sweep` より前なので、1 枚でも置くとその絵が全ての行動に出ます。
- **踏み込みには、置いた 1 枚の払い斬りの絵が出ます。** 踏み込み（`step_forward`）は差分を描かない移動の行動です。踏み込み用の絵（`act_default` など）は描かず、払い斬りの絵を、踏み込みに出ても読める構えにします。

**絵柄**: 線・塗り・色・光と、瘴気の帯び方（錆）・竜の系統の段（眷属・竜人）の描き分けは、`art_document/style-guide.md` の第 2 部（§12〜§19）に従います。影絵は同 §17 の関門を通してから「生成と一次選別」の工程へ進みます。差分も同じ関門を通します。

**体の色は自由です（2026-11-04 こうだいさん決定、#891）。** 系統は色ではなく、形と姿で見せます。待機の絵の銅色から赤茶（明るい画素の色相の中央値 22.6°）は、このまま使います。差分を作るときも、竜の系統だと分かる印は角・爪・尻尾・鱗の形で出します（`style-guide.md` §16）。

## 4. 生成の指示文

### 4.0 いまの待機と払い斬り（2026-12-28）

こうだいさんが、待機は案 2「緑の鱗と革ベルト」、払い斬りは「攻撃 1」、塗りは「塗り・強」を選び、最後に青緑の差し色を足すと決めました。

| 順 | 待機（640 × 1536） | 払い斬り（1664 × 1536） |
| --- | --- | --- |
| 1 | `enemy-zimage`、種 1 | 待機の 5 の絵（下げる前、背景つき）を参照画像にする |
| 2 | `restyle-zimage`、強さ 0.75、種 2 | `pose-klein4b`、1344 × 1024、種 7 |
| 3 | 色を暗くし、暖色を抑え、白い点を消す | 縁を掃除し、明るい所と目の黄色を抑え、1.1 倍で置く |
| 4 | 奥の足と尻尾の先だけを、Z-Image Turbo で描き直す。強さ 0.50、種 2 | 塗り・強（`matte_paint.py --pose act_sweep`） |
| 5 | 縁を掃除し、光を抑えて影を足し、122 px 下げる（`relight.py`） | — |
| 6 | 塗り・強（`matte_paint.py --pose idle_stand`） | — |
| 7 | 青緑の差し色（`accent.py`） | 同じ |

光・塗り・差し色の値は `finish/polearm_warped.json` にあります。待機の 3・4 と払い斬りの 3 は、この敵だけの使い切りの処理で、PC の `C:\Users\user\comfyui-compare\` にあります。

| ファイル | SHA256 |
| --- | --- |
| `chr_polearm_warped_idle_stand.png` | `85bfb8a0c1b9e15591b844d0367e0b07cc5cb64d4bc264bfe02eefdfe79e2aaf` |
| `chr_polearm_warped_act_sweep.png` | `f21204554a1d615bc756bfd90662aebdea2229b558f95668854a1aee5765017e` |

**影絵の関門（`style-guide.md` §17）**

| # | 条件 | 待機 | 払い斬り |
| --- | --- | --- | --- |
| 1 | 影絵だけで言い当てられる | 人の判定待ち | 人の判定待ち |
| 2 | 同じ段の敵と区別できる | 人の判定待ち | 人の判定待ち |
| 3 | 抜けが 41 px 以上 | 合格（79 px） | 合格（74 px） |
| 4 | 突起の太い部分が 21 px 以上はみ出す | 不合格の見込み（奥の角が細い。目視） | 同じ |
| 5 | 体の明るさが L\* 35 以上 | 28.7。この敵が出る 1〜3 層は明るいので対象外 | 25.8。同じ |
| 6 | 武器と顔が左を向く | 合格 | 合格 |

7 層用に明るくした控えが PC の `export\layer7` にあります。体の L\* の中央値は、待機 36.6、払い斬り 35.8 です。まだ Unity には入れません。

条件 4 は、手前の角と槍で竜兵だと読めるので、このまま使う案です（こうだいさんの確認待ち）。残る欠点は、槍が片手持ちに見えることと、左の籠手の内側の小さな破片です。

### 4.1 旧い待機の指示文（記録）

`style-guide.md` §4.3 の竜人の例文を、この敵に合わせて鱗の色と持ち物だけ替えたものです。スタイルは `card-battle Animagine`、文書は **640 × 1536**、生成回数 4 を 2〜4 回まわして 8〜16 枚出します。

```
1other, solo, safe, full body, standing, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, holding polearm, polearm held upright, rust, shoulder armor, {torn clothes|torn cape|vambraces}, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

替えた語は 3 つです。例文の `black scales` と `blue theme` を、土色の鱗に合わせて `brown scales`（Danbooru 163 件）と `brown theme`（4,915 件）にしました。`brown scales` は件数が少なく効きが弱いので、`brown theme` で支えます。穂先の赤錆には `rust`（1,279 件）を足しました。件数は 2026-09-23 に Danbooru の公開 API で引いた値です。ほかに、例文の `vambraces, torn clothes` を、ワイルドカード `{torn clothes|torn cape|vambraces}` にして候補を散らしています。

採用した待機の絵では、ワイルドカードは `vambraces` を選んでいました。種は 2367636945 です（RPG-by-card `Docs/art/recipes/chr.polearm_warped.idle.stand.workflow.json` の `prompt_eval` と `seed`）。

負の指示文は `style-guide.md` §4.4 の「全被写体で使う文字列」をそのまま使います。竜人は人型なので、竜・亜竜・小竜用の追加の語は足しません。

**`facing right` は書きません。** Danbooru に 0 件で、条件付けになりません。右向きで出た候補は、採用前に Krita で水平反転して左向きに直します（`style-guide.md` §4.2）。

ワイルドカード（`{a|b|c}`）は生成ごとに 1 つが選ばれます。良かった組み合わせの固定のしかたは `style-guide.md` §4.5 にあります。

禁止事項: 既存の作品名・作者名を入れない。流血を描かない。購入素材や他作品の画像を参照に入れない。`style-guide.md` §5 の使わない語（`soldier` `corrupted soldier` `japanese dark fantasy` など）を入れない。

### 4.2 差分（待機の絵に揃える）

**残りの差分（倒れ・被弾など）は `pose-klein4b` で作ります。** 下の「棒人間」の説明を、姿勢を先に書いた英文に直して使います。Scribble・Reference・タグの文は、旧い手順の記録です。

差分は、待機の絵と同じ竜兵に見えることを先に守ります。待機の `.kra` を複製し、棒人間の Scribble と、待機の絵の Reference の 2 つを Control layer に入れて生成します。手順の全体は `docs/reports/2026-10-03-enemy-motion.html` の「2 段目の絵を Krita で作る手順」にあり、要点は次のとおりです。

- **原本は待機と同じ 640 × 1536 にします。** 足の裏は最下行に接地させ、足の中心は待機の絵と同じ x = 327 に置きます。差し替えたときに体が横へ跳ばないためです。待機の絵の足の位置は、RPG-by-card `Docs/art/asset-ledger.csv` の 1 行目の notes にあります。
- **棒人間は左（プレイヤーの側）へ向けて描きます。** 線は黒で、太めでかまいません。逆向きの候補は、`style-guide.md` §4.2 のとおり水平反転して直します。反転したら、肩当てなど片側だけの意匠が待機の絵と同じ側にあるかを確かめ、逆なら描き直します。
- **柄は原本の端で切りません。** 収まらない分は体と尻尾の後ろへ隠します。穂先と刃は、待機の絵と同じく上端と左端の内側に置きます（§2）。
- **Control layer は 2 つです。** 1 つ目は種類を Scribble にして棒人間のレイヤーを選び、「From image」は押しません。2 つ目は種類を Reference にして待機の絵のレイヤーを選びます。名前が noob で始まる Pose と Reference のモデルは使いません。
- **Batches を 4 にして生成し、待機の絵にいちばん近い 1 枚を選びます。** 甲の形・角の本数・槍の飾りがずれていたら手で描き足し、そのレイヤーは結合せずに残します。選択範囲を描き直すときは、Refine を強度 80% 以下で使います（`style-guide.md` §6）。
- **負の指示文は `style-guide.md` §4.4 のままです。**

**指示文は、待機の採用文（§4.1、`vambraces` で固定）のうち姿勢の語だけを替えます。** 替えるのは姿勢と表情の語です。[3] 画角の `standing` と、[5] 持ち物・構えの `holding polearm, polearm held upright` を替え、被弾・倒れ（と保留の崩れ）では表情と体の向きの語も足します。材質・塗り・背景のスロットは待機と同じにして、顔・鱗・甲を揃えます（スロットは `style-guide.md` §4.1）。

竜兵の動きの作り方の報告（`docs/reports/2026-10-03-enemy-motion.html`）が足す語のうち、`attacking` と `defeated` は 2026-10-04 に Danbooru で 0 件でした。`swinging polearm` と `dropped polearm` はタグではありません。0 件の語は条件付けにならないので（`style-guide.md` §5）、下の文では実在のタグに替えています。括弧の件数は 2026-10-04 に Danbooru の公開 API で引いた値です。素の英語（タグではない語）は各文の下に挙げます。

**1. 払い斬り（`act.sweep`、順 1）**

棒人間: 両足を前後に開き、上体を左へ少し倒します。柄を斜めに寝かせ、穂先を左下（プレイヤーの胸から足の高さ）へ振り抜いた終わりの形にします。柄の尻は右上の肩の後ろに置きます。2.4 m の柄は 640 px の幅に水平には収まらないので、水平に寝かせません。

```
1other, solo, safe, full body, standing, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, holding polearm, fighting stance, swinging weapon, dynamic pose, leaning forward, polearm swung low and forward, rust, shoulder armor, vambraces, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

足した語は `fighting stance`（34,247）、`swinging weapon`（1,128）、`dynamic pose`（4,093）、`leaning forward`（164,942）です。素の英語は `polearm swung low and forward` です。

**2. 倒れ（`react.down`、順 1）**

棒人間: 片膝をつき、頭を下げて上体を前へ倒します。槍は手から離れ、穂先を左の床に着けて、柄が右上へ斜めに倒れかけた形にします。床に寝かせた槍は 640 px に収まらないためです。

```
1other, solo, safe, full body, on one knee, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, polearm, head down, exhausted, polearm falling from hand, rust, shoulder armor, vambraces, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

`standing` を `on one knee`（19,054）に替え、`holding polearm` を `polearm`（75,355）にしました。手から離れた槍を描かせるためです。動きの報告の `kneeling` は両膝をつく形も含むので、片膝の `on one knee` にしました。足した語は `head down`（3,833）と `exhausted`（3,815）です。素の英語は `polearm falling from hand` です。

View は倒れの 800 ms で、絵ごと足元を軸に右（後ろ）へ 24° 傾け、40 単位沈めて暗くし、消します（`FigureMotion.cs:204-244` の `DefeatShape`、`FigureView.cs:337-362` の `Fall`、`Effects.cs:345`）。前へ倒れ込んだ絵が後ろへ傾く動きと合うかは、Editor で確かめます（§6）。

**3. 被弾（`react.hit`、順 2）**

棒人間: 足は待機の位置のまま、上体を右（後ろ）へ反らします。柄は待機に近い角度で持ったままにします。白い点滅は View が絵の形で重ねます（#288）。

```
1other, solo, safe, full body, standing, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, holding polearm, polearm held upright, leaning back, wince, clenched teeth, rust, shoulder armor, vambraces, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

足した語は `leaning back`（26,473）、`wince`（17,303）、`clenched teeth`（107,522）です。`injury`（40,821）は傷と血を呼ぶので使いません。

**4. 突き（`act.reach_thrust`、順 3）**

棒人間: 腰を落として前の足へ体重を乗せ、柄を腰だめから左へ伸ばします。穂先は左端の内側に置き、柄の尻は右の肘の下から体の後ろへ隠します。

```
1other, solo, safe, full body, standing, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, holding polearm, fighting stance, leaning forward, outstretched arm, polearm thrust forward, rust, shoulder armor, vambraces, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

足した語は `fighting stance`、`leaning forward`、`outstretched arm`（95,582）です。素の英語は `polearm thrust forward` です。`stab`（3,597）は人を刺す絵を呼ぶので使いません。

**5. 押し込み（`act.shove`、順 3）**

棒人間: 前の足を踏み出し、柄を体の前で斜めに持ち替えて、柄の尻（下の端）を左へ突き出します。穂先は右上の肩の後ろに置きます。

```
1other, solo, safe, full body, standing, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, holding polearm, fighting stance, pushing, leaning forward, striking with the butt of the polearm, rust, shoulder armor, vambraces, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

足した語は `fighting stance`、`pushing`（1,869）、`leaning forward` です。素の英語は `striking with the butt of the polearm` です。

**6. 受け（`act.guard_up`、順 3）**

棒人間: 両足を開いて腰を落とし、柄を体の前で斜めに立てます。穂先は右上、柄の尻は左下に置きます。

```
1other, solo, safe, full body, standing, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, holding polearm, fighting stance, blocking, polearm held diagonally across the body, rust, shoulder armor, vambraces, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

足した語は `fighting stance` と `blocking`（979）です。`blocking` は目安の 1,000 件を下回る弱い語なので、構えは棒人間で決めます。素の英語は `polearm held diagonally across the body` です。

**7. 崩れ（`react.<未定>`、保留）**

崩れは保留です（§3.1）。下の文は、台本に崩しの拍が入り、View に崩れの口が入ったときに使う下書きとして残します。

棒人間（仮）: 足は待機の位置のまま、上体を前へ丸めます。柄の先を下げ、構えが解けた形にします。

```
1other, solo, safe, full body, standing, from side, profile, monster, dragon horns, slit pupils, scales, brown scales, claws, dragon tail, holding polearm, hunched over, heavy breathing, polearm lowered, rust, shoulder armor, vambraces, anime coloring, high contrast, limited palette, muted colors, brown theme, simple background, grey background
```

足した語は `hunched over`（2,072）と `heavy breathing`（52,396）です。素の英語は `polearm lowered` です。

**未確認のこと**: Scribble と Reference を組み合わせて、待機の絵とどこまで同じ竜兵に見える絵が出るかは、まだ試していません。揃わなければ、Flux 2 Klein 4B の編集で構えを変える形を試します（`style-guide.md` §10）。差分の文は待機より 2〜4 語長いので、正の指示文が 77 トークンの区切りを越えるかも数えていません。

## 5. 時間の予算

1 枚の生成は約 21 秒と見ます。640 × 1536 は 983,040 画素で、実測した 1024 × 1024（1,048,576 画素、28 ステップで 21.09 秒。`%APPDATA%\krita\ai_diffusion\logs\server.log` 2026-09-20 13:32）とほぼ同じ画素数だからです。16 枚で約 5.5 分です。「加筆とパーツ分け」の工程の加筆時間は 1 体目で実測し、残りの体の計画の基準にします。

動きの報告は、攻撃の絵 1 体ぶんを 30〜60 分と見込んでいます（`docs/reports/2026-10-03-enemy-motion.html`）。1 枚ごとの時間は、順 1 の 2 枚で実測します。生成だけなら、4 枚で約 1.4 分です。

## 6. 進捗

| 工程 | 状態 | 備考 |
| --- | --- | --- |
| 仕様カード | 済み | このファイル。2026-10-03 に向きを左向きへ変えた（#85）。2026-10-04 に行動をロースター v4.6 の 5 つに揃え、間合いをマスの語に直した（#85、#167）。2026-10-11 に技名と行動をロースター v4.16 に合わせた（#85）。2026-10-12 に攻撃 3 つの威力をロースター v4.21 に合わせた（#85）。2026-10-21 に画面での高さ（#455）と行番号を今のコードとロースター v4.23 に合わせた（#85） |
| 影絵 | 一部 | SVG の影絵は作っていない。待機の絵を黒で塗り、高さ 450 px で見て、穂先は上端から 4 px、下の刃は左端から 6 px 内に収まると確かめた（2026-10-03）。これで穂先の長さの制約（§2）を閉じ、原本は 640 × 1536 のままにした。§17 の関門のほかの条件は下の「影絵の関門の結果」に書いた（2026-11-01）。条件 1 は未確認。条件 3 と 4 は 2026-11-02 に §17 v1.5 で測り直した |
| 依頼パックと台帳 | 済み | 待機の指示文は §4.1、差分の指示文は §4.2（2026-10-04）。台帳 `Docs/art/asset-ledger.csv` を Unity リポに置き、1 行目を足した（RPG-by-card#8） |
| 生成と一次選別 | 済み | こうだいさんが Krita で待機を生成した（`竜の槍兵2.kra`、候補 6 枚） |
| 比較と選定 | 済み | こうだいさんが一番上の候補（種 2367636945）を採用した（2026-10-03、#85 のコメント） |
| 後処理と類似確認 | 一部 | 背景の灰色は抜いた。足元の影は残した。影から離れた点が 2 つ残っている（原本で 42 px と 40 px、足元の影の高さ）。類似確認（台帳の `similarity_check`）はまだ |
| 加筆とパーツ分け | 未着手 | 加筆はせずに待機の絵を先に入れた。差分は §3.1 の順で作る。待機の絵が `Battle.unity` に映ったので（「Unity への取り込み」の工程）、順 1（払い斬り・倒れ）に進める。差分の絵は 1 枚もまだ無い |
| 動かす | 一部 | #288（PR #293）で、絵 1 枚を画面で動かす段が入った。敵の踏み込み（46 単位、100 ms）、行動の系統ごとの体の伸び、800 ms の倒れが動く（`DepictionPlayer.cs:1005`、`FigureMotion.cs:170-244`、`Effects.cs:292`、`:345`） |
| Unity への取り込み | 一部 | 待機の絵（640 × 1536、左向き、背景透明）は RPG-by-card#8 で Unity リポに入った（2026-10-03）。取り込み設定（`asset-intake.md` §3）は RPG-by-card#10 で当て、同じ PR で Preset を Preset Manager に登録し、Figure の絵の棚に `polearm_warped` を載せた（2026-10-05）。敵の反転は #288 で外れた。こうだいさんの試運転で、`Battle.unity` の錆槍の竜兵が待機の絵のまま左を向いて立つのを確かめた（2026-10-05、#79）。差分が入るまでは一部のまま |

**影絵の関門の結果（2026-11-01、条件 3 と 4 は 2026-11-02 に測り直し）**: Unity リポの `chr_polearm_warped_idle_stand.png` を、不透明度 50% 以上の画素を影絵として測りました。Krita の目視ではなくスクリプトの実測です（`style-guide.md` §17 の表の測り方とは別の手段です）。 条件 3 と 4 は、`style-guide.md` v1.5（#771）の判定の大きさ（1080p で高さ 226 px、原本の 0.147 倍）で、`scripts/silhouette.py` を当てて測り直しました。

| # | 条件 | 結果 | 値 |
| --- | --- | --- | --- |
| 1 | 影絵だけで段と持ち物を言い当てられる | 未確認 | 名前を伏せて人に見せる条件なので、Claude だけでは判定できません |
| 2 | 同じ段の敵と区別でき、持ち物か角が外周にはみ出す | 満たす（Claude の目視） | 穂先と下の刃、2 本の角が外周へ出ています。上級の 2 体より体が細く、たてがみがありません |
| 3 | 抜けが原本で 41 px 以上 | 満たす | 閉じた抜けの最大は 97 px で、2 番目は 50 px です（1080p の高さ 226 で 14 px と 7 px） |
| 4 | 太さ 14 px 以上の部分が、外周から原本で 21 px 以上はみ出す | 満たす | `_gate.png` で、角・穂先・下の刃・爪の根元の側が灰のまま外周から出ています。赤（2 px 未満）は先端だけです |
| 5 | 体の基本の段が L\* 35 以上 | 対象外 | この敵が出る一層から三層は、`style-guide.md` v1.8（#859）で、どれも明るい層になりました。2026-11-04 には、暗い層が星空の 7 層だけになりました（`world-v1.md` v5.2 §3 の規則 3、#916、`style-guide.md` v1.10）。条件 5 は暗い層の地のための条件で、明るい層には使えません（`style-guide.md` §17 の注と §19.3）。このため、この絵には条件 5 を当てず、明るい層での条件が決まったら測り直します。2026-11-01 の値は、L\* 20 以上の画素の中央値が 65.7、下位 25% の値が 48.5 です。L\* 20 未満の黒が影絵の 58% を占めます |
| 6 | 武器と顔がプレイヤーの側を向く | 満たす（Claude の目視） | 顔と下の刃が左を向いています |

**この絵が映る画面（2026-11-01 に確かめた）**: 映るのは `Battle.unity` と `BattleDepiction.unity` の人型（`FigureView`）だけです。試遊版の Unity 版（`Assets/View/Trial/`、Unity リポの `Trial.unity`）は、人型を `Trial/Battle/FieldArt.cs` のベクターの影絵で描き、`Assets/Art/Characters/` を読みません。`.claude/CLAUDE.md` は試遊版を今後の基本の形としています。

**2026-12-28 の更新**: この節の表と影絵の関門の結果は、旧い待機の絵のものです。新しい 2 枚の条件と判定は §4.0 にあります。Unity への取り込みは PR #1153 とその先の作業で進めています。次に人がすることは、Unity の画面で新しい 2 枚を見ることです。

**絵の行き先（2026-11-01 こうだいさん決定）**: 立ち絵を試遊版の人型へ差し込みます（申し送り `2026-11-01-design-trial-art-insert.md`）。差分は、差し込みが入ってから作ります。差し込みが入るまで、絵が映るのは上の 2 つのシーンだけです。

**人に渡したもの**: Unity リポの RPG-by-card#8（待機の絵・台帳・生成条件の写し）と RPG-by-card#10（取り込み設定・Preset・絵の棚。どちらも merge 済み）、§4.2 の差分の指示文です。

**前提**: 絵柄の規約（`style-guide.md`）と取り込み規約（`asset-intake.md`）はあります。Unity リポの台帳 `Docs/art/asset-ledger.csv` は RPG-by-card#8 で `.claude/docs/art_document/asset-ledger.template.csv` から置きました。列の定義は `asset-intake.md` §7 です。
