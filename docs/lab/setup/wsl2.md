# WSL2を用意する

[詰まったら](#troubleshooting)

## やり方

Shellを管理者権限で起動して

```powershell
wsl --install --no-distribution
```

PCを再起動してShellで

```powershell
wsl --update
wsl --set-default-version 2
```

## 動作確認

```powershell
wsl --version
```

バージョン情報が表示されたら

```powershell
wsl --status
```

既定バージョンが2ならOK

## なににつかうの？

Windows上でLinuxの実行環境を使うために必要

OpenFOAMはLinux向けなのでWSL2を介してOpenFOAMの実行環境を構築する

<a id="troubleshooting"></a>

## 詰まった？


