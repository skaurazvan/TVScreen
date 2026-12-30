// TV Screen - Windows calls: monitors, virtual monitor, speakers.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Microsoft.Win32;

static class Win
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; public Rectangle Rect { get { return Rectangle.FromLTRB(L, T, R, B); } } }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DISPLAY_DEVICE
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DEVMODE
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public short dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public int dmFields, dmPositionX, dmPositionY, dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public short dmLogPixels;
        public int dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency;
        public int dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
    }
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MONITORINFOEX
    {
        public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string szDevice;
    }
    public delegate bool MonitorProc(IntPtr mon, IntPtr dc, IntPtr rect, IntPtr data);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplayDevicesW(string dev, int i, ref DISPLAY_DEVICE d, int flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettingsExW(string dev, int mode, ref DEVMODE m, int flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int ChangeDisplaySettingsExW(string dev, ref DEVMODE m, IntPtr hwnd, int flags, IntPtr param);
    [DllImport("user32.dll")] public static extern int SetDisplayConfig(int n, IntPtr p, int m, IntPtr q, int flags);
    [DllImport("user32.dll")] public static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonitorProc proc, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool GetMonitorInfoW(IntPtr mon, ref MONITORINFOEX info);
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("kernel32.dll")] public static extern uint SetThreadExecutionState(uint flags);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

    [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr c);
    // Per-monitor awareness, so positions are true pixels even when the TV and the PC use different scaling.
    public static void BeDpiAware() { try { if (SetProcessDpiAwarenessContext(new IntPtr(-4))) return; } catch (Exception) { } SetProcessDPIAware(); }

    public static Rectangle? MonitorArea(string device)
    {
        Rectangle? found = null;
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate(IntPtr mon, IntPtr dc, IntPtr r, IntPtr data)
        {
            MONITORINFOEX info = new MONITORINFOEX(); info.cbSize = Marshal.SizeOf(typeof(MONITORINFOEX));
            if (GetMonitorInfoW(mon, ref info) && string.Equals(info.szDevice, device, StringComparison.OrdinalIgnoreCase)) found = info.rcMonitor.Rect;
            return true;
        }, IntPtr.Zero);
        return found;
    }
}

// The extra monitor. Uses Parsec's free, signed display driver. The driver unplugs the
// monitor by itself when this program stops talking to it, so a crash leaves nothing behind.
sealed class VirtualMonitor : IDisposable
{
    static readonly Guid Adapter = new Guid("00b41627-04c4-429e-a26e-0265cf50c8fa");
    const uint Add = 0x0022E004, Remove = 0x0022A008, Update = 0x0022A00C;

