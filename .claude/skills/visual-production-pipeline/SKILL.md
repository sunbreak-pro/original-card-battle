---
name: visual-production-pipeline
description: 敵・プレイヤーキャラクターの外見と、戦闘の UI / UX・演出を作る一連の流れを実行する。ツールと前提の調べ直し（survey）、初回準備とスタイルガイド（setup）、キャラクター 1 体（character）、背景（background）、UI 1 画面（ui）、演出の系統（vfx）のどれも、最後は HTML レポート → Artifact → life-editor の Note（タグ card-battle）で閉じる。Triggers include "キャラの外見", "立ち絵を作る", "敵の見た目", "UI を作る", "演出を作る", "ツールと前提", "アート制作の流れ", "visual production", "character art", "survey を更新".
---

# visual-production-pipeline — キャラクターの外見と UI/UX を作る流れ

見た目を作る仕事を「前提を読む → 作る → Unity の実画面で確かめる → 権利を記録する → 報告を残す」の順に通すスキルです。引っ越しでいえば、段取り表と荷札と搬入チェックをひとまとめにした手順書です。絵を描く、1 案を選ぶ、リグを組むといった人の手の工程は Claude が代われません。Claude はその直前まで材料を揃えて、止まらずに報告まで進めます。

## モード

Skill の `args` の先頭語でモードを決めます。`<id>` は `enemy_roster_v4.md` の英字 id（例: `polearm_warped`）か、プレイヤーの職（`swordsman`）です。

| args | 工程 | 成果物 |
| --- | --- | --- |
| `survey [観点]` | 調べ直し | レポート、`references/tools-and-prerequisites.md` の差分、Artifact、Note |
| `setup` | 初回準備 → スタイルガイド | 判断の記録、LFS と `.gitignore` の差分案、台帳、スタイルガイド、Artifact、Note |
| `character <id>` | 仕様カード → 共通の終わり | 仕様カード、影絵、依頼パック、候補の比較、素材と白シルエット、台帳、実画面の所見、Artifact、Note |
| `background <階層>` | 背景と靄のタイル | 背景と靄のタイル、縁のコントラスト表、台帳、Artifact、Note |
| `ui <画面か部品>` | 値の抽出表 → 共通の終わり | モックアップ、読みやすさの表、アイコンと書体、実装の依頼、実画面との差分、Artifact、Note |
| `vfx <系統>` | 値の表 → 時間の集計 | 系統 × 段の表、系統素材、実装の依頼、時間の表、Artifact、Note |
| 未指定 | — | `.claude/memory/chat-<self>.md` の進行中と `.claude/docs/art_document/briefs/*.md` の進捗欄から続きを選ぶ。何も無ければ `survey` |

## 着手時にすること

1. **範囲の宣言**: 触るファイル / 完了条件（そのモードの成果物がすべて出ている）/ 触らないもの（凍結範囲、戦闘ルール、他の id の素材）を最初のメッセージに書きます。
2. **前提の確認**: `character` / `background` / `ui` / `vfx` では、次の 3 つが揃っているかを見ます。揃っていなければ `setup` の Claude の分を先に済ませ、人の分はレポートの「次に判断が要る点」に回します。
   - `.claude/docs/art_document/style-guide.md` がある
   - Unity プロジェクトの台帳 `Docs/art/asset-ledger.csv` がある
   - 両リポジトリで `git check-ignore -v .env` が終了コード 0
3. **Unity の接続**: Unity を触る工程の前に `unity status` で Editor の接続を確かめます。つながっていなければ、ビルド撮影（`-captureDir`）で代えます。

## 先に読むもの

1. `references/tools-and-prerequisites.md`: 採用ツール、決定済み / 未決の前提、法務の約束、確認日つきの価格。このスキルの元になる文書です。
2. 設計の元になる文書: `.claude/docs/battle_document/battle_ui_ux_v2.md`（§2 配置、§4 見た目とトークン、§5 演出、§6 Unity 写像、表 1194〜1262 行のアセット）、`.claude/docs/enemy_document/enemy_roster_v4.md`、`.claude/docs/vision/concept-v3.md`。
3. Unity 側の受け口: `unity-port/unity-project-kit/Assets/View/` の `BattleTheme.cs`（色と配置）、`ArenaView.cs`（人型 140×300、Rim / Fill / Flash / Ghost）、`ProceduralArt.cs`（仮素材）、`UiKit.cs`、`UiTween.cs`。
4. 直近のレポート: `docs/reports/*visual*`。

凍結範囲（アーマー / 装備 / Gold / ショップ / 鍛冶屋 / サンクチュアリ、旧属性アイコン `elements/*`）の絵は作りません。`public/assets/images/` の仮画像は絵柄が合わないので、生成の参照に入れません。

