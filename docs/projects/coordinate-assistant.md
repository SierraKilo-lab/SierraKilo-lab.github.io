# Coordinate Assistant

矩形の端・中心などの座標取得と、矩形どうしの配置を計算するWindows向けツールです。

## ダウンロード・起動

[Coordinate Assistant 1.0.0をダウンロード（Windows x64・ZIP）](../downloads/coordinate-assistant/CoordinateAssistant-1.0.0-win-x64.zip)

Windows 10 / 11のx64向けです。ZIPを展開して `CoordinateAssistant.exe` を起動します。インストール、管理者権限、.NETの事前インストールは不要です。

## できること

- 矩形の左上・中央・右下など、9点のアンカーから座標を取得。
- 基準矩形に合わせた別の矩形の配置計算。
- 画面座標（Yが下向き）と数学座標（Yが上向き）の切り替え。
- オフセットの追加と、配置のプレビュー。
- X・Yのコピーと計算条件の履歴保存。

## 使い方

1. 「座標取得」または「配置計算」を選びます。
2. 基準矩形のX・Y、幅・高さを入力します。
3. 入力位置と取得先の位置を、3×3のアンカーから選びます。
4. 配置計算では、配置する矩形のサイズと位置合わせの点も指定します。
5. 結果とプレビューを確認し、X・Yをコピーします。

数値は半角・小数点 `.` で入力します。プレビューはホイールで拡大・縮小、左ドラッグで移動できます。

| キー | 操作 |
| --- | --- |
| `Ctrl+Shift+C` | X・Yをコピー |
| `Ctrl+R` | 計算条件をリセット |
| `Ctrl+H` | 履歴の表示切り替え |
| `Ctrl+S` | 履歴に保存 |
| `F2` | モード切り替え |
| `F3` | 座標系切り替え |

## 保存先と同梱資料

設定と履歴は `%LOCALAPPDATA%\CoordinateAssistant` に保存されます。通信・自動更新は行いません。

詳しい操作と検証範囲は、配布ZIPのREADMEと `TEST-REPORT.md` を参照してください。別PCやWindows 10での動作は、同梱の検証報告では未確認です。

## ソースコード

[ソースコード 1.0.0をダウンロード（ZIP）](../downloads/coordinate-assistant/CoordinateAssistant-1.0.0-source.zip)

ビルドにはWindows x64と.NET 10 SDKが必要です。手順はソースコード内のREADMEに記載しています。
