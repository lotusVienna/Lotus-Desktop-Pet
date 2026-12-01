using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Windows;

namespace LotusDesktopPet;

internal sealed record ReleaseInfo(Version Version, string Tag, string Notes, string DownloadUrl);

internal static class UpdateService
{
    // Public GitHub repository used as the update source. Change these two values if the repository differs.
    private const string RepositoryOwner = "lotusVienna";
    private const string RepositoryName = "lotus-desktop-pet";
    private const string PackageName = "LotusDesktopPet-win-x64.zip";

    private static readonly HttpClient Client = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("Lotus-Desktop-Pet-Updater/1.0");
        client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
        return client;
    }

    public static Version CurrentVersion => Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 1, 0);

    public static async Task CheckAndUpdateAsync(Window owner)
    {
        try
        {
            owner.Cursor = System.Windows.Input.Cursors.Wait;
            var release = await GetLatestReleaseAsync();
            owner.Cursor = null;

            if (release is null)
            {
                System.Windows.MessageBox.Show(owner, "暂时无法读取 GitHub 最新版本。请检查网络，或稍后重试。", "检查更新", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Warning);
                return;
            }

            if (release.Version <= CurrentVersion)
            {
                System.Windows.MessageBox.Show(owner, $"当前已经是最新版本。\n\n当前版本：{CurrentVersion}", "检查更新", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Information);
                return;
            }

            var notes = string.IsNullOrWhiteSpace(release.Notes) ? "此版本没有提供更新说明。" : release.Notes.Trim();
            var choice = System.Windows.MessageBox.Show(owner,
                $"发现新版本：{release.Version}\n当前版本：{CurrentVersion}\n\n更新说明：\n{TrimNotes(notes)}\n\n现在下载并安装更新吗？\n更新时应用会自动关闭并重新启动。",
                "发现新版本", System.Windows.MessageBoxButton.YesNo, System.Windows.MessageBoxImage.Information);
            if (choice != System.Windows.MessageBoxResult.Yes) return;

            await DownloadAndInstallAsync(owner, release.DownloadUrl);
        }
        catch (Exception ex)
        {
            owner.Cursor = null;
            System.Windows.MessageBox.Show(owner, $"检查或安装更新失败：\n{ex.Message}\n\n你仍然可以从 GitHub Releases 手动下载新版本。", "更新失败", System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage.Error);
        }
        finally
        {
            owner.Cursor = null;
        }
    }

    private static async Task<ReleaseInfo?> GetLatestReleaseAsync()
    {
        var url = $"https://api.github.com/repos/{RepositoryOwner}/{RepositoryName}/releases/latest";
        using var response = await Client.GetAsync(url);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();

        await using var stream = await response.Content.ReadAsStreamAsync();
        using var json = await JsonDocument.ParseAsync(stream);
        var root = json.RootElement;
        var tag = root.GetProperty("tag_name").GetString() ?? string.Empty;
        var versionText = tag.TrimStart('v', 'V').Split('-', '+')[0];
        if (!Version.TryParse(versionText, out var parsedVersion))
            throw new InvalidDataException($"GitHub Release 标签格式无效：{tag}");
        var version = new Version(parsedVersion.Major, parsedVersion.Minor, Math.Max(0, parsedVersion.Build), Math.Max(0, parsedVersion.Revision));

        var notes = root.TryGetProperty("body", out var body) ? body.GetString() ?? string.Empty : string.Empty;
        var assets = root.GetProperty("assets");
        foreach (var asset in assets.EnumerateArray())
        {
            if (string.Equals(asset.GetProperty("name").GetString(), PackageName, StringComparison.OrdinalIgnoreCase))
            {
                var downloadUrl = asset.GetProperty("browser_download_url").GetString();
                if (!string.IsNullOrWhiteSpace(downloadUrl)) return new ReleaseInfo(version, tag, notes, downloadUrl);
            }
        }

        throw new FileNotFoundException($"Release {tag} 中没有找到更新包 {PackageName}。请检查 GitHub Release 附件。");
    }

    private static async Task DownloadAndInstallAsync(Window owner, string downloadUrl)
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "LotusDesktopPet-Update", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);
        var zipPath = Path.Combine(tempRoot, PackageName);
        using (var response = await Client.GetAsync(downloadUrl, HttpCompletionOption.ResponseHeadersRead))
        {
            response.EnsureSuccessStatusCode();
            await using var source = await response.Content.ReadAsStreamAsync();
            await using var destination = File.Create(zipPath);
            await source.CopyToAsync(destination);
        }

        var appDirectory = AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar);
        var exePath = Environment.ProcessPath ?? Process.GetCurrentProcess().MainModule?.FileName
            ?? throw new InvalidOperationException("无法确定当前程序路径。");
        var scriptPath = Path.Combine(tempRoot, "install-update.ps1");
        await File.WriteAllTextAsync(scriptPath, UpdaterScript, new System.Text.UTF8Encoding(false));

        var start = new ProcessStartInfo
        {
            FileName = "powershell.exe",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-ExecutionPolicy");
        start.ArgumentList.Add("Bypass");
        start.ArgumentList.Add("-File");
        start.ArgumentList.Add(scriptPath);
        start.ArgumentList.Add("-ZipPath");
        start.ArgumentList.Add(zipPath);
        start.ArgumentList.Add("-TargetDir");
        start.ArgumentList.Add(appDirectory);
        start.ArgumentList.Add("-ExePath");
        start.ArgumentList.Add(exePath);
        start.ArgumentList.Add("-ProcessId");
        start.ArgumentList.Add(Environment.ProcessId.ToString());
        _ = Process.Start(start) ?? throw new InvalidOperationException("无法启动更新安装程序。");
        System.Windows.Application.Current.Shutdown();
    }

    private static string TrimNotes(string notes) => notes.Length > 1800 ? notes[..1800] + "\n……" : notes;

    private const string UpdaterScript = @"