## 命名（「スタイルガイド」の工程で見直すまでの既定）

- asset_id: `chr.<id>.<category>.<label>`。category は `act`（行動）/ `react`（被弾・崩れ・倒れ）/ `idle`（待機）。間合いは立つマスと間合いの数字で見せるので（`battle_ui_ux_v2.md` §2.1）、体勢の差分（旧 `pose`）は作りません（2026-09-14）。label は roster の snake_case（例: `chr.polearm_warped.act.sweep`）。
- ファイル: `Assets/Art/Characters/<id>/chr_<id>_<category>_<label>.png`。白シルエットは同じ名前に `_sil` を付けます。
- 作業ファイル（`.clip` / `.kra` / `.cmo3` / `.can3`）は Git に入れず、台帳の `source_file` に置き場を書きます。

## survey（調べ直し）

1. Workflow を実行します。このスキルの指示が Workflow の起動許可にあたります。

   ```
   Workflow({
     scriptPath: ".claude/skills/visual-production-pipeline/workflows/survey.js",
     args: { today: "YYYY-MM-DD", focus: "<追加の観点。無ければ省く>", previousReport: "docs/reports/<前回>.html" }
   })
   ```

   観点は 6 つです（内部の前提 / 手元の環境 / 立ち絵と AI 生成 / 2.5D と VFX / UI ツール / Claude が動かせる範囲）。外部の事実は反証役が一次情報で確かめ、批評役が漏れを埋めます。

2. 結果は 15 万字を超えるので、`synth` / `critic` / `verification` をファイルに分けてから読みます。
3. 内部の事実を 3 件以上、自分で開いて確かめます（file:line）。結論を左右する外部の数値（価格・ライセンスの閾値・対応版）は 3 件以上、一次情報を WebFetch で開きます。食い違ったものは「未確認」に落とします。
4. `references/tools-and-prerequisites.md` を差分だけ更新し、確認日を書き換えます。
5. 共通の終わりへ進みます。slug は `visual-production-survey` です。

## setup（初回準備 → スタイルガイド）

| 工程 | Claude | 人 | 関門 |
| --- | --- | --- | --- |
| 初回準備 | 未決の判断を選択肢つきで並べる。`.gitattributes`（`*.psb` `*.moc3`）と `.gitignore`（`.env`）の差分案を作る。台帳を `templates/asset-ledger.csv` から置く。ComfyUI が動くことを確かめる（`.claude/docs/vision/plans/2026-12-23-comfyui-migration.md` の段階 1）。`UiTween` の開始・終了ログとビルド引数 `-floor` `-range`（撮る場のマスの数と、自分と敵のマスの組）の実装を `lead-pipeline` に渡す | クラウドの画像 API（Gemini が主、OpenAI が副、月の上限 $30）は手元で通らないときの保険なので、使うときだけキーと課金の月上限を設定する。CLIP STUDIO PAINT PRO は買わない（2026-10-07 決定、`references/tools-and-prerequisites.md` §9 #30）。判断に答える | 判断の記録がある。`.env` が無視される。ComfyUI で 1 枚出し、台帳に書けた。クラウドの画像 API を使うときだけ、その API でも 1 枚試し生成し、台帳に書けた |
| スタイルガイド | 主人公の見た目の設定案と、主人公と長柄の歪み兵を並べたスタイルフレームの依頼パックを作る。光の向き、線の太さ、利き手と盾の持ち手（反転後の見え方）、四足の横幅の上限、命名、roster の行動 id との対応表を書く | 主人公の見た目とスタイルフレームを承認する | 人の承認。`style-guide.md` と参照画像の台帳の行がある |

## character（仕様カード → 共通の終わり）

