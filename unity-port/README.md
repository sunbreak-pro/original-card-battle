> **2026-09-12 決定: C# が正。** 戦闘コアは `BattleCore/` が持つ。TS の `src/ui/battle-lab/core/` は v2 のまま凍結。
>
> **2026-09-21（#69）: v3 を v4.2 で置き換えた。** 投入量 0〜3・近 / 中 / 遠の 3 段・空振り回避は消え、固定コスト（列 1〜4）・近間 / 遠間の 2 値・手札 5 枚・スタック制の状態になった（正本は `.claude/docs/battle_document/battle_core_v4.md`）。v3 は git の履歴に残る。
>
> **2026-09-23（#162）: v4.3 で近間 / 遠間を間合い N に置き換えた。** 場は横 1 列のマス（既定 6）、N はあいだの空きマスの数。面は届く間合い（`Reach`）を持ち、ムーブと押す / 引くはマス数、敵の決定木は間合いの帯 0 / 1〜2 / 3 以上の 3 枝、届かない敵の行動は空振り、端へ押されると壁のダメージ。カードと敵の届く間合いは #160 が決めるまで仮の値。
>
> **いま入っているのは骨だけ**。型・定数・列とコスト・ダメージ式・特性の評価器・状態・デッキ操作がある。ターン進行（`BattleReducer`）と敵データと View 契約は外してあり、縦切りの #70（敵）/ #71（デッキ）/ #72（ターン進行）が v4.2 で建て直す。縦切りの範囲は `.claude/docs/vision/plans/2026-09-21-vertical-slice-polearm.md`。
>
> **使い方**: `dotnet test unity-port/UnityCorePort.slnx` → `npm run unity:sync`（コア + View を Unity プロジェクトへ）→ `unity test C:/Users/user/Unity/RPG-by-card --mode EditMode`。

# Unity Core Port — Battle Core (C#)

戦闘コアを **Unity Editor 抜きの純 C# クラスライブラリ**として持ち、`dotnet test` で規則を固定するプロジェクトです。はじまりは TypeScript（`src/ui/battle-lab/core/`）からの移植で、2026-09-12 に C# が正になりました。以後は設計書（`battle_core_v4.md`）が正本で、TS は追いません。Unity プロジェクトへ渡す土台（Unity キット・Phase 3 手順）を同じ場所に載せています。

計画の原本: `.claude/docs/vision/plans/2026-06-28-unity-first-step-core-port.md`

## なぜ Web リポのサブフォルダに置いているか

はじめは移植元の TS 実装を **パリティ検証の基準**として同一リポ内で参照するためでした。いまは設計書（`.claude/docs/`）とカード / 敵のデータが同じリポにあり、規則の変更とコアの変更を 1 コミットで並べられることが理由です。専用リポへの分離は将来の判断（未決）とし、まずは同居させています。

## 構造

