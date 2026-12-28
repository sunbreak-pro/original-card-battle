# Plan: 1 つの指示から検証の通った PR まで進める流れを、ComfyUI で作る絵も含めて整える

- **Status**: IN PROGRESS（Step 1 と Step 2 は済み。次は Step 3 の絵の検査）
- **Created**: 2026-12-28
- **Task**: 一気通貫の流れを整える（着手のときに task-tracker へ登録する）
- **Project**: `C:/Users/user/orca/original-card-battle`
- **計画書**: `.claude/docs/vision/plans/2026-12-28-one-prompt-flow-with-comfyui.md`
- **もとの分析**: `docs/reports/2026-12-28-one-prompt-harness-analysis.html`（PR #1154）

## Context

### こうだいさんの決定（2026-12-28）

- 報告書で挙げた 5 つを、全部作ります。全体確認の 1 コマンド化、見た目の合格待ち、Unity の画面の撮影、`.claude/CLAUDE.md` の軽量化、push の禁止の抜けの直しです。
- `issue-workflow` の起動の前の質問は、なくしません。
- 絵を作る道具が Krita から ComfyUI に替わるので、計画から実装、検証までの流れもそれに合わせて見直します。

### 見直しで分かったこと（着手前の 2026-12-28 の時点）

いまの流れは「コードを書いて、テストを通す」作業だけを想定しています。絵の Issue には、次の 5 つが合いません。

1. **main の文書が、もう使えない道具を案内しています。** Krita は今日 PC から消えました。ComfyUI の手順は PR #1152（画像の生成を ComfyUI に移す、下書き）と PR #1155（`npm run comfy` のコマンド）にあり、まだ main に無いためです。いま絵の Issue を回すと、エージェントは Krita の手順を読みます。
2. **絵の作業は並列にできません。** ComfyUI は 1 台で、生成中は GPU のメモリを 8,151 MB のうち 7,717〜7,846 MB 使います（移行の計画書の実測）。今日 20 時 6 分の時点では、本体のメモリも約 5.9 GB 使っていました。`issue-workflow` は、空きメモリが 6 GB を切ると実装役を起動しません。
3. **途中に人の選択が入ります。** 候補からどれを採るかは、こうだいさんが決めます。いまの流れには、途中で選ぶ場所がありません。
4. **絵には「テストが通った」に当たる確認がありません。** 実際に、素材の台帳と実物がずれています。Unity の作業中のブランチ `feat/enemy-picture-sway` では、錆槍の竜兵の待機の絵の SHA-256 が `85bfb8a0…` ですが、台帳は Krita で作った前の絵の `e19dd486…` のままです。攻撃の絵 `chr_polearm_warped_act_sweep.png` には、台帳の行も `.meta` もありません。
5. **成果物が 2 つのリポジトリに分かれます。** 仕様カード・仕上げの値・ワークフローはこのリポジトリ、PNG・取り込み設定・台帳は Unity のリポジトリ `RPG-by-card` です。Unity のリポジトリの PR は、共通の hook が断るので、このリポジトリのチャットからは merge できません。

### 範囲の注意

- **背景と UI の試作は、別のセッションで進行中です。** 2026-12-28 の 20 時ごろに、こうだいさんが 2 本に分けて頼んだものです。この計画は試作の結果を受け取る側で、同じ絵を作りません。
- **UI の部品は、移行の計画書では ComfyUI の対象外です。** 一方で、枠とボタンの試作が動いています。この計画では、採用が決まるまで、UI は今までどおりコードと SVG と Claude Design で作るものとして扱います。採用が決まったら、下の「絵」の流れに載せます。

## 見直した流れ

### Issue を 3 つに分ける

分けるのは起動の前で、メインのチャットが決めて質問の表に載せます。迷ったら右の種類にします。

