using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class DashboardView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly INavigationHost _nav;

    private readonly TableLayoutPanel _domainCardsPanel = new();
    private readonly LabelControl _lblSelectedDomain = new();
    private readonly GridControl _questionsGrid = new();
    private readonly GridView _questionsView = new();
    private DomainKind? _activeDomain;

    public DashboardView(ExplorationService explorationService, INavigationHost nav)
    {
        _explorationService = explorationService;
        _nav = nav;
        InitializeLayout();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = AtlasTheme.SurfaceBg;
        Padding = new Padding(18);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = AtlasTheme.SurfaceBg
        };
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 155));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Hero Banner
        var hero = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 96,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder,
            Padding = new Padding(18, 12, 18, 12)
        };
        hero.Appearance.BackColor = AtlasTheme.NavyPrimary;
        hero.Appearance.Options.UseBackColor = true;

        var lblHeroTitle = new LabelControl
        {
            Text = "Bir Sorunun Peşine Düş",
            Location = new Point(18, 12),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblHeroTitle.Appearance.Font = new Font("Segoe UI", 16f, FontStyle.Bold);
        lblHeroTitle.Appearance.ForeColor = Color.White;

        var lblHeroSub = new LabelControl
        {
            Text = "Dört büyük keşif alanından birini seç; bilinen olgular, bilimsel hipotezler ve açık sorular arasındaki farkı kaynaklarıyla incele.",
            Location = new Point(18, 46),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblHeroSub.Appearance.Font = AtlasTheme.BodyFont;
        lblHeroSub.Appearance.ForeColor = Color.FromArgb(205, 220, 240);

        var btnQuickMap = new SimpleButton
        {
            Text = "2B Bilgi Haritasını Aç",
            Size = new Size(170, 34),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(hero.Width - 365, 30)
        };
        btnQuickMap.Appearance.BackColor = AtlasTheme.TealAccent;
        btnQuickMap.Appearance.ForeColor = Color.White;
        btnQuickMap.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnQuickMap.Appearance.Options.UseBackColor = true;
        btnQuickMap.Appearance.Options.UseForeColor = true;
        btnQuickMap.Click += async (_, _) => await _nav.OpenMapAsync(_activeDomain);

        var btnQuickCompare = new SimpleButton
        {
            Text = "Hipotezleri Karşılaştır",
            Size = new Size(170, 34),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(hero.Width - 185, 30)
        };
        btnQuickCompare.Appearance.BackColor = AtlasTheme.HypothesisColor;
        btnQuickCompare.Appearance.ForeColor = Color.White;
        btnQuickCompare.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnQuickCompare.Appearance.Options.UseBackColor = true;
        btnQuickCompare.Appearance.Options.UseForeColor = true;
        btnQuickCompare.Click += async (_, _) => await _nav.OpenHypothesisCompareAsync();

        hero.Controls.AddRange(new Control[] { lblHeroTitle, lblHeroSub, btnQuickMap, btnQuickCompare });

        // 4 Domain Cards Row
        _domainCardsPanel.Dock = DockStyle.Fill;
        _domainCardsPanel.ColumnCount = 4;
        _domainCardsPanel.RowCount = 1;
        _domainCardsPanel.Padding = new Padding(0, 12, 0, 8);
        for (var i = 0; i < 4; i++)
            _domainCardsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        // Section Header for Starting Questions
        var headerBar = new Panel { Dock = DockStyle.Top, Height = 38, BackColor = Color.Transparent };
        _lblSelectedDomain.Text = "Başlangıç Soruları — Tüm Alanlar";
        _lblSelectedDomain.Location = new Point(2, 8);
        _lblSelectedDomain.Appearance.Font = AtlasTheme.SectionFont;
        _lblSelectedDomain.Appearance.ForeColor = AtlasTheme.TextPrimary;

        var btnShowAll = new SimpleButton
        {
            Text = "Tüm Alanları Göster",
            Size = new Size(145, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(headerBar.Width - 315, 5)
        };
        btnShowAll.Click += async (_, _) =>
        {
            _activeDomain = null;
            await LoadStartingQuestionsAsync();
        };

        var btnOpenSelected = new SimpleButton
        {
            Text = "Seçili Soruyu İncele →",
            Size = new Size(160, 28),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(headerBar.Width - 160, 5)
        };
        btnOpenSelected.Appearance.BackColor = AtlasTheme.QuestionColor;
        btnOpenSelected.Appearance.ForeColor = Color.White;
        btnOpenSelected.Appearance.Options.UseBackColor = true;
        btnOpenSelected.Appearance.Options.UseForeColor = true;
        btnOpenSelected.Click += async (_, _) => await OpenFocusedQuestionAsync();

        headerBar.Controls.AddRange(new Control[] { _lblSelectedDomain, btnShowAll, btnOpenSelected });

        // Questions Grid
        _questionsGrid.Dock = DockStyle.Fill;
        _questionsGrid.MainView = _questionsView;
        _questionsGrid.ViewCollection.Add(_questionsView);

        _questionsView.OptionsBehavior.Editable = false;
        _questionsView.OptionsView.ShowGroupPanel = false;
        _questionsView.OptionsView.EnableAppearanceEvenRow = true;
        _questionsView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _questionsView.RowHeight = 32;
        _questionsView.DoubleClick += async (_, _) => await OpenFocusedQuestionAsync();

        root.Controls.Add(hero, 0, 0);
        root.Controls.Add(_domainCardsPanel, 0, 1);
        root.Controls.Add(headerBar, 0, 2);
        root.Controls.Add(_questionsGrid, 0, 3);

        Controls.Add(root);
    }

    public async Task RefreshDataAsync()
    {
        var overviews = await _explorationService.GetDomainOverviewsAsync();
        BuildDomainCards(overviews);
        await LoadStartingQuestionsAsync();
    }

    private void BuildDomainCards(IReadOnlyList<DomainOverviewDto> overviews)
    {
        _domainCardsPanel.SuspendLayout();
        _domainCardsPanel.Controls.Clear();

        for (var i = 0; i < overviews.Count; i++)
        {
            var ov = overviews[i];
            var accent = AtlasTheme.GetDomainColor(ov.Domain);
            var isSelected = _activeDomain == ov.Domain;

            var card = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(i == 0 ? 0 : 6, 0, i == overviews.Count - 1 ? 0 : 6, 0),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
                Cursor = Cursors.Hand
            };
            card.Appearance.BackColor = isSelected ? Color.FromArgb(236, 244, 255) : AtlasTheme.CardBg;
            card.Appearance.BorderColor = isSelected ? accent : AtlasTheme.BorderMuted;
            card.Appearance.Options.UseBackColor = true;
            card.Appearance.Options.UseBorderColor = true;

            var topStripe = new Panel { Dock = DockStyle.Top, Height = 5, BackColor = accent };

            var lblTitle = new LabelControl
            {
                Text = ov.DisplayName,
                Location = new Point(12, 14),
                AutoSizeMode = LabelAutoSizeMode.Default
            };
            lblTitle.Appearance.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblTitle.Appearance.ForeColor = accent;

            var lblTag = new LabelControl
            {
                Text = ov.Tagline,
                Location = new Point(12, 40),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Size = new Size(210, 44)
            };
            lblTag.Appearance.Font = AtlasTheme.CaptionFont;
            lblTag.Appearance.ForeColor = AtlasTheme.TextMuted;
            lblTag.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            var lblStats = new LabelControl
            {
                Text = $"{ov.QuestionCount} ana soru • {ov.TotalNodes} düğüm • {ov.CompletedCount} tamamlandı",
                Location = new Point(12, 98),
                AutoSizeMode = LabelAutoSizeMode.Default
            };
            lblStats.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
            lblStats.Appearance.ForeColor = AtlasTheme.TextPrimary;

            async void SelectDomain(object? s, EventArgs e)
            {
                _activeDomain = ov.Domain;
                await RefreshDataAsync();
                _nav.ShowStatus($"'{ov.DisplayName}' alanı seçildi. Sorulardan birine çift tıklayarak keşfe başlayabilirsiniz.");
            }

            card.Click += SelectDomain;
            lblTitle.Click += SelectDomain;
            lblTag.Click += SelectDomain;
            lblStats.Click += SelectDomain;

            card.Controls.AddRange(new Control[] { lblStats, lblTag, lblTitle, topStripe });
            _domainCardsPanel.Controls.Add(card, i, 0);
        }

        _domainCardsPanel.ResumeLayout();
    }

    private async Task LoadStartingQuestionsAsync()
    {
        var criteria = new KnowledgeSearchCriteria(Domain: _activeDomain, NodeType: "Soru");
        var questions = await _explorationService.SearchNodesAsync(criteria);

        _lblSelectedDomain.Text = _activeDomain.HasValue
            ? $"Başlangıç Soruları — {_activeDomain.Value.ToDisplayName()} ({questions.Count} soru)"
            : $"Başlangıç Soruları — Tüm Alanlar ({questions.Count} soru)";

        var rows = questions.Select(q => new QuestionRow(
            q.Id,
            q.DomainName,
            q.Title,
            q.DifficultyName,
            q.ProgressStatus.ToDisplayName(),
            q.IsBookmarked ? "★" : "",
            q.Summary)).ToList();

        _questionsGrid.DataSource = rows;
        _questionsView.PopulateColumns();

        if (_questionsView.Columns["Id"] is { } idCol)
            idCol.Visible = false;
        if (_questionsView.Columns["Alan"] is { } c1) { c1.Width = 125; c1.MaxWidth = 160; }
        if (_questionsView.Columns["Soru"] is { } c2) { c2.Width = 310; }
        if (_questionsView.Columns["Zorluk"] is { } c3) { c3.Width = 85; c3.MaxWidth = 100; }
        if (_questionsView.Columns["İlerleme"] is { } c4) { c4.Width = 95; c4.MaxWidth = 115; }
        if (_questionsView.Columns["Yerİmi"] is { } c5) { c5.Caption = "★"; c5.Width = 36; c5.MaxWidth = 42; }
        if (_questionsView.Columns["Özet"] is { } c6) { c6.Width = 420; }
    }

    private async Task OpenFocusedQuestionAsync()
    {
        if (_questionsView.GetFocusedRow() is QuestionRow row)
        {
            await _nav.OpenNodeDetailAsync(row.Id);
        }
    }

    private sealed record QuestionRow(
        Guid Id,
        string Alan,
        string Soru,
        string Zorluk,
        string İlerleme,
        string Yerİmi,
        string Özet);
}