```
unity-port/
├── UnityCorePort.slnx          ソリューション
├── BattleCore/                 戦闘コア v4.3 の骨（netstandard2.1 / C# 9・engine-free）
│   ├── IRng.cs                 乱数の注入口（SeededRng / SystemRng / FixedRng）。乱数はここだけ
│   ├── IsExternalInit.cs       record/init を netstandard2.1 で使うためのポリフィル
│   ├── Types.cs                §1 の持つ値・§2 の属性と面（届く間合い・マス数のムーブと押す / 引く）・特性・カードと敵行動・BattleState
│   ├── Constants.cs            §10 の数値の正本（縦切りが読む行だけ。§7 のマスと壁の値を含む）
│   ├── Field.cs                §7 の横 1 列のマス。間合い N・行けるところまで動く・追い越し禁止・壁のダメージ・配置の検証
│   ├── Columns.cs              §3 の列とコスト・§3.1 の目盛り
│   ├── Combat.cs               §5.1 のダメージ式・Guard・構え・回復とドローの clamp
│   ├── Traits.cs               §2.3 の特性評価器（面より前に 1 回）
│   ├── Statuses.cs             §5 のスタック制（StatusSet と減り方 2 型）
│   ├── Enemies.cs              敵データ（レコードの一覧）。縦切りは長柄の歪み兵 1 体（roster §2.1）
│   ├── EnemyAi.cs              §6.1 の決定木 3 枝（間合いの帯）・払えなければ次の候補へ・予兆は種別 + 届く間合い・狙うマス・コミット
│   ├── Cards.cs                §8 のデッキ生成・シャッフル・ドロー・全捨て・デッキ検証
│   ├── CardCatalog.cs          カードデータ（レコードの一覧）と試作デッキ。縦切りは 80 種のうち 10 種 × 2 枚
│   ├── BattleEvents.cs         何が起きたかの列（イベント）。値は確定後のものだけを持つ
│   └── TurnLoop.cs             §9 のターン進行（開始 → ドロー → 行動 → 敵の行動 → 終了処理）
├── BattleCore.Tests/           NUnit（net10.0）
│   ├── Fixtures.cs             テスト用の最小のカード / 敵行動 / 戦闘者
│   ├── ColumnTests.cs          固定コスト（列 = コスト、列 4 は 3）
│   ├── CombatTests.cs          ダメージ式・Guard・構え・定数
│   ├── FieldTests.cs           間合い N・帯・届く間合い・マスの移動と追い越し禁止・押す / 引くと壁・大きな敵は押せない・空振りした押し
│   ├── TraitTests.cs           特性 4 条件 × 3 効果（間合い n 以下 / n 以上）
│   ├── StatusTests.cs          鈍足のスタックと「動くマスが 1 減る」
│   ├── PolearmTests.cs         長柄の歪み兵の数値・決定木 3 枝・スタミナ不足の落ち方・押し引き・狙うマス
│   ├── CardsTests.cs           手札 6 枚・全捨て・再シャッフル・同じ種で同じ結果
│   ├── PrototypeDeckTests.cs   試作デッキ 10 種の数値が正本と一致・選定の条件・重撃・仮の届く間合いとマス数のムーブ
│   ├── TurnLoopTests.cs        縦切りの合格条件（並び 17 件・数値 8 点・終端 3 点）を間合い N で読み直し、届かない札の拒否・空振り・敵の踏み込み・壁、固定の種で 3 ターン
│   └── Fixtures/
│       └── parity-fixture.json TS 実装を FixedRng(0) 相当で走らせた正解データ
├── BattleCore.Sim/ ・ BattleCore.Sim.Tests/   §13 の基準 19 項目を貪欲な打ち手で測る試験台（コンソール。BattleCore を読むだけ。#53）
├── LayerRun.Sim/   最初の束で一層を通して歩き、勝率を測る道具（コンソール。本物の地図・休息・消耗品・報酬の札を含む。`dotnet run --project LayerRun.Sim -- --runs 1000`）
├── Depiction.Script/ ・ Depiction.Script.Tests/   戦闘描写の台本の型（kit の `Assets/View/Depiction/Script/` と `Tests/` を `dotnet test` で回すための器）
├── Depiction.Bridge/ ・ Depiction.Bridge.Tests/   コアのイベント列 → 台本の変換器（kit の `Assets/View/Depiction/Bridge/` を回す器）
├── DungeonCore/                探索コア（netstandard2.1 / C# 9・engine-free・BattleCore を参照しない）
│   ├── IRng.cs                 SplitMix64。同じ種なら .NET でも Mono でも同じ地図
│   ├── NodeKind.cs             ノードの種類（dungeon_exploration_v4.md §2.1 の残す 13 件）
│   ├── LayerMapSpec.cs         1 階層の形（行の幅・種類の数・分岐の出やすさ）
│   ├── MapGenerator.cs         仕様 + 種 → 地図
│   ├── MapValidator.cs         到達できないノードが無いことなどの検査
│   ├── LayerMap.cs             生成された地図（ノード・辺・指紋）
│   ├── Region.cs               共通の 1〜2 層と、竜・寄生・亡霊の 3 つの領域（seven_layers_v4.md §3.1）
│   ├── Lair.cs                 領域ごとの 7 層の並び・層の名前・地図（seven_layers_v4.md §3）
│   ├── Calendar.cs             崩壊の暦。残りの日数・倒した王が戻るまでの日数・次の生への引き継ぎの日数（seven_layers_v4.md §2）
│   ├── StaminaRules.cs         探索側の最大スタミナ（一時的な増減の ±4 の上限）と、ノードごとの回復
│   ├── RunLoadout.cs           ツール 3 枠・消耗品 3 枠の口（中身は DungeonContent）
│   ├── ExplorationState.cs     1 階層ぶんの状態（不変）
│   ├── ExplorationReducer.cs   ノードごとに暦を 1 日進める遷移・王に勝ったときの暦の停止・「この生を終える」
│   └── LayerEncounters.cs      層ごとの出会いの表（encounters_and_rewards_v4.md §2、敵は roster §9、id は roster §1.8）
├── DungeonCore.Tests/          NUnit（net10.0）。種の再現・到達性・七層を通した潜行
├── DungeonContent/             持ち物の目録（netstandard2.1 / C# 9・データだけ・参照ゼロ）
│   ├── ItemEffect.cs           効果の種類と、どちらのコアが読むか
│   ├── ItemCatalogue.cs        ツール 8 種 / 消耗品 5 種（tools_and_consumables_v4.md）
│   └── Loadout.cs              3 枠 + 3 枠の選択と入れ替えの規則
├── DungeonContent.Tests/       NUnit（net10.0）。枠の規則と目録の不変条件
├── Exploration.Script/ ・ Exploration.Script.Tests/   探索の画面の組み立て役（kit の `Assets/View/Exploration/Script/` と `Tests/` を `dotnet test` で回す器。#101）
├── Journal.Script/             手記のドロワーの頁の型（kit の `Assets/View/Journal/Script/` を回す器。戦闘の画面と共有）
├── tools/
│   ├── gen-parity.mjs          fixture を live TS から再生成
│   └── parity-check.mjs        再生成 → ドリフト検出 → dotnet test（ワンコマンド）
├── unity-project-kit/          Unity プロジェクトへの drop-in（asmdef / View 雛形 / gitignore）
└── PHASE3-KICKOFF.md           Phase 3（実 Unity + UGUI）の Windows 手順 + MCP 選定
```

