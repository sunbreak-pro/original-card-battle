# Plan: 画像の生成を Krita から ComfyUI に移す（要件と移行の手順）

- **Status**: IN PROGRESS（段階 5 まで済み。残りは Unity の画面での確認）
- **Created**: 2026-12-23
- **決定の記録**: `.claude/decisions/2026-12-23-comfyui-image-generation.md`
- **ワークフロー**: `.claude/docs/art_document/prompts/comfyui/`（5 本）

## 1. 結論

- **移せます。** Krita のプラグインは裏で ComfyUI を動かしているので、いまのモデル（Animagine XL 4.0 opt、FLUX.2 klein 4B）はそのまま使えます。落とし直しも要りません。
- **変わるのは操作する人です。** これまでは、こうだいさんが Krita で生成していました。これからは、PC の上の Claude Code が公式の接続部品（`comfy-mcp`）で ComfyUI を動かし、こうだいさんは候補から選びます。
- **絵柄は、Z-Image Turbo の種 1 を塗り直した案 2「緑の鱗と革ベルト」を基準にします**（2026-12-28 こうだいさん決定。2026-12-27 の「今のセル塗りのまま」を改めた）。`restyle-zimage` の指示文、強さ 0.75、種 2 で出た絵です。つやは「塗り・強」の仕上げで消します。決まりは `style-guide.md` §13 に入れました。上級の竜兵 2 体は旧い絵柄なので、そろえるなら塗り直しが要ります。

## 2. 要件

### 2.1 範囲

| 対象 | 移した後 |
| --- | --- |
| 敵と主人公の立ち絵、ポーズの差分 | ComfyUI |
| 背景、カードの絵 | ComfyUI（大きさと指示文だけ替え、背景抜きを外す。ワークフローは立ち絵が合格した後に作る） |
| 一部の描き直し、背景抜き | ComfyUI |
| 大型の敵の拡大 | ComfyUI（後回し。最初の 1 体には要らない） |
| 手での加筆、パーツ分け | 使う道具はまだ決めていません。Krita は 2026-12-28 に本体ごと消しました（→ §6） |
| UI の部品、アイコン、演出 | 対象外（今までどおりコードと SVG で作る） |

### 2.2 満たすこと

| # | 要件 | 合格の条件 |
| --- | --- | --- |
| R1 | 手元の PC だけで、0 円で動く | 有料の外部モデルを呼ぶノードを使わない。`validate_workflow` の `spends_credits` が `false` |
| R2 | 8 GB の VRAM で止まらない | 640 × 1536 を続けて 8 枚生成して、メモリ不足で落ちない |
| R3 | 待てる速さで出る | 1 枚 60 秒以内（2 枚目以降）。Krita での実測は約 20 秒 |
| R4 | 同じ条件で作り直せる | PNG に残った条件から、同じ種で同じ絵が出る |
| R5 | ゲームにそのまま入る | 640 × 1536、左向き、透過 PNG。`style-guide.md` §17 の影絵の関門を通る |
| R6 | 売るゲームに使える | 使う重みのライセンスを一次資料で確かめ、`asset-intake.md` §7.2 のモデルの表に書いてある |
| R7 | 差分が同じキャラクターに見える | 待機の絵から攻撃の絵を作り、こうだいさんが同じ敵だと認める |
| R8 | 安全に動く | `127.0.0.1` だけで待ち受ける。追加のノード（custom node）を入れない |

### 2.3 前提にした PC

Windows、RTX 5060 Ti（VRAM 8 GB）、Ryzen 7 5700X、RAM 32 GB です（`tools-and-prerequisites.md` §3、2026-09-14 の実測）。変わっていたら、モデルの選び方を見直します。

## 3. 道具

| 役割 | 使うもの | 補足 |
| --- | --- | --- |
| 生成の本体 | ComfyUI（検査は 0.50.0 の開発版、PC は安定版 0.49.3） | 公式の `comfy-cli` で入れる |
| Claude Code との接続 | 公式の `comfy-mcp` 0.13.0（ベータ版） | 生成・確認・取り出しを Claude が行える。道具として動かすだけなので、AGPL はゲームの配布に影響しない見込み |
| 背景抜き | ComfyUI に入っている BiRefNet（**v1**、MIT） | v2 のほうが精密だが、配布元の札が `dinov3-license` で条項を確かめていないので使わない |

