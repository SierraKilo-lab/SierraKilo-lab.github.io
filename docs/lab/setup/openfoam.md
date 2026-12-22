# OpenFOAMを用意する

[詰まったら](#troubleshooting)

## やり方

Ubuntu 24.04 LTSにOpenFOAM Foundation版13を導入する。

Ubuntuを起動して、以下を順番に実行する。

```bash
sudo apt update
sudo apt install -y wget software-properties-common
```

OpenFOAMの配布元を追加する。

```bash
sudo sh -c "wget -O - https://dl.openfoam.org/gpg.key > /etc/apt/trusted.gpg.d/openfoam.asc"
sudo add-apt-repository "http://dl.openfoam.org/ubuntu main dev"
sudo apt update
sudo apt install -y openfoam13
```

初めてOpenFOAMを導入する場合の手順である。既に別バージョンを導入している場合は、[公式の手順](https://openfoam.org/download/13-ubuntu/)を確認すること。

インストールが終わったら

```bash
nano ~/.bashrc
```

ファイルの末尾に以下の1行を追加する。既に別バージョンのOpenFOAMを読み込む行がある場合は、その行をコメントアウトする。

```bash
source /opt/openfoam13/etc/bashrc
```

Ctrl+O、Enterで保存し、Ctrl+Xで終了する。

```bash
source ~/.bashrc
```

## 動作確認

Ubuntu上で

```bash
echo "$WM_PROJECT_VERSION"
foamRun -help
```

バージョンが13と表示され、foamRunのヘルプが表示されたらOK。

実際に計算できるか確認する場合は、付属チュートリアルを新しい作業フォルダにコピーする。

```bash
mkdir -p "$FOAM_RUN"
cd "$(mktemp -d "$FOAM_RUN/setup-test.XXXXXX")"
cp -r "$FOAM_TUTORIALS/incompressibleFluid/pitzDailySteady" .
cd pitzDailySteady
blockMesh
foamRun
```

各コマンドが重大なエラーなく完了すれば、基本的な解析環境の動作確認ができる。

最後に以下を実行しておくと、後でParaViewから結果を読み込める。

```bash
touch result.foam
explorer.exe .
```

## なににつかうの？

- 流体の数値解析
- メッシュの生成
- 流速・圧力・温度などの計算
- 解析結果の出力

今回使用する環境の中核となるソフトウェア。

OpenFOAMにはFoundation版とOpenCFD版があり、それぞれバージョン名やコマンド、設定ファイルの仕様が異なる。

<a id="troubleshooting"></a>

## 詰まった？

- foamRunが見つからない場合は `source /opt/openfoam13/etc/bashrc` を実行する。
- パッケージが見つからない場合はリポジトリの追加と `sudo apt update` の結果を確認する。
- 依存関係でエラーが出る場合は公式ページのInstallation Problemsを確認する。

[公式の導入手順](https://openfoam.org/download/13-ubuntu/)
