using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Text;
using System.Text.Json;

namespace H4RmgGui;

public sealed record GitHubReleaseInfo(
    string TagName,
    string Title,
    string Notes,
    string HtmlUrl,
    string? ZipAssetName,
    string? ZipDownloadUrl,
    long ZipSizeBytes
);

public static class GitHubUpdater
{
    public const string RepoOwner = "sniper02z";
    public const string RepoName  = "H4RMG-Studio";
    private const string LatestReleaseApi = $"https://api.github.com/repos/{RepoOwner}/{RepoName}/releases/latest";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var c = new HttpClient { Timeout = TimeSpan.FromSeconds(25) };
        c.DefaultRequestHeaders.Add("User-Agent", $"H4RMG-Studio/{MainForm.AppVersion}");
        c.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
        return c;
    }

    public static Version ParseVersion(string? tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return new Version(0, 0);
        string s = tag.Trim();
        if (s.StartsWith('v') || s.StartsWith('V')) s = s[1..];
        int dash = s.IndexOfAny(['-', '+', ' ']);
        if (dash >= 0) s = s[..dash];
        var parts = s.Split('.', StringSplitOptions.RemoveEmptyEntries);
        int maj = parts.Length > 0 && int.TryParse(parts[0], out int a) ? a : 0;
        int min = parts.Length > 1 && int.TryParse(parts[1], out int b) ? b : 0;
        int pat = parts.Length > 2 && int.TryParse(parts[2], out int c) ? c : 0;
        return new Version(maj, min, pat);
    }

    public static async Task<GitHubReleaseInfo?> FetchLatestReleaseAsync(CancellationToken ct = default)
    {
        using var resp = await Http.GetAsync(LatestReleaseApi, ct);
        if (resp.StatusCode == System.Net.HttpStatusCode.NotFound)
            return null;
        resp.EnsureSuccessStatusCode();

        await using var stream = await resp.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        var root = doc.RootElement;

        string tag  = root.TryGetProperty("tag_name", out var t) ? t.GetString() ?? "" : "";
        string name = root.TryGetProperty("name", out var n) ? n.GetString() ?? tag : tag;
        string body = root.TryGetProperty("body", out var b) ? b.GetString() ?? "" : "";
        string html = root.TryGetProperty("html_url", out var u) ? u.GetString() ?? $"https://github.com/{RepoOwner}/{RepoName}/releases" : "";

        string? zipName = null;
        string? zipUrl  = null;
        long    zipSize = 0;

        if (root.TryGetProperty("assets", out var assets) && assets.ValueKind == JsonValueKind.Array)
        {
            foreach (var a in assets.EnumerateArray())
            {
                string aname = a.TryGetProperty("name", out var an) ? an.GetString() ?? "" : "";
                string aurl  = a.TryGetProperty("browser_download_url", out var au) ? au.GetString() ?? "" : "";
                long   asize = a.TryGetProperty("size", out var asz) ? asz.GetInt64() : 0;
                if (!aname.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(aurl))
                    continue;

                // Prefer Portable ZIP if multiple ZIPs exist
                if (zipUrl == null || aname.Contains("Portable", StringComparison.OrdinalIgnoreCase))
                {
                    zipName = aname;
                    zipUrl  = aurl;
                    zipSize = asize;
                }
            }
        }

        return new GitHubReleaseInfo(tag, name, body, html, zipName, zipUrl, zipSize);
    }

    public static async Task DownloadFileWithProgressAsync(
        string url, string destPath, IProgress<(long Done, long Total)> progress, CancellationToken ct)
    {
        using var dlClient = new HttpClient { Timeout = TimeSpan.FromMinutes(10) };
        dlClient.DefaultRequestHeaders.Add("User-Agent", $"H4RMG-Studio/{MainForm.AppVersion}");

        using var resp = await dlClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        long total = resp.Content.Headers.ContentLength ?? -1;

        await using var src = await resp.Content.ReadAsStreamAsync(ct);
        await using var dst = File.Create(destPath);
        byte[] buf = new byte[65536];
        long done = 0;
        int read;
        while ((read = await src.ReadAsync(buf, ct)) > 0)
        {
            await dst.WriteAsync(buf.AsMemory(0, read), ct);
            done += read;
            progress.Report((done, total));
        }
    }

    /// <summary>
    /// Extracts downloaded Portable ZIP into a temp staging dir, launches a detached self-updater
    /// script that waits for this process to exit, copies all updated files while preserving user
    /// JSON configs (rmg_preferences.json, spawn_weights.json, artifact_prices.json), and relaunches.
    /// </summary>
    public static void LaunchSelfUpdateAndExit(string zipPath, string tag)
    {
        string safeTag = string.Concat(tag.Where(c => char.IsLetterOrDigit(c) || c is '.' or '_' or '-'));
        if (string.IsNullOrEmpty(safeTag)) safeTag = "latest";

        string stageRoot = Path.Combine(Path.GetTempPath(), $"H4RMG_Update_{safeTag}_{Environment.ProcessId}");
        if (Directory.Exists(stageRoot)) Directory.Delete(stageRoot, true);
        Directory.CreateDirectory(stageRoot);
        ZipFile.ExtractToDirectory(zipPath, stageRoot, overwriteFiles: true);

        // If the ZIP wraps everything in one top-level folder, step into it automatically
        string payloadDir = stageRoot;
        var topFiles = Directory.GetFiles(stageRoot);
        var topDirs  = Directory.GetDirectories(stageRoot);
        if (topFiles.Length == 0 && topDirs.Length == 1)
            payloadDir = topDirs[0];

        string appDir = AppContext.BaseDirectory.TrimEnd('\\', '/');
        string exePath = Environment.ProcessPath ?? Path.Combine(appDir, "H4RmgGui.exe");
        int pid = Environment.ProcessId;

        string scriptPath = Path.Combine(Path.GetTempPath(), $"h4rmg_apply_update_{pid}.cmd");
        var sb = new StringBuilder();
        sb.AppendLine("@echo off");
        sb.AppendLine("chcp 65001 >nul");
        sb.AppendLine("echo Updating H4RMG Studio...");
        sb.AppendLine(":waitloop");
        sb.AppendLine($"tasklist /FI \"PID eq {pid}\" 2>nul | find \"{pid}\" >nul");
        sb.AppendLine("if not errorlevel 1 (");
        sb.AppendLine("  timeout /t 1 /nobreak >nul");
        sb.AppendLine("  goto waitloop");
        sb.AppendLine(")");
        sb.AppendLine($"robocopy \"{payloadDir}\" \"{appDir}\" /E /IS /IT /R:5 /W:1 /XF rmg_preferences.json spawn_weights.json artifact_prices.json >nul");
        sb.AppendLine($"start \"\" \"{exePath}\"");
        sb.AppendLine($"rmdir /s /q \"{stageRoot}\" >nul 2>&1");
        sb.AppendLine($"del /f /q \"{zipPath}\" >nul 2>&1");
        sb.AppendLine("del /f /q \"%~f0\" >nul 2>&1");

        File.WriteAllText(scriptPath, sb.ToString(), new UTF8Encoding(false));

        Process.Start(new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = $"/c \"{scriptPath}\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            WindowStyle = ProcessWindowStyle.Hidden
        });
    }
}