**ComfyUI-Manager は入れません。** 3.38 より前の版に、認証なしで外からコードを動かせる欠陥がありました。今回の 5 本は標準のノードだけで組んであるので、Manager も追加のノードも要りません。

## 4. モデル

| モデル | ライセンス | 向き | 手元の PC | 扱い |
| --- | --- | --- | --- | --- |
| Animagine XL 4.0 opt | CreativeML Open RAIL++-M | アニメ調。線とセル塗り | ある | 比べる |
| FLUX.2 klein 4B（fp8） | Apache-2.0 | 文での指示、元の絵を見せての差分 | 本体と VAE はある。文を読むモデルは落とす | 比べる。差分の第一候補 |
| Z-Image Turbo（int8） | Apache-2.0 | 文での指示。配布元の見本は写真調が中心 | 無い（6.2 GB） | 比べる |
| FLUX 3 Image Klein（int8） | FLUX Kommunity License | 8 GB で動くと公式が書いている、最も新しい候補 | 無い | **保留** |

FLUX 3 を保留にする理由は、条件が重いためです。年間売上 500 万ドル未満なら絵を売り物に使えますが、内容のフィルターと AI 生成の表示が義務になり、追加学習は非商用に限られます。上の 3 つで画質が足りないときに、こうだいさんが条件を見て決めます。

**絵柄とモデルは、同じ敵を 3 つのモデルで描き比べて決めました**（結果は §5 の段階 2。2026-12-28 に、生成は Z-Image Turbo に決まった）。題材は錆槍の竜兵です。すでに採用した絵があり、見比べられるためでした。どのモデルが厚塗りに強いかは、資料だけでは決められませんでした。

FLUX.2 klein 4B は、公式の計測で 8.4 GB の VRAM を使います（RTX 5090）。8 GB では一部をメインメモリに逃がすので、遅くなる見込みです。

## 5. 移行の手順

### 段階 0: 準備（この PR）

- [x] 要件、道具、モデルの候補を決める
- [x] ワークフロー 5 本を作り、ComfyUI 0.50.0 と `comfy-mcp` の検査に通す

検査で確かめたのは、ノードのつなぎ方と設定値だけです。**絵はまだ 1 枚も出していません。**

### 段階 1: PC に入れる（ダウンロードの待ちを除いて約 30 分の見込み）

2026-12-26 までに導入済みです。comfy-mcp は original-card-battle だけの範囲（local）で登録し、worktree からも接続できました。PC の Claude Code に、「この計画書の段階 1 を進めて」と頼めば足ります。手で打つなら、PowerShell で次のとおりです。

```powershell
uv tool install comfy-cli
uv tool install comfy-mcp
comfy --skip-prompt --workspace=C:\ai\ComfyUI install --nvidia --version latest --skip-manager
```

**次の段落は、当時の手順です。** 2026-12-28 に Krita を消したので、いまは `extra_model_paths.yaml` を使いません。モデルは全部 `C:\ai\ComfyUI\models` にあります（段階 5）。

Krita のプラグインが落としたモデルを、そのまま読ませます。`%APPDATA%\krita\ai_diffusion\ComfyUI\ComfyUI\extra_model_paths.yaml` にある `krita-managed` の節を、`C:\ai\ComfyUI\extra_model_paths.yaml` に写します。`base_path` は絶対パスに直します（相対のままでは読めませんでした）。ファイルが見つからなければ、`ai_diffusion\ComfyUI` の中を探します。

足りないモデルは 4 つです。ComfyUI を一から入れ直すときは、段階 5 に書いた 3 つも要ります。Krita のプラグインが落としていたもので、配布元の記録は `tools-and-prerequisites.md` §13 と、この文書の §8 にあります。