**`DungeonCore` は `BattleCore` を参照しません**（2026-09-21、Issue #97）。戦闘コアは battle レーン、探索コアは dungeon レーンが書くので、片方の作り直しがもう片方のビルドを壊さないように切り離しています。瘴気から最大スタミナを引く規則は一時期どちらにもありましたが、#69 が `BattleCore` 側を落とし、#888 が瘴気そのものを探索から外しました。探索側の最大スタミナは、いまは `DungeonCore.StaminaRules` が持ちます。`IRng` は同じ形のものが両方にあり、まとめるかどうかは探索と戦闘を繋ぐ Issue #99 で決めます。

**`DungeonContent` はどのコアも参照しません**（2026-09-21、Issue #100）。持ち物の目録はデータだけなので、探索コアからも戦闘コアからも出立の画面からも、余計なものを引き連れずに読めます。効果を実際に適用するのは読む側です。

**戦闘と探索で、型の書き方は分けたままにします**（2026-11-02、Issue #598）。戦闘の核は状態を `sealed record` と `with` で作ります。探索の核の `ExplorationState` は、`get` だけの `sealed class` に手書きの `With` を足しています。`With` は必ずコンストラクタを通るので、地図や持ち物が null になる状態を作れません。record の `with` はコンストラクタを通らないので、この検査が外れます。探索の核でも、比べるだけの小さな値（`MapNode` `Fight` `Encounter` `LegacyPage` など）は record で書きます。2 つの核は互いを参照しないので（#97）、書き方の違いは `Exploration.Bridge` の外へ出ません。規則違反の知らせ方も分けたままです。探索は、呼び出し側の誤りを専用の `ExplorationRuleException` で止めます。戦闘は、プレイヤーが打てない札を `PlayRefusal` で返し、呼び出し側の誤りは標準の例外で止めます。打てない札は遊びの中で起きる入力で、誤りではないからです。

同じものに見える名前のうち、次のものは別のものを指すので、そろえていません。

- **出立の中身**: 戦闘の `Departure`（`BattleCore/DeckRules.cs`、デッキと戦闘のツール）、探索の核の `RunLoadout`（ツール 3 枠と消耗品 3 枠）、探索の画面の `RunStart`（1 つの生の始まり。種・HP・持ち物を含む）の 3 つがあります。探索から戦闘へ入るときは、`Exploration.Bridge` の `Expedition` が `RunLoadout` から `Departure` を組みます（#99）。
- **習熟の刻み**: 探索の `ExplorationState.TrainingMarks` は、この層の訓練のノードで刻んだ合計です。戦闘の `Constants.TrainingTicks` は、1 回の訓練で刻む数（1）の定数です。
- **同じ語**: 探索の `NodeKind.Battle` と戦闘の `EnemyRank.Normal` は、どちらも通常戦です。探索の休息のノード `NodeKind.Rest` と、戦闘の払えない予兆の休み `OmenKind.Rest` は、同じ語で別のものです。

