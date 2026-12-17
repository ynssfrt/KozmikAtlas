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
    private readonly IAtlasFacade _atlas;

    private readonly Panel _topBar = new();
    private readonly Panel _statusBar = new();
    private readonly AccordionControl _sidebar = new();
    private readonly Panel _contentHost = new();
    private readonly TextEdit _txtQuickSearch = new();
    private readonly SimpleButton _btnThemeToggle = new();
    private readonly LabelControl _lblStatus = new();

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
        AtlasTheme.ThemeChanged += ApplyShellTheme;
        _atlas.Events.Subscribe(this);
        FormClosed += (_, _) => _atlas.Events.Unsubscribe(this);

        ApplyShellTheme();
        Shown += async (_, _) => await OpenDashboardAsync();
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

        // Top Bar
        _topBar.Dock = DockStyle.Top;
        _topBar.Height = 58;
        _topBar.Padding = new Padding(16, 10, 16, 10);

        var lblBrand = new LabelControl
        {
            Text = "✦ KOZMİK ATLAS",
            Location = new Point(16, 15)
        };
        lblBrand.Appearance.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        lblBrand.Appearance.ForeColor = Color.White;

        var lblSubtitle = new LabelControl
        {
            Text = "Büyük sorulara kişisel keşif rehberi",
            Location = new Point(185, 20)
        };
        lblSubtitle.Appearance.Font = AtlasTheme.CaptionFont;
        lblSubtitle.Appearance.ForeColor = Color.FromArgb(165, 195, 225);

        var topRight = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 600,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 5, 6, 0),
            BackColor = Color.Transparent
        };

        var btnAiSettings = new SimpleButton
        {
            Text = "⚙ Gemini Ayarları",
            Size = new Size(148, 28),
            Margin = new Padding(8, 0, 0, 0)
        };
        btnAiSettings.Appearance.BackColor = Color.FromArgb(13, 122, 122);
        btnAiSettings.Appearance.ForeColor = Color.White;
        btnAiSettings.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btnAiSettings.Appearance.Options.UseBackColor = true;
        btnAiSettings.Appearance.Options.UseForeColor = true;
        btnAiSettings.Click += (_, _) =>
        {
            using var dlg = new AiSettingsDialog(_atlas.Settings, _atlas.AiGenerator);
            if (dlg.ShowDialog(this) == DialogResult.OK)
                ShowStatus("Google Gemini API ayarları yerel klasöre kaydedildi.");
        };

        _btnThemeToggle.Size = new Size(125, 28);
        _btnThemeToggle.Margin = new Padding(8, 0, 0, 0);
        _btnThemeToggle.Appearance.BackColor = Color.FromArgb(40, 58, 92);
        _btnThemeToggle.Appearance.ForeColor = Color.White;
        _btnThemeToggle.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        _btnThemeToggle.Appearance.Options.UseBackColor = true;
        _btnThemeToggle.Appearance.Options.UseForeColor = true;
        _btnThemeToggle.Click += async (_, _) => await ToggleThemeAsync();

        _txtQuickSearch.Size = new Size(260, 26);
        _txtQuickSearch.Margin = new Padding(0, 1, 0, 0);
        _txtQuickSearch.Properties.NullValuePrompt = "Hızlı arama (Enter)...";
        _txtQuickSearch.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await OpenSearchAsync(null, _txtQuickSearch.Text);
            }
        };

        topRight.Controls.AddRange(new Control[] { btnAiSettings, _btnThemeToggle, _txtQuickSearch });
        _topBar.Controls.AddRange(new Control[] { topRight, lblBrand, lblSubtitle });

        // Left Sidebar (DevExpress AccordionControl)
        _sidebar.Dock = DockStyle.Left;
        _sidebar.Width = 235;
        _sidebar.ScrollBarMode = ScrollBarMode.Auto;
        _sidebar.AllowItemSelection = true;

        var grpExplore = CreateNavGroup("KEŞİF");
        AddNavItem(grpExplore, "Keşif Ana Ekranı", async () => await OpenDashboardAsync());
        AddNavItem(grpExplore, "Arama ve Filtreleme", async () => await OpenSearchAsync());
        AddNavItem(grpExplore, "2B Bilgi Haritası", async () => await OpenMapAsync(DomainKind.Evren));
        AddNavItem(grpExplore, "Zaman Çizelgesi & Ölçek", async () => await OpenTimelineAndScaleAsync());
        AddNavItem(grpExplore, "Düğüm Ayrıntısı", async () =>
        {
            ShowView(_nodeDetailView);
            await Task.CompletedTask;
        });

        var grpJourney = CreateNavGroup("KİŞİSEL YOLCULUK");
        AddNavItem(grpJourney, "Keşif Rotaları", async () => await OpenRoutesAsync());
        AddNavItem(grpJourney, "Yer İmleri ve Günlük", async () => await OpenPersonalTraceAsync());
        AddNavItem(grpJourney, "Keşif Özeti ve Rapor", async () => await OpenReportAsync());

        var grpAnalysis = CreateNavGroup("ANALİZ VE YAPAY ZEKÂ");
        AddNavItem(grpAnalysis, "Hipotez Karşılaştırma", async () => await OpenHypothesisCompareAsync());
        AddNavItem(grpAnalysis, "Gemini AI Rehberi", async () => await OpenAiGuideAsync());

        var grpManage = CreateNavGroup("İÇERİK YÖNETİMİ");
        AddNavItem(grpManage, "Düğüm / Kaynak CRUD", async () => await OpenContentManagementAsync());
        AddNavItem(grpManage, "Profil ve SQLite Yedekleme", async () => await OpenBackupAndProfileDialogAsync());

        _sidebar.Elements.AddRange(new[] { grpExplore, grpJourney, grpAnalysis, grpManage });
        _sidebar.ExpandAll();

        // Status Bar
        _statusBar.Dock = DockStyle.Bottom;
        _statusBar.Height = 28;
        _statusBar.Padding = new Padding(12, 5, 12, 4);
        _lblStatus.Dock = DockStyle.Fill;
        _lblStatus.Appearance.Font = AtlasTheme.CaptionFont;
        _lblStatus.Text = $"Hazır • Yerel SQLite DB: {_atlas.Settings.GetDatabaseFilePath()}";
        _statusBar.Controls.Add(_lblStatus);

        // Content Host
        _contentHost.Dock = DockStyle.Fill;

        Controls.Add(_contentHost);
        Controls.Add(_sidebar);
        Controls.Add(_topBar);
        Controls.Add(_statusBar);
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
        _contentHost.SuspendLayout();
        _contentHost.Controls.Clear();
        view.Dock = DockStyle.Fill;
        _contentHost.Controls.Add(view);
        _contentHost.ResumeLayout();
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
            case Keys.Control | Keys.B:
                _ = OpenBackupAndProfileDialogAsync();
                return true;
            case Keys.F1:
                XtraMessageBox.Show(
                    "Kozmik Atlas Klavye Kısayolları:\n\n" +
                    "• Ctrl + K : Hızlı arama kutusuna odaklan\n" +
                    "• Ctrl + D : Keşif Ana Ekranı (Dashboard)\n" +
                    "• Ctrl + M : 2B Bilgi Haritası\n" +
                    "• Ctrl + T : Koyu / Açık Kozmik Tema\n" +
                    "• Ctrl + B : Gezgin Profili ve SQLite Yedekleme\n" +
                    "• F1       : Bu kısayol yardımı",
                    "Klavye Kısayolları",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return true;
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }
}
