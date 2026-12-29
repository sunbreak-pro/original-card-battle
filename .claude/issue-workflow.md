# issue-workflow のプロジェクト設定

グローバルの `issue-workflow` スキルが、このリポジトリで Issue を選んで実装・確認・PR まで回すときに読む設定です。汎用の手順（空きメモリの確認・worktree の作成・確認の直列化・やり直し・commit と PR の末尾の行・共通の除外規則・モデルの判定）はグローバルのスキルが持ち、ここにはこのリポジトリだけの決まりを書きます。

## 設定値

```json
{
  "repo": "sunbreak-pro/original-card-battle",
  "mainCheckout": ".",
  "worktreeRoot": "../workspaces/original-card-battle",
  "worktreeName": "wf-{{n}}",
  "branchPattern": "{{prefix}}/{{lane}}-{{n}}",
  "maxImplementers": 3,
  "maxIssuesPerRun": 8,
  "minFreeGb": 6,
  "baselineFailures": "allow",
  "mergeMethod": "merge",
  "ciCommand": "node scripts/local-ci.mjs",
  "ciWorkflow": null,
  "harnessOnlyPaths": [".claude/**", "!.claude/docs/**"],
  "mechanicalFiles": ["**/*.md", "**/package-lock.json", "**/yarn.lock", "**/pnpm-lock.yaml", "**/packages.lock.json"],
  "areaWorkspaces": {
    "lane:*": "*",
    "area:cards": "cards",
    "area:enemy": "cards",
    "area:ui": "design",
    "area:art": "design",
    "area:battle": "battle",
    "area:unity": "battle",
    "area:dungeon": "dungeon",
    "area:docs": "audit",
    "area:tooling": "audit"
  },
  "issueCreation": "main-only",
  "mergePolicy": "merge は claude-dotfiles の docs/development-flow.md の「merge」に従います。条件を満たした PR は、メインのチャットか、issue-workflow の仕上げ役（work-finishers）が共通の merge-round で入れます。PR に CI が無いので、merge-round が、下の「全体確認」のコマンド（ciCommand）を PR を重ねた状態で回し、その記録を検証の条件にします。見た目が変わる PR と絵の PR は、こうだいさんの合格まで merge:hold で止めます。承認が要るファイルを変える PR は共通の hook が止め、メインのチャットが merge-round を回して、こうだいさんがその場で決めます。実装役と確認役は merge しません。"
}
```

`mergeMethod` から `issueCreation` までの 7 項目は、claude-dotfiles の共通の `merge-round`・`issue-dispatch` と、共通の hook が読む値です。`ciWorkflow` が `null` なのは、PR に走る CI が無いためです。代わりに `ciCommand` の `node scripts/local-ci.mjs` が、全体確認を手元で回します。

**`merge-round` の `plan` は背景で動かします。** 全体確認の 1 回に 7 分ほどかかり、赤が出ると PR を 1 本ずつ回し直すので、3 本の回で最大 5 回になるためです。

`mainCheckout` と `worktreeRoot` は、このファイルがある checkout から決める相対パスです。共通の道具は、`node ~/.claude/skills/issue-workflow/scripts/profile.mjs` で絶対パスに直してから使います。PC ごとのフォルダの場所を、設定に持たないためです。`profile.mjs` は main の checkout で打ちます。worktree の中で打つと、相対パスが worktree から決まり、違う場所を指すためです。

担当ごとの作業場所と触るファイルの対応表（`workspaceMapPath`）は置きません。設計書の持ち主は `.claude/docs/SOURCES.md` の元になる文書の一覧（`npm run sources`）が決めていて、対応表を別に作ると、持ち主の元が 2 つになるためです。対応表が無いので、共通の `issue-workflow` と `issue-dispatch` は、重なりを Issue の Scope 欄で突き合わせます。このリポジトリでの比べ方は、下の「選び方」です。

`branchPattern` の `{{prefix}}` は、このリポジトリのブランチ名の接頭辞です（`.claude/CLAUDE.md` の「Git / Branch Workflow」）。下の「選び方」で Issue ごとに決めます。

## 選び方

共通の除外規則に加えて、次の決まりを上から順に当てはめます。

