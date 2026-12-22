# Software Requirements Specification & Implementation Directive

## 0. 実装指示

本仕様書に従い、Windows向けの独立したデスクトップアプリケーションを設計・実装せよ。

本タスクの目的は、設計案やサンプルコードの提示ではなく、実際にビルド・起動・使用可能なソフトウェア一式の完成である。

実装難易度、実装者の習熟度、ソースコード量の削減を主要な選定基準としてはならない。以下の品質特性を優先すること。

1. 計算結果の正確性
2. 動作の信頼性
3. 操作性
4. 保守性
5. 拡張性
6. Windowsとの親和性
7. 実行時の軽量性
8. 外観の品質

明示的な要求に反しない範囲で、細部の設計判断は実装者に委任する。

未実装機能、ダミーボタン、疑似コード、TODOによる必須機能の代替を禁止する。

---

# 1. Project Information

| Property | Value |
|---|---|
| Project Name | Coordinate Assistant |
| Application Name | Coordinate Assistant |
| Internal Identifier | CoordinateAssistant |
| Initial Version | 1.0.0 |
| Application Type | Desktop Utility |
| Target Platform | Windows 10 / Windows 11（対応OSビルドは.NETのサポート範囲に従う） |
| Target Architecture | x64 |
| Primary Language | C# |
| Runtime | .NET 10 LTS |
| GUI Framework | WPF |
| UI Definition | XAML |
| Architecture | MVVM |
| UI Language | Japanese |
| Source Code Language | English |
| Network Requirement | None |
| Administrator Privileges | Not Required |
| License | 未指定 |

アプリケーション名は暫定名称であり、容易に変更可能な構造とする。

---

# 2. Purpose

本アプリケーションは、CAD、画像編集、ゲーム開発、GUI設計、DTP等における二次元座標計算および矩形オブジェクトの位置合わせを支援するユーティリティである。

主目的は以下の2点である。

- 既知の座標およびサイズから、オブジェクト上の指定点の座標を算出する。
- 既存オブジェクトの指定点に別のオブジェクトを位置合わせするために必要な配置座標を算出する。

本アプリケーションはCADソフトウェアそのものではない。外部アプリケーションの隣で常用する独立した補助電卓として設計する。

外部アプリケーションとの直接連携は初期バージョンの対象外とする。

---

# 3. Scope

## 3.1 Supported Geometry

初期バージョンでは以下をサポートする。

- 二次元空間
- 軸に平行な矩形（Axis-Aligned Rectangle）
- 整数座標
- 小数座標
- 正および負の座標
- 正の幅および高さ
- 複数の座標系
- 矩形上の9種類のアンカーポイント
- 独立したX・Y方向のオフセット

矩形は連続的な幾何学領域として扱う。

幅200の矩形について、左端がX=0であれば右端はX=200とする。画像のピクセルインデックスを想定したX=199への補正を行ってはならない。

## 3.2 Out of Scope

以下は初期バージョンでは実装不要とする。

- 三次元座標
- 回転矩形
- 円、楕円、多角形
- CADファイルの読み込み
- 外部アプリケーションへの座標の直接入力
- 複数オブジェクトの一括配置
- 単位変換
- 衝突判定
- 物理シミュレーション
- クラウド同期
- アカウント認証

将来的な拡張を妨げない構造とすること。ただし、未確定の将来要件に備えた過剰な抽象化は避ける。

---

# 4. Terminology

| Identifier | Definition |
|---|---|
| ReferenceObject | 基準となる既存矩形 |
| PlacementObject | 新しく配置する矩形 |
| InputAnchor | 入力座標が示す基準矩形上の位置 |
| TargetAnchor | 座標取得または配置先となる基準矩形上の位置 |
| AlignmentAnchor | 配置先に一致させる配置矩形上の位置 |
| OutputAnchor | 最終的に出力する配置矩形上の位置 |
| CoordinateSystem | X・Y軸の正方向を定義する座標系 |
| Offset | 取得点または配置先に加算する座標差 |
| ResultPoint | 最終的な計算結果 |

InputAnchor、TargetAnchor、AlignmentAnchor、OutputAnchorは互いに独立した概念である。

これらを単一の設定値として扱ってはならない。

座標系の原点とオブジェクトのアンカーポイントも別の概念として扱う。

---

# 5. Coordinate System

## 5.1 Supported Coordinate Systems

### Screen Coordinate System

- X軸正方向：右
- Y軸正方向：下
- Y方向係数：+1

画像編集、GUI設計等での使用を想定する。

### Cartesian Coordinate System

- X軸正方向：右
- Y軸正方向：上
- Y方向係数：-1

一般的な二次元CAD、数学等での使用を想定する。

## 5.2 Coordinate System Representation

内部的には次の方向係数を使用する。

- sx = +1
- sy = +1 or -1

初期バージョンではX軸正方向を右方向に固定する。

座標系の変更は、入力された数値を保持したまま、その数値の幾何学的解釈を変更する操作とする。

座標系の切り替え時に、ユーザーが入力した座標を自動反転、変換、上書きしてはならない。

---

# 6. Anchor System

