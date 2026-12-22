# Coordinate Assistant 1.0.0

Windows向けの二次元座標・矩形配置計算ユーティリティ。日本語WPF UI、decimal計算、オフライン動作。Windows 10 / 11 x64（.NET 10の対応OS範囲）が対象です。

## 起動

`artifacts/release/win-x64/CoordinateAssistant.exe` をダブルクリックします。配布用ZIPは `artifacts/CoordinateAssistant-1.0.0-win-x64.zip` です。ZIPを展開した場合は、展開先の `CoordinateAssistant.exe` を起動します。インストール・管理者権限・.NETの事前インストールは不要です。初回起動時、WPFネイティブライブラリが.NETの一時展開先へ展開されます。アプリは通信、テレメトリ、自動更新を行いません。

署名していない実行ファイルです。ソースおよび成果物の検証状況は [テスト報告](docs/TEST-REPORT.md) を参照してください。プロジェクトのライセンスは未指定です。

## 操作

1. 「座標取得」または「配置計算」を選びます。
2. 基準矩形のX・Y、幅・高さを入力し、入力座標が示す位置と取得先の位置をそれぞれ3×3のアンカーから選びます。
3. 配置計算では、配置矩形の幅・高さ、位置合わせする点、結果として出力する点を独立に指定します。
4. 必要ならオフセットを加えます。結果とプレビューは入力のたびに更新されます。
5. X・Yを個別またはまとめてコピーできます。一括形式はカンマ、括弧付き、タブ、改行から選べます。

画面座標はYが下向き、数学座標はYが上向きです。切り替えても入力数値は変わりません。幅200の矩形の右端は左端+200で、ピクセルインデックス補正は行いません。オフセットは選択中の座標系における座標差です。

数値は半角、ピリオド小数点で入力します。`.5`、`-.5`、`1.`も使えます。指数表記、桁区切り、単位付き、decimalで正確に保持できない入力は受け付けません。入力途中の `-` 等はそのまま保持し、計算・コピー・履歴保存を無効化します。座標取得中は非表示の配置サイズを検証しません。

プレビューはホイールで拡大・縮小、左ドラッグでパン、「全体表示」で復帰します。条件変更時は自動で全体表示します。青が基準、橙が配置矩形。番号と異なる大きさ・形状のマーカーで重なったアンカーも区別します。プレビュー上の移動は数値を変更しません。極端なサイズ差は表示上の制限を通知します。

「履歴に保存」で明示的に履歴を追加します。履歴一覧で項目を選び「入力を復元」、個別削除、全削除ができます。最大100件で、古いものから除外します。リセットは計算条件と最前面状態を初期化し、テーマ・コピー形式・ウィンドウ位置・履歴は保持します。

| キー | 操作 |
|---|---|
| Ctrl+Shift+C | XYコピー |
| Ctrl+L | 基準Xへフォーカス |
| Ctrl+R | リセット |
| Ctrl+H | 履歴を表示 / 閉じる |
| Ctrl+S | 履歴保存 |
| F2 | モード切り替え |
| F3 | 座標系切り替え |
| F4 | 最前面表示切り替え |
| アンカー内の矢印キー | 幾何学的に隣のアンカーを選択 |

Ctrl+Cは通常のテキストコピーです。結果欄は読み取り専用ですが、選択・水平スクロールして全桁を確認できます。

## 保存

`%LOCALAPPDATA%\CoordinateAssistant\settings.json` と `history.json` にスキーマバージョン付きJSONを保存します。設定は終了時、履歴は変更時に一時ファイルの書き込み・flush後に置換します。不正な設定は可能な範囲で項目単位に復元します。保存エラーは通知し、計算を継続します。無効な入力で終了した場合、数値は最後に正常計算できた状態を保存します。

## 開発・ビルド

Windows x64、.NET 10 SDKが必要です。通常は次のコマンドを実行します。

```powershell
dotnet restore
dotnet build -c Release
dotnet test -c Release
dotnet publish src/CoordinateAssistant.Desktop/CoordinateAssistant.Desktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -o artifacts/release/win-x64
```

この作業環境にはSDKをユーザー領域の `%LOCALAPPDATA%\CoordinateAssistant.Build\dotnet` に配置しました。PATHに追加していない場合は `& "$env:LOCALAPPDATA\CoordinateAssistant.Build\dotnet\dotnet.exe" build -c Release` のように実行できます。

CoreはWPFやファイルシステムに依存しません。DesktopはMVVM（INotifyPropertyChanged / ICommandを独自の小さな実装で使用）で、計算・入力文字列・描画・永続化を分離しています。アプリ名は `App.ProductName` とプロジェクトのAssemblyName、保存先識別子で管理しています。

実行時外部パッケージはありません。テストのみMicrosoft.NET.Test.Sdk 17.14.1（MIT）、xUnit 2.9.3（Apache-2.0）、xunit.runner.visualstudio 3.1.4（Apache-2.0）を使用します。SDK・Windows Desktop RuntimeはMicrosoftの.NET配布条件に従います。WPFの互換性を保つためトリミング・Native AOTは使用しません。

元仕様は [REQUIREMENTS.md](docs/REQUIREMENTS.md)、変更履歴は [CHANGELOG.md](CHANGELOG.md) にあります。