param([string]$ZipPath, [string]$TargetDir, [string]$ExePath, [int]$ProcessId)
$ErrorActionPreference = 'Stop'
$work = Split-Path -Parent $ZipPath
$stage = Join-Path $work 'stage'
$backup = Join-Path $work 'backup'
try {
    try { Wait-Process -Id $ProcessId -Timeout 60 -ErrorAction SilentlyContinue } catch {}
    Expand-Archive -LiteralPath $ZipPath -DestinationPath $stage -Force
    $files = Get-ChildItem -LiteralPath $stage -File -Recurse
    if (-not ($files | Where-Object { $_.Name -eq 'LotusDesktopPet.exe' })) { throw '更新包中缺少 LotusDesktopPet.exe' }
    New-Item -ItemType Directory -Path $backup -Force | Out-Null
    foreach ($file in $files) {
        $relative = $file.FullName.Substring($stage.Length).TrimStart('\','/')
        $destination = Join-Path $TargetDir $relative
        $backupFile = Join-Path $backup $relative
        $parent = Split-Path -Parent $destination
        New-Item -ItemType Directory -Path $parent -Force | Out-Null
        if (Test-Path -LiteralPath $destination) {
            $backupParent = Split-Path -Parent $backupFile
            New-Item -ItemType Directory -Path $backupParent -Force | Out-Null
            Copy-Item -LiteralPath $destination -Destination $backupFile -Force
        }
        Copy-Item -LiteralPath $file.FullName -Destination $destination -Force
    }
    Start-Process -FilePath $ExePath
    Start-Sleep -Seconds 2
    Remove-Item -LiteralPath $work -Recurse -Force -ErrorAction SilentlyContinue
} catch {
    Get-ChildItem -LiteralPath $backup -File -Recurse -ErrorAction SilentlyContinue | ForEach-Object {
        $relative = $_.FullName.Substring($backup.Length).TrimStart('\','/')
        $destination = Join-Path $TargetDir $relative
        New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
        Copy-Item -LiteralPath $_.FullName -Destination $destination -Force
    }
    Add-Type -AssemblyName PresentationFramework
    [System.Windows.MessageBox]::Show(('Lotus Desktop Pet 更新失败：' + $_.Exception.Message), '更新失败') | Out-Null
    if (Test-Path -LiteralPath $ExePath) { Start-Process -FilePath $ExePath }
}
";
}