探索の画面の部品は、地図の上のノードを `NodePanel`、消耗品の枠を `SlotPanel` と呼びます。カードはデッキの札だけを指し、戦闘の台本にも別の `CardKind` があるためです（#598）。地図の上に重ねる札（`ScreenCard` `CardButton` `CardKind`）は、設計書が「札」と呼ぶもの（`dungeon_exploration_v4.md` §6.8）なので、名前を残しています。

`BattleCore` は Unity 2021.2+ がそのままコンパイルできる設定（netstandard2.1 / LangVersion 9.0 / ImplicitUsings disable / Nullable enable）で書いています。将来 `Assets/Core/` へコピーしても無改変で通ることを狙っています。`BattleStore` / `IBattleView` も MonoBehaviour 非依存の純 C# なので、この dotnet ライブラリで型・テストごと検証できます。

## 骨の並び（#72 時点）

いずれも状態を持たない純関数です。状態を進めるのは `TurnLoop` で、これも「状態を受け取り、新しい状態とイベントの列を返す」純関数です。

- **ターン進行**: `TurnLoop.cs`。止まる場所は 2 つだけです。`BeginPlayerTurn` が §9 の手順 1〜5 を進めてプレイヤーを待ち、`PlayCard` が手順 6 を 1 枚ぶん進め、`EndTurn` が手順 7〜12（敵フェーズを含む）を止まらずに進めて次の予兆で終わります。カードと敵の行動は同じ `Resolve`（特性 → アタック → ムーブ → ガード → スキル）で解決します。
- **イベント**: `BattleEvents.cs`。`StaminaRecovered` や `DamageDealt` は確定後の値（`StaminaAfter` / `TargetHpAfter` など）を持ちます。読む側は数字を見せるだけで、計算しません。戦闘描写の台本への変換（#73）がこれを読みます。

- **型と数値**: `Types.cs`（属性・位置・面・特性・カードと敵行動・`BattleState`）/ `Constants.cs` / `Columns.cs`。
- **計算**: `Combat.cs`（`(面 + 特性) → 丸め → − Guard`、構え、回復とドローの clamp）/ `Traits.cs`（条件 4 語 × 効果 4 語。重撃は #71 で追加）/ `Statuses.cs`（スタックと減り方 2 型）。
- **敵**: `Enemies.cs`（敵データ。コードに直書きせずレコードの一覧で持ち、決定木が知らない行動 id を指していたら読み込み時に弾きます）/ `EnemyAi.cs`（決定木を上から見て払える最初の行動を取る。予兆はコミット式で、払えなくなったら安い行動へ替えずに休みます）。#51 は `Enemies.All` に行を足すだけで 12 体へ広げられます。
- **カード**: `Cards.cs`（デッキ生成・シャッフル・ドロー・全捨て・20〜40 と同種 3 枚の検証）。乱数は `IRng` 注入だけで、同じ種なら同じ並びになります。`CardCatalog.cs` は `swordsman_cards_v4.md` の数値をそのまま写したデータで、`PrototypeDeck.Build()` が 10 種 × 2 = 20 枚を返します。#51 は `CardCatalog.All` に行を足して 80 種へ広げます。

`CardDef` と `EnemyActionDef` は同じ `Face` / `Trait` / 列の表から書けます。#70（敵データ）と #71（試作デッキ）は型を足さずにデータだけ足せます。特性の語彙を 12 × 10 へ広げる #48 も、enum に行を足して `Traits.Evaluate` の switch を伸ばすだけで済みます。

**複数体**（#47）: 同時に 3 体まで、1 マスに 1 体。`BattleState.Enemies` に並びの順で持ち、イベントの `Unit` がどの敵のことかを示します。1 体の戦いのイベント列は変わりません。

