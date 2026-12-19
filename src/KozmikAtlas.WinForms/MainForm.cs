using DevExpress.Utils.Animation;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using KozmikAtlas.Application.Events;
using KozmikAtlas.Application.Facade;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Dialogs;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;
using KozmikAtlas.WinForms.Views;

namespace KozmikAtlas.WinForms;

public sealed class MainForm : XtraForm, INavigationHost, IExplorationObserver
{
    private const int SidebarExpandedWidth = 228;

    private readonly IAtlasFacade _atlas;
    private readonly TransitionManager _transitionManager = new();
    private readonly System.Windows.Forms.Timer _sidebarAnimTimer = new() { Interval = 14 };

    private readonly Panel _topBar = new();
    private readonly Panel _statusBar = new();
    private readonly AccordionControl _sidebar = new();
    private readonly Panel _contentHost = new();
    private readonly SimpleButton _btnSidebarToggle = new();
    private readonly TextEdit _txtQuickSearch = new();
    private readonly SimpleButton _btnThemeToggle = new();
    private readonly LabelControl _lblStatus = new();

    private bool _isSidebarExpanded = true;
    private int _sidebarTargetWidth = SidebarExpandedWidth;

    private readonly DashboardView _dashboardView;
    private readonly SearchExplorerView _searchView;
    private readonly NodeDetailView _nodeDetailView;
    private readonly AtlasMapView _mapView;
    private readonly TimelineAndScaleView _timelineScaleView;
    private readonly RoutesView _routesView;
    private readonly HypothesisCompareView _compareView;
    private readonly AiGuideView _aiGuideView;
    private readonly PersonalTraceView _personalTraceView;
    private readonly ReportSummaryView _reportView;
    private readonly ContentManagementView _contentMgmtView;

    private Control? _activeView;
    private Control? _previousView;

    public MainForm(IAtlasFacade atlas)
    {
        _atlas = atlas;

        _dashboardView = new DashboardView(_atlas.Exploration, this);
        _searchView = new SearchExplorerView(_atlas.Exploration, this);
        _nodeDetailView = new NodeDetailView(_atlas.Exploration, _atlas.Progress, this);
        _mapView = new AtlasMapView(_atlas.Exploration, this);
        _timelineScaleView = new TimelineAndScaleView(_atlas.TimelineAndScale, this);
        _routesView = new RoutesView(_atlas.Exploration, _atlas.Management, _atlas.Progress, this);
        _compareView = new HypothesisCompareView(_atlas.Exploration, _atlas.AiGuide, _atlas.Progress, this);
        _aiGuideView = new AiGuideView(_atlas.AiGuide, _atlas.AiGenerator, _atlas.Exploration, _atlas.Progress, _atlas.Settings, this);
        _personalTraceView = new PersonalTraceView(_atlas.Progress, _atlas.Exploration, this);
        _reportView = new ReportSummaryView(_atlas.Reports, _atlas.ReportExport, this);
        _contentMgmtView = new ContentManagementView(_atlas.Exploration, _atlas.Management, _atlas.ContentPackages, this);

        InitializeShell();
        ConfigureTransitions();
        _sidebarAnimTimer.Tick += OnSidebarAnimTick;

        AtlasTheme.ThemeChanged += ApplyShellTheme;
        _atlas.Events.Subscribe(this);
        FormClosed += (_, _) =>
        {
            AtlasTheme.ThemeChanged -= ApplyShellTheme;
            _atlas.Events.Unsubscribe(this);
            _sidebarAnimTimer.Stop();
            _sidebarAnimTimer.Dispose();
            _transitionManager.Dispose();
        };

        ApplyShellTheme();
        Shown += async (_, _) => await OpenDashboardAsync();
    }

    private void ConfigureTransitions()
    {
        var transition = new Transition
        {
            Control = _contentHost,
            TransitionType = new FadeTransition
            {
                Parameters = { FrameCount = 12, FrameInterval = 12000 }
            }
        };
        _transitionManager.Transitions.Add(transition);
    }

    public void OnEvent(ExplorationEvent explorationEvent)
    {
        if (IsDisposed)
            return;

        void UpdateStatus() => ShowStatus($"[{explorationEvent.Category}] {explorationEvent.Description}");
        if (InvokeRequired)
            BeginInvoke((Action)UpdateStatus);
        else
            UpdateStatus();
    }