public sealed class UpdateDialog : Form
{
    private readonly bool _en;
    private readonly Label _lblStatus;
    private readonly TextBox _txtNotes;
    private readonly ProgressBar _progress;
    private readonly Button _btnDownload;
    private readonly Button _btnGitHub;
    private readonly Button _btnClose;
    private GitHubReleaseInfo? _release;
    private CancellationTokenSource? _cts;

    public UpdateDialog(H4Core.Maps.H4Language lang)
    {
        _en = lang == H4Core.Maps.H4Language.English;
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96f, 96f);
        Text = _en ? "Check for Updates — H4RMG Studio" : "Проверка обновлений — H4RMG Studio";
        Size = new Size(640, 460);
        MinimumSize = new Size(480, 340);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        BackColor = Color.FromArgb(30, 35, 45);
        ForeColor = Color.FromArgb(235, 238, 244);
        Font = new Font("Segoe UI", 9.5f);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            Padding = new Padding(14)
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(root);

        _lblStatus = new Label
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font(Font.FontFamily, 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(245, 200, 95),
            Text = _en
                ? $"Checking GitHub ({MainForm.AppVersion})..."
                : $"Проверяю обновления на GitHub (текущая {MainForm.AppVersion})...",
            Margin = new Padding(0, 0, 0, 8)
        };
        _lblStatus.Height = _lblStatus.Font.Height + 10;
        root.Controls.Add(_lblStatus, 0, 0);

