# Plan: ComfyUI の操作を npm のコマンドにする

- **Status**: COMPLETED（コマンド 5 つを実装し、role-qa の 2 回目で合格）
- **Created**: 2026-12-28
- **Project**: original-card-battle
- **計画書**: `.claude/archive/2026-12-28-comfyui-commands.md`
- **土台**: PR #1152（`claude/project-thread-6jzeb1`）。この作業のブランチは `feat/main-comfy-commands` で、その上に積む

## Context

画像の生成を ComfyUI に移す計画（`2026-12-23-comfyui-migration.md`）が進んでいる。いまは起動の長いコマンドを手で打ち、生成の台本 `bench.py` と一覧の台本 `sheet.py` を、作業フォルダ（`stage3`〜`stage5`）ごとに写して使っている。台本は git に無く、どの設定でどの絵が出たかを追いにくい。

2026-12-28 にこうだいさんが「接続とコマンドまで」と決めた。Krita の手順が書かれた文書の書き換えは、竜兵が合格したあとに回す。

複数の Claude Code が同じ ComfyUI を使う。相手の生成に割り込むこと、相手の ComfyUI を止めること、`input\reference.png` を上書きすることを、コマンドの側で防ぐ。

## 検討した代替案

| 案 | 採否 | 却下理由 | 復活条件 |
| --- | --- | --- | --- |
| `scripts/comfy.mjs` に 5 つの操作を持たせ、一覧の画像だけ Python（Pillow）で作る | ✓ | — | — |
| `comfy-mcp` の道具だけで済ませる | ✗ | 種を変えた連続の生成、条件の記録、一覧作りが無い。端末からも打てない | 同じことが部品の側でできるようになったとき |
| `bench.py` と `sheet.py` をそのまま移す | ✗ | 置き場が決め打ちで、待ち行列を見ない。`/free` でほかの人のモデルも降ろす | なし |
| 一覧を HTML で作る | ✗ | Claude Code が見るたびに撮影が要る。PNG は、こうだいさんも Claude Code もそのまま開ける | 並べ替えや拡大が要るようになったとき |

## Scope (Touchable Paths)

- 触ってよい: `scripts/comfy.mjs`、`scripts/comfy-sheet.py`、`scripts/__tests__/comfy.test.mjs`、`package.json`（`scripts` の 1 行）、`.claude/docs/art_document/prompts/comfyui/README.md`（新規）、この計画書
- PC の設定: `comfy set-default C:\ai\ComfyUI`（済み。`comfy-mcp` が実在しないフォルダを見ていたため）
- 触らない: `prompts/comfyui/*.api.json`、`2026-12-23-comfyui-migration.md`、`C:\Users\user\comfyui-compare` の既存のファイル、`C:\ai\ComfyUI\input` の既存のファイル、Krita のフォルダ、Krita の手順が書かれた文書とスキル

## コマンドの仕様

`npm run comfy -- <操作>` で打つ。相手は `http://127.0.0.1:8188` だけで、変えられない。

| 操作 | すること | 断る条件（終了コード 1、使い方の誤りは 2） |
| --- | --- | --- |
| `status` | 動いているか、待ち行列の件数、空き VRAM、保存先、自分が起動したものかを出す。止まっていても終了コード 0 | なし |
| `start` | `comfy --skip-prompt --workspace=<WS> launch --background -- --listen 127.0.0.1 --port 8188 --disable-api-nodes --output-directory <OUT>` を打ち、応答するまで待つ。起動した PID とセッションを印のファイルに残す | 動いていれば何もせず、その旨を出して 0。場所に `& \| < > ^ % "` があれば 2 |
| `stop` | `comfy --json stop --port 8188` で止める | 待ち行列が空でない。`run` の途中（実行中の印がある）。印の PID と、8188 番で待ち受けている PID（`stop --port 8188 --dry-run` の `data.pid`）が違うか、起動したセッションが違う（この行だけ `--force` で通す） |
| `run <ワークフロー> --seeds 1-8` | 種ごとに 1 枚ずつ生成し、結果のフォルダに絵・使ったワークフロー・記録・一覧を残す | 動いていない。待ち行列が空でないか、ほかの `run` の途中（`--queue` を付けたら後ろに並ぶ）。画像を読むワークフローで `--image` も `--use-input` も無い |
| `sheet <結果のフォルダ>` | 一覧の PNG を作り直す | 記録が無い |