矩形の左上を基準とした正規化ローカル座標を使用する。

座標系にかかわらず、アンカーの名称は画面上の幾何学的位置を意味する。

| Identifier | Japanese Label | u | v |
|---|---|---:|---:|
| TopLeft | 左上 | 0 | 0 |
| TopCenter | 上中央 | 0.5 | 0 |
| TopRight | 右上 | 1 | 0 |
| MiddleLeft | 左中央 | 0 | 0.5 |
| Center | 中央 | 0.5 | 0.5 |
| MiddleRight | 右中央 | 1 | 0.5 |
| BottomLeft | 左下 | 0 | 1 |
| BottomCenter | 下中央 | 0.5 | 1 |
| BottomRight | 右下 | 1 | 1 |

アンカーを列挙型または同等の型安全なデータ構造として実装する。

アンカーごとに異なる計算式をハードコードしてはならない。

正規化係数と共通計算式を使用し、すべての組み合わせを統一的に処理すること。

---

# 7. Functional Requirements

## FR-001: Point Calculation

### Description

基準矩形上の任意のアンカーポイントの座標を算出する。

### Input

| Field | Type | Required |
|---|---|---|
| ReferenceX | decimal | Yes |
| ReferenceY | decimal | Yes |
| ReferenceWidth | decimal | Yes |
| ReferenceHeight | decimal | Yes |
| CoordinateSystem | enum | Yes |
| InputAnchor | enum | Yes |
| TargetAnchor | enum | Yes |
| OffsetX | decimal | Yes |
| OffsetY | decimal | Yes |

OffsetXおよびOffsetYの初期値は0とする。

### Output

- ResultX
- ResultY

### Example

Input:

- ReferenceX = 0
- ReferenceY = 0
- ReferenceWidth = 200
- ReferenceHeight = 400
- InputAnchor = TopLeft
- TargetAnchor = Center
- CoordinateSystem = Screen
- OffsetX = 0
- OffsetY = 0

Expected Output:

- ResultX = 100
- ResultY = 200

---

## FR-002: Placement Calculation

### Description

基準矩形の指定アンカーポイントと、配置矩形の指定アンカーポイントを一致させる。

配置後の矩形について、指定されたOutputAnchorの座標を算出する。

### Input

FR-001の全入力項目に加えて、以下を要求する。

| Field | Type | Required |
|---|---|---|
| PlacementWidth | decimal | Yes |
| PlacementHeight | decimal | Yes |
| AlignmentAnchor | enum | Yes |
| OutputAnchor | enum | Yes |

### Output

- TargetX
- TargetY
- ResultX
- ResultY

TargetXおよびTargetYは、オフセット適用後の実際の位置合わせ先を示す。

ResultXおよびResultYは、配置矩形のOutputAnchorを示す。

ユーザーに対する主要な出力はResultXおよびResultYとする。

### Example

Reference Object:

- Position = (0, 0)
- Size = (200, 400)
- InputAnchor = TopLeft
- TargetAnchor = Center

Placement Object:

- Size = (100, 100)
- AlignmentAnchor = Center
- OutputAnchor = TopLeft

CoordinateSystem = Screen

Expected Output:

- TargetPoint = (100, 200)
- ResultPoint = (50, 150)

---

## FR-003: Independent Anchor Selection

以下のアンカーをそれぞれ独立して選択可能とする。

- InputAnchor
- TargetAnchor
- AlignmentAnchor
- OutputAnchor

全9種類のアンカーをすべての選択項目で使用可能とする。

例として、基準矩形の右中央に配置矩形の左中央を合わせることで、矩形同士を水平に隣接させることができる。

矩形同士の包含、重複、隣接、分離を理由として入力を拒否してはならない。

---

## FR-004: Offset

X方向およびY方向に任意のオフセットを指定可能とする。

オフセットは選択中の座標系における座標差である。

- Screen座標系でOffsetY=10の場合、下方向に10移動する。
- Cartesian座標系でOffsetY=10の場合、上方向に10移動する。

オフセットはTargetAnchorの座標算出後、配置計算の前に適用する。

座標取得モードにおいても使用可能とする。

---

## FR-005: Automatic Calculation

入力項目の変更に伴い、計算結果およびプレビューを自動更新する。

計算実行ボタンの押下を必須としてはならない。

以下のすべてを再計算トリガーとする。

- 数値入力の変更
- アンカーの変更
- 座標系の変更
- 動作モードの変更
- オフセットの変更
- リセット
- 履歴からの入力復元

入力途中に一時的に無効な文字列が存在することを許容する。

入力状態が無効である場合は、以前の結果を現在の有効な結果として表示してはならない。

---

## FR-006: Copy Result

以下のコピー操作を提供する。

- ResultXの個別コピー
- ResultYの個別コピー
- ResultX、ResultYの一括コピー

一括コピーの既定形式は以下とする。

`50, 150`

追加形式として以下を選択可能とする。

- `50,150`
- `(50, 150)`
- XとYをタブで区切る形式
- XとYを改行で区切る形式

コピー文字列には単位、桁区切り、ラベルを含めない。

計算結果が無効である場合、コピー操作を無効化する。