        _txtNotes = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.FromArgb(22, 26, 34),
            ForeColor = Color.FromArgb(220, 226, 236),
            BorderStyle = BorderStyle.FixedSingle,
            Text = ""
        };
        root.Controls.Add(_txtNotes, 0, 1);

        _progress = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Height = 18,
            Style = ProgressBarStyle.Marquee,
            Margin = new Padding(0, 8, 0, 8)
        };
        root.Controls.Add(_progress, 0, 2);

        var btnBar = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = new Padding(0)
        };

        _btnClose = MakeBtn(_en ? "Close" : "Закрыть", Color.FromArgb(56, 64, 80));
        _btnClose.Click += (_, _) =>
        {
            _cts?.Cancel();
            Close();
        };

        _btnGitHub = MakeBtn(_en ? "Open GitHub" : "Открыть GitHub", Color.FromArgb(56, 78, 118));
        _btnGitHub.Enabled = false;
        _btnGitHub.Click += (_, _) =>
        {
            string url = _release?.HtmlUrl ?? $"https://github.com/{GitHubUpdater.RepoOwner}/{GitHubUpdater.RepoName}/releases";
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        };

        _btnDownload = MakeBtn(_en ? "Download & Update" : "Скачать и обновить", Color.FromArgb(46, 152, 82));
        _btnDownload.Enabled = false;
        _btnDownload.Click += async (_, _) => await StartDownloadAndUpdateAsync();

        btnBar.Controls.Add(_btnClose);
        btnBar.Controls.Add(_btnGitHub);
        btnBar.Controls.Add(_btnDownload);
        root.Controls.Add(btnBar, 0, 3);

        Shown += async (_, _) => await CheckAsync();
        FormClosing += (_, _) => _cts?.Cancel();
    }

    private static Button MakeBtn(string text, Color bg)
    {
        var b = new Button
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(12, 6, 12, 6),
            FlatStyle = FlatStyle.Flat,
            BackColor = bg,
            ForeColor = Color.White,
            Cursor = Cursors.Hand,
            Margin = new Padding(6, 0, 0, 0)
        };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private async Task CheckAsync()
    {
        _cts = new CancellationTokenSource();
        try
        {
            var rel = await GitHubUpdater.FetchLatestReleaseAsync(_cts.Token);
            _release = rel;
            _progress.Style = ProgressBarStyle.Blocks;
            _progress.Value = 0;
            _btnGitHub.Enabled = true;

            if (rel == null)
            {
                _lblStatus.ForeColor = Color.LightSkyBlue;
                _lblStatus.Text = _en ? "No GitHub releases published yet." : "На GitHub пока нет опубликованных релизов.";
                return;
            }

            Version cur = GitHubUpdater.ParseVersion(MainForm.AppVersion);
            Version lat = GitHubUpdater.ParseVersion(rel.TagName);

            _txtNotes.Text = string.IsNullOrWhiteSpace(rel.Notes)
                ? rel.Title
                : rel.Notes.Replace("\r\n", "\n").Replace("\n", Environment.NewLine);

            if (lat > cur)
            {
                _lblStatus.ForeColor = Color.FromArgb(120, 240, 150);
                double mb = rel.ZipSizeBytes > 0 ? rel.ZipSizeBytes / (1024.0 * 1024.0) : 0;
                _lblStatus.Text = _en
                    ? $"New version available: {rel.TagName} (current: {MainForm.AppVersion})" + (mb > 0 ? $" — {mb:0.1} MB" : "")
                    : $"Доступна новая версия: {rel.TagName} (установлена: {MainForm.AppVersion})" + (mb > 0 ? $" — {mb:0.1} МБ" : "");
                _btnDownload.Enabled = !string.IsNullOrEmpty(rel.ZipDownloadUrl);
            }
            else
            {
                _lblStatus.ForeColor = Color.FromArgb(145, 215, 255);
                _lblStatus.Text = _en
                    ? $"You are up to date! ({MainForm.AppVersion}, latest on GitHub: {rel.TagName})"
                    : $"У вас последняя версия! ({MainForm.AppVersion}, на GitHub: {rel.TagName})";
                // Allow manual re-download if user wants to refresh portable files
                _btnDownload.Text = _en ? "Reinstall Latest" : "Переустановить";
                _btnDownload.Enabled = !string.IsNullOrEmpty(rel.ZipDownloadUrl);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            _progress.Style = ProgressBarStyle.Blocks;
            _progress.Value = 0;
            _btnGitHub.Enabled = true;
            _lblStatus.ForeColor = Color.Salmon;
            _lblStatus.Text = _en ? "Failed to check GitHub updates." : "Не удалось проверить обновления на GitHub.";
            _txtNotes.Text = ex.Message;
        }
    }

    private async Task StartDownloadAndUpdateAsync()
    {
        if (_release == null || string.IsNullOrEmpty(_release.ZipDownloadUrl)) return;

        _btnDownload.Enabled = false;
        _btnGitHub.Enabled = false;
        _cts = new CancellationTokenSource();

        string zipPath = Path.Combine(Path.GetTempPath(), $"H4RMG_Update_{Environment.ProcessId}.zip");
        try
        {
            _progress.Style = ProgressBarStyle.Blocks;
            _progress.Minimum = 0;
            _progress.Maximum = 100;
            _progress.Value = 0;

            var prog = new Progress<(long Done, long Total)>(p =>
            {
                if (IsDisposed) return;
                if (p.Total > 0)
                {
                    int pct = (int)Math.Clamp(p.Done * 100 / p.Total, 0, 100);
                    _progress.Value = pct;
                    _lblStatus.Text = _en
                        ? $"Downloading {_release.ZipAssetName}: {pct}% ({p.Done / 1048576.0:0.1} / {p.Total / 1048576.0:0.1} MB)"
                        : $"Скачиваю {_release.ZipAssetName}: {pct}% ({p.Done / 1048576.0:0.1} / {p.Total / 1048576.0:0.1} МБ)";
                }
                else
                {
                    _lblStatus.Text = _en
                        ? $"Downloading: {p.Done / 1048576.0:0.1} MB..."
                        : $"Скачиваю: {p.Done / 1048576.0:0.1} МБ...";
                }
            });

            await GitHubUpdater.DownloadFileWithProgressAsync(_release.ZipDownloadUrl, zipPath, prog, _cts.Token);

            _lblStatus.Text = _en
                ? "Extracting and applying update (restarting)..."
                : "Распаковываю и применяю обновление (перезапуск)...";
            _progress.Style = ProgressBarStyle.Marquee;
            Application.DoEvents();

            GitHubUpdater.LaunchSelfUpdateAndExit(zipPath, _release.TagName);
            Application.Exit();
        }
        catch (OperationCanceledException)
        {
            try { if (File.Exists(zipPath)) File.Delete(zipPath); } catch { }
        }
        catch (Exception ex)
        {
            try { if (File.Exists(zipPath)) File.Delete(zipPath); } catch { }
            _progress.Style = ProgressBarStyle.Blocks;
            _progress.Value = 0;
            _btnDownload.Enabled = true;
            _btnGitHub.Enabled = true;
            _lblStatus.ForeColor = Color.Salmon;
            _lblStatus.Text = _en ? "Download / update failed." : "Ошибка при скачивании или установке.";
            _txtNotes.Text = ex.Message;
        }
    }
}