    [StructLayout(LayoutKind.Sequential)] struct IfData { public int cb; public Guid g; public int flags; public IntPtr r; }
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern IntPtr SetupDiGetClassDevsW(ref Guid g, IntPtr e, IntPtr h, int flags);
    [DllImport("setupapi.dll")] static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr d, ref Guid g, int i, ref IfData data);
    [DllImport("setupapi.dll", CharSet = CharSet.Unicode)] static extern bool SetupDiGetDeviceInterfaceDetailW(IntPtr set, ref IfData data, IntPtr detail, int size, out int needed, IntPtr info);
    [DllImport("setupapi.dll")] static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateFileW(string p, uint access, int share, IntPtr sec, int mode, uint flags, IntPtr t);
    [DllImport("kernel32.dll")] static extern bool DeviceIoControl(IntPtr h, uint code, IntPtr i, int il, IntPtr o, int ol, IntPtr ret, IntPtr ov);
    [DllImport("kernel32.dll")] static extern bool GetOverlappedResultEx(IntPtr h, IntPtr ov, out int n, int ms, bool alert);
    [DllImport("kernel32.dll")] static extern bool CancelIoEx(IntPtr h, IntPtr ov);
    [DllImport("kernel32.dll")] static extern IntPtr CreateEventW(IntPtr s, bool manual, bool initial, IntPtr name);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

    static readonly IntPtr Invalid = new IntPtr(-1);
    IntPtr handle = Invalid;
    int index = -1;
    volatile bool alive;
    Thread ping;
    readonly object io = new object();
    public string Device { get; private set; }

    static IntPtr Open()
    {
        Guid g = Adapter;
        IntPtr set = SetupDiGetClassDevsW(ref g, IntPtr.Zero, IntPtr.Zero, 0x12);
        if (set == Invalid || set == IntPtr.Zero) return Invalid;
        try
        {
            for (int i = 0; ; i++)
            {
                IfData d = new IfData(); d.cb = Marshal.SizeOf(typeof(IfData));
                if (!SetupDiEnumDeviceInterfaces(set, IntPtr.Zero, ref g, i, ref d)) return Invalid;
                int need;
                SetupDiGetDeviceInterfaceDetailW(set, ref d, IntPtr.Zero, 0, out need, IntPtr.Zero);
                if (need < 8) continue;
                IntPtr buf = Marshal.AllocHGlobal(need);
                try
                {
                    Marshal.WriteInt32(buf, IntPtr.Size == 8 ? 8 : 6);
                    if (!SetupDiGetDeviceInterfaceDetailW(set, ref d, buf, need, out need, IntPtr.Zero)) continue;
                    // NORMAL | NO_BUFFERING | OVERLAPPED | WRITE_THROUGH
                    IntPtr h = CreateFileW(Marshal.PtrToStringUni(new IntPtr(buf.ToInt64() + 4)), 0xC0000000, 3, IntPtr.Zero, 3, 0xE0000080, IntPtr.Zero);
                    if (h != Invalid && h != IntPtr.Zero) return h;
                }
                finally { Marshal.FreeHGlobal(buf); }
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
    }

    public static bool DriverInstalled()
    {
        try { IntPtr h = Open(); if (h == Invalid) return false; CloseHandle(h); return true; }
        catch (Exception) { return false; }
    }

    int Control(uint code, byte[] payload)
    {
        lock (io)
        {
            if (handle == Invalid) throw new IOException("The second-monitor driver is not open.");
            // One unmanaged block: input 32, output 8, OVERLAPPED 32. Leaked on purpose if the
            // driver never finishes, because it may still write to it.
            IntPtr mem = Marshal.AllocHGlobal(72);
            for (int i = 0; i < 72; i++) Marshal.WriteByte(mem, i, 0);
            if (payload != null) Marshal.Copy(payload, 0, mem, payload.Length);
            IntPtr ov = new IntPtr(mem.ToInt64() + 40), ev = CreateEventW(IntPtr.Zero, true, false, IntPtr.Zero);
            Marshal.WriteIntPtr(ov, IntPtr.Size * 2 + 8, ev);
            int n;
            DeviceIoControl(handle, code, mem, 32, new IntPtr(mem.ToInt64() + 32), 4, IntPtr.Zero, ov);
            bool ok = GetOverlappedResultEx(handle, ov, out n, 8000, false);
            bool pending = !ok && Marshal.ReadIntPtr(ov).ToInt64() == 0x103;
            if (pending) { CancelIoEx(handle, ov); GetOverlappedResultEx(handle, ov, out n, 2000, false); pending = Marshal.ReadIntPtr(ov).ToInt64() == 0x103; }
            int result = Marshal.ReadInt32(mem, 32);
            if (!pending) { CloseHandle(ev); Marshal.FreeHGlobal(mem); }
            if (!ok) throw new IOException("The second-monitor driver did not answer.");
            return result;
        }
    }

    static HashSet<string> Attached()
    {
        HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; ; i++)
        {
            Win.DISPLAY_DEVICE d = new Win.DISPLAY_DEVICE(); d.cb = Marshal.SizeOf(typeof(Win.DISPLAY_DEVICE));
            if (!Win.EnumDisplayDevicesW(null, i, ref d, 0)) return names;
            if ((d.StateFlags & 1) == 0) continue;
            bool ours = d.DeviceString.IndexOf("Parsec Virtual", StringComparison.OrdinalIgnoreCase) >= 0;
            for (int k = 0; !ours && k < 4; k++)
            {
                Win.DISPLAY_DEVICE m = new Win.DISPLAY_DEVICE(); m.cb = d.cb;
                if (!Win.EnumDisplayDevicesW(d.DeviceName, k, ref m, 0)) break;
                ours = m.DeviceID.IndexOf("PSCCDD0", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            if (ours) names.Add(d.DeviceName);
        }
    }

    // Plugs the monitor in and waits until Windows shows it. Call from a worker thread.
    public void Plug(int width, int height)
    {
        string test = Environment.GetEnvironmentVariable("TVSCREEN_TEST_DISPLAY");   // for testing without the driver
        if (!string.IsNullOrEmpty(test)) { Device = test; Width = width; Height = height; return; }
        HashSet<string> before = Attached();
        handle = Open();
        if (handle == Invalid) throw new IOException("The second-monitor driver is not installed. Press Set up first.");
        try
        {
            alive = true;
            ping = new Thread(delegate() { while (alive) { try { Control(Update, null); } catch (Exception) { } Thread.Sleep(100); } });
            ping.IsBackground = true; ping.Start();
            index = Control(Add, null);
            Control(Update, null);
            Stopwatch t = Stopwatch.StartNew(); bool nudged = false;
            while (Device == null)
            {
                if (t.ElapsedMilliseconds > 12000) throw new IOException("Windows did not show the second monitor. Press Windows+P, choose Extend, and try again.");
                Thread.Sleep(150);
                foreach (string name in Attached()) if (!before.Contains(name) && Win.MonitorArea(name) != null) Device = name;
                if (Device == null && !nudged && t.ElapsedMilliseconds > 3000) { nudged = true; Win.SetDisplayConfig(0, IntPtr.Zero, 0, IntPtr.Zero, 0x84); }
            }
            Shape(width, height);
            Rectangle? now = Win.MonitorArea(Device); Width = now == null ? 1920 : now.Value.Width; Height = now == null ? 1080 : now.Value.Height;
        }
        catch (Exception) { Dispose(); throw; }
    }

    public int Width { get; private set; }
    public int Height { get; private set; }

    static Win.DEVMODE NewMode() { Win.DEVMODE m = new Win.DEVMODE(); m.dmSize = (short)Marshal.SizeOf(typeof(Win.DEVMODE)); return m; }

    bool Now(int w, int h) { Win.DEVMODE m = NewMode(); return Win.EnumDisplaySettingsExW(Device, -1, ref m, 0) && m.dmPelsWidth == w && m.dmPelsHeight == h; }

    // Gives the monitor the wanted size, or else the size it offers with the nearest shape.
    void Shape(int width, int height)
    {
        List<KeyValuePair<double, Size>> sizes = new List<KeyValuePair<double, Size>>();
        for (int i = 0; ; i++)
        {
            Win.DEVMODE m = NewMode(); if (!Win.EnumDisplaySettingsExW(Device, i, ref m, 0)) break;
            if (m.dmDisplayFrequency != 60 || m.dmPelsWidth < 1280 || (long)m.dmPelsWidth * m.dmPelsHeight > (long)(width * 1.25 * height)) continue;
            double shape = Math.Abs(Math.Log((double)m.dmPelsWidth / m.dmPelsHeight * height / width)), area = Math.Abs(Math.Log((double)m.dmPelsWidth * m.dmPelsHeight / width / height));
            sizes.Add(new KeyValuePair<double, Size>(3 * shape + area, new Size(m.dmPelsWidth, m.dmPelsHeight)));
        }
        sizes.Sort(delegate(KeyValuePair<double, Size> a, KeyValuePair<double, Size> b) { return a.Key.CompareTo(b.Key); });
        for (int i = 0; i < sizes.Count && i < 4; i++)
        {
            Size z = sizes[i].Value; if (i > 0 && z == sizes[i - 1].Value) continue;
            Win.DEVMODE m = NewMode(); m.dmPelsWidth = z.Width; m.dmPelsHeight = z.Height; m.dmDisplayFrequency = 60; m.dmFields = 0x80000 | 0x100000 | 0x400000;
            if (Win.ChangeDisplaySettingsExW(Device, ref m, IntPtr.Zero, 1, IntPtr.Zero) != 0) continue;
            for (int k = 0; k < 20; k++) { Thread.Sleep(100); if (Now(z.Width, z.Height)) return; }
        }
    }

    const string Sizes = @"SOFTWARE\Parsec\vdd";      // the driver reads up to five extra sizes from here
    static RegistryKey Machine() { return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64); }
    static int Number(RegistryKey k, string name) { object o = k.GetValue(name); return o is int ? (int)o : 0; }

    public static bool Knows(int w, int h)
    {
        try
        {
            using (RegistryKey m = Machine())
                for (int i = 0; i < 5; i++) using (RegistryKey k = m.OpenSubKey(Sizes + "\\" + i)) if (k != null && Number(k, "width") == w && Number(k, "height") == h && Number(k, "hz") == 60) return true;
        }
        catch (Exception) { }
        return false;
    }

    // Removes the sizes that this program added.
    public static void Forget()
    {
        using (RegistryKey m = Machine()) for (int i = 0; i < 5; i++)
        {
            bool own; using (RegistryKey k = m.OpenSubKey(Sizes + "\\" + i)) own = k != null && Number(k, "TVScreen") == 1;
            if (own) m.DeleteSubKeyTree(Sizes + "\\" + i, false);
        }
    }

    // Needs administrator rights. Uses a free place, or one this program filled before; never somebody else's.
    public static bool Teach(int w, int h)
    {
        if (w < 640 || h < 480 || w > 4096 || h > 4096 || w % 2 != 0 || h % 2 != 0) return false;
        if (Knows(w, h)) return true;
        using (RegistryKey m = Machine())
        {
            int free = -1, own = -1;
            for (int i = 0; i < 5; i++) using (RegistryKey k = m.OpenSubKey(Sizes + "\\" + i)) { if (k == null || Number(k, "width") == 0) { if (free < 0) free = i; } else if (Number(k, "TVScreen") == 1 && own < 0) own = i; }
            int place = free >= 0 ? free : own; if (place < 0) return false;
            using (RegistryKey k = m.CreateSubKey(Sizes + "\\" + place)) { k.SetValue("width", w, RegistryValueKind.DWord); k.SetValue("height", h, RegistryValueKind.DWord); k.SetValue("hz", 60, RegistryValueKind.DWord); k.SetValue("TVScreen", 1, RegistryValueKind.DWord); }
        }
        return true;
    }

    public void Dispose()
    {
        if (handle != Invalid && index >= 0)
        {
            try { Control(Remove, new byte[] { (byte)(index >> 8), (byte)index }); Control(Update, null); } catch (Exception) { }
        }
        index = -1; alive = false;
        if (ping != null) ping.Join(1500);
        ping = null;
        lock (io) { if (handle != Invalid) CloseHandle(handle); handle = Invalid; }
        Device = null;
    }
}

static class Speakers
{
    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Enumerator { }
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IEnumerator { int EnumAudioEndpoints(int f, int m, out IntPtr c); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDevice { [PreserveSig] int Activate(ref Guid id, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IVolume
    {
        int RegisterControlChangeNotify(IntPtr p); int UnregisterControlChangeNotify(IntPtr p); int GetChannelCount(out int n);
        int SetMasterVolumeLevel(float f, IntPtr g); int SetMasterVolumeLevelScalar(float f, IntPtr g); int GetMasterVolumeLevel(out float f); int GetMasterVolumeLevelScalar(out float f);
        int SetChannelVolumeLevel(int c, float f, IntPtr g); int SetChannelVolumeLevelScalar(int c, float f, IntPtr g); int GetChannelVolumeLevel(int c, out float f); int GetChannelVolumeLevelScalar(int c, out float f);
        int SetMute([MarshalAs(UnmanagedType.Bool)] bool m, IntPtr g); int GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }

    // Returns true if this call changed something.
    public static bool Mute(bool on)
    {
        try
        {
            IDevice d; object o; Guid id = typeof(IVolume).GUID;
            if (((IEnumerator)new Enumerator()).GetDefaultAudioEndpoint(0, 1, out d) != 0) return false;
            if (d.Activate(ref id, 23, IntPtr.Zero, out o) != 0) return false;
            IVolume v = (IVolume)o; bool now; v.GetMute(out now);
            if (now == on) return false;
            v.SetMute(on, IntPtr.Zero); return true;
        }
        catch (Exception) { return false; }
    }
}
