# Plan: 試遊版の Unity 版を Editor で滑らかに動かす

- **Status**: IN PROGRESS（Step 0 の計測と Step 3 が済み。2026-11-29）
- **Created**: 2026-11-02
- **Task**: Unity Editor の実際の画面で動作が少し重い。原因を探り、滑らかに動かすための実装計画を作る（こうだいさん依頼）
- **Project**: `C:\Users\user\orca\original-card-battle`（対象は `unity-port/unity-project-kit/Assets/View/Trial/`、Unity リポは `C:\Users\user\Unity\RPG-by-card`）
- **計画書**: `.claude/docs/vision/plans/2026-11-02-trial-frame-smoothness.md`
- **Issue**: Step 0 = #789、Step 1 = #790、Step 2 = #791、Step 3 = #792、Step 4 = #793、Step 5 = #794、Step 6 = #795、Step 7 = #796
- **関連**: 戦闘の動きを 0.2〜0.4 s 遅くした PR #787（同じ依頼の後半。重さとは別の話）

> 以下のパスは `View/Trial/` からの相対で書く（`T/` と略す）。原因はコードを読んで見つけたもので、重さの順位は推定である。2026-11-29 に Step 0 の計測をした。結果は表の「実測」の列と、表の下の「実測（2026-11-29、Step 0）」にある。

---

## Context

### 何が起きているか

Trial.unity を Editor で遊ぶと、動きが少し重く、ときどき引っかかる。コードを読むと、原因は次の 3 種類に分かれる。

1. **止まっている絵を毎フレーム作り直している（定常の重さ）。** 探索の道の流れる点線、行ける部屋の光る影、霧の濃い層の影絵、手札の位置の書き込みが、見た目が変わらないフレームでも形（メッシュ）を作り直したり、RectTransform を書き換えたりしている。uGUI は 1 つでも書き換わると、その Canvas の描画のまとめ直し（rebatch）が走る。
2. **毎フレームの小さなゴミ（GC の引っかかり）。** 時計（`TrialClock.Step`）がフレームごとに List を 10 個ほど作り、動いている補間 1 つごとにも List を作る。キー入力の見張り（`KeyStack.Pump`）や `VectorGraphic.WatchScales` も毎フレーム List を作る。ゴミが溜まると GC が走り、そのフレームだけ止まる。
3. **初めて出る文字・音の準備（単発の引っかかり）。** フォントは動的アトラス（使う文字をその場で焼く方式）で、前もって焼いているのは戦闘画面だけ。タイトル・継承の間・出立・探索・手記で新しい漢字が出るたびに、1 字ずつ焼いて 2048² のテクスチャを送り直す。音も、起動直後に 100 個以上の効果音を裏で作っており、その配列（1 個 0.3〜1 MB）が大量のゴミになる。

例えると、台所で「皿を 1 枚洗うたびに食器棚を全部並べ直している」状態です（1 番）。加えて「使い捨ての紙皿が毎食溜まり、ときどきゴミ出しで手が止まる」（2 番）と、「初めて作る料理だけ、その場でレシピを調べている」（3 番）も起きています。

### 見つかった原因（推定の重い順）