| | 見た目が変わらない | コードで見た目が変わる | 絵を作る |
| --- | --- | --- | --- |
| 例 | 規則、テスト、文書、道具 | 画面の作り替え、新しい部品、動き | 立ち絵、背景、カードの絵 |
| 作る場所 | `issue-workflow` の実装役（並列） | 同じ | メインのチャットが ComfyUI で 1 枚ずつ |
| 機械の確認 | 全体確認の 1 コマンド | 全体確認の 1 コマンド | 絵の検査と、作り直しての照合 |
| 人の判断 | なし | 画面を見て合格を出す | 候補を選ぶ。画面を見て合格を出す |
| PR | そのまま merge まで進める | `merge:hold` を付けて待つ | 2 つのリポジトリに 1 本ずつ。どちらも待つ |

文字の直しや数 px の位置の直しは、いまの決定どおり「見た目が変わらない」と同じに扱い、入れてから報告します。

### 1 つの指示のあとに起きること

1. **選ぶ。** メインが Issue を選び、3 つに分けます。見た目に関わる Issue には、はい・いいえで答えられる合格の問いを 3〜5 個書きます。
2. **絵の候補を先に作る。** 絵の Issue があれば、起動の前の質問より先に ComfyUI で候補を出します。今日の試作の実測は 1 枚 10〜24 秒なので、8 枚で 1 分半から 3 分ほどです。機械の検査で落ちた候補を外し、並べたページを作ります。
3. **質問する（こうだいさんの 1 回目）。** Issue の表、エージェントの数、合格の問い、絵の候補を、まとめて 1 回で聞きます。残すと決めた質問に候補選びを載せるので、止まる回数は増えません。選択式の質問は 1 回に 4 問までで、1 問は起動の確認に使うので、1 回に進める絵は 3 点までにします。
4. **実装する。** ComfyUI の生成が終わり、空きメモリが足りることを確かめてから、実装役を並列で動かします。絵は、選ばれた 1 枚をメインが仕上げます。
5. **確かめる。** コードは全体確認と `role-qa`、絵は検査と作り直しての照合を通します。
6. **PR にする。** 見た目が変わらない PR は、そのまま `merge-round` で入れます。残りには `merge:hold` を付けます。
7. **Unity で撮る。** 待っている PR を重ねた確認用のブランチを作り、Unity で画面を撮ります。絵と問いを並べた合格ページを Artifact で出します。
8. **合格を出す（こうだいさんの 2 回目）。** 合格した PR はラベルを外して `merge-round` で入れます。直しの一言が付いた PR は、直して 5 に戻ります。Unity のリポジトリの PR は、こうだいさんが merge します。

GPU とメモリを取り合うので、2 の生成、4 の並列の実装、7 の撮影は同時に動かしません。

### 絵の「検証が通った」の中身

| 確かめること | 方法 |
| --- | --- |
| 寸法、透過、足の位置、端での切れ | 新しい検査 `npm run art:check`。値は `asset-intake.md` の書き出しの節と背景の節から取る |
| 影絵の抜け、突起の太さ、体の明るさ | 既存の `silhouette.py` と、明るさの中央値の計算。足りないときは落とさず、数字を合格ページに出す |
| 同じ絵を作り直せるか | 新しい照合 `npm run art:verify`。記録したワークフロー・種・仕上げの値で作り直し、全画素を比べる |
| 台帳と実物が合うか | 台帳の行、SHA-256、`.meta`、作り方の写し、元の絵の場所を突き合わせる |
| 系統と持ち物が分かるか、絵として良いか | こうだいさんが合格ページで答える |

全画素の照合は、錆槍の竜兵の 2 枚と `restyle-zimage` の種 2 で一致した実績があります。Z-Image Turbo で ComfyUI の再起動をはさんだ一致は、まだ確かめていません。

## 検討した代替案

