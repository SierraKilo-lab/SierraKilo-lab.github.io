using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Windows.Input;

namespace CoordinateAssistant.Desktop;
public class Observable : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Changed([CallerMemberName] string? name = null) => PropertyChanged?.Invoke(this, new(name));
    protected bool Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value; Changed(name); return true;
    }
}
public sealed class Command(Action execute, Func<bool>? enabled = null) : ICommand
{
    public bool CanExecute(object? parameter) => enabled?.Invoke() ?? true;
    public void Execute(object? parameter) => execute();
    public event EventHandler? CanExecuteChanged;
    public void Refresh() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
public sealed class NumericField(string label, string initial, bool positive = false) : Observable
{
    private string text = initial, error = "";
    public string Label { get; } = label;
    public bool Positive { get; } = positive;
    public string Text { get => text; set => Set(ref text, value); }
    public string Error { get => error; set { Set(ref error, value); Changed(nameof(HasError)); } }
    public bool HasError => Error.Length > 0;
}
public sealed class InputState
{
    public int Mode { get; set; }
    public int System { get; set; }
    public int Input { get; set; }
    public int Target { get; set; } = 4;
    public int Alignment { get; set; } = 4;
    public int Output { get; set; }
    public string[] Values { get; set; } = ["0", "0", "200", "400", "100", "100", "0", "0"];
}
public sealed class Settings
{
    public int SchemaVersion { get; set; } = 1;
    public double Left { get; set; } = 100;
    public double Top { get; set; } = 80;
    public double Width { get; set; } = 1020;
    public double Height { get; set; } = 850;
    public bool Maximized { get; set; }
    public bool AlwaysOnTop { get; set; }
    public int Theme { get; set; }
    public int CopyFormat { get; set; }
    public InputState Input { get; set; } = new();
}
public sealed class HistoryEntry
{
    public DateTimeOffset SavedAt { get; set; } = DateTimeOffset.Now;
    public InputState Input { get; set; } = new();
    public string ResultX { get; set; } = "";
    public string ResultY { get; set; } = "";
    public string Summary => $"{SavedAt:MM/dd HH:mm:ss}  {(Input.Mode == 0 ? "座標取得" : "配置計算")} · {(Input.System == 0 ? "画面" : "数学")}  ({ResultX}, {ResultY})";
}
public sealed class Store
{
    private readonly string directory;
    public string? Warning { get; private set; }
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    public Store(string? path = null) => directory = path ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CoordinateAssistant");
    public Settings LoadSettings()
    {
        var defaults = new Settings();
        try
        {
            var path = Path.Combine(directory, "settings.json"); if (!File.Exists(path)) return defaults;
            var json = JsonNode.Parse(File.ReadAllText(path)) as JsonObject ?? throw new JsonException("設定の形式が不正です。");
            if (json["SchemaVersion"]?.ToJsonString() != "1") { Warning = "設定バージョンが異なるため、読み取れる設定のみ復元しました。"; }
            // Recover each property independently, rather than discarding a valid file after one malformed value.
            foreach (var property in typeof(Settings).GetProperties().Where(p => p.Name != nameof(Settings.Input)))
            {
                if (json[property.Name] is not JsonNode node) continue;
                try { var value = node.Deserialize(property.PropertyType, Options); if (value != null) property.SetValue(defaults, value); }
                catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException) { Warning = "一部の不正な設定を既定値に戻しました。"; }
            }
            if (json["Input"] is JsonObject input)
            {
                foreach (var property in typeof(InputState).GetProperties())
                {
                    if (input[property.Name] is not JsonNode node) continue;
                    try { var value = node.Deserialize(property.PropertyType, Options); if (value != null) property.SetValue(defaults.Input, value); }
                    catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException) { Warning = "一部の入力設定を既定値に戻しました。"; }
                }
            }
        }
        catch (Exception ex) when (Recoverable(ex)) { Warning = "設定を復元できませんでした: " + ex.Message; }
        defaults.SchemaVersion = 1;
        return defaults;
    }
    public List<HistoryEntry> LoadHistory()
    {
        var result = new List<HistoryEntry>();
        try
        {
            var path = Path.Combine(directory, "history.json"); if (!File.Exists(path)) return result;
            var root = JsonNode.Parse(File.ReadAllText(path));
            if (root?["Entries"] is not JsonArray entries) throw new JsonException("履歴の形式が不正です。");
            foreach (var node in entries)
            {
                try { var entry = node?.Deserialize<HistoryEntry>(Options); if (entry != null && entry.Input != null) result.Add(entry); }
                catch (Exception ex) when (Recoverable(ex)) { Warning = "読み取れない履歴を除外しました。"; }
            }
        }
        catch (Exception ex) when (Recoverable(ex)) { Warning = "履歴を復元できませんでした: " + ex.Message; }
        return result.Take(100).ToList();
    }
    public bool Save(string file, object value, out string error)
    {
        try
        {
            Directory.CreateDirectory(directory); var path = Path.Combine(directory, file); var temp = path + ".tmp";
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            { JsonSerializer.Serialize(stream, value, Options); stream.Flush(true); }
            File.Move(temp, path, true); error = ""; return true;
        }
        catch (Exception ex) when (Recoverable(ex)) { error = "保存できませんでした: " + ex.Message; return false; }
    }
    private static bool Recoverable(Exception ex) => ex is IOException or UnauthorizedAccessException or JsonException or InvalidOperationException or System.Security.SecurityException or ArgumentException;
}