| # | 種類 | どこ | 何が起きるか | 実測（2026-11-29） |
| --- | --- | --- | --- | --- |
| 1 | 定常 | `T/Explore/ExploreEdgeView.cs:39`（`stroke-dashoffset` の無限アニメ）→ `T/Kit/Graphics/PathGraphic.cs:103-112` | 光っている道 1 本ごとに、毎フレーム線を平らにし直し、点線を組み直す（`Flatten.Run` と `Stroker.Stroke`）。影の層も同じ | 直した。直す前は、止まっている第 1 層の地図が 1 フレーム 115.6 ms だった。点ごと外して（#1103）78.6 ms になった |
| 2 | 定常 | `T/Explore/ExploreNodeView.cs:48,75`（`ocbg-explore-beckon` の box-shadow 無限アニメ）→ `T/Kit/Motion/CssAnimator.cs:411-415` → `T/Kit/Graphics/BoxGraphic.cs:70-74` | 行ける部屋 1 つごとに、毎フレームぼかした影の箱を作り直す（`BoxMesh.Build` と `OuterShadow`） | 直した（#792）。78.6 ms が 7.1 ms になった。残り: 行ける部屋の箱を今も毎フレーム 2〜4 枚作り直していて、1 枚に約 1.4〜2.0 ms かかる（図形の作り直しの時間を、箱の数で割った値）。止まっている地図の 1 フレーム 7.0〜10.6 ms の半分強がこれである |
| 3 | 定常（条件つき） | `T/Explore/ExploreBackdrop.cs:324-360` | 瘴気 80 % 以上で、影絵の強さが時間で揺れるため、比べる鍵の文字列が毎フレーム変わる。240×135 の絵を毎フレーム 1 画素ずつ計算し直し、`SetPixels32` と `Apply` をする | 今のコードには当たらない。瘴気は PR #988（2026-11-22 に main に入った）で外れ、影絵の処理も無くなった |
| 4 | 定常 | `T/Kit/Motion/Transitions.cs:447-458` / `:472-477`、`T/Kit/Text/TextGlow.cs:139-214` | 色だけが変わる hover の移り変わりでも、`BoxStyle` を複製して箱の形を作り直す。文字の光（text-shadow）を動かすと、1 字ごとに最大 18×18 頂点の四角を作り直す | 手札のホバーでは、続けての重さは出ていない（1 フレーム 4.2 ms、作り直しは 1 フレーム 0.02 回）。往復の間に 33 ms 超えが 2 回あった（最大 55 ms、ゴミ 2.0 MB）。ほかの画面の文字の光は測っていない |
| 5 | 定常 | `T/Battle/Hand.cs:1328-1378`（毎フレームの `Render`）→ `T/Kit/UiNode.cs:222-235`（`Apply`） | 手札が止まっていても全札の pivot・sizeDelta・位置・拡大・回転を毎フレーム書き込む。値が同じかを見ていない | 重さは小さい。戦闘の手番待ちは 1 フレーム 3.9 ms（p95 5.6 ms）で、作り直しは 0 回 |
| 6 | GC | `T/Async/TrialClock.cs:228-329`、`T/Kit/Motion/ClockDriver.cs:77`、`T/Kit/Graphics/VectorGraphic.cs:268`、`T/Kit/Input/KeyStack.cs:275-277` | 毎フレーム List や配列を作って捨てる。補間 1 つごとに `new List<string>(tw.To.Keys)`。`_frameFns.Contains` / `Remove` は数に比例して遅い | 残っている。止まっている画面のゴミは 1 フレーム 10〜88 KB（拠点 10 KB、戦闘 12 KB、地図 21〜30 KB、タイトルと終わりの頁 88 KB）。目標の 1 KB に届かない。タイトルと終わりの頁だけ多い理由は調べていない |
| 7 | 定常 | `T/Kit/Text/Label.cs:144-154`（`SetText`）、`:186`、`:214-239` | 同じ文字を入れ直しても早く抜けない。1 回の `SetText` で TMP の組み直しが 3 回以上走る。`Wrap.Balance` はさらに最大 16 回 | 単独では測っていない |
| 8 | 定常 | `T/Kit/Masks/FadeMask.cs:227-270`、`T/Kit/Masks/ScrollArea.cs:239` | スクロール中は毎フレーム、リストの下の全部品（画面外の行も）を作り直し、全 TMP を組み直す | 重さは出ていない。手記の用語の頁は、スクロール中が 1 フレーム 9.8 ms で、止まっているとき（10.2 ms）と変わらない。33 ms 超えは 0 回 |
| 9 | 単発 | `T/Kit/Text/TrialFonts.cs:116-132`、`T/Battle/BattleScene.cs:414-415` | 戦闘以外の画面は文字を前もって焼いていない。新しい漢字 1 字ごとに 1〜3 ms ほど（推定）かかり、50〜100 字の画面なら 100〜300 ms 止まる | 確かめた。初めて開く画面で止まる 1 フレームの 5 割弱〜8 割が、文字の焼き込み（`TMP.TryAddCharacter`）である。タイトルから地図 385 ms のうち 182 ms、所持カード 615 ms のうち 374 ms、手記 244 ms のうち 169 ms、用語の頁 420 ms のうち 336 ms。2 回目に開くと 0 ms |
| 10 | 単発 / GC | `T/Audio/Synth/PresetRenderer.cs:118-160`、`T/Audio/SfxClipCache.cs:200-221,278,413` | 効果音 1 個を作るのに大きな配列を 7 本ほど作って捨てる。起動直後は 100 個以上なので、数百 MB のゴミになる。裏の作業が間に合わない音を鳴らすと、その場で作るので止まる | 測っていない（`AudioClip.Create` の印を読んでいない） |
| 11 | 単発 | `T/Audio/SfxClipCache.cs:262-272`、`T/Meta/SettingsOverlay.cs` | 残響のつまみを動かすたびに、全効果音を作り直す | 測っていない |
| 12 | 単発 | `T/Audio/Synth/AmbienceEngine.cs:111-132`、`T/Audio/AmbienceHost.cs:60-66` | 音の出力先を変えると、環境音の部品をメインスレッドで作り直す（推定 30〜150 ms） | 測っていない |
| 13 | GPU | `T/Kit/Render/GammaTarget.cs:163-234` | 画面と同じ大きさの描画先を 2 枚持ち、毎フレーム全面をコピーする。Game ビューを大きくするほど重い。大きさを変えると作り直す | 測っていない（GPU の時間を読んでいない） |
| 14 | 見え方 | `T/Async/TrialClock.cs:74,227`（`MaxStepMs = 50`） | 戦闘の時計は 1 フレームで 50 ms しか進まない。20 fps を切るフレームでは戦闘がスローになり、重さが「もたつき」として見える | 戦闘 3 ターン（13,052 フレーム）で、50 ms を超えたのは 6 フレーム（最大 97 ms）。上限に当たる場面は少ない |
| 15 | GC | `T/Kit/Ui.cs:13,103`、`T/Battle/Fx.cs:271,279` | 演出の部品を毎回 `new GameObject` して `Destroy` する。使い回し（プール）が無い | 単独では測っていない。戦闘 3 ターンのゴミは 1 フレーム平均 27 KB、最大 8.1 MB |
| 16 | 単発（開くたび） | 所持カードの一覧、支度の卓の持ち札、探索の詳細の窓、戦闘に入るときの画面 | 一覧や画面を、開くたび・頁を送るたびに丸ごと組み直す（計測で見つかった。表のほかの行には無い。Issue は #1114） | 2 回目でも止まる。所持カードを開く 151〜189 ms（ゴミ 27 MB）、支度の卓の頁送り 212〜253 ms（24 MB）、部屋のカーソルの載せ替え 68〜100 ms（1.3〜2.2 MB）。初回だけ測ったものは、支度の卓を開く 503 ms（42 MB）と戦闘に入る 572 ms（30 MB）。図形の作り直し（`UIEvents.WillRenderCanvases`）は 30〜79 ms で、残りは組み立ての処理にかかっている |