コピー成功時は非モーダルの短い通知を表示する。

クリップボードの一時的な使用不能等による例外でアプリケーションが終了してはならない。

---

## FR-007: Reset

入力値、アンカー、オフセットを既定値に戻す機能を提供する。

初期値は以下のとおりとする。

| Property | Default Value |
|---|---|
| CalculationMode | Point |
| CoordinateSystem | Screen |
| ReferenceX | 0 |
| ReferenceY | 0 |
| ReferenceWidth | 200 |
| ReferenceHeight | 400 |
| InputAnchor | TopLeft |
| TargetAnchor | Center |
| PlacementWidth | 100 |
| PlacementHeight | 100 |
| AlignmentAnchor | Center |
| OutputAnchor | TopLeft |
| OffsetX | 0 |
| OffsetY | 0 |
| AlwaysOnTop | False |

計算内容のリセットによって、テーマ、ウィンドウ位置、コピー形式、計算履歴等を削除してはならない。

---

## FR-008: Always On Top

ウィンドウの最前面表示を有効化・無効化できること。

WPF Window.Topmostまたは同等の機能を使用する。

現在の状態をピンアイコン等によって識別可能とする。

---

## FR-009: Persistent Settings

以下の設定を永続化する。

- ウィンドウ位置
- ウィンドウサイズ
- ウィンドウ表示状態
- 最前面表示状態
- テーマ
- 座標系
- 動作モード
- 各アンカー設定
- コピー形式
- 最後の正常な入力値

保存形式はJSONとする。

保存場所は以下を基本とする。

`%LOCALAPPDATA%\CoordinateAssistant\settings.json`

管理者権限を必要とする場所への書き込みを禁止する。

設定ファイルにはスキーマバージョンを含める。

破損、不正値、旧バージョン、ファイル不存在の場合にも起動可能とする。

可能な範囲で正常な設定のみを復元し、復元不能な設定は既定値に戻す。

画面構成の変更等により保存されたウィンドウ位置が全モニターの表示領域外にある場合は、現在使用可能な表示領域へ移動する。

---

## FR-010: Calculation History

ユーザーが明示的に保存した計算条件および計算結果を履歴として保持する。

リアルタイム再計算のたびに履歴を生成してはならない。

履歴には以下を含める。

- 保存日時
- 動作モード
- 座標系
- 全入力値
- 全アンカー設定
- オフセット
- 計算結果

履歴から全入力状態を復元できること。

個別削除および全削除を提供する。

最大保持件数は100件とする。

上限を超えた場合は最も古い履歴から削除する。

保存場所：

`%LOCALAPPDATA%\CoordinateAssistant\history.json`

履歴保存失敗によって通常の計算機能が使用不能になってはならない。

---

# 8. Mathematical Specification

すべての計算は以下の定義に従うこと。

## 8.1 Variables

Reference Object:

- x: ReferenceX
- y: ReferenceY
- W: ReferenceWidth
- H: ReferenceHeight

Placement Object:

- w: PlacementWidth
- h: PlacementHeight

Normalized Anchor Coordinates:

- a = (au, av): InputAnchor
- b = (bu, bv): TargetAnchor
- c = (cu, cv): AlignmentAnchor
- d = (du, dv): OutputAnchor

Axis Direction:

- sx = 1
- sy = 1 for Screen
- sy = -1 for Cartesian

Offset:

- ox: OffsetX
- oy: OffsetY

## 8.2 Anchor Position Calculation

オフセット適用前の基準矩形の指定アンカー座標：

```text
AnchorX = x + sx * W * (bu - au)
AnchorY = y + sy * H * (bv - av)
```

実際の取得点または配置先：

```text
TargetX = AnchorX + ox
TargetY = AnchorY + oy
```

## 8.3 Point Calculation

```text
ResultX = TargetX
ResultY = TargetY
```

## 8.4 Placement Calculation

```text
ResultX = TargetX + sx * w * (du - cu)
ResultY = TargetY + sy * h * (dv - cv)
```

## 8.5 Reference Rectangle Top-Left Position

プレビュー等で必要となる基準矩形の左上座標：

```text
ReferenceLeftX = x - sx * W * au
ReferenceTopY  = y - sy * H * av
```

## 8.6 Placement Rectangle Top-Left Position

```text
PlacementLeftX = TargetX - sx * w * cu
PlacementTopY  = TargetY - sy * h * cv
```

## 8.7 Invariants

以下の条件を満たすこと。

```text
InputAnchor == TargetAnchor AND Offset == (0, 0)
    => ResultPoint == InputPoint
```

上記はPoint Calculationに適用する。

```text
AlignmentAnchor == OutputAnchor
    => ResultPoint == TargetPoint
```

上記はPlacement Calculationに適用する。

配置矩形のAlignmentAnchorの座標を計算した場合、decimalの表現可能精度の範囲内でTargetPointと一致しなければならない。

---

# 9. Numerical Requirements

## NR-001: Numeric Type

計算エンジンの数値型はSystem.Decimalを基本とする。

System.SingleおよびSystem.Doubleを主要な座標計算に使用してはならない。

