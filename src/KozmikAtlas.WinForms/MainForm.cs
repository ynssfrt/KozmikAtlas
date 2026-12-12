using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Dialogs;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;
using KozmikAtlas.WinForms.Views;

namespace KozmikAtlas.WinForms;

public sealed class MainForm : XtraForm, INavigationHost
{
    private readonly ExplorationService _explorationService;
    private readonly KnowledgeManagementService _managementService;
    private readonly ProgressService _progressService;
    private readonly IAiGuide _aiGuide;
    private readonly ReportService _reportService;
    private readonly IUserSettingsStore _settingsStore;

    private readonly AccordionControl _sidebar = new();
    private readonly Panel _contentHost = new();
    private readonly TextEdit _txtQuickSearch = new();
    private readonly LabelControl _lblStatus = new();

    private readonly DashboardView _dashboardView;
    private readonly SearchExplorerView _searchView;
    private readonly NodeDetailView _nodeDetailView;
    private readonly AtlasMapView _mapView;
    private readonly RoutesView _routesView;
    private readonly HypothesisCompareView _compareView;
    private readonly AiGuideView _aiGuideView;
    private readonly PersonalTraceView _personalTraceView;
    private readonly ReportSummaryView _reportView;
    private readonly ContentManagementView _contentMgmtView;

    public MainForm(
        ExplorationService explorationService,
        KnowledgeManagementService managementService,
        ProgressService progressService,
        IAiGuide aiGuide,
        ReportService reportService,
        IUserSettingsStore settingsStore)
    {
        _explorationService = explorationService;
        _managementService = managementService;
        _progressService = progressService;
        _aiGuide = aiGuide;
        _reportService = reportService;
        _settingsStore = settingsStore;

        _dashboardView = new DashboardView(_explorationService, this);
        _searchView = new SearchExplorerView(_explorationService, this);
        _nodeDetailView = new NodeDetailView(_explorationService, _progressService, this);
        _mapView = new AtlasMapView(_explorationService, this);
        _routesView = new RoutesView(_explorationService, _managementService, _progressService, this);
        _compareView = new HypothesisCompareView(_explorationService, this);
        _aiGuideView = new AiGuideView(_aiGuide, _explorationService, _settingsStore, this);
        _personalTraceView = new PersonalTraceView(_progressService, _explorationService, this);
        _reportView = new ReportSummaryView(_reportService, this);
        _contentMgmtView = new ContentManagementView(_explorationService, _managementService, this);

        InitializeShell();
        Shown += async (_, _) => await OpenDashboardAsync();
    }

    private void InitializeShell()
    {
        Text = "Kozmik Atlas — Büyük Sorulara Kişisel Bir Keşif Yolculuğu";
        Size = new Size(1380, 840);
        MinimumSize = new Size(1100, 680);
        StartPosition = FormStartPosition.CenterScreen;

        // Top Bar
        var topBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 56,
            BackColor = AtlasTheme.NavyPrimary,
            Padding = new Padding(16, 10, 16, 10)
        };

        var lblBrand = new LabelControl
        {
            Text = "✦ KOZMİK ATLAS",
            Location = new Point(16, 14)
        };
        lblBrand.Appearance.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        lblBrand.Appearance.ForeColor = Color.White;

        var lblSubtitle = new LabelControl
        {
            Text = "Büyük sorulara kişisel keşif rehberi",
            Location = new Point(185, 19)
        };
        lblSubtitle.Appearance.Font = AtlasTheme.CaptionFont;
        lblSubtitle.Appearance.ForeColor = Color.FromArgb(165, 195, 225);

        _txtQuickSearch.Size = new Size(280, 26);
        _txtQuickSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _txtQuickSearch.Location = new Point(topBar.Width - 465, 15);
        _txtQuickSearch.Properties.NullValuePrompt = "Hızlı arama (Enter)...";
        _txtQuickSearch.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                await OpenSearchAsync(null, _txtQuickSearch.Text);
            }
        };

        var btnAiSettings = new SimpleButton
        {
            Text = "⚙ Gemini AI Ayarları",
            Size = new Size(160, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(topBar.Width - 175, 14)
        };
        btnAiSettings.Appearance.BackColor = AtlasTheme.TealAccent;
        btnAiSettings.Appearance.ForeColor = Color.White;
        btnAiSettings.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btnAiSettings.Appearance.Options.UseBackColor = true;
        btnAiSettings.Appearance.Options.UseForeColor = true;
        btnAiSettings.Click += (_, _) =>
        {
            using var dlg = new AiSettingsDialog(_settingsStore);
            if (dlg.ShowDialog(this) == DialogResult.OK)
                ShowStatus("Google Gemini API ayarları yerel klasöre kaydedildi.");
        };

        topBar.Controls.AddRange(new Control[] { lblBrand, lblSubtitle, _txtQuickSearch, btnAiSettings });

        // Left Sidebar (DevExpress AccordionControl)
        _sidebar.Dock = DockStyle.Left;
        _sidebar.Width = 235;
        _sidebar.ScrollBarMode = ScrollBarMode.Auto;
        _sidebar.AllowItemSelection = true;

        var grpExplore = CreateNavGroup("KEŞİF");
        AddNavItem(grpExplore, "Keşif Ana Ekranı", async () => await OpenDashboardAsync());
        AddNavItem(grpExplore, "Arama ve Filtreleme", async () => await OpenSearchAsync());
        AddNavItem(grpExplore, "2B Bilgi Haritası", async () => await OpenMapAsync(DomainKind.Evren));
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

        _sidebar.Elements.AddRange(new[] { grpExplore, grpJourney, grpAnalysis, grpManage });
        _sidebar.ExpandAll();

        // Status Bar
        var statusBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 28,
            BackColor = Color.FromArgb(236, 241, 248),
            Padding = new Padding(12, 5, 12, 4)
        };
        _lblStatus.Dock = DockStyle.Fill;
        _lblStatus.Appearance.Font = AtlasTheme.CaptionFont;
        _lblStatus.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblStatus.Text = $"Hazır • Yerel SQLite DB: {_settingsStore.GetDatabaseFilePath()}";
        statusBar.Controls.Add(_lblStatus);

        // Content Host
        _contentHost.Dock = DockStyle.Fill;
        _contentHost.BackColor = AtlasTheme.SurfaceBg;

        Controls.Add(_contentHost);
        Controls.Add(_sidebar);
        Controls.Add(topBar);
        Controls.Add(statusBar);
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

    public async Task OpenSearchAsync(DomainKind? domain = null, string? query = null)
    {
        ShowView(_searchView);
        await _searchView.SearchWithPresetAsync(domain, query);
    }

    public async Task OpenMapAsync(DomainKind? domain = null, Guid? focusNodeId = null, bool neighborhoodOnly = false)
    {
        ShowView(_mapView);
        await _mapView.LoadMapAsync(domain, focusNodeId, neighborhoodOnly);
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
        _lblStatus.Appearance.ForeColor = isError ? Color.FromArgb(185, 28, 28) : AtlasTheme.TextPrimary;
    }
}