| 案 | 採否 | 却下理由 | 復活条件 |
| --- | --- | --- | --- |
| 共通の `issue-workflow` は変えず、このリポジトリの設定と道具を足す | ✓ | — | — |
| 共通の `issue-workflow` に、絵の段を足す | ✗ | 絵を作るのはこのリポジトリだけで、流れは claude-dotfiles だけが持つ決まりのため | ほかのプロジェクトでも絵の Issue を回すようになった |
| 実装役のエージェントに絵を作らせる | ✗ | ComfyUI は 1 台で、並列にしても待つだけのため。候補選びでも止まる | GPU が 2 枚になるか、クラウドで生成すると決めた |
| 候補選びを、起動の前の質問と別に聞く | ✗ | 止まる回数が 1 回増えるため | 候補を何度も出し直す Issue が続き、起動が遅れるようになった |
| 起動の前の質問をなくす | ✗ | こうだいさんが残すと決めた（2026-12-28） | こうだいさんが改めて決めた |
| 画面の絵を PR に直接貼る | ✗ | このリポジトリは公開で、絵の置き場の Unity のリポジトリは非公開のため。PR には合格ページの URL だけを書く | 公開してよいと、こうだいさんが決めた |
| GitHub Actions で全体確認を回す | ✗ | Unity のコンパイルの確認は、手元の Unity のビルドの記録が要るため | Unity の確認を外しても足りると決めた |

## Scope (Touchable Paths)

- 触ってよい:
  - `scripts/`（`local-ci.mjs`、`art-check.mjs` とそのテスト）、`package.json` の `scripts`
  - `unity-port/tools/`（撮影の道具）、`unity-port/TRIAL-PORT.md`
  - `.claude/issue-workflow.md`、`.claude/settings.json`、`.claude/CLAUDE.md`、`.claude/decisions/`
  - `.claude/skills/visual-production-pipeline/`
  - `.claude/docs/code-explanation/`（CLAUDE.md から移す Web 版の節）
  - `.claude/docs/art_document/asset-intake.md`、`style-guide.md`、`prompts/comfyui/README.md` の Krita が残っている行
- 触らない:
  - claude-dotfiles の共通のスキルと hook
  - `unity-port/` のゲームのコード、`src/`
  - 別のセッションが作っている背景・UI・ボスの試作と、`C:/Users/user/comfyui-compare/` の中身
  - ほかのセッションが起動した ComfyUI（止めない）
  - Unity のリポジトリの既存の PNG と台帳の行（ずれは、作業中のセッションへ伝えて直してもらう）

## Steps

PR は 5 本です。1 と 2 は、ComfyUI の PR を待たずに始められます。

0. [ ] 前提をそろえる
   - PR #1152 は main に入った（2026-12-28）。PR #1155 も、確認で出た 2 件を直してから入れた（`e7f2b2c5`）
   - PR #1078（戦闘の人型に立ち絵を出す）→ PR #1153（立ち絵を揺らす）の順を待つ。どちらも `.claude/CLAUDE.md` を変えるので、5 の前提になる
   - メインのチャットが PR ごとの Issue を作る。番号の無い PR は、`merge-round` が見送るため。見た目の合格の分は、既存の #1075（部品ごとに見て合格を決める流れを作る）を使う