**`chore/tracker-*` ブランチの PR は数えません。** tracker の PR 本文は、その日に触った Issue を並べます。open PR や着地済み PR として数えると、未着手の Issue まで外れます。

**revert の PR は `merge-round` の手順で作ります。** ブランチは `revert/pr-<元の PR>`、題は `revert: <元の題> (#<元の PR>)`、本文は `Reverts #<元の PR>. Refs #<Issue>` です。戻された元の PR は、merge 済みの revert PR の本文にある `Reverts #<元の PR>` で見分けます。open のままの revert PR と、merge せずに閉じた revert PR は数えません。番号の後ろに数字が続くものは当たりにしません（正規表現なら `#<n>(?!\d)`）。revert のあと、元の PR のブランチは origin と手元の両方で消します。ブランチが残っていると、reopen した Issue が「着手済み（ブランチあり）」に数えられ、次の回から外れるためです。

**`type:human` の Issue は回しません。** 報告では「人手待ち」として番号を並べます。

**親 Issue は回しません。** 本文に `## 子 Issue`（または `### 子 Issue`）の節がある Issue で、`npm run issues:next -- --all` が「親 Issue」に並べるものです。実装は子 Issue の側でします。

**`prio:` の無い Issue は回しません。** 報告では「優先順位なし」として並べます。

**並べる順は `prio:` の小さい順です。** 同じなら `sev:`（blocking → important → minor）、次に番号の順にします。下書きは `npm run issues:next -- --all` で出せます。このコマンドは PR の除外と本文の読み込みをしないので、ほかの決まりは省きません。

**同じ担当に `prio:1` が残っているときは、その担当の `prio:3` 以下を同じ回に入れません。**

**依存は本文を読んで決めます。** このリポジトリの書き方は、`依存` 節・`Parent: #<n>`・「〜が終わらないと」の 3 つです。ラベルでは代わりになりません。たとえば #39（竜）は #36 / #37 / #38 に依存していて、無視して回すと台本のまま「戦ってみる」に着手して空振りします。

**担当を決めます。** 決め方は下の表で、上の行から順に当てはめます。決まらない Issue は回さず、「メインのチャットで扱うもの」として並べます。

| 判定 | lane |
| --- | --- |
| `lane:<slug>` ラベルがある | その slug |
| `lane:` が無く、`area:` が下の表で 1 つの担当に決まる | その担当 |
| `area:` が複数の担当にまたがる / どれにも当たらない | 決まらない（メインのチャットで扱う） |
| `area:world` で `lane:` が無い | 決まらない（世界観の元になる文書は main が持つ） |

| area: | lane |
| --- | --- |
| `area:cards` `area:enemy` | `cards` |
| `area:ui` `area:art` | `design` |
| `area:battle` `area:unity` | `battle` |
| `area:dungeon` | `dungeon` |
| `area:docs` `area:tooling` | `audit` |

**`audit` 担当の Issue は回しません。** `audit` は読み取り専用で、終わりは PR ではなく main への申し送りか元の Issue へのコメントです。こうした Issue は chat-main が手で扱い、報告では「メインのチャットで扱うもの（audit）」として並べます。

**Issue が名指しする設計書の持ち主と、決めた担当が違えば回しません。** 持ち主は `.claude/docs/SOURCES.md` §2 が決めます（`npm run sources -- --lane <lane>` の「書く元になる文書」）。違う担当に書かせると、1 つのファイルに書き手が 2 人できます。こうした Issue は「メインのチャットで扱うもの」に回します。

**重なりは、Issue の Scope と、担当の「書く元になる文書」で比べます。** 同じ設計書を書く Issue は、同じ回に 2 件入れません。設計書は冒頭の版の行と末尾の改訂履歴を毎回書き換えるので、別々の worktree で書くと必ず衝突します。

**Issue を 3 つの種類に分けます。** 起動の前の確認の表に、種類の列を足して載せます。迷ったら、下の行の種類にします。経緯は `.claude/decisions/2026-12-28-three-kinds-of-issues.md` にあります。

