# original-card-battle

死者の技を継ぎ、失われた知識を自らの記憶で補いながら、ダンジョンの深奥を目指す、高難度の探索とカード戦略のゲームです。
個人開発で、実装先は Unity です。以前のブラウザ版（React）は 2026-12-29 に消しました。git の履歴（`7e305670` まで）に残っています。

## 構成

| 場所 | 中身 |
| --- | --- |
| `unity-port/` | Unity への移植です。Unity のエディタを使わない C# のコア（`BattleCore/`・`DungeonCore/` など）と、そのテストが入っています。 |
| `unity-port/unity-project-kit/` | Unity プロジェクトへ渡す部品（asmdef・画面の雛形・`.gitignore`）です。 |
| `unity-port/tools/` | コアを Unity プロジェクトへ同期する、C# がコンパイルできるかを検査するなどのスクリプトです。 |

Unity のバージョンは 6000.5.5f1 です（`unity-port/unity-project-kit/README.md`）。Unity プロジェクトは別のリポジトリ（`sunbreak-pro/RPG-by-card`）にあります。

## コマンド

Node.js 20.12 以上が必要です。npm の依存は無いので、`npm install` は要りません。

```bash
npm run unity:sync     # C# のコアと画面の部品を Unity プロジェクトへ同期する
npm run unity:check    # Unity のエディタを開かずに、C# がコンパイルできるかを検査する
```

C# のテストは `dotnet test unity-port/UnityCorePort.slnx` で実行します。前提と手順は `unity-port/README.md` にあります。

## 文書の入口

- `.claude/CLAUDE.md`: 実装の規約・構成・ブランチの運用です。
- `.claude/docs/INDEX.md`: 設計書の一覧です。
- `.claude/docs/SOURCES.md`: 主題ごとに、どの文書が元になるかを示します。
- `.claude/docs/vision/core.md`: ゲームの狙いと設計原則です。
- `unity-port/README.md`: C# コアの構造と、Unity 移植の経緯です。
