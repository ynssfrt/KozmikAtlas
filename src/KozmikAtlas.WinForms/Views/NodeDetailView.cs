using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class NodeDetailView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly ProgressService _progressService;
    private readonly INavigationHost _nav;

    private NodeDetailDto? _current;
    private bool _bindingProgress;

    private readonly Panel _bannerPanel = new();
    private readonly LabelControl _lblBanner = new();
    private readonly PanelControl _headerCard = new();
    private readonly LabelControl _lblTitle = new();
    private readonly LabelControl _lblMeta = new();
    private readonly FlowLayoutPanel _tagsFlow = new();

    private readonly ComboBoxEdit _cmbProgress = new();
    private readonly SimpleButton _btnBookmark = new();
    private readonly SimpleButton _btnShowOnMap = new();
    private readonly SimpleButton _btnStartRoute = new();
    private readonly SimpleButton _btnAskAi = new();
    private readonly SimpleButton _btnCompareHyp = new();

    private readonly XtraScrollableControl _cardsScroll = new();
    private readonly XtraTabPage _tabRelations = new();
    private readonly XtraTabPage _tabSources = new();
    private readonly XtraTabPage _tabNotes = new();
    private readonly GridControl _relationsGrid = new();
    private readonly GridView _relationsView = new();
    private readonly GridControl _sourcesGrid = new();
    private readonly GridView _sourcesView = new();
    private readonly GridControl _notesGrid = new();
    private readonly GridView _notesView = new();
    private readonly TextEdit _txtQuickNoteTitle = new();
    private readonly MemoEdit _txtQuickNoteBody = new();

    public NodeDetailView(
        ExplorationService explorationService,
        ProgressService progressService,
        INavigationHost nav)
    {
        _explorationService = explorationService;
        _progressService = progressService;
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
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 56));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 44));

        // 1. Epistemic Honesty Banner + Back Button
        _bannerPanel.Dock = DockStyle.Fill;
        _bannerPanel.BackColor = AtlasTheme.GetNodeTypeBannerBg("Soru");
        _bannerPanel.Padding = new Padding(8, 4, 12, 4);

        var btnBack = new SimpleButton
        {
            Text = "← Geri",
            Dock = DockStyle.Left,
            Width = 76
        };
        btnBack.Appearance.BackColor = Color.FromArgb(40, 255, 255, 255);
        btnBack.Appearance.ForeColor = Color.White;
        btnBack.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btnBack.Appearance.Options.UseBackColor = true;
        btnBack.Appearance.Options.UseForeColor = true;
        btnBack.Click += async (_, _) => await _nav.GoBackAsync();

        _lblBanner.Dock = DockStyle.Fill;
        _lblBanner.Padding = new Padding(10, 4, 0, 0);
        _lblBanner.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblBanner.Appearance.ForeColor = Color.White;
        _lblBanner.Text = "Bir bilgi düğümü seçin.";

        _bannerPanel.Controls.Add(_lblBanner);
        _bannerPanel.Controls.Add(btnBack);

        // 2. Clean Header Card (Responsive stack: Title + Meta + Tag Chips + Action Bar)
        _headerCard.Dock = DockStyle.Top;
        _headerCard.AutoSize = true;
        _headerCard.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _headerCard.Margin = new Padding(0, 8, 0, 8);
        _headerCard.Padding = new Padding(12, 10, 12, 8);

        var headerStack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            RowCount = 4,
            BackColor = Color.Transparent
        };
        headerStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        headerStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headerStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headerStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        headerStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblTitle.Dock = DockStyle.Top;
        _lblTitle.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblTitle.Appearance.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
        _lblTitle.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblTitle.Text = "Henüz bir bilgi düğümü açılmadı";

        _lblMeta.Dock = DockStyle.Top;
        _lblMeta.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblMeta.Padding = new Padding(0, 2, 0, 4);
        _lblMeta.Appearance.Font = AtlasTheme.CaptionFont;

        _tagsFlow.Dock = DockStyle.Top;
        _tagsFlow.AutoSize = true;
        _tagsFlow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
        _tagsFlow.WrapContents = true;
        _tagsFlow.Margin = new Padding(0, 0, 0, 4);
        _tagsFlow.BackColor = Color.Transparent;

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = true,
            BackColor = Color.Transparent
        };

        var lblProg = new LabelControl { Text = "Durum:", Margin = new Padding(2, 7, 6, 0) };
        lblProg.Appearance.Font = AtlasTheme.BoldBodyFont;

        _cmbProgress.Size = new Size(140, 28);
        _cmbProgress.Margin = new Padding(0, 2, 10, 2);
        _cmbProgress.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbProgress.Properties.Items.AddRange(new object[] { "Başlatılmadı", "Sürüyor", "✓ Tamamlandı" });
        _cmbProgress.SelectedIndexChanged += async (_, _) => await OnProgressSelectionChangedAsync();

        ConfigureActionButton(_btnBookmark, "☆ Yer İmi", Color.FromArgb(180, 118, 4), async () => await ToggleBookmarkAsync());
        ConfigureActionButton(_btnShowOnMap, "◎ Haritada Gör", Color.FromArgb(13, 122, 122), async () =>
        {
            if (_current is not null)
                await _nav.OpenMapAsync(_current.Domain, _current.Id, true);
        });
        ConfigureActionButton(_btnAskAi, "✦ AI Rehberine Sor", Color.FromArgb(67, 56, 202), async () =>
        {
            if (_current is not null)
                await _nav.OpenAiGuideAsync(_current.Id);
        });
        ConfigureActionButton(_btnStartRoute, "⤳ Rota Üret", Color.FromArgb(30, 58, 95), async () =>
        {
            if (_current is not null)
                await _nav.OpenRoutesAsync(null, _current.Id);
        });
        ConfigureActionButton(_btnCompareHyp, "⇄ Karşılaştır", Color.FromArgb(180, 83, 9), async () =>
        {
            if (_current is not null)
                await _nav.OpenHypothesisCompareAsync(_current.Id, null);
        });
        _btnCompareHyp.Visible = false;

        actionsFlow.Controls.AddRange(new Control[]
        {
            lblProg, _cmbProgress, _btnBookmark, _btnShowOnMap, _btnAskAi, _btnStartRoute, _btnCompareHyp
        });

        headerStack.Controls.Add(_lblTitle, 0, 0);
        headerStack.Controls.Add(_lblMeta, 0, 1);
        headerStack.Controls.Add(_tagsFlow, 0, 2);
        headerStack.Controls.Add(actionsFlow, 0, 3);
        _headerCard.Controls.Add(headerStack);

        // 3. Rich Scrollable Epistemic Cards
        _cardsScroll.Dock = DockStyle.Fill;
        _cardsScroll.AutoScroll = true;
        _cardsScroll.Padding = new Padding(0, 2, 6, 4);

        // 4. Clean Full-Width Bottom Tabs (Relations | Sources | Personal Notes)
        var bottomTabs = new XtraTabControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 8, 0, 0)
        };

        _tabRelations.Text = "İlişkili Düğümler (0)";
        _relationsGrid.Dock = DockStyle.Fill;
        _relationsGrid.MainView = _relationsView;
        _relationsGrid.ViewCollection.Add(_relationsView);
        _relationsView.OptionsBehavior.Editable = false;
        _relationsView.OptionsView.ShowGroupPanel = false;
        _relationsView.RowHeight = 30;
        _relationsView.DoubleClick += async (_, _) =>
        {
            if (_relationsView.GetFocusedRow() is RelationRow r)
                await LoadNodeAsync(r.OtherNodeId);
        };
        _tabRelations.Controls.Add(_relationsGrid);

        _tabSources.Text = "Doğrulanabilir Kaynaklar (0)";
        _sourcesGrid.Dock = DockStyle.Fill;
        _sourcesGrid.MainView = _sourcesView;
        _sourcesGrid.ViewCollection.Add(_sourcesView);
        _sourcesView.OptionsBehavior.Editable = false;
        _sourcesView.OptionsView.ShowGroupPanel = false;
        _sourcesView.RowHeight = 30;
        _sourcesView.DoubleClick += (_, _) =>
        {
            if (_sourcesView.GetFocusedRow() is SourceRow s)
                AtlasTheme.OpenExternalUrl(s.Url);
        };
        _tabSources.Controls.Add(_sourcesGrid);

        _tabNotes.Text = "Kişisel Notlarım (0)";
        var notesSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(6) };
        notesSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        notesSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        _notesGrid.Dock = DockStyle.Fill;
        _notesGrid.MainView = _notesView;
        _notesGrid.ViewCollection.Add(_notesView);
        _notesView.OptionsBehavior.Editable = false;
        _notesView.OptionsView.ShowGroupPanel = false;
        _notesView.RowHeight = 28;

        var quickNotePanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 0, 0, 0) };
        _txtQuickNoteTitle.Dock = DockStyle.Top;
        _txtQuickNoteTitle.Properties.NullValuePrompt = "Yeni not başlığı...";
        _txtQuickNoteBody.Dock = DockStyle.Fill;
        _txtQuickNoteBody.Properties.NullValuePrompt = "Bu düğümle ilgili kişisel notunuzu veya sorunuzu yazın...";
        var btnSaveNote = new SimpleButton { Text = "Notu Kaydet", Dock = DockStyle.Bottom, Height = 30 };
        btnSaveNote.Appearance.BackColor = Color.FromArgb(15, 30, 54);
        btnSaveNote.Appearance.ForeColor = Color.White;
        btnSaveNote.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnSaveNote.Appearance.Options.UseBackColor = true;
        btnSaveNote.Appearance.Options.UseForeColor = true;
        btnSaveNote.Click += async (_, _) => await SaveQuickNoteAsync();

        quickNotePanel.Controls.Add(_txtQuickNoteBody);
        quickNotePanel.Controls.Add(_txtQuickNoteTitle);
        quickNotePanel.Controls.Add(btnSaveNote);

        notesSplit.Controls.Add(_notesGrid, 0, 0);
        notesSplit.Controls.Add(quickNotePanel, 1, 0);
        _tabNotes.Controls.Add(notesSplit);

        bottomTabs.TabPages.AddRange(new[] { _tabRelations, _tabSources, _tabNotes });

        root.Controls.Add(_bannerPanel, 0, 0);
        root.Controls.Add(_headerCard, 0, 1);
        root.Controls.Add(_cardsScroll, 0, 2);
        root.Controls.Add(bottomTabs, 0, 3);

        Controls.Add(root);
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _headerCard.Appearance.BackColor = AtlasTheme.CardBg;
        _headerCard.Appearance.Options.UseBackColor = true;
        _lblTitle.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblMeta.Appearance.ForeColor = AtlasTheme.TextMuted;
        _cardsScroll.BackColor = AtlasTheme.SurfaceBg;

        if (_current is not null)
            RenderDetail(_current);
    }

    private static void ConfigureActionButton(SimpleButton btn, string text, Color bg, Func<Task> onClick)
    {
        btn.Text = text;
        btn.AutoWidthInLayoutControl = true;
        btn.Size = new Size(Math.Max(110, text.Length * 8 + 24), 28);
        btn.Margin = new Padding(0, 2, 8, 2);
        btn.Appearance.BackColor = bg;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Click += async (_, _) => await onClick();
    }

    public async Task LoadNodeAsync(Guid nodeId, bool markViewed = true)
    {
        var detail = await _explorationService.GetNodeDetailAsync(nodeId, markViewed: markViewed);
        if (detail is null)
        {
            _nav.ShowStatus("Seçilen bilgi düğümü bulunamadı.", isError: true);
            return;
        }

        _current = detail;
        RenderDetail(detail);
    }

    private void RenderDetail(NodeDetailDto d)
    {
        _bannerPanel.BackColor = AtlasTheme.GetNodeTypeBannerBg(d.NodeTypeName);
        _lblBanner.Text = d.EpistemicBanner;

        _lblTitle.Text = d.Title;
        var completedInfo = d.CompletedAt.HasValue
            ? $" • Tamamlandı: {d.CompletedAt.Value.ToLocalTime():dd.MM.yyyy HH:mm}"
            : string.Empty;
        _lblMeta.Text = $"Tür: {d.NodeTypeName}  |  Alan: {d.DomainName}  |  Zorluk: {d.DifficultyName}{completedInfo}";

        _bindingProgress = true;
        try
        {
            _cmbProgress.SelectedIndex = d.ProgressStatus switch
            {
                ProgressStatus.NotStarted => 0,
                ProgressStatus.InProgress => 1,
                ProgressStatus.Completed => 2,
                _ => 0
            };
        }
        finally
        {
            _bindingProgress = false;
        }

        _btnBookmark.Text = d.IsBookmarked ? "★ Yer İmlerinde" : "☆ Yer İmine Ekle";
        _btnCompareHyp.Visible = d.NodeTypeName == "Hipotez";

        RenderTagChips(d.Tags);
        RenderEpistemicCards(d);

        // Relations tab
        _tabRelations.Text = $"İlişkili Düğümler ({d.Relations.Count}) — Çift tıkla → Geç";
        var relRows = d.Relations.Select(r => new RelationRow(
            r.OtherNodeId,
            r.IsOutgoing ? $"→ {r.RelationTypeName}" : $"← {r.RelationTypeName}",
            r.OtherNodeTypeName,
            r.OtherNodeTitle,
            r.Label)).ToList();
        _relationsGrid.DataSource = relRows;
        _relationsView.PopulateColumns();
        if (_relationsView.Columns["OtherNodeId"] is { } rcId) rcId.Visible = false;
        if (_relationsView.Columns["Yön"] is { } rcDir) { rcDir.Width = 120; rcDir.MaxWidth = 140; }
        if (_relationsView.Columns["Tür"] is { } rcType) { rcType.Width = 80; rcType.MaxWidth = 95; }

        // Sources tab
        _tabSources.Text = $"Doğrulanabilir Kaynaklar ({d.Sources.Count}) — Çift tıkla → Aç";
        var srcRows = d.Sources.Select(s => new SourceRow(
            s.Title,
            s.AuthorOrOrganization,
            s.Publisher,
            s.ReliabilityNote,
            s.Url,
            s.AccessedAt.ToLocalTime().ToString("dd.MM.yyyy"))).ToList();
        _sourcesGrid.DataSource = srcRows;
        _sourcesView.PopulateColumns();
        if (_sourcesView.Columns["Url"] is { } scUrl) scUrl.Visible = false;

        // Notes tab
        _tabNotes.Text = $"Kişisel Notlarım ({d.RelatedNotes.Count})";
        var noteRows = d.RelatedNotes.Select(n => new NoteRow(
            n.Title,
            n.Body,
            n.UpdatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"))).ToList();
        _notesGrid.DataSource = noteRows;
        _notesView.PopulateColumns();
    }

    private void RenderTagChips(string tags)
    {
        _tagsFlow.SuspendLayout();
        _tagsFlow.Controls.Clear();

        if (!string.IsNullOrWhiteSpace(tags))
        {
            var list = tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            foreach (var tag in list)
            {
                var captured = tag;
                var chip = new SimpleButton
                {
                    Text = $"#{captured}",
                    Size = new Size(Math.Max(66, captured.Length * 8 + 20), 22),
                    Margin = new Padding(0, 2, 6, 0),
                    Cursor = Cursors.Hand
                };
                chip.Appearance.BackColor = AtlasTheme.CardAltBg;
                chip.Appearance.ForeColor = AtlasTheme.TealAccent;
                chip.Appearance.Font = new Font("Segoe UI", 8.25f, FontStyle.Bold);
                chip.Appearance.Options.UseBackColor = true;
                chip.Appearance.Options.UseForeColor = true;
                chip.Click += async (_, _) => await _nav.OpenSearchAsync(null, null, captured);
                _tagsFlow.Controls.Add(chip);
            }
        }

        _tagsFlow.ResumeLayout();
    }

    private void RenderEpistemicCards(NodeDetailDto d)
    {
        _cardsScroll.SuspendLayout();
        _cardsScroll.Controls.Clear();

        var stack = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1,
            BackColor = AtlasTheme.SurfaceBg
        };
        stack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var rowIdx = 0;

        stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        stack.Controls.Add(CreateInfoCard(
            "GENEL ÖZET",
            d.Summary,
            AtlasTheme.GetNodeTypeColor(d.NodeTypeName),
            AtlasTheme.CardBg), 0, rowIdx++);

        if (d.NodeTypeName == "Soru")
        {
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(CreateInfoCard(
                "BÜYÜK SORU VE ÖĞRENME HEDEFİ",
                $"{d.QuestionText ?? d.Title}\r\n\r\nÖğrenme Hedefi: {d.LearningObjective ?? "-"}",
                AtlasTheme.QuestionColor,
                AtlasTheme.GetNodeTypeSoftFill("Soru")), 0, rowIdx++);

            var twoCol = CreateTwoColumnRow(
                CreateInfoCard("✓ NEYİ BİLİYORUZ? (YERLEŞİK BİLİMSEL ÇERÇEVE)", d.WhatWeKnow ?? "-", AtlasTheme.EvidenceColor, AtlasTheme.GetNodeTypeSoftFill("Kanıt"), new Padding(0, 0, 5, 0)),
                CreateInfoCard("? NEYİ HENÜZ BİLMİYORUZ? (AÇIK SINIRLAR VE BELİRSİZLİK)", d.WhatWeDoNotKnow ?? "-", AtlasTheme.HypothesisColor, AtlasTheme.GetNodeTypeSoftFill("Hipotez"), new Padding(5, 0, 0, 0)));

            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(twoCol, 0, rowIdx++);
        }
        else if (d.NodeTypeName == "Kavram")
        {
            var twoCol = CreateTwoColumnRow(
                CreateInfoCard("BİLİMSEL TANIM", d.Definition ?? "-", AtlasTheme.ConceptColor, AtlasTheme.GetNodeTypeSoftFill("Kavram"), new Padding(0, 0, 5, 0)),
                CreateInfoCard("TEMEL ÇIKARIM", d.KeyTakeaway ?? "-", AtlasTheme.TealAccent, AtlasTheme.CardBg, new Padding(5, 0, 0, 0)),
                55, 45);
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(twoCol, 0, rowIdx++);
        }
        else if (d.NodeTypeName == "Hipotez")
        {
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(CreateInfoCard("HİPOTEZ İDDİASI", d.Claim ?? "-", AtlasTheme.QuestionColor, AtlasTheme.CardBg), 0, rowIdx++);

            var twoCol = CreateTwoColumnRow(
                CreateInfoCard("⚠ BELİRSİZLİK VE SINIRLILIK NOTU (KESİNLEŞMİŞ GERÇEK DEĞİLDİR)", d.UncertaintyNote ?? "-", AtlasTheme.HypothesisColor, AtlasTheme.GetNodeTypeSoftFill("Hipotez"), new Padding(0, 0, 5, 0)),
                CreateInfoCard("SINANABİLİRLİK / NASIL TEST EDİLİYOR?", d.FalsifiabilityNote ?? "-", AtlasTheme.TealAccent, AtlasTheme.CardBg, new Padding(5, 0, 0, 0)));
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(twoCol, 0, rowIdx++);
        }
        else if (d.NodeTypeName == "Kanıt")
        {
            var twoCol = CreateTwoColumnRow(
                CreateInfoCard($"✓ GÖZLEMSEL / DENEYSEL BULGU  •  GÜÇ: {d.EvidenceStrength?.ToDisplayName().ToUpperInvariant() ?? "-"}", d.EvidenceDescription ?? "-", AtlasTheme.EvidenceColor, AtlasTheme.GetNodeTypeSoftFill("Kanıt"), new Padding(0, 0, 5, 0)),
                CreateInfoCard("YÖNTEM VE ÖLÇÜM NOTU", d.MethodologyNote ?? "-", AtlasTheme.ConceptColor, AtlasTheme.CardBg, new Padding(5, 0, 0, 0)),
                60, 40);
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(twoCol, 0, rowIdx++);
        }

        _cardsScroll.Controls.Add(stack);
        _cardsScroll.ResumeLayout();
    }

    private static TableLayoutPanel CreateTwoColumnRow(Control left, Control right, float leftPct = 50, float rightPct = 50)
    {
        var twoCol = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 2,
            RowCount = 1,
            Margin = new Padding(0, 0, 0, 6),
            BackColor = AtlasTheme.SurfaceBg
        };
        twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, leftPct));
        twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, rightPct));
        twoCol.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        twoCol.Controls.Add(left, 0, 0);
        twoCol.Controls.Add(right, 1, 0);
        return twoCol;
    }

    private static PanelControl CreateInfoCard(
        string heading,
        string body,
        Color accentColor,
        Color fillColor,
        Padding? customMargin = null)
    {
        var card = new PanelControl
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = customMargin ?? new Padding(0, 0, 0, 8),
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };
        card.Appearance.BackColor = fillColor;
        card.Appearance.BorderColor = AtlasTheme.BorderMuted;
        card.Appearance.Options.UseBackColor = true;
        card.Appearance.Options.UseBorderColor = true;

        var stripe = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = accentColor };
        var inner = new Panel
        {
            Dock = DockStyle.Fill,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(12, 8, 12, 10),
            BackColor = Color.Transparent
        };

        var lblBody = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = body,
            Padding = new Padding(0, 4, 0, 0)
        };
        lblBody.Appearance.Font = new Font("Segoe UI", 9.75f);
        lblBody.Appearance.ForeColor = AtlasTheme.TextPrimary;
        lblBody.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        var lblHead = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Text = heading
        };
        lblHead.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        lblHead.Appearance.ForeColor = accentColor;

        inner.Controls.Add(lblBody);
        inner.Controls.Add(lblHead);
        card.Controls.Add(inner);
        card.Controls.Add(stripe);
        return card;
    }

    private async Task OnProgressSelectionChangedAsync()
    {
        if (_bindingProgress || _current is null)
            return;

        var target = _cmbProgress.SelectedIndex switch
        {
            0 => ProgressStatus.NotStarted,
            1 => ProgressStatus.InProgress,
            2 => ProgressStatus.Completed,
            _ => _current.ProgressStatus
        };

        if (target == _current.ProgressStatus)
            return;

        if (target == ProgressStatus.NotStarted &&
            XtraMessageBox.Show(
                "Bu düğüm için kayıtlı ilerleme durumunu 'Başlatılmadı' olarak sıfırlamak istiyor musunuz?",
                "İlerlemeyi Sıfırla",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            RenderDetail(_current);
            return;
        }

        var res = await _progressService.SetNodeProgressAsync(_current.Id, target);
        _nav.ShowStatus(res.Message, !res.IsSuccess);
        await LoadNodeAsync(_current.Id, markViewed: false);
    }

    private async Task ToggleBookmarkAsync()
    {
        if (_current is null)
            return;

        var res = await _progressService.ToggleBookmarkAsync(_current.Id);
        _nav.ShowStatus(res.Message, !res.IsSuccess);
        await LoadNodeAsync(_current.Id, markViewed: false);
    }

    private async Task SaveQuickNoteAsync()
    {
        if (_current is null)
            return;

        var res = await _progressService.SaveJournalEntryAsync(
            null,
            _current.Id,
            _txtQuickNoteTitle.Text,
            _txtQuickNoteBody.Text);

        _nav.ShowStatus(res.Message, !res.IsSuccess);
        if (res.IsSuccess)
        {
            _txtQuickNoteTitle.Text = string.Empty;
            _txtQuickNoteBody.Text = string.Empty;
            await LoadNodeAsync(_current.Id, markViewed: false);
        }
        else
        {
            XtraMessageBox.Show(res.Message, "Doğrulama Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private sealed record RelationRow(Guid OtherNodeId, string Yön, string Tür, string Düğüm, string Açıklama);
    private sealed record SourceRow(string Kaynak, string YazarKurum, string Yayın, string Güvenilirlik, string Url, string Erişim);
    private sealed record NoteRow(string Başlık, string İçerik, string Güncellendi);
}