| 種類 | 当たるもの | PR の扱い |
| --- | --- | --- |
| 見た目が変わらない | 規則、テスト、文書、道具、速さの改善。文字の直しと数 px の位置の直しも含む | 条件を満たせば、そのまま merge する |
| コードで見た目が変わる | 新しい部品、画面の作り替え、動き | `merge:hold` を付けて、こうだいさんの合格を待つ |
| 絵を作る | 立ち絵、背景、カードの絵 | この流れでは回さず、メインのチャットが `visual-production-pipeline` スキルで作る |

**種類と合格の問いは、Issue ごとの `note` に書いて渡します。** どの Issue の `note` にも「種類: 見た目が変わらない」か「種類: コードで見た目が変わる」を書きます。見た目が変わる Issue には、合格の問いも足します。はい・いいえで答えられる問いを 3〜5 個、起動の前にメインのチャットが書きます。作ったあとに基準を決めると、機械の条件だけで合格になるためです。`note` が届くのは実装役までなので、実装役が `notes` に写して、PR を開く役まで運びます。

選んだ Issue には `lane` と `prefix` を付けて実装役へ渡します。`prefix` は次のとおりです。

| Issue の中身 | prefix |
| --- | --- |
| Scope が Markdown の文書だけ | `docs` |
| `type:bug` | `fix` |
| `type:feature` | `feat` |
| それ以外（`type:task` のツールや設定） | `chore` |

## 実装役への指示

このリポジトリ（{{repo}}）の決まりです。

**作業は {{worktree}} の中だけでします。** Bash の呼び出しのたびに、作業ディレクトリが {{main}} に戻ります。毎回 `cd {{worktree}} && ...` か `git -C {{worktree}} ...` で始めます。

**最初に、名前とブランチを書きます。** `echo wf-{{n}} > {{worktree}}/.claude/comm/.session-name` と `echo {{branch}} > {{worktree}}/.claude/comm/.session-branch` です。あとでこの worktree を Orca で開いたときに、hook が正しい名前を読むためです。

**書いてよい設計書を確かめます。** `cd {{worktree}} && npm run sources -- --lane {{lane}}` を実行し、「書く元になる文書」に出たものだけを書きます。表と元になる文書の一覧が違えば、一覧に従います。`.claude/docs/vision/` `.claude/docs/Overall_document/` `.claude/docs/journal_document/` は main が持つので書きません。

**元になる文書どうしの食い違いを見つけても、他の担当の元になる文書は直しません。** `.claude/comm/handoff/_TEMPLATE.md` を `{{worktree}}/.claude/comm/handoff/YYYY-MM-DD-wf-{{n}}-{{slug}}.md` に写し、`from: wf-{{n}}` と `kind: conflict` を書きます。題は「元になる文書の食い違い: 〜」で始めます。どちらに従って進めたかを申し送りと notes に 1 行ずつ書き、作業を続けます。新しい Issue が要る課題も、同じ形の申し送りにします。

次のものは書きません。

- `.claude/memory/` と `.claude/history/`（tracker）。tracker は chat-main が別ブランチでまとめます。
- `.claude/comm/outbox/`。
- `.mcp.json`。

**画面を動かす確認はしません。** Unity Editor は使いません。Unity Editor での試運転は chat-main が merge の後にします。`npm run unity:sync` も打ちません。同期先の Unity プロジェクトは全員で 1 つなので、並行して写すと互いの変更を上書きするためです。

**変えたものに合わせて、次の確認だけを打ちます。** コマンドはどれも {{worktree}} で打ちます。

| 変えたもの | 打つコマンド |
| --- | --- |
| `unity-port/` の C#（`.cs` `.asmdef`） | 変えたアセンブリのテスト `dotnet test unity-port/<名前>.Tests/<名前>.Tests.csproj -p:UseSharedCompilation=false --disable-build-servers`。テストの無いアセンブリ（`Journal.Script` など）は `dotnet build unity-port/<名前>/<名前>.csproj -p:UseSharedCompilation=false --disable-build-servers`。続けて `npm run unity:check -- --allow-leftovers --allow-unbuilt` |
| `scripts/*.mjs` | `npm run issues:test` |
| Markdown | `npm run md:tables -- <変えた .md>` で表の空白を詰め、`npm run md:tables -- --check` |
| `.claude/docs/SOURCES.md` か、元になる文書の追加・廃止・持ち主の変更 | `npm run sources -- --check` |