### 実測（2026-11-29、Step 0）

**条件:** Unity 6000.5.5f1 の Editor、Game ビュー 1920×1080、`Assets/Scenes/Trial.unity`、Code Optimization は Release、Profiler は切、VSync は切です。コードは main（`9d6e865a` まで）に、立ち絵（PR #1078）・入口で待つ（PR #1109）・遊び方の頁（PR #1110）を重ねた確認用のブランチです。測る部品は `FrameStats`（PR #1108）です。生の値は、Unity のプロジェクトの `Logs/FrameStats/` にあり、場面の名前が `r2-` と `r3-` で始まります。

**続けて動いている場面（300 フレーム以上の平均）**

| 場面 | 1 フレーム | p95 | 33 ms 超え | 1 フレームのゴミ | 図形の作り直しの時間 |
| --- | --- | --- | --- | --- | --- |
| タイトル | 3.0 ms | 4.3 ms | 0 回 | 88 KB | 0.4 ms |
| 拠点（降り口の前） | 2.6 ms | 3.6 ms | 0 回 | 10 KB | 0.4 ms |
| 支度の卓 | 3.5 ms | 4.9 ms | 0 回 | 24 KB | 0.9 ms |
| 探索の地図 第 1 層（行ける部屋 3 つ） | 9.1 ms | 11.7 ms | 0 回 | 30 KB | 5.5 ms |
| 探索の地図 第 2 層（3 つ） | 10.6 ms | 14.5 ms | 0 回 | 29 KB | 6.0 ms |
| 探索の地図 第 3 層（3 つ） | 9.6 ms | 12.3 ms | 0 回 | 27 KB | 5.6 ms |
| 探索の地図 第 4 層（3 つ） | 9.2 ms | 12.0 ms | 0 回 | 24 KB | 5.3 ms |
| 探索の地図 第 5 層（2 つ） | 7.3 ms | 10.3 ms | 0 回 | 24 KB | 3.7 ms |
| 探索の地図 第 6 層（3 つ） | 7.0 ms | 8.6 ms | 0 回 | 24 KB | 4.4 ms |
| 探索の地図 第 7 層（4 つ） | 8.4 ms | 10.0 ms | 0 回 | 21 KB | 5.5 ms |
| 所持カード（地図の上） | 6.3 ms | 8.4 ms | 0 回 | 18 KB | 2.8 ms |
| 手記の用語の頁（地図の上） | 10.3 ms | 12.8 ms | 0 回 | 31 KB | 6.2 ms |
| 手記の用語の頁をスクロールしている間 | 9.8 ms | 11.6 ms | 0 回 | 74 KB | 5.7 ms |
| 戦闘の手番待ち（手札 6 枚） | 3.9 ms | 5.6 ms | 0 回 | 12 KB | 0.9 ms |
| 戦闘の手札 6 枚をホバーで往復 | 4.2 ms | 5.6 ms | 2 回 | 24 KB | 0.9 ms |
| 戦闘 3 ターン（13,052 フレーム） | 4.6 ms | 6.7 ms | 12 回 | 27 KB | 1.0 ms |
| 終わりの紙（地図の上、行ける部屋の光は無い） | 3.6 ms | 4.6 ms | 0 回 | 16 KB | 0.7 ms |
| 終わりの頁 | 3.7 ms | 5.1 ms | 0 回 | 88 KB | 0.6 ms |

「図形の作り直しの時間」は、Unity のマーカー `UIEvents.WillRenderCanvases` の値です。Canvas のまとめ直し（`Canvas.BuildBatch`）は、どの場面でも 0.03 ms 未満でした。第 3〜7 層は竜の領域です。第 1 層の 9.1 ms は、同じ日に #792 を直した直後に測った 7.1 ms より 2 ms 重く、差の元は調べていません。

