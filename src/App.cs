// TV Screen - use an Apple TV as a wireless second monitor, or copy the PC's screen to it.
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

[assembly: AssemblyTitle("TV Screen")]
[assembly: AssemblyProduct("TV Screen")]
[assembly: AssemblyVersion("1.5.2.0")]

static class Program
{
    public static readonly string Folder = AppDomain.CurrentDomain.BaseDirectory;
    public static readonly string Engine = Path.Combine(Folder, "tvscreen-engine.exe");
    public static readonly string Data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TVScreen");

    // Asks a running TV Screen to close, for the installer. 0 = nothing runs any more.
    static int Quit()
    {
        try { using (EventWaitHandle w = EventWaitHandle.OpenExisting("TVScreen-7d1c-quit")) w.Set(); }
        catch (Exception) { Kill("TVScreen"); }                       // 1.4 and older do not know this signal
        for (int i = 0; i < 60; i++)
        {
            try { using (Mutex.OpenExisting("TVScreen-7d1c")) { } } catch (WaitHandleCannotBeOpenedException) { break; } catch (Exception) { }
            Thread.Sleep(250); if (i == 48) Kill("TVScreen");
        }
        Kill("tvscreen-engine"); return 0;
    }

    static void Kill(string name)
    {
        using (Process me = Process.GetCurrentProcess()) foreach (Process p in Process.GetProcessesByName(name))
            try { if (p.Id != me.Id && p.SessionId == me.SessionId) { p.Kill(); p.WaitForExit(3000); } } catch (Exception) { }
    }

    static bool told;
    static void Crash(Exception x)
    {
        try { File.AppendAllText(Path.Combine(Data, "errors.log"), DateTime.Now + " " + x + "\r\n\r\n"); } catch (Exception) { }
        if (told) return; told = true;
        MessageBox.Show("Something went wrong inside TV Screen, but it keeps running.\n\n" + x.Message + "\n\nDetails are in errors.log in " + Data, "TV Screen", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--setup") return Setup.RunElevated();
        if (args.Length == 1 && args[0] == "--unsetup") return Setup.UndoElevated();
        if (args.Length == 1 && args[0] == "--quit") return Quit();
        if (args.Length == 3 && args[0] == "--choose")      // from the installer: start with Windows, connect by itself
        {
            Directory.CreateDirectory(Data); Autostart.On = args[1] == "1"; new Settings().Set("reconnect", args[2] == "1"); return 0;
        }
        if (args.Length == 3 && args[0] == "--shape") return Setup.TeachElevated(args[1], args[2]);
        bool first;
        using (Mutex one = new Mutex(true, "TVScreen-7d1c", out first))
        {
            // Started again while it sits beside the clock: bring that window back.
            bool quiet = args.Length == 1 && args[0] == "--quiet"; if (!first && quiet) return 0;
            if (!first) { try { using (EventWaitHandle w = EventWaitHandle.OpenExisting("TVScreen-7d1c-show")) w.Set(); } catch (Exception) { } return 0; }
            Win.BeDpiAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Directory.CreateDirectory(Data);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { Crash(e.Exception); };
            Application.Run(new MainForm(quiet, args.Length == 1 && args[0] == "--updated"));
        }
        return 0;
    }
}

// One-time setup, run with administrator rights after the person agrees.
static class Setup
{
    const string Url = "https://builds.parsec.app/vdd/parsec-vdd-0.45.0.0.exe";
    const string Sha = "e23332448fdaf5aa017cb308db5ef6855fac526a7ded05d80c039404126d5362";

    static int Run(string file, string args)
    {
        ProcessStartInfo i = new ProcessStartInfo(file, args); i.UseShellExecute = false; i.CreateNoWindow = true;
        using (Process p = Process.Start(i)) { if (!p.WaitForExit(180000)) return -1; return p.ExitCode; }
    }

    // Adds one screen size to the monitor driver and restarts the driver, so that it reads it. 0 = done, 6 = not possible, 7 = after a restart of the PC
    public static int TeachElevated(string w, string h)
    {
        try
        {
            if (!VirtualMonitor.Teach(int.Parse(w), int.Parse(h))) return 6;
            int code = Run(Path.Combine(Environment.SystemDirectory, "pnputil.exe"), "/restart-device /deviceid \"Root\\Parsec\\VDA\"");
            for (int i = 0; i < 30; i++) { Thread.Sleep(400); if (VirtualMonitor.DriverInstalled()) return code == 0 ? 0 : 7; }
            return 7;
        }
        catch (Exception) { return 6; }
    }

    // Takes back what the setup changed, except the driver: other programs may use that.
    public static int UndoElevated()
    {
        try { Run(Path.Combine(Environment.SystemDirectory, "netsh.exe"), "advfirewall firewall delete rule name=all program=\"" + Program.Engine + "\""); VirtualMonitor.Forget(); return 0; }
        catch (Exception) { return 1; }
    }

    // 0 = done, 2 = firewall, 3 = download, 4 = checksum, 5 = driver
    public static int RunElevated()
    {
        try
        {
            string netsh = Path.Combine(Environment.SystemDirectory, "netsh.exe");
            Run(netsh, "advfirewall firewall delete rule name=all program=\"" + Program.Engine + "\"");
            if (Run(netsh, "advfirewall firewall add rule name=\"TV Screen (Apple TV)\" dir=in action=allow program=\"" + Program.Engine + "\" profile=any remoteip=localsubnet enable=yes") != 0) return 2;
            if (VirtualMonitor.DriverInstalled()) return 0;
            string dir = Path.Combine(Path.GetTempPath(), "TVScreen-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            string file = Path.Combine(dir, "parsec-vdd.exe");
            try
            {
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                try { using (WebClient w = new WebClient()) w.DownloadFile(Url, file); } catch (Exception) { return 3; }
                // Kept open for reading only, so nobody can swap the file between check and start.
                using (FileStream f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    string got; using (SHA256 h = SHA256.Create()) got = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
                    if (got != Sha) return 4;
                    Run(file, "/S");
                }
                for (int i = 0; i < 40; i++) { if (VirtualMonitor.DriverInstalled()) return 0; Thread.Sleep(500); }
                return 5;
            }
            finally { try { Directory.Delete(dir, true); } catch (Exception) { } }
        }
        catch (Exception) { return 5; }
    }
}

class Tv
{
    public string Name, Model, Ip, Id; public int Port;
    public DateTime Seen, Added = DateTime.UtcNow; public int State;                                        // when it last answered; one of these
    public const int Looking = 0, Online = 1, Offline = 2;
    public string Now { get { return State == Online ? "Online" : State == Offline ? "Offline" : "Looking..."; } }
    public Color NowTint { get { return State == Online ? Ui.Good : State == Offline ? Ui.Dim : Ui.Accent; } }
    public bool Same(Tv t) { return !string.IsNullOrEmpty(Id) && !string.IsNullOrEmpty(t.Id) ? string.Equals(Id, t.Id, StringComparison.OrdinalIgnoreCase) : Ip == t.Ip; }

    // One screen as text for the settings file.
    public string Pack() { return string.Join("|", new[] { Name, Model, Ip, Port.ToString(), Id }.Select(delegate(string x) { return Uri.EscapeDataString(x ?? ""); }).ToArray()); }
    public static Tv Unpack(string s)
    {
        string[] p = s.Split(new char[] { '|' }); int port; IPAddress ip; if (p.Length != 5) return null;
        for (int i = 0; i < 5; i++) p[i] = Uri.UnescapeDataString(p[i]);
        if (!IPAddress.TryParse(p[2], out ip) || !int.TryParse(p[3], out port)) return null;
        Tv t = new Tv(); t.Name = p[0]; t.Model = p[1]; t.Ip = p[2]; t.Port = port; t.Id = p[4]; return t;
    }
    public bool Apple { get { return (Model ?? "").StartsWith("AppleTV"); } }
    public bool Mac { get { string m = Model ?? ""; return m.StartsWith("Mac") || m.StartsWith("iMac"); } }
    public string It { get { return Mac ? "Mac" : "TV"; } }                      // for sentences: the TV, the Mac
    public string Picture { get { return Mac ? (Model.StartsWith("iMac") || Model.StartsWith("Macmini") ? "tv" : "laptop") : Apple ? "box" : "tv"; } }
    public string Kind
    {
        get
        {
            switch (Model ?? "")
            {
                case "AppleTV5,3": return "Apple TV HD";
                case "AppleTV6,2": return "Apple TV 4K (1st generation)";
                case "AppleTV11,1": return "Apple TV 4K (2nd generation)";
                case "AppleTV14,1": return "Apple TV 4K (3rd generation)";
            }
            return Mac ? "Mac, receives by AirPlay" : Apple ? "Apple TV" : string.IsNullOrEmpty(Model) ? "Typed address" : "AirPlay TV, not an Apple TV";
        }
    }
}

class Settings
{
    readonly string file = Path.Combine(Program.Data, "settings.txt");
    readonly Dictionary<string, string> map = new Dictionary<string, string>();
    public Settings() { try { foreach (string l in File.ReadAllLines(file)) { int i = l.IndexOf('='); if (i > 0) map[l.Substring(0, i)] = l.Substring(i + 1); } } catch (Exception) { } }
    public string Get(string k, string d) { string v; return map.TryGetValue(k, out v) ? v : d; }
    public bool On(string k, bool d) { return Get(k, d ? "1" : "0") == "1"; }
    public void Set(string k, string v)
    {
        map[k] = (v ?? "").Replace("\r", "").Replace("\n", "");
        StringBuilder s = new StringBuilder(); foreach (KeyValuePair<string, string> p in map) s.AppendLine(p.Key + "=" + p.Value);
        try { File.WriteAllText(file, s.ToString()); } catch (Exception) { }
    }
    public void Set(string k, bool v) { Set(k, v ? "1" : "0"); }
}

// Runs tvscreen-engine.exe, which finds the Apple TV and sends picture and sound.
class EngineProcess
{
    Process p; readonly object gate = new object();
    public Action<string> Line; public Func<string, string> Ask; public Action<int> Ended;
    public bool Stopping;