WPFの描画座標等、描画処理で必要な場合に限りSystem.Doubleへ変換してよい。

描画処理による丸め誤差を計算エンジンへ逆流させてはならない。

## NR-002: Valid Range

- X座標：decimalの表現可能範囲内
- Y座標：decimalの表現可能範囲内
- Width：0より大きいdecimal
- Height：0より大きいdecimal
- OffsetX：decimalの表現可能範囲内
- OffsetY：decimalの表現可能範囲内

入力自体が有効であっても演算結果または中間演算がdecimalの表現可能範囲を超える場合は、計算不能として処理する。

OverflowExceptionによる異常終了を禁止する。

## NR-003: Precision

整数への自動変換を禁止する。

不要な中間丸めを禁止する。

decimalの有限精度に由来する不可避の丸めは許容するが、別途固定小数点桁数への丸めを行ってはならない。

数学的に任意精度の演算が可能であるとみなしてはならない。

## NR-004: Number Formatting

表示およびコピー時は以下を満たすこと。

- 不要な末尾の0を除去する。
- 不要な小数点を除去する。
- 負の0は0として表示する。
- 桁区切りを使用しない。
- 指数表記を原則として使用しない。
- 小数点はピリオドを使用する。
- decimalとして保持されている精度を不必要に失わない。

例：

| Internal Value | Display Value |
|---|---|
| 100.0000 | 100 |
| 0.12500 | 0.125 |
| -0.0000 | 0 |
| -150.5000 | -150.5 |

カルチャ依存による数値解釈の変化を防止する。

入力の解析およびコピー形式にはInvariantCultureを基本として使用する。

---

# 10. Input Validation

## 10.1 Accepted Input

- ASCII数字
- 先頭の正負符号
- 小数点1個
- 文字列前後の空白

例：

```text
100
-100
+100
0.25
-0.25
.5
-.5
1.
```

## 10.2 Rejected Input

```text
NaN
Infinity
1e10
1,000
12abc
1.2.3
--10
```

指数表記、桁区切り、単位付き入力は初期バージョンでは非対応とする。

decimalの表現可能精度を超える入力は、解析時の暗黙の丸めによって別の数値として受け入れてはならない。必要に応じて入力文字列と解析結果を比較して検証する。

## 10.3 Intermediate Input States

以下のような入力途中の状態を許容する。

```text
(empty)
-
+
.
-.
+.
```

これらは有効な数値として扱わない。

入力の途中でテキストを強制修正したり、0で上書きしたりしてはならない。

## 10.4 Invalid State Behavior

無効な入力が存在する場合：

1. 対象入力欄にエラー状態を表示する。
2. 問題の内容を日本語で表示する。
3. 計算結果を無効状態にする。
4. コピー機能を無効化する。
5. 履歴保存機能を無効化する。
6. プレビューを無効状態にする。
7. アプリケーションの操作は継続可能とする。

PointモードではPlacement Objectの入力項目を検証対象から除外する。

非表示の入力項目が原因で現在のモードの計算を妨げてはならない。

---

# 11. User Interface Requirements

## UI-001: General Design

技術者向けの実用的なデスクトップユーティリティとして設計する。

- コンパクト
- 視認性が高い
- 情報密度が適切
- 装飾よりも操作性を優先
- 過度な余白を避ける
- 不必要なアニメーションを使用しない
- 一般的なWindowsの操作体系と整合させる

メイン機能を単一のウィンドウ内に配置する。

基本的な計算に複数のダイアログを経由させてはならない。

## UI-002: Main Window Layout

推奨構成：

```text
+-------------------------------------------------------+
| Coordinate Assistant              Pin  Settings       |
+-------------------------------------------------------+
| Point Calculation / Placement Calculation             |
| Coordinate System                                     |
+-----------------------------+-------------------------+
| Reference Object            |                         |
| X           Y               |                         |
| Width       Height          |                         |
|                             |                         |
| Input Anchor                |                         |
| [ ][ ][ ]                   |                         |
| [ ][ ][ ]                   |       Live Preview      |
| [ ][ ][ ]                   |                         |
|                             |                         |
| Target Anchor               |                         |
| [ ][ ][ ]                   |                         |
| [ ][ ][ ]                   |                         |
| [ ][ ][ ]                   |                         |
|                             |                         |
| Placement Object            |                         |
| Width       Height          |                         |
| Alignment / Output Anchors  |                         |
| Offset X    Offset Y         |                         |
+-----------------------------+-------------------------+
| Result X                  Result Y                    |
| [50               ]       [150              ]         |
| Copy X     Copy Y     Copy XY     Save History         |
+-------------------------------------------------------+
| Status                                      Reset     |
+-------------------------------------------------------+
```

これは構造を示すものであり、厳密なピクセル配置の指定ではない。

実際のレイアウトはWPFのレイアウト機構を適切に使用して構築すること。

## UI-003: Anchor Selector

アンカー選択には専用の3×3グリッド型コントロールを使用する。

```text
TL  TC  TR
ML   C  MR
BL  BC  BR
```

各セルの配置は、実際の矩形上のアンカー位置と一致させる。

