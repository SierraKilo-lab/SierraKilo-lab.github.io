# Visual Studio Codeを用意する（任意）

[詰まったら](#troubleshooting)

## やり方

[公式サイト](https://code.visualstudio.com/download)からWindows用のUser Installerをダウンロードする。

一般的なIntel・AMD搭載PCの場合はx64を選択する。

インストーラーを実行し、PATHへの追加項目があればチェックを入れてインストールする。

## 動作確認

新しくPowerShellを起動して

```powershell
code --version
```

バージョンが表示されたらOK。

```powershell
code
```

VS Codeが起動することを確認する。

## なににつかうの？

- OpenFOAMの設定ファイルの編集
- Pythonなどのコードの編集
- ファイル・フォルダの管理
- ターミナルの操作

OpenFOAMの設定ファイルはテキストファイルなので、メモ帳等でも編集できる。

VS Codeは必須ではないが、複数の設定ファイルを扱う際に便利である。

Ubuntu上のファイルを編集する場合は [WSL拡張機能](vscode-wsl.md) も入れておくとよい。

<a id="troubleshooting"></a>

## 詰まった？

- codeコマンドが認識されない場合はPowerShellを開き直す。
- それでも認識されなければ、PATHへの追加設定を確認する。

[公式の導入手順](https://code.visualstudio.com/docs/setup/windows)
