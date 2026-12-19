using System.Diagnostics;
using System.IO;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Repository;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.WinForms.Controls;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class ReportSummaryView : XtraUserControl
{
    private readonly ReportService _reportService;
    private readonly ReportExportService _reportExportService;
    private readonly INavigationHost _nav;

    private readonly TableLayoutPanel _kpiPanel = new();
    private readonly CosmicProgressRing _progressRing = new();
    private readonly ChartControl _domainChart = new();
    private readonly GridControl _domainGrid = new();
    private readonly GridView _domainView = new();
    private readonly GridControl _completedGrid = new();
    private readonly GridView _completedView = new();
    private readonly GridControl _pathsGrid = new();
    private readonly GridView _pathsView = new();
    private readonly RepositoryItemProgressBar _progressRepo = new();

    private DiscoveryReportDto? _lastReport;

    public ReportSummaryView(ReportService reportService, ReportExportService reportExportService, INavigationHost nav)
    {
        _reportService = reportService;
        _reportExportService = reportExportService;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += ApplyThemeColors;
        ApplyThemeColors();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(16);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 114));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));

        _kpiPanel.Dock = DockStyle.Fill;
        _kpiPanel.ColumnCount = 6;
        _kpiPanel.RowCount = 1;
        _kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 126));
        for (var i = 0; i < 5; i++)
            _kpiPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

        // Middle Row: DevExpress ChartControl (Left) + Domain Progress Grid with ProgressBars (Right)
        var midSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 10, 0, 8)
        };
        midSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52));
        midSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48));

        var grpChart = new GroupControl { Text = "Keşif Alanlarına Göre İlerleme Grafiği", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
        _domainChart.Dock = DockStyle.Fill;
        _domainChart.BorderOptions.Visibility = DevExpress.Utils.DefaultBoolean.False;
        grpChart.Controls.Add(_domainChart);

        var grpDomain = new GroupControl { Text = "Alan Bazlı Tamamlanma Tablosu", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
        _domainGrid.Dock = DockStyle.Fill;
        _domainGrid.MainView = _domainView;
        _domainGrid.ViewCollection.Add(_domainView);
        _domainGrid.RepositoryItems.Add(_progressRepo);
        _progressRepo.ShowTitle = true;
        _progressRepo.PercentView = true;
        _progressRepo.Maximum = 100;
        _progressRepo.Minimum = 0;
        _domainView.OptionsBehavior.Editable = false;
        _domainView.OptionsView.ShowGroupPanel = false;
        _domainView.RowHeight = 30;
        grpDomain.Controls.Add(_domainGrid);

        midSplit.Controls.Add(grpChart, 0, 0);
        midSplit.Controls.Add(grpDomain, 1, 0);

        // Bottom Row: Completed Nodes + Saved Routes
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

        var actionBar = new Panel { Dock = DockStyle.Top, Height = 38, Padding = new Padding(0, 0, 0, 6) };
        var lblHeader = new LabelControl { Text = "Kişisel Keşif Özeti ve İlerleme Raporu", Location = new Point(2, 6) };
        lblHeader.Appearance.Font = AtlasTheme.SectionFont;

        var btnExportMd = new SimpleButton
        {
            Text = "⬇ Markdown (.md)",
            Size = new Size(145, 28),
            Dock = DockStyle.Right
        };
        btnExportMd.Appearance.BackColor = Color.FromArgb(30, 58, 95);
        btnExportMd.Appearance.ForeColor = Color.White;
        btnExportMd.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btnExportMd.Appearance.Options.UseBackColor = true;
        btnExportMd.Appearance.Options.UseForeColor = true;
        btnExportMd.Click += async (_, _) => await ExportReportAsync("markdown");

        var btnSpacer = new Panel { Width = 8, Dock = DockStyle.Right };

        var btnExportHtml = new SimpleButton
        {
            Text = "⬇ HTML Raporu (PDF Yazdırılabilir)",
            Size = new Size(235, 28),
            Dock = DockStyle.Right
        };
        btnExportHtml.Appearance.BackColor = Color.FromArgb(13, 122, 122);
        btnExportHtml.Appearance.ForeColor = Color.White;
        btnExportHtml.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btnExportHtml.Appearance.Options.UseBackColor = true;
        btnExportHtml.Appearance.Options.UseForeColor = true;
        btnExportHtml.Click += async (_, _) => await ExportReportAsync("html");

        actionBar.Controls.AddRange(new Control[] { btnExportHtml, btnSpacer, btnExportMd, lblHeader });

        root.Controls.Add(_kpiPanel, 0, 0);
        root.Controls.Add(midSplit, 0, 1);
        root.Controls.Add(bottomSplit, 0, 2);

        Controls.Add(root);
        Controls.Add(actionBar);
    }

    private async Task ExportReportAsync(string formatKey)
    {
        var isMarkdown = string.Equals(formatKey, "markdown", StringComparison.OrdinalIgnoreCase);
        using var sfd = new SaveFileDialog
        {
            Title = isMarkdown ? "Keşif Raporunu Markdown (.md) Olarak Kaydet" : "Keşif Raporunu HTML Olarak Kaydet",
            Filter = isMarkdown ? "Markdown Raporu (*.md)|*.md" : "HTML Raporu (*.html)|*.html",
            FileName = $"KozmikAtlas_KesifRaporu_{DateTime.Now:yyyyMMdd_HHmm}{(isMarkdown ? ".md" : ".html")}"
        };

        if (sfd.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        var content = await _reportExportService.ExportAsync(formatKey);
        await File.WriteAllTextAsync(sfd.FileName, content);
        _nav.ShowStatus($"Keşif raporu dışa aktarıldı ({formatKey.ToUpperInvariant()}): {sfd.FileName}");

        if (XtraMessageBox.Show(
                isMarkdown
                    ? "Keşif raporu Markdown (.md) olarak kaydedildi. Dosyayı şimdi açmak ister misiniz?"
                    : "Keşif raporu HTML olarak kaydedildi. Tarayıcıda şimdi açmak ister misiniz? (Ctrl+P ile PDF alabilirsiniz.)",
                "Rapor Dışa Aktarıldı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Information) == DialogResult.Yes)
        {
            try
            {
                Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true });
            }
            catch { }
        }
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        if (_lastReport is not null)
        {
            RenderKpis(_lastReport);
            RenderChart(_lastReport);
        }
    }

    public async Task RefreshDataAsync()
    {
        _lastReport = await _reportService.GetDiscoveryReportAsync();
        RenderKpis(_lastReport);
        RenderChart(_lastReport);

        _domainGrid.DataSource = _lastReport.DomainBreakdown.Select(d => new DomainTableRow(
            d.DomainName,
            d.TotalNodes,
            d.CompletedNodes,
            d.InProgressNodes,
            (int)Math.Round(d.CompletionPercent))).ToList();
        _domainView.PopulateColumns();
        if (_domainView.Columns["Tamamlanma"] is { } pctCol)
        {
            pctCol.ColumnEdit = _progressRepo;
            pctCol.Width = 130;
        }

        _completedGrid.DataSource = _lastReport.CompletedNodeList.Select(n => new CompletedRow(
            n.Id, n.NodeTypeName, n.DomainName, n.Title, n.DifficultyName)).ToList();
        _completedView.PopulateColumns();
        if (_completedView.Columns["Id"] is { } cId) cId.Visible = false;

        _pathsGrid.DataSource = _lastReport.SavedPaths.Select(p => new
        {
            Rota = p.Title,
            Alan = p.DomainName,
            Strateji = p.StrategyName,
            Adımİlerlemesi = $"{p.CompletedSteps}/{p.TotalSteps}",
            Durum = p.StatusName
        }).ToList();
        _pathsView.PopulateColumns();
    }

    private void RenderChart(DiscoveryReportDto report)
    {
        _domainChart.Series.Clear();
        _domainChart.Titles.Clear();

        var completedSeries = new Series("Tamamlandı", ViewType.StackedBar);
        var inProgressSeries = new Series("Sürüyor", ViewType.StackedBar);
        var remainingSeries = new Series("Keşfedilmedi", ViewType.StackedBar);

        foreach (var d in report.DomainBreakdown)
        {
            var remaining = Math.Max(0, d.TotalNodes - d.CompletedNodes - d.InProgressNodes);
            completedSeries.Points.Add(new SeriesPoint(d.DomainName, d.CompletedNodes));
            inProgressSeries.Points.Add(new SeriesPoint(d.DomainName, d.InProgressNodes));
            remainingSeries.Points.Add(new SeriesPoint(d.DomainName, remaining));
        }

        completedSeries.View.Color = AtlasTheme.EvidenceColor;
        inProgressSeries.View.Color = AtlasTheme.ConceptColor;
        remainingSeries.View.Color = AtlasTheme.IsDark ? Color.FromArgb(55, 68, 95) : Color.FromArgb(203, 213, 225);

        _domainChart.Series.AddRange(new[] { completedSeries, inProgressSeries, remainingSeries });
        _domainChart.BackColor = AtlasTheme.CardBg;

        if (_domainChart.Diagram is XYDiagram diagram)
        {
            diagram.DefaultPane.BackColor = AtlasTheme.CardBg;
            diagram.AxisX.Label.TextColor = AtlasTheme.TextPrimary;
            diagram.AxisY.Label.TextColor = AtlasTheme.TextMuted;
            diagram.AxisY.NumericScaleOptions.GridSpacing = 2;
            diagram.AxisY.NumericScaleOptions.AutoGrid = false;
        }

        _domainChart.Legend.Visibility = DevExpress.Utils.DefaultBoolean.True;
        _domainChart.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
        _domainChart.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
        _domainChart.Legend.Direction = LegendDirection.LeftToRight;
        _domainChart.Legend.TextColor = AtlasTheme.TextPrimary;
        _domainChart.Legend.BackColor = AtlasTheme.CardBg;
    }

    private void RenderKpis(DiscoveryReportDto r)
    {
        _kpiPanel.SuspendLayout();
        _kpiPanel.Controls.Clear();

        var ringCard = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0)
        };
        ringCard.Appearance.BackColor = AtlasTheme.CardBg;
        ringCard.Appearance.Options.UseBackColor = true;
        _progressRing.Dock = DockStyle.Fill;
        _progressRing.SetProgress(r.CompletedNodes, r.InProgressNodes, r.TotalNodes, "Tamamlanma");
        ringCard.Controls.Add(_progressRing);
        _kpiPanel.Controls.Add(ringCard, 0, 0);

        var items = new (string Label, string Value, Color Color)[]
        {
            ("Tamamlanan Düğüm", $"{r.CompletedNodes} / {r.TotalNodes}", AtlasTheme.EvidenceColor),
            ("Devam Eden Keşif", r.InProgressNodes.ToString(), AtlasTheme.ConceptColor),
            ("Yer İmi", r.BookmarkCount.ToString(), AtlasTheme.HypothesisColor),
            ("Günlük Notu", r.JournalEntryCount.ToString(), AtlasTheme.QuestionColor),
            ("Kayıtlı Rota", $"{r.CompletedPaths} / {r.TotalPaths} bitti", AtlasTheme.TealAccent)
        };

        for (var i = 0; i < items.Length; i++)
        {
            var (label, value, color) = items[i];
            var card = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(4, 0, i == items.Length - 1 ? 0 : 6, 0)
            };
            card.Appearance.BackColor = AtlasTheme.CardBg;
            card.Appearance.Options.UseBackColor = true;

            var stripe = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = color };
            var inner = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 14, 10, 8), BackColor = Color.Transparent };
            var lblVal = new LabelControl { Text = value, Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical };
            lblVal.Appearance.Font = new Font("Segoe UI", 17f, FontStyle.Bold);
            lblVal.Appearance.ForeColor = color;

            var lblName = new LabelControl { Text = label, Dock = DockStyle.Bottom, AutoSizeMode = LabelAutoSizeMode.Vertical };
            lblName.Appearance.Font = AtlasTheme.BodyFont;
            lblName.Appearance.ForeColor = AtlasTheme.TextMuted;

            inner.Controls.Add(lblVal);
            inner.Controls.Add(lblName);
            card.Controls.Add(inner);
            card.Controls.Add(stripe);
            _kpiPanel.Controls.Add(card, i + 1, 0);
        }

        _kpiPanel.ResumeLayout();
    }

    private sealed record DomainTableRow(string Alan, int Toplam, int Tamamlanan, int Süren, int Tamamlanma);
    private sealed record CompletedRow(Guid Id, string Tür, string Alan, string Başlık, string Zorluk);
}
