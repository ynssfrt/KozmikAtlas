using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class ReportSummaryView : XtraUserControl
{
    private readonly ReportService _reportService;
    private readonly INavigationHost _nav;

    private readonly TableLayoutPanel _kpiPanel = new();
    private readonly GridControl _domainGrid = new();
    private readonly GridView _domainView = new();
    private readonly GridControl _completedGrid = new();
    private readonly GridView _completedView = new();
    private readonly GridControl _pathsGrid = new();
    private readonly GridView _pathsView = new();

    public ReportSummaryView(ReportService reportService, INavigationHost nav)
    {
        _reportService = reportService;
        _nav = nav;
        InitializeLayout();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = AtlasTheme.SurfaceBg;
        Padding = new Padding(16);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 42));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 58));

        _kpiPanel.Dock = DockStyle.Fill;
        _kpiPanel.ColumnCount = 5;
        _kpiPanel.RowCount = 1;
        for (var i = 0; i < 5; i++)
            _kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

        var grpDomain = new GroupControl { Text = "Keşif Alanlarına Göre İlerleme Özeti", Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 8) };
        _domainGrid.Dock = DockStyle.Fill;
        _domainGrid.MainView = _domainView;
        _domainGrid.ViewCollection.Add(_domainView);
        _domainView.OptionsBehavior.Editable = false;
        _domainView.OptionsView.ShowGroupPanel = false;
        grpDomain.Controls.Add(_domainGrid);

        var bottomSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));

        var grpCompleted = new GroupControl { Text = "Tamamlanan Bilgi Düğümleri (Çift tıkla → Aç)", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
        _completedGrid.Dock = DockStyle.Fill;
        _completedGrid.MainView = _completedView;
        _completedGrid.ViewCollection.Add(_completedView);
        _completedView.OptionsBehavior.Editable = false;
        _completedView.OptionsView.ShowGroupPanel = false;
        _completedView.DoubleClick += async (_, _) =>
        {
            if (_completedView.GetFocusedRow() is CompletedRow r)
                await _nav.OpenNodeDetailAsync(r.Id);
        };
        grpCompleted.Controls.Add(_completedGrid);

        var grpPaths = new GroupControl { Text = "Kayıtlı Keşif Rotaları Durumu", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
        _pathsGrid.Dock = DockStyle.Fill;
        _pathsGrid.MainView = _pathsView;
        _pathsGrid.ViewCollection.Add(_pathsView);
        _pathsView.OptionsBehavior.Editable = false;
        _pathsView.OptionsView.ShowGroupPanel = false;
        grpPaths.Controls.Add(_pathsGrid);

        bottomSplit.Controls.Add(grpCompleted, 0, 0);
        bottomSplit.Controls.Add(grpPaths, 1, 0);

        root.Controls.Add(_kpiPanel, 0, 0);
        root.Controls.Add(grpDomain, 0, 1);
        root.Controls.Add(bottomSplit, 0, 2);

        Controls.Add(root);
    }

    public async Task RefreshDataAsync()
    {
        var report = await _reportService.GetDiscoveryReportAsync();
        RenderKpis(report);

        _domainGrid.DataSource = report.DomainBreakdown.Select(d => new
        {
            Alan = d.DomainName,
            ToplamDüğüm = d.TotalNodes,
            Tamamlanan = d.CompletedNodes,
            Süren = d.InProgressNodes,
            TamamlanmaOranı = $"%{d.CompletionPercent:0.#}"
        }).ToList();
        _domainView.PopulateColumns();

        _completedGrid.DataSource = report.CompletedNodeList.Select(n => new CompletedRow(
            n.Id, n.NodeTypeName, n.DomainName, n.Title, n.DifficultyName)).ToList();
        _completedView.PopulateColumns();
        if (_completedView.Columns["Id"] is { } cId) cId.Visible = false;

        _pathsGrid.DataSource = report.SavedPaths.Select(p => new
        {
            Rota = p.Title,
            Alan = p.DomainName,
            Strateji = p.StrategyName,
            Adımİlerlemesi = $"{p.CompletedSteps}/{p.TotalSteps}",
            Durum = p.StatusName
        }).ToList();
        _pathsView.PopulateColumns();
    }

    private void RenderKpis(DiscoveryReportDto r)
    {
        _kpiPanel.SuspendLayout();
        _kpiPanel.Controls.Clear();

        var items = new (string Label, string Value, Color Color)[]
        {
            ("Tamamlanan Düğüm", $"{r.CompletedNodes} / {r.TotalNodes}", AtlasTheme.EvidenceColor),
            ("Devam Eden Keşif", r.InProgressNodes.ToString(), AtlasTheme.ConceptColor),
            ("Yer İmi", r.BookmarkCount.ToString(), AtlasTheme.HypothesisColor),
            ("Günlük Notu", r.JournalEntryCount.ToString(), AtlasTheme.QuestionColor),
            ("Kayıtlı Rota", $"{r.CompletedPaths} / {r.TotalPaths} bitti", AtlasTheme.NavyPrimary)
        };

        for (var i = 0; i < items.Length; i++)
        {
            var (label, value, color) = items[i];
            var card = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(i == 0 ? 0 : 6, 0, i == items.Length - 1 ? 0 : 6, 0)
            };
            card.Appearance.BackColor = Color.White;
            card.Appearance.Options.UseBackColor = true;

            var stripe = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = color };
            var lblVal = new LabelControl { Text = value, Location = new Point(14, 22) };
            lblVal.Appearance.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
            lblVal.Appearance.ForeColor = color;

            var lblName = new LabelControl { Text = label, Location = new Point(14, 66) };
            lblName.Appearance.Font = AtlasTheme.BodyFont;
            lblName.Appearance.ForeColor = AtlasTheme.TextMuted;

            card.Controls.AddRange(new Control[] { lblName, lblVal, stripe });
            _kpiPanel.Controls.Add(card, i, 0);
        }

        _kpiPanel.ResumeLayout();
    }

    private sealed record CompletedRow(Guid Id, string Tür, string Alan, string Başlık, string Zorluk);
}