**画面が切り替わるとき（止まる 1 フレーム）**

1 回目の Play（`r2-`）で、場面ごとに 1 回ずつ測った値です。

| 場面 | いちばん長い 1 フレーム | そのフレームのゴミ | 33 ms 超え |
| --- | --- | --- | --- |
| タイトルから探索の地図（つづきから） | 835 ms | 63.8 MB | 4 回 |
| 探索の地図から戦闘 | 572 ms | 30.4 MB | 14 回 |
| 所持カードを開く（初回） | 658 ms | 28.3 MB | 1 回 |
| 手記の用語の頁へ切り替える（初回） | 554 ms | 7.0 MB | 4 回 |
| 支度の卓を開く | 503 ms | 42.0 MB | 2 回 |
| 手記を開く（初回） | 356 ms | 10.8 MB | 1 回 |
| 終わりの紙から終わりの頁 | 268 ms | 28.8 MB | 1 回 |
| 支度の卓の頁送り（4 回） | 253 ms | 24.3 MB | 5 回 |
| 支度の卓から出立して探索の地図 | 199 ms | 36.9 MB | 1 回 |
| 終わりの頁から拠点 | 168 ms | 12.9 MB | 2 回 |
| 終わりの紙が出る | 106 ms | 4.4 MB | 1 回 |
| 戦闘の始まり（手記を閉じてから手札が配られるまで） | 102 ms | 8.8 MB | 1 回 |
| 部屋のカーソルの載せ替え（6 回） | 100 ms | 2.2 MB | 13 回 |
| 第 7 層で 1 歩あるく | 56 ms | 2.2 MB | 3 回 |

**初めて開くときと、2 回目に開くとき**

| 場面 | 初回 | 2 回目 | 初回のうち、文字の焼き込み |
| --- | --- | --- | --- |
| 所持カードを開く | 582〜685 ms | 151〜189 ms | 615 ms のうち 374 ms |
| 用語の頁へ切り替える | 420〜554 ms | 60〜64 ms | 420 ms のうち 336 ms |
| 手記を開く | 244〜356 ms | 63 ms | 244 ms のうち 169 ms |
| タイトルから探索の地図 | 385〜835 ms | 測っていない | 385 ms のうち 182 ms |

この表の値は、Play を入れ直した 4 回ぶんです。1 回目（`r2-`）と 2 回目（`r3-`）は CSV に残っています。3 回目と 4 回目は、`ProfilerRecorder` でマーカーを読んだ回で、CSV には残っていません。範囲の両端は、この 4 回のうちの最小と最大です。文字の焼き込みは、マーカー `TMP.TryAddCharacter` の値です。2 回目に開いたときは、どの場面でも 0 ms でした。`GC.Collect` は、測った場面ごとに 0〜25 ms でした。

**分かったこと**

- 続けて動いている場面は、どの画面も p95 が 16.7 ms に収まっています。いちばん重い探索の地図でも、1 フレーム 7〜11 ms です。
- 残っている引っかかりは、画面が切り替わる 1 フレームです。元は 2 つあります。初めて出る文字の焼き込み（初回だけ。表の 9）と、画面や一覧を丸ごと組み直す処理（開くたび。表の 16）です。
- 止まっている探索の地図の重さは、行ける部屋の箱の作り直しです。光の無い終わりの紙の場面は、同じ地図の上で 3.6 ms です。
- 止まっている画面のゴミは、1 フレーム 10〜88 KB で、目標の 1 KB に届いていません。
- 手記のスクロール・手札・戦闘中の演出には、続けての重さは出ていません。単発の引っかかりは残っています。手札のホバーの往復で 33 ms 超えが 2 回（最大 55 ms）、戦闘 3 ターンで 12 回（50 ms 超えは 6 回、最大 97 ms、ゴミは最大 8.1 MB）です。

**直す順番の見直し**

1. 初めて出る文字の焼き込み（Step 6 の文字の分、#795）。
2. 画面や一覧を丸ごと組み直す処理（表の 16、#1114。Step はまだ無い）。
3. 毎フレームのゴミ（Step 2、#791）。
4. 行ける部屋の箱の残り（Step 3 の続き。#792 は閉じている）。

Step 4（#793）と Step 5（#794）は、後ろに回します。手札・ホバー・スクロールは、続けての重さが出ておらず、残っているのは 100 ms 未満の単発の引っかかりだからです。

**測れていないこと**

- 効果音を作る処理（`AudioClip.Create`）、残響のつまみ、音の出力先の切り替え、色調の描画先の GPU の時間。
- 戦闘に入るときと支度の卓を開くときの 2 回目。初回と毎回の内訳が分かっていません。
- 敵 3 体の戦闘。
- 寄生の領域と亡霊の領域の第 3〜7 層。
- 第 2〜7 層の地図に入る最初の 1 フレーム。探索の状態を差し替えて入ったので、本来の降りる流れの組み立てが入っていません。
- 継承の間。同じ 1 人が潜り直す今の形では出ないので、代わりに拠点（降り口の前）を測りました。
- 瘴気 80 % 以上の層は、測る対象から外しました。瘴気が PR #988 で外れたためです。
- Step 0 の「Profiler で 1 回録る」は、`ProfilerRecorder` で `TMP.TryAddCharacter` と `GC.Collect` を読む形に代えました。Profiler の画面では録っていません。