| ファイル | 置き場（`models\` の下） | 配布元 | 大きさ |
| --- | --- | --- | --- |
| `qwen_3_4b_fp8_mixed.safetensors` | `text_encoders` | [Comfy-Org/Z-Image-Turbo](https://huggingface.co/Comfy-Org/Z-Image-Turbo/tree/main/split_files/text_encoders) | 5.63 GB |
| `z_image_turbo_int8_convrot.safetensors` | `diffusion_models` | [Comfy-Org/Z-Image-Turbo](https://huggingface.co/Comfy-Org/Z-Image-Turbo/tree/main/split_files/diffusion_models) | 6.2 GB |
| `ae.safetensors` | `vae` | [Comfy-Org/Z-Image-Turbo](https://huggingface.co/Comfy-Org/Z-Image-Turbo/tree/main/split_files/vae) | 未確認 |
| `birefnet.safetensors` | `background_removal` | [Comfy-Org/BiRefNet](https://huggingface.co/Comfy-Org/BiRefNet/tree/main/background_removal) | 未確認 |

起動して、Claude Code につなぎます。

```powershell
comfy --workspace=C:\ai\ComfyUI launch --background -- --listen 127.0.0.1 --port 8188 --disable-api-nodes --output-directory C:\Users\user\comfyui-compare\output
claude mcp add comfy-mcp -s local -- comfy-mcp
```

画面は `http://127.0.0.1:8188` で開き、終わるときは `comfy --workspace=C:\ai\ComfyUI stop` を打ちます。ワークフローの写しは `C:\Users\user\comfyui-compare\workflows-latest` にあります（自動では更新されません）。

Claude Code を開き直して `/mcp` と打ち、`comfy-mcp` が connected と出れば完了です。

### 段階 2: 描き比べる

1. `enemy-animagine` `enemy-klein4b` `enemy-zimage` を、種を変えて 8 枚ずつ生成する（Claude）
2. 高さ 226 px に縮めた姿も並べた一覧を作る（Claude）
3. 絵柄とモデルを選ぶ（こうだいさん）
4. 速さと VRAM を測り、R1〜R6 と R8 を確かめる（Claude）

#### 結果（2026-12-26、錆槍の竜兵、各 8 枚）

| モデル | 初回 | 2 枚目以降の平均 | VRAM の最大（PC 全体） | 目視の所見 |
| --- | --- | --- | --- | --- |
| Animagine XL 4.0 opt | 46.2 秒 | 15.8 秒 | 7,717 MB | 迫力は採用済みの絵に最も近い。黒いベタが多い。4 枚が右向き、2 枚は槍が切れ、2 枚は背景抜きの残りあり |
| FLUX.2 klein 4B | 26.0 秒 | 6.8 秒 | 7,832 MB | 8 枚とも左向きの全身。細い輪郭線が残り、怖さは弱い。3 枚は尻尾の先が切れた |
| Z-Image Turbo | 24.4 秒 | 11.7 秒 | 7,846 MB | 線なしに最も忠実。塗りが平たく、226 px では体の中の形がつぶれる |

- **どのモデルも、今の指示文では輪郭線のない厚塗りに届いていません。** この結果を見て、こうだいさんが今のセル塗りを続けると決めました。翌 28 日に Z-Image Turbo へ改めたので、`enemy-zimage` を戻し、種 1 を塗り直す `restyle-zimage` を足しました。
- R2 と R3 は合格です。試し描きを含む 27 枚で、一度も落ちませんでした。
- R4 は一部だけ確かめました。種 1 をモデルの読み込みからやり直すと、3 モデルとも全画素が一致しました。ComfyUI を再起動した後の一致は未確認です。
- 計測の開始時にゲームなどが動いていたので、時間は少しずれている可能性があります。

### 段階 3: 1 体を通す

1. `enemy-animagine` を、採用済みの錆槍の竜兵と同じ指示文・種（2367636945）で生成し、Krita で作った絵と比べる。違っていても不合格にはしない。種 1〜8 も出し、セル塗りで候補が作れることを確かめる
2. 採用済みの待機の絵を灰色の背景に重ねて ComfyUI の `input\reference.png` に置き、`pose-klein4b` で払い斬りの絵を種 1〜8 で作る。同じ敵に見えるかは、こうだいさんが判定する（R7）
3. `repaint-animagine` で手の描き直しを試し、塗っていない所が変わらないことを確かめる
4. ComfyUI を再起動して、同じ種で同じ絵が出ることを確かめる（R4）
5. 選んだ絵を Unity へ入れて見る