    public void Start(string args)
    {
        ProcessStartInfo i = new ProcessStartInfo(Program.Engine, args);
        i.UseShellExecute = false; i.CreateNoWindow = true; i.RedirectStandardInput = i.RedirectStandardOutput = i.RedirectStandardError = true;
        i.StandardOutputEncoding = i.StandardErrorEncoding = Encoding.UTF8; i.WorkingDirectory = Program.Folder;
        p = Process.Start(i);
        Thread a = new Thread(delegate() { Read(p.StandardOutput, true); }), b = new Thread(delegate() { Read(p.StandardError, false); });
        a.IsBackground = b.IsBackground = true; a.Start(); b.Start();
        Thread w = new Thread(delegate() { p.WaitForExit(); a.Join(2000); b.Join(2000); if (Ended != null) Ended(p.ExitCode); });
        w.IsBackground = true; w.Start();
    }

    void Read(StreamReader r, bool prompts)
    {
        StringBuilder s = new StringBuilder();
        try
        {
            for (int c; (c = r.Read()) >= 0; )
            {
                if (c == '\n') { string l = s.ToString().Trim(); s.Length = 0; if (l.Length > 0 && Line != null) Line(l); continue; }
                s.Append((char)c);
                if (prompts && c == ' ' && s.Length > 8 && s.ToString().StartsWith("Enter ") && s.ToString().EndsWith(": "))
                {
                    string q = s.ToString(); s.Length = 0;
                    string answer = Ask == null ? null : Ask(q);
                    if (string.IsNullOrEmpty(answer)) { Stop(); return; }
                    lock (gate) { p.StandardInput.Write(answer.Trim() + "\n"); p.StandardInput.Flush(); }
                }
            }
        }
        catch (Exception) { }
    }

    // Closing its input asks the engine to say goodbye to the TV; force is the fallback.
    public void Stop()
    {
        Stopping = true;
        if (p == null) return;
        try { p.StandardInput.Close(); } catch (Exception) { }
        try { if (!p.WaitForExit(4000)) p.Kill(); } catch (Exception) { }
    }
}

class MainForm : Form
{
    readonly Settings set = new Settings();
    Hero hero; CardButton device, second, copy; BigButton connect, setupBtn; CardPanel setupBox, options; Panel body; Label status; PictureBox statusIcon;
    Switch sound, mute, other; Tile tFps, tPic, tNet, tPc; ContextMenuStrip menu;
    readonly List<Tv> found = new List<Tv>(); int chosen = -1; int smooth, delay, shape, quality; DateTime connectedAt; readonly Dictionary<string, Choice[]> choices = new Dictionary<string, Choice[]>();
    EngineProcess scan, cast; VirtualMonitor monitor;
    bool connected, busy, weMuted, closing, extend, soundProblem, wantPair, driver; string lastProblem, statusPicture = "search"; Color statusColor = Ui.Dim;
    int scanning, speedLines; bool picked;
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer();
    readonly object logGate = new object(); readonly string logFile = Path.Combine(Program.Data, "last-connection.log");

    readonly NotifyIcon tray = new NotifyIcon(); ToolStripItem trayConnect; EventWaitHandle showAgain, quitNow; bool exiting;
    readonly bool quiet, updated; CardPanel updateBox; Label updateText; BigButton updateBtn; NewVersion fresh; bool updating, offered; bool byHand; DateTime scanFrom, lastCheck; int idleFor, checks; DateTime looked; int rejoin; Tv rejoinTo;

    static int S(int v) { return Ui.S(v); }
    Tv Current { get { return chosen >= 0 && chosen < found.Count ? found[chosen] : null; } }

    protected override bool ShowWithoutActivation { get { return quiet; } }

    public MainForm(bool quietly, bool justUpdated)
    {
        quiet = quietly; updated = justUpdated; if (quiet) Opacity = 0;
        using (Graphics g = CreateGraphics()) Ui.K = g.DpiX / 96f;
        Text = "TV Screen"; BackColor = Ui.Back; ForeColor = Ui.Text; Font = new Font("Segoe UI", 9.5f); DoubleBuffered = true;
        FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false; StartPosition = FormStartPosition.CenterScreen;
        using (Stream f = GetType().Assembly.GetManifestResourceStream("tray.ico")) Icon = new Icon(f);
        ShowInTaskbar = false;      // it lives beside the clock instead
        extend = set.On("extend", true);
        int.TryParse(set.Get("smooth", "0"), out smooth); int.TryParse(set.Get("delay", "0"), out delay); int.TryParse(set.Get("shape", "0"), out shape); int.TryParse(set.Get("quality", "0"), out quality); if (quality < 0 || quality > 2) quality = 0;
        Build();
        if (set.On("muted", false)) { Speakers.Mute(false); set.Set("muted", false); }   // left over from a crash
        if (set.Get("tv_ip", "") != "")
        {
            Tv t = new Tv(); t.Name = set.Get("tv_name", "Apple TV"); t.Ip = set.Get("tv_ip", ""); t.Id = set.Get("tv_id", ""); t.Model = set.Get("tv_model", "AppleTV");
            picked = true; int port; t.Port = int.TryParse(set.Get("tv_port", "7000"), out port) ? port : 7000; AddTv(t, false);
            if (set.On("reconnect", false)) { rejoin = 180; rejoinTo = t; }
        }
        foreach (string s in set.Get("screens", "").Split(new char[] { ';' })) { Tv t = s.Length == 0 ? null : Tv.Unpack(s); if (t != null && !found.Exists(t.Same)) AddTv(t, false); }
        lastCheck = scanFrom = DateTime.UtcNow; tick.Interval = 1000;
        tick.Tick += delegate { if (scan != null && ++scanning == 15 && found.Count == 0) Say("Nothing found yet. Wake the Apple TV or Mac, and use the same network as this PC.", Ui.Warn, "alert"); };
        tick.Tick += delegate { Watch(); Rejoin(); if (set.On("updates", true) && (DateTime.UtcNow - looked).TotalHours > 12) Look(false); };
        looked = DateTime.UtcNow.AddHours(-12).AddSeconds(8);          // first look a few seconds after opening
        tick.Start();
    }

    // Keeps the search going and works out which screens are awake: a screen that is there answers
    // every few seconds, so half a minute of silence means that it is off or away.
    void Watch()
    {
        DateTime now = DateTime.UtcNow; bool slept = Math.Abs((now - lastCheck).TotalSeconds) > 20; lastCheck = now;
        if (busy || connected || closing || updating || cast != null) { idleFor = 0; return; }
        if (slept) { SearchAgain(); return; }                        // the PC was asleep: everything may have changed
        if (scan == null) { if (++idleFor % 5 == 0 && File.Exists(Program.Engine)) StartScan(); return; }
        double searched = (now - scanFrom).TotalSeconds; bool change = false; Tv was = Current; int before = was == null ? -1 : was.State;
        foreach (Tv t in found)
        {
            int s = (now - t.Seen).TotalSeconds < 30 ? Tv.Online : searched < 12 || (now - t.Added).TotalSeconds < 12 ? t.State : Tv.Offline;
            if (s != t.State) { t.State = s; change = true; }
        }
        // Screens typed by hand may not announce themselves: knock on the door instead.
        if (checks++ % 10 == 0) foreach (Tv t in found) if (string.IsNullOrEmpty(t.Id)) Knock(t);
        // The last used screen is away and another one is awake: offer that one, unless chosen by hand.
        if (was != null && was.State == Tv.Offline && !byHand && rejoin <= 0)
        {
            int at = found.FindIndex(delegate(Tv x) { return x.State == Tv.Online && x.Apple; }); if (at < 0) at = found.FindIndex(delegate(Tv x) { return x.State == Tv.Online; });
            if (at >= 0) { chosen = at; lastProblem = null; Announce(); Refreshed(); return; }
        }
        if (change) { if (was != null && was.State != before) Announce(); Refreshed(); }
    }

