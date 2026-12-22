// ClipPop - シンプルなクリップボード補助ツール
//   Ctrl+Shift+V : 履歴ポップアップ
//   Ctrl+Alt+C   : 連続コピー モード（コピーした順に Ctrl+V で順番に貼り付け）
// ビルド: build.cmd

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;
using WinTimer = System.Windows.Forms.Timer;

[assembly: System.Reflection.AssemblyTitle("ClipPop")]
[assembly: System.Reflection.AssemblyProduct("ClipPop")]

namespace ClipPop
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            bool created;
            using (var mutex = new Mutex(true, "ClipPop_SingleInstance", out created))
            {
                if (!created)
                {
                    try { EventWaitHandle.OpenExisting("ClipPop_Wake").Set(); } catch { }
                    return;
                }
                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new Core());
                GC.KeepAlive(mutex);
            }
        }
    }

    // ------------------------------------------------------------------ Win32
    static class Native
    {
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint mods, uint vk);
        [DllImport("user32.dll")] public static extern bool UnregisterHotKey(IntPtr hWnd, int id);
        [DllImport("user32.dll")] public static extern bool AddClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool RemoveClipboardFormatListener(IntPtr hwnd);
        [DllImport("user32.dll")] public static extern bool IsClipboardFormatAvailable(uint format);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern uint RegisterClipboardFormat(string name);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
        [DllImport("user32.dll")] public static extern bool GetGUIThreadInfo(uint tid, ref GUITHREADINFO info);
        [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr hWnd, ref POINT p);
        [DllImport("user32.dll")] public static extern uint SendInput(uint n, INPUT[] inputs, int size);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr wp, string lp);
        [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int val, int size);
        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)] public static extern int SetWindowTheme(IntPtr h, string app, string id);
        [DllImport("imm32.dll")] public static extern uint ImmGetVirtualKey(IntPtr hWnd);
        [DllImport("imm32.dll")] public static extern IntPtr ImmGetContext(IntPtr hWnd);
        [DllImport("imm32.dll")] public static extern bool ImmReleaseContext(IntPtr hWnd, IntPtr ctx);
        [DllImport("imm32.dll")] public static extern int ImmGetCompositionStringW(IntPtr ctx, uint index, IntPtr buf, uint len);

        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)]
        public struct GUITHREADINFO
        {
            public int cbSize, flags;
            public IntPtr hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
            public RECT rcCaret;
        }
        [StructLayout(LayoutKind.Sequential)] public struct INPUT { public uint type; public InputUnion u; }
        [StructLayout(LayoutKind.Explicit)] public struct InputUnion { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
        [StructLayout(LayoutKind.Sequential)] public struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] public struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr extra; }

        public static INPUT Key(ushort vk, bool up)
        {
            var i = new INPUT();
            i.type = 1;
            i.u.ki.wVk = vk;
            i.u.ki.dwFlags = up ? 2u : 0u;
            return i;
        }
        public static bool Down(int vk) { return (GetAsyncKeyState(vk) & 0x8000) != 0; }
    }

    // ------------------------------------------------------------------ 見た目
    static class UI
    {
        public static float Dpi = 96f;
        public static bool Dark;
        public static Color Bg, Panel, Text, Sub, Sel, Accent, AccentText, Border;

        public static int S(int v) { return (int)Math.Round(v * Dpi / 96f); }

        public static void Init()
        {
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) Dpi = g.DpiX;
            Dark = false;
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (k != null) { var v = k.GetValue("AppsUseLightTheme"); if (v is int && (int)v == 0) Dark = true; }
                }
            }
            catch { }
            if (Dark)
            {
                Bg = Color.FromArgb(32, 32, 32); Panel = Color.FromArgb(45, 45, 45); Text = Color.FromArgb(240, 240, 240);
                Sub = Color.FromArgb(150, 150, 150); Sel = Color.FromArgb(58, 61, 66); Accent = Color.FromArgb(96, 165, 250);
                AccentText = Color.FromArgb(20, 20, 20); Border = Color.FromArgb(70, 70, 70);
            }
            else
            {
                Bg = Color.FromArgb(250, 250, 250); Panel = Color.FromArgb(238, 238, 240); Text = Color.FromArgb(27, 27, 27);
                Sub = Color.FromArgb(110, 110, 110); Sel = Color.FromArgb(222, 234, 248); Accent = Color.FromArgb(0, 103, 192);
                AccentText = Color.White; Border = Color.FromArgb(200, 200, 200);
            }
        }

        public static Font F(float size, FontStyle st) { return new Font("Yu Gothic UI", size, st); }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static string OneLine(string s, int max)
        {
            var sb = new StringBuilder();
            bool ws = true;
            for (int i = 0; i < s.Length && sb.Length < max; i++)
            {
                char c = s[i];
                if (c == '\r') continue;
                if (c == '\n') { sb.Append(" ↵ "); ws = true; continue; }
                if (c == '\t' || c == ' ' || c == '　') { if (!ws) sb.Append(' '); ws = true; continue; }
                sb.Append(c); ws = false;
            }
            return sb.ToString().Trim();
        }

        public static string Age(DateTime t)
        {
            var d = DateTime.Now - t;
            if (d.TotalSeconds < 60) return "たった今";
            if (d.TotalMinutes < 60) return (int)d.TotalMinutes + "分前";
            if (d.TotalHours < 24) return (int)d.TotalHours + "時間前";
            if (d.TotalDays < 7) return (int)d.TotalDays + "日前";
            return t.ToString("M/d");
        }

        public static Point CaretOrCursor(IntPtr fg)
        {
            try
            {
                uint pid;
                uint tid = Native.GetWindowThreadProcessId(fg, out pid);
                var gi = new Native.GUITHREADINFO();
                gi.cbSize = Marshal.SizeOf(gi);
                if (Native.GetGUIThreadInfo(tid, ref gi) && gi.hwndCaret != IntPtr.Zero)
                {
                    var p = new Native.POINT { X = gi.rcCaret.Left, Y = gi.rcCaret.Bottom };
                    if (Native.ClientToScreen(gi.hwndCaret, ref p) && (p.X != 0 || p.Y != 0)) return new Point(p.X, p.Y + S(4));
                }
            }
            catch { }
            var c = Cursor.Position;
            return new Point(c.X, c.Y + S(8));
        }

        public static Icon MakeIcon(bool paused)
        {
            int sz = Math.Max(16, SystemInformation.SmallIconSize.Width);
            float u = sz / 16f;
            using (var bmp = new Bitmap(sz, sz))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    Color body = paused ? Color.FromArgb(140, 140, 140) : Color.FromArgb(37, 99, 235);
                    Color dark = paused ? Color.FromArgb(90, 90, 90) : Color.FromArgb(23, 60, 150);
                    using (var p = Round(new RectangleF(2f * u, 2f * u, 12f * u, 13.5f * u), 2.2f * u))
                    using (var b = new SolidBrush(body)) g.FillPath(b, p);
                    using (var p = Round(new RectangleF(5f * u, 0.5f * u, 6f * u, 3.4f * u), 1.2f * u))
                    using (var b = new SolidBrush(dark)) g.FillPath(b, p);
                    using (var pen = new Pen(Color.White, 1.5f * u))
                    {
                        pen.StartCap = pen.EndCap = LineCap.Round;
                        g.DrawLine(pen, 5f * u, 7f * u, 11f * u, 7f * u);
                        g.DrawLine(pen, 5f * u, 9.8f * u, 11f * u, 9.8f * u);
                        g.DrawLine(pen, 5f * u, 12.6f * u, 8.5f * u, 12.6f * u);
                    }
                }
                IntPtr h = bmp.GetHicon();
                var ico = (Icon)Icon.FromHandle(h).Clone();
                Native.DestroyIcon(h);
                return ico;
            }
        }
    }

    // ------------------------------------------------------------------ 設定
    class Settings
    {
        public string PopupKey = "Ctrl+Shift+V";
        public string QueueKey = "Ctrl+Alt+C";
        public int MaxHistory = 100;
        public bool SaveHistory = true;
        public string Path;
        public bool FirstRun;

        public static Settings Load(string path)
        {
            var s = new Settings();
            s.Path = path;
            if (!File.Exists(path)) { s.FirstRun = true; s.WriteDefault(); return s; }
            try
            {
                foreach (var raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var line = raw.Trim();
                    if (line.Length == 0 || line[0] == ';' || line[0] == '#') continue;
                    int eq = line.IndexOf('=');
                    if (eq < 0) continue;
                    string k = line.Substring(0, eq).Trim().ToLowerInvariant();
                    string v = line.Substring(eq + 1).Trim();
                    int n;
                    if (k == "popuphotkey") s.PopupKey = v;
                    else if (k == "queuehotkey") s.QueueKey = v;
                    else if (k == "maxhistory" && int.TryParse(v, out n)) s.MaxHistory = Math.Max(5, Math.Min(1000, n));
                    else if (k == "savehistory") s.SaveHistory = !(v == "0" || v.ToLowerInvariant() == "false");
                }
            }
            catch { }
            return s;
        }

        void WriteDefault()
        {
            try
            {
                File.WriteAllText(Path,
                    "; ClipPop 設定  （変更したらトレイメニューの「設定を再読み込み」）\r\n" +
                    "; キー例: Ctrl+Shift+V / Ctrl+Alt+C / Alt+Space / Ctrl+Shift+F1\r\n" +
                    "\r\n" +
                    "; 履歴ポップアップを開く\r\n" +
                    "PopupHotkey=" + PopupKey + "\r\n" +
                    "\r\n" +
                    "; 連続コピー モードの開始 / 終了\r\n" +
                    "QueueHotkey=" + QueueKey + "\r\n" +
                    "\r\n" +
                    "; 覚えておく件数（ピン留めは別枠で無制限）\r\n" +
                    "MaxHistory=" + MaxHistory + "\r\n" +
                    "\r\n" +
                    "; 履歴をディスクに保存（暗号化）するか。0 にするとピン留めだけ保存\r\n" +
                    "SaveHistory=1\r\n", new UTF8Encoding(true));
            }
            catch { }
        }

        public static bool ParseHotkey(string s, out uint mods, out uint vk)
        {
            mods = 0x4000; vk = 0; // MOD_NOREPEAT
            if (string.IsNullOrEmpty(s)) return false;
            foreach (var raw in s.Split('+'))
            {
                string t = raw.Trim();
                string l = t.ToLowerInvariant();
                if (l == "ctrl" || l == "control") mods |= 2;
                else if (l == "alt") mods |= 1;
                else if (l == "shift") mods |= 4;
                else if (l == "win") mods |= 8;
                else
                {
                    if (t.Length == 1 && char.IsDigit(t[0])) t = "D" + t;
                    Keys k;
                    if (!Enum.TryParse<Keys>(t, true, out k)) return false;
                    vk = (uint)k;
                }
            }
            return vk != 0;
        }
    }

    // ------------------------------------------------------------------ 履歴
    class Clip
    {
        public string Text;
        public bool Pinned;
        public DateTime Time;
    }

    class Store
    {
        public List<Clip> Items = new List<Clip>();
        public int Max = 100;
        public bool Persist = true;
        public event Action Changed;
        readonly string path;
        static readonly byte[] Entropy = Encoding.UTF8.GetBytes("ClipPop.v1");

        public Store(string path) { this.path = path; }

        public void Add(string t)
        {
            Clip c = Items.FirstOrDefault(x => x.Text == t);
            if (c != null) Items.Remove(c); else c = new Clip { Text = t };
            c.Time = DateTime.Now;
            Items.Insert(0, c);
            Trim(); Touch();
        }
        public void Remove(Clip c) { Items.Remove(c); Touch(); }
        public void TogglePin(Clip c) { c.Pinned = !c.Pinned; Trim(); Touch(); }
        public void ClearUnpinned() { Items.RemoveAll(x => !x.Pinned); Touch(); }

        void Trim()
        {
            int n = 0;
            for (int i = 0; i < Items.Count; i++)
            {
                if (Items[i].Pinned) continue;
                if (++n > Max) { Items.RemoveAt(i); i--; }
            }
        }
        void Touch() { if (Changed != null) Changed(); }

        public void Load()
        {
            try
            {
                if (!File.Exists(path)) return;
                byte[] raw = ProtectedData.Unprotect(File.ReadAllBytes(path), Entropy, DataProtectionScope.CurrentUser);
                foreach (var line in Encoding.UTF8.GetString(raw).Split('\n'))
                {
                    var p = line.Split('\t');
                    if (p.Length < 3) continue;
                    Items.Add(new Clip
                    {
                        Pinned = p[0] == "P",
                        Time = new DateTime(long.Parse(p[1])),
                        Text = Encoding.UTF8.GetString(Convert.FromBase64String(p[2]))
                    });
                }
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                var sb = new StringBuilder();
                foreach (var c in Items)
                {
                    if (!Persist && !c.Pinned) continue;
                    sb.Append(c.Pinned ? "P" : "-").Append('\t').Append(c.Time.Ticks).Append('\t')
                      .Append(Convert.ToBase64String(Encoding.UTF8.GetBytes(c.Text))).Append('\n');
                }
                byte[] enc = ProtectedData.Protect(Encoding.UTF8.GetBytes(sb.ToString()), Entropy, DataProtectionScope.CurrentUser);
                string tmp = path + ".tmp";
                File.WriteAllBytes(tmp, enc);
                if (File.Exists(path)) File.Delete(path);
                File.Move(tmp, path);
            }
            catch { }
        }
    }

    // ------------------------------------------------------------------ 本体
    class MsgWindow : NativeWindow
    {
        public Action<int, IntPtr> OnMsg;
        public MsgWindow()
        {
            var cp = new CreateParams();
            cp.Parent = new IntPtr(-3); // HWND_MESSAGE
            CreateHandle(cp);
        }
        protected override void WndProc(ref Message m)
        {
            if ((m.Msg == 0x0312 || m.Msg == 0x031D) && OnMsg != null) OnMsg(m.Msg, m.WParam);
            base.WndProc(ref m);
        }
    }

    class Core : ApplicationContext
    {
        const int HK_POPUP = 1, HK_QUEUE = 2, HK_PASTE = 3;
        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        Settings cfg;
        readonly Store store;
        readonly MsgWindow win;
        NotifyIcon tray;
        readonly PopupForm popup;
        readonly QueueOverlay overlay;
        ToolStripMenuItem miOpen, miQueue, miPause, miStartup;
        readonly Icon icoNormal, icoPaused;
        readonly WinTimer saveTimer, clipTimer, rearmTimer;
        readonly List<string> queue = new List<string>();
        bool queueOn, paused, pasteArmed;
        string selfText; DateTime selfTime;
        string lastQueued; DateTime lastQueuedTime;
        readonly uint fmtExclude, fmtIgnore, fmtHistory;
        EventWaitHandle wake;

        public Store Store { get { return store; } }
        public Settings Cfg { get { return cfg; } }

        public Core()
        {
            UI.Init();
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ClipPop");
            Directory.CreateDirectory(dir);
            cfg = Settings.Load(Path.Combine(dir, "settings.ini"));
            store = new Store(Path.Combine(dir, "history.dat"));
            store.Max = cfg.MaxHistory;
            store.Persist = cfg.SaveHistory;
            store.Load();

            saveTimer = new WinTimer { Interval = 1500 };
            saveTimer.Tick += (s, e) => { saveTimer.Stop(); store.Save(); };
            store.Changed += () => { saveTimer.Stop(); saveTimer.Start(); };
            clipTimer = new WinTimer { Interval = 60 };
            clipTimer.Tick += (s, e) => { clipTimer.Stop(); HandleClipboard(); };
            rearmTimer = new WinTimer { Interval = 120 };
            rearmTimer.Tick += (s, e) => { rearmTimer.Stop(); if (queueOn && queue.Count > 0) Arm(true); };

            fmtExclude = Native.RegisterClipboardFormat("ExcludeClipboardContentFromMonitorProcessing");
            fmtIgnore = Native.RegisterClipboardFormat("Clipboard Viewer Ignore");
            fmtHistory = Native.RegisterClipboardFormat("CanIncludeInClipboardHistory");

            popup = new PopupForm(this);
            overlay = new QueueOverlay();
            win = new MsgWindow();
            win.OnMsg = OnMsg;
            Native.AddClipboardFormatListener(win.Handle);

            icoNormal = UI.MakeIcon(false);
            icoPaused = UI.MakeIcon(true);
            BuildTray();
            RegisterHotkeys(true);

            wake = new EventWaitHandle(false, EventResetMode.AutoReset, "ClipPop_Wake");
            var th = new Thread(() =>
            {
                while (wake.WaitOne())
                {
                    try { popup.BeginInvoke(new Action(() => Balloon("ClipPop は起動中です", HotkeyHelp()))); } catch { }
                }
            });
            th.IsBackground = true;
            th.Start();

            if (cfg.FirstRun) Balloon("ClipPop を起動しました", HotkeyHelp());
        }

        string HotkeyHelp() { return cfg.PopupKey + " で履歴、" + cfg.QueueKey + " で連続コピー"; }

        void Balloon(string title, string text)
        {
            try { tray.ShowBalloonTip(3000, title, text, ToolTipIcon.None); } catch { }
        }

        void BuildTray()
        {
            var m = new ContextMenuStrip();
            miOpen = new ToolStripMenuItem("履歴を開く", null, (s, e) => popup.ShowAt(Cursor.Position, IntPtr.Zero));
            miOpen.Font = new Font(miOpen.Font, FontStyle.Bold);
            miQueue = new ToolStripMenuItem("連続コピー モード", null, (s, e) => ToggleQueue());
            miPause = new ToolStripMenuItem("記録を一時停止", null, (s, e) => SetPaused(!paused));
            var miClear = new ToolStripMenuItem("履歴をクリア（ピン留め以外）", null, (s, e) => { store.ClearUnpinned(); });
            miStartup = new ToolStripMenuItem("Windows 起動時に開始", null, (s, e) => { SetStartup(!IsStartup()); miStartup.Checked = IsStartup(); });
            miStartup.Checked = IsStartup();
            var miCfg = new ToolStripMenuItem("設定ファイルを開く", null, (s, e) => { try { Process.Start("notepad.exe", "\"" + cfg.Path + "\""); } catch { } });
            var miReload = new ToolStripMenuItem("設定を再読み込み", null, (s, e) => ReloadSettings());
            var miExit = new ToolStripMenuItem("終了", null, (s, e) => ExitApp());
            m.Items.AddRange(new ToolStripItem[] {
                miOpen, miQueue, new ToolStripSeparator(),
                miPause, miClear, new ToolStripSeparator(),
                miStartup, miCfg, miReload, new ToolStripSeparator(), miExit });
            UpdateMenuKeys();

            tray = new NotifyIcon { Icon = icoNormal, Text = "ClipPop", ContextMenuStrip = m, Visible = true };
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) popup.ShowAt(Cursor.Position, IntPtr.Zero); };
        }

        void UpdateMenuKeys()
        {
            miOpen.ShortcutKeyDisplayString = cfg.PopupKey;
            miQueue.ShortcutKeyDisplayString = cfg.QueueKey;
        }

        void RegisterHotkeys(bool notify)
        {
            Native.UnregisterHotKey(win.Handle, HK_POPUP);
            Native.UnregisterHotKey(win.Handle, HK_QUEUE);
            var bad = new List<string>();
            uint m, k;
            if (!Settings.ParseHotkey(cfg.PopupKey, out m, out k) || !Native.RegisterHotKey(win.Handle, HK_POPUP, m, k)) bad.Add(cfg.PopupKey);
            if (!Settings.ParseHotkey(cfg.QueueKey, out m, out k) || !Native.RegisterHotKey(win.Handle, HK_QUEUE, m, k)) bad.Add(cfg.QueueKey);
            if (bad.Count > 0 && notify)
                Balloon("ショートカットを登録できません", string.Join(", ", bad) + " は他のアプリが使用中か、書き方が不正です。設定ファイルで変更できます。");
        }

        void ReloadSettings()
        {
            cfg = Settings.Load(cfg.Path);
            store.Max = cfg.MaxHistory;
            store.Persist = cfg.SaveHistory;
            RegisterHotkeys(true);
            UpdateMenuKeys();
            Balloon("設定を再読み込みしました", HotkeyHelp());
        }

        void SetPaused(bool v)
        {
            paused = v;
            miPause.Checked = v;
            tray.Icon = v ? icoPaused : icoNormal;
            tray.Text = v ? "ClipPop（記録を一時停止中）" : "ClipPop";
        }

        static bool IsStartup()
        {
            try { using (var k = Registry.CurrentUser.OpenSubKey(RunKey)) return k != null && k.GetValue("ClipPop") != null; }
            catch { return false; }
        }
        static void SetStartup(bool on)
        {
            try
            {
                using (var k = Registry.CurrentUser.CreateSubKey(RunKey))
                {
                    if (on) k.SetValue("ClipPop", "\"" + Application.ExecutablePath + "\"");
                    else k.DeleteValue("ClipPop", false);
                }
            }
            catch { }
        }

        void OnMsg(int msg, IntPtr wp)
        {
            if (msg == 0x031D) { clipTimer.Stop(); clipTimer.Start(); return; }
            int id = wp.ToInt32();
            if (id == HK_POPUP) TogglePopup();
            else if (id == HK_QUEUE) ToggleQueue();
            else if (id == HK_PASTE) PasteFromQueue();
        }

        // ---- クリップボード監視
        void HandleClipboard()
        {
            if (paused) return;
            string t = ReadClipboardText();
            if (t == null) return;
            if (selfText != null && t == selfText && (DateTime.Now - selfTime).TotalMilliseconds < 2000) return;
            if (t.Trim().Length == 0 || t.Length > 2000000) return;
            store.Add(t);
            if (popup.Visible) popup.Reload(null, 0);
            if (queueOn)
            {
                if (t == lastQueued && (DateTime.Now - lastQueuedTime).TotalMilliseconds < 400) return;
                queue.Add(t);
                lastQueued = t; lastQueuedTime = DateTime.Now;
                Arm(true);
                overlay.ShowQueue(queue, cfg.QueueKey);
            }
        }

        string ReadClipboardText()
        {
            // パスワードマネージャー等が「記録しないで」と指示しているものは無視
            if (Native.IsClipboardFormatAvailable(fmtExclude) || Native.IsClipboardFormatAvailable(fmtIgnore)) return null;
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    if (Native.IsClipboardFormatAvailable(fmtHistory))
                    {
                        var ms = Clipboard.GetData("CanIncludeInClipboardHistory") as MemoryStream;
                        if (ms != null && ms.Length >= 4 && BitConverter.ToInt32(ms.ToArray(), 0) == 0) return null;
                    }
                    if (!Clipboard.ContainsText()) return null;
                    return Clipboard.GetText();
                }
                catch { Thread.Sleep(40); }
            }
            return null;
        }

        void SetClip(string text)
        {
            selfText = text; selfTime = DateTime.Now;
            for (int i = 0; i < 5; i++)
            {
                try { Clipboard.SetDataObject(text, true, 5, 40); return; }
                catch { Thread.Sleep(40); }
            }
        }

        void Arm(bool on)
        {
            if (on && !pasteArmed) pasteArmed = Native.RegisterHotKey(win.Handle, HK_PASTE, 0x4002, 0x56); // Ctrl+V
            else if (!on && pasteArmed) { Native.UnregisterHotKey(win.Handle, HK_PASTE); pasteArmed = false; }
        }

        void SendPaste()
        {
            Arm(false);
            bool ctrl = Native.Down(0x11), shift = Native.Down(0x10);
            var seq = new List<Native.INPUT>();
            if (shift) seq.Add(Native.Key(0x10, true));
            if (!ctrl) seq.Add(Native.Key(0x11, false));
            seq.Add(Native.Key(0x56, false));
            seq.Add(Native.Key(0x56, true));
            if (!ctrl) seq.Add(Native.Key(0x11, true));
            Native.SendInput((uint)seq.Count, seq.ToArray(), Marshal.SizeOf(typeof(Native.INPUT)));
            rearmTimer.Stop(); rearmTimer.Start();
        }

        // ---- ポップアップから
        void TogglePopup()
        {
            if (popup.Visible) { popup.HidePopup(); return; }
            IntPtr fg = Native.GetForegroundWindow();
            uint pid;
            Native.GetWindowThreadProcessId(fg, out pid);
            if (pid == (uint)Process.GetCurrentProcess().Id) fg = IntPtr.Zero;
            popup.ShowAt(UI.CaretOrCursor(fg), fg);
        }

        public void PasteText(string text, IntPtr target, bool addToHistory)
        {
            SetClip(text);
            if (addToHistory) store.Add(text);
            if (target == IntPtr.Zero) return; // トレイから開いた時はコピーだけ
            Native.SetForegroundWindow(target);
            var t = new WinTimer { Interval = 90 };
            t.Tick += (s, e) => { t.Stop(); t.Dispose(); SendPaste(); };
            t.Start();
        }

        // ---- 連続コピー / 連続ペースト
        void ToggleQueue() { if (queueOn) StopQueue(); else StartQueue(null); }

        public void StartQueue(List<string> items)
        {
            queueOn = true;
            queue.Clear();
            lastQueued = null;
            if (items != null) queue.AddRange(items);
            miQueue.Checked = true;
            if (queue.Count > 0) Arm(true);
            overlay.ShowQueue(queue, cfg.QueueKey);
        }

        void StopQueue()
        {
            queueOn = false;
            queue.Clear();
            Arm(false);
            miQueue.Checked = false;
            overlay.HideNow();
        }

        void PasteFromQueue()
        {
            if (!queueOn || queue.Count == 0) { Arm(false); SendPaste(); return; }
            string t = queue[0];
            queue.RemoveAt(0);
            SetClip(t);
            SendPaste();
            if (queue.Count == 0) { queueOn = false; miQueue.Checked = false; overlay.ShowDone(); }
            else overlay.ShowQueue(queue, cfg.QueueKey);
        }

        void ExitApp()
        {
            saveTimer.Stop();
            store.Save();
            Native.RemoveClipboardFormatListener(win.Handle);
            Native.UnregisterHotKey(win.Handle, HK_POPUP);
            Native.UnregisterHotKey(win.Handle, HK_QUEUE);
            Arm(false);
            tray.Visible = false;
            tray.Dispose();
            win.DestroyHandle();
            ExitThread();
        }
    }

    // ------------------------------------------------------------------ 履歴ポップアップ
    class PopupForm : Form
    {
        readonly Core core;
        readonly Panel searchBox, previewPanel;
        readonly TextBox search;
        readonly ListBox list;
        readonly Label hint, empty, tabHist, tabPin;
        readonly ContextMenuStrip menu;
        readonly Font fItem, fSmall, fBody, fTab, fTabOn;
        List<Clip> view = new List<Clip>();
        readonly List<Clip> marks = new List<Clip>();
        bool pinTab, menuOpen, suppress;
        IntPtr target;
        const int Rows = 9;

        static int S(int v) { return UI.S(v); }

        public PopupForm(Core core)
        {
            this.core = core;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            DoubleBuffered = true;
            Text = "ClipPop";

            fItem = UI.F(10f, FontStyle.Regular);
            fBody = UI.F(9f, FontStyle.Regular);
            fSmall = UI.F(8.5f, FontStyle.Regular);
            fTab = UI.F(9.5f, FontStyle.Regular);
            fTabOn = UI.F(9.5f, FontStyle.Bold);

            int W = S(540), pad = S(10), rowH = S(32), tabW = S(70), sh = S(36);
            int y = pad;

            searchBox = new Panel { Bounds = new Rectangle(pad, y, W - pad * 2 - tabW * 2 - S(6), sh) };
            searchBox.Paint += PaintSearchBox;
            search = new TextBox { BorderStyle = BorderStyle.None, Font = fItem };
            search.Bounds = new Rectangle(S(12), (sh - search.PreferredHeight) / 2, searchBox.Width - S(24), search.PreferredHeight);
            search.TextChanged += (s, e) => { if (!suppress) Reload(null, 0); };
            searchBox.Controls.Add(search);
            searchBox.Click += (s, e) => search.Focus();
            Controls.Add(searchBox);

            tabHist = MakeTab(new Rectangle(W - pad - tabW * 2, y, tabW, sh), false);
            tabPin = MakeTab(new Rectangle(W - pad - tabW, y, tabW, sh), true);
            y += sh + S(8);

            list = new ListBox
            {
                Bounds = new Rectangle(pad, y, W - pad * 2, rowH * Rows),
                BorderStyle = BorderStyle.None,
                DrawMode = DrawMode.OwnerDrawFixed,
                IntegralHeight = false,
                TabStop = false,
                Font = fItem,
            };
            list.ItemHeight = rowH;
            list.DrawItem += DrawItem;
            list.SelectedIndexChanged += (s, e) => previewPanel.Invalidate();
            list.GotFocus += (s, e) => search.Focus();
            list.MouseMove += (s, e) =>
            {
                int i = list.IndexFromPoint(e.Location);
                if (i >= 0 && i != list.SelectedIndex) list.SelectedIndex = i;
            };
            list.MouseUp += ListMouseUp;
            Controls.Add(list);

            empty = new Label { Bounds = list.Bounds, TextAlign = ContentAlignment.MiddleCenter, Font = fBody, UseMnemonic = false, Visible = false };
            Controls.Add(empty);
            empty.BringToFront();
            y += list.Height + S(8);

            previewPanel = new Panel { Bounds = new Rectangle(pad, y, W - pad * 2, S(100)) };
            previewPanel.Paint += PaintPreview;
            previewPanel.Click += (s, e) => search.Focus();
            typeof(Panel).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(previewPanel, true, null);
            Controls.Add(previewPanel);
            y += previewPanel.Height + S(6);

            hint = new Label { Bounds = new Rectangle(pad + S(2), y, W - pad * 2, S(20)), Font = fSmall, UseMnemonic = false, AutoEllipsis = true };
            Controls.Add(hint);
            y += hint.Height + pad;

            ClientSize = new Size(W, y);

            menu = new ContextMenuStrip();
            menu.Items.Add("貼り付け", null, (s, e) => { if (Selected != null) PasteClip(Selected); });
            menu.Items.Add("ピン留め / 解除", null, (s, e) => TogglePin());
            menu.Items.Add("複数選択に追加 / 解除", null, (s, e) => ToggleMark(false));
            menu.Items.Add("削除", null, (s, e) => DeleteSelected());
            menu.Opened += (s, e) => menuOpen = true;
            menu.Closed += (s, e) => { menuOpen = false; BeginInvoke(new Action(() => { if (Form.ActiveForm != this && Visible) HidePopup(); else search.Focus(); })); };

            Deactivate += (s, e) => BeginInvoke(new Action(() => { if (!menuOpen && Form.ActiveForm != this && Visible) HidePopup(); }));

            var h = Handle; // ハンドルを先に作っておく
            Native.SendMessage(search.Handle, 0x1501, (IntPtr)1, "入力して検索…");
        }

        Label MakeTab(Rectangle r, bool pin)
        {
            var l = new Label { Bounds = r, TextAlign = ContentAlignment.MiddleCenter, Cursor = Cursors.Hand, UseMnemonic = false };
            l.Click += (s, e) => { SetTab(pin); search.Focus(); };
            Controls.Add(l);
            return l;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x20000; // CS_DROPSHADOW
                cp.ExStyle |= 0x80;       // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { int pref = 2; Native.DwmSetWindowAttribute(Handle, 33, ref pref, 4); } catch { } // Win11 角丸
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var p = UI.Round(new RectangleF(0.5f, 0.5f, ClientSize.Width - 1.5f, ClientSize.Height - 1.5f), S(8)))
            using (var pen = new Pen(UI.Border)) e.Graphics.DrawPath(pen, p);
        }

        void ApplyTheme()
        {
            UI.Init();
            BackColor = UI.Bg;
            searchBox.BackColor = UI.Bg;
            search.BackColor = UI.Panel;
            search.ForeColor = UI.Text;
            list.BackColor = UI.Bg;
            empty.BackColor = UI.Bg;
            empty.ForeColor = UI.Sub;
            previewPanel.BackColor = UI.Bg;
            hint.BackColor = UI.Bg;
            hint.ForeColor = UI.Sub;
            tabHist.BackColor = tabPin.BackColor = UI.Bg;
            try { Native.SetWindowTheme(list.Handle, UI.Dark ? "DarkMode_Explorer" : "Explorer", null); } catch { }
        }

        // ---- 表示
        public void ShowAt(Point p, IntPtr target)
        {
            this.target = target;
            ApplyTheme();
            pinTab = false;
            marks.Clear();
            suppress = true; search.Text = ""; suppress = false;
            Reload(null, 0);

            var wa = Screen.FromPoint(p).WorkingArea;
            int x = Math.Max(wa.Left, Math.Min(p.X, wa.Right - Width));
            int y = p.Y;
            if (y + Height > wa.Bottom)
            {
                y = p.Y - Height - S(30);
                if (y < wa.Top) y = wa.Bottom - Height;
            }
            Location = new Point(x, Math.Max(wa.Top, y));
            Show();
            Activate();
            Native.SetForegroundWindow(Handle);
            search.Focus();
            Invalidate(true);
        }

        public void HidePopup()
        {
            Hide();
            marks.Clear();
        }

        Clip Selected
        {
            get { int i = list.SelectedIndex; return (i >= 0 && i < view.Count) ? view[i] : null; }
        }

        public void Reload(Clip keep, int fallback)
        {
            string q = search.Text.Trim();
            IEnumerable<Clip> src = core.Store.Items;
            if (pinTab) src = src.Where(c => c.Pinned);
            if (q.Length > 0)
            {
                var words = q.Split(new[] { ' ', '　' }, StringSplitOptions.RemoveEmptyEntries);
                var ci = CultureInfo.CurrentCulture.CompareInfo;
                var opt = CompareOptions.IgnoreCase | CompareOptions.IgnoreKanaType | CompareOptions.IgnoreWidth;
                src = src.Where(c => words.All(w => ci.IndexOf(c.Text, w, opt) >= 0));
            }
            view = src.ToList();
            marks.RemoveAll(m => !core.Store.Items.Contains(m));

            list.BeginUpdate();
            list.Items.Clear();
            foreach (var c in view) list.Items.Add(c);
            list.EndUpdate();
            if (view.Count > 0)
            {
                int idx = keep != null ? view.IndexOf(keep) : -1;
                if (idx < 0) idx = Math.Max(0, Math.Min(fallback, view.Count - 1));
                list.SelectedIndex = idx;
            }

            empty.Visible = view.Count == 0;
            if (q.Length > 0) empty.Text = "一致する項目がありません";
            else if (pinTab) empty.Text = "ピン留めはまだありません\n\nよく使う項目を選んで Ctrl+P で固定できます";
            else empty.Text = "まだ何もありません\n\nテキストをコピーするとここに貯まります";

            int pins = core.Store.Items.Count(c => c.Pinned);
            tabHist.Text = "履歴";
            tabPin.Text = pins > 0 ? "ピン " + pins : "ピン";
            tabHist.Font = pinTab ? fTab : fTabOn; tabHist.ForeColor = pinTab ? UI.Sub : UI.Text;
            tabPin.Font = pinTab ? fTabOn : fTab; tabPin.ForeColor = pinTab ? UI.Text : UI.Sub;

            UpdateHint();
            list.Invalidate();
            previewPanel.Invalidate();
        }

        void UpdateHint()
        {
            if (marks.Count > 0)
                hint.Text = marks.Count + "件選択中 ―  Enter まとめて貼付　Ctrl+Enter 連続ペースト　Esc やめる";
            else if (search.Text.Length > 0)
                hint.Text = "↑↓ 移動　Enter 貼付　Esc 検索をクリア";
            else
                hint.Text = "1-9 / Enter 貼付　Space 複数選択　Ctrl+P ピン　Del 削除　Tab 切替";
        }

        void SetTab(bool pin)
        {
            if (pinTab == pin) return;
            pinTab = pin;
            Reload(null, 0);
        }

        // ---- キー操作
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            bool emptySearch = search.Text.Length == 0;
            switch (keyData)
            {
                case Keys.Escape:
                    if (marks.Count > 0) { marks.Clear(); Reload(Selected, 0); }
                    else if (!emptySearch) search.Clear();
                    else HidePopup();
                    return true;
                case Keys.Up: MoveSel(-1); return true;
                case Keys.Down: MoveSel(1); return true;
                case Keys.PageUp: MoveSel(-Rows); return true;
                case Keys.PageDown: MoveSel(Rows); return true;
                case Keys.Enter:
                case Keys.Shift | Keys.Enter: PasteSelected(); return true;
                case Keys.Control | Keys.Enter: QueueSelected(); return true;
                case Keys.Tab:
                case Keys.Shift | Keys.Tab: SetTab(!pinTab); return true;
                case Keys.Control | Keys.P: TogglePin(); return true;
                case Keys.Delete: if (emptySearch) { DeleteSelected(); return true; } break;
                case Keys.Space: if (emptySearch) { ToggleMark(true); return true; } break;
            }

            if (emptySearch && (keyData & Keys.Modifiers) == Keys.None)
            {
                Keys key = keyData & Keys.KeyCode;
                // IME オンでも数字・スペースは即操作にする（変換前に横取り）
                if (key == Keys.ProcessKey && !Composing())
                {
                    key = (Keys)Native.ImmGetVirtualKey(msg.HWnd);
                    if (key == Keys.Space) { ToggleMark(true); return true; }
                }
                int n = -1;
                if (key >= Keys.D1 && key <= Keys.D9) n = key - Keys.D1;
                else if (key >= Keys.NumPad1 && key <= Keys.NumPad9) n = key - Keys.NumPad1;
                if (n >= 0) { if (n < view.Count) PasteClip(view[n]); return true; }
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        bool Composing()
        {
            IntPtr ctx = Native.ImmGetContext(search.Handle);
            if (ctx == IntPtr.Zero) return false;
            try { return Native.ImmGetCompositionStringW(ctx, 0x0008, IntPtr.Zero, 0) > 0; }
            finally { Native.ImmReleaseContext(search.Handle, ctx); }
        }

        void MoveSel(int d)
        {
            if (view.Count == 0) return;
            list.SelectedIndex = Math.Max(0, Math.Min(view.Count - 1, list.SelectedIndex + d));
        }

        void ListMouseUp(object s, MouseEventArgs e)
        {
            int i = list.IndexFromPoint(e.Location);
            if (i < 0 || i >= view.Count) return;
            list.SelectedIndex = i;
            if (e.Button == MouseButtons.Left)
            {
                if ((ModifierKeys & Keys.Control) != 0) ToggleMark(false);
                else PasteClip(view[i]);
            }
            else if (e.Button == MouseButtons.Right) menu.Show(list, e.Location);
        }

        // ---- アクション
        void PasteClip(Clip c)
        {
            HidePopup();
            core.PasteText(c.Text, target, true);
        }

        void PasteSelected()
        {
            if (marks.Count > 0)
            {
                string joined = string.Join("\r\n", marks.Select(m => m.Text));
                HidePopup();
                core.PasteText(joined, target, false);
            }
            else if (Selected != null) PasteClip(Selected);
        }

        void QueueSelected()
        {
            var items = marks.Count > 0 ? marks.Select(m => m.Text).ToList()
                      : Selected != null ? new List<string> { Selected.Text } : null;
            if (items == null) return;
            HidePopup();
            core.StartQueue(items);
            if (target != IntPtr.Zero) Native.SetForegroundWindow(target);
        }

        void ToggleMark(bool advance)
        {
            var c = Selected;
            if (c == null) return;
            if (marks.Contains(c)) marks.Remove(c); else marks.Add(c);
            if (advance) MoveSel(1);
            list.Invalidate();
            UpdateHint();
        }

        void TogglePin()
        {
            var c = Selected;
            if (c == null) return;
            core.Store.TogglePin(c);
            Reload(c, list.SelectedIndex);
        }

        void DeleteSelected()
        {
            var c = Selected;
            if (c == null) return;
            int idx = list.SelectedIndex;
            marks.Remove(c);
            core.Store.Remove(c);
            Reload(null, idx);
        }

        // ---- 描画
        void PaintSearchBox(object s, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = searchBox.ClientRectangle;
            using (var p = UI.Round(new RectangleF(0, 0, r.Width - 1, r.Height - 1), S(6)))
            using (var b = new SolidBrush(UI.Panel)) g.FillPath(b, p);
            using (var b = new SolidBrush(UI.Accent)) g.FillRectangle(b, S(6), r.Height - S(2), r.Width - S(12), S(2));
        }

        void DrawItem(object s, DrawItemEventArgs e)
        {
            var g = e.Graphics;
            var r = e.Bounds;
            using (var b = new SolidBrush(UI.Bg)) g.FillRectangle(b, r);
            if (e.Index < 0 || e.Index >= view.Count) return;
            var c = view[e.Index];
            bool sel = (e.State & DrawItemState.Selected) != 0;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            if (sel)
            {
                using (var p = UI.Round(new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), S(6)))
                using (var b = new SolidBrush(UI.Sel)) g.FillPath(b, p);
            }

            var center = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding;
            int x = r.X + S(6);
            var numRect = new Rectangle(x, r.Y, S(24), r.Height);
            int mi = marks.IndexOf(c);
            if (mi >= 0)
            {
                int d = S(20);
                var cr = new Rectangle(numRect.X + (numRect.Width - d) / 2, r.Y + (r.Height - d) / 2, d, d);
                using (var b = new SolidBrush(UI.Accent)) g.FillEllipse(b, cr);
                TextRenderer.DrawText(g, (mi + 1).ToString(), fSmall, cr, UI.AccentText, center);
            }
            else if (search.Text.Length == 0 && e.Index < 9)
            {
                TextRenderer.DrawText(g, (e.Index + 1).ToString(), fSmall, numRect, UI.Sub, center);
            }
            x += S(30);

            int ageW = S(66);
            var ageRect = new Rectangle(r.Right - ageW - S(8), r.Y, ageW, r.Height);
            TextRenderer.DrawText(g, UI.Age(c.Time), fSmall, ageRect, UI.Sub,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            int right = ageRect.Left - S(4);
            if (c.Pinned)
            {
                var pr = new Rectangle(right - S(18), r.Y, S(18), r.Height);
                TextRenderer.DrawText(g, "★", fSmall, pr, UI.Accent, center);
                right -= S(22);
            }
            TextRenderer.DrawText(g, UI.OneLine(c.Text, 300), fItem, new Rectangle(x, r.Y, right - x, r.Height), UI.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        void PaintPreview(object s, PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = previewPanel.ClientRectangle;
            g.Clear(UI.Bg);
            using (var p = UI.Round(new RectangleF(0, 0, r.Width - 1, r.Height - 1), S(8)))
            using (var b = new SolidBrush(UI.Panel)) g.FillPath(b, p);
            var c = Selected;
            if (c == null) return;

            int lines = 1;
            foreach (char ch in c.Text) if (ch == '\n') lines++;
            string info = c.Text.Length.ToString("N0") + " 文字" + (lines > 1 ? "  ·  " + lines + " 行" : "") +
                          "  ·  " + UI.Age(c.Time) + (c.Pinned ? "  ·  ★ ピン留め" : "");
            int ip = S(12);
            TextRenderer.DrawText(g, info, fSmall, new Rectangle(ip, S(7), r.Width - ip * 2, S(18)), UI.Sub,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            string body = c.Text.Length > 1000 ? c.Text.Substring(0, 1000) : c.Text;
            body = body.Replace("\t", "    ");
            TextRenderer.DrawText(g, body, fBody, new Rectangle(ip, S(28), r.Width - ip * 2, r.Height - S(34)), UI.Text,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix |
                TextFormatFlags.EndEllipsis | TextFormatFlags.TextBoxControl);
        }
    }

    // ------------------------------------------------------------------ 連続モード表示
    class QueueOverlay : Form
    {
        List<string> items = new List<string>();
        string key = "";
        bool done;
        readonly WinTimer hideTimer;
        readonly Font fTitle, fBody, fSmall;

        static int S(int v) { return UI.S(v); }

        public QueueOverlay()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            Opacity = 0.96;
            Size = new Size(S(330), S(82));
            fTitle = UI.F(10f, FontStyle.Bold);
            fBody = UI.F(9.5f, FontStyle.Regular);
            fSmall = UI.F(8.5f, FontStyle.Regular);
            hideTimer = new WinTimer { Interval = 1300 };
            hideTimer.Tick += (s, e) => { hideTimer.Stop(); Hide(); };
            var h = Handle;
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x08 | 0x80 | 0x08000000 | 0x20; // TOPMOST | TOOLWINDOW | NOACTIVATE | TRANSPARENT
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try { int pref = 2; Native.DwmSetWindowAttribute(Handle, 33, ref pref, 4); } catch { }
        }

        public void ShowQueue(List<string> q, string key)
        {
            items = new List<string>(q);
            this.key = key;
            done = false;
            hideTimer.Stop();
            Place();
            if (!Visible) Show();
            Invalidate();
        }

        public void ShowDone()
        {
            done = true;
            Invalidate();
            hideTimer.Stop(); hideTimer.Start();
        }

        public void HideNow() { hideTimer.Stop(); Hide(); }

        void Place()
        {
            var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            Location = new Point(wa.Right - Width - S(16), wa.Bottom - Height - S(16));
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(UI.Bg);
            using (var pen = new Pen(UI.Border))
            using (var p = UI.Round(new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), S(8))) g.DrawPath(pen, p);
            using (var b = new SolidBrush(UI.Accent)) g.FillRectangle(b, 0, S(12), S(4), Height - S(24));

            int x = S(16), w = Width - S(32);
            var one = TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            string title = done ? "✓ 連続ペースト完了" : "連続ペースト";
            TextRenderer.DrawText(g, title, fTitle, new Rectangle(x, S(10), w, S(22)), UI.Text, one);
            if (!done)
                TextRenderer.DrawText(g, items.Count + " 件", fTitle, new Rectangle(x, S(10), w, S(22)), UI.Accent,
                    TextFormatFlags.Right | TextFormatFlags.SingleLine);

            string body = done ? "すべて貼り付けました"
                        : items.Count == 0 ? "コピーするたびに、ここへ順番に貯まります"
                        : "次 →  " + UI.OneLine(items[0], 200);
            TextRenderer.DrawText(g, body, fBody, new Rectangle(x, S(34), w, S(20)), UI.Text, one);

            if (!done)
            {
                string sub = items.Count == 0 ? key + " でキャンセル" : "Ctrl+V で順番に貼り付け  ·  " + key + " で終了";
                TextRenderer.DrawText(g, sub, fSmall, new Rectangle(x, S(56), w, S(18)), UI.Sub, one);
            }
        }
    }
}