#### 途中の結果（2026-12-27、セル塗りと Animagine での試し）

- **待機**: 採用時と同じ種で、Krita の絵とほぼ同じ姿が出ました。種 1〜8 のうち、向き・切れ・背景抜きのどれにも問題が無いのは 1 枚です。候補は多めに出す必要があります。
- **ポーズの差分**: 姿勢を「変える」と先に書き、体の形を具体的に書いた文で、攻撃らしい構えになりました。最初の文では、待機とほぼ同じ構えのままでした。`pose-klein4b` は直した文に替えてあります。種 1 は刃先と背景抜き、種 4 は前の足に直す所があり、そのまま使える 1 枚はまだありません。
- **描き直し**: 塗った範囲から 8 px より外は、1 画素も変わりませんでした。境目に薄い色むらが残ります。
- **R4 は合格です。** ComfyUI を起動し直しても、待機・差分・描き直しの 3 本とも全画素が一致しました。
- **R7 は判定待ちです。** 差分が同じ敵に見えるかを、こうだいさんが見ます。
- 1 枚の時間は、2 枚目以降で待機 13.5 秒、差分 8.0 秒、描き直し 10.7 秒でした。30 枚で一度も落ちていません。

#### 光の抑え方（2026-12-28）

こうだいさんの「光が少し目立つ」という要望を受けた直しです。描き直しではつやが強くなるか、奥の足が薄く戻ったので、できた絵への後処理にしました。明るさは 0〜1 です。

- 0.44 より明るい所は、超えた分の 38% だけを残す
- 広く明るい面は最大 13%、影を足した所は最大 30% 暗くする。影はわずかに青へ寄せる
- 影の位置（腹、腕の下、あごの下、足の内側、布の折り目など）は、敵ごとに決め直す

処理は、スキルの `scripts/relight.py` に入れました。

#### 仕上げの結果（2026-12-28）

- **待機**: 案 2 の姿勢のまま、奥の足・尻尾の先・光・目と錆の色を直しました。案 2 との輪郭のずれは平均 1.2 px です。
- **攻撃**: 640 × 1536 の画面では 8 枚とも槍が崩れたので、`pose-klein4b` を 1344 × 1024 に広げました。8 枚から 3 枚の候補を選び、こうだいさんが「攻撃 1」に決めました。
- **攻撃の絵の幅は、今の決まりに収まりません。** 書き出しは 1664 × 1536 で、槍を含む幅は約 1,360 px です。高さ 226 px の画面では約 200 px になり、いちばん狭いマス（165 px）を超えます。`style-guide.md` §2 に攻撃の絵の例外を足しました。隣と重なってよいかは、Unity の画面で見て決めます。
- 残る欠点は、槍が片手持ちになること、左の籠手の内側の小さな破片、暗い背景で足と柄が沈みぎみなことです。

#### 塗りと関門の結果（2026-12-28）

- **塗り**: こうだいさんの「AI 特有のテカリがある」という感想を受け、つやを消して筆の面にまとめる処理を足しました。3 段階から「塗り・強」に決まりました。輪郭は 1 画素も変わりません。
- **作り直し**: 整えたスクリプトで 2 枚を作り直し、どちらも全画素が一致しました。
- **影絵の関門**: 結果は `briefs/polearm_warped.md` §4.0 にあります。奥の角の細さは不合格の見込みです。
- **明るさ**: 体の L\* の中央値は待機 28.7、攻撃 25.8 で、暗い 7 層の基準 35 に届きません。中くらいの明るさだけを上げた版は 36.5 と 35.7 でした。
- **差し色**: こうだいさんが、布・鱗の縁・頭に青緑の差し色を足すと決めました。処理は `scripts/accent.py` です。輪郭と体の明るさは変わりません。

#### 要件の判定（2026-12-28）

| # | 判定 |
| --- | --- |
| R1・R2・R3・R6・R8 | 合格 |
| R4 | 合格。ただし Z-Image Turbo は、ComfyUI の再起動をはさんだ一致を確かめていません |
| R5 | 一部。向き・透過・待機の寸法は合格。影絵の関門は条件 1・2 が人の判定待ちで、条件 4 は不合格の見込みです。Unity の画面も確認待ちです |
| R7 | 合格。こうだいさんが攻撃 1 を選びました |

