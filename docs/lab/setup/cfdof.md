# CfdOFを用意する（任意）

[詰まったら](#troubleshooting)

## やり方

CfdOFはFreeCADの追加機能であり、OpenFOAMをコマンドで直接操作する場合は必須ではない。

FreeCADを起動して、Tools > Addon manager（ツール > アドオンマネージャー）を開く。

CfdOFを検索してインストールし、FreeCADを再起動する。

CfdOFワークベンチに切り替え、CfdOF > Open preferences（または編集 > 設定内のCfdOF）を開く。

OpenFOAMとParaViewの場所を確認する。既にインストール済みの場合は自動検出されることがある。

今回のWSL環境におけるOpenFOAMの場所は以下の通り。

```text
\\wsl.localhost\Ubuntu-24.04\opt\openfoam13
```

ParaViewはWindows側のインストール先にあるbinフォルダ内のparaview.exeを指定する。

Check dependenciesを実行する。

不足しているcfMeshやHiSAなどについては、使用する解析に応じて[公式の導入手順](https://github.com/jaheyns/CfdOF)に沿って設定する。

cfMesh・HiSAの追加には書き込み可能なOpenFOAM環境が必要になる場合がある。/opt配下全体の権限を変更するのではなく、公式手順を確認すること。

## 動作確認

FreeCADでCfdOFワークベンチが選択でき、設定画面が開けばアドオン本体の導入はOK。

実際に解析に使用する場合はCheck dependenciesで必要な依存関係を確認し、簡単なケースで計算ができることを確認する。

## なににつかうの？

- FreeCAD上での流体解析条件の設定
- メッシュ生成の補助
- OpenFOAMの解析ケースの生成と実行
- ParaViewとの連携

OpenFOAMの操作をGUIで行うための補助機能。

<a id="troubleshooting"></a>

## 詰まった？

- ワークベンチが表示されない場合はFreeCADを再起動する。
- OpenFOAMが検出されない場合は、Ubuntu上でfoamRunが実行できるか確認する。
- 対応するOpenFOAMのバージョンは[公式リポジトリ](https://github.com/jaheyns/CfdOF)を確認する。本資料はFoundation版13を前提としている。
- 依存関係のインストールが失敗する場合は、無理に進めずOpenFOAMを直接使用してもよい。
