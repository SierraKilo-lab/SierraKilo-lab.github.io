using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;

namespace CoordinateAssistant.Desktop;
internal static class MonitorAreas
{
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public NativeRect Monitor, Work; public uint Flags; }
    private delegate bool MonitorCallback(IntPtr monitor, IntPtr deviceContext, ref NativeRect rectangle, IntPtr data);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumDisplayMonitors(IntPtr deviceContext, IntPtr clipRectangle, MonitorCallback callback, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
    public static Rect[] GetWorkAreas(DpiScale dpi)
    {
        var areas = new List<Rect>();
        bool Read(IntPtr monitor, IntPtr context, ref NativeRect rectangle, IntPtr data)
        {
            var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
            if (GetMonitorInfo(monitor, ref info))
            {
                var r = info.Work;
                areas.Add(new(r.Left / dpi.DpiScaleX, r.Top / dpi.DpiScaleY, (r.Right - r.Left) / dpi.DpiScaleX, (r.Bottom - r.Top) / dpi.DpiScaleY));
            }
            return true;
        }
        if (!EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, Read, IntPtr.Zero) || areas.Count == 0)
        {
            System.Diagnostics.Trace.WriteLine("Monitor work areas unavailable; using the primary work area.");
            return [SystemParameters.WorkArea];
        }
        return areas.ToArray();
    }
}