**外してあるもの**: スタンス枠と除外置き場（#49）、2 行動の敵と予兆 2 段（#50）、連戦モード（#52）、View 契約（`IBattleView` / `ViewModel` / `BattleStore`）。v3 の実装は git の履歴にあります。戦闘描写の画面は `unity-project-kit/Assets/View/Depiction/` が担います。台本の型（`Script/`）は BattleCore に依存しません。View は `CardDef` `EnemyDef` `Departure` `BattleAttribute` などの定義を、計算せず受け渡すためだけに持ってよく、BattleCore の規則は呼びません（#572）。

## 試遊版を Editor で遊ぶ

いまのゲームを遊ぶシーンは、Unity リポの `Assets/Scenes/Trial.unity` です。タイトルから拠点・支度の卓・探索・戦闘・終わりまでを 1 つのシーンで遊べます。シーンには `TrialBoot` が 1 つ置いてあるだけで、画面はコードが組み立てます。写し方の決まりとアセンブリの表は `TRIAL-PORT.md` にあります。

1. `npm run unity:sync` で C# を Unity リポへ写します。
2. Editor で `Assets/Scenes/Trial.unity` を開いて Play します。Editor は前回開いていたシーンを開き直すので、Play の前にシーンの名前を確かめます。
3. タイトルで「はじめから」か「つづきから」を選びます。保存があれば、「つづきから」で続きから始まります。

札の id や保存の形が変わる変更を入れたあとは、古い保存の「つづきから」が「生を再開できません」になることがあります。そのときは「あきらめる」を選ぶと、拠点から出直せます。読めなかった保存は `save.v1.broken.json` に控えが残ります。保存の場所は `%USERPROFILE%/AppData/LocalLow/DefaultCompany/RPG-by-card/trial/` です。

下の「デモ（#187）を遊ぶ」の `Battle.unity` は、旧い縦切りの戦闘デモです。試遊版の変更は入りません。

## コアから戦闘描写へ（#73）

BattleCore の規則（`TurnLoop` `EnemyAi` `Field` など）を呼ぶのは `Assets/View/Depiction/Bridge/`（アセンブリ `Depiction.Bridge`）だけです。View の他のファイルが規則を呼んでいないことは、`Depiction.Bridge.Tests/ViewRulesBoundaryTests.cs` が `dotnet test` で確かめます（#572）。

- `CoreScriptWriter.cs`: `TurnLoop` が返したイベントの列を、画面が再生する `DepictionEvent` / `Cue` / `DepictionFrame` へ写します。数字はイベントが持つ確定後の値をそのまま写し、計算しません。`BeginPlayerTurn` と `PlayCard` は 1 つの出来事、`EndTurn` は「ターン終了 / 敵の行動 / 次の予兆」の 3 つになります。
- `CoreBattleSource.cs`: 実戦の `IDepictionSource` です（もう 1 つは撮影用の固定台本 `DepictionRunner`。#571）。`TurnLoop` で戦闘を進め、画面が待っているのがプレイヤーか自動の出来事かだけを決めます。`DemoDeck` は読みません。
- `CoreText.cs`: 札・予兆・状態チップの文言です。ランプ（特性の条件が今成り立つか）と持っている札の予測値は、コアの `TurnLoop.Preview` に聞きます。

- `BattleLaunch.cs`（#74）: 戦闘シーンを何で始めるか（敵の id / 乱数の種 / 開始位置 / 無人実行の 2 項目）を持ち、`CoreBattleSource` を作ります。知らない敵の id はここで弾きます。

縦切り用の戦闘シーン（Unity リポの `Assets/Scenes/Battle.unity`）は、`Assets/View/Depiction/BattleBootstrap.cs` を 1 つ置くだけで始まります。`Awake` で Inspector の値を `BattleLaunch` へ写し、できた source を `DepictionPlayer.UseSource` へ渡します。`BattleBootstrap` の無いシーン（撮影用の `BattleDepiction.unity`）は、`DepictionPlayer` の Scripted Playback を付けて固定台本で動きます。source も Scripted Playback も無いとき、`DepictionPlayer` はエラーを出して止まります（#571）。無人で流すときは、`BattleBootstrap` の Auto Play と、`DepictionPlayer` の Auto Play Drags / Auto End Turn を入れます。