必須要件：

- 選択中のセルを明確に強調する。
- マウスで選択可能とする。
- キーボードで選択可能とする。
- ツールチップに日本語名称を表示する。
- フォーカス状態を識別可能とする。
- 選択状態を色だけに依存させない。
- アクセシビリティ用の名称を設定する。

InputAnchor、TargetAnchor、AlignmentAnchor、OutputAnchorは共通の再利用可能なコントロールを使用すること。

## UI-004: Calculation Mode

以下の2モードを容易に切り替え可能とする。

- 座標取得
- 配置計算

PointモードではPlacement Object関連の項目を非表示とする。

モード切り替え時に既存の入力値を消去してはならない。

## UI-005: Result Display

最終結果のX座標およびY座標を最も視認しやすい位置に表示する。

- 大きめの文字
- 読み取り専用
- 数値の選択が可能
- 長い数値への対応
- コピー機能への即時アクセス
- 現在の出力アンカー名の表示

文字列が表示領域を超える場合、数値の一部を永久に確認不能とする省略を行ってはならない。

## UI-006: Theme

以下をサポートする。

- System
- Light
- Dark

System選択時はWindowsのテーマ設定に追従する。

テーマ色、余白、文字サイズ等はResourceDictionary等によって管理する。

個別のUI要素にテーマ色を無秩序にハードコードしないこと。

## UI-007: Window Behavior

- ウィンドウサイズ変更に対応する。
- 最小サイズを設定する。
- 小さなウィンドウでも主要操作が失われないようにする。
- 必要に応じてスクロールを許容する。
- 高DPI環境に対応する。
- マルチモニター環境に対応する。
- 最前面表示を切り替え可能とする。
- Windows標準のウィンドウ操作を維持する。

## UI-008: Keyboard Shortcuts

| Shortcut | Action |
|---|---|
| Ctrl+Shift+C | X、Yの一括コピー |
| Ctrl+L | ReferenceXへのフォーカス移動 |
| Ctrl+R | 計算内容のリセット |
| Ctrl+H | 履歴画面の表示 |
| Ctrl+S | 現在の計算の履歴保存 |
| F2 | 動作モードの切り替え |
| F3 | 座標系の切り替え |
| F4 | 最前面表示の切り替え |

Ctrl+Cはテキスト入力欄等の標準コピー操作を阻害してはならない。

上記ショートカットはアプリケーション内で有効とする。

OS全体で動作するグローバルホットキーの登録は初期バージョンの必須要件としない。

---

# 12. Preview System

## PV-001: Real-Time Rendering

計算条件に応じて矩形、アンカー、座標軸等を描画する。

WPF Canvas、DrawingVisual、FrameworkElementによる独自描画等から適切な方式を選定する。

プレビューは計算エンジンの結果を可視化するものであり、計算結果の生成元ではない。

## PV-002: Rendering Elements

基準矩形：

- 矩形境界
- 中心線
- InputAnchor
- TargetAnchor
- 必要に応じて幅、高さ、座標ラベル

配置矩形：

- 矩形境界
- AlignmentAnchor
- OutputAnchor
- 必要に応じて幅、高さ、座標ラベル

その他：

- オフセット適用前の点と適用後の点
- 座標軸の正方向を示すインジケーター
- オブジェクトとマーカーの凡例

異なる種類のアンカーが同じ位置に存在する場合、単純な完全重複によって片方の情報を失わない描画方法を採用する。

## PV-003: Aspect Ratio

X方向とY方向で同一の描画倍率を使用する。

矩形の縦横比を維持する。

利用可能な描画領域に合わせるために矩形を縦方向または横方向だけ伸縮してはならない。

## PV-004: Auto Fit

基準矩形、配置矩形、表示対象のアンカーポイントを包含する描画範囲を求める。

余白を確保したうえで、描画範囲全体が可能な限りプレビュー領域内に収まる倍率を選択する。

原則として絶対座標の原点を常に描画範囲に含める必要はない。

絶対座標が極端に大きい場合でも、矩形のローカルな位置関係を維持する。

## PV-005: Coordinate Transformation

ワールド座標系とWPF描画座標系を明確に分離する。

一般的な変換は以下のとおりとする。

```text
ScreenX = TranslateX + Scale * (WorldX - WorldOriginX)

ScreenY = TranslateY
        + Scale * sy * (WorldY - WorldOriginY)
```

大きな絶対座標同士をdoubleへ変換してから減算すると精度を失う可能性があるため、可能な限りローカル座標へ変換してからdoubleへ変換する。

極端なサイズ差や描画可能範囲の制限によって正確な可視化が困難な場合は、描画のみを制限し、その旨を表示する。

プレビューの制限を理由として正常な計算結果を無効化してはならない。

## PV-006: Zoom and Pan

- マウスホイールによる拡大・縮小
- ドラッグによるパン
- 全体表示へのリセット

を提供する。

入力条件の変更時はAuto Fitを基本動作とする。

ユーザーによるズーム・パンは数値入力および計算結果に影響してはならない。

---

# 13. Architecture Requirements

## AR-001: Solution Structure

推奨構成：

