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

## GitHub Pagesへの公開

初回はGitHubのリポジトリで **Settings → Pages → Build and deployment → Source** を **GitHub Actions** にします。

その後、GitHub Desktopで変更をコミットして **Push origin** を押します。`main` へのpushで `.github/workflows/pages.yml` がMkDocsをビルドし、生成された `site/` を公開します。

**Actions** タブで `Deploy MkDocs to GitHub Pages` の成功を確認したら、`https://sierrakilo-lab.github.io/` を開きます。設定を後から有効にした場合は、同ワークフローの **Run workflow** から再実行できます。

GitHub Freeでは公開リポジトリでGitHub Pagesを利用できます。非公開リポジトリでは対応する有料プランが必要です。公開設定やプランに関する案内が表示された場合は、内容を確認して利用方法を選択してください。参考：[GitHub Pagesの公開元設定](https://docs.github.com/en/pages/getting-started-with-github-pages/configuring-a-publishing-source-for-your-github-pages-site)。

Webサイトに配信するのは `site/` のみです。リポジトリ内のソースコードや整理メモは、リポジトリ自体の公開範囲に従います。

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