### 段階 4: 決まりを切り替える（2026-12-28 に実施）

R5 の一部を残したまま、こうだいさんの絵柄の決定に合わせて次を書き換えました。

| 直すもの | 直す中身 |
| --- | --- |
| `art_document/style-guide.md` | §1〜§4・§6〜§8 の Krita の操作と設定。絵柄（§13）と影絵の関門（§17） |
| `art_document/asset-intake.md` | §1.1 と §7。生成条件の元を `.kra` から PNG とワークフローに変える |
| `art_document/asset-ledger.template.csv`、スキルの `templates/asset-ledger.csv` | 道具の名前 |
| `art_document/card-art-policy.md`、`briefs/` の 4 本 | 制作の手順を指す所 |
| `visual-production-pipeline` スキルの `SKILL.md`、`tools-and-prerequisites.md`、`workflows/survey.js` | 主な道筋、導入、モデルの棚卸し |

`docs/reports/`、`history/`、`handover/` は当時の記録なので直しません。

### 段階 5: Krita を片づける（2026-12-28 に実施）

PC の容量を空けるため、こうだいさんが、プラグインだけでなく Krita 本体も消すと決めました。

- ComfyUI が Krita のフォルダから読んでいた 3 つのモデル（`animagine-xl-4.0-opt.safetensors`、`flux-2-klein-4b-fp8.safetensors`、`flux2-vae.safetensors`）を `C:\ai\ComfyUI\models` に写し、SHA-256 が元と一致することを確かめてから、Krita のフォルダを消しました。
- `C:\ai\ComfyUI\extra_model_paths.yaml` は、Krita のフォルダだけを指していたので外しました。控えは、同じフォルダの `extra_model_paths.yaml.before-krita-removal-20261228` です。
- 消したあとに新しく起動した ComfyUI で、`enemy-zimage`・`enemy-animagine`・`pose-klein4b` が 1 枚ずつ画像を出しました。

### 戻し方

段階 4 の PR を取り消すと、文書は旧い手順に戻ります。段階 5 で Krita を消したので、旧い手順で生成するには、Krita とプラグインの入れ直しと、モデルの落とし直しも要ります。

## 6. 置いた仮定

- 「全面的に」は AI での生成を指すと読みました。手での加筆には Krita を残すつもりでしたが、2026-12-28 に、こうだいさんが本体も消すと決めました。ComfyUI には、筆で描き足す機能がほとんどありません。加筆は、著作権で守られる部分を作る工程でもあります（`style-guide.md` §6）。加筆が要るときは、Krita を入れ直すか、別のソフトを選びます。
- 1 枚 60 秒以内という条件は、Claude が置いた値です。

## 7. main のチャットへの申し送り

- #82（Krita の手順の実測）は、段階 2〜3 の実測に置き換わります。
- #85 と #89 の残りの絵は、段階 2 の後に作ると作り直しを避けられます。
- open の PR #1060 は Krita の指示文の報告書です。入れるか閉じるかを決め直します。

## 8. 出典（2026-12-23 に確認）

- [Comfy MCP の公式文書](https://docs.comfy.org/agent-tools/mcp)、[comfy-mcp（PyPI）](https://pypi.org/project/comfy-mcp/)
- [FLUX.2 klein の公式手順](https://docs.comfy.org/tutorials/flux/flux-2-klein.md)、[モデルカード](https://huggingface.co/black-forest-labs/FLUX.2-klein-4b-fp8)
- [Z-Image Turbo のモデルカード](https://huggingface.co/Tongyi-MAI/Z-Image-Turbo)
- [FLUX 3 Image Klein のライセンス](https://huggingface.co/black-forest-labs/flux-3-image-klein/blob/main/LICENSE.md)
- [BiRefNet の公式手順（v1 は MIT）](https://docs.comfy.org/ja/tutorials/utility/remove-background-birefnet)、[BiRefNet v2 の配布元](https://huggingface.co/Comfy-Org/BiRefNet-v2)
- [ComfyUI-Manager の欠陥の報告](https://xlab.tencent.com/en/2026/01/06/xlab-26-001/)