- `<ワークフロー>` は `prompts/comfyui/` の名前（`restyle-zimage`）か、`.json` のパス。元のファイルは書き換えない。
- `--seeds` は `3`、`1,4,7`、`1-8`、`1-3,9` を読む。重なりは 1 つにまとめる。合計 100 枚まで。
- `--image <png>` は、中身のハッシュを入れた名前（`ocb-<先頭 12 桁>.png`）で送り、`LoadImage` に差し込む。`reference.png` には触れない。`--use-input` は、いまの入力をそのまま使う。
- `--denoise <0〜1>` は `KSampler` の強さを変える。`KSampler` が無ければ断る。
- 種の欄は `seed` と `noise_seed`。ちょうど 1 か所でなければ断る。
- 結果のフォルダは `<RUNS>\<日時>-<ワークフロー名>`。中身は `workflow.api.json`（差し替えたあと）、`results.jsonl`（1 枚 1 行）、`images\`、`sheet.png`。絵は `/view` から取るので、だれが起動した ComfyUI でも同じ所に集まる。
- 1 枚が失敗したら、理由を記録して次の種へ進み、最後に終了コード 1 で終わる。1 枚の待ちの上限は 300 秒で、ほかの生成の後ろで待つ時間は数えない。
- 場所の既定は `<WS>` = `C:\ai\ComfyUI`、`<OUT>` = `~\comfyui-compare\output`、`<RUNS>` = `~\comfyui-compare\runs`。環境変数 `COMFY_WORKSPACE` `COMFY_OUTPUT_DIR` `COMFY_RUNS_DIR` で変えられる。印のファイル（`.server.json` と `.running-<PID>.json`）は `~\comfyui-compare\state` に固定し、環境変数では動かさない。
- 一覧は、透過の絵（ファイル名に `_cut`）があればそれを、無ければ `_raw` を使い、灰色（150, 150, 150）の上に、高さ 768 px の段と、ゲームの中の高さ 226 px の段を並べる。題は種と秒数。

## Steps

1. [x] `comfy-mcp` が `C:\ai\ComfyUI` を指すようにする
2. [x] `scripts/comfy.mjs`・`scripts/comfy-sheet.py`・テストを書き、`package.json` に `comfy` を足す
3. [x] 使い方の文書 `prompts/comfyui/README.md` を書く
4. [x] ComfyUI が空いている時間に、起動 → 生成 → 一覧 → 停止を実物で通す
5. [x] 別の目で確かめ（role-qa）、PR を出す

## Verification

- [x] `npm run issues:test` が exit 0（`scripts/__tests__/*.test.mjs` をまとめて回す）
- [x] `npm run build`・`npm run lint`・`npm run test:run` が exit 0
- [x] `git diff origin/claude/project-thread-6jzeb1 --stat` が Scope の中だけ（例外は `docs/SOURCES.md` の 1 行。理由は Worklog）
- [x] `run restyle-zimage --image <元の絵> --seeds 2` の絵が、同じ条件の既存の絵（`stage4` の種 2）と全画素で一致する
- [x] 待ち行列が空でないとき、`run` と `stop` が断る
- [x] 自分が起動していない ComfyUI に `stop` を打つと断る
- [x] 実行の前後で `C:\ai\ComfyUI\input\reference.png` のハッシュが変わらない
- [x] `comfy-mcp` の `server_info` で `workspace.path` が `C:\ai\ComfyUI`、`exists` が `true`

## Worklog

- 2026-12-28: `art_document/` に文書を足すと `docs/SOURCES.md` の行が要る決まり（`npm run sources -- --check`）に当たったので、Scope の外だが 1 行足した。
- 2026-12-28: `restyle-zimage`・種 2 を実物で作り直し、背景つきも透過も `stage4` の絵と全画素で一致した。`reference.png` のハッシュは変わらず、生成中の 2 本目の `run` と、ほかの人が起動した ComfyUI への `stop` は断った。
- 2026-12-28: `run` は 1 枚ずつ頼むので、種と種の間に `stop` が通る隙間があった。実行中を示す印（`.running-<PID>.json`）を足して塞ぐ。
- 2026-12-28: 番号を 8189 に変えた写しで、起動（約 40 秒）・起動した端末が終わったあとの残り方・停止を実物で確かめた。8188 番では、ほかの人が使っているので試していない。
- 2026-12-28: 1 回目の role-qa は不合格。印が PID しか持たず、ほかのセッションの `start` を自分のものと見なすこと、印の置き場が `COMFY_RUNS_DIR` で動くことの 2 件。持ち主を記録し、置き場を固定して直す。
- 2026-12-28: 直したあとの版で、持ち主が違う `stop` の拒否と自分の `stop`（8189 番の写し）、種 2 の全画素の一致（8188 番）を確かめた。2 回目の role-qa は合格。
- 見送り: `stop` が確かめてから止めるまでの短い隙間（README に記載）。1 枚が時間切れになったあと、残りの種はほかの人を待つ時間も 300 秒に数える。`start` が 180 秒で諦めたあとに、ComfyUI が印の無いまま立ち上がることがある。一覧作りの `python` は PATH から探す。どれも、起きたら直す。
- 2026-12-28: PR の別の目での確認で、2 つのセッションが続けて `start` を打つと両方が成功し、後の側が持ち主になると分かった。comfy-cli が、同じ番号の起動で共有するログから成功を読むため。起動中の印（`.starting-<PID>.json`）を足し、ほかの `start` の途中なら断るようにした。Krita が消えたので、README のモデルの場所も直した。
