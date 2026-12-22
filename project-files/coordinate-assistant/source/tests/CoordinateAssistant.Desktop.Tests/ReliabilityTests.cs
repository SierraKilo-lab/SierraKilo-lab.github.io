using System.Runtime.InteropServices;
using System.IO;
using System.Windows;
using CoordinateAssistant.Desktop;
using Xunit;

[assembly: CollectionBehavior(DisableTestParallelization = true)]
namespace CoordinateAssistant.Desktop.Tests;
public sealed class ReliabilityTests
{
    private static void Sta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() => { try { if (Application.Current == null) { var app = new App(); app.InitializeComponent(); } action(); } catch (Exception ex) { error = ex; } });
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); thread.Join();
        if (error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error).Throw();
    }
    private static string Temp() { var path=Path.Combine(Path.GetTempPath(),"CoordinateAssistant.Tests",Guid.NewGuid().ToString("N")); Directory.CreateDirectory(path); return path; }
    [Fact] public void CorruptSettingsRecover() { var path=Temp(); File.WriteAllText(Path.Combine(path,"settings.json"),"{broken"); var store=new Store(path); Assert.NotNull(store.LoadSettings().Input); Assert.NotNull(store.Warning); }
    [Fact] public void PartiallyInvalidSettingsRecoverIndividually()
    {
        var path=Temp(); File.WriteAllText(Path.Combine(path,"settings.json"),"""{"SchemaVersion":"bad","Width":"wrong","Height":900,"Theme":2,"Input":{"Mode":"bad","System":1,"Values":["10","20","200","400","100","100","0","0"]}}""");
        var s=new Store(path).LoadSettings(); Assert.Equal(1020,s.Width); Assert.Equal(900,s.Height); Assert.Equal(2,s.Theme); Assert.Equal(1,s.Input.System); Assert.Equal("10",s.Input.Values[0]);
    }
    [Fact] public void SaveFailureIsControlled() { var path=Temp(); var blocker=Path.Combine(path,"file"); File.WriteAllText(blocker,"x"); Assert.False(new Store(blocker).Save("settings.json",new Settings(),out var error)); Assert.NotEmpty(error); }
    [Fact] public void AtomicRoundTrip() { var path=Temp(); var store=new Store(path); Assert.True(store.Save("settings.json",new Settings{Theme=2},out _)); Assert.Equal(2,store.LoadSettings().Theme); Assert.False(File.Exists(Path.Combine(path,"settings.json.tmp"))); }
    [Fact] public void ViewModelStateAndClipboardFailure() => Sta(() =>
    {
        var vm=new MainViewModel(new Store(Temp())); Assert.Equal("100",vm.ResultX); Assert.Equal("200",vm.ResultY);
        vm.PlacementWidth.Text="bad"; Assert.True(vm.IsValid);
        vm.Mode=1; Assert.False(vm.IsValid); Assert.False(vm.CopyBothCommand.CanExecute(null)); Assert.False(vm.SaveHistoryCommand.CanExecute(null)); Assert.Equal("—",vm.ResultX);
        vm.Mode=0; Assert.True(vm.IsValid); Assert.Equal("bad",vm.PlacementWidth.Text);
        vm.X.Text="-"; Assert.False(vm.IsValid); vm.X.Text="10"; Assert.Equal("110",vm.ResultX);
        vm.System=1; Assert.Equal("10",vm.X.Text); Assert.Equal("-200",vm.ResultY);
        vm.ClipboardWriter=_=>throw new ExternalException("busy"); vm.CopyBothCommand.Execute(null); Assert.Contains("クリップボード",vm.Status); Assert.True(vm.IsValid);
        vm.X.Text=decimal.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture); Assert.False(vm.IsValid); Assert.Contains("decimal",vm.Error);
    });
    [Fact] public void CopyFormatsAndHistoryRestore() => Sta(() =>
    {
        var vm=new MainViewModel(new Store(Temp())); vm.Mode=1; string copied=""; vm.ClipboardWriter=s=>copied=s;
        string[] expected=["50, 150","50,150","(50, 150)","50\t150",$"50{Environment.NewLine}150"];
        for(int i=0;i<5;i++){ vm.CopyFormat=i; vm.CopyBothCommand.Execute(null); Assert.Equal(expected[i],copied); }
        vm.SaveHistoryCommand.Execute(null); vm.X.Text="999"; vm.SelectedHistory=vm.History[0]; vm.RestoreCommand.Execute(null); Assert.Equal("0",vm.X.Text); Assert.Equal(1,vm.Mode); Assert.Equal("50",vm.ResultX);
        for(int i=0;i<105;i++)vm.SaveHistoryCommand.Execute(null); Assert.Equal(100,vm.History.Count);
        vm.Theme=2; vm.CopyFormat=3; vm.ResetCommand.Execute(null); Assert.Equal(2,vm.Theme); Assert.Equal(3,vm.CopyFormat); Assert.Equal(100,vm.History.Count); Assert.False(vm.AlwaysOnTop);
        vm.SelectedHistory=vm.History[0]; vm.DeleteCommand.Execute(null); Assert.Equal(99,vm.History.Count); vm.ClearHistoryCommand.Execute(null); Assert.Empty(vm.History);
    });
}