| 工程 | Claude | 人 | 出るもの | 関門 |
| --- | --- | --- | --- | --- |
| 仕様カード | roster と v2 から大きさ（使うマスの数）、武器の届き（行動ごとの届く間合い）、予兆と狙うマス、得意な間合い（N の幅。例: 0 / 1〜2 / 2〜3）、差分の一覧、時間予算、頭と胸の基準位置、行動 id を抜く | 下書きを承認する | `.claude/docs/art_document/briefs/<id>.md`（末尾に進捗欄） | 元になる文書との矛盾 0 件。内部の事実すべてに file:line |
| 影絵 | SVG の影絵を高さ 300 px で描き、既存の 2 体と階層 1 / 3 / 5 の背景色に並べ、1920×1080 と 1280×720 で撮る | — | `docs/mockups/YYYY-MM-DD-<id>-silhouette.html`、所見 | visual-inspect で Blocking 0 件。横幅が列の判定 ±130 px に収まる |
| 依頼パックと台帳 | プロンプト、禁止事項（作品名・作者名・流血）、ポーズ、参照画像（スタイルガイドの承認画像だけ）、枚数と費用の見積もり | 見積もりを承認する | 仕様カードの依頼節、台帳の行（`commercial_ok=pending`） | `model_snapshot` / `terms_url` / `terms_checked_on` が埋まり、費用が月上限内 |
| 生成と一次選別 | ComfyUI で基本の立ち姿 × 候補 8 を生成する（`style-guide.md` §1 と §4、ワークフローは `art_document/prompts/comfyui/`）。欠けと背景の混入を visual-inspect で弾く | — | 候補の画像（リポジトリの外） | 全出力が台帳に紐づく |
| 比較と選定 | 候補を並べた比較 HTML に所見を付け、Artifact で公開する | 1 案を選び、理由を一言書く | 比較の Artifact、選定理由 | 人の承認。理由が台帳の `notes` にある |
| 後処理と類似確認 | `style-guide.md` §6 の仕上げを掛ける。光は `scripts/relight.py`、塗りは `scripts/matte_paint.py`、差し色は `scripts/accent.py` で、敵ごとの値は `art_document/finish/<id>.json` に置く。`scripts/silhouette.py` で白シルエットと横幅を出す。縁のハローを読む。類似確認の手順を用意する | 類似確認の最終判断 | 透過 PNG、`_sil.png`、`finish/<id>.json`、`similarity_check` | 縁の残りが Blocking 0 件。重みのライセンスが未確認なら `pending` のまま |
| 加筆とパーツ分け | パーツの切り方、命名、差分の一覧、PSD のチェックリスト（RGB 8bit、1 パーツ 1 レイヤー、Unity 取り込みは `.psb`）を渡す | 加筆・修正・レイヤー分けをし、時間を記録する | `<id>_parts.psb`、差分 PNG | 台帳に `human_edit` と `human_minutes` がある |
| 動かす | v2 §5 から動き（待機・前進・後退・予兆・被弾・崩れ・倒れ）と ms を抜く。段階 0 は `UiTween` の値、段階 1 は取り込みと RenderTexture → RawImage の配線 | ボーン・ウェイト・キーを付ける（Live2D FREE は主人公に使う。ボスは Unity の 2D Animation から始め、パーツが 30 以内に収まるときだけ Live2D FREE も可。§9 #31 #32） | アニメーション一式 | `UiTween` のログで 1 行動 2.0 秒以内、攻撃 1030 ms |
| Unity への取り込み | `Assets/Art/Characters/<id>/` に置き、`asset-intake.md` §3 の設定で取り込む。本体と白シルエットの 2 枚を受ける差し替えの実装を `lead-pipeline` に渡す | Editor を前面にして手触りを確かめる | 素材と View の差分 | `dotnet test` と EditMode テストが緑。`git lfs ls-files` に新しいバイナリ |
| 実画面の確認 | ビルドを `-captureDir -demoUi -floor 1/3/5 -range` で 2 解像度撮り、▼ と頭、胸と数字、Rim・Flash・残像・撃破シルエットを切り抜いて読む。縁の画素と背景のコントラストを計算する | — | 所見と縁のコントラスト表 | Blocking 0 件。縁が 3:1 以上 |
| 台帳の確定 | 空欄を `unknown` にし、`iptc_digital_source_type` と `watermark` を書く。クレジットと Steam 開示の草案に反映する | `pending` の行のライセンスを判断する | 確定した台帳の行 | 製品に入る行は `commercial_ok=yes` で、`model_license` / `terms_url` / `similarity_check` に `unknown` が無い |
| 共通の終わり | — | — | レポート / Artifact / Note | — |

人の手の工程（「依頼パックと台帳」の見積もりの承認、「比較と選定」の承認、「加筆とパーツ分け」、「動かす」のリグ）では待ちません。材料を揃えたら仕様カードの進捗欄に「どこまで済んだか / 人に渡したもの」を書き、共通の終わりへ進みます。続きは同じ `<id>` で再開します。v4 の敵がコアに入るまでは、実画面で確かめられるのは長柄の歪み兵と主人公だけです。

## background（背景と靄のタイル）

階層 1 / 3 / 5 の依頼パックを作ります。生成後は靄のタイルが 3840 幅で横につながるかを並べて確かめ、「実画面の確認」の工程と同じ縁のコントラストを全キャラクターで再計算します。関門は、継ぎ目が Blocking 0 件で、縁が 3:1 以上のままであることです。背景を塗った絵にするかは、「初回準備」の判断が先です。

## ui（値の抽出表 → 共通の終わり）