1. [x] 全体確認と合格待ちを設定に入れる（承認が要る PR）
   - `scripts/local-ci.mjs` を作る。`.claude/issue-workflow.md` の「全体確認」の 8 つを順に打ち、終了コードの表を出す。失敗したら、最後の行に `FAILED: <名前>, <名前>` を出す（`merge-round` が読む形）
   - `unity-port/tools/check-unity-compile.mjs` を直す。Unity の最後のビルドに載っていて、もうどこにも無いファイルがあると、変更に関係なく落ちるため（着手してから分かった）
   - `package-lock.json` が前回と違うときだけ `npm ci` を打つ。`unity:check` は `.cs` か `.asmdef` が変わったときだけ打ち、終了コード 2 は「確かめられない」と表示して合格に数える
   - 変更が `.claude/history/`・`.claude/memory/`・`.claude/decisions/`・`docs/reports/` だけのときは、ビルドと `dotnet test` を省く。`.claude/docs/` は省かない。`EnemyPagesTests` が敵の設計書を読むため
   - `ciCommand` に `node scripts/local-ci.mjs` を入れ、「全体確認」の節はこのコマンドを指すだけにする。書き手の確認は残す
   - `.claude/issue-workflow.md` に Issue の 3 つの分け方を入れ、「PR の決まり」に `merge:hold` を付ける条件を足す
   - `.claude/CLAUDE.md` の、Web 版だけの確認を求めている文を、同じコマンドに直す
   - `.claude/settings.json` の `deny` に、`git -c * push *` の 12 の形を足す（life-editor の形に、`+` を付ける形と `-f` で始まる形を加えた）
   - `.claude/decisions/` に「見た目は、こうだいさんが見て合格を出してから入れる」を記録する
2. [x] Unity の画面を撮る道具を作る
   - `docs/reports/parts-catalog/capture.sh` をもとに `npm run unity:shots` を作る。撮る画面の名前を渡すと、`Trial.unity` を動かして 1920 × 1080 で撮る
   - 始める前に、Unity の接続、Play 中でないこと、Unity のリポジトリに未コミットの変更が無いことを確かめる。1 つでも外れたら、何も変えずに止まる
   - Unity のリポジトリでは `preview/<日付>` のブランチに同期して撮り、終わったら元のブランチに戻す。試遊版の保存フォルダは控えを取り、終わったら戻して一致を確かめる
   - 合格ページのひな形を作る。画面の絵、合格の問い、「合格」「直す」と一言の欄を、PR ごとに並べる
3. [ ] 絵の検査を作る（0 の #1152 と #1155 のあと）
   - 最初に、Z-Image Turbo で ComfyUI の再起動をはさんだ一致を 1 枚で確かめる。一致しなければ、照合の合格を「全画素の一致」から「差の上限」に変え、上限をこの計画書に書く
   - `npm run art:check` を作る。立ち絵と背景で、上の表の寸法から明るさまでを確かめる
   - `npm run art:check -- --ledger` を作る。台帳と実物を突き合わせる。いまの `feat/enemy-picture-sway` で、錆槍の竜兵の 2 件を見つけられることを最初の試験にする
   - `npm run art:verify -- <asset_id>` を作る。生成は `npm run comfy -- run … --queue` を通す。手で直した段がある絵は、その段の前後の絵のハッシュを作り方の写しに残し、そこから先だけを照合する
4. [ ] 絵の流れを文書に入れる（承認が要る PR。2 と 3 のあと）
   - `.claude/issue-workflow.md` に、候補を先に作ること、質問に候補を載せること、生成・並列の実装・撮影を同時に動かさないことを書く
   - `visual-production-pipeline` スキルの `character` と `background` の終わりを、`art:check` → `art:verify` → `unity:shots` → 合格ページにつなぐ
   - 背景のワークフローを `prompts/comfyui/` に足す。中身は、進行中の背景の試作で採用されたものを使う。1920 × 1088 で生成しているので、1080 への切り方も決める
   - 残っている Krita の案内を直す。`style-guide.md` の加筆の 2 か所、`asset-intake.md` の背景の原本、`tools-and-prerequisites.md`、`prompts/comfyui/README.md` の 2 か所。PR #1152 の確認で、`style-guide.md` の 32 行と `visual-production-pipeline` の `workflows/survey.js` の 113 行も見つかった
   - 光の設定（`relight.py`）を、`matte_paint.py` と同じく姿勢ごとに分ける。いまの値は待機専用で、倒れや被弾に使うとエラーで止まる
   - `style-guide.md` §6 の「同じモデルで描き直す」に使う Z-Image のワークフローを足す。いまは予備のモデルの分しか無い
   - Krita の手順を前提にした #82（Krita AI の制作手順を実測する）を閉じ、#81・#85・#1070 に ComfyUI で作る旨をコメントする