```text
CoordinateAssistant/
├── CoordinateAssistant.sln
├── Directory.Build.props
├── README.md
├── CHANGELOG.md
├── .gitignore
├── docs/
│   └── REQUIREMENTS.md
├── src/
│   ├── CoordinateAssistant.Core/
│   │   ├── Geometry/
│   │   ├── Models/
│   │   ├── Calculators/
│   │   ├── CoordinateSystems/
│   │   └── Validation/
│   └── CoordinateAssistant.Desktop/
│       ├── Views/
│       ├── ViewModels/
│       ├── Controls/
│       ├── Services/
│       ├── Converters/
│       ├── Resources/
│       ├── Themes/
│       └── App.xaml
└── tests/
    └── CoordinateAssistant.Core.Tests/
```

実装上の合理的な理由がある場合、ディレクトリ構成の調整を許容する。

## AR-002: Dependency Direction

```text
Desktop --> Core
Tests   --> Core
```

CoreからDesktopへの依存を禁止する。

CoreはWPF、Windows API、UIコントロール、クリップボード、ファイルシステム等に依存してはならない。

## AR-003: Domain Model

以下に相当する型を定義する。

- Point2D
- Size2D
- Rectangle2D
- NormalizedAnchor
- AnchorPosition
- CoordinateSystem
- CalculationMode
- PointCalculationRequest
- PointCalculationResult
- PlacementCalculationRequest
- PlacementCalculationResult
- ValidationResult

可能な範囲で不変データ型を使用する。

不正なサイズを持つ矩形を正常なドメインオブジェクトとして扱わないこと。

## AR-004: Calculation Engine

計算処理は副作用を持たない関数または同等のサービスとして設計する。

同一入力に対して同一出力を返すこと。

ViewModel、UIコントロール、グローバル状態への依存を禁止する。

計算処理をコードビハインドに直接実装してはならない。

## AR-005: MVVM

CommunityToolkit.Mvvmの使用を推奨する。

以下を適切に利用する。

- ObservableObject
- ObservableProperty
- RelayCommand
- INotifyPropertyChanged

入力文字列と解析済み数値は別の状態として管理する。

再計算処理を必要以上に重複実行しないこと。

プロパティ変更通知による無限再帰を防止する。

UI固有の描画処理、フォーカス制御等については、合理的な範囲でコードビハインドを許容する。

## AR-006: External Dependencies

外部ライブラリの導入は必要性に基づいて判断する。

不要な大型UIフレームワーク、WebView、ブラウザランタイム等を導入してはならない。

外部ライブラリのバージョンを明示し、互換性および配布条件を確認する。

---

# 14. Non-Functional Requirements

## NFR-001: Performance

座標計算自体は極めて軽量であるため、通常の入力操作に対して体感上即時に反応すること。

性能目標：

| Metric | Target |
|---|---|
| Single Calculation | 1 ms以内 |
| Input-to-UI Update | 通常50 ms以内 |
| Cold Startup | 一般的なSSD搭載PCで3秒以内 |
| Idle CPU Usage | 継続的なポーリング等による不要なCPU消費がないこと |

上記は性能目標であり、測定環境と結果を区別して記録する。

未計測の性能を達成済みと報告してはならない。

## NFR-002: Reliability

以下を理由として異常終了してはならない。

- 不正な数値入力
- 入力途中の不完全な文字列
- 数値オーバーフロー
- 設定ファイル破損
- 設定ファイル不存在
- 保存先へのアクセス拒否
- クリップボード使用不能
- ウィンドウの急激なサイズ変更
- DPI変更
- 極端な描画倍率

例外を無条件に握り潰してはならない。

正常動作の継続が可能な場合は継続し、必要に応じてエラーの内容を通知する。

## NFR-003: Security and Privacy

- オフラインで動作する。
- テレメトリを送信しない。
- 自動更新通信を行わない。
- 外部サーバーへの通信を要求しない。
- 管理者権限を要求しない。
- 入力文字列をコードとして実行しない。
- 不必要なOS設定やレジストリの変更を行わない。
- 入力内容をユーザーが明示的に許可していない外部へ送信しない。

## NFR-004: Maintainability

- 意味の明確な英語識別子を使用する。
- Nullable Reference Typesを有効化する。
- マジックナンバーを必要に応じて定数化する。
- 重複した計算ロジックを排除する。
- データ解析、計算、描画、永続化を分離する。
- 公開APIおよび非自明な処理に適切なコメントを記述する。
- 不要なコメントや過剰な抽象化を避ける。
- コンパイラ警告のないビルドを目標とする。

## NFR-005: Persistence Reliability

設定および履歴の保存時には、一時ファイルへの書き込み後に置換する等、書き込み途中の破損を可能な範囲で防止する。

永続化失敗時はユーザーへ通知し、計算機能は維持する。

---

# 15. Testing Requirements

テストフレームワークにはxUnitを使用する。

## 15.1 Mandatory Acceptance Cases

以下では、特記のない限りScreen座標系、Offset=(0,0)とする。

### Point Calculation