**`dotnet` の常駐ビルドサーバーは使いません。** `-p:UseSharedCompilation=false --disable-build-servers` を必ず付け、`dotnet build-server shutdown` も打ちません。`shutdown` は PC 上のすべての常駐ビルドサーバーを止めるので、ほかの実装役・確認役・chat-main・別のセッションのビルドを落とすためです。

**`unity:check` の exit 2 は合格として扱います。** exit 2 は、Unity のビルドの記録が無く確かめられなかったという意味なので、その理由を notes に書きます。exit 1 はコンパイルの失敗なので直します。

**動きを変える前に、古い動きを固定しているテストを grep で探して直します。** テストは隣の `__tests__/` に置き、書き方は `.claude/CLAUDE.md` の「Testing」に合わせます。

**commit の題は英語の conventional commit にし、題の末尾に Issue 番号を付けます。** 例は `feat(battle): drop the rest between chained battles (#{{n}})` です。

**指示にある「種類」と合格の問いは、`notes` の先頭にそのまま写します。** PR を開く役は `notes` しか読めず、これが無いと、合格待ちのラベルを付けるかを決められないためです。問いは言い換えず、足しも減らしもしません。

**notes は日本語（です・ます）で書きます。** 入れるものは、置いた仮定、Scope の外で気づいたこと、書いた申し送りのファイル名、元になる文書が食い違ったときに従った側です。chat-main に残す試運転（画面・Unity Editor での確認）があれば、それも書きます。

## 全体確認

1 件ずつ、ほかの確認と重ねずに打ちます。製品のコードは直しません。

**`cd {{worktree}} && node scripts/local-ci.mjs` を打ち、最後の表の終了コードを記録します。** 打つコマンドの元はこのスクリプトで、ここには写しません。何を打って何を省くかは `node scripts/local-ci.mjs --list` で出ます。merge-round も同じコマンドを使います。

- 中身は、C# のテスト、元になる文書の一覧の検査、Markdown の表の検査、スクリプトのテストです。`.cs` か `.asmdef`、またはその確認の道具が変わったときは `unity:check` も打ちます。Unity の NUnit 3.5 と netstandard2.1 にだけ無い API が、`dotnet test` では見つからないためです。
- 記録と報告書だけの変更では、C# のテストを省きます。`.claude/docs/` の変更では省きません。C# のテストが敵の設計書を読むためです。
- `dotnet build-server shutdown` は打ちません。理由は実装役と同じです。

**書き手を確かめます。** `git diff --name-only origin/main...HEAD` に出たファイルを、`npm run sources` が出す元になる文書の一覧と突き合わせます。一覧は 1 行に 1 つの元になる文書を出し、括弧の中の先頭が持ち主です。持ち主が {{lane}} 以外の元になる文書を変えていれば失敗です。パスが一致するものと、元になる文書として載っているフォルダの下にあるものを数えます。

`npm run sources -- --lane {{lane}}` の「読む元になる文書」は、その担当が読む行しか出しません。そのため、この確認には一覧の全体を使います。

`.claude/memory/` か `.claude/history/` の下を変えていても失敗です。

`.claude/docs/SOURCES.md` と `.claude/docs/known-issues/` は、一覧の行に無いので上の突き合わせには引っかかりません。Issue が一覧の行の変更や既知の課題の記録を求めているときだけ、変えてよいものとします。Issue が求めていないのに変えていれば失敗です。

**合格の条件は、上のコマンドが exit 0 で、書き手の確認に引っかかるものが無いことです。** `unity:check` が Unity のビルドの記録を見つけられず確かめられなかったときは、スクリプトが合格に数え、表にそう出します。そのときは「Unity での確認は chat-main に残す」と理由を記録します。

**origin/main でも同じく落ちる失敗は、PR を止めません。** 設定値の `baselineFailures` を `allow` にしているので、最後の行の `FAILED:` に並んだものをすべて origin/main の使い捨ての worktree でも打ち、同じテスト名で落ちたものだけなら PR を開きます。本文には「Failing on origin/main too」の節を足します。2026-11-08 の試験で、main の `MasteryProfilesTests` の 1 件のために 3 本の PR がすべて止まったためです。

