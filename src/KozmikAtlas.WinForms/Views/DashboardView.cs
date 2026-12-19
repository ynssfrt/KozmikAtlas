using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Controls;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class DashboardView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly INavigationHost _nav;

    private readonly TableLayoutPanel _root = new();
    private readonly CosmicStarfieldBanner _hero = new();
    private readonly LabelControl _lblHeroSub = new();
    private readonly SimpleButton _btnContinue = new();
    private readonly TableLayoutPanel _domainCardsPanel = new();
    private readonly LabelControl _lblSelectedDomain = new();
    private readonly GridControl _questionsGrid = new();
    private readonly GridView _questionsView = new();

    private DomainKind? _activeDomain;
    private Guid? _continueNodeId;
    private Guid? _lastSparkNodeId;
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
        _root.RowCount = 4;
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 128));
        _root.RowStyles.Add(new RowStyle(SizeType.Absolute, 162));
        _root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        _root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // 1. Animated Cosmic Starfield Hero Banner (replaces cramped double banner!)
        _hero.Dock = DockStyle.Fill;
        _hero.Padding = new Padding(22, 16, 22, 14);

        var lblHeroTitle = new LabelControl
        {
            Text = "✦ Bir Sorunun Peşine Düş",
            Location = new Point(22, 16),
            BackColor = Color.Transparent
        };
        lblHeroTitle.Appearance.Font = new Font("Segoe UI", 17.5f, FontStyle.Bold);
        lblHeroTitle.Appearance.ForeColor = Color.White;

        _lblHeroSub.Text = "Dört büyük keşif alanından birini seç; bilinen olgular, bilimsel hipotezler ve açık sorular arasındaki farkı kaynaklarıyla keşfet.";
        _lblHeroSub.Location = new Point(22, 52);
        _lblHeroSub.BackColor = Color.Transparent;
        _lblHeroSub.Appearance.Font = new Font("Segoe UI", 9.75f);
        _lblHeroSub.Appearance.ForeColor = Color.FromArgb(205, 224, 248);

        var heroActions = new FlowLayoutPanel
        {
            Location = new Point(20, 82),
            Size = new Size(760, 36),
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _btnContinue.Text = "▶ Kaldığın Yerden Devam Et";
        _btnContinue.Size = new Size(215, 32);
        _btnContinue.Margin = new Padding(0, 0, 10, 0);
        _btnContinue.Appearance.BackColor = Color.FromArgb(13, 148, 136);
        _btnContinue.Appearance.ForeColor = Color.White;
        _btnContinue.Appearance.Font = AtlasTheme.BoldBodyFont;
        _btnContinue.Appearance.Options.UseBackColor = true;
        _btnContinue.Appearance.Options.UseForeColor = true;
        _btnContinue.Click += async (_, _) =>
        {
            if (_continueNodeId.HasValue)
                await _nav.OpenNodeDetailAsync(_continueNodeId.Value);
        };

        var btnSpark = new SimpleButton
        {
            Text = "✦ Merak Kıvılcımı (Sürpriz Soru)",
            Size = new Size(228, 32),
            Margin = new Padding(0, 0, 10, 0)
        };
        btnSpark.Appearance.BackColor = Color.FromArgb(180, 83, 9);
        btnSpark.Appearance.ForeColor = Color.White;
        btnSpark.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnSpark.Appearance.Options.UseBackColor = true;
        btnSpark.Appearance.Options.UseForeColor = true;
        btnSpark.Click += async (_, _) => await OpenCuriositySparkAsync();

        var btnQuickMap = new SimpleButton
        {
            Text = "◎ 2B Haritayı Aç",
            Size = new Size(148, 32)
        };
        btnQuickMap.Appearance.BackColor = Color.FromArgb(67, 56, 202);
        btnQuickMap.Appearance.ForeColor = Color.White;
        btnQuickMap.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnQuickMap.Appearance.Options.UseBackColor = true;
        btnQuickMap.Appearance.Options.UseForeColor = true;
        btnQuickMap.Click += async (_, _) => await _nav.OpenMapAsync(_activeDomain);

        heroActions.Controls.AddRange(new Control[] { _btnContinue, btnSpark, btnQuickMap });
        _hero.Controls.AddRange(new Control[] { lblHeroTitle, _lblHeroSub, heroActions });

        // 2. Four Interactive Domain Cards
        _domainCardsPanel.Dock = DockStyle.Fill;
        _domainCardsPanel.ColumnCount = 4;
        _domainCardsPanel.RowCount = 1;
        _domainCardsPanel.Padding = new Padding(0, 14, 0, 10);
        for (var i = 0; i < 4; i++)
            _domainCardsPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));

        // 3. Questions Section Header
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

        var btnShowAll = new SimpleButton { Text = "Tüm Alanlar", Size = new Size(105, 28) };
        btnShowAll.Click += async (_, _) =>
        {
            _activeDomain = null;
            await RefreshDataAsync();
        };

        rightHeaderFlow.Controls.AddRange(new Control[] { btnOpenSelected, btnShowAll });
        headerBar.Controls.AddRange(new Control[] { rightHeaderFlow, _lblSelectedDomain });

        // 4. Spacious Questions Grid
        _questionsGrid.Dock = DockStyle.Fill;
        _questionsGrid.MainView = _questionsView;
        _questionsGrid.ViewCollection.Add(_questionsView);

        _questionsView.OptionsBehavior.Editable = false;
        _questionsView.OptionsView.ShowGroupPanel = false;
        _questionsView.OptionsView.EnableAppearanceEvenRow = true;
        _questionsView.OptionsSelection.EnableAppearanceFocusedCell = false;
        _questionsView.RowHeight = 34;
        _questionsView.DoubleClick += async (_, _) => await OpenFocusedQuestionAsync();
        _questionsView.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == "İlerleme" && e.CellValue is string s)
            {
                if (s == "Tamamlandı")
                {
                    e.Appearance.ForeColor = AtlasTheme.EvidenceColor;
                    e.Appearance.Font = AtlasTheme.BoldBodyFont;
                }
                else if (s == "Sürüyor")
                {
                    e.Appearance.ForeColor = AtlasTheme.ConceptColor;
                    e.Appearance.Font = AtlasTheme.BoldBodyFont;
                }
            }
        };

        _root.Controls.Add(_hero, 0, 0);
        _root.Controls.Add(_domainCardsPanel, 0, 1);
        _root.Controls.Add(headerBar, 0, 2);
        _root.Controls.Add(_questionsGrid, 0, 3);

        Controls.Add(_root);
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _root.BackColor = AtlasTheme.SurfaceBg;
        _lblSelectedDomain.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _hero.Invalidate();

        if (_lastOverviews.Count > 0)
            BuildDomainCards(_lastOverviews);
    }

    public async Task RefreshDataAsync()
    {
        _lastOverviews = await _explorationService.GetDomainOverviewsAsync();
        BuildDomainCards(_lastOverviews);

        var totalNodes = _lastOverviews.Sum(o => o.TotalNodes);
        var completedNodes = _lastOverviews.Sum(o => o.CompletedCount);
        _hero.SetDiscoveryProgress(completedNodes, totalNodes);

        var cont = await _explorationService.GetContinueExploringAsync();
        if (cont is not null)
        {
            _continueNodeId = cont.Id;
            var shortTitle = cont.Title.Length <= 58 ? cont.Title : cont.Title[..57] + "…";
            _lblHeroSub.Text = $"Sıradaki keşif: \"{shortTitle}\"  ({cont.DomainName} • {cont.ProgressStatus.ToDisplayName()})";
        }

        await LoadStartingQuestionsAsync();
    }

    private async Task OpenCuriositySparkAsync()
    {
        var spark = await _explorationService.GetCuriositySparkAsync(_lastSparkNodeId);
        if (spark is null)
            return;

        _lastSparkNodeId = spark.Id;
        _nav.ShowStatus($"✦ Merak Kıvılcımı açıldı: {spark.Title}");
        await _nav.OpenNodeDetailAsync(spark.Id);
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
                Margin = new Padding(i == 0 ? 0 : 7, 0, i == overviews.Count - 1 ? 0 : 7, 0),
                BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple,
                Cursor = Cursors.Hand
            };
            card.Appearance.BackColor = isSelected ? AtlasTheme.CardAltBg : AtlasTheme.CardBg;
            card.Appearance.BorderColor = isSelected ? accent : AtlasTheme.BorderMuted;
            card.Appearance.Options.UseBackColor = true;
            card.Appearance.Options.UseBorderColor = true;

            var topStripe = new Panel { Dock = DockStyle.Top, Height = isSelected ? 6 : 4, BackColor = accent };
            var inner = new Panel { Dock = DockStyle.Fill, Padding = new Padding(14, 10, 14, 10), BackColor = Color.Transparent };

            var lblTitle = new LabelControl
            {
                Text = $"{icon} {ov.DisplayName}",
                Dock = DockStyle.Top,
                AutoSizeMode = LabelAutoSizeMode.Vertical
            };
            lblTitle.Appearance.Font = new Font("Segoe UI", 11.5f, FontStyle.Bold);
            lblTitle.Appearance.ForeColor = accent;

            var lblTag = new LabelControl
            {
                Text = ov.Tagline,
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 4, 0, 4),
                AutoSizeMode = LabelAutoSizeMode.None
            };
            lblTag.Appearance.Font = AtlasTheme.CaptionFont;
            lblTag.Appearance.ForeColor = AtlasTheme.TextMuted;
            lblTag.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
            lblTag.Appearance.TextOptions.VAlignment = DevExpress.Utils.VertAlignment.Top;

            var lblStats = new LabelControl
            {
                Text = $"{ov.QuestionCount} soru • {ov.TotalNodes} düğüm • {ov.CompletedCount} tamamlandı",
                Dock = DockStyle.Bottom,
                Padding = new Padding(0, 2, 0, 4),
                AutoSizeMode = LabelAutoSizeMode.Vertical
            };
            lblStats.Appearance.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
            lblStats.Appearance.ForeColor = AtlasTheme.TextPrimary;

            var pct = ov.TotalNodes == 0 ? 0 : (int)Math.Round(ov.CompletedCount * 100.0 / ov.TotalNodes);
            var bar = new ProgressBarControl
            {
                Dock = DockStyle.Bottom,
                Height = 16,
                EditValue = pct
            };
            bar.Properties.Maximum = 100;
            bar.Properties.ShowTitle = true;
            bar.Properties.PercentView = true;
            bar.Properties.StartColor = accent;
            bar.Properties.EndColor = accent;

            // Smooth hover highlight feedback
            void SetHover(bool hovering)
            {
                if (isSelected)
                    return;
                card.Appearance.BorderColor = hovering ? accent : AtlasTheme.BorderMuted;
                card.Appearance.BackColor = hovering ? AtlasTheme.CardAltBg : AtlasTheme.CardBg;
                topStripe.Height = hovering ? 6 : 4;
            }

            async void SelectDomain(object? s, EventArgs e)
            {
                _activeDomain = ov.Domain;
                await RefreshDataAsync();
                _nav.ShowStatus($"'{ov.DisplayName}' alanı filtrelendi. Bir soruya çift tıklayarak ayrıntısına geçebilirsiniz.");
            }

            foreach (Control ctrl in new Control[] { card, inner, lblTitle, lblTag, lblStats, bar })
            {
                ctrl.Click += SelectDomain;
                ctrl.MouseEnter += (_, _) => SetHover(true);
                ctrl.MouseLeave += (_, _) => SetHover(false);
            }

            inner.Controls.Add(lblTag);
            inner.Controls.Add(lblTitle);
            inner.Controls.Add(lblStats);
            inner.Controls.Add(bar);
            card.Controls.Add(inner);
            card.Controls.Add(topStripe);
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
        if (_questionsView.Columns["İlerleme"] is { } c4) { c4.Width = 98; c4.MaxWidth = 115; }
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
