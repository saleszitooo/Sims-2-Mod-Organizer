using System.Diagnostics;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace S2MO.Core;

public sealed record ReleaseAsset(string Name, string Url, long Size);

public sealed record ReleaseInfo(
    string TagName,
    string Title,
    string Body,
    string HtmlUrl,
    bool PreRelease,
    Version? ParsedVersion,
    List<ReleaseAsset> Assets);

public sealed record UpdateCheckResult(
    bool HasRelease,
    bool IsUpdateAvailable,
    ReleaseInfo? Release,
    string? ErrorMessage = null);

/// <summary>
/// Verifica e aplica atualizações automáticas a partir dos Releases do GitHub:
/// https://github.com/saleszitooo/Sims-2-Mod-Organizer
/// </summary>
public static class Updater
{
    public const string RepoOwner = "saleszitooo";
    public const string RepoName = "Sims-2-Mod-Organizer";
    public const string ReleasesPageUrl = $"https://github.com/{RepoOwner}/{RepoName}/releases";
    private const string ApiLatestUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";
    private const string ApiListUrl = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases?per_page=10";

    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
        c.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("S2MO", AppInfo.Version));
        c.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        return c;
    }

    public static string? CurrentAppImagePath()
    {
        var p = Environment.GetEnvironmentVariable("APPIMAGE");
        return !string.IsNullOrWhiteSpace(p) && File.Exists(p) ? p : null;
    }

    public static bool IsDevelopmentBuild()
    {
        if (CurrentAppImagePath() != null) return false;
        var baseDir = Path.GetFullPath(AppContext.BaseDirectory);
        return baseDir.Contains(Path.Combine("src", "S2MO", "bin"), StringComparison.OrdinalIgnoreCase);
    }

    public static async Task<UpdateCheckResult> CheckAsync(CancellationToken ct = default)
    {
        try
        {
            ReleaseInfo? rel = null;
            using (var resp = await Http.GetAsync(ApiLatestUrl, ct))
            {
                if (resp.IsSuccessStatusCode)
                {
                    await using var s = await resp.Content.ReadAsStreamAsync(ct);
                    using var doc = await JsonDocument.ParseAsync(s, cancellationToken: ct);
                    rel = ParseRelease(doc.RootElement);
                }
                else if (resp.StatusCode != HttpStatusCode.NotFound)
                {
                    resp.EnsureSuccessStatusCode();
                }
            }

            if (rel == null)
            {
                using var resp = await Http.GetAsync(ApiListUrl, ct);
                if (resp.StatusCode == HttpStatusCode.NotFound)
                    return new UpdateCheckResult(false, false, null);
                resp.EnsureSuccessStatusCode();
                await using var s = await resp.Content.ReadAsStreamAsync(ct);
                using var doc = await JsonDocument.ParseAsync(s, cancellationToken: ct);
                if (doc.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var el in doc.RootElement.EnumerateArray())
                    {
                        if (el.TryGetProperty("draft", out var d) && d.ValueKind == JsonValueKind.True) continue;
                        rel = ParseRelease(el);
                        if (rel != null) break;
                    }
                }
            }

            if (rel == null)
                return new UpdateCheckResult(false, false, null);

            var current = ParseVersion(AppInfo.Version) ?? new Version(0, 0, 0);
            bool newer = rel.ParsedVersion != null
                ? rel.ParsedVersion > current
                : !string.Equals(rel.TagName.TrimStart('v', 'V'), AppInfo.Version, StringComparison.OrdinalIgnoreCase);

            return new UpdateCheckResult(true, newer, rel);
        }
        catch (Exception ex)
        {
            return new UpdateCheckResult(false, false, null, ex.Message);
        }
    }

    private static ReleaseInfo? ParseRelease(JsonElement root)
    {
        if (root.ValueKind != JsonValueKind.Object) return null;
        string tag = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        string name = root.TryGetProperty("name", out var n) ? n.GetString() ?? "" : "";
        string body = root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
        string html = root.TryGetProperty("html_url", out var h) ? h.GetString() ?? ReleasesPageUrl : ReleasesPageUrl;
        bool pre = root.TryGetProperty("prerelease", out var pr) && pr.ValueKind == JsonValueKind.True;

        var assets = new List<ReleaseAsset>();
        if (root.TryGetProperty("assets", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (var a in arr.EnumerateArray())
            {
                string aname = a.TryGetProperty("name", out var an) ? an.GetString() ?? "" : "";
                string aurl = a.TryGetProperty("browser_download_url", out var au) ? au.GetString() ?? "" : "";
                long asize = a.TryGetProperty("size", out var asz) && asz.TryGetInt64(out var sz) ? sz : 0;
                if (aname.Length > 0 && aurl.Length > 0)
                    assets.Add(new ReleaseAsset(aname, aurl, asize));
            }
        }

        var ver = ParseVersion(tag) ?? ParseVersion(name);
        return new ReleaseInfo(tag, string.IsNullOrWhiteSpace(name) ? tag : name, body, html, pre, ver, assets);
    }

    public static Version? ParseVersion(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        var m = Regex.Match(raw, @"(\d+)\.(\d+)(?:\.(\d+))?");
        if (!m.Success) return null;
        int maj = int.Parse(m.Groups[1].Value);
        int min = int.Parse(m.Groups[2].Value);
        int pat = m.Groups[3].Success ? int.Parse(m.Groups[3].Value) : 0;
        return new Version(maj, min, pat);
    }

    public static ReleaseAsset? SelectPlatformAsset(ReleaseInfo rel)
    {
        if (CurrentAppImagePath() != null)
        {
            return rel.Assets.FirstOrDefault(a =>
                       a.Name.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase)
                       && a.Name.Contains("x86_64", StringComparison.OrdinalIgnoreCase))
                   ?? rel.Assets.FirstOrDefault(a => a.Name.EndsWith(".AppImage", StringComparison.OrdinalIgnoreCase));
        }
        if (OperatingSystem.IsWindows())
        {
            return rel.Assets.FirstOrDefault(a =>
                       a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                       && a.Name.Contains("win", StringComparison.OrdinalIgnoreCase));
        }
        if (OperatingSystem.IsLinux())
        {
            return rel.Assets.FirstOrDefault(a =>
                       a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
                       && a.Name.Contains("linux", StringComparison.OrdinalIgnoreCase));
        }
        if (OperatingSystem.IsMacOS())
        {
            return rel.Assets.FirstOrDefault(a =>
                       (a.Name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || a.Name.EndsWith(".dmg", StringComparison.OrdinalIgnoreCase))
                       && (a.Name.Contains("mac", StringComparison.OrdinalIgnoreCase) || a.Name.Contains("osx", StringComparison.OrdinalIgnoreCase)));
        }
        return null;
    }

    public static async Task<bool> DownloadAndApplyAsync(
        ReleaseAsset asset,
        IProgress<string>? progress,
        Action shutdownApp,
        CancellationToken ct = default)
    {
        var appImage = CurrentAppImagePath();
        if (appImage != null)
            return await ApplyAppImageUpdateAsync(appImage, asset, progress, shutdownApp, ct);

        if (OperatingSystem.IsWindows())
            return await ApplyWindowsZipUpdateAsync(asset, progress, shutdownApp, ct);

        if (OperatingSystem.IsLinux())
            return await ApplyLinuxZipUpdateAsync(asset, progress, shutdownApp, ct);

        return false;
    }

    private static async Task DownloadFileAsync(string url, string destPath, long expectedSize, IProgress<string>? progress, CancellationToken ct)
    {
        using var dlClient = new HttpClient { Timeout = TimeSpan.FromMinutes(15) };
        dlClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("S2MO", AppInfo.Version));

        using var resp = await dlClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();

        long total = resp.Content.Headers.ContentLength ?? expectedSize;
        await using var src = await resp.Content.ReadAsStreamAsync(ct);
        await using var dst = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.None, 64 * 1024);
        var buf = new byte[64 * 1024];
        long readTotal = 0;
        int lastPct = -1;
        while (true)
        {
            int n = await src.ReadAsync(buf, ct);
            if (n <= 0) break;
            await dst.WriteAsync(buf.AsMemory(0, n), ct);
            readTotal += n;
            if (total > 0)
            {
                int pct = (int)Math.Clamp(readTotal * 100 / total, 0, 100);
                if (pct != lastPct)
                {
                    lastPct = pct;
                    progress?.Report(Loc.T("upd.downloading", pct));
                }
            }
        }
    }

    private static async Task<bool> ApplyAppImageUpdateAsync(
        string appImagePath,
        ReleaseAsset asset,
        IProgress<string>? progress,
        Action shutdownApp,
        CancellationToken ct)
    {
        var dir = Path.GetDirectoryName(appImagePath)!;
        var tmpPath = Path.Combine(dir, Path.GetFileName(appImagePath) + ".update.tmp");
        try
        {
            await DownloadFileAsync(asset.Url, tmpPath, asset.Size, progress, ct);
            var fi = new FileInfo(tmpPath);
            if (!fi.Exists || fi.Length < 1_000_000)
                throw new InvalidDataException("Invalid AppImage download.");

            var hdr = new byte[4];
            using (var fs = File.OpenRead(tmpPath)) fs.ReadExactly(hdr, 0, 4);
            if (hdr[0] != 0x7F || hdr[1] != 'E' || hdr[2] != 'L' || hdr[3] != 'F')
                throw new InvalidDataException("Downloaded file is not a valid AppImage binary.");

            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(tmpPath,
                    UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute |
                    UnixFileMode.GroupRead | UnixFileMode.GroupExecute |
                    UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
            }

            progress?.Report(Loc.T("upd.applying"));
            File.Move(tmpPath, appImagePath, true);

            var psi = new ProcessStartInfo(appImagePath)
            {
                UseShellExecute = false,
                WorkingDirectory = dir
            };
            psi.Environment.Remove("APPIMAGE");
            psi.Environment.Remove("APPDIR");
            psi.Environment.Remove("ARGV0");
            psi.Environment.Remove("OWD");
            Process.Start(psi);
            shutdownApp();
            return true;
        }
        catch
        {
            try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
            throw;
        }
    }

    private static async Task<bool> ApplyWindowsZipUpdateAsync(
        ReleaseAsset asset,
        IProgress<string>? progress,
        Action shutdownApp,
        CancellationToken ct)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "s2mo-upd-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var zipPath = Path.Combine(tempRoot, "update.zip");
        var extractDir = Path.Combine(tempRoot, "extract");

        await DownloadFileAsync(asset.Url, zipPath, asset.Size, progress, ct);
        progress?.Report(Loc.T("upd.applying"));
        ZipFile.ExtractToDirectory(zipPath, extractDir, true);

        var exeFound = Directory.EnumerateFiles(extractDir, "s2mo.exe", SearchOption.AllDirectories).FirstOrDefault()
                       ?? throw new InvalidDataException("s2mo.exe not found inside update archive.");
        var srcBin = Path.GetDirectoryName(exeFound)!;
        var targetBin = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var targetParent = Path.GetDirectoryName(targetBin);
        var foundBat = Directory.EnumerateFiles(extractDir, "Atualizar S2MO.bat", SearchOption.AllDirectories).FirstOrDefault();
        var defaultsBackup = Path.Combine(tempRoot, "defaults.ini");
        var existingDefaults = Path.Combine(targetBin, "defaults.ini");
        bool keepDefaults = File.Exists(existingDefaults);
        if (keepDefaults) File.Copy(existingDefaults, defaultsBackup, true);

        var scriptPath = Path.Combine(tempRoot, "apply.cmd");
        int pid = Environment.ProcessId;
        var batLine = (foundBat != null && !string.IsNullOrEmpty(targetParent))
            ? $"if exist \"{Path.Combine(targetParent, "Atualizar S2MO.bat")}\" copy /Y \"{foundBat}\" \"{Path.Combine(targetParent, "Atualizar S2MO.bat")}\" >nul"
            : "";
        var cmd = $"""
            @echo off
            setlocal
            powershell -NoProfile -Command "Wait-Process -Id {pid} -ErrorAction SilentlyContinue" >nul 2>&1
            timeout /t 1 /nobreak >nul
            robocopy "{srcBin}" "{targetBin}" /E /IS /IT /NFL /NDL /NJH /NJS /NC /NS >nul
            if exist "{defaultsBackup}" copy /Y "{defaultsBackup}" "{existingDefaults}" >nul
            {batLine}
            start "" "{Path.Combine(targetBin, "s2mo.exe")}"
            rd /s /q "{tempRoot}" >nul 2>&1
            """;
        File.WriteAllText(scriptPath, cmd);

        Process.Start(new ProcessStartInfo("cmd.exe")
        {
            Arguments = $"/c \"{scriptPath}\"",
            CreateNoWindow = true,
            UseShellExecute = false,
            WorkingDirectory = tempRoot
        });
        shutdownApp();
        return true;
    }

    private static async Task<bool> ApplyLinuxZipUpdateAsync(
        ReleaseAsset asset,
        IProgress<string>? progress,
        Action shutdownApp,
        CancellationToken ct)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "s2mo-upd-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var zipPath = Path.Combine(tempRoot, "update.zip");
        var extractDir = Path.Combine(tempRoot, "extract");

        await DownloadFileAsync(asset.Url, zipPath, asset.Size, progress, ct);
        progress?.Report(Loc.T("upd.applying"));
        ZipFile.ExtractToDirectory(zipPath, extractDir, true);

        var binFound = Directory.EnumerateFiles(extractDir, "s2mo", SearchOption.AllDirectories)
                           .FirstOrDefault(f => File.Exists(Path.Combine(Path.GetDirectoryName(f)!, "s2mo.dll")))
                       ?? throw new InvalidDataException("s2mo binary not found inside update archive.");
        var srcBin = Path.GetDirectoryName(binFound)!;
        var targetBin = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var targetParent = Path.GetDirectoryName(targetBin);
        var foundSh = Directory.EnumerateFiles(extractDir, "atualizar-s2mo.sh", SearchOption.AllDirectories).FirstOrDefault();
        var scriptPath = Path.Combine(tempRoot, "apply.sh");
        int pid = Environment.ProcessId;

        static string ShQ(string v) => "'" + v.Replace("'", "'\\''") + "'";
        var shUpdateLine = (foundSh != null && !string.IsNullOrEmpty(targetParent))
            ? $"""
               if [ -f {ShQ(Path.Combine(targetParent, "atualizar-s2mo.sh"))} ]; then
                   cp -f {ShQ(foundSh)} {ShQ(Path.Combine(targetParent, "atualizar-s2mo.sh"))}
                   chmod +x {ShQ(Path.Combine(targetParent, "atualizar-s2mo.sh"))}
               fi
               """
            : "";
        var sh = $"""
            #!/bin/sh
            i=0
            while kill -0 {pid} 2>/dev/null && [ "$i" -lt 60 ]; do
                sleep 0.25
                i=$((i + 1))
            done
            HAD_DEFAULTS=0
            if [ -f {ShQ(Path.Combine(targetBin, "defaults.ini"))} ]; then
                cp -f {ShQ(Path.Combine(targetBin, "defaults.ini"))} {ShQ(Path.Combine(tempRoot, "defaults.ini"))}
                HAD_DEFAULTS=1
            fi
            cp -rf {ShQ(srcBin)}/. {ShQ(targetBin)}/
            if [ "$HAD_DEFAULTS" = "1" ]; then
                cp -f {ShQ(Path.Combine(tempRoot, "defaults.ini"))} {ShQ(Path.Combine(targetBin, "defaults.ini"))}
            fi
            {shUpdateLine}
            chmod +x {ShQ(Path.Combine(targetBin, "s2mo"))}
            if [ -f {ShQ(Path.Combine(targetBin, "createdump"))} ]; then
                chmod +x {ShQ(Path.Combine(targetBin, "createdump"))}
            fi
            nohup {ShQ(Path.Combine(targetBin, "s2mo"))} >/dev/null 2>&1 &
            rm -rf {ShQ(tempRoot)}
            """;
        File.WriteAllText(scriptPath, sh);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(scriptPath, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);

        Process.Start(new ProcessStartInfo("/bin/sh")
        {
            Arguments = scriptPath,
            UseShellExecute = false,
            WorkingDirectory = tempRoot
        });
        shutdownApp();
        return true;
    }
}