| ID | Input Position | Size | Input Anchor | Target Anchor | Expected |
|---|---|---|---|---|---|
| T001 | (0,0) | (200,400) | TL | C | (100,200) |
| T002 | (0,0) | (200,400) | TL | BR | (200,400) |
| T003 | (100,200) | (200,400) | C | TL | (0,0) |
| T004 | (100,200) | (200,400) | C | BR | (200,400) |
| T005 | (-50,-100) | (200,400) | TL | C | (50,100) |
| T006 | (0.1,0.2) | (0.2,0.4) | TL | C | (0.2,0.4) |
| T007 | (0,0) | (1,1) | TL | C | (0.5,0.5) |
| T008 | (100,200) | (200,400) | BR | TL | (-100,-200) |

### Cartesian Coordinate System

| ID | Input Position | Size | Input Anchor | Target Anchor | Expected |
|---|---|---|---|---|---|
| T009 | (0,0) | (200,400) | BL | C | (100,200) |
| T010 | (0,0) | (200,400) | TL | C | (100,-200) |
| T011 | (0,0) | (200,400) | BL | TR | (200,400) |
| T012 | (100,200) | (200,400) | C | TL | (0,400) |

### Placement Calculation

共通の基準矩形：

- Position = (0,0)
- Size = (200,400)
- InputAnchor = TL
- CoordinateSystem = Screen

| ID | Target | Placement Size | Alignment | Output | Expected |
|---|---|---|---|---|---|
| T013 | C | (100,100) | C | TL | (50,150) |
| T014 | C | (100,100) | C | C | (100,200) |
| T015 | MR | (100,100) | ML | TL | (200,150) |
| T016 | ML | (100,100) | MR | TL | (-100,150) |
| T017 | BC | (100,100) | TC | TL | (50,400) |
| T018 | TC | (100,100) | BC | TL | (50,-100) |
| T019 | C | (400,600) | C | TL | (-100,-100) |
| T020 | BR | (100,100) | BR | TL | (100,300) |
| T021 | C | (100,100) | C | BR | (150,250) |
| T022 | TR | (100,100) | TL | TL | (200,0) |

### Cartesian Placement

T023:

```text
ReferencePosition = (0,0)
ReferenceSize = (200,400)
InputAnchor = BL
TargetAnchor = C
PlacementSize = (100,100)
AlignmentAnchor = C
OutputAnchor = BL
CoordinateSystem = Cartesian

Expected = (50,150)
```

T024:

```text
ReferencePosition = (0,0)
ReferenceSize = (200,400)
InputAnchor = BL
TargetAnchor = C
PlacementSize = (100,100)
AlignmentAnchor = C
OutputAnchor = TL
CoordinateSystem = Cartesian

Expected = (50,250)
```

### Offset

T025:

```text
ReferencePosition = (0,0)
ReferenceSize = (200,400)
InputAnchor = TL
TargetAnchor = C
Offset = (10,-20)
Mode = Point
CoordinateSystem = Screen

Expected = (110,180)
```

T026:

```text
ReferencePosition = (0,0)
ReferenceSize = (200,400)
InputAnchor = TL
TargetAnchor = C
PlacementSize = (100,100)
AlignmentAnchor = C
OutputAnchor = TL
Offset = (10,-20)
Mode = Placement
CoordinateSystem = Screen

Expected = (60,130)
```

### Invalid Input

| ID | Condition | Expected |
|---|---|---|
| T027 | Width = 0 | Validation Error |
| T028 | Height = -1 | Validation Error |
| T029 | X = empty | Invalid State |
| T030 | X = "-" | Invalid State |
| T031 | X = "abc" | Validation Error |
| T032 | X = "NaN" | Validation Error |
| T033 | X = "Infinity" | Validation Error |
| T034 | Calculation overflow | Controlled Error |
| T035 | Invalid placement size in Point mode | Point Calculation Remains Valid |
| T036 | Corrupted settings JSON | Application Starts with Recovered or Default Settings |
| T037 | Clipboard unavailable | Controlled Error; Application Remains Running |

## 15.2 Exhaustive Anchor Combination Tests

Point Calculationについて：

```text
9 InputAnchors
× 9 TargetAnchors
× 2 CoordinateSystems
= 162 combinations
```

Placement Calculationについて：

```text
9 InputAnchors
× 9 TargetAnchors
× 9 AlignmentAnchors
× 9 OutputAnchors
× 2 CoordinateSystems
= 13,122 combinations
```

全組み合わせをデータ駆動型テストとして検証する。

実装側と同一の計算式を単純に複製しただけのテストを唯一の正当性検証としてはならない。

独立した幾何学的基準値、既知の期待値、不変条件等を組み合わせて検証する。

## 15.3 Property Tests

以下の性質を検証する。

- 同じアンカーへの変換は、オフセットが0の場合に恒等変換となる。
- AからBへのアンカー変換後、BからAへの変換で元の座標に戻る。
- 入力座標を任意のベクトルだけ平行移動すると、出力座標も同じベクトルだけ移動する。
- オフセットを変更すると出力座標も同じ量だけ変化する。
- AlignmentAnchorとOutputAnchorが等しい場合、配置結果はTargetPointと一致する。
- 配置後のAlignmentAnchorはTargetPointと一致する。
- ScreenとCartesianでY方向のアンカー移動量の符号が反転する。
- X方向のアンカー計算は座標系の切り替えによって変化しない。

