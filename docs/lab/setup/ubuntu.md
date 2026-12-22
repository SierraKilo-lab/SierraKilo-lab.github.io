# Ubuntuを用意する

[詰まったら](#troubleshooting)

## やり方

PowerShellを起動して

```powershell
wsl --list --online
wsl --install -d Ubuntu-24.04
```

今回はUbuntu 24.04 LTSを使用する。

インストール後にUbuntuを起動し、ユーザー名とパスワードを設定する。

パスワードの入力中は何も表示されないが、正常な動作である。

設定が終わったらUbuntu上で

```bash
sudo apt update
sudo apt upgrade -y
```

## 動作確認

Ubuntu上で

```bash
lsb_release -a
```

Ubuntu 24.04の情報が表示されたらOK。

また、PowerShellで

```powershell
wsl -l -v
```

Ubuntu-24.04のVERSIONが2であればOK。

## なににつかうの？

UbuntuはLinuxディストリビューションの一つ。

WSL2を介してWindows上でUbuntuを動かし、その中にOpenFOAMの実行環境を構築する。

OpenFOAMの導入や解析の実行には基本的にUbuntuのターミナルを使う。

<a id="troubleshooting"></a>

## 詰まった？

- Ubuntuが起動しない場合は [WSL2の導入](wsl2.md) を確認する。
- VERSIONが1の場合はPowerShellで `wsl --set-version Ubuntu-24.04 2` を実行する。
- sudoのパスワードはWindowsのものではなく、Ubuntuの初回起動時に設定したもの。

[公式の解説](https://learn.microsoft.com/ja-jp/windows/wsl/setup/environment)
