using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using CoordinateAssistant.Core;

namespace CoordinateAssistant.Desktop;
public sealed class MainViewModel : Observable
{
    public NumericField[] Fields { get; } = [new("X", "0"), new("Y", "0"), new("幅", "200", true), new("高さ", "400", true), new("配置幅", "100", true), new("配置高さ", "100", true), new("オフセット X", "0"), new("オフセット Y", "0")];
    public NumericField X => Fields[0]; public NumericField Y => Fields[1]; public NumericField Width => Fields[2]; public NumericField Height => Fields[3];
    public NumericField PlacementWidth => Fields[4]; public NumericField PlacementHeight => Fields[5]; public NumericField OffsetX => Fields[6]; public NumericField OffsetY => Fields[7];
    public string[] Modes { get; } = ["座標取得", "配置計算"];
    public string[] Systems { get; } = ["画面座標 · Y↓", "数学座標 · Y↑"];
    public string[] Themes { get; } = ["システム", "ライト", "ダーク"];
    public string[] CopyFormats { get; } = ["X, Y", "X,Y", "(X, Y)", "タブ区切り", "改行区切り"];
    private int mode, system, theme, copyFormat;
    private AnchorPosition input, target = AnchorPosition.Center, alignment = AnchorPosition.Center, output;
    private bool topmost, suspended, valid, historyVisible;
    private string resultX = "—", resultY = "—", error = "", status = "準備完了", targetText = "";
    private readonly Store store;
    private readonly DispatcherTimer noticeTimer = new() { Interval = TimeSpan.FromSeconds(4) };
    public Settings Settings { get; }
    public InputState LastValidInput { get; private set; } = new();
    public PointCalculationRequest? CurrentRequest { get; private set; }
    public PlacementCalculationResult? CurrentPlacement { get; private set; }
    public PointCalculationResult? CurrentPoint { get; private set; }
    public event Action? PreviewChanged;
    public ObservableCollection<HistoryEntry> History { get; } = [];
    private HistoryEntry? selectedHistory;
    public HistoryEntry? SelectedHistory { get => selectedHistory; set { Set(ref selectedHistory, value); RestoreCommand.Refresh(); DeleteCommand.Refresh(); } }
    public int Mode { get => mode; set { if (Set(ref mode, value)) { Changed(nameof(IsPlacement)); Changed(nameof(OutputLabel)); Recalculate(); } } }
    public int System { get => system; set { if (Set(ref system, value)) Recalculate(); } }
    public int Theme { get => theme; set { if (Set(ref theme, value)) App.ApplyTheme(value == 1 ? "Light" : value == 2 ? "Dark" : "System"); } }
    public int CopyFormat { get => copyFormat; set => Set(ref copyFormat, value); }
    public bool AlwaysOnTop { get => topmost; set { Set(ref topmost, value); Changed(nameof(PinLabel)); } }
    public string PinLabel => AlwaysOnTop ? "📌 最前面 ON" : "最前面 OFF";
    public AnchorPosition InputAnchor { get => input; set { if (Set(ref input, value)) Recalculate(); } }
    public AnchorPosition TargetAnchor { get => target; set { if (Set(ref target, value)) { Changed(nameof(OutputLabel)); Recalculate(); } } }
    public AnchorPosition AlignmentAnchor { get => alignment; set { if (Set(ref alignment, value)) Recalculate(); } }
    public AnchorPosition OutputAnchor { get => output; set { if (Set(ref output, value)) { Changed(nameof(OutputLabel)); Recalculate(); } } }
    public bool IsPlacement => Mode == 1;
    public bool IsValid { get => valid; private set => Set(ref valid, value); }
    public bool HistoryVisible { get => historyVisible; set => Set(ref historyVisible, value); }
    public string ResultX { get => resultX; private set => Set(ref resultX, value); }
    public string ResultY { get => resultY; private set => Set(ref resultY, value); }
    public string Error { get => error; private set => Set(ref error, value); }
    public string Status { get => status; private set => Set(ref status, value); }
    public string TargetText { get => targetText; private set => Set(ref targetText, value); }
    public string OutputLabel => (IsPlacement ? "配置矩形 / " : "基準矩形 / ") + AnchorSelector.Label(IsPlacement ? OutputAnchor : TargetAnchor);
    public Command CopyXCommand { get; }
    public Command CopyYCommand { get; }
    public Command CopyBothCommand { get; }
    public Command SaveHistoryCommand { get; }
    public Command ResetCommand { get; }
    public Command RestoreCommand { get; }
    public Command DeleteCommand { get; }
    public Command ClearHistoryCommand { get; }
    public Command ToggleHistoryCommand { get; }
    public MainViewModel(Store? persistence = null)
    {
        store = persistence ?? new Store(); Settings = store.LoadSettings();
        CopyXCommand = new(() => Copy(ResultX), () => IsValid); CopyYCommand = new(() => Copy(ResultY), () => IsValid);
        CopyBothCommand = new(() => Copy(CopyFormat switch { 1 => $"{ResultX},{ResultY}", 2 => $"({ResultX}, {ResultY})", 3 => $"{ResultX}\t{ResultY}", 4 => $"{ResultX}{Environment.NewLine}{ResultY}", _ => $"{ResultX}, {ResultY}" }), () => IsValid);
        SaveHistoryCommand = new(SaveHistory, () => IsValid); ResetCommand = new(Reset);
        RestoreCommand = new(() => { if (SelectedHistory != null) { Restore(SelectedHistory.Input); Notify("履歴を復元しました。"); } }, () => SelectedHistory != null);
        DeleteCommand = new(() => { if (SelectedHistory != null) { History.Remove(SelectedHistory); SaveHistoryFile(); } }, () => SelectedHistory != null);
        ClearHistoryCommand = new(() => { History.Clear(); SaveHistoryFile(); }); ToggleHistoryCommand = new(() => HistoryVisible = !HistoryVisible);
        foreach (var field in Fields) field.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(NumericField.Text)) Recalculate(); };
        Restore(Settings.Input, true); AlwaysOnTop = Settings.AlwaysOnTop; CopyFormat = Settings.CopyFormat is >= 0 and <= 4 ? Settings.CopyFormat : 0; Theme = Settings.Theme is >= 0 and <= 2 ? Settings.Theme : 0;
        App.ApplyTheme(Theme == 1 ? "Light" : Theme == 2 ? "Dark" : "System");
        foreach (var h in store.LoadHistory()) History.Add(h);
        if (store.Warning != null) Status = store.Warning;
        noticeTimer.Tick += (_, _) => { noticeTimer.Stop(); Status = "準備完了"; };
    }
    public void Notify(string message) { Status = message; noticeTimer.Stop(); noticeTimer.Start(); }
    public void Recalculate()
    {
        if (suspended) return;
        var numbers = new decimal[8]; var errors = false;
        for (int i = 0; i < Fields.Length; i++)
        {
            if (!IsPlacement && i is 4 or 5) { Fields[i].Error = ""; continue; }
            var validation = Numeric.Parse(Fields[i].Text, out numbers[i], Fields[i].Positive);
            Fields[i].Error = validation.Message; errors |= !validation.IsValid;
        }
        IsValid = false; Error = ""; CurrentPlacement = null; CurrentPoint = null; CurrentRequest = null;
        if (errors) Error = "入力を確認してください。赤枠の項目に有効な数値が必要です。";
        else
        {
            try
            {
                var request = new PointCalculationRequest(new(new(numbers[0], numbers[1]), new(numbers[2], numbers[3])), InputAnchor, TargetAnchor, (CoordinateSystem)System, new(numbers[6], numbers[7]));
                CurrentRequest = request; CurrentPoint = Calculator.Calculate(request);
                var result = CurrentPoint.TargetPoint;
                if (IsPlacement) { CurrentPlacement = Calculator.Calculate(new PlacementCalculationRequest(request, new(numbers[4], numbers[5]), AlignmentAnchor, OutputAnchor)); result = CurrentPlacement.ResultPoint; }
                ResultX = Numeric.Format(result.X); ResultY = Numeric.Format(result.Y);
                TargetText = $"位置合わせ先（オフセット適用後）: {Numeric.Format(CurrentPoint.TargetPoint.X)}, {Numeric.Format(CurrentPoint.TargetPoint.Y)}";
                IsValid = true; LastValidInput = Capture();
                // Point mode permits invalid hidden placement text; persist its last valid value independently.
                for (int i = 4; i <= 5; i++) if (!Numeric.Parse(LastValidInput.Values[i], out _, true).IsValid) LastValidInput.Values[i] = Settings.Input.Values is { Length: 8 } values && Numeric.Parse(values[i], out _, true).IsValid ? values[i] : "100";
            }
            catch (OverflowException) { Error = "演算結果または中間値がdecimalの範囲を超えました。"; }
            catch (ArgumentException ex) { Error = ex.Message; }
        }
        if (!IsValid) { ResultX = "—"; ResultY = "—"; TargetText = ""; CurrentRequest = null; CurrentPoint = null; CurrentPlacement = null; }
        foreach (var command in new[] { CopyXCommand, CopyYCommand, CopyBothCommand, SaveHistoryCommand }) command.Refresh();
        PreviewChanged?.Invoke();
    }
    public InputState Capture() => new() { Mode = Mode, System = System, Input = (int)InputAnchor, Target = (int)TargetAnchor, Alignment = (int)AlignmentAnchor, Output = (int)OutputAnchor, Values = Fields.Select(f => f.Text).ToArray() };
    public void Restore(InputState? state, bool recoverInvalid = false)
    {
        state ??= new(); suspended = true;
        Mode = state.Mode is 0 or 1 ? state.Mode : 0; System = state.System is 0 or 1 ? state.System : 0;
        InputAnchor = SafeAnchor(state.Input, 0); TargetAnchor = SafeAnchor(state.Target, 4); AlignmentAnchor = SafeAnchor(state.Alignment, 4); OutputAnchor = SafeAnchor(state.Output, 0);
        var defaults = new InputState();
        for (int i = 0; i < Fields.Length; i++)
        {
            var text = state.Values != null && i < state.Values.Length ? state.Values[i] : defaults.Values[i];
            Fields[i].Text = !recoverInvalid || Numeric.Parse(text, out _, Fields[i].Positive).IsValid ? text ?? defaults.Values[i] : defaults.Values[i];
        }
        suspended = false; Recalculate();
    }
    private static AnchorPosition SafeAnchor(int value, int fallback) => (AnchorPosition)(value is >= 0 and <= 8 ? value : fallback);
    private void Reset() { Restore(new()); AlwaysOnTop = false; Notify("計算内容をリセットしました。"); }
    public Action<string> ClipboardWriter { get; set; } = text => Clipboard.SetText(text);
    private void Copy(string text)
    {
        if (!IsValid) return;
        try { ClipboardWriter(text); Notify("コピーしました。"); }
        catch (Exception ex) when (ex is ExternalException or InvalidOperationException or global::System.Threading.ThreadStateException) { Notify("クリップボードを使用できません。もう一度お試しください。"); }
    }
    private void SaveHistory()
    {
        if (!IsValid) return;
        History.Insert(0, new() { Input = Capture(), ResultX = ResultX, ResultY = ResultY });
        while (History.Count > 100) History.RemoveAt(History.Count - 1);
        if (SaveHistoryFile()) Notify("計算を履歴に保存しました。");
    }
    private bool SaveHistoryFile()
    {
        if (store.Save("history.json", new { SchemaVersion = 1, Entries = History.ToArray() }, out var error)) return true;
        Notify(error); return false;
    }
    public void SaveSettings()
    {
        var input = Capture(); input.Values = (string[])LastValidInput.Values.Clone();
        Settings.Input = input; Settings.AlwaysOnTop = AlwaysOnTop; Settings.CopyFormat = CopyFormat; Settings.Theme = Theme;
        if (!store.Save("settings.json", Settings, out var error)) Status = error;
    }
}
