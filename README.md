# SierraKilo Lab

MkDocsで作る、研究メモと自作ツールのサイトです。

## ローカルで確認

```powershell
python -m pip install -r requirements.txt
python -m mkdocs serve
```

表示されたローカルURLをブラウザで開きます。

## 公開ファイルの生成

```powershell
python -m mkdocs build --strict
```

生成先は `site/` です。`docs/` の内容が公開対象になります。

## ファイルの置き場所

| 場所 | 内容 |
| --- | --- |
| `docs/index.md` | Home |
| `docs/lab/` | 研究・環境構築の資料 |
| `docs/projects/` | ツールの紹介・使い方 |
| `docs/tools/` | ブラウザで使うツールのHTML |
| `docs/downloads/` | サイトからダウンロードする配布ファイル |
| `project-files/` | 掲載用に集めたソース・確認用ファイル（公開対象外） |
| `PROJECTS.md` | 元ファイルの場所と整理状況 |
| `.backups/before-projects/` | 今回の整備前のサイト（公開対象外） |

各ツールの元の開発フォルダは残しています。掲載用のコピーは開発元を更新したときに配布ZIPも更新してください。Redacterはここで1.0.0へ改修し、現在の開発元は `project-files/redacter/source/` です。