    void Knock(Tv t)
    {
        Work(delegate
        {
            bool there = false;
            try { using (System.Net.Sockets.TcpClient c = new System.Net.Sockets.TcpClient()) { IAsyncResult r = c.BeginConnect(t.Ip, t.Port, null, null); if (r.AsyncWaitHandle.WaitOne(2000)) { c.EndConnect(r); there = true; } } } catch (Exception) { }
            if (there) Post(delegate { t.Seen = DateTime.UtcNow; });
        });
    }

    void SearchAgain()
    {
        if (busy || connected || cast != null) return;
        foreach (Tv t in found) { t.State = Tv.Looking; t.Seen = DateTime.MinValue; }
        checks = 0; lastProblem = null; StopScan(); StartScan(); Say("Looking for your screens...", Ui.Accent, "search"); Refreshed();
    }

    void Forget()
    {
        Tv keep = Current; found.RemoveAll(delegate(Tv t) { return t.State == Tv.Offline; });
        chosen = keep == null ? -1 : found.IndexOf(keep); if (chosen < 0 && found.Count > 0) chosen = 0;
        lastProblem = null; if (keep != null && !found.Contains(keep)) { byHand = picked = false; set.Set("tv_ip", ""); }
        Keep(); if (Current == null) Say("Looking for your screens...", Ui.Accent, "search"); else Announce(); Refreshed();
    }

    // Remembers all screens for the next time.
    void Keep()
    {
        string all = string.Join(";", found.Take(30).Select(delegate(Tv t) { return t.Pack(); }).ToArray()); if (all != set.Get("screens", "")) set.Set("screens", all);
    }

    // Connects by itself after opening, once the last used screen has answered.
    void Rejoin()
    {
        if (rejoin <= 0) return;
        rejoin--;
        if (rejoinTo == null && !busy && !connected && cast == null) { rejoin = 0; Connect(); }
    }

    // ---------------------------------------------------------------- new versions
    void Look(bool asked)
    {
        looked = DateTime.UtcNow;
        Work(delegate
        {
            NewVersion n = null; string trouble = null;
            try { n = Updates.Look(); } catch (Exception x) { trouble = x.Message; }
            Post(delegate
            {
                if (updating) return;
                if (trouble != null) { if (asked) Say("Could not look for updates. Check the internet connection.", Ui.Warn, "alert"); return; }
                if (n == null) { if (asked) Say("You have the newest version, " + Updates.Name(Updates.Mine) + ".", Ui.Good, "check"); return; }
                bool news = fresh == null || fresh.Number != n.Number; fresh = n; if (!asked && set.Get("skip", "") == n.Number.ToString()) return;
                updateText.Text = "Version " + Updates.Name(n.Number) + " is ready"; updateBox.Visible = offered = true; CheckSetup();
                if (asked) Say("Version " + Updates.Name(n.Number) + " is ready. Press Update.", Ui.Good, "down");
                if (news && !Visible) tray.ShowBalloonTip(8000, "TV Screen", "Version " + Updates.Name(n.Number) + " is ready. Click to open TV Screen and press Update.", ToolTipIcon.Info);
            });
        });
    }

    void Update_()
    {
        if (fresh == null || updating) return;
        if (connected || busy || cast != null) { Say("Disconnect first, then press Update.", Ui.Accent, "down"); return; }
        updating = busy = true; rejoin = 0; NewVersion n = fresh; updateBtn.Enabled = false; Say("Downloading version " + Updates.Name(n.Number) + "...", Ui.Accent, "down"); Refreshed(); StopScan();
        Work(delegate
        {
            try { Updates.Install(n, delegate(int p) { Post(delegate { updateText.Text = "Downloading, " + p + "%"; }); }); }
            catch (Exception x) { Post(delegate { updating = busy = false; updateBtn.Enabled = true; updateText.Text = "Version " + Updates.Name(n.Number) + " is ready"; Say(x is WebException ? "The update could not be downloaded. Check the internet connection." : x.Message, Ui.Warn, "alert"); StartScan(); Refreshed(); }); return; }
            Post(delegate { updateText.Text = "Installing..."; Say("Installing. TV Screen closes and opens again.", Ui.Accent, "down"); });
            Thread.Sleep(90000);        // normally this program is long closed by now
            Post(delegate { updating = busy = false; updateBtn.Enabled = true; updateText.Text = "Version " + Updates.Name(n.Number) + " is ready"; Say("The update did not finish. Press \"What's new\" and download it there.", Ui.Warn, "alert"); StartScan(); Refreshed(); });
        });
    }

    // How the program itself behaves.
    void ProgramSettings()
    {
        using (Form f = new Form())
        {
            f.Text = "Program settings"; f.Font = Font; f.BackColor = Ui.Back; f.ForeColor = Ui.Text; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = f.MinimizeBox = false; f.StartPosition = FormStartPosition.CenterParent; f.ClientSize = new Size(S(470), S(238));
            CardPanel c = Put(f, new CardPanel(), 18, 16, 434, 150); c.BackColor = Ui.Card;
            Switch a = Row(c, "Start with Windows", "Opens quietly beside the clock", "motion", Ui.Accent, 12, Autostart.On), b = Row(c, "Connect by itself", "To the last screen, when TV Screen opens", "cast", Ui.Teal, 55, set.On("reconnect", false)), u = Row(c, "Look for updates", "Tells you; nothing installs until you press Update", "down", Ui.Good, 98, set.On("updates", true));
            a.CheckedChanged += delegate { Autostart.On = a.Checked; if (a.Checked && !Autostart.On) a.Checked = false; }; b.CheckedChanged += delegate { set.Set("reconnect", b.Checked); }; u.CheckedChanged += delegate { set.Set("updates", u.Checked); };
            Label v = Put(f, new Label(), 20, 186, 130, 34); v.Text = "Version " + Updates.Name(Updates.Mine); v.ForeColor = Ui.Dim; v.TextAlign = ContentAlignment.MiddleLeft;
            Button(f, "Check for updates", null, 196, 186, 150, 34, delegate { f.Close(); Say("Looking for updates...", Ui.Accent, "search"); Look(true); });
            BigButton shut = Button(f, "Close", null, 356, 186, 96, 34, delegate { f.Close(); }); shut.Quiet = true; f.CancelButton = shut;
            f.ShowDialog(this);
        }
    }
    Switch Row(Control p, string t, string sub, string pic, Color tint, int y, bool now)
    { Switch c = new Switch(); c.Text = t; c.Sub = sub; c.Picture = pic; c.Tint = tint; c.Checked = now; return Put(p, c, 14, y, 406, 40); }

    T Put<T>(Control parent, T c, int x, int y, int w, int h) where T : Control { c.SetBounds(S(x), S(y), S(w), S(h)); parent.Controls.Add(c); return c; }
    CardButton Card(Control p, string t, string sub, string pic, Color tint, int x, int y, int w, int h, EventHandler click)
    { CardButton b = new CardButton(); b.Text = t; b.Sub = sub; b.Picture = pic; b.Tint = tint; b.Click += click; return Put(p, b, x, y, w, h); }
    BigButton Button(Control p, string t, string pic, int x, int y, int w, int h, EventHandler click)
    { BigButton b = new BigButton(); b.Text = t; b.Picture = pic; b.Click += click; return Put(p, b, x, y, w, h); }
    Switch Toggle(string t, string sub, string pic, Color tint, int y, string key, bool d)
    { Switch c = new Switch(); c.Text = t; c.Sub = sub; c.Picture = pic; c.Tint = tint; c.Checked = set.On(key, d); c.CheckedChanged += delegate { set.Set(key, c.Checked); Later(); }; return Put(options, c, 14, y, 484, 40); }
    void Choices(string t, string pic, Color tint, int y, string[] names, int now, Action<int> pick)
    {
        PictureBox i = Put(options, new PictureBox(), 14, y + 3, 30, 30); i.Paint += delegate(object o, PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; Ui.Badge(e.Graphics, pic, new RectangleF(0, 0, i.Width - 1, i.Height - 1), tint, true); };
        i.BackColor = Ui.Card; Label l = Put(options, new Label(), 55, y, 90, 36); l.Text = t; l.TextAlign = ContentAlignment.MiddleLeft; l.BackColor = Ui.Card;
        CardPanel bar = Put(options, new CardPanel(), 146, y + 2, 352, 33); bar.Fill = bar.BackColor = Color.FromArgb(20, 23, 32); bar.Radius = 9; int w = 346 / names.Length; Choice[] all = new Choice[names.Length]; choices[t] = all;
        for (int n = 0; n < names.Length; n++) { int at = n; Choice c = new Choice(); c.Text = names[n]; c.Checked = n == now; c.CheckedChanged += delegate { if (c.Checked) { pick(at); Later(); } }; all[n] = Put(bar, c, 3 + n * w, 3, w, 27); }
    }
    LinkLabel Link(string t, string pic, int x, int y, int w, EventHandler click)
    {
        PictureBox i = Put(body, new PictureBox(), x, y + 2, 16, 16); i.Paint += delegate(object o, PaintEventArgs e) { Ui.Icon(e.Graphics, pic, new RectangleF(1, 1, i.Width - 2, i.Height - 2), Color.FromArgb(140, 180, 255)); };
        LinkLabel l = new LinkLabel(); l.Text = t; l.LinkColor = Color.FromArgb(140, 180, 255); l.ActiveLinkColor = Color.White; l.LinkBehavior = LinkBehavior.HoverUnderline; l.Click += click; return Put(body, l, x + 21, y, w, 22);
    }

