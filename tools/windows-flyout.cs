#if !INSTALLER
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

internal sealed class FlyoutPalette
{
    public Color Ground, Surface, SurfaceAlt, Hover, Border, Rule, Specular, Text, Muted;
    public Color Accent, Ok, Warn, Danger, Track;
    public Color SegInput, SegCache, SegCreate, SegOutput;

    public static readonly FlyoutPalette Dark = new FlyoutPalette
    {
        Ground = Color.FromArgb(10, 12, 17),
        Surface = Color.FromArgb(18, 22, 32),
        SurfaceAlt = Color.FromArgb(14, 17, 25),
        Hover = Color.FromArgb(30, 36, 50),
        Border = Color.FromArgb(34, 41, 56),
        Rule = Color.FromArgb(26, 32, 45),
        Specular = Color.FromArgb(16, 255, 255, 255),
        Text = Color.FromArgb(242, 245, 250),
        Muted = Color.FromArgb(154, 163, 181),
        Accent = Color.FromArgb(85, 155, 240),
        Ok = Color.FromArgb(52, 199, 133),
        Warn = Color.FromArgb(229, 174, 66),
        Danger = Color.FromArgb(238, 93, 114),
        Track = Color.FromArgb(30, 36, 50),
        SegInput = Color.FromArgb(85, 155, 240),
        SegCache = Color.FromArgb(111, 122, 146),
        SegCreate = Color.FromArgb(161, 132, 235),
        SegOutput = Color.FromArgb(52, 199, 133)
    };

    public static readonly FlyoutPalette Light = new FlyoutPalette
    {
        Ground = Color.FromArgb(241, 244, 249),
        Surface = Color.FromArgb(255, 255, 255),
        SurfaceAlt = Color.FromArgb(243, 246, 251),
        Hover = Color.FromArgb(230, 236, 246),
        Border = Color.FromArgb(213, 221, 233),
        Rule = Color.FromArgb(228, 234, 243),
        Specular = Color.FromArgb(220, 255, 255, 255),
        Text = Color.FromArgb(16, 22, 35),
        Muted = Color.FromArgb(75, 85, 104),
        Accent = Color.FromArgb(20, 92, 208),
        Ok = Color.FromArgb(16, 118, 69),
        Warn = Color.FromArgb(159, 93, 0),
        Danger = Color.FromArgb(196, 37, 55),
        Track = Color.FromArgb(224, 230, 240),
        SegInput = Color.FromArgb(20, 92, 208),
        SegCache = Color.FromArgb(100, 112, 135),
        SegCreate = Color.FromArgb(111, 66, 193),
        SegOutput = Color.FromArgb(16, 118, 69)
    };
}

internal sealed class FlyoutQuotaBucket
{
    public string Window;
    public double? Percent;
    public string ResetsAt;
}

internal sealed class FlyoutQuotaGroup
{
    public string Id;
    public string Label;
    public bool Active;
    public FlyoutQuotaBucket FiveHour;
    public FlyoutQuotaBucket Weekly;
}

internal sealed class FlyoutModel
{
    public string Status = "connecting";
    public string Title = "Connecting to Antigravity...";
    public string ModelName = "";
    public string Workspace = "";
    public string AccountEmail = null;
    public string MaskedEmail = null;
    public bool MaskDefault = true;
    public double? Percent = null;
    public long? Used = null;
    public long? Capacity = null;
    public long? RawCapacity = null;
    public bool CompactionCapped = false;
    public long? Remaining = null;
    public int? EstimatedTurnsLeft = null;
    public int WarningThreshold = 80;
    public string Source = "";
    public string MeasuredTime = "";
    public long Input = 0, CacheRead = 0, CacheCreate = 0, Output = 0;
    public long TotalInput = 0, TotalCacheRead = 0, TotalCacheCreate = 0, TotalOutput = 0, TotalCalls = 0;
    public double? TokPerSec = null;
    public long TodayTokens = 0, MonthTokens = 0;
    public string CheckedTime = "";
    public bool Relaunching = false;
    public List<FlyoutQuotaGroup> Pools = new List<FlyoutQuotaGroup>();
}

internal sealed class TrayFlyoutForm : Form
{
    private const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    private const int DWMWA_BORDER_COLOR = 34;
    private const int DWMWCP_ROUND = 2;
    private const int CS_DROPSHADOW = 0x00020000;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private readonly string _dashboardUrl;
    private readonly Action _onOpenInAntigravity;
    private readonly System.Windows.Forms.Timer _pollTimer;
    private readonly System.Windows.Forms.Timer _copyTimer;
    private readonly Icon _brandIcon;
    private readonly string _themeFile;

    private FlyoutModel _model = new FlyoutModel();
    private bool _darkTheme;
    private bool _pinned = false;
    private bool _copied = false;
    private long _lastHiddenAtMs = 0;
    private float _dpiScale = 1.0f;
    private bool? _emailRevealed = null;
    private bool _fetching = false;
    private string _hoveredId = null;

    private Rectangle _rcEmail, _rcPin, _rcTheme, _rcRefresh, _rcClose, _rcOpenAg, _rcSecondary;

    private readonly Font _fTitle = new Font("Segoe UI Semibold", 10.5f);
    private readonly Font _fSection = new Font("Segoe UI Semibold", 9.0f);
    private readonly Font _fHero = new Font("Segoe UI", 22f, FontStyle.Bold);
    private readonly Font _fMono = new Font("Consolas", 9.0f);
    private readonly Font _fBody = new Font("Segoe UI", 8.75f);
    private readonly Font _fBold = new Font("Segoe UI Semibold", 8.75f);
    private readonly Font _fSmall = new Font("Segoe UI", 8.0f);
    private readonly Font _fKpi = new Font("Segoe UI Semibold", 12.5f);