    private void InitializeShell()
    {
        Text = "Kozmik Atlas — Büyük Sorulara Kişisel Bir Keşif Yolculuğu";
        Size = new Size(1400, 860);
        MinimumSize = new Size(1120, 680);
        StartPosition = FormStartPosition.CenterScreen;
        KeyPreview = true;

        // Clean Top Bar
        _topBar.Dock = DockStyle.Top;
        _topBar.Height = 56;
        _topBar.Padding = new Padding(12, 10, 14, 10);

        var topLeft = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            AutoSize = true,
            WrapContents = false,
            Padding = new Padding(0, 2, 0, 0),
            BackColor = Color.Transparent
        };

        _btnSidebarToggle.Text = "☰";
        _btnSidebarToggle.Size = new Size(34, 32);
        _btnSidebarToggle.Margin = new Padding(0, 0, 10, 0);
        _btnSidebarToggle.Cursor = Cursors.Hand;
        _btnSidebarToggle.ToolTip = "Yan paneli aç / kapat (Ctrl+Y)";
        _btnSidebarToggle.Appearance.BackColor = Color.FromArgb(30, 48, 82);
        _btnSidebarToggle.Appearance.ForeColor = Color.White;
        _btnSidebarToggle.Appearance.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
        _btnSidebarToggle.Appearance.Options.UseBackColor = true;
        _btnSidebarToggle.Appearance.Options.UseForeColor = true;
        _btnSidebarToggle.Click += (_, _) => ToggleSidebar();

        var lblBrand = new LabelControl
        {
            Text = "✦ KOZMİK ATLAS",
            Margin = new Padding(0, 4, 10, 0),
            Cursor = Cursors.Hand
        };
        lblBrand.Appearance.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        lblBrand.Appearance.ForeColor = Color.White;
        lblBrand.Click += async (_, _) => await OpenDashboardAsync();

        var lblSubtitle = new LabelControl
        {
            Text = "Büyük sorulara kişisel keşif rehberi",
            Margin = new Padding(0, 9, 0, 0)
        };
        lblSubtitle.Appearance.Font = AtlasTheme.CaptionFont;
        lblSubtitle.Appearance.ForeColor = Color.FromArgb(165, 195, 225);

        topLeft.Controls.AddRange(new Control[] { _btnSidebarToggle, lblBrand, lblSubtitle });