    void Build()
    {
        hero = Put(this, new Hero(), 0, 0, 560, 210);
        statusIcon = Put(this, new PictureBox(), 24, 224, 26, 26); statusIcon.Paint += delegate(object o, PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; using (SolidBrush b = new SolidBrush(Ui.Mix(Ui.Back, statusColor, .25f))) e.Graphics.FillEllipse(b, 0, 0, statusIcon.Width - 1, statusIcon.Height - 1); float p = statusIcon.Width * .25f; Ui.Icon(e.Graphics, statusPicture, new RectangleF(p, p, statusIcon.Width - 2 * p, statusIcon.Height - 2 * p), statusColor); };
        status = Put(this, new Label(), 58, 217, 478, 40); status.TextAlign = ContentAlignment.MiddleLeft; status.UseMnemonic = false; status.Text = "Looking for your screens...";

        setupBox = Put(this, new CardPanel(), 24, 262, 512, 106); setupBox.Fill = Color.FromArgb(52, 42, 28); setupBox.Edge = Color.FromArgb(122, 92, 44);
        PictureBox sh = Put(setupBox, new PictureBox(), 16, 16, 34, 34); sh.BackColor = setupBox.Fill; sh.Paint += delegate(object o, PaintEventArgs e) { Ui.Icon(e.Graphics, "shield", new RectangleF(2, 2, sh.Width - 4, sh.Height - 4), Ui.Warn); };
        Label st = Put(setupBox, new Label(), 62, 10, 440, 54); st.BackColor = setupBox.Fill; st.ForeColor = Color.FromArgb(255, 234, 204);
        st.Text = "One-time setup: allows your Apple TV or Mac through the Windows firewall (your own network only) and installs Parsec's free second-monitor driver. Windows will ask for permission.";
        setupBtn = Button(setupBox, "Set up", "check", 62, 66, 120, 30, delegate { StartSetup(); }); setupBtn.BackColor = setupBox.Fill;

        updateBox = Put(this, new CardPanel(), 24, 262, 512, 50); updateBox.Fill = updateBox.BackColor = Color.FromArgb(24, 46, 42); updateBox.Edge = Color.FromArgb(44, 110, 92); updateBox.Visible = false;
        PictureBox uh = Put(updateBox, new PictureBox(), 14, 11, 28, 28); uh.BackColor = updateBox.Fill; uh.Paint += delegate(object o, PaintEventArgs e) { Ui.Icon(e.Graphics, "down", new RectangleF(3, 3, uh.Width - 6, uh.Height - 6), Ui.Good); };
        updateText = Put(updateBox, new Label(), 52, 6, 190, 38); updateText.BackColor = updateBox.Fill; updateText.TextAlign = ContentAlignment.MiddleLeft;
        LinkLabel what = Put(updateBox, new LinkLabel(), 244, 6, 80, 38); what.Text = "What's new"; what.TextAlign = ContentAlignment.MiddleLeft; what.BackColor = updateBox.Fill; what.LinkColor = Color.FromArgb(140, 220, 190); what.ActiveLinkColor = Color.White; what.LinkBehavior = LinkBehavior.HoverUnderline; what.Click += delegate { try { Process.Start(Updates.Page + "/blob/main/CHANGELOG.md"); } catch (Exception) { } };
        BigButton later = Button(updateBox, "Later", null, 330, 9, 72, 32, delegate { if (updating) return; set.Set("skip", fresh == null ? "" : fresh.Number.ToString()); updateBox.Visible = offered = false; CheckSetup(); }); later.Quiet = true; later.BackColor = updateBox.Fill;
        updateBtn = Button(updateBox, "Update", null, 410, 9, 90, 32, delegate { Update_(); }); updateBtn.BackColor = updateBox.Fill;

        body = Put(this, new Panel(), 0, 262, 560, 674); body.BackColor = Ui.Back;
        device = Card(body, "Looking for your screens...", "Apple TV, Mac or AirPlay TV", "box", Ui.Accent, 24, 0, 512, 60, delegate { ShowMenu(); }); device.Chevron = true;
        second = Card(body, "Second monitor", "The TV is an extra screen next to yours", "extend", Ui.Teal, 24, 70, 251, 84, delegate { Mode(true); });
        copy = Card(body, "Copy my screen", "The TV shows the same as your main screen", "copy", Ui.Orange, 285, 70, 251, 84, delegate { Mode(false); });
        connect = Button(body, "Connect", "cast", 24, 164, 512, 48, delegate { if (connected || cast != null) Disconnect("Disconnected."); else Connect(); }); connect.Font = new Font("Segoe UI Semibold", 12f);

        tFps = Put(body, new Tile(), 24, 222, 152, 78); tFps.Picture = "gauge"; tFps.Caption = "Frame rate"; tFps.Tint = Ui.Good;
        tPic = Put(body, new Tile(), 184, 222, 112, 78); tPic.Picture = "tv"; tPic.Caption = "Picture"; tPic.Tint = Ui.Accent;
        tNet = Put(body, new Tile(), 304, 222, 112, 78); tNet.Picture = "wifi"; tNet.Caption = "Network"; tNet.Tint = Ui.Teal;
        tPc = Put(body, new Tile(), 424, 222, 112, 78); tPc.Picture = "chip"; tPc.Caption = "PC work"; tPc.Tint = Ui.Orange;

        options = Put(body, new CardPanel(), 24, 310, 512, 316); options.BackColor = Ui.Card;
        sound = Toggle("Sound on the TV", "Plays the PC's sound through the TV", "speaker", Ui.Accent, 10, "sound", true);
        mute = Toggle("Mute the PC meanwhile", "Turn this off if the TV goes silent", "mute", Ui.Accent2, 52, "mute", true);
        other = Toggle("Other sound method", "Turn this on if the TV stays silent", "swap", Ui.Orange, 94, "other", false);
        Choices("Picture", "tv", Ui.Accent, 142, new[] { "Full HD", "2.5K", "4K" }, quality, delegate(int i) { quality = i; set.Set("quality", i.ToString()); });
        Choices("Motion", "motion", Ui.Good, 184, new[] { "Smooth, 60 fps", "Lighter, 30 fps" }, smooth == 1 ? 1 : 0, delegate(int i) { smooth = i; set.Set("smooth", i.ToString()); });
        Choices("Delay", "clock", Ui.Teal, 226, new[] { "Short", "Steadier", "Weak Wi-Fi" }, delay >= 0 && delay < 3 ? delay : 0, delegate(int i) { delay = i; set.Set("delay", i.ToString()); });

        Choices("Shape", "extend", Ui.Accent2, 268, new[] { "Fill the screen", "Widescreen 16:9" }, shape == 1 ? 1 : 0, delegate(int i) { shape = i; set.Set("shape", i.ToString()); });

        Link("Best settings", "sliders", 26, 637, 92, delegate { Guide(Current != null && Current.Mac); });
        Link("Arrange screens", "arrange", 150, 637, 105, delegate { try { Process.Start("ms-settings:display"); } catch (Exception) { } });
        Link("Last log", "log", 288, 637, 65, delegate { try { Process.Start("notepad.exe", "\"" + logFile + "\""); } catch (Exception) { } });

        Link("Program settings", "chip", 388, 637, 120, delegate { ProgramSettings(); });

        menu = new ContextMenuStrip(); menu.Renderer = new DarkMenu(); menu.Font = Font; menu.ShowImageMargin = false;
        BuildTray(); Mode(extend); CheckSetup();
    }

