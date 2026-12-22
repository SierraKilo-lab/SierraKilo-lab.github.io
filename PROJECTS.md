# Projects掲載ファイルの整理

`docs/` は公開用、`project-files/` は編集・確認用です。元のファイルは移動・削除せず、必要なファイルをコピーしました。

## ClipPop

- 元の場所：`C:\Users\ginha\ClipPop`
- ソース：`project-files/clippop/source/`（ClipPop.cs・build.cmd・README）
- 配布用：`docs/downloads/clippop/ClipPop-windows.zip`（元のEXE・README）
- ソースZIP：`docs/downloads/clippop/ClipPop-source.zip`
- 紹介：`docs/projects/clippop.md`

バージョン番号は元の資料に指定がないため、追加していません。アプリの再ビルドや実機での操作確認は今回のサイト整備には含めていません。

## Markdown Trainer

- 元の場所：`C:\Users\ginha\Documents\Codex\2026-06-19\markdown-markdown-markdown`
- ソース：`project-files/markdown-trainer/source/`（index.html・README）
- ブラウザ用：`docs/tools/markdown-trainer.html`
- 配布用：`docs/downloads/markdown-trainer/Markdown-Trainer.zip`
- 紹介：`docs/projects/markdown-trainer.md`

元の `index.html` と `outputs/markdown-trainer.html` は同一内容です。掲載には `index.html` を使用しました。

## Coordinate Assistant

- 元の場所：`C:\Users\ginha\OneDrive\ドキュメント\ChatGPT\CAD`
- ソース：`project-files/coordinate-assistant/source/`（既存の1.0.0ソースZIPを展開）
- 配布用：`docs/downloads/coordinate-assistant/CoordinateAssistant-1.0.0-win-x64.zip`
- ソースZIP：`docs/downloads/coordinate-assistant/CoordinateAssistant-1.0.0-source.zip`
- 紹介：`docs/projects/coordinate-assistant.md`

元の `artifacts/` にあった1.0.0 ZIPをそのまま使用。中間ビルドやPDBを個別に追加せず、既存のREADME・検証報告・.NETのライセンス表示を含む配布物を維持しています。

## Redacter

- 元の場所：`C:\Users\ginha\Downloads\Redacter`
- ソース：`project-files/redacter/source/`（UTF-8のCソース・ビルドスクリプト・自動検証）
- 参考EXE：`project-files/redacter/reference/Redacter.exe`
- 紹介：`docs/projects/redacter.md`
- 最新EXE・README・検証報告：`project-files/redacter/release/`
- 配布用：`docs/downloads/redacter/Redacter-1.2.1-win-x64.zip`
- ソースZIP：`docs/downloads/redacter/Redacter-1.2.1-source.zip`
- 面接用の説明：`project-files/redacter/INTERVIEW.md`（公開対象外）

元のソースは2026-11-20、旧EXEは2026-11-17更新で、CP932のソースでした。旧ファイルは `reference/original/` と元のDownloadsフォルダに残しています。現在の1.2.1はUTF-8へ整理し、ソースからビルドしたEXEを配布します。旧EXEは配布ZIPには含めていません。

1.0.0以降ではリサイズ時の高さを修正し、結果ペイン・コピー・保存・範囲一覧・個別取消を追加しました。範囲指定中は原文を読み取り専用にして位置ずれを防ぎ、明示的に編集へ戻るときに指定を解除します。自動チェックとWindows GUIでの確認範囲は `release/TEST-REPORT.md` を参照してください。

1.1.0ではユーザー指定の標準8タグと、淡いシアンの配色、4列×2段のパレットを追加しました。1.0.0の配布ZIPは旧版として残しています。

1.2.1ではタグの日本語補足を外し、番号付きタグとAI返信の復元を追加しました。対応表は起動中のメモリにだけ保持します。復元画面の実操作は未確認です。

## 更新するとき

1. 元の開発フォルダで修正・動作確認します。
2. 対応するソースを `project-files/` にコピーします。
3. 配布物を `docs/downloads/` に更新します。Markdown Trainerは `docs/tools/` のHTMLも更新します。
4. 紹介ページの説明・バージョン・リンクを更新します。
5. `python -m mkdocs build --strict` でビルドを確認します。

`docs/downloads/SHA256SUMS.txt` は配布ZIPの照合用チェックサムです。配布ZIPを変更したら再計算してください。
