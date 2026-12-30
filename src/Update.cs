// Looks for a newer version in the folder "updates" of the project's GitHub page and installs it when the person agrees.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

class NewVersion { public Version Number; public string Url, Sha; public long Size; }

static class Updates
{
    public const string Page = "https://github.com/skaurazvan/TVScreen";
#if TESTUPDATE
    const string Files = "http://127.0.0.1:8099/";
#else
    const string Files = "https://raw.githubusercontent.com/skaurazvan/TVScreen/main/updates/";
#endif

    public static Version Mine { get { Version v = Assembly.GetExecutingAssembly().GetName().Version; return new Version(v.Major, v.Minor, v.Build); } }
    public static string Name(Version v) { return v.Build > 0 ? v.ToString(3) : v.ToString(2); }

    static WebClient Web()
    {
        ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;      // TLS 1.2
        WebClient w = new WebClient(); w.Headers[HttpRequestHeader.UserAgent] = "TVScreen/" + Mine; w.Encoding = System.Text.Encoding.UTF8; return w;
    }

    // The newest version if it is newer than this one, otherwise null. Throws when the page cannot be read.
    public static NewVersion Look()
    {
        string text; using (WebClient w = Web()) text = w.DownloadString(Files + "latest.json");
        Dictionary<string, object> d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text);
        Version v = Version.Parse((string)d["version"]); v = new Version(v.Major, v.Minor, Math.Max(0, v.Build)); if (v <= Mine) return null;
        NewVersion n = new NewVersion(); n.Number = v; n.Size = Convert.ToInt64(d["size"]); n.Sha = ((string)d["sha256"]).ToLowerInvariant();
        string file = (string)d["file"]; if (!Regex.IsMatch(file, "^TVScreen-Setup-[0-9.]+\\.exe$") || !Regex.IsMatch(n.Sha, "^[0-9a-f]{64}$")) throw new Exception("The update page is not complete.");
        n.Url = Files + file; return n;
    }

    // Downloads the installer, checks it, and starts it. It closes this program, replaces it and opens it again.
    public static void Install(NewVersion n, Action<int> percent)
    {
        string dir = Path.Combine(Path.GetTempPath(), "TVScreen-update-" + Guid.NewGuid().ToString("N")), file = Path.Combine(dir, "TVScreen-Setup.exe"); Directory.CreateDirectory(dir);
        using (WebClient w = Web())
        using (Stream from = w.OpenRead(n.Url))
        using (FileStream to = new FileStream(file, FileMode.CreateNew))
        {
            byte[] b = new byte[65536]; long all = 0; int last = -1;
            for (int k; (k = from.Read(b, 0, b.Length)) > 0; )
            {
                to.Write(b, 0, k); all += k; if (all > n.Size) break; int p = (int)(all * 100 / Math.Max(1, n.Size)); if (p != last) { last = p; percent(p); }
            }
        }
        // Kept open for reading only, so nobody can swap the file between check and start.
        using (FileStream f = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            string got; using (SHA256 h = SHA256.Create()) got = BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
            if (got != n.Sha) throw new Exception("The downloaded update was not complete, so it was not installed. Try again.");
            ProcessStartInfo i = new ProcessStartInfo(file, "/S /UPDATE"); i.UseShellExecute = false; i.WorkingDirectory = dir; Process.Start(i).Dispose();
            Thread.Sleep(1500);
        }
    }

    // Leftovers of earlier updates.
    public static void Tidy()
    {
        try { foreach (string d in Directory.GetDirectories(Path.GetTempPath(), "TVScreen-update-*")) try { Directory.Delete(d, true); } catch (Exception) { } } catch (Exception) { }
    }
}

// Opening together with Windows, quietly beside the clock.
static class Autostart
{
    const string Key = "Software\\Microsoft\\Windows\\CurrentVersion\\Run", Entry = "TV Screen";
    static string Command { get { return "\"" + Path.Combine(Program.Folder, "TVScreen.exe") + "\" --quiet"; } }
    public static bool On
    {
        get { try { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(Key)) return k != null && string.Equals(k.GetValue(Entry) as string, Command, StringComparison.OrdinalIgnoreCase); } catch (Exception) { return false; } }
        set { try { using (RegistryKey k = Registry.CurrentUser.CreateSubKey(Key)) if (value) k.SetValue(Entry, Command); else k.DeleteValue(Entry, false); } catch (Exception) { } }
    }
}