    // ---------------------------------------------------------------- beside the clock
    void BuildTray()
    {
        using (Stream f = GetType().Assembly.GetManifestResourceStream("tray.ico")) tray.Icon = new Icon(f, SystemInformation.SmallIconSize); tray.Text = "TV Screen";
        ContextMenuStrip m = new ContextMenuStrip(); m.Renderer = new DarkMenu(); m.Font = Font; m.ShowImageMargin = false;
        m.Items.Add("Open TV Screen", null, delegate { Bring(); }).Font = new Font(Font, FontStyle.Bold);
        trayConnect = m.Items.Add("Connect", null, delegate { if (connected || cast != null) Disconnect("Disconnected."); else if (!connect.Enabled) Bring(); else Connect(); });
        m.Items.Add(new ToolStripSeparator());
        m.Items.Add("Program settings", null, delegate { Bring(); ProgramSettings(); });
        m.Items.Add("Exit", null, delegate { exiting = true; Close(); });
        foreach (ToolStripItem i in m.Items) if (!(i is ToolStripSeparator)) i.Padding = new Padding(0, S(4), 0, S(4));
        tray.ContextMenuStrip = m; tray.Visible = true;
        tray.MouseClick += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) Bring(); };
        tray.BalloonTipClicked += delegate { Bring(); };
        quitNow = new EventWaitHandle(false, EventResetMode.AutoReset, "TVScreen-7d1c-quit");
        Thread q = new Thread(delegate() { try { quitNow.WaitOne(); Post(delegate { exiting = true; Close(); }); } catch (Exception) { } }); q.IsBackground = true; q.Start();
        showAgain = new EventWaitHandle(false, EventResetMode.AutoReset, "TVScreen-7d1c-show");
        Thread w = new Thread(delegate() { try { while (showAgain.WaitOne() && !closing) Post(delegate { Bring(); }); } catch (Exception) { } }); w.IsBackground = true; w.Start();
    }

    void Bring()
    {
        Opacity = 1;
        if (!Visible) Show();
        if (WindowState != FormWindowState.Normal) WindowState = FormWindowState.Normal;
        bool seen = false; foreach (Screen x in Screen.AllScreens) { Rectangle r = Rectangle.Intersect(x.WorkingArea, Bounds); if (r.Width > S(100) && r.Height > S(60)) seen = true; }
        // The window may have been on the TV when that screen went away.
        if (!seen) { Rectangle p = Screen.PrimaryScreen.WorkingArea; Location = new Point(p.X + Math.Max(0, (p.Width - Width) / 2), p.Y + Math.Max(0, (p.Height - Height) / 2)); }
        Activate(); BringToFront();
    }

    void Tuck()
    {
        if (WindowState != FormWindowState.Normal) WindowState = FormWindowState.Normal;
        Hide();
        if (set.On("tucked", false)) return;
        set.Set("tucked", true); tray.ShowBalloonTip(6000, "TV Screen is still running", "Click its icon beside the clock to open it. To close it, right-click the icon and choose Exit.", ToolTipIcon.Info);
    }

    // The minimise button hides the window at once, before Windows shrinks it.
    protected override void WndProc(ref Message m) { if (m.Msg == 0x112 && ((int)m.WParam.ToInt64() & 0xFFF0) == 0xF020 && !closing) { Tuck(); return; } base.WndProc(ref m); }

    protected override void OnResize(EventArgs e) { base.OnResize(e); if (WindowState == FormWindowState.Minimized && !closing && IsHandleCreated) Post(delegate { Tuck(); }); }

    void ShowMenu()
    {
        if (busy || connected) return;
        menu.Items.Clear();
        foreach (Tv one in found.OrderBy(delegate(Tv t) { return t.State == Tv.Online ? 0 : t.State == Tv.Looking ? 1 : 2; }).ToArray()) { int i = found.IndexOf(one); Tv it = one; ToolStripItem m = menu.Items.Add((i == chosen ? "\u2713  " : "     ") + found[i].Name + "   \u2022   " + one.Kind + "   \u2022   " + one.Now, null, delegate { if (!found.Contains(it)) return; chosen = found.IndexOf(it); picked = byHand = true; rejoin = 0; lastProblem = null; Announce(); Refreshed(); }); if (one.State != Tv.Online) m.Tag = Ui.Dim; m.Padding = new Padding(0, S(5), 0, S(5)); }
        if (found.Count > 0) menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("     Search again", null, delegate { SearchAgain(); }).Padding = new Padding(0, S(3), 0, S(3));
        if (found.Exists(delegate(Tv t) { return t.State == Tv.Offline; })) menu.Items.Add("     Forget the offline screens", null, delegate { Forget(); }).Padding = new Padding(0, S(3), 0, S(3));
        menu.Items.Add("     How to use a MacBook...", null, delegate { Guide(true); }).Padding = new Padding(0, S(3), 0, S(3));
        menu.Items.Add("     Type its address...", null, delegate { TypeAddress(); });
        ToolStripItem again = menu.Items.Add("     Pair again with a new code", null, delegate { wantPair = true; Connect(); }); again.Enabled = Current != null;
        menu.MinimumSize = new Size(device.Width, 0); menu.Show(device, new Point(0, device.Height + S(3)));
    }

    // Options are read when connecting.
    void Later() { if (connected) Say("Saved. Disconnect and connect again to use it.", Ui.Accent, "check"); }

    void Mode(bool e) { if (busy || connected) return; extend = e; rejoin = 0; set.Set("extend", e); second.Selected = e; copy.Selected = !e; second.Invalidate(); copy.Invalidate(); }

    bool FirewallDone { get { return string.Equals(set.Get("setup", ""), Program.Engine, StringComparison.OrdinalIgnoreCase); } }

    void CheckSetup()
    {
        driver = VirtualMonitor.DriverInstalled() || Environment.GetEnvironmentVariable("TVSCREEN_TEST_DISPLAY") != null;
        bool need = !driver || !FirewallDone; setupBox.Visible = need; int y = need ? 378 : 262; if (offered) { updateBox.Top = S(y) + AutoScrollPosition.Y; y += 60; } body.Top = S(y) + AutoScrollPosition.Y;
        int height = S(y + 668), room = Screen.PrimaryScreen.WorkingArea.Height - S(40);
        AutoScroll = height > room; ClientSize = new Size(S(560) + (height > room ? SystemInformation.VerticalScrollBarWidth : 0), Math.Min(height, room));
    }

    void Say(string t, Color c, string picture) { if (IsDisposed) return; status.Text = t; statusColor = c; statusPicture = picture; statusIcon.Invalidate(); string tip = "TV Screen: " + t; tray.Text = tip.Length > 60 ? tip.Substring(0, 59) + "\u2026" : tip; }
    void Post(Action a) { try { if (!closing && IsHandleCreated) BeginInvoke(a); } catch (Exception) { } }
    void Work(ThreadStart job) { Thread t = new Thread(delegate() { try { job(); } catch (Exception x) { Log("! " + x.Message); Post(delegate { busy = false; Say(x.Message, Ui.Warn, "alert"); Refreshed(); }); } }); t.IsBackground = true; t.SetApartmentState(ApartmentState.STA); t.Start(); }
    void Log(string t) { lock (logGate) try { File.AppendAllText(logFile, DateTime.Now.ToString("HH:mm:ss ") + t + "\r\n"); } catch (Exception) { } }

    void Refreshed()
    {
        bool idle = !busy && !connected; Tv t = Current;
        device.Text = t == null ? "Looking for your screens..." : t.Name; device.Sub = t == null ? "Apple TV, Mac or AirPlay TV. Not found? Click here" : t.Kind; device.Picture = t == null ? "box" : t.Picture; device.Enabled = idle;
        device.State = t == null || !FirewallDone ? null : connected ? "Connected" : cast != null ? null : t.Now; device.StateTint = connected ? Ui.Good : t == null ? Ui.Dim : t.NowTint;
        string it = t == null ? "TV" : t.It; hero.Laptop = t != null && t.Mac;
        second.Sub = "The " + it + " is an extra screen next to yours"; copy.Sub = "The " + it + " shows the same as your main screen";
        sound.Text = "Sound on the " + it; sound.Sub = "Plays the PC's sound through the " + it; mute.Sub = "Turn this off if the " + it + " goes silent"; other.Sub = "Turn this on if the " + it + " stays silent";
        sound.Invalidate(); mute.Invalidate(); other.Invalidate();
        second.Enabled = copy.Enabled = setupBtn.Enabled = idle;
        bool cancel = !connected && (cast != null || busy);
        connect.Text = connected ? "Disconnect" : cancel ? "Cancel" : "Connect"; connect.Picture = connected || cancel ? "stop" : "cast"; connect.Danger = connected; connect.Quiet = cancel;
        connect.Enabled = connected || cast != null || (idle && t != null); trayConnect.Text = connect.Text; trayConnect.Enabled = !busy || cast != null;
        hero.State = connected ? monitor != null ? Hero.Extend : Hero.Copy : cast != null ? Hero.Joining : Hero.Off;
        foreach (Tile x in new[] { tFps, tPic, tNet, tPc }) { if (x.Live != connected) { x.Live = connected; x.History.Clear(); x.Value = "..."; x.Note = ""; } x.Invalidate(); }
        device.Invalidate(); second.Invalidate(); copy.Invalidate(); connect.Invalidate();
    }