| 工程 | Claude | 人 | 関門 |
| --- | --- | --- | --- |
| 値の抽出表 | v2 の配置、トークン（§4.5 / §4.8）、演出の値を表にする | — | すべての値に file:line |
| モックアップの作成 | `docs/mockups/YYYY-MM-DD-<slug>.html` を 1 ファイルで書く。色はトークン表の値だけを CSS 変数で使う。手で直したいときは `design` スキル | — | 抽出した 16 進色がトークン表と「初回準備」で登録した追加トークンの和集合に収まる |
| モックアップの撮影と確認 | 1920×1080 と 1280×720 で撮り、visual-inspect で切り抜いて読む | — | Blocking 0 件 |
| コントラストと色覚の検査 | `scripts/color_check.py` でコントラストと色覚差を出す。実際の背景色の組は `--tokens` で渡す。字の高さを画素で測り、大きさで閾値を割り振る（`color_check.py` は文字の大きさを見分けない） | — | 本文 4.5:1・24 px 以上の文字 3:1・非文字 3:1（2026-09-16 決定）。役割色の組が ΔE 閾値以上か、形の差で区別できる |
| 公開と承認 | Artifact で公開し、見てほしい観点を 3 つ添える | 触って感想を返し、承認する | 人の承認 |
| アイコンと書体 | game-icons.net の SVG を着色して PNG に焼く。書体 .ttf 3 本の配置と同期スクリプトの差分を `lead-pipeline` に渡す。クレジット文を書く | 独自のアイコンを描く | アイコンごとの作者表記と OFL の本文がクレジットにある |
| 実装の依頼 | `BattleTheme` / `UiKit` / `UiTween` を使う実装を `lead-pipeline` に渡す。新しい色は先に `BattleTheme.cs` へ足す | Editor 前面での手触り | `dotnet test` と EditMode テストが緑 |
| 実画面との突き合わせ | ビルドを撮り、主要な部品の矩形を基準 1920×1080 の座標でモックと突き合わせる | — | すべての矩形が「初回準備」で決めた許容値（初期値 ±8 px）に収まる |
| 共通の終わり | 下の「共通の終わり（全モード）」の節のとおりに進める | — | — |

## vfx（値の表 → 時間の集計）

| 工程 | Claude | 人 | 関門 |
| --- | --- | --- | --- |
| 値の表 | v2 §5.3 から系統ごとの ms と、段ごとの大きさ・ヒットストップ・揺れを 1 表にする | — | すべての値に file:line |
| 素材づくり | SVG か `ProceduralArt` で弧・閃き・帯・波紋・輪・紋を描き、PNG に焼く | 見た目を承認する | 人の承認。台帳の行がある |
| 実装の依頼 | Particle System（Overlay では ParticleEffectForUGUI）と `Image` の手動アニメ・`UiTween` で組む実装を `lead-pipeline` に渡す（2026-09-14 に Particle を許可） | Editor 前面での手触り | VFX Graph の参照が 0 件。減速設定が Particle と `UiTween` でそろう。テストが緑 |
| 時間の集計 | `UiTween` のログから系統ごと・段ごとの長さを集計する | — | ms は系統の値のまま、段で変わるのは大きさ・ヒットストップ・揺れだけ |

## 共通の終わり（全モード）

1. **レポート**: `html-report` スキルの型で `docs/reports/YYYY-MM-DD-<slug>.html` を書きます。発行前に `artifact-design` スキルを読みます。上から「結論カード → 根拠 → 置いた仮定 / 未確認 → 次に判断が要る点」の順です。
2. **Artifact**: 同じパスで発行します（初回だけ `favicon`）。
3. **Note**: life-editor に控えを残します。タグは必ず `card-battle` です（無ければ `tag_entity` が作ります）。

   ```
   node ~/.claude/skills/life-editor-note/scripts/le-note.mjs \
     --title "<レポート名>" --kind <判断|進捗|検証|計画> \
     --url <Artifact の URL> --path docs/reports/YYYY-MM-DD-<slug>.html \
     --summary "<要点 1>" --summary "<要点 2>" --tag card-battle
   ```

   出力が `url-in-body=yes` であることを確かめます。`NO` なら隠さずに報告します。

4. **tracker**: `task-tracker` で `.claude/memory/chat-<self>.md` と `.claude/history/chat-<self>.md` を更新します。
5. **報告**: 何をしたか / 結果 / 次に判断が要る点の 3 つに、Artifact の URL、レポートのパス、Note の id を添えます。

## やらないこと

- 台帳の行が無い生成物を `Assets/` に置くこと。
- ライセンスが「未確認」のモデル・重み・書体を製品用の素材に使うこと。試作の仮置きは許し、台帳を `pending` にします。
- 生成の参照に購入素材（Asset Store の規約で AI の学習に使えない）や他作品の画像を入れること。
- 戦闘ルールや数値の変更。気づいた点はレポートの「次に判断が要る点」に回します。
- C# の改修をこのスキルの中で進めること。実装は `lead-pipeline` に渡します。
