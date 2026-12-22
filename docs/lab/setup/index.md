# 環境構築

Windows上でOpenFOAMを使用するために必要な環境を構築する。

本資料はUbuntu 24.04 LTSとOpenFOAM Foundation版13を前提とする。

## 用意するもの

以下の順番で導入する。

1. [Python](python.md)
2. [WSL2](wsl2.md)
3. [Ubuntu](ubuntu.md)
4. [OpenFOAM](openfoam.md)
5. [ParaView](paraview.md)
6. [FreeCAD](freecad.md)

Pythonは解析結果の加工や補助プログラム等に使用する。OpenFOAMで基本的な解析を行うためにWindows側のPythonは必須ではない。

## 必要に応じて用意するもの

- [CfdOF](cfdof.md)
- [Visual Studio Code](vscode.md)
- [VS CodeのWSL拡張機能](vscode-wsl.md)

OpenFOAMを直接操作する場合、CfdOFは必須ではない。テキストエディタについても任意のものを使用してよい。

## 補足

導入手順は公式資料をもとに整理したもの。実際の動作環境によっては手順が異なる場合がある。

研究室で使用しているバージョンが指定されている場合は、そのバージョンに合わせること。
