// Looks for a newer version on the project's GitHub page and installs it when the person agrees.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using Microsoft.Win32;

class NewVersion { public Version Number; public string Url, Sha, Notes; public long Size; }

static class Updates
{
    public const string Page = "https://github.com/skaurazvan/TVScreen";
    const string File_ = "TVScreen-Setup.exe";
#if TESTUPDATE
    const string Api = "http://127.0.0.1:8099/latest", Files = "http://127.0.0.1:8099/";
#else
    const string Api = "https://api.github.com/repos/skaurazvan/TVScreen/releases/latest", Files = Page + "/releases/download/";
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
        string text; using (WebClient w = Web()) { w.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json"; try { text = w.DownloadString(Api); } catch (WebException x) { HttpWebResponse r = x.Response as HttpWebResponse; if (r != null && r.StatusCode == HttpStatusCode.NotFound) return null; throw; } }
        Dictionary<string, object> d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(text);
        Version v; string tag = (d["tag_name"] as string ?? "").TrimStart(new char[] { 'v', 'V' }); if (tag.IndexOf('.') < 0) tag += ".0";
        if (!Version.TryParse(tag, out v)) return null;
        v = new Version(v.Major, v.Minor, Math.Max(0, v.Build)); if (v <= Mine) return null;
        foreach (object o in (System.Collections.IEnumerable)d["assets"])
        {
            Dictionary<string, object> a = (Dictionary<string, object>)o; object sum;
            if (!string.Equals(a["name"] as string, File_, StringComparison.OrdinalIgnoreCase) || !a.TryGetValue("digest", out sum)) continue;
            NewVersion n = new NewVersion(); n.Number = v; n.Url = a["browser_download_url"] as string ?? ""; n.Size = Convert.ToInt64(a["size"]); n.Sha = sum as string ?? ""; n.Notes = (d.ContainsKey("body") ? d["body"] as string : null) ?? "";
            if (n.Url.StartsWith(Files, StringComparison.OrdinalIgnoreCase) && n.Sha.StartsWith("sha256:") && n.Sha.Length == 71) return n;
        }
        return null;
    }

    // Downloads the installer, checks it, and starts it. It closes this program, replaces it and opens it again.
    public static void Install(NewVersion n, Action<int> percent)
    {
        string dir = Path.Combine(Path.GetTempPath(), "TVScreen-update-" + Guid.NewGuid().ToString("N")), file = Path.Combine(dir, File_); Directory.CreateDirectory(dir);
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
            if (got != n.Sha.Substring(7).ToLowerInvariant()) throw new Exception("The downloaded update was not complete, so it was not installed. Try again.");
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