### うまくできていて、触らないもの

- 透明度は `CanvasRenderer.SetAlpha` と `CanvasGroup` で変えていて、形は作り直していない。色味（tint）とフィルタも、作った頂点の色だけを塗り直している。
- 実行中にテクスチャを作らない作り（グラデーション・ハッチ・光は全部頂点）。CSS の解釈結果と `PathData` には貯めておく仕組み（キャッシュ）がある。
- 画面の層ごとに入れ子の Canvas があり、まとめ直しの範囲は層の中に収まっている。
- `FieldView` / `Status.PlaceAt` / `Omen.Place` / `HandMarks` は値が同じなら書かない。`Hud.Follow` はリストを使い回している。
- 時間はすべて `Time.unscaledDeltaTime` で、補間は積み上げた時刻から計算している。位置は 0.1 px 単位で、整数 px に丸めていない。

### 守ること

- **見た目は JS の試遊版が正**（`unity-port/TRIAL-PORT.md`）。直したあとも、動きの ms・ease・色・形は変えない。変えてよいのは「同じ絵をどう作るか」だけ。
- 規則（C# のコア）は触らない。
- 旧い画面（`View/Depiction` `View/Exploration`、`Battle.unity`）は対象にしない。

---

## 検討した代替案

| 案 | 採否 | 却下理由 | 復活条件 |
| --- | --- | --- | --- |
| A. 先に測り、重い順に「同じ絵を作り直さない」方向で直す | ✓ | — | — |
| B. Editor の設定だけで済ませる（Gizmos を切る、Game ビューを小さくする、VSync を入れる） | ✗（Step 1 の一部としてだけ使う） | 作り直しとゴミはビルドした版でも起きる。Editor の外でも重さが残る | 計測で、Editor の上乗せ分だけが重さの原因と分かったとき |
| C. 動きの更新を 30 Hz などに間引く | ✗ | 動きそのものがカクついて見え、滑らかにしたい目的に反する | 背景の塵のような、目で追わない飾りに限って、計測で重いと分かったとき |
| D. 描画を shader・パーティクル・Sprite に作り替える | ✗ | 試遊版の CSS をそのまま写す決まりから外れ、見た目の突き合わせができなくなる | 案 A をやり切っても、特定の演出が 1 フレームの予算を超えるとき |
| E. 戦闘の時計の 50 ms の上限を外す | 保留（Step 7） | JS の stage.js と同じ動きをする決まりがある。重さを直せば上限に当たるフレーム自体が減る | 案 A の後も 20 fps を切るフレームが残るとき |

---

## Scope (Touchable Paths)

- 触ってよい:
  - `unity-port/unity-project-kit/Assets/View/Trial/Kit/`（Graphics / Motion / Text / Masks / Input / Render / `UiNode.cs` / `Ui.cs`）
  - `unity-port/unity-project-kit/Assets/View/Trial/Async/`（`TrialClock.cs`）
  - `unity-port/unity-project-kit/Assets/View/Trial/Explore/`（`ExploreEdgeView.cs` `ExploreNodeView.cs` `ExploreBackdrop.cs`）
  - `unity-port/unity-project-kit/Assets/View/Trial/Battle/`（`Hand.cs` `Fx.cs` `BattleScene.cs`、`Flow/BattlePlayer.cs` の毎フレーム処理だけ）
  - `unity-port/unity-project-kit/Assets/View/Trial/Audio/`、`Audio/Synth/`
  - `unity-port/unity-project-kit/Assets/View/Trial/Boot/TrialBoot.cs`、`Meta/` の各画面の入口（文字の焼き込みを足すところだけ）
  - 新規: `T/Kit/Dev/FrameStats.cs`（計測の部品）
  - テスト: `unity-port/Trial.*.Tests/`
- 触らない:
  - `unity-port/BattleCore/` ほか規則のコア、`View/Depiction` `View/Exploration`
  - 動きの長さ・ease・色・形の数値（JS が正。`BattlePacing.cs` も触らない）
  - Unity リポのシーン・プレハブ・ProjectSettings（変えたいときは、こうだいさんに聞いてから）

---

## Steps