これらの検証は、演算結果がdecimalの表現可能範囲内にあり、丸めを必要としない入力について厳密一致を要求する。

それ以外の入力については、decimalの有限精度を考慮した検証を行う。

## 15.4 UI Acceptance Tests

以下を実際のGUIで確認する。

- 入力変更に伴う自動計算
- 3×3アンカー選択
- モード切り替え後の入力保持
- 座標系切り替え
- オフセット適用
- コピー形式の切り替え
- 無効入力時のコピー禁止
- テーマ変更
- 最前面表示
- ウィンドウサイズ変更
- DPI変更時の表示
- プレビューのAuto Fit
- ズーム・パン
- 履歴保存および復元
- アプリケーション再起動後の設定復元

実行環境の制約によって確認不能な項目は、未確認として明示する。

---

# 16. Future Extensibility

以下は将来の拡張候補である。

| Feature | Priority |
|---|---|
| 任意の正規化アンカー指定 | High |
| 複数オブジェクトの等間隔配置 | High |
| 余白・間隔計算 | High |
| 内接・外接配置 | Medium |
| コンパクト表示モード | Medium |
| タスクトレイ格納 | Medium |
| グローバルホットキー | Medium |
| 座標変換ツール | Medium |
| 円・楕円対応 | Medium |
| 回転矩形対応 | Medium |
| 三次元座標対応 | Low |
| 外部CAD連携 | Low |

初期バージョンにおける実装は必須ではない。

必須機能の完成度を犠牲にして将来機能を追加してはならない。

---

# 17. Build and Distribution

## 17.1 Build

標準的な.NET CLIによってビルド可能とする。

```powershell
dotnet restore
dotnet build -c Release
dotnet test -c Release
```

Visual Studio専用の操作をビルドの必須条件としない。

WPFのビルドおよび実行には対応するWindows開発環境を使用する。

## 17.2 Release Distribution

Windows x64向けSelf-contained Deploymentを提供する。

可能な限りSingle-file Publishingを使用する。

推奨コマンド：

```powershell
dotnet publish src/CoordinateAssistant.Desktop/CoordinateAssistant.Desktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false
```

WPFとの互換性を確認せずにトリミングやNative AOTを有効化してはならない。

必要なファイルが追加で存在する場合は、それらを含めた配布物一式を提供する。

配布物は対象PCへの.NETランタイムの事前インストールを原則不要とする。

## 17.3 Deliverables

以下を成果物とする。

1. 完全なソースコード
2. Visual Studio Solution
3. プロジェクトファイル
4. 自動テストコード
5. README.md
6. REQUIREMENTS.md
7. CHANGELOG.md
8. アプリケーションアイコン
9. Windows x64向けRelease配布物
10. テスト結果および未確認項目の報告

---

# 18. Definition of Done

以下をすべて満たした場合に、初期バージョンを完成とみなす。

- 全必須機能が実装されている。
- 全必須UIコントロールが機能する。
- 計算エンジンがGUIから独立している。
- Releaseビルドが成功する。
- 自動テストが成功する。
- 指定された計算例が期待値と一致する。
- 不正な入力で異常終了しない。
- 設定保存および復元が機能する。
- Windows上で起動可能である。
- 必要な実行ファイル一式が生成されている。
- READMEにビルド、起動、操作方法が記載されている。
- 未実装の必須機能が存在しない。

実行環境に起因する制約で上記の一部を満たせない場合は、完成済みと偽って報告してはならない。

実装済み、ビルド確認済み、テスト確認済み、未確認を明確に区別すること。

---

# 19. Execution Policy for Implementation Agent

本仕様書を受領した実装担当エージェントは以下の順序を基本として作業を実行する。

1. 利用可能な開発環境を確認する。
2. 既存プロジェクトの有無を確認する。
3. プロジェクト構造を作成する。
4. ドメインモデルおよび計算エンジンを実装する。
5. 計算エンジンの自動テストを実装する。
6. テストを実行し、計算の正当性を確認する。
7. WPF UIおよびViewModelを実装する。
8. プレビュー描画を実装する。
9. クリップボード、履歴、設定保存機能を実装する。
10. UIおよび異常系の確認を実施する。
11. Releaseビルドを実行する。
12. 配布用実行ファイル一式を生成する。
13. ドキュメントを整備する。
14. 成果物と検証結果を報告する。

単なる設計提案で作業を終了してはならない。

合理的に解決可能な細部の設計判断について、逐一ユーザーの承認を求める必要はない。

仕様間の矛盾が発見された場合は、計算の正確性、ユーザーの操作意図、データの安全性を優先して解決する。

既存のユーザーファイルを無断で削除または上書きしてはならない。

実装上の重要な仕様変更、未実装項目、検証不能項目、依存関係の変更は最終報告に記載する。

本仕様書を実装の基準として、実際に使用可能なCoordinate Assistantを完成させよ。

# END OF SPECIFICATION