    public TrayFlyoutForm(string dashboardUrl, Action onOpenInAntigravity)
    {
        _dashboardUrl = dashboardUrl;
        _onOpenInAntigravity = onOpenInAntigravity;
        _themeFile = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Antigravity Monitor",
            "flyout-theme.txt"
        );
        _darkTheme = LoadInitialDarkTheme();
        try { _brandIcon = Icon.ExtractAssociatedIcon(Assembly.GetExecutingAssembly().Location); } catch { }

        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        DoubleBuffered = true;
        StartPosition = FormStartPosition.Manual;
        KeyPreview = true;
        Text = "Antigravity Monitor";
        ClientSize = new Size(388, 520);

        _pollTimer = new System.Windows.Forms.Timer { Interval = 1500 };
        _pollTimer.Tick += (s, e) => FetchSnapshotAsync();
        _copyTimer = new System.Windows.Forms.Timer { Interval = 1600 };
        _copyTimer.Tick += (s, e) => { _copyTimer.Stop(); _copied = false; Invalidate(); };

        Deactivate += (s, e) => { if (Visible && !_pinned) HideFlyout(); };
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape) { HideFlyout(); e.Handled = true; }
            else if (e.KeyCode == Keys.T) { ToggleTheme(); e.Handled = true; }
            else if (e.KeyCode == Keys.R) { TriggerRefresh(); e.Handled = true; }
            else if (e.KeyCode == Keys.P) { _pinned = !_pinned; Invalidate(); e.Handled = true; }
            else if (e.KeyCode == Keys.C) { CopySummary(); e.Handled = true; }
        };
        MouseMove += OnMouseMoveHit;
        MouseLeave += (s, e) => { if (_hoveredId != null) { _hoveredId = null; Cursor = Cursors.Default; Invalidate(); } };
        MouseClick += OnMouseClickHit;
    }

    private void UpdateDpiScale()
    {
        try
        {
            using (Graphics g = CreateGraphics())
            {
                _dpiScale = Math.Max(1.0f, g.DpiX / 96.0f);
            }
        }
        catch { _dpiScale = 1.0f; }
    }

    private int S(int px)
    {
        return (int)Math.Round(px * _dpiScale);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams cp = base.CreateParams;
            cp.ClassStyle |= CS_DROPSHADOW;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        UpdateDpiScale();
        ApplyDwmChrome();
    }

    private void ApplyDwmChrome()
    {
        try
        {
            int corner = DWMWCP_ROUND;
            DwmSetWindowAttribute(Handle, DWMWA_WINDOW_CORNER_PREFERENCE, ref corner, sizeof(int));
            Color border = Palette.Border;
            int colorRef = border.R | (border.G << 8) | (border.B << 16);
            DwmSetWindowAttribute(Handle, DWMWA_BORDER_COLOR, ref colorRef, sizeof(int));
        }
        catch { }
    }

    private FlyoutPalette Palette { get { return _darkTheme ? FlyoutPalette.Dark : FlyoutPalette.Light; } }

    private static bool ShouldSuppressReopen(long hiddenAtMs, long nowMs)
    {
        return hiddenAtMs > 0 && nowMs >= hiddenAtMs && (nowMs - hiddenAtMs) < 250;
    }

    public void ToggleFlyout()
    {
        if (Visible) { HideFlyout(); return; }
        long nowMs = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;
        if (ShouldSuppressReopen(_lastHiddenAtMs, nowMs)) return;
        ShowFlyout();
    }

    public void ShowFlyout()
    {
        UpdateDpiScale();
        PositionBottomRight();
        Show();
        Activate();
        BringToFront();
        _pollTimer.Start();
        FetchSnapshotAsync();
    }

    public void HideFlyout()
    {
        _lastHiddenAtMs = DateTime.UtcNow.Ticks / TimeSpan.TicksPerMillisecond;
        _pollTimer.Stop();
        Hide();
    }

    private int DesiredHeight()
    {
        int poolCount = Math.Min(3, _model.Pools.Count);
        int quotaH = poolCount == 0 ? 70 : 38 + poolCount * 46;
        return S(52 + 10 + 162 + 10 + quotaH + 10 + 68 + 38);
    }

    private void PositionBottomRight()
    {
        Rectangle area = Screen.PrimaryScreen.WorkingArea;
        int w = S(396);
        int h = Math.Min(DesiredHeight(), area.Height - S(24));
        ClientSize = new Size(w, h);
        Location = new Point(area.Right - w - S(12), area.Bottom - h - S(12));
    }

    private bool LoadInitialDarkTheme()
    {
        try
        {
            if (File.Exists(_themeFile))
            {
                string saved = File.ReadAllText(_themeFile).Trim().ToLowerInvariant();
                if (saved == "light") return false;
                if (saved == "dark") return true;
            }
        }
        catch { }
        try
        {
            object val = Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme",
                0
            );
            if (val is int && (int)val == 1) return false;
        }
        catch { }
        return true;
    }

    private void ToggleTheme()
    {
        _darkTheme = !_darkTheme;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_themeFile));
            File.WriteAllText(_themeFile, _darkTheme ? "dark" : "light");
        }
        catch { }
        ApplyDwmChrome();
        Invalidate();
    }

    private void SendCommandAsync(string type)
    {
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(_dashboardUrl + "/api/command");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Timeout = 1500;
                req.ReadWriteTimeout = 1500;
                byte[] body = System.Text.Encoding.UTF8.GetBytes("{\"type\":\"" + type + "\"}");
                req.ContentLength = body.Length;
                using (var stream = req.GetRequestStream())
                {
                    stream.Write(body, 0, body.Length);
                }
                using (req.GetResponse()) { }
            }
            catch { }
            FetchSnapshotAsync();
        });
    }

    private void TriggerRefresh()
    {
        SendCommandAsync("refresh");
    }

    private void FetchSnapshotAsync()
    {
        if (_fetching || IsDisposed) return;
        _fetching = true;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                var req = (HttpWebRequest)WebRequest.Create(_dashboardUrl + "/api/snapshot");
                req.Timeout = 1500;
                req.ReadWriteTimeout = 1500;
                using (var resp = (HttpWebResponse)req.GetResponse())
                using (var reader = new StreamReader(resp.GetResponseStream()))
                {
                    string json = reader.ReadToEnd();
                    FlyoutModel parsed = ParseSnapshot(json);
                    if (!IsDisposed && IsHandleCreated)
                    {
                        BeginInvoke((Action)(() =>
                        {
                            int prevH = ClientSize.Height;
                            _model = parsed;
                            if (Visible && DesiredHeight() != prevH)
                            {
                                PositionBottomRight();
                            }
                            Invalidate();
                        }));
                    }
                }
            }
            catch
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke((Action)(() =>
                    {
                        _model.Status = "disconnected";
                        _model.Title = "Companion offline";
                        Invalidate();
                    }));
                }
            }
            finally { _fetching = false; }
        });
    }

    private void CopySummary()
    {
        var parts = new List<string>();
        if (!string.IsNullOrEmpty(_model.Title)) parts.Add(_model.Title);
        if (_model.Percent.HasValue)
        {
            string vol = _model.Used.HasValue
                ? " (" + FormatTokens(_model.Used.Value) + (_model.Capacity.HasValue ? "/" + FormatTokens(_model.Capacity.Value) : "") + ")"
                : "";
            parts.Add(FormatPercent(_model.Percent.Value) + vol);
        }
        if (_model.EstimatedTurnsLeft.HasValue)
        {
            parts.Add(_model.EstimatedTurnsLeft.Value >= 999
                ? "~999+ turns left"
                : "~" + _model.EstimatedTurnsLeft.Value + (_model.EstimatedTurnsLeft.Value == 1 ? " turn left" : " turns left"));
        }
        if (!string.IsNullOrEmpty(_model.ModelName)) parts.Add(_model.ModelName);
        if (parts.Count == 0) return;
        try
        {
            Clipboard.SetText(string.Join(" \u00B7 ", parts.ToArray()));
            _copied = true;
            _copyTimer.Stop();
            _copyTimer.Start();
            Invalidate();
        }
        catch { }
    }

    private string HitTest(Point pt)
    {
        if (_rcClose.Contains(pt)) return "close";
        if (_rcRefresh.Contains(pt)) return "refresh";
        if (_rcTheme.Contains(pt)) return "theme";
        if (_rcPin.Contains(pt)) return "pin";
        if (!string.IsNullOrEmpty(_model.AccountEmail) && _rcEmail.Contains(pt)) return "email";
        if (_rcOpenAg.Contains(pt)) return "openAg";
        if (_rcSecondary.Contains(pt)) return "secondary";
        return null;
    }

    private void OnMouseMoveHit(object sender, MouseEventArgs e)
    {
        string hit = HitTest(e.Location);
        if (hit != _hoveredId)
        {
            _hoveredId = hit;
            Cursor = hit != null ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    private void OnMouseClickHit(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        string hit = HitTest(e.Location);
        if (hit == "close") HideFlyout();
        else if (hit == "pin") { _pinned = !_pinned; Invalidate(); }
        else if (hit == "theme") ToggleTheme();
        else if (hit == "refresh") TriggerRefresh();
        else if (hit == "email")
        {
            bool cur = _emailRevealed.HasValue ? _emailRevealed.Value : !_model.MaskDefault;
            _emailRevealed = !cur;
            Invalidate();
        }
        else if (hit == "openAg")
        {
            if (_model.Status == "unauthorized")
            {
                if (!_model.Relaunching)
                {
                    _model.Relaunching = true;
                    Invalidate();
                    SendCommandAsync("relaunchApp");
                }
            }
            else
            {
                HideFlyout();
                if (_onOpenInAntigravity != null) _onOpenInAntigravity();
            }
        }
        else if (hit == "secondary")
        {
            if (_model.Status == "unauthorized") SendCommandAsync("relaunchIde");
            else CopySummary();
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        FlyoutPalette p = Palette;
        int W = ClientSize.Width;
        int H = ClientSize.Height;

        using (var bg = new SolidBrush(p.Ground)) g.FillRectangle(bg, 0, 0, W, H);

        // 1. Unified Header Bar
        int headerH = S(52);
        using (var sb = new SolidBrush(p.Surface)) g.FillRectangle(sb, 0, 0, W, headerH);
        using (var pen = new Pen(p.Border)) g.DrawLine(pen, 0, headerH, W, headerH);

        if (_brandIcon != null)
        {
            try { g.DrawIcon(_brandIcon, new Rectangle(S(14), S(15), S(22), S(22))); } catch { }
        }
        DrawText(g, "Antigravity Monitor", _fTitle, p.Text, new Rectangle(S(44), S(9), S(152), S(19)), StringAlignment.Near);

        string emailText = !string.IsNullOrEmpty(_model.AccountEmail)
            ? ((_emailRevealed.HasValue ? _emailRevealed.Value : !_model.MaskDefault) ? _model.AccountEmail : _model.MaskedEmail)
            : "Local telemetry";
        _rcEmail = new Rectangle(S(44), S(28), S(154), S(18));
        Color emailColor = _hoveredId == "email" ? p.Accent : p.Muted;
        DrawText(g, emailText, _fSmall, emailColor, _rcEmail, StringAlignment.Near);

        // Header icon buttons (right-aligned: Pin, Theme, Refresh, Close)
        int btnY = S(13), btnS = S(26), gap = S(5);
        _rcClose = new Rectangle(W - S(12) - btnS, btnY, btnS, btnS);
        _rcRefresh = new Rectangle(_rcClose.X - gap - btnS, btnY, btnS, btnS);
        _rcTheme = new Rectangle(_rcRefresh.X - gap - btnS, btnY, btnS, btnS);
        _rcPin = new Rectangle(_rcTheme.X - gap - btnS, btnY, btnS, btnS);
        DrawIconButton(g, _rcPin, "pin", p);
        DrawIconButton(g, _rcTheme, "theme", p);
        DrawIconButton(g, _rcRefresh, "refresh", p);
        DrawIconButton(g, _rcClose, "close", p);

        // Status pill left of pin button
        string statusText = _model.Status == "ok" ? "Live"
            : _model.Status == "unauthorized" ? "Auth"
            : _model.Status == "disconnected" ? "Standby" : "Sync";
        Color statusColor = _model.Status == "ok" ? p.Ok
            : _model.Status == "unauthorized" ? p.Danger : p.Muted;
        Rectangle rcStatus = new Rectangle(_rcPin.X - S(58), S(16), S(52), S(20));
        DrawBadge(g, rcStatus, statusText, statusColor, p);

        int y = headerH + S(10);
        int pad = S(12);
        int cardW = W - pad * 2;

        // 2. Context Window Card
        int ctxH = S(162);
        Rectangle rcCtx = new Rectangle(pad, y, cardW, ctxH);
        DrawCard(g, rcCtx, p, true);
        DrawText(g, "Context window", _fSection, p.Text, new Rectangle(rcCtx.X + S(12), rcCtx.Y + S(10), S(120), S(18)), StringAlignment.Near);
        DrawText(g, _model.Title, _fSmall, p.Muted, new Rectangle(rcCtx.X + S(132), rcCtx.Y + S(11), cardW - S(144), S(16)), StringAlignment.Far);

        string pctText = _model.Percent.HasValue ? FormatPercent(_model.Percent.Value) : "—";
        Color bandColor = !_model.Percent.HasValue ? p.Text
            : _model.Percent.Value >= 95 ? p.Danger
            : _model.Percent.Value >= _model.WarningThreshold ? p.Warn : p.Text;
        DrawText(g, pctText, _fHero, bandColor, new Rectangle(rcCtx.X + S(10), rcCtx.Y + S(31), S(124), S(36)), StringAlignment.Near);

        string volText = _model.Used.HasValue
            ? FormatTokens(_model.Used.Value) + (_model.Capacity.HasValue
                ? " / " + FormatTokens(_model.Capacity.Value) + (_model.CompactionCapped ? " cap" : "")
                : " tok")
            : (_model.Status == "unauthorized"
                ? (_model.Relaunching ? "Relaunching Antigravity…" : "Click Relaunch Antigravity below")
                : "Waiting for reading");
        DrawText(g, volText, _fMono, p.Muted, new Rectangle(rcCtx.X + S(128), rcCtx.Y + S(44), cardW - S(208), S(20)), StringAlignment.Near);

        if (!string.IsNullOrEmpty(_model.Source))
        {
            Color srcColor = _model.Source == "measured" ? p.Ok : p.Warn;
            DrawBadge(g, new Rectangle(rcCtx.Right - S(78), rcCtx.Y + S(40), S(66), S(20)),
                _model.Source == "measured" ? "Measured" : "Estimated", srcColor, p);
        }

        // Progress ruler
        Rectangle rcBar = new Rectangle(rcCtx.X + S(12), rcCtx.Y + S(74), cardW - S(24), S(7));
        Color fillColor = !_model.Percent.HasValue ? p.Accent
            : _model.Percent.Value >= 95 ? p.Danger
            : _model.Percent.Value >= _model.WarningThreshold ? p.Warn : p.Accent;
        DrawProgressBar(g, rcBar, _model.Percent ?? 0, fillColor, p, _model.WarningThreshold);

        string turnsSuffix = _model.EstimatedTurnsLeft.HasValue
            ? (_model.EstimatedTurnsLeft.Value >= 999
                ? " \u00B7 ~999+ turns"
                : " \u00B7 ~" + _model.EstimatedTurnsLeft.Value + (_model.EstimatedTurnsLeft.Value == 1 ? " turn" : " turns"))
            : "";
        string remText = _model.Remaining.HasValue
            ? FormatTokens(_model.Remaining.Value) + " left" + turnsSuffix
            : "Capacity unknown";
        long turnPrompt = _model.Input + _model.CacheRead + _model.CacheCreate;
        string turnCache = turnPrompt > 0 ? "Cache " + FormatRatio(_model.CacheRead, turnPrompt) : "";
        DrawText(g, remText, _fSmall, p.Text, new Rectangle(rcCtx.X + S(12), rcCtx.Y + S(87), S(210), S(16)), StringAlignment.Near);
        DrawText(g, turnCache, _fSmall, p.Muted, new Rectangle(rcCtx.X + S(224), rcCtx.Y + S(87), cardW - S(236), S(16)), StringAlignment.Far);

        // Mini 4-segment token breakdown bar
        DrawBreakdownBar(g, new Rectangle(rcCtx.X + S(12), rcCtx.Y + S(109), cardW - S(24), S(5)), p);

        using (var pen = new Pen(p.Rule)) g.DrawLine(pen, rcCtx.X + S(12), rcCtx.Y + S(125), rcCtx.Right - S(12), rcCtx.Y + S(125));
        string attrText = (!string.IsNullOrEmpty(_model.ModelName) ? _model.ModelName : "No model") +
            (!string.IsNullOrEmpty(_model.Workspace) ? "  \u00B7  " + _model.Workspace : "");
        DrawText(g, attrText, _fSmall, p.Muted, new Rectangle(rcCtx.X + S(12), rcCtx.Y + S(133), cardW - S(24), S(18)), StringAlignment.Near);

        y += ctxH + S(10);

        // 3. Quota Pools Card
        int poolCount = Math.Min(3, _model.Pools.Count);
        int quotaH = S(poolCount == 0 ? 70 : 38 + poolCount * 46);
        Rectangle rcQuota = new Rectangle(pad, y, cardW, quotaH);
        DrawCard(g, rcQuota, p);
        DrawText(g, "Quota pools", _fSection, p.Text, new Rectangle(rcQuota.X + S(12), rcQuota.Y + S(10), S(110), S(18)), StringAlignment.Near);
        DrawText(g, _model.ModelName, _fSmall, p.Muted, new Rectangle(rcQuota.X + S(120), rcQuota.Y + S(11), cardW - S(132), S(16)), StringAlignment.Far);

        if (poolCount == 0)
        {
            DrawText(g, "Quota buckets appear once a backend connects.", _fSmall, p.Muted, new Rectangle(rcQuota.X + S(12), rcQuota.Y + S(38), cardW - S(24), S(18)), StringAlignment.Near);
        }
        else
        {
            int py = rcQuota.Y + S(34);
            for (int i = 0; i < poolCount; i++)
            {
                FlyoutQuotaGroup grp = _model.Pools[i];
                if (i > 0) using (var pen = new Pen(p.Rule)) g.DrawLine(pen, rcQuota.X + S(12), py - S(4), rcQuota.Right - S(12), py - S(4));
                if (grp.Active)
                {
                    using (var ab = new SolidBrush(p.Accent)) g.FillRectangle(ab, rcQuota.X + 1, py + 1, S(3), S(34));
                }
                DrawText(g, grp.Label, _fBold, p.Text, new Rectangle(rcQuota.X + S(12), py, cardW - S(80), S(16)), StringAlignment.Near);
                if (grp.Active) DrawBadge(g, new Rectangle(rcQuota.Right - S(58), py - 1, S(46), S(17)), "Active", p.Accent, p);

                int halfW = (cardW - S(36)) / 2;
                DrawQuotaBucket(g, new Rectangle(rcQuota.X + S(12), py + S(19), halfW, S(20)), "5h", grp.FiveHour, p);
                DrawQuotaBucket(g, new Rectangle(rcQuota.X + S(24) + halfW, py + S(19), halfW, S(20)), "Week", grp.Weekly, p);
                py += S(46);
            }
        }

        y += quotaH + S(10);

        // 4. 3-Column KPI Strip
        int kpiH = S(68);
        Rectangle rcKpi = new Rectangle(pad, y, cardW, kpiH);
        DrawCard(g, rcKpi, p);
        int colW = cardW / 3;

        string speedVal = _model.TokPerSec.HasValue && _model.TokPerSec.Value > 0
            ? (_model.TokPerSec.Value >= 10 ? Math.Round(_model.TokPerSec.Value).ToString("N0", CultureInfo.InvariantCulture) : _model.TokPerSec.Value.ToString("0.#", CultureInfo.InvariantCulture)) + " tok/s"
            : "—";
        string speedSub = _model.Output > 0 ? FormatTokens(_model.Output) + " out" : "Waiting";

        long sessPrompt = _model.TotalInput + _model.TotalCacheRead + _model.TotalCacheCreate;
        string cacheVal = sessPrompt > 0 ? FormatRatio(_model.TotalCacheRead, sessPrompt)
            : (turnPrompt > 0 ? FormatRatio(_model.CacheRead, turnPrompt) : "—");
        string cacheSub = _model.TotalCalls > 0 ? _model.TotalCalls + " calls" : "Session";

        string todayVal = FormatTokens(_model.TodayTokens);
        string todaySub = FormatTokens(_model.MonthTokens) + " mo";

        DrawKpiCol(g, new Rectangle(rcKpi.X, rcKpi.Y, colW, kpiH), "Output speed", speedVal, speedSub, p);
        using (var pen = new Pen(p.Rule))
        {
            g.DrawLine(pen, rcKpi.X + colW, rcKpi.Y + S(10), rcKpi.X + colW, rcKpi.Bottom - S(10));
            g.DrawLine(pen, rcKpi.X + colW * 2, rcKpi.Y + S(10), rcKpi.X + colW * 2, rcKpi.Bottom - S(10));
        }
        DrawKpiCol(g, new Rectangle(rcKpi.X + colW, rcKpi.Y, colW, kpiH), "Cache hit", cacheVal, cacheSub, p);
        DrawKpiCol(g, new Rectangle(rcKpi.X + colW * 2, rcKpi.Y, cardW - colW * 2, kpiH), "Observed today", todayVal, todaySub, p);

        // 5. Footer Strip
        int footY = H - S(30);
        bool needsAuth = _model.Status == "unauthorized";
        bool relaunching = needsAuth && _model.Relaunching;
        int primaryW = S(needsAuth ? 132 : 114);
        _rcOpenAg = new Rectangle(pad, footY - S(2), primaryW, S(22));
        if (_hoveredId == "openAg" && !relaunching)
        {
            using (GraphicsPath hp = RoundedRect(new Rectangle(_rcOpenAg.X - S(4), _rcOpenAg.Y, _rcOpenAg.Width + S(4), _rcOpenAg.Height), S(5)))
            using (var hb = new SolidBrush(p.Hover)) g.FillPath(hb, hp);
        }
        string footLabel = relaunching ? "Relaunching…" : (needsAuth ? "Relaunch Antigravity" : "Antigravity Panel");
        Color footColor = relaunching ? p.Muted : (_hoveredId == "openAg" ? p.Text : (needsAuth ? p.Warn : p.Accent));
        DrawText(g, footLabel, _fBold, footColor, _rcOpenAg, StringAlignment.Near);

        int sepX = pad + primaryW;
        DrawText(g, "\u00B7", _fSmall, p.Muted, new Rectangle(sepX, footY, S(12), S(18)), StringAlignment.Center);

        int secW = S(needsAuth ? 86 : 64);
        _rcSecondary = new Rectangle(sepX + S(12), footY - S(2), secW, S(22));
        if (_hoveredId == "secondary")
        {
            using (GraphicsPath hp = RoundedRect(new Rectangle(_rcSecondary.X - S(4), _rcSecondary.Y, _rcSecondary.Width + S(4), _rcSecondary.Height), S(5)))
            using (var hb = new SolidBrush(p.Hover)) g.FillPath(hb, hp);
        }
        string secLabel = needsAuth ? "Relaunch IDE" : (_copied ? "Copied!" : "Copy");
        Color secColor = _copied ? p.Ok : (_hoveredId == "secondary" ? p.Text : (needsAuth ? p.Accent : p.Muted));
        DrawText(g, secLabel, _fBold, secColor, _rcSecondary, StringAlignment.Near);

        string checkedLabel = !string.IsNullOrEmpty(_model.CheckedTime) ? "Updated " + _model.CheckedTime : "Local \u00B7 127.0.0.1";
        DrawText(g, checkedLabel, _fSmall, p.Muted, new Rectangle(W - pad - S(124), footY, S(124), S(18)), StringAlignment.Far);

        // Outer crisp 1px border
        using (var pen = new Pen(p.Border)) g.DrawRectangle(pen, 0, 0, W - 1, H - 1);
    }

    private void DrawCard(Graphics g, Rectangle rect, FlyoutPalette p, bool heroGlow = false)
    {
        int r = S(9);
        using (GraphicsPath path = RoundedRect(rect, r))
        {
            using (var fill = new SolidBrush(p.Surface)) g.FillPath(fill, path);
            if (heroGlow && rect.Height > 4)
            {
                GraphicsState saved = g.Save();
                g.SetClip(path);
                Rectangle glowRect = new Rectangle(rect.X, rect.Y, rect.Width, Math.Max(S(36), rect.Height / 2));
                using (var gb = new LinearGradientBrush(
                    glowRect,
                    Color.FromArgb(_darkTheme ? 16 : 10, p.Accent),
                    Color.FromArgb(0, p.Accent),
                    LinearGradientMode.Vertical))
                {
                    g.FillRectangle(gb, glowRect);
                }
                g.Restore(saved);
            }
            using (var pen = new Pen(p.Border)) g.DrawPath(pen, path);
        }
        using (var spec = new Pen(p.Specular))
        {
            g.DrawLine(spec, rect.X + r, rect.Y + 1, rect.Right - r, rect.Y + 1);
        }
    }

    private void DrawBreakdownBar(Graphics g, Rectangle rect, FlyoutPalette p)
    {
        long total = _model.Input + _model.CacheRead + _model.CacheCreate + _model.Output;
        using (GraphicsPath track = RoundedRect(rect, S(2)))
        {
            using (var tb = new SolidBrush(p.Track)) g.FillPath(tb, track);
            if (total <= 0) return;

            GraphicsState saved = g.Save();
            g.SetClip(track);
            long[] vals = { _model.Input, _model.CacheRead, _model.CacheCreate, _model.Output };
            Color[] cols = { p.SegInput, p.SegCache, p.SegCreate, p.SegOutput };
            int x = rect.X;
            int right = rect.Right;
            for (int i = 0; i < vals.Length; i++)
            {
                if (vals[i] <= 0 || x >= right) continue;
                int w = (int)Math.Round(rect.Width * (vals[i] / (double)total));
                if (w < 2) w = 2;
                if (x + w > right) w = right - x;
                using (var b = new SolidBrush(cols[i])) g.FillRectangle(b, x, rect.Y, w, rect.Height);
                x += w + 1;
            }
            g.Restore(saved);
        }
    }

    private void DrawIconButton(Graphics g, Rectangle rect, string id, FlyoutPalette p)
    {
        bool hot = _hoveredId == id;
        bool activePin = id == "pin" && _pinned;
        using (GraphicsPath path = RoundedRect(rect, S(6)))
        {
            Color fillCol = activePin ? Color.FromArgb(_darkTheme ? 40 : 28, p.Accent) : (hot ? p.Hover : p.SurfaceAlt);
            Color borderCol = activePin ? p.Accent : p.Border;
            using (var fill = new SolidBrush(fillCol)) g.FillPath(fill, path);
            using (var pen = new Pen(borderCol)) g.DrawPath(pen, path);
        }
        Color glyphColor = activePin ? p.Accent : (hot ? p.Text : p.Muted);
        using (var pen = new Pen(glyphColor, 1.5f * _dpiScale))
        {
            pen.StartCap = LineCap.Round;
            pen.EndCap = LineCap.Round;
            int cx = rect.X + rect.Width / 2;
            int cy = rect.Y + rect.Height / 2;
            int d = S(4);
            if (id == "pin")
            {
                g.DrawLine(pen, cx - d + 1, cy - d + 1, cx + d - 1, cy - d + 1);
                g.DrawLine(pen, cx, cy - d + 1, cx, cy + d);
                g.DrawLine(pen, cx - d + 1, cy, cx + d - 1, cy);
            }
            else if (id == "close")
            {
                g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d);
                g.DrawLine(pen, cx + d, cy - d, cx - d, cy + d);
            }
            else if (id == "refresh")
            {
                int r5 = S(5);
                g.DrawArc(pen, cx - r5, cy - r5, r5 * 2, r5 * 2, 35, 290);
                g.DrawLine(pen, cx + S(3), cy - r5, cx + r5, cy - S(2));
                g.DrawLine(pen, cx + r5, cy - S(2), cx + S(2), cy - S(2));
            }
            else if (id == "theme")
            {
                if (_darkTheme)
                {
                    int r3 = S(3), r5 = S(5), r6 = S(6);
                    g.DrawEllipse(pen, cx - r3, cy - r3, r3 * 2, r3 * 2);
                    g.DrawLine(pen, cx, cy - r6, cx, cy - r5);
                    g.DrawLine(pen, cx, cy + r5, cx, cy + r6);
                    g.DrawLine(pen, cx - r6, cy, cx - r5, cy);
                    g.DrawLine(pen, cx + r5, cy, cx + r6, cy);
                }
                else
                {
                    int r5 = S(5);
                    g.DrawArc(pen, cx - r5, cy - r5, r5 * 2, r5 * 2, 45, 250);
                    g.DrawArc(pen, cx - S(2), cy - r5, S(8), S(8), 95, 160);
                }
            }
        }
    }

    private void DrawBadge(Graphics g, Rectangle rect, string text, Color tone, FlyoutPalette p)
    {
        using (GraphicsPath path = RoundedRect(rect, S(4)))
        {
            using (var fill = new SolidBrush(Color.FromArgb(_darkTheme ? 34 : 24, tone))) g.FillPath(fill, path);
            using (var pen = new Pen(Color.FromArgb(_darkTheme ? 90 : 75, tone))) g.DrawPath(pen, path);
        }
        DrawText(g, text, _fSmall, tone, rect, StringAlignment.Center);
    }

    private void DrawProgressBar(Graphics g, Rectangle rect, double percent, Color fillColor, FlyoutPalette p, int warnMark)
    {
        double clamped = Math.Max(0, Math.Min(100, percent));
        int rad = Math.Max(2, rect.Height / 2);
        using (GraphicsPath track = RoundedRect(rect, rad))
        using (var tb = new SolidBrush(p.Track)) g.FillPath(tb, track);

        int fillW = (int)Math.Round(rect.Width * (clamped / 100.0));
        if (fillW > 2)
        {
            Rectangle fillRect = new Rectangle(rect.X, rect.Y, fillW, rect.Height);
            using (GraphicsPath fp = RoundedRect(fillRect, Math.Min(rad, fillW / 2)))
            using (var fb = new SolidBrush(fillColor)) g.FillPath(fb, fp);
        }
        if (warnMark > 0 && warnMark < 100)
        {
            int wx = rect.X + (int)Math.Round(rect.Width * (warnMark / 100.0));
            using (var wp = new Pen(p.Warn)) g.DrawLine(wp, wx, rect.Y, wx, rect.Bottom);
        }
    }

    private void DrawQuotaBucket(Graphics g, Rectangle rect, string label, FlyoutQuotaBucket bucket, FlyoutPalette p)
    {
        if (bucket == null || !bucket.Percent.HasValue)
        {
            DrawText(g, label + " —", _fSmall, p.Muted, rect, StringAlignment.Near);
            return;
        }
        string reset = FormatCountdown(bucket.ResetsAt);
        string right = (!string.IsNullOrEmpty(reset) ? reset + "  " : "") + FormatPercent(bucket.Percent.Value);
        DrawText(g, label, _fSmall, p.Muted, new Rectangle(rect.X, rect.Y, S(40), S(13)), StringAlignment.Near);
        DrawText(g, right, _fSmall, p.Text, new Rectangle(rect.X + S(32), rect.Y, rect.Width - S(32), S(13)), StringAlignment.Far);
        Color barTone = bucket.Percent.Value <= 10 ? p.Danger : bucket.Percent.Value <= 20 ? p.Warn : p.Accent;
        DrawProgressBar(g, new Rectangle(rect.X, rect.Y + S(15), rect.Width, S(4)), bucket.Percent.Value, barTone, p, 0);
    }

    private void DrawKpiCol(Graphics g, Rectangle rect, string label, string value, string sub, FlyoutPalette p)
    {
        DrawText(g, label, _fSmall, p.Muted, new Rectangle(rect.X + S(10), rect.Y + S(8), rect.Width - S(14), S(15)), StringAlignment.Near);
        DrawText(g, value, _fKpi, p.Text, new Rectangle(rect.X + S(10), rect.Y + S(23), rect.Width - S(14), S(23)), StringAlignment.Near);
        DrawText(g, sub, _fSmall, p.Muted, new Rectangle(rect.X + S(10), rect.Y + S(47), rect.Width - S(14), S(15)), StringAlignment.Near);
    }

    private static void DrawText(Graphics g, string text, Font font, Color color, Rectangle rect, StringAlignment align)
    {
        using (var brush = new SolidBrush(color))
        using (var sf = new StringFormat { Alignment = align, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
        {
            g.DrawString(text ?? "", font, brush, rect, sf);
        }
    }

    private static GraphicsPath RoundedRect(Rectangle r, int radius)
    {
        int d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(r.X, r.Y, d, d, 180, 90);
        path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private static FlyoutModel ParseSnapshot(string json)
    {
        var m = new FlyoutModel();
        var ser = new JavaScriptSerializer { MaxJsonLength = 16 * 1024 * 1024 };
        var root = ser.DeserializeObject(json) as Dictionary<string, object>;
        var snap = root != null && root.ContainsKey("snapshot") ? root["snapshot"] as Dictionary<string, object> : null;
        if (snap == null) return m;

        m.Status = Str(snap, "status") ?? "connecting";
        var badge = Dict(snap, "badge");
        m.Relaunching = badge != null && Bool(badge, "relaunching") == true;
        var prefs = Dict(snap, "prefs");
        m.WarningThreshold = (int)(Num(prefs, "warningThreshold") ?? 80);
        m.MaskDefault = Bool(prefs, "maskPersonalInfo") ?? true;

        var account = Dict(snap, "account");
        m.AccountEmail = Str(account, "email");
        if (!string.IsNullOrEmpty(m.AccountEmail)) m.MaskedEmail = MaskEmail(m.AccountEmail);

        var conv = Dict(snap, "conversation");
        if (conv != null)
        {
            m.Title = Str(conv, "title") ?? "Active thread";
            m.ModelName = Str(conv, "modelName") ?? Str(snap, "composerModelName") ?? "";
            m.Workspace = Str(conv, "workspace") ?? "";
            var usage = Dict(conv, "usage");
            if (usage != null)
            {
                m.Percent = Num(usage, "percent");
                m.Used = Int64(usage, "used");
                m.Capacity = Int64(usage, "capacity");
                m.RawCapacity = Int64(usage, "rawCapacity");
                m.CompactionCapped = Bool(usage, "compactionCapped") == true;
                m.Remaining = Int64(usage, "remaining");
                long? turns = Int64(usage, "estimatedTurnsLeft");
                m.EstimatedTurnsLeft = turns.HasValue ? (int?)Math.Max(0, Math.Min(999, turns.Value)) : null;
                m.Source = Str(usage, "source") ?? "";
                m.Input = Int64(usage, "input") ?? 0;
                m.CacheRead = Int64(usage, "cacheRead") ?? 0;
                m.CacheCreate = Int64(usage, "cacheCreate") ?? 0;
                m.Output = Int64(usage, "output") ?? 0;
                m.TokPerSec = Num(usage, "tokPerSec");
            }
            var totals = Dict(conv, "totals");
            if (totals != null)
            {
                m.TotalInput = Int64(totals, "input") ?? 0;
                m.TotalCacheRead = Int64(totals, "cacheRead") ?? 0;
                m.TotalCacheCreate = Int64(totals, "cacheCreate") ?? 0;
                m.TotalOutput = Int64(totals, "output") ?? 0;
                m.TotalCalls = Int64(totals, "calls") ?? 0;
            }
        }
        else
        {
            m.Title = m.Status == "unauthorized" ? "Authorization needed"
                : m.Status == "disconnected" ? "Waiting for Antigravity" : "No active conversation";
        }

        var uSummary = Dict(snap, "usage");
        if (uSummary != null)
        {
            m.TodayTokens = Int64(uSummary, "todayTokens") ?? 0;
            m.MonthTokens = Int64(uSummary, "monthTokens") ?? 0;
        }

        string activeGroupId = Str(snap, "activeQuotaGroupId");
        var quota = Dict(snap, "quota");
        if (quota != null)
        {
            long? obs = Int64(quota, "observedAt");
            if (obs.HasValue && obs.Value > 0)
            {
                DateTime dt = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMilliseconds(obs.Value).ToLocalTime();
                m.CheckedTime = dt.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
            }
            var groups = quota.ContainsKey("groups") ? quota["groups"] as object[] : null;
            if (groups != null)
            {
                foreach (object gObj in groups)
                {
                    var gd = gObj as Dictionary<string, object>;
                    if (gd == null) continue;
                    var fg = new FlyoutQuotaGroup
                    {
                        Id = Str(gd, "id") ?? "",
                        Label = Str(gd, "label") ?? "Quota pool",
                        Active = !string.IsNullOrEmpty(activeGroupId) && activeGroupId == Str(gd, "id")
                    };
                    var buckets = gd.ContainsKey("buckets") ? gd["buckets"] as object[] : null;
                    if (buckets != null)
                    {
                        foreach (object bObj in buckets)
                        {
                            var bd = bObj as Dictionary<string, object>;
                            if (bd == null || Bool(bd, "enabled") == false) continue;
                            string win = Str(bd, "window");
                            var fb = new FlyoutQuotaBucket { Window = win, Percent = Num(bd, "percent"), ResetsAt = Str(bd, "resetsAt") };
                            if (win == "5h") fg.FiveHour = fb;
                            else if (win == "weekly") fg.Weekly = fb;
                        }
                    }
                    m.Pools.Add(fg);
                }
                m.Pools.Sort((a, b) => b.Active.CompareTo(a.Active));
            }
        }
        return m;
    }

    private static Dictionary<string, object> Dict(Dictionary<string, object> d, string k)
    {
        return d != null && d.ContainsKey(k) ? d[k] as Dictionary<string, object> : null;
    }

    private static string Str(Dictionary<string, object> d, string k)
    {
        return d != null && d.ContainsKey(k) && d[k] != null ? Convert.ToString(d[k], CultureInfo.InvariantCulture) : null;
    }

    private static bool? Bool(Dictionary<string, object> d, string k)
    {
        if (d == null || !d.ContainsKey(k) || d[k] == null) return null;
        if (d[k] is bool) return (bool)d[k];
        return null;
    }

    private static double? Num(Dictionary<string, object> d, string k)
    {
        if (d == null || !d.ContainsKey(k) || d[k] == null) return null;
        try { return Convert.ToDouble(d[k], CultureInfo.InvariantCulture); } catch { return null; }
    }

    private static long? Int64(Dictionary<string, object> d, string k)
    {
        double? n = Num(d, k);
        return n.HasValue ? (long?)Math.Round(n.Value) : null;
    }

    private static string MaskEmail(string email)
    {
        int at = email.IndexOf('@');
        if (at <= 0) return "•••";
        string local = email.Substring(0, at);
        string visible = local.Length <= 2 ? local.Substring(0, 1) : local.Substring(0, 2);
        return visible + "•••" + email.Substring(at);
    }

    private static string FormatPercent(double v)
    {
        double r = Math.Round(v * 10.0) / 10.0;
        if (r >= 100.0) return "100%";
        return r.ToString("0.#", CultureInfo.InvariantCulture) + "%";
    }

    private static string FormatRatio(long num, long denom)
    {
        if (denom <= 0) return "—";
        if (num >= denom) return "100%";
        double pct = (num * 100.0) / denom;
        if (num > 0 && pct < 0.05) return "<0.1%";
        return FormatPercent(Math.Min(99.9, pct));
    }

    private static string FormatTokens(long v)
    {
        long a = Math.Abs(v);
        if (a < 1000) return v.ToString(CultureInfo.InvariantCulture);
        if (a < 1000000) return (v / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k";
        return (v / 1000000.0).ToString("0.0", CultureInfo.InvariantCulture) + "M";
    }

    private static string FormatCountdown(string iso)
    {
        if (string.IsNullOrEmpty(iso)) return "";
        DateTime target;
        if (!DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out target)) return "";
        int mins = (int)Math.Floor((target - DateTime.UtcNow).TotalMinutes);
        if (mins < 1) return "<1m";
        if (mins < 60) return mins + "m";
        int hrs = mins / 60;
        if (hrs < 24) return hrs + "h " + (mins % 60).ToString("00", CultureInfo.InvariantCulture) + "m";
        return (hrs / 24) + "d " + (hrs % 24) + "h";
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _pollTimer.Dispose();
            _copyTimer.Dispose();
            if (_brandIcon != null) _brandIcon.Dispose();
            _fTitle.Dispose(); _fSection.Dispose(); _fHero.Dispose(); _fMono.Dispose();
            _fBody.Dispose(); _fBold.Dispose(); _fSmall.Dispose(); _fKpi.Dispose();
        }
        base.Dispose(disposing);
    }
}
#endif