この PC には dotnet SDK 10.0.302 が入っています（2026-11-08 に `dotnet --version` で確認）。`dotnet` が見つからない環境では、`dotnet test` を失敗に数え、`unity-port/README.md` の導入手順を報告に書きます。C# を変えていないブランチでも同じです。origin/main の C# がこのリポジトリの検証の土台だからです。

## PR の決まり

全体確認を通ったブランチで、仕上げ役（work-finishers）が次のとおりに push して PR を開きます。確認役は push しません。ここでは merge しません。merge は下の「仕上げ」の回の中か、chat-main の `merge-round` の回で起きます。

**push は資格情報の指定を付けて打ちます。** コマンドは `cd {{worktree}} && git -c credential.helper= -c "credential.helper=!gh auth git-credential" push -u origin {{branch}}` です。既定の資格情報マネージャーが止まることがあるためです。

**Issue との結び付けは、Issue の「人の作業」の欄（以前の Gate）と完了条件から決めます。** `gh issue view {{n}} -R {{repo}}` で読み、試運転・実機・Unity Editor・画面での確認が要るなら `Refs #{{n}}`、要らなければ `Closes #{{n}}` にします（`.claude/CLAUDE.md` の「1 Issue = 1 ブランチ = 1 PR」）。どちらにしたかの理由を、本文に 1 行で書きます。

**見た目が変わる PR には、開いた直後に `merge:hold` を付けます。** `gh pr edit <PR の番号> -R {{repo}} --add-label merge:hold` です。`merge-round` はこのラベルの PR を見送ります。種類と合格の問いは、実装役の `notes` の先頭にあります。`notes` に種類が無いときだけ、`unity-port/unity-project-kit/Assets/View/` の下を変えていれば付けます。ラベルを外すのは、こうだいさんが合格を出したあとのメインのチャットだけです。

本文には次のものを書きます。

- 変更の要約。
- 全体確認のコマンドと終了コードの表。
- 見た目が変わる PR では、`notes` にある合格の問い。無ければ自分で作らず、「合格の問いがありません」と書きます。
- 元になる文書が食い違ったときにどちらに従ったか。実装役の notes と `{{worktree}}/.claude/comm/handoff/` の申し送りから写します。
- 申し送りがあれば「申し送り `<ファイル名>` を main に回した」の 1 行。

**本文のファイルは worktree の外に書きます。** 置き場所は OS の一時フォルダ（Git Bash の `/tmp/pr-body-{{n}}.md` など）です。worktree の中に残すと、追跡されないファイルが残って `git worktree remove` が止まるためです。

**PR は `gh pr create -R {{repo}} --base main --head {{branch}} --title "<commit の題>" --body-file /tmp/pr-body-{{n}}.md` で開きます。** 題は英語です。

## 動作確認

この流れの中で動かして確かめる画面はありません。起動の前の確認では、どの Issue も `runtime: false` にします。Unity Editor での手触りの確認は chat-main が merge の後にします。

## 仕上げ

起動前の確認で merge まで回すと決まった回だけ、すべてのブランチが終わった後に仕上げ役が 1 度だけ回します。手順は共通の `merge-round` スキルの「work-finishers が回すとき」に従い、merge のコマンドの形は `merge-round.mjs check` が表示します。ここには、このリポジトリだけの決まりを書きます。

**`merge-round` の `plan` は背景で動かし、終わるまで待ちます。** 全体確認の 1 回に 7 分ほどかかり、赤が出ると PR を 1 本ずつ回し直すので、前面で打つと 10 分の上限で切れるためです。

**`fixes` の前に、この回の PR を開いた `wf-*` の worktree を片付けます。** 対象は、{{prs}} のどれかの head のブランチを開いている `wf-*` です（`git -C {{main}} worktree list --porcelain` のブランチと `gh pr view <n> -R {{repo}} --json headRefName` を突き合わせます）。merge したものも、open のまま残ったものも含みます。

