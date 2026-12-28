# ComfyUI のワークフローとコマンドの使い方

このフォルダには、手元の PC の ComfyUI で絵を作るためのワークフロー（モデル・指示文・設定をまとめた JSON）を置きます。
モデルの選び方と移行の進み具合は、`.claude/docs/vision/plans/2026-12-23-comfyui-migration.md` が元です。

## ワークフロー

| 名前 | 使う場面 | 元の絵 |
| --- | --- | --- |
| `enemy-zimage` | 敵の立ち絵を文から作る（Z-Image Turbo） | 要らない |
| `restyle-zimage` | 立ち絵を基準の絵柄に塗り直す（Z-Image Turbo） | 要る |
| `pose-klein4b` | 待機の絵から、攻撃などの別のポーズを作る（FLUX.2 klein 4B） | 要る |
| `enemy-animagine` | 前のセル塗りの絵を作り直す（Animagine XL 4.0） | 要らない |
| `repaint-animagine` | 塗った範囲だけを描き直す（Animagine XL 4.0） | 要る（描き直す所を透明にした PNG） |

## 基本の流れ

リポジトリの直下で打ちます。最後の `stop` は、自分で `start` したときだけ打ちます。

```bash
npm run comfy -- status
npm run comfy -- start
npm run comfy -- run restyle-zimage --image C:/path/to/idle.png --seeds 1-8
npm run comfy -- stop
```

`run` が終わると、結果のフォルダの場所が出ます。フォルダには、できた絵、使ったワークフロー、1 枚ごとの記録、並べて見る一覧（`sheet.png`）が入ります。一覧には、ゲームの中の大きさ（高さ 226 px）に縮めた段もあります。

## よく使う指定

| 指定 | 意味 |
| --- | --- |
| `--seeds 1-3,9` | 種を選ぶ。種が違うと別の絵になり、同じ種と同じ設定なら同じ絵になる |
| `--image <png>` | 元の絵を渡す。ほかの作業が使う `reference.png` は上書きしない |
| `--use-input` | ワークフローに書いてある入力の絵を、そのまま使う |
| `--denoise 0.75` | 塗り直しの強さ。小さいほど元の絵を残す |
| `--queue` | ほかの生成が動いていても、その後ろに並ぶ |

指示文を変えて試すときは、ワークフローの JSON を結果のフォルダなどに写し、`run` に写しのパスを渡します。このフォルダの 5 本は基準なので、試すために書き換えません。

## ほかの作業とぶつからないために

ComfyUI は 1 台だけで、複数の Claude Code が使います。

- `run` は、待ち行列が空でないときと、ほかの `run` が続いているときは始めません。`--queue` を付けると後ろに並びます。
- `start` は、ほかのセッションの `start` の途中なら起動しません。少し待ってから `status` を打ちます。`start` が途中で打ち切られたときは、ComfyUI だけが読み込みを続けていることがあります。`status` で動いていると分かるまで、`start` を打ち直しません。
- `stop` は、同じセッションの `start` で起動した ComfyUI だけを止めます。`start` が「自分が起動したものではない」と答えたら、`stop` を打ちません。
- `--force` を付けると、ほかのセッションが起動した ComfyUI も止めます。使っている人がいないと確かめたときだけ付けます。生成が残っているあいだは、`--force` でも止めません。
- `stop` が確かめてから実際に止まるまでの短いあいだに始まった `run` は、防げません。その `run` は失敗として記録されるので、打ち直します。
- `run` が強制終了で止まると、実行中の印が残ることがあります。次の `run` か `stop` が片付けます。「run の途中なので」と断られ続けるときは、文に出るファイルを消します。
- 1 枚の待ちの上限は 300 秒です。ほかの生成の後ろで待つ時間は数えません。

## 場所

| 中身 | 場所 | 変えるときの環境変数 |
| --- | --- | --- |
| ComfyUI の本体 | `C:\ai\ComfyUI` | `COMFY_WORKSPACE` |
| 結果のフォルダ | `~\comfyui-compare\runs` | `COMFY_RUNS_DIR` |
| 起動した人と実行中の印 | `~\comfyui-compare\state` | なし（全セッションで同じ場所を見るため） |
| ComfyUI が直に書く保存先 | `~\comfyui-compare\output` | `COMFY_OUTPUT_DIR` |

`COMFY_WORKSPACE` と `COMFY_OUTPUT_DIR` に `& | < > ^ % "` のどれかが入っていると、`start` は断ります。

モデルは、5 本の分がすべて `C:\ai\ComfyUI\models` の下にあります。足すときも、種類ごとのフォルダ（`diffusion_models` `checkpoints` `text_encoders` `vae` `background_removal`）に置きます。

Claude Code の接続部品（`comfy-mcp`）が別の場所の ComfyUI を探すときは、次を 1 回打ちます。

```powershell
comfy set-default C:\ai\ComfyUI
```