5. [ ] `.claude/CLAUDE.md` を軽くする（1 と、0 の #1078・#1153 のあと）
   - 試遊版の Unity 版の段落と、戦闘描写の段落を `unity-port/` の文書へ移し、CLAUDE.md には行き先だけを残す。この 2 行がいちばん長い
   - 凍結した Web 版の節（React の書き方、Context の並び、戦闘の hook の組み立て）を `.claude/docs/code-explanation/` へ移し、行き先だけを残す
   - 日付と「いつ誰が決めたか」を、`.claude/decisions/` へのリンクに置き換える。消す前に、移した先に同じ中身があることを 1 件ずつ確かめる
6. [ ] 1 つの指示で通しの試験をする
   - 3 つの種類から 1 件ずつ、合わせて 3 件を選ぶ。絵は #89（戦闘の背景を作る）の 1 層を候補にする
   - 指示は「現在のIssueを計画を立ててから実装してみて」だけにする
   - 止まった場所、待った時間、直した回数をこの計画書の Worklog に書く

## Files

| File | Operation | Notes |
| --- | --- | --- |
| `scripts/local-ci.mjs`、`scripts/__tests__/local-ci.test.mjs` | create | 全体確認。省く条件と `FAILED:` の行をテストする（L） |
| `.claude/issue-workflow.md` | edit | `ciCommand`、3 つの分け方、`merge:hold`、絵の流れ（M、承認が要る） |
| `.claude/settings.json` | edit | `deny` に 12 行（S、承認が要る） |
| `.claude/decisions/2026-12-28-see-visual-work-before-merge.md` | create | 見た目の合格の決定（S） |
| `.claude/decisions/2026-12-28-three-kinds-of-issues.md` | create | Issue の 3 つの分け方と、絵の検証の決定（S） |
| `unity-port/tools/unity-shots.mjs` とテスト | create | 撮影の道具（L） |
| `docs/reports/parts-catalog/README.md` | edit | 新しい道具を指す（S） |
| `scripts/art-check.mjs`、`scripts/__tests__/art-check.test.mjs` | create | 絵の検査、台帳の突き合わせ、照合の入口（L） |
| `.claude/skills/visual-production-pipeline/SKILL.md` と `references/tools-and-prerequisites.md` | edit | 終わりの段と、残った Krita の案内（M） |
| `.claude/skills/visual-production-pipeline/templates/acceptance-page.html` | create | 合格ページのひな形（M） |
| `.claude/docs/art_document/style-guide.md`、`asset-intake.md`、`prompts/comfyui/README.md` | edit | 残った Krita の案内（S） |
| `.claude/docs/art_document/prompts/comfyui/backdrop-zimage.api.json` | create | 背景のワークフロー（S） |
| `.claude/CLAUDE.md`、`unity-port/TRIAL-PORT.md`、`.claude/docs/code-explanation/` | edit | 段落の移動（L） |
| `package.json` | edit | `ci:local`、`unity:shots`、`art:check`、`art:verify`（S） |

## Verification

全体確認（Step 1）

- [x] main で `node scripts/local-ci.mjs` が exit 0 になり、7 つか 8 つの終了コードが表に出る
- [ ] わざとテストを 1 件落とすと、exit 1 と `FAILED: dotnet test` が出る
- [x] `docs/reports/` だけの変更では `dotnet test` を省き、敵の設計書の変更では省かない
- [x] 次の `merge-round` の回の記録に `verifiedTree` が入る（以前は 53 回すべてで空だった）
- [ ] `merge:hold` を付けた PR が、`merge-round` の事前確認で見送りになる
- [ ] 足した `deny` の形を、設定の照合だけで確かめる。main への実際の push は試さない

撮影（Step 2）

