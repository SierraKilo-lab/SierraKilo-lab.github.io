# ParaViewを用意する

[詰まったら](#troubleshooting)

## やり方

[公式サイト](https://www.paraview.org/download/)からWindows用の安定版をダウンロードする。

一般的なIntel・AMD搭載PCの場合は64bit版（AMD64またはx86_64）を選ぶ。通常の利用ではMPIの記載がないインストーラでよい。

ダウンロードしたインストーラを実行してインストールする。

今回はWindows側に導入する。OpenFOAMの導入時にUbuntu側にもParaViewが入る場合があるが、Windows版を使って構わない。

## 動作確認

ParaViewを起動する。

Sourcesから適当な形状（Sphereなど）を選び、Applyをクリックする。

画面に形状が表示されたらOK。

OpenFOAMの計算結果を確認したい場合は、Ubuntu上で解析ケースのディレクトリに移動して

```bash
touch result.foam
explorer.exe .
```

開いたエクスプローラーの場所を使い、Windows版ParaViewのFile > Openからresult.foamを選んでApplyをクリックする。

## なににつかうの？

- 解析結果の可視化
- 流速、圧力、温度などの分布の表示
- 流線や断面の表示
- グラフ、画像、アニメーションの作成

OpenFOAMで計算した結果を人間が見て分かる形にするために使う。

解析ケースと計算結果が保存されていれば、可視化のために毎回計算をやり直す必要はない。ただし計算ログだけでは流れ場を再現できない。

<a id="troubleshooting"></a>

## 詰まった？

- .foamが開けない場合は、解析ケース直下に作成されているか確認する。
- メッシュや解析結果が見えない場合はApplyを押したか、constant/polyMeshや結果の時刻ディレクトリが存在するか確認する。
- WSLへのパスが開けない場合は、解析ケース全体をWindows側の作業フォルダへコピーして読み込む。

[公式ドキュメント](https://docs.paraview.org/en/latest/Tutorials/SelfDirectedTutorial/basicUsage.html)