1. 消す前に、その worktree の `.claude/comm/handoff/` を見ます。`ls <パス>/.claude/comm/handoff/ | grep -v '^_TEMPLATE\.md$'` で何か出たら、その worktree は消さずに残し、ファイル名を報告に並べます。申し送りは chat-main が Issue にします。仕上げ役は Issue を立てません。
2. 何も出なければ `git -C {{main}} worktree remove <パス>` で消します。`--force` は付けません。失敗したら（追跡されないファイルが残っている・`Permission denied` など）、その出力を報告に書いて残します。

{{prs}} に PR が無い `wf-*`（失敗した Issue の worktree）には触りません。直すか捨てるかは chat-main が決めます。

申し送りがあって残した worktree は、`fixes` が担当の作業場所として数えます。その PR が衝突していれば、出力の `/goal` はだれもいない worktree 宛てになり、メインのチャットが直す機械的な衝突の直しからも外れます。報告では、その PR を「申し送りの回収後に chat-main が `fixes` を打ち直す」として並べます。

## 実行のあと

chat-main が次の順に進めます。仕上げ役が「仕上げ」を回した回では、4 のうち申し送りの無い worktree の片付けと、6 のうち承認の要らない PR の merge を、仕上げ役が済ませています。chat-main は残った分を進めます。

1. **回の前に、全 worktree の申し送りを集めて Issue にしておきます。** 集め方は `.claude/comm/README.md` の「main がすること」です。集める前に回すと、まだ Issue になっていない課題がどの回にも載りません。
2. **回の後にも、`wf-*` を含む全 worktree の申し送りを集めます。** 1 件ずつ `issue-dispatch` で Issue にするか既存の Issue にコメントし、処理したファイルを消します。
3. **回の結果をこうだいさんに報告します。** 並べるのは、開いた PR、失敗した Issue とその理由、回さなかった Issue の内訳（メインのチャットで扱うもの・audit・人手待ち・優先順位なし・親 Issue と、共通の除外の理由）です。
4. **PR を開いた `wf-*` の worktree は、`merge-round` の `fixes` より前に必ず消します。** 仕上げ役が残した worktree（申し送りがあったもの）もここで扱います。`handoff/` が空になったのを確かめてから、main の checkout で `git worktree remove <パス>` を打って消します。ブランチは origin に残ります。
5. **失敗した `wf-*` は、直すか捨てるかを決めるまで残します。** 手元のブランチが残っているあいだ、その Issue は次の回で「着手済み（ブランチあり）」として外れます。
6. **merge は共通の `merge-round` の回で進めます。** 回の前に、open の PR のうち見た目が変わるものと絵のものに `merge:hold` が付いているかを確かめ、合格がまだなら付けます。担当のチャットと進行役の PR には、この流れの PR を開く役が触らないためです。 仕上げ役が「仕上げ」を回さなかった回の PR と、承認が要るファイルを変えるので仕上げ役が飛ばした PR は、chat-main が `merge-round` を回して入れます。`Refs` にした PR の Issue は、残った確認を chat-main が終えてから閉じます。
7. **`merge:hold` の PR は、こうだいさんの合格を待ちます。** 合格の問いと Unity の画面を並べて見てもらい、合格なら `gh pr edit <n> -R sunbreak-pro/original-card-battle --remove-label merge:hold` で外して、次の `merge-round` の回に入れます。直しがあれば、ラベルを付けたまま同じ PR で直します。
8. **C# の変更が merge されたら、chat-main が main で `npm run unity:sync` を打ち、Unity Editor での手触りを確かめます。** 試運転はメインだけの決まりです。
9. **回の記録は chat-main の tracker にまとめます。** ブランチは `chore/tracker-main-YYYYMMDD` で、1 commit にします。
10. **merge 済みのブランチと残った worktree は、`finished-work` スキルでまとめて片付けます。**

4 を省けない理由は、共通の `merge-round` が、main の checkout の外にある worktree をすべて担当の作業場所として数えるからです。`wf-<n>` が残っていると、`fixes` はだれもいない worktree 宛ての `/goal` を出します。そのブランチは「作業場所が開いている」扱いになり、chat-main が一時 worktree で直す自動の直しからも外れます。

5 で捨てると決めたときは、worktree を消したあと、未 merge のブランチを `git branch -D` で消す必要があります。`git branch -D` は settings で deny しているので、こうだいさんが手で打ちます。