敵の構え（Guard +3）は、敵の行動ではなく次の予兆の出来事の頭で再生します。押し込みは「構え → 振り → 盾 → 傷 → 押し出し」で既に長く、同じ出来事に入れると 1 行動 2.0 秒を超えるためです。

### デモ（#187）を遊ぶ

`Battle.unity` は旧い縦切りの戦闘デモで、試遊版（`Trial.unity`）の変更は入りません。いまのゲームを遊ぶ手順は、上の「試遊版を Editor で遊ぶ」にあります。

`Battle.unity` はデッキ選択 → モード選択（1 体か連戦）→ 戦闘 → 終了画面の流れで始まります（`BattleBootstrap` の Demo Flow が on のとき）。

1. `npm run unity:sync` で C# を Unity リポへ写します。
2. Unity のメニュー `Tools > Depiction > Build Battle Scene` で、`BattleDepiction.unity` を元に `Battle.unity` を作り、ビルド設定の先頭に置きます。既にあるシーンは作り直しません。
3. Editor で遊ぶなら `Battle.unity` を開いて Play します。Editor を開かずに遊ぶなら `Tools > Depiction > Build Battle Demo (Windows)` で `Builds/BattleDemo/BattleDemo.exe` を作ります。バッチモードでは `-executeMethod Depiction.View.BattleDemoBuilder.BuildWindows` です。

PlayMode の `DemoFlowPlaybackTests` が、ボタンを名前で押してこの流れを 1 周します。Editor の画面ありで回すと、各画面のスクリーンショットを Unity リポの `Temp/DemoShots/` に残します。

Unity の NUnit（`com.unity.ext.nunit`）には `Assert.Multiple` がありません。`BattleCore.Tests/UnityAssert.cs` と `Bridge/Tests/UnityAssert.cs` が Unity の中でだけ代わりを出し、ブロックをそのまま実行します。`Has.Count` も配列に効かないので、テストでは `.Count` を `Is.EqualTo` で比べます。

## 乱数と丸め

- **乱数は `IRng`（`double NextDouble()`）の注入だけ**です。`SeededRng`（SplitMix64 をこの場に書いた実装。`dotnet test` でも Unity でも同じ種から同じ列が出るので、固定した戦闘はこれを使います）、`SystemRng`（`System.Random` の包み。ランタイムをまたいだ再現は約束されません）、`FixedRng`（固定値・既定 0）を用意しています。グローバルな乱数は呼びません。同じ種を渡せば同じシャッフル・同じ手札になります。
- **丸めは `MidpointRounding.AwayFromZero`**（2.5 → 3）です。C# の既定は銀行丸め（偶数寄せ）で、設計書の表はその読み方をしていません（2026-09-12 決定）。

## 実行（Windows）

**開発マシン = この Windows 11 デスクトップ**（決定済み 2026-07-05）。node/npm は導入済み。dotnet SDK が未導入なら:

```powershell
winget install Microsoft.DotNet.SDK.10
```

ターミナルを開き直してから:

```powershell
dotnet test unity-port/UnityCorePort.slnx
```

BattleCore 162 件、Depiction 53 件、Depiction.Bridge 30 件が green になります（2026-09-21 #74 時点）。

## パリティ（v2 移植の証跡。もう回らない）

2026-09-12 に C# が正になるまで、TS コアとの同一出力を `ParityTests.cs` が証明していました。v3 で状態の形が変わって `V2_PARITY` 付きの死んだコードになり、v4.2（#69）で削除しました。

`tools/gen-parity.mjs` / `parity-check.mjs` と `BattleCore.Tests/Fixtures/parity-fixture.json` は当時の記録として残しています。`npm run parity:check` の `dotnet test` 部分は通りますが、照合するテストはもうありません。fixture は `.gitattributes` で LF 固定です。

## Phase 3（実 Unity + UGUI）へ

実 Unity プロジェクト作成と戦闘画面は Unity Editor 作業（人間主体、一部 MCP）。手順は **`PHASE3-KICKOFF.md`**、drop-in は **`unity-project-kit/README.md`** を参照。

`PHASE3-KICKOFF.md` は 2026-09-05 時点の記録です。そこに出てくる `BattleStore` / `IBattleView` / `ViewModel` の配線は #69 で外れました。v4.2 の戦闘画面は `unity-project-kit/Assets/View/Depiction/` を土台に #74 が作ります。