    // ---------------------------------------------------------------- finding the TV
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int on = 1; try { if (Win.DwmSetWindowAttribute(Handle, 20, ref on, 4) != 0) Win.DwmSetWindowAttribute(Handle, 19, ref on, 4); } catch (Exception) { }
    }
    protected override void OnShown(EventArgs e) { base.OnShown(e); if (!File.Exists(Program.Engine)) { Say("tvscreen-engine.exe is missing. Install TV Screen again.", Ui.Warn, "alert"); return; } StartScan(); Refreshed();
        Updates.Tidy(); if (updated) { set.Set("skip", ""); Say("Updated to version " + Updates.Name(Updates.Mine) + ".", Ui.Good, "check"); }
        if (quiet) { if (FirewallDone) Hide(); Opacity = 1; } }

    void StartScan()
    {
        if (scan != null || closing || busy || connected) return;
        if (!FirewallDone) { if (lastProblem == null) Say("Welcome. Press Set up first.", Ui.Accent, "shield"); return; }
        scanning = 0; scanFrom = DateTime.UtcNow;
        EngineProcess s = new EngineProcess(); scan = s;
        s.Line = delegate(string l)
        {
            if (!l.StartsWith("{")) return;
            try
            {
                Dictionary<string, object> d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(l);
                Tv t = new Tv(); t.Name = (string)d["name"]; t.Model = d["model"] as string; t.Ip = (string)d["ip"]; t.Port = Convert.ToInt32(d["port"]); t.Id = d["id"] as string;
                Post(delegate { if (rejoinTo != null && (string.IsNullOrEmpty(t.Id) ? t.Ip == rejoinTo.Ip : string.Equals(t.Id, rejoinTo.Id, StringComparison.OrdinalIgnoreCase))) rejoinTo = null; AddTv(t, true); });
            }
            catch (Exception) { }
        };
        s.Ended = delegate { Post(delegate { if (scan == s) scan = null; }); };
        try { s.Start("-scan -quit-on-stdin-eof"); } catch (Exception x) { scan = null; Say("The engine did not start: " + x.Message, Ui.Warn, "alert"); }
    }
    void StopScan() { EngineProcess s = scan; scan = null; if (s != null) ThreadPool.QueueUserWorkItem(delegate { s.Stop(); }); }

    void AddTv(Tv t, bool awake)
    {
        if (awake) { t.State = Tv.Online; t.Seen = DateTime.UtcNow; }
        for (int i = 0; i < found.Count; i++)
        {
            if (!found[i].Same(t)) continue;
            Tv f = found[i]; bool news = f.Name != t.Name || f.State != t.State;      // the same object stays: an open menu refers to it
            f.Name = t.Name; f.Model = t.Model; f.Ip = t.Ip; f.Port = t.Port; f.State = t.State; f.Seen = t.Seen; if (!string.IsNullOrEmpty(t.Id)) f.Id = t.Id; Keep(); if (news && i == chosen) Announce(); if (news) Refreshed(); return;
        }
        found.Add(t); if (awake) Keep();
        // Prefer an Apple TV over other AirPlay screens, such as the television itself,
        // unless another one was used last time or chosen by hand.
        if (Current == null || (t.Apple && !Current.Apple && !picked)) chosen = found.Count - 1;
        Announce(); Refreshed();
    }

    void Announce() { if (!busy && !connected && lastProblem == null && FirewallDone && Current != null)
    {
        if (Current.State == Tv.Online) Say("Found " + Current.Name + ". Press Connect.", Ui.Accent, "check");
        else if (Current.State == Tv.Offline) Say(Current.Name + " is offline. Wake it, or choose another screen.", Ui.Warn, "alert");
        else Say("Looking for " + Current.Name + "...", Ui.Accent, "search");
    } }

    // What to set on the Apple TV or the Mac, and here.
    void Guide(bool mac)
    {
        string[][] tv = {
            new[] { "shield", "Let the PC in", "Settings > AirPlay and HomeKit: AirPlay on, Allow Access: Anyone on the Same Network. Still no code? Turn Require Password off." },
            new[] { "motion", "Smooth motion", "Settings > Video and Audio > Format: choose one with 60 Hz, such as 4K SDR 60 Hz. 50 Hz makes motion jerky." },
            new[] { "tv", "Fill the screen", "Settings > AirPlay and HomeKit > AirPlay Display Underscan: Off if you see black bars, On if the edges are cut off." },
            new[] { "tv", "Picture in 4K", "Needs an Apple TV 4K and a strong network, about 35 Mbit/s. Choose 4K in TV Screen with the Steadier delay. For small text raise Scale in Windows." },
            new[] { "wifi", "Steady connection", "Same network for both, best by cable or 5 GHz Wi-Fi. Turn off a VPN on the PC." },
            new[] { "speaker", "Clean sound", "Crackling? Set Delay to Steadier in TV Screen. The sound plays wherever Settings > Video and Audio > Audio Output says." } };
        string[][] mc = {
            new[] { "shield", "Let the PC in", "System Settings > General > AirDrop & Handoff: turn on AirPlay Receiver, and set Allow AirPlay for: Anyone on the Same Network." },
            new[] { "laptop", "Fill the screen", "Use Second monitor, with Shape set to Fill the screen. The monitor then gets the shape of the Mac's display." },
            new[] { "extend", "Sharper picture", "Set Picture to 2.5K or 4K in TV Screen. Text too small? In Windows: Settings > System > Display, click the second monitor, raise Scale." },
            new[] { "clock", "Keep it awake", "Leave the lid open and the charger in. In System Settings > Lock Screen, let the display turn off later." },
            new[] { "wifi", "Steady connection", "Same network for both, best by cable or 5 GHz Wi-Fi. Turn off a VPN on the PC." },
            new[] { "speaker", "Sound", "It plays through the Mac's own output, so set the volume on the Mac. Works from a 2018 MacBook with macOS 12 on." } };
        using (Form f = new Form())
        {
            f.Text = "Best settings"; f.Font = Font; f.BackColor = Ui.Back; f.ForeColor = Ui.Text; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = f.MinimizeBox = false; f.StartPosition = FormStartPosition.CenterParent; f.ClientSize = new Size(S(520), S(508));
            Panel[] pages = new Panel[2];
            for (int side = 0; side < 2; side++)
            {
                Panel page = Put(f, new Panel(), 0, 56, 520, 352); page.Visible = (side == 1) == mac; pages[side] = page; string[][] steps = side == 1 ? mc : tv; Color tint = side == 1 ? Ui.Teal : Ui.Accent;
                for (int n = 0; n < steps.Length; n++)
                {
                    string pic = steps[n][0]; int y = 4 + n * 58; PictureBox i = Put(page, new PictureBox(), 18, y + 4, 40, 40); i.Paint += delegate(object o, PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; Ui.Badge(e.Graphics, pic, new RectangleF(0, 0, i.Width - 1, i.Height - 1), tint, true); };
                    Label a = Put(page, new Label(), 70, y, 436, 19); a.Text = steps[n][1]; a.Font = new Font("Segoe UI Semibold", 9.8f); Label b = Put(page, new Label(), 70, y + 19, 440, 36); b.UseMnemonic = false; b.Text = steps[n][2]; b.ForeColor = Ui.Dim; b.Font = new Font("Segoe UI", 8.8f);
                }
            }
            CardPanel bar = Put(f, new CardPanel(), 18, 12, 484, 36); bar.Fill = bar.BackColor = Color.FromArgb(24, 28, 38); bar.Radius = 9;
            for (int side = 0; side < 2; side++) { int at = side; Choice c = new Choice(); c.Text = side == 0 ? "On the Apple TV" : "On the Mac"; c.Checked = (side == 1) == mac; c.CheckedChanged += delegate { if (c.Checked) { pages[at].Visible = true; pages[1 - at].Visible = false; } }; Put(bar, c, 3 + side * 239, 3, 239, 30); }
            CardPanel here = Put(f, new CardPanel(), 18, 412, 484, 84); here.BackColor = Ui.Card;
            Label h1 = Put(here, new Label(), 14, 9, 290, 19); h1.Text = "In TV Screen"; h1.Font = new Font("Segoe UI Semibold", 9.8f); h1.BackColor = Ui.Card;
            Label h2 = Put(here, new Label(), 14, 28, 270, 50); h2.BackColor = Ui.Card; h2.ForeColor = Ui.Dim; h2.Font = new Font("Segoe UI", 8.8f); h2.Text = "Sound on, PC muted, Smooth 60 fps, Fill the screen. Delay: Steadier for a TV with films, Short for a Mac you work on.";
            BigButton use = Button(here, "Use these", "check", 292, 25, 88, 34, delegate { Best(pages[1].Visible); f.Close(); }), shut = Button(here, "Close", null, 388, 25, 84, 34, delegate { f.Close(); }); shut.Quiet = true; use.Picture = null; f.CancelButton = shut;
            f.ShowDialog(this);
        }
    }

    void Best(bool mac)
    {
        sound.Checked = mute.Checked = true; other.Checked = false; choices["Motion"][0].Checked = choices["Delay"][mac ? 0 : 1].Checked = choices["Shape"][0].Checked = true;
        Say(connected ? "Best settings chosen. Disconnect and connect again to use them." : "Best settings chosen. Press Connect.", Ui.Good, "check");
    }

    void TypeAddress()
    {
        string a = Prompt("Type the address of the screen", "Apple TV: Settings > Network. Mac: System Settings > Network > Details. For example 192.168.1.42", "box");
        if (string.IsNullOrEmpty(a)) return;
        IPAddress ip; if (!IPAddress.TryParse(a.Trim(), out ip)) { Say("That is not an address like 192.168.1.42.", Ui.Warn, "alert"); return; }
        Tv t = new Tv(); t.Name = "Screen at " + ip; t.Model = ""; t.Ip = ip.ToString(); t.Port = 7000; t.Id = ""; checks = 0;
        AddTv(t, false); Keep(); picked = byHand = true; chosen = found.FindIndex(delegate(Tv x) { return x.Ip == t.Ip; }); Announce(); Refreshed();
    }

    string Prompt(string title, string text, string picture)
    {
        using (Form f = new Form())
        {
            f.Text = title; f.Font = Font; f.BackColor = Ui.Back; f.ForeColor = Ui.Text; f.FormBorderStyle = FormBorderStyle.FixedDialog; f.MaximizeBox = f.MinimizeBox = false; f.StartPosition = FormStartPosition.CenterParent; f.ClientSize = new Size(S(400), S(166)); f.TopMost = true;
            PictureBox i = Put(f, new PictureBox(), 18, 18, 46, 46); i.Paint += delegate(object o, PaintEventArgs e) { e.Graphics.SmoothingMode = SmoothingMode.AntiAlias; Ui.Badge(e.Graphics, picture, new RectangleF(0, 0, i.Width - 1, i.Height - 1), Ui.Accent, true); };
            Label l = Put(f, new Label(), 76, 16, 308, 50); l.Text = text; l.TextAlign = ContentAlignment.MiddleLeft;
            TextBox b = Put(f, new TextBox(), 18, 78, 364, 30); b.Font = new Font("Segoe UI", 14f); b.BackColor = Ui.Card; b.ForeColor = Ui.Text; b.BorderStyle = BorderStyle.FixedSingle; b.TextAlign = HorizontalAlignment.Center;
            BigButton ok = Button(f, "OK", "check", 252, 122, 130, 34, delegate { }); ok.DialogResult = DialogResult.OK; f.AcceptButton = ok;
            f.Shown += delegate { b.Focus(); };
            return f.ShowDialog(this) == DialogResult.OK ? b.Text.Trim() : null;
        }
    }

    // ---------------------------------------------------------------- one-time setup
    void StartSetup()
    {
        busy = true; lastProblem = null; Say("Setting up. Choose Yes when Windows asks...", Ui.Accent, "shield"); Refreshed(); StopScan();
        Work(delegate
        {
            int code;
            try
            {
                ProcessStartInfo i = new ProcessStartInfo(Application.ExecutablePath, "--setup"); i.UseShellExecute = true; i.Verb = "runas";
                using (Process p = Process.Start(i)) { p.WaitForExit(); code = p.ExitCode; }
            }
            catch (Win32Exception) { code = 1; }
            Post(delegate
            {
                busy = false;
                if (code == 0 || code >= 3) set.Set("setup", Program.Engine);          // the firewall part is done
                CheckSetup();
                string[] t = { "Setup finished. Press Connect.", "Setup was cancelled. Press Set up to try again.", "Windows refused the firewall change. Try Set up again.",
                    "The monitor driver could not be downloaded. Check the internet connection and press Set up again.", "The downloaded driver was not the expected file, so it was not installed.",
                    "The monitor driver did not start. Restart the PC, then press Set up again." };
                Say(code >= 0 && code < t.Length ? t[code] : t[5], code == 0 ? Ui.Good : Ui.Warn, code == 0 ? "check" : "alert");
                StartScan(); Refreshed();
            });
        });
    }

    // ---------------------------------------------------------------- the shape of the screen
    static string SizeKey(Tv t) { return "size_" + (string.IsNullOrEmpty(t.Id) ? t.Ip : t.Id.Replace("=", "")); }

    // The picture for this screen: its own shape, as wide as chosen, never more than it accepts.
    // What a screen accepts is known after the first connection; until then it is Full HD.
    Size Wanted(Tv t)
    {
        Size full = new Size(1920, 1080); string[] p = set.Get(SizeKey(t), "").Split(new char[] { 'x' }); int w, h;
        if (p.Length != 2 || !int.TryParse(p[0], out w) || !int.TryParse(p[1], out h) || w < 1920 || h < 1080) return full;
        double r = (double)w / h; if (Math.Abs(r / (16 / 9.0) - 1) < .012 || r < 1.2 || r > 2.4 || !extend || shape == 1) r = 16 / 9.0;
        int wide = Math.Min(quality == 2 ? 3840 : quality == 1 ? 2560 : 1920, w); if (wide / r > h) wide = (int)(h * r);
        if (!extend) wide = Math.Min(wide, Math.Max(1920, Screen.PrimaryScreen.Bounds.Width));   // enlarging a smaller screen only costs work
        if (r > 16 / 9.0) wide = Math.Min(w, (int)(wide * r / (16 / 9.0)));
        return new Size(wide / 2 * 2, (int)Math.Round(wide / r) / 2 * 2);
    }

    static bool Large(Size z) { return (long)z.Width * z.Height > 2800000; }

    void Learn(string l, Tv t)
    {
        int i = l.IndexOf("maximum "), j = i < 0 ? -1 : l.IndexOf(',', i); if (j < 0) return;
        string size = l.Substring(i + 8, j - i - 8); if (size.StartsWith("0x")) return;
        if (set.Get(SizeKey(t), "") != size) set.Set(SizeKey(t), size);
        refit = !refitted && Wanted(t) != asked;
    }

    // Runs before the monitor is added; the driver only learns while it has none. False = use the nearest size.
    bool Teach(Size z)
    {
        if (Environment.GetEnvironmentVariable("TVSCREEN_TEST_DISPLAY") != null || VirtualMonitor.Knows(z.Width, z.Height)) return true;
        string key = "declined_" + z.Width + "x" + z.Height; if (set.On(key, false)) return false;
        bool yes = false;
        Invoke((Action)delegate { Bring(); yes = MessageBox.Show(this, "This screen is taller or wider than a TV. To fill it completely, TV Screen can add its exact size (" + z.Width + " x " + z.Height + ") to the second-monitor driver.\n\nWindows will ask for permission, once. Do you want that?\n\nWith No, the nearest standard size is used, with thin bars.", "Fill the whole screen", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes; });
        if (!yes) { set.Set(key, true); return false; }
        try
        {
            ProcessStartInfo i = new ProcessStartInfo(Application.ExecutablePath, "--shape " + z.Width + " " + z.Height); i.UseShellExecute = true; i.Verb = "runas";
            using (Process p = Process.Start(i)) { p.WaitForExit(); Log("screen size added, code " + p.ExitCode); return p.ExitCode == 0; }
        }
        catch (Win32Exception) { return false; }                     // permission refused: ask again another time
    }

    // ---------------------------------------------------------------- connecting
    void Connect()
    {
        Tv t = Current;
        if (t == null || busy || connected || cast != null) return;
        rejoin = 0;
        if (extend && !driver) { wantPair = false; Say("The second monitor needs its driver. Press Set up above first.", Ui.Warn, "alert"); return; }
        bool pair = wantPair, ext = extend, snd = sound.Checked, oth = other.Checked; wantPair = false;
        busy = true; soundProblem = false; lastProblem = null; speedLines = 0; hzTip = null; pairTrouble = null; refit = false; string fps = smooth == 1 ? "30" : "60"; int late = delay;
        tFps.Top100 = smooth == 1 ? 36 : 66;
        StopScan(); try { File.Delete(logFile); } catch (Exception) { }
        Say(ext ? "Adding the second monitor..." : "Connecting to " + t.Name + "...", Ui.Accent, "cast"); Refreshed();
        Work(delegate
        {
            VirtualMonitor m = null;
            Size size = Wanted(t); asked = size; bool usual = Math.Abs((double)size.Width / size.Height / (16 / 9.0) - 1) < .002;   // the driver has all the usual sizes
            if (ext) { if (!usual) Teach(size); if (closing) return; m = new VirtualMonitor(); m.Plug(size.Width, size.Height); size = new Size(m.Width, m.Height); Log("second monitor is " + m.Device + ", " + m.Width + "x" + m.Height); }
            real = size;
            if (closing) { if (m != null) m.Dispose(); return; }
            monitor = m;
            StringBuilder a = new StringBuilder("-target " + t.Ip + " -port " + t.Port + " -quit-on-stdin-eof -s " + size.Width + "x" + size.Height + "@" + fps);
            if (!string.IsNullOrEmpty(t.Id)) a.Append(" -device-id \"" + t.Id.Replace("\"", "") + "\"");
            a.Append(" -creds \"" + Path.Combine(Program.Data, "pairing.json") + "\"");
            if (m != null) a.Append(" -display \"" + m.Device + "\"");
            if (!snd) a.Append(" -no-audio");
            if (oth) a.Append(" -swap-audio-layout");
            if (pair) a.Append(" -pair");
            a.Append(" -target-latency-ms " + (late == 0 ? "160" : late == 1 ? "400" : "1200"));   // fixed: the engine's own choice is as low as 65
            EngineProcess p = new EngineProcess();
            p.Line = delegate(string l)
            {
                bool speed = l.StartsWith("[SPEED]");
                if (!speed || speedLines++ % 10 == 1) Log(l);
                Post(delegate { if (cast != p) return; if (speed) Speed(l); else Heard(l, t); });
            };
            p.Ask = delegate(string q)
            {
                string answer = null;
                try { Invoke((Action)delegate { Bring(); answer = Prompt("Pair with " + t.Name, q.Contains("shown on") ? "Type the code now showing on the " + t.It : "Type the AirPlay password or code of the " + t.It, t.Picture); }); } catch (Exception) { }
                if (string.IsNullOrEmpty(answer)) { lastProblem = "Pairing was cancelled."; pairTrouble = lastProblem; }
                return answer;
            };
            p.Ended = delegate(int code) { Log("engine ended (" + code + ")"); Post(delegate { if (cast == p) Dropped(); }); };
            cast = p; Post(delegate { Say("Connecting to " + t.Name + "..." + (t.Mac ? " If the Mac asks, click Accept." : ""), Ui.Accent, "cast"); Refreshed(); });
            p.Start(a.ToString());
        });
    }

    static double Figure(string l, string name)
    {
        int i = l.IndexOf(" " + name + "="); if (i < 0) return 0; i += name.Length + 2; int j = l.IndexOf(' ', i); double v;
        return double.TryParse(j < 0 ? l.Substring(i) : l.Substring(i, j - i), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : 0;
    }

    void Speed(string l)
    {
        double fps = Figure(l, "fps"), fresh = Figure(l, "new"), ms = Figure(l, "ms"), mbit = Figure(l, "mbit"), limit = smooth == 1 ? 30 : 60;
        // A still or slow-moving screen needs few pictures; that is not a problem.
        tFps.Value = Math.Round(fps) + " fps"; tFps.Note = fresh < 5 ? "screen is still" : fresh < limit * .85 ? "as the content moves" : "full speed";
        tFps.History.Add((float)fps); if (tFps.History.Count > 60) tFps.History.RemoveAt(0);
        tPic.Value = real == new Size(1920, 1080) ? "1080p" : real == new Size(2560, 1440) ? "1440p" : real == new Size(3840, 2160) ? "4K" : real.Width + "x" + real.Height; tPic.Note = monitor != null ? "extra screen" : "main screen";
        tNet.Value = mbit.ToString("0.0"); tNet.Note = "Mbit/s";
        bool full = ms * fps > 850;                             // of 1000 ms in a second
        tPc.Value = ms.ToString("0.0") + " ms"; tPc.Note = full ? "at its limit" : "per picture"; tPc.Tint = full ? Ui.Bad : Ui.Orange;
        tFps.Invalidate(); tPic.Invalidate(); tNet.Invalidate(); tPc.Invalidate();
    }

    const string MacAllow = "The Mac did not let this PC in. On it: System Settings > General > AirDrop & Handoff > Allow AirPlay for: Anyone on the Same Network.";
    string It { get { return Current == null ? "TV" : Current.It; } }
    string hzTip, pairTrouble; Size asked = new Size(1920, 1080), real = new Size(1920, 1080); bool refit, refitted;
    void Heard(string l, Tv t)
    {
        if (l.Contains("connect failed") || l.Contains("get info failed") || l.Contains("does not allow new devices") || l.Contains("pairing failed") || l.Contains("refusing to") || l.Contains("pair-verify")) pairTrouble = l;
        if (l.Contains("[TV] output"))
        {
            Learn(l, t);
            // "refresh" arrives as 50, or as 0.02 seconds per picture.
            int i = l.IndexOf("refresh "); double v;
            hzTip = !t.Mac && i > 0 && double.TryParse(l.Substring(i + 8).Split(new char[] { ',' })[0], NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0 && Math.Abs((v < 1 ? 1 / v : v) - 50) < 1 ? " For smoother motion set it to 60 Hz: Settings > Video and Audio > Format." : null;
        }
        else if (l.Contains("mirror session ready"))
        {
            connected = true; busy = false;
            set.Set("tv_name", t.Name); set.Set("tv_ip", t.Ip); set.Set("tv_id", t.Id); set.Set("tv_port", t.Port.ToString()); set.Set("tv_model", t.Model);
            Win.SetThreadExecutionState(0x80000003);
            Say(hzTip != null ? "Connected, but the Apple TV runs at 50 Hz." + hzTip : monitor != null ? "Connected. The " + t.It + " is now your second monitor." : "Connected. The " + t.It + " shows your screen.", Ui.Good, "check");
            Refreshed();
            connectedAt = DateTime.UtcNow; if (refit) { refit = false; refitted = true; Disconnect("Now with the right picture size for the " + t.It + "...", delegate { Connect(); }); return; }
            refitted = false;
        }
        else if (l.Contains("audio capture started")) { if (mute.Checked && Speakers.Mute(true)) { weMuted = true; set.Set("muted", true); } }
        else if (l.Contains("audio capture failed") || l.Contains("audio disabled") || l.Contains("audio streaming error"))
        { if (!soundProblem && connected && sound.Checked) { soundProblem = true; Unmute(); Say("Connected, but without sound. Sound stays on the PC.", Ui.Warn, "mute"); } }
        else if (l.Contains("connect failed") || l.Contains("get info failed")) lastProblem = t.Name + (t.Mac ? " did not answer. Open its lid, and check it is on the same network." : " did not answer. Wake it with its remote and check it is on the same network.");
        else if (l.Contains("does not allow new devices")) lastProblem = t.Mac ? MacAllow : "The TV refuses new devices. On it: Settings > AirPlay and HomeKit > Allow Access > Anyone on the Same Network.";
        else if (l.Contains("pairing failed")) lastProblem = "The code was not accepted. Press Connect for a new one.";
        else if (l.Contains("refusing to") || l.Contains("pair-verify with saved creds failed")) lastProblem = "The " + t.It + " no longer knows this PC. Click its name, then \"Pair again with a new code\".";
        else if (l.Contains("mirror setup failed")) lastProblem = l.Contains("screen capture") ? "The screen could not be captured. See the log below." : "The " + t.It + " refused the picture. Restart it, then try again.";
        else if (l.Contains("streaming error")) lastProblem = "The connection was lost. Press Connect to start again.";
    }

    void Unmute() { if (weMuted) { weMuted = false; Speakers.Mute(false); set.Set("muted", false); } }

    void Dropped()
    {
        if (Large(asked) && string.IsNullOrEmpty(pairTrouble) && (!connected || (DateTime.UtcNow - connectedAt).TotalSeconds < 20))
        {
            // Some screens state a size that they cannot really play.
            string was = quality == 2 ? "4K" : "2.5K"; choices["Picture"][0].Checked = true;
            Disconnect(was + " stopped right away on this " + It + ". Now set to Full HD: press Connect."); return;
        }
        string shapeTip = Math.Abs((double)asked.Width / asked.Height / (16 / 9.0) - 1) > .002 && monitor != null && !connected && string.IsNullOrEmpty(pairTrouble) ? " If this repeats, set Shape to Widescreen." : "";
        Disconnect((!string.IsNullOrEmpty(lastProblem) ? lastProblem : connected ? "The " + It + " ended the connection. Press Connect to start again." : Current != null && Current.Mac ? MacAllow : "It did not connect. Allow AirPlay on the Apple TV (Settings > AirPlay and HomeKit) and try again.") + shapeTip);
    }

    void Disconnect(string message) { Disconnect(message, null); }

    void Disconnect(string message, Action then)
    {
        EngineProcess p = cast; VirtualMonitor m = monitor; cast = null; monitor = null; connected = false; busy = true;
        Unmute(); Win.SetThreadExecutionState(0x80000000); if (lastProblem == null) lastProblem = ""; Say(then == null ? "Disconnecting..." : message, then == null ? Ui.Dim : Ui.Accent, then == null ? "stop" : "extend"); Refreshed();
        bool fine = message == "Disconnected." || then != null; if (!fine && !Visible) tray.ShowBalloonTip(6000, "TV Screen", message, ToolTipIcon.Warning);
        Work(delegate { End(p, m); Post(delegate { busy = false; Say(message, fine ? Ui.Dim : Ui.Warn, fine ? "check" : "alert"); if (then != null) { then(); return; } StartScan(); Refreshed(); }); });
    }

    static void End(EngineProcess p, VirtualMonitor m) { try { if (p != null) p.Stop(); } finally { if (m != null) m.Dispose(); } }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        base.OnFormClosing(e);
        if (!exiting && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; Tuck(); return; }
        closing = true; tick.Stop(); Unmute(); Hide(); tray.Visible = false; tray.Dispose(); showAgain.Set();
        EngineProcess s = scan; scan = null; if (s != null) s.Stop();
        EngineProcess p = cast; VirtualMonitor v = monitor; cast = null; monitor = null; End(p, v);
    }
}
