using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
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

    private readonly Panel _bannerPanel = new();
    private readonly LabelControl _lblBanner = new();
    private readonly PanelControl _headerCard = new();
    private readonly LabelControl _lblTitle = new();
    private readonly LabelControl _lblMeta = new();
    private readonly FlowLayoutPanel _tagsFlow = new();

    private readonly SimpleButton _btnInProgress = new();
    private readonly SimpleButton _btnComplete = new();
    private readonly SimpleButton _btnResetProgress = new();
    private readonly SimpleButton _btnBookmark = new();
    private readonly SimpleButton _btnShowOnMap = new();
    private readonly SimpleButton _btnStartRoute = new();
    private readonly SimpleButton _btnAskAi = new();
    private readonly SimpleButton _btnCompareHyp = new();

    private readonly XtraScrollableControl _cardsScroll = new();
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
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 134));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        // 1. Epistemic Honesty Banner (NFR-01)
        _bannerPanel.Dock = DockStyle.Fill;
        _bannerPanel.BackColor = AtlasTheme.GetNodeTypeBannerBg("Soru");
        _bannerPanel.Padding = new Padding(12, 6, 12, 6);
        _lblBanner.Dock = DockStyle.Fill;
        _lblBanner.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblBanner.Appearance.ForeColor = Color.White;
        _lblBanner.Text = "Bir bilgi düğümü seçin.";
        _bannerPanel.Controls.Add(_lblBanner);

        // 2. Title + Tag Chips + Action Toolbar
        _headerCard.Dock = DockStyle.Fill;
        _headerCard.Margin = new Padding(0, 8, 0, 8);
        _headerCard.Padding = new Padding(12);

        _lblTitle.Location = new Point(12, 8);
        _lblTitle.Appearance.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
        _lblTitle.Text = "Henüz bir bilgi düğümü açılmadı";

        _lblMeta.Location = new Point(12, 36);
        _lblMeta.Appearance.Font = AtlasTheme.CaptionFont;

        _tagsFlow.Location = new Point(10, 56);
        _tagsFlow.Size = new Size(1150, 28);
        _tagsFlow.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _tagsFlow.WrapContents = false;
        _tagsFlow.BackColor = Color.Transparent;

        var actionsFlow = new FlowLayoutPanel
        {
            Location = new Point(10, 86),
            Size = new Size(1150, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        ConfigureActionButton(_btnInProgress, "Sürüyor", Color.FromArgb(37, 99, 235), async () => await UpdateProgressAsync(ProgressStatus.InProgress));
        ConfigureActionButton(_btnComplete, "✓ Tamamlandı", Color.FromArgb(4, 120, 87), async () => await UpdateProgressAsync(ProgressStatus.Completed));
        ConfigureActionButton(_btnResetProgress, "Sıfırla", Color.FromArgb(100, 116, 139), async () => await ResetProgressWithConfirmAsync());
        ConfigureActionButton(_btnBookmark, "★ Yer İmi", Color.FromArgb(180, 118, 4), async () => await ToggleBookmarkAsync());
        ConfigureActionButton(_btnShowOnMap, "◎ 2B Haritada Göster", Color.FromArgb(13, 122, 122), async () =>
        {
            if (_current is not null)
                await _nav.OpenMapAsync(_current.Domain, _current.Id, true);
        });
        ConfigureActionButton(_btnStartRoute, "Rota Üret", Color.FromArgb(30, 58, 95), async () =>
        {
            if (_current is not null)
                await _nav.OpenRoutesAsync(null, _current.Id);
        });
        ConfigureActionButton(_btnAskAi, "✦ AI Rehberine Sor", Color.FromArgb(67, 56, 202), async () =>
        {
            if (_current is not null)
                await _nav.OpenAiGuideAsync(_current.Id);
        });
        ConfigureActionButton(_btnCompareHyp, "⇄ Hipotez Karşılaştır", Color.FromArgb(180, 83, 9), async () =>
        {
            if (_current is not null)
                await _nav.OpenHypothesisCompareAsync(_current.Id, null);
        });
        _btnCompareHyp.Visible = false;

        actionsFlow.Controls.AddRange(new Control[]
        {
            _btnInProgress, _btnComplete, _btnResetProgress, _btnBookmark,
            _btnShowOnMap, _btnStartRoute, _btnAskAi, _btnCompareHyp
        });

        _headerCard.Controls.AddRange(new Control[] { _lblTitle, _lblMeta, _tagsFlow, actionsFlow });

        // 3. Rich Scrollable Epistemic Cards Area
        _cardsScroll.Dock = DockStyle.Fill;
        _cardsScroll.AutoScroll = true;
        _cardsScroll.Padding = new Padding(0, 2, 6, 4);

        // 4. Bottom 3-column panel: Relations | Sources | Quick Notes
        var bottomSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 8, 0, 0)
        };
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

        var grpRelations = new GroupControl { Text = "İlişkili Düğümler (Çift tıkla → Geç)", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 6, 0) };
        _relationsGrid.Dock = DockStyle.Fill;
        _relationsGrid.MainView = _relationsView;
        _relationsGrid.ViewCollection.Add(_relationsView);
        _relationsView.OptionsBehavior.Editable = false;
        _relationsView.OptionsView.ShowGroupPanel = false;
        _relationsView.DoubleClick += async (_, _) =>
        {
            if (_relationsView.GetFocusedRow() is RelationRow r)
                await LoadNodeAsync(r.OtherNodeId);
        };
        grpRelations.Controls.Add(_relationsGrid);

        var grpSources = new GroupControl { Text = "Doğrulanabilir Kaynaklar (Çift tıkla → Tarayıcıda Aç)", Dock = DockStyle.Fill, Margin = new Padding(3, 0, 3, 0) };
        _sourcesGrid.Dock = DockStyle.Fill;
        _sourcesGrid.MainView = _sourcesView;
        _sourcesGrid.ViewCollection.Add(_sourcesView);
        _sourcesView.OptionsBehavior.Editable = false;
        _sourcesView.OptionsView.ShowGroupPanel = false;
        _sourcesView.DoubleClick += (_, _) =>
        {
            if (_sourcesView.GetFocusedRow() is SourceRow s)
                AtlasTheme.OpenExternalUrl(s.Url);
        };
        grpSources.Controls.Add(_sourcesGrid);

        var grpNotes = new GroupControl { Text = "Bu Düğüme Ait Kişisel Notlar", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
        var notesLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        notesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 54));
        notesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 46));

        _notesGrid.Dock = DockStyle.Fill;
        _notesGrid.MainView = _notesView;
        _notesGrid.ViewCollection.Add(_notesView);
        _notesView.OptionsBehavior.Editable = false;
        _notesView.OptionsView.ShowGroupPanel = false;

        var quickNotePanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
        _txtQuickNoteTitle.Dock = DockStyle.Top;
        _txtQuickNoteTitle.Properties.NullValuePrompt = "Not başlığı...";
        _txtQuickNoteBody.Dock = DockStyle.Fill;
        _txtQuickNoteBody.Properties.NullValuePrompt = "Kendi çıkarımını veya merak ettiğin noktayı kaydet...";
        var btnSaveNote = new SimpleButton { Text = "Notu Kaydet", Dock = DockStyle.Bottom, Height = 28 };
        btnSaveNote.Appearance.BackColor = Color.FromArgb(15, 30, 54);
        btnSaveNote.Appearance.ForeColor = Color.White;
        btnSaveNote.Appearance.Options.UseBackColor = true;
        btnSaveNote.Appearance.Options.UseForeColor = true;
        btnSaveNote.Click += async (_, _) => await SaveQuickNoteAsync();

        quickNotePanel.Controls.Add(_txtQuickNoteBody);
        quickNotePanel.Controls.Add(_txtQuickNoteTitle);
        quickNotePanel.Controls.Add(btnSaveNote);

        notesLayout.Controls.Add(_notesGrid, 0, 0);
        notesLayout.Controls.Add(quickNotePanel, 0, 1);
        grpNotes.Controls.Add(notesLayout);

        bottomSplit.Controls.Add(grpRelations, 0, 0);
        bottomSplit.Controls.Add(grpSources, 1, 0);
        bottomSplit.Controls.Add(grpNotes, 2, 0);

        root.Controls.Add(_bannerPanel, 0, 0);
        root.Controls.Add(_headerCard, 0, 1);
        root.Controls.Add(_cardsScroll, 0, 2);
        root.Controls.Add(bottomSplit, 0, 3);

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
        btn.Size = new Size(Math.Max(92, text.Length * 8 + 20), 28);
        btn.Margin = new Padding(0, 2, 6, 2);
        btn.Appearance.BackColor = bg;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Click += async (_, _) => await onClick();
    }

    public async Task LoadNodeAsync(Guid nodeId)
    {
        var detail = await _explorationService.GetNodeDetailAsync(nodeId, markViewed: true);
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
        _lblMeta.Text = $"Tür: {d.NodeTypeName}  |  Alan: {d.DomainName}  |  Zorluk: {d.DifficultyName}  |  İlerleme: {d.ProgressStatus.ToDisplayName()}{completedInfo}";

        _btnBookmark.Text = d.IsBookmarked ? "★ Yer İmlerinde" : "☆ Yer İmine Ekle";
        _btnCompareHyp.Visible = d.NodeTypeName == "Hipotez";

        RenderTagChips(d.Tags);
        RenderEpistemicCards(d);

        // Relations grid
        var relRows = d.Relations.Select(r => new RelationRow(
            r.OtherNodeId,
            r.IsOutgoing ? $"→ {r.RelationTypeName}" : $"← {r.RelationTypeName}",
            r.OtherNodeTypeName,
            r.OtherNodeTitle,
            r.Label)).ToList();
        _relationsGrid.DataSource = relRows;
        _relationsView.PopulateColumns();
        if (_relationsView.Columns["OtherNodeId"] is { } rcId) rcId.Visible = false;
        if (_relationsView.Columns["Yön"] is { } rcDir) rcDir.Width = 105;
        if (_relationsView.Columns["Tür"] is { } rcType) rcType.Width = 70;

        // Sources grid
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

        // Notes grid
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

        // Summary card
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

            // Two-column epistemic honesty split: Known vs Unknown!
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
            twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            twoCol.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var knownCard = CreateInfoCard(
                "✓ NEYİ BİLİYORUZ? (YERLEŞİK BİLİMSEL ÇERÇEVE)",
                d.WhatWeKnow ?? "-",
                AtlasTheme.EvidenceColor,
                AtlasTheme.GetNodeTypeSoftFill("Kanıt"),
                new Padding(0, 0, 5, 0));

            var unknownCard = CreateInfoCard(
                "? NEYİ HENÜZ BİLMİYORUZ? (AÇIK SINIRLAR VE BELİRSİZLİK)",
                d.WhatWeDoNotKnow ?? "-",
                AtlasTheme.HypothesisColor,
                AtlasTheme.GetNodeTypeSoftFill("Hipotez"),
                new Padding(5, 0, 0, 0));

            twoCol.Controls.Add(knownCard, 0, 0);
            twoCol.Controls.Add(unknownCard, 1, 0);
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(twoCol, 0, rowIdx++);
        }
        else if (d.NodeTypeName == "Kavram")
        {
            var twoCol = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = AtlasTheme.SurfaceBg
            };
            twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));

            twoCol.Controls.Add(CreateInfoCard(
                "BİLİMSEL TANIM",
                d.Definition ?? "-",
                AtlasTheme.ConceptColor,
                AtlasTheme.GetNodeTypeSoftFill("Kavram"),
                new Padding(0, 0, 5, 0)), 0, 0);

            twoCol.Controls.Add(CreateInfoCard(
                "TEMEL ÇIKARIM",
                d.KeyTakeaway ?? "-",
                AtlasTheme.TealAccent,
                AtlasTheme.CardBg,
                new Padding(5, 0, 0, 0)), 1, 0);

            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(twoCol, 0, rowIdx++);
        }
        else if (d.NodeTypeName == "Hipotez")
        {
            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(CreateInfoCard(
                "HİPOTEZ İDDİASI",
                d.Claim ?? "-",
                AtlasTheme.QuestionColor,
                AtlasTheme.CardBg), 0, rowIdx++);

            var twoCol = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = AtlasTheme.SurfaceBg
            };
            twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            twoCol.Controls.Add(CreateInfoCard(
                "⚠ BELİRSİZLİK VE SINIRLILIK NOTU (KESİNLEŞMİŞ GERÇEK DEĞİLDİR)",
                d.UncertaintyNote ?? "-",
                AtlasTheme.HypothesisColor,
                AtlasTheme.GetNodeTypeSoftFill("Hipotez"),
                new Padding(0, 0, 5, 0)), 0, 0);

            twoCol.Controls.Add(CreateInfoCard(
                "SINANABİLİRLİK / NASIL TEST EDİLİYOR?",
                d.FalsifiabilityNote ?? "-",
                AtlasTheme.TealAccent,
                AtlasTheme.CardBg,
                new Padding(5, 0, 0, 0)), 1, 0);

            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(twoCol, 0, rowIdx++);
        }
        else if (d.NodeTypeName == "Kanıt")
        {
            var twoCol = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                ColumnCount = 2,
                RowCount = 1,
                BackColor = AtlasTheme.SurfaceBg
            };
            twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            twoCol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));

            twoCol.Controls.Add(CreateInfoCard(
                $"✓ GÖZLEMSEL / DENEYSEL BULGU  •  GÜÇ: {d.EvidenceStrength?.ToDisplayName().ToUpperInvariant() ?? "-"}",
                d.EvidenceDescription ?? "-",
                AtlasTheme.EvidenceColor,
                AtlasTheme.GetNodeTypeSoftFill("Kanıt"),
                new Padding(0, 0, 5, 0)), 0, 0);

            twoCol.Controls.Add(CreateInfoCard(
                "YÖNTEM VE ÖLÇÜM NOTU",
                d.MethodologyNote ?? "-",
                AtlasTheme.ConceptColor,
                AtlasTheme.CardBg,
                new Padding(5, 0, 0, 0)), 1, 0);

            stack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            stack.Controls.Add(twoCol, 0, rowIdx++);
        }

        _cardsScroll.Controls.Add(stack);
        _cardsScroll.ResumeLayout();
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

        var stripe = new Panel
        {
            Dock = DockStyle.Left,
            Width = 5,
            BackColor = accentColor
        };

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

    private async Task UpdateProgressAsync(ProgressStatus status)
    {
        if (_current is null)
            return;

        var res = await _progressService.SetNodeProgressAsync(_current.Id, status);
        _nav.ShowStatus(res.Message, !res.IsSuccess);
        await LoadNodeAsync(_current.Id);
    }

    private async Task ResetProgressWithConfirmAsync()
    {
        if (_current is null)
            return;

        if (XtraMessageBox.Show(
                "Bu düğüm için kayıtlı ilerleme durumunu 'Başlatılmadı' olarak sıfırlamak istiyor musunuz?",
                "İlerlemeyi Sıfırla",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
        {
            return;
        }

        await UpdateProgressAsync(ProgressStatus.NotStarted);
    }

    private async Task ToggleBookmarkAsync()
    {
        if (_current is null)
            return;

        var res = await _progressService.ToggleBookmarkAsync(_current.Id);
        _nav.ShowStatus(res.Message, !res.IsSuccess);
        await LoadNodeAsync(_current.Id);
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
            await LoadNodeAsync(_current.Id);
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