- [x] 戦闘・地図・支度の卓の 3 枚が 1920 × 1080 で撮れる
- [x] 撮影のあと、Unity のリポジトリのブランチと `git status`、保存フォルダが始める前と同じになる
- [x] Unity が閉じているときと、未コミットの変更があるときは、何も変えずに止まる

絵（Step 3 と 4）

- [ ] 台帳の検査が、ハッシュの違い 1 件と、行と `.meta` の無い絵 1 件を見つける
- [ ] 錆槍の竜兵の待機の絵で、`art:verify` が一致になる
- [ ] 端で切れた絵、背景が残った絵、寸法の違う背景を、`art:check` が落とす
- [ ] ほかの生成が並んでいるときは、後ろに並び、ほかのセッションの ComfyUI を止めない
- [ ] `git grep -i krita` に残るのが、過去の記録と、移行の経緯の説明だけになる

CLAUDE.md（Step 5）

- [ ] 37,457 バイトから 20,000 バイト以下になる
- [ ] 決定の記録へのリンクを除いて、日付が 0 か所になる
- [ ] `npm run sources -- --check` と `npm run md:tables -- --check` が exit 0

通しの試験（Step 6）

- [ ] こうだいさんを待つ場所が、起動の前の質問と合格ページの 2 回だけになる
- [ ] 見た目が変わらない 1 件が、全体確認の記録つきで main に入る
- [ ] 残りの 2 件が、合格の前に main に入らない
- [ ] 絵の 1 件で、2 つのリポジトリの PR が互いの URL を持ち、台帳の検査が通る

## 分かっている弱点

- **全体確認で、merge の回が延びます。** main での実測は 7 つで約 6 分半でした。まとめて確かめて赤が出ると 1 本ずつ回し直すので、3 本なら最大 5 回、約 33 分になります。`merge-round` は背景で動かします。
- **撮影のあいだ、こうだいさんは Unity を使えません。** 使っていれば撮影を見送り、PR は待たせたままにします。
- **Unity と ComfyUI を同時に動かしたときのメモリは測っていません。** 測るまでは同時に動かしません。
- **候補が 1 枚も検査を通らないことがあります。** 移行の試しでは、待機の絵 8 枚のうち、問題の無いものは 1 枚でした。その Issue は今回の起動から外し、残りだけで進めます。

## こうだいさんに決めてもらったこと

- **PR #1152 を、竜兵の Unity での確認を待たずに main へ入れてよいか。** 入れてよい（2026-12-28）。竜兵の絵は、こうだいさんが自分で確かめて合格にしました。
- **Step 1 と Step 2 を始めてよいか。** 始めます（2026-12-28）。

## Worklog

- 2026-12-28: PR #1152 を main に入れた（`5164a5d9`、戻る地点は `600671e8`）。別の目での確認で出た後回しの 3 件は、Step 4 に足した。
- 2026-12-28: `node scripts/local-ci.mjs --all` を main と同じ C# で回した。9 段で約 7 分 27 秒、うち `dotnet test` が 350 秒だった。`unity:check` だけが落ち、原因は変更ではなく、確認の道具の側にあった。直したあとは exit 0。
- 2026-12-28: Step 1 の PR #1160 を main に入れた（`744331c6`、戻る地点は `5164a5d9`）。直した commit での全体確認は 8 段で約 4 分半、すべて exit 0。別の目での確認で、合格の問いが PR を開く役に届かない穴が見つかり、実装役の `notes` で運ぶ形にした。
- 2026-12-28: Step 2 の実機の試しは、Unity のライセンスのオフライン期限切れで止まった。Unity Hub へのログインは、こうだいさんの作業。
- 2026-12-28: こうだいさんのログインで Unity が開くようになり、Step 2 の道具を実機で試した。タイトルの 1 枚が約 1 分半、拠点・支度の卓・地図・戦闘の 4 枚が約 2 分 40 秒で撮れた。リポジトリと保存フォルダは、始める前と一致した。
