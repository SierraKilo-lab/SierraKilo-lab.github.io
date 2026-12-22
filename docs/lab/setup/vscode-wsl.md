# VS CodeのWSL拡張機能を用意する（任意）

[詰まったら](#troubleshooting)

## やり方

Windows側にVisual Studio Codeがインストールされていることを確認する。

PowerShellを起動して

```powershell
code --install-extension ms-vscode-remote.remote-wsl
```

またはVS Codeの拡張機能から、Microsoftが提供する「WSL」を検索してインストールする。

次にUbuntuを起動して

```bash
cd ~
code .
```

初回接続時はVS Code Serverなどのセットアップが行われるため、少し時間がかかる。

## 動作確認

VS Codeの左下にWSL: Ubuntu-24.04などと表示されていればOK。

VS Code上でターミナルを開いて

```bash
pwd
lsb_release -a
```

Ubuntu側のパスとバージョンが表示されることを確認する。

## なににつかうの？

Windows側のVS Codeを使用して、WSL上のファイルを直接編集するために使用する。

OpenFOAMの設定ファイルを編集したり、同じ画面でUbuntuのターミナルを使って解析を実行したりできる。

<a id="troubleshooting"></a>

## 詰まった？

- codeコマンドが認識されない場合はVS CodeのPATH設定を確認してUbuntuを開き直す。
- WSLにつながらない場合はPowerShellで `wsl -l -v` を実行し、Ubuntuが存在することを確認する。

[公式の導入手順](https://code.visualstudio.com/docs/remote/wsl-tutorial)
