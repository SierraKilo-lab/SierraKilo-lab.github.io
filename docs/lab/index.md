# Lab

数値流体力学や解析環境についてのメモをまとめています。

## 環境構築

Windows上でOpenFOAMを使うための導入手順です。Ubuntu 24.04 LTSとOpenFOAM Foundation版13を前提にしています。

[環境構築の全体像・導入順序](setup/index.md)

| 手順 | 内容 |
| --- | --- |
| [Python](setup/python.md) | 結果の加工や補助スクリプトに使うPythonを用意する |
| [WSL2](setup/wsl2.md) | WindowsでLinuxを動かす環境を用意する |
| [Ubuntu](setup/ubuntu.md) | OpenFOAMを動かすLinux環境を整える |
| [OpenFOAM](setup/openfoam.md) | 流体解析のためのソフトを導入する |
| [ParaView](setup/paraview.md) | 解析結果を可視化する |
| [FreeCAD](setup/freecad.md) | 形状を作成する |

必要に応じて、[CfdOF](setup/cfdof.md)、[Visual Studio Code](setup/vscode.md)、[VS CodeのWSL拡張機能](setup/vscode-wsl.md)も用意します。