        var topRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 680,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 4, 4, 0),
            BackColor = Color.Transparent
        };

        var btnBackupProfile = CreateHeaderButton("💾  Yedek & Profil", 136, Color.FromArgb(30, 46, 76), async () => await OpenBackupAndProfileDialogAsync());
        var btnAiSettings = CreateHeaderButton("⚙ Gemini AI", 118, Color.FromArgb(13, 122, 122), () =>
        {
            using var dlg = new AiSettingsDialog(_atlas.Settings, _atlas.AiGenerator);
            if (dlg.ShowDialog(this) == DialogResult.OK)
                ShowStatus("Google Gemini API ayarları yerel klasöre kaydedildi.");
            return Task.CompletedTask;
        });

        _btnThemeToggle.Size = new Size(114, 28);
        _btnThemeToggle.Margin = new Padding(8, 0, 0, 0);
        _btnThemeToggle.Appearance.BackColor = Color.FromArgb(40, 58, 92);
        _btnThemeToggle.Appearance.ForeColor = Color.White;
        _btnThemeToggle.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        _btnThemeToggle.Appearance.Options.UseBackColor = true;
        _btnThemeToggle.Appearance.Options.UseForeColor = true;
        _btnThemeToggle.Click += async (_, _) => await ToggleThemeAsync();

        _txtQuickSearch.Size = new Size(255, 26);
        _txtQuickSearch.Margin = new Padding(0, 1, 0, 0);
        _txtQuickSearch.Properties.NullValuePrompt = "Hızlı arama (Ctrl+K)...";
        _txtQuickSearch.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await OpenSearchAsync(null, _txtQuickSearch.Text);
            }
        };

        topRight.Controls.AddRange(new Control[] { btnBackupProfile, btnAiSettings, _btnThemeToggle, _txtQuickSearch });
        _topBar.Controls.AddRange(new Control[] { topRight, topLeft });

        // Streamlined Left Sidebar (collapsible via ☰ or Ctrl+Y)
        _sidebar.Dock = DockStyle.Left;
        _sidebar.Width = SidebarExpandedWidth;
        _sidebar.ScrollBarMode = ScrollBarMode.Auto;
        _sidebar.AllowItemSelection = true;

        var grpExplore = CreateNavGroup("KEŞFET");
        AddNavItem(grpExplore, "✦ Keşif Ana Ekranı", async () => await OpenDashboardAsync());
        AddNavItem(grpExplore, "◎ 2B Bilgi Haritası", async () => await OpenMapAsync(DomainKind.Evren));
        AddNavItem(grpExplore, "⏳   Zaman ve Ölçek", async () => await OpenTimelineAndScaleAsync());
        AddNavItem(grpExplore, "⌕ Arama ve Arşiv", async () => await OpenSearchAsync());

        var grpJourney = CreateNavGroup("YOLCULUĞUM");
        AddNavItem(grpJourney, "⤳ Keşif Rotaları", async () => await OpenRoutesAsync());
        AddNavItem(grpJourney, "★ Yer İmleri ve Günlük", async () => await OpenPersonalTraceAsync());
        AddNavItem(grpJourney, "◔ Keşif Özeti ve Rapor", async () => await OpenReportAsync());

        var grpAnalysis = CreateNavGroup("ANALİZ VE YÖNETİM");
        AddNavItem(grpAnalysis, "⇄ Hipotez Karşılaştırma", async () => await OpenHypothesisCompareAsync());
        AddNavItem(grpAnalysis, "✦ Gemini AI Rehberi", async () => await OpenAiGuideAsync());
        AddNavItem(grpAnalysis, "⊞ İçerik Yönetimi (CRUD)", async () => await OpenContentManagementAsync());

        _sidebar.Elements.AddRange(new[] { grpExplore, grpJourney, grpAnalysis });
        _sidebar.ExpandAll();

        // Status Bar
        _statusBar.Dock = DockStyle.Bottom;
        _statusBar.Height = 26;
        _statusBar.Padding = new Padding(12, 4, 12, 4);
        _lblStatus.Dock = DockStyle.Fill;
        _lblStatus.Appearance.Font = AtlasTheme.CaptionFont;
        _lblStatus.Text = "Hazır • Kısayollar: Ctrl+Y Yan Panel | Ctrl+K Ara | Ctrl+M Harita | Ctrl+T Tema | F1 Yardım";
        _statusBar.Controls.Add(_lblStatus);

        // Content Host
        _contentHost.Dock = DockStyle.Fill;

        Controls.Add(_contentHost);
        Controls.Add(_sidebar);
        Controls.Add(_topBar);
        Controls.Add(_statusBar);
    }

    private static SimpleButton CreateHeaderButton(string text, int width, Color bg, Func<Task> onClick)
    {
        var btn = new SimpleButton
        {
            Text = text,
            Size = new Size(width, 28),
            Margin = new Padding(8, 0, 0, 0)
        };
        btn.Appearance.BackColor = bg;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Click += async (_, _) => await onClick();
        return btn;
    }

    private void ApplyShellTheme()
    {
        _topBar.BackColor = AtlasTheme.NavyPrimary;
        _statusBar.BackColor = AtlasTheme.StatusBarBg;
        _lblStatus.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _contentHost.BackColor = AtlasTheme.SurfaceBg;
        _btnThemeToggle.Text = AtlasTheme.IsDark ? "☀ Açık Tema" : "☾ Koyu Tema";
    }

    private async Task ToggleThemeAsync()
    {
        var nextDark = !AtlasTheme.IsDark;
        AtlasTheme.ApplyTheme(nextDark);

        var current = await _atlas.Settings.LoadAiSettingsAsync();
        await _atlas.Settings.SaveAiSettingsAsync(current with { IsDarkTheme = nextDark });
        ShowStatus(nextDark ? "Koyu Kozmik tema etkinleştirildi." : "Açık tema etkinleştirildi.");
    }

    public void ToggleSidebar()
    {
        _isSidebarExpanded = !_isSidebarExpanded;
        _sidebarTargetWidth = _isSidebarExpanded ? SidebarExpandedWidth : 0;

        if (_isSidebarExpanded)
        {
            _btnSidebarToggle.Text = "☰";
            _btnSidebarToggle.ToolTip = "Yan paneli kapat (Ctrl+Y)";
            if (!_sidebar.Visible)
            {
                _sidebar.Width = 0;
                _sidebar.Visible = true;
            }
        }
        else
        {
            _btnSidebarToggle.Text = "☰";
            _btnSidebarToggle.ToolTip = "Yan paneli aç (Ctrl+Y)";
        }

        if (!IsHandleCreated || !Visible)
        {
            _sidebarAnimTimer.Stop();
            _sidebar.Width = _sidebarTargetWidth;
            _sidebar.Visible = _isSidebarExpanded;
        }
        else
        {
            _sidebarAnimTimer.Start();
        }

        ShowStatus(_isSidebarExpanded ? "Yan menü açıldı." : "Yan menü kapatıldı (tekrar açmak için ☰ veya Ctrl+Y).");
    }

    private void OnSidebarAnimTick(object? sender, EventArgs e)
    {
        var diff = _sidebarTargetWidth - _sidebar.Width;
        if (Math.Abs(diff) <= 14)
        {
            _sidebar.Width = _sidebarTargetWidth;
            if (_sidebarTargetWidth == 0)
                _sidebar.Visible = false;
            _sidebarAnimTimer.Stop();
            return;
        }

        var step = Math.Sign(diff) * Math.Max(14, (int)Math.Ceiling(Math.Abs(diff) * 0.36));
        _sidebar.Width = Math.Clamp(_sidebar.Width + step, 0, SidebarExpandedWidth);
    }

    private static AccordionControlElement CreateNavGroup(string text)
    {
        return new AccordionControlElement
        {
            Style = ElementStyle.Group,
            Text = text,
            Expanded = true
        };
    }

    private static void AddNavItem(AccordionControlElement group, string text, Func<Task> onClick)
    {
        var item = new AccordionControlElement
        {
            Style = ElementStyle.Item,
            Text = text
        };
        item.Click += async (_, _) => await onClick();
        group.Elements.Add(item);
    }

    private void ShowView(Control view)
    {
        if (ReferenceEquals(_activeView, view))
            return;

        if (_activeView is not null && !ReferenceEquals(_activeView, _nodeDetailView))
            _previousView = _activeView;

        var animate = IsHandleCreated && Visible && _activeView is not null && !_transitionManager.IsTransition;
        if (animate)
        {
            try
            {
                _transitionManager.StartTransition(_contentHost);
            }
            catch
            {
                animate = false;
            }
        }

        try
        {
            _contentHost.SuspendLayout();
            _contentHost.Controls.Clear();
            view.Dock = DockStyle.Fill;
            _contentHost.Controls.Add(view);
            _contentHost.ResumeLayout();
            _activeView = view;
        }
        finally
        {
            if (animate)
            {
                try { _transitionManager.EndTransition(); } catch { }
            }
        }
    }

    public async Task GoBackAsync()
    {
        if (_previousView is null || ReferenceEquals(_previousView, _dashboardView))
        {
            await OpenDashboardAsync();
            return;
        }

        ShowView(_previousView);
        if (ReferenceEquals(_previousView, _mapView))
            await _mapView.ReloadMapAsync();
        else if (ReferenceEquals(_previousView, _searchView))
            await _searchView.ApplySearchAsync();
        else if (ReferenceEquals(_previousView, _routesView))
            await _routesView.RefreshDataAsync();
        else if (ReferenceEquals(_previousView, _personalTraceView))
            await _personalTraceView.RefreshDataAsync();
        else if (ReferenceEquals(_previousView, _reportView))
            await _reportView.RefreshDataAsync();
        else if (ReferenceEquals(_previousView, _timelineScaleView))
            await _timelineScaleView.RefreshDataAsync();
    }

    public async Task OpenDashboardAsync()
    {
        ShowView(_dashboardView);
        await _dashboardView.RefreshDataAsync();
    }

    public async Task OpenNodeDetailAsync(Guid nodeId)
    {
        ShowView(_nodeDetailView);
        await _nodeDetailView.LoadNodeAsync(nodeId);
    }

    public async Task OpenSearchAsync(DomainKind? domain = null, string? query = null, string? tag = null)
    {
        ShowView(_searchView);
        await _searchView.SearchWithPresetAsync(domain, query, tag);
    }

    public async Task OpenMapAsync(DomainKind? domain = null, Guid? focusNodeId = null, bool neighborhoodOnly = false)
    {
        ShowView(_mapView);
        await _mapView.LoadMapAsync(domain, focusNodeId, neighborhoodOnly);
    }

    public async Task OpenTimelineAndScaleAsync()
    {
        ShowView(_timelineScaleView);
        await _timelineScaleView.RefreshDataAsync();
    }

    public async Task OpenRoutesAsync(Guid? pathId = null, Guid? seedStartingNodeId = null)
    {
        ShowView(_routesView);
        await _routesView.RefreshDataAsync(pathId, seedStartingNodeId);
    }

    public async Task OpenHypothesisCompareAsync(Guid? leftHypothesisId = null, Guid? rightHypothesisId = null)
    {
        ShowView(_compareView);
        await _compareView.RefreshDataAsync(leftHypothesisId, rightHypothesisId);
    }

    public async Task OpenAiGuideAsync(Guid? nodeId = null)
    {
        ShowView(_aiGuideView);
        await _aiGuideView.RefreshDataAsync(nodeId);
    }

    public async Task OpenPersonalTraceAsync()
    {
        ShowView(_personalTraceView);
        await _personalTraceView.RefreshDataAsync();
    }

    public async Task OpenReportAsync()
    {
        ShowView(_reportView);
        await _reportView.RefreshDataAsync();
    }

    public async Task OpenContentManagementAsync()
    {
        ShowView(_contentMgmtView);
        await _contentMgmtView.RefreshDataAsync();
    }

    public void ShowStatus(string message, bool isError = false)
    {
        _lblStatus.Text = message;
        _lblStatus.Appearance.ForeColor = isError ? AtlasTheme.ChallengeColor : AtlasTheme.TextPrimary;
    }

    private async Task OpenBackupAndProfileDialogAsync()
    {
        using var dlg = new BackupAndProfileDialog(_atlas);
        dlg.ShowDialog(this);
        if (dlg.DatabaseRestored)
        {
            ShowStatus("Veritabanı yedekten geri yüklendi; ekranlar yenileniyor...");
            await OpenDashboardAsync();
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        switch (keyData)
        {
            case Keys.Control | Keys.K:
                _txtQuickSearch.Focus();
                _txtQuickSearch.SelectAll();
                return true;
            case Keys.Control | Keys.D:
                _ = OpenDashboardAsync();
                return true;
            case Keys.Control | Keys.M:
                _ = OpenMapAsync(DomainKind.Evren);
                return true;
            case Keys.Control | Keys.T:
                _ = ToggleThemeAsync();
                return true;
            case Keys.Control | Keys.Y:
                ToggleSidebar();
                return true;
            case Keys.Control | Keys.B:
                _ = OpenBackupAndProfileDialogAsync();
                return true;
            case Keys.Alt | Keys.Left:
                if (ReferenceEquals(_activeView, _nodeDetailView))
                {
                    _ = GoBackAsync();
                    return true;
                }
                break;
            case Keys.F1:
                XtraMessageBox.Show(
                    "Kozmik Atlas Klavye Kısayolları:\n\n" +
                    "• Ctrl + Y : Sol yan paneli aç / kapat\n" +
                    "• Ctrl + K : Hızlı arama kutusuna odaklan\n" +
                    "• Ctrl + D : Keşif Ana Ekranı\n" +
                    "• Ctrl + M : 2B Bilgi Haritası\n" +
                    "• Ctrl + T : Koyu / Açık Kozmik Tema\n" +
                    "• Ctrl + B : Gezgin Profili ve SQLite Yedekleme\n" +
                    "• Alt + ←  : Düğüm ayrıntısından önceki ekrana dön\n" +
                    "• F1       : Bu kısayol yardımı",
                    "Klavye Kısayolları",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }
}
