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

    private readonly TableLayoutPanel _root = new();
    private readonly PanelControl _hero = new();
    private readonly TableLayoutPanel _personalRow = new();
    private readonly PanelControl _continueCard = new();
    private readonly PanelControl _sparkCard = new();
    private readonly LabelControl _lblContinueTitle = new();
    private readonly LabelControl _lblContinueMeta = new();
    private readonly LabelControl _lblSparkTitle = new();
    private readonly LabelControl _lblSparkMeta = new();
    private readonly TableLayoutPanel _domainCardsPanel = new();
    private readonly LabelControl _lblSelectedDomain = new();
    private readonly GridControl _questionsGrid = new();
    private readonly GridView _questionsView = new();

    private DomainKind? _activeDomain;
    private Guid? _continueNodeId;
    private Guid? _sparkNodeId;
    private IReadOnlyList<DomainOverviewDto> _lastOverviews = Array.Empty<DomainOverviewDto>();

    public DashboardView(ExplorationService explorationService, INavigationHost nav)
    {
        _explorationService = explorationService;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += ApplyThemeColors;
        ApplyThemeColors();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(18);

        _root.Dock = DockStyle.Fill;
        _root.ColumnCount = 1;
        _root.RowCount = 5;
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 162));
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // Hero Banner
        _hero.Dock = DockStyle.Top;
        _hero.Height = 104;
        _hero.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder;
        _hero.Padding = new Padding(18, 12, 18, 12);

        var lblHeroTitle = new LabelControl
        {
            Text = "✦ Bir Sorunun Peşine Düş",
            Location = new Point(18, 14),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblHeroTitle.Appearance.Font = new Font("Segoe UI", 16.5f, FontStyle.Bold);
        lblHeroTitle.Appearance.ForeColor = Color.White;

        var lblHeroSub = new LabelControl
        {
            Text = "Dört büyük keşif alanından birini seç; bilinen olgular, bilimsel hipotezler ve açık sorular arasındaki farkı kaynaklarıyla incele.",
            Location = new Point(18, 50),
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        lblHeroSub.Appearance.Font = AtlasTheme.BodyFont;
        lblHeroSub.Appearance.ForeColor = Color.FromArgb(205, 222, 245);

        var heroBtns = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 530,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            Padding = new Padding(0, 26, 12, 0),
            BackColor = Color.Transparent
        };

        var btnQuickAi = CreateHeroButton("✦ AI Rehberi", Color.FromArgb(79, 70, 229), async () => await _nav.OpenAiGuideAsync());
        var btnQuickCompare = CreateHeroButton("⇄ Hipotez Karşılaştır", Color.FromArgb(180, 83, 9), async () => await _nav.OpenHypothesisCompareAsync());
        var btnQuickMap = CreateHeroButton("◎ 2B Bilgi Haritası", Color.FromArgb(13, 122, 122), async () => await _nav.OpenMapAsync(_activeDomain));

        heroBtns.Controls.AddRange(new Control[] { btnQuickAi, btnQuickCompare, btnQuickMap });
        _hero.Controls.AddRange(new Control[] { heroBtns, lblHeroTitle, lblHeroSub });

        // Personalized Row: Continue Exploring + Curiosity Spark
        _personalRow.Dock = DockStyle.Fill;
        _personalRow.ColumnCount = 2;
        _personalRow.RowCount = 1;
        _personalRow.Padding = new Padding(0, 8, 0, 0);
        _personalRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _personalRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        // Left: Continue Exploring Card
        _continueCard.Dock = DockStyle.Fill;
        _continueCard.Margin = new Padding(0, 0, 6, 0);
        _continueCard.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        var contStripe = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = Color.FromArgb(4, 120, 87) };
        var lblContHead = new LabelControl { Text = "▶ KALDIĞIN YERDEN DEVAM ET", Location = new Point(16, 8) };
        lblContHead.Appearance.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        lblContHead.Appearance.ForeColor = AtlasTheme.EvidenceColor;

        _lblContinueTitle.Location = new Point(16, 26);
        _lblContinueTitle.Appearance.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _lblContinueTitle.Text = "Keşfe başlamak için bir soru hazır";

        _lblContinueMeta.Location = new Point(16, 48);
        _lblContinueMeta.Appearance.Font = AtlasTheme.CaptionFont;

        var btnContinue = new SimpleButton
        {
            Text = "Devam Et →",
            Size = new Size(105, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(_continueCard.Width - 118, 22)
        };
        btnContinue.Appearance.BackColor = Color.FromArgb(4, 120, 87);
        btnContinue.Appearance.ForeColor = Color.White;
        btnContinue.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btnContinue.Appearance.Options.UseBackColor = true;
        btnContinue.Appearance.Options.UseForeColor = true;
        btnContinue.Click += async (_, _) =>
        {
            if (_continueNodeId.HasValue)
                await _nav.OpenNodeDetailAsync(_continueNodeId.Value);
        };
        _continueCard.Controls.AddRange(new Control[] { btnContinue, _lblContinueMeta, _lblContinueTitle, lblContHead, contStripe });

        // Right: Curiosity Spark Card
        _sparkCard.Dock = DockStyle.Fill;
        _sparkCard.Margin = new Padding(6, 0, 0, 0);
        _sparkCard.BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple;
        var sparkStripe = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = Color.FromArgb(180, 83, 9) };
        var lblSparkHead = new LabelControl { Text = "✦ MERAK KIVILCIMI (ÖNERİLEN BÜYÜK SORU / HİPOTEZ)", Location = new Point(16, 8) };
        lblSparkHead.Appearance.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
        lblSparkHead.Appearance.ForeColor = AtlasTheme.HypothesisColor;

        _lblSparkTitle.Location = new Point(16, 26);
        _lblSparkTitle.Appearance.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        _lblSparkTitle.Text = "-";

        _lblSparkMeta.Location = new Point(16, 48);
        _lblSparkMeta.Appearance.Font = AtlasTheme.CaptionFont;

        var btnNewSpark = new SimpleButton
        {
            Text = "↻",
            ToolTip = "Başka bir merak kıvılcımı öner",
            Size = new Size(34, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(_sparkCard.Width - 148, 22)
        };
        btnNewSpark.Click += async (_, _) => await RefreshSparkAsync();

        var btnOpenSpark = new SimpleButton
        {
            Text = "Keşfet →",
            Size = new Size(96, 30),
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(_sparkCard.Width - 108, 22)
        };
        btnOpenSpark.Appearance.BackColor = Color.FromArgb(180, 83, 9);
        btnOpenSpark.Appearance.ForeColor = Color.White;
        btnOpenSpark.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btnOpenSpark.Appearance.Options.UseBackColor = true;
        btnOpenSpark.Appearance.Options.UseForeColor = true;
        btnOpenSpark.Click += async (_, _) =>
        {
            if (_sparkNodeId.HasValue)
                await _nav.OpenNodeDetailAsync(_sparkNodeId.Value);
        };
        _sparkCard.Controls.AddRange(new Control[] { btnOpenSpark, btnNewSpark, _lblSparkMeta, _lblSparkTitle, lblSparkHead, sparkStripe });

        _personalRow.Controls.Add(_continueCard, 0, 0);
        _personalRow.Controls.Add(_sparkCard, 1, 0);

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

        var rightHeaderFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 330,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent,
            Padding = new Padding(0, 4, 0, 0)
        };

        var btnOpenSelected = new SimpleButton
        {
            Text = "Seçili Soruyu İncele →",
            Size = new Size(160, 28),
            Margin = new Padding(6, 0, 0, 0)
        };
        btnOpenSelected.Appearance.BackColor = Color.FromArgb(67, 56, 202);
        btnOpenSelected.Appearance.ForeColor = Color.White;
        btnOpenSelected.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btnOpenSelected.Appearance.Options.UseBackColor = true;
        btnOpenSelected.Appearance.Options.UseForeColor = true;
        btnOpenSelected.Click += async (_, _) => await OpenFocusedQuestionAsync();

        var btnShowAll = new SimpleButton
        {
            Text = "Tüm Alanları Göster",
            Size = new Size(145, 28)
        };
        btnShowAll.Click += async (_, _) =>
        {
            _activeDomain = null;
            await RefreshDataAsync();
        };

        rightHeaderFlow.Controls.AddRange(new Control[] { btnOpenSelected, btnShowAll });
        headerBar.Controls.AddRange(new Control[] { rightHeaderFlow, _lblSelectedDomain });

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

        _root.Controls.Add(_hero, 0, 0);
        _root.Controls.Add(_personalRow, 0, 1);
        _root.Controls.Add(_domainCardsPanel, 0, 2);
        _root.Controls.Add(headerBar, 0, 3);
        _root.Controls.Add(_questionsGrid, 0, 4);

        Controls.Add(_root);
    }

    private static SimpleButton CreateHeroButton(string text, Color bg, Func<Task> onClick)
    {
        var btn = new SimpleButton
        {
            Text = text,
            Size = new Size(162, 36),
            Margin = new Padding(8, 0, 0, 0)
        };
        btn.Appearance.BackColor = bg;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = AtlasTheme.BoldBodyFont;
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Click += async (_, _) => await onClick();
        return btn;
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _root.BackColor = AtlasTheme.SurfaceBg;
        _personalRow.BackColor = AtlasTheme.SurfaceBg;
        _hero.Appearance.BackColor = AtlasTheme.NavyPrimary;
        _hero.Appearance.Options.UseBackColor = true;
        _continueCard.Appearance.BackColor = AtlasTheme.CardBg;
        _continueCard.Appearance.BorderColor = AtlasTheme.BorderMuted;
        _continueCard.Appearance.Options.UseBackColor = true;
        _continueCard.Appearance.Options.UseBorderColor = true;
        _sparkCard.Appearance.BackColor = AtlasTheme.CardBg;
        _sparkCard.Appearance.BorderColor = AtlasTheme.BorderMuted;
        _sparkCard.Appearance.Options.UseBackColor = true;
        _sparkCard.Appearance.Options.UseBorderColor = true;
        _lblContinueTitle.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblContinueMeta.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblSparkTitle.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblSparkMeta.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblSelectedDomain.Appearance.ForeColor = AtlasTheme.TextPrimary;

        if (_lastOverviews.Count > 0)
            BuildDomainCards(_lastOverviews);
    }

    public async Task RefreshDataAsync()
    {
        _lastOverviews = await _explorationService.GetDomainOverviewsAsync();
        BuildDomainCards(_lastOverviews);
        await RefreshPersonalizedCardsAsync();
        await LoadStartingQuestionsAsync();
    }

    private async Task RefreshPersonalizedCardsAsync()
    {
        var cont = await _explorationService.GetContinueExploringAsync();
        if (cont is not null)
        {
            _continueNodeId = cont.Id;
            _lblContinueTitle.Text = Truncate(cont.Title, 52);
            _lblContinueMeta.Text = $"{cont.DomainName} • {cont.NodeTypeName} • Durum: {cont.ProgressStatus.ToDisplayName()}";
        }

        if (!_sparkNodeId.HasValue)
            await RefreshSparkAsync();
    }

    private async Task RefreshSparkAsync()
    {
        var spark = await _explorationService.GetCuriositySparkAsync(_sparkNodeId);
        if (spark is not null)
        {
            _sparkNodeId = spark.Id;
            _lblSparkTitle.Text = Truncate(spark.Title, 50);
            _lblSparkMeta.Text = $"{spark.DomainName} • {spark.NodeTypeName} • Zorluk: {spark.DifficultyName}";
        }
    }

    private static string Truncate(string value, int maxLen) =>
        value.Length <= maxLen ? value : value[..(maxLen - 1)] + "…";

    private void BuildDomainCards(IReadOnlyList<DomainOverviewDto> overviews)
    {
        _domainCardsPanel.SuspendLayout();
        _domainCardsPanel.Controls.Clear();

        for (var i = 0; i < overviews.Count; i++)
        {
            var ov = overviews[i];
            var accent = AtlasTheme.GetDomainColor(ov.Domain);
            var isSelected = _activeDomain == ov.Domain;
            var icon = ov.Domain switch
            {
                DomainKind.Evren => "✦",
                DomainKind.Yasam => "❀",
                DomainKind.Bilinc => "◈",
                DomainKind.InsanliginGelecegi => "⟐",
                _ => "•"
            };

            var card = new PanelControl
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(i == 0 ? 0 : 6, 0, i == overviews.Count - 1 ? 0 : 6, 0),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
                Cursor = Cursors.Hand
            };
            card.Appearance.BackColor = isSelected ? AtlasTheme.CardAltBg : AtlasTheme.CardBg;
            card.Appearance.BorderColor = isSelected ? accent : AtlasTheme.BorderMuted;
            card.Appearance.Options.UseBackColor = true;
            card.Appearance.Options.UseBorderColor = true;

            var topStripe = new Panel { Dock = DockStyle.Top, Height = isSelected ? 6 : 4, BackColor = accent };

            var lblTitle = new LabelControl
            {
                Text = $"{icon} {ov.DisplayName}",
                Location = new Point(12, 14),
                AutoSizeMode = LabelAutoSizeMode.Default
            };
            lblTitle.Appearance.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
            lblTitle.Appearance.ForeColor = accent;

            var lblTag = new LabelControl
            {
                Text = ov.Tagline,
                Location = new Point(12, 42),
                AutoSizeMode = LabelAutoSizeMode.Vertical,
                Size = new Size(220, 42)
            };
            lblTag.Appearance.Font = AtlasTheme.CaptionFont;
            lblTag.Appearance.ForeColor = AtlasTheme.TextMuted;
            lblTag.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

            var lblStats = new LabelControl
            {
                Text = $"{ov.QuestionCount} soru • {ov.TotalNodes} düğüm • {ov.CompletedCount} tamamlandı",
                Location = new Point(12, 92),
                AutoSizeMode = LabelAutoSizeMode.Default
            };
            lblStats.Appearance.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lblStats.Appearance.ForeColor = AtlasTheme.TextPrimary;

            var pct = ov.TotalNodes == 0 ? 0 : (int)Math.Round(ov.CompletedCount * 100.0 / ov.TotalNodes);
            var bar = new ProgressBarControl
            {
                Location = new Point(12, 114),
                Size = new Size(card.Width - 24, 16),
                Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
                EditValue = pct
            };
            bar.Properties.Maximum = 100;
            bar.Properties.ShowTitle = true;
            bar.Properties.PercentView = true;
            bar.Properties.StartColor = accent;
            bar.Properties.EndColor = accent;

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
            bar.Click += SelectDomain;

            card.Controls.AddRange(new Control[] { bar, lblStats, lblTag, lblTitle, topStripe });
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

        if (_questionsView.Columns["Id"] is { } idCol) idCol.Visible = false;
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
            await _nav.OpenNodeDetailAsync(row.Id);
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