0. [x] **Step 0: 今の重さを測る（土台）。** 2026-11-29 に済み（部品は PR #1108、結果は上の「実測」）。Profiler の画面での録りは、`ProfilerRecorder` でマーカーを読む形に代えた。
   - `T/Kit/Dev/FrameStats.cs` を足す。`ProfilerRecorder` で、フレームの時間（Main Thread）・GC Allocated In Frame・Batches・SetPass を 1 フレームごとに貯め、画面ごとに平均 / p95 / p99 / 33 ms を超えた回数 / 1 フレームのゴミの平均を CSV に書く。Editor だけで動かす（`#if UNITY_EDITOR`）。
   - uloop で、タイトル → 継承の間 → 出立 → 探索（瘴気の薄い層と 80 % 以上の層）→ 戦闘 3 ターン → 手記のスクロール、の順に通して測る。Game ビューは 1920×1080 に固定する。
   - Profiler を 1 回だけ Deep Profile なしで録り、`TMP_FontAsset.TryAddCharacters` `AudioClip.Create` `Canvas.BuildBatch` `GC.Collect` の印が、引っかかったフレームと重なるかを見る。
   - 結果で上の表を並べ直し、計画書の「見つかった原因」に実測の列を足す。
1. [x] **Step 1: すぐ効いて危なくないもの。** 2026-12-03 に済み（#790、PR #1150）。4 点目の影絵の鍵は外した。瘴気の影絵が、瘴気を外した変更で `ExploreBackdrop.cs` から消えていたため。`UiNode` は、前に書いた値を覚える形ではなく、いまの値を読んで違う項目だけを書く形にした。
   - `T/Boot/TrialBoot.cs:109-110`: Editor では VSync が Game ビューの切り替え次第で効かないので、`Application.isEditor` のときは `targetFrameRate` も 60 にする（フレームの間隔が揃い、CPU を使い切らない）。
   - `T/Kit/Text/Label.cs:144`: `SetText` は、文字も組みの条件も同じなら何もせず戻る。
   - `T/Kit/UiNode.cs:222-254`: `Apply` と `Opacity` は、前に書いた値と同じ項目を書かない。
   - `T/Explore/ExploreBackdrop.cs:327`: 影絵の鍵を、文字列ではなく数値の組にする。強さと内側の縁は 1/64 刻みに丸めて比べる（見た目の差は 1 % 未満）。
2. [ ] **Step 2: 毎フレームのゴミを無くす。**
   - `T/Async/TrialClock.cs` `Step`: List を毎回作らず、持ち続けた 2 本を入れ替えて使う。補間のキーは作るときに配列にしておき、毎フレームのコピーをやめる。`_frameFns` は消す印を付けてまとめて詰める方式にする。
   - `T/Kit/Motion/ClockDriver.cs:77`、`T/Kit/Graphics/VectorGraphic.cs:268`、`T/Kit/Input/KeyStack.cs:275-277,394`、`T/Battle/Flow/BattlePlayer.cs` の `FollowFigures`、`T/Battle/Hud.cs:790`、`T/Explore/ExploreScene.cs:189`: 使い回しのリストにする。`KeyStack` はキーが押されているときだけ全キーを見る。
   - `T/Kit/Text/TextGlow.cs:104-137`: `GetComponent<CanvasGroup>()` を最初の 1 回だけにする。
   - 確かめ方: Step 0 の CSV で、止まっている画面の「1 フレームのゴミ」が 0 B に近いこと。
3. [x] **Step 3: 探索の無限アニメで形を作り直さない（重さの本命）。** 2026-11-29 に済み（道の点は #1103 で外し、光は #792 の PR #1111 で直した）。行ける部屋の箱の作り直しは、1 フレーム 2〜4 枚ぶん残っている。
   - `T/Kit/Graphics/PathGraphic.cs:103-112,284-321`: 線を平らにした結果を層ごとに貯め、`DashOffset` が変わったときは点線の切り分けだけをやり直す。
   - `T/Kit/Motion/CssAnimator.cs:411-415` → `T/Kit/Graphics/BoxGraphic.cs:70`: `SetShadows` は前と同じ影なら何もしない。`ocbg-explore-beckon` の影は、一番大きい形で 1 回だけ作った子の影に分け、動かすのは透明度と拡大だけにする。動きの曲線（2.4 s ease-in-out）は変えない。
   - 確かめ方: 探索で行ける部屋が 3 つ・光る道が 3 本のとき、フレームの時間が Step 0 より下がること。JS の参考画面（`$REF/shots/`）と並べて、光の広がり方が同じに見えること。
4. [ ] **Step 4: 色だけ変わる移り変わりと、文字の光。**
   - `T/Kit/Motion/Transitions.cs:447-458`: 背景色・枠の色だけが変わるときは、形を作り直さず頂点の色だけを塗り直す道を通す。
   - `T/Kit/Text/TextGlow.cs:139-214`、`CssAnimator.cs:416-424`: 光は一番強いときの形で 1 回だけ作り、動きは透明度で付ける。
5. [ ] **Step 5: 手札とスクロールの書き込みを減らす。**
   - `T/Battle/Hand.cs:511-543,1328-1378`: 札ごとに「前のフレームから動いたか」の印を持ち、動いていない札は `Paint` しない。
   - `T/Kit/Masks/FadeMask.cs:227-270`、`ScrollArea.cs:239`: 縁のぼかしが変わったときだけ作り直す。スクロール中は、縁にかかる行だけを作り直す。
   - `T/Kit/Text/Label.cs:186,214-239`: 1 回の `SetText` で TMP を組むのを 1 回にまとめる。`Ocb.Card.MeasureBox` の測った結果を (文字, 大きさ, 幅) で貯める。
6. [ ] **Step 6: 初めての文字と音の引っかかりを無くす。** 文字の分は 2026-12-03 に済み（#795、PR #1145）。画面の入口ではなく、前の画面が止まっている間に `TrialBoot` が 1 フレーム 24 組ずつ先に焼く形にした。音の分は #1117 に残る。
   - 文字: 各画面の入口（タイトル・継承の間・出立・探索・手記）で、その画面が出す文字を暗転の間に焼く。戦闘の `BattleScene.cs:414-415` と同じ `TrialFonts.Prewarm` を使う。1 フレームに焼く字数に上限を付け、何フレームかに分ける。
   - 音: `PresetRenderer` の作業用の配列をスレッドごとに使い回す。`SfxClipCache.Pump` は 1 フレームに 1〜2 個までにする。起動時に作る音は、最初の画面で使うものを先にし、残りは最初の画面が出てから作る。
   - 残響のつまみ（`SetReverb`）は、つまみを離してから 300 ms 後に 1 回だけ作り直す。
   - 環境音の部品（`AmbienceEngine`）は、出力先が変わったときは裏で作ってから差し替える。
7. [ ] **Step 7: 測り直して、残りを決める。**
   - Step 0 と同じ道順で測り、前後の表を計画書に足す。
   - まだ 20 fps を切るフレームがあれば、案 E（戦闘の時計の 50 ms 上限）と `GammaTarget` の描画先を 1920×1080 に固定する案を、こうだいさんに数字を添えて聞く。演出の部品の使い回し（表の 15）もここで要否を決める。

各 Step は 1 本の PR にする。Step 1 と Step 2 は小さいので並べて出せる。Step 3〜6 は Step 0 の結果で順番を入れ替えてよい。

---

## Files

| File | Operation | Notes |
| --- | --- | --- |
| `T/Kit/Dev/FrameStats.cs` | create (M) | Step 0。`ProfilerRecorder` でフレームの時間とゴミを CSV に書く。Editor だけ |
| `T/Boot/TrialBoot.cs` | edit (S) | Step 1。Editor ではフレームの上限を 60 にする |
| `T/Kit/Text/Label.cs` | edit (M) | Step 1 で同じ文字の早抜け、Step 5 で TMP の組みを 1 回に |
| `T/Kit/UiNode.cs` | edit (S) | Step 1。同じ値は書かない |
| `T/Explore/ExploreBackdrop.cs` | edit (S) | Step 1。影絵の鍵を数値にして丸める |
| `T/Async/TrialClock.cs` | edit (M) | Step 2。List の使い回し、補間のキーの配列化 |
| `T/Kit/Motion/ClockDriver.cs` | edit (S) | Step 2 |
| `T/Kit/Graphics/VectorGraphic.cs` | edit (S) | Step 2。`WatchScales` のリスト |
| `T/Kit/Input/KeyStack.cs` | edit (S) | Step 2 |
| `T/Battle/Flow/BattlePlayer.cs` | edit (S) | Step 2。`FollowFigures` の毎フレームのリストだけ |
| `T/Battle/Hud.cs` | edit (S) | Step 2。`:790` のリスト |
| `T/Explore/ExploreScene.cs` | edit (S) | Step 2。`:189` の `ToArray` |
| `T/Kit/Text/TextGlow.cs` | edit (M) | Step 2 で `GetComponent` の 1 回化、Step 4 で光を透明度で動かす |
| `T/Kit/Graphics/PathGraphic.cs` | edit (M) | Step 3。平らにした線を貯める |
| `T/Kit/Graphics/BoxGraphic.cs` | edit (S) | Step 3。同じ影なら何もしない |
| `T/Kit/Motion/CssAnimator.cs` | edit (M) | Step 3・4。影と光の動かし方 |
| `T/Explore/ExploreNodeView.cs` | edit (S) | Step 3。光る影を子に分ける |
| `T/Explore/ExploreEdgeView.cs` | edit (S) | Step 3（必要なら） |
| `T/Kit/Motion/Transitions.cs` | edit (M) | Step 4。色だけの移り変わり |
| `T/Battle/Hand.cs` | edit (M) | Step 5。動いていない札は書かない |
| `T/Kit/Masks/FadeMask.cs` / `T/Kit/Masks/ScrollArea.cs` | edit (M) | Step 5 |
| `T/Kit/Ds/Ocb.Card.cs` / `T/Kit/Text/TextMeasure.cs` | edit (S) | Step 5。測った結果を貯める |
| `T/Kit/Text/TrialFonts.cs` と各画面の入口（`T/Meta/*Scene.cs` `T/Explore/ExploreScene.cs` `T/Meta/JournalDrawer.cs`） | edit (M) | Step 6。文字の焼き込み |
| `T/Audio/Synth/PresetRenderer.cs` / `T/Audio/SfxClipCache.cs` / `T/Audio/TrialAudio.cs` / `T/Audio/AmbienceHost.cs` | edit (M) | Step 6 |
| `unity-port/Trial.Async.Tests/` `unity-port/Trial.Geometry.Tests/` ほか | edit | 各 Step の動きが変わらないことのテスト |
| `.claude/docs/vision/plans/2026-11-02-trial-frame-smoothness.md` | edit | Step 0・7 で実測の表を足す |

---

## Verification

- [ ] 各 Step で `dotnet test unity-port/UnityCorePort.slnx` が失敗 0、`npm run unity:check` が 0 errors。
- [ ] Step 0 と Step 7 の CSV を並べ、全画面で p95 のフレームの時間が 16.7 ms 以下になる（Editor、1920×1080、Deep Profile なし）。
- [ ] 止まっている画面（タイトル・探索で待っているとき・戦闘の手番待ち）で、1 フレームのゴミの平均が 1 KB 以下になる。
- [ ] 初めて入る画面で 33 ms を超えるフレームが 1 回以下になる（暗転の間を除く）。
- [ ] 見た目が変わっていない: 各 Step の前後で、同じ乱数の種・同じ時刻の画面を撮り、`$REF/shots/` の参考画面と並べて、`visual-inspect` で切り抜いて見比べる。動きの ms は既存のテスト（`BattlePlayerFlowTests` の長さの照合など）が守る。
- [ ] 外れ値の確認: 瘴気 80 % 以上の層、敵 3 体の戦闘、手札 6 枚を全部ホバーで動かすとき、手記を一番下まで速くスクロールするとき、でも p95 が 16.7 ms 以下。
- [ ] Editor で残響のつまみを動かし続けても、33 ms を超えるフレームが出ない。

---

## Worklog

### 2026-12-03 Step 1（#790、PR #1150）と Step 6 の文字の分（#795、PR #1145）

- **計測（Unity 6000.5.5f1 の Editor、1920×1080、`ProfilerRecorder` と `FrameStats`）**: 初めて開くフレームの `TMP.TryAddCharacter` は、所持カード 374 → 5.0〜5.2 ms、手記 169 → 0 ms、用語の頁 336 → 0 ms、タイトルから地図 182 → 7.9〜8.9 ms。先に焼くフレーム（60 fps、24 組、157 フレーム）は、焼く時間が平均 3.4 ms・最大 9.9 ms、フレームの時間は最大 26.5 ms。止まっている画面の平均（上限を外して測った）は、タイトル 2.34 → 2.16 ms、地図 7.32 → 6.76 ms、手記 6.98 → 6.72 ms、所持カード 7.39 → 7.39 ms、戦闘 2.50 → 2.21 ms。
- **残った止まり**: 止まるフレームそのものは残る（所持カード 218〜232 ms、地図に入るとき 187〜516 ms）。文字以外の分で、Step 2〜5 と #1114 が扱う。
- **スコープ逸脱**: #795 は、Issue の Scope の `unity-port/Trial.Script/**`（csproj だけのフォルダ）ではなく、csproj が読む `Assets/View/Trial/Script/` に純 C# を置いた。`unity-port/TRIAL-PORT.md` に「JS と変えた所」の箇条を足した。#790 は、比べ方を `Trial.Geometry` の `NodePose` に切り出してテストを付けた（メインの指示）。
- **AC 免除**: #790 の 4 点目（影絵の鍵）は、対象が無くなったので外した。#790 の「止まっている画面のフレーム時間が下がる」は、所持カードだけ変わらなかった。
- **途中で出た判断の行き先**: 先に焼く文字の漏れを固定するテスト・所持カードと地図に残る 5〜9 ms・コメントの直し 2 件は #1147。音の分は #1117。測り直しは #796。

### 2026-11-29 Step 0 の計測（#789、PR #1108 と PR #1113）

- **スコープ逸脱**: 特になし。製品のコードは、PR #1108 の計測の部品と、形を作り直した回数を数える 2 行だけ。Issue の Scope は「計画書の表（実測の列だけ）」だったが、表の下に実測の節・16 行目・Status・Step の済みの印も足した。
- **AC 免除**: 「全画面の CSV」のうち、継承の間は今の形では出ないので拠点（降り口の前）で代えた。瘴気 80 % 以上の層は、瘴気が PR #988 で外れているので対象から外した。Profiler の画面での録りは、`ProfilerRecorder` で `TMP.TryAddCharacter` と `GC.Collect` を読む形に代えた。測れていないものは「実測」の節に並べた。
- **途中で出た判断の行き先**: 一覧の組み直し（表の 16）は Issue #1114。文字の焼き込みの実測と足したい画面は #795 のコメント。直す順番の見直しは、報告書 `docs/reports/2026-11-29-trial-frame-measure.html` の判断カードでこうだいさんに聞いている。確かめる役の「表の 3 行目の行番号が今のコードに当たらない」は、実測の列に「今のコードには当たらない」と書いたので、行はそのままにした（破棄）。
