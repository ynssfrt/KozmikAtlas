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
    private readonly LabelControl _lblTitle = new();
    private readonly LabelControl _lblMeta = new();

    private readonly SimpleButton _btnInProgress = new();
    private readonly SimpleButton _btnComplete = new();
    private readonly SimpleButton _btnResetProgress = new();
    private readonly SimpleButton _btnBookmark = new();
    private readonly SimpleButton _btnShowOnMap = new();
    private readonly SimpleButton _btnStartRoute = new();
    private readonly SimpleButton _btnAskAi = new();
    private readonly SimpleButton _btnCompareHyp = new();

    private readonly MemoEdit _txtContent = new();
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
            RowCount = 4
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 46));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 54));

        // 1. Epistemic Honesty Banner (NFR-01)
        _bannerPanel.Dock = DockStyle.Fill;
        _bannerPanel.BackColor = AtlasTheme.QuestionColor;
        _bannerPanel.Padding = new Padding(12, 6, 12, 6);
        _lblBanner.Dock = DockStyle.Fill;
        _lblBanner.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblBanner.Appearance.ForeColor = Color.White;
        _lblBanner.Text = "Bir bilgi düğümü seçin.";
        _bannerPanel.Controls.Add(_lblBanner);

        // 2. Title + Action Toolbar
        var headerCard = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 8, 0, 8),
            Padding = new Padding(12)
        };
        headerCard.Appearance.BackColor = AtlasTheme.CardBg;
        headerCard.Appearance.Options.UseBackColor = true;

        _lblTitle.Location = new Point(12, 8);
        _lblTitle.Appearance.Font = new Font("Segoe UI", 14.5f, FontStyle.Bold);
        _lblTitle.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblTitle.Text = "Henüz bir bilgi düğümü açılmadı";

        _lblMeta.Location = new Point(12, 36);
        _lblMeta.Appearance.Font = AtlasTheme.CaptionFont;
        _lblMeta.Appearance.ForeColor = AtlasTheme.TextMuted;

        var actionsFlow = new FlowLayoutPanel
        {
            Location = new Point(10, 60),
            Size = new Size(1150, 36),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        ConfigureActionButton(_btnInProgress, "Sürüyor", Color.FromArgb(37, 99, 235), async () => await UpdateProgressAsync(ProgressStatus.InProgress));
        ConfigureActionButton(_btnComplete, "✓ Tamamlandı", AtlasTheme.EvidenceColor, async () => await UpdateProgressAsync(ProgressStatus.Completed));
        ConfigureActionButton(_btnResetProgress, "Sıfırla", Color.FromArgb(100, 116, 139), async () => await ResetProgressWithConfirmAsync());
        ConfigureActionButton(_btnBookmark, "★ Yer İmi", Color.FromArgb(202, 138, 4), async () => await ToggleBookmarkAsync());
        ConfigureActionButton(_btnShowOnMap, "2B Haritada Göster", AtlasTheme.TealAccent, async () =>
        {
            if (_current is not null)
                await _nav.OpenMapAsync(_current.Domain, _current.Id, true);
        });
        ConfigureActionButton(_btnStartRoute, "Rota Üret", AtlasTheme.NavySecondary, async () =>
        {
            if (_current is not null)
                await _nav.OpenRoutesAsync(null, _current.Id);
        });
        ConfigureActionButton(_btnAskAi, "✦ AI Rehberine Sor", AtlasTheme.QuestionColor, async () =>
        {
            if (_current is not null)
                await _nav.OpenAiGuideAsync(_current.Id);
        });
        ConfigureActionButton(_btnCompareHyp, "Hipotez Karşılaştır", AtlasTheme.HypothesisColor, async () =>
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

        headerCard.Controls.AddRange(new Control[] { _lblTitle, _lblMeta, actionsFlow });

        // 3. Structured Epistemic Content Area
        _txtContent.Dock = DockStyle.Fill;
        _txtContent.Properties.ReadOnly = true;
        _txtContent.Properties.ScrollBars = ScrollBars.Vertical;
        _txtContent.Properties.Appearance.Font = new Font("Segoe UI", 10.25f);
        _txtContent.Properties.Appearance.BackColor = Color.White;
        _txtContent.Properties.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _txtContent.Properties.Appearance.Options.UseBackColor = true;
        _txtContent.Properties.Appearance.Options.UseForeColor = true;

        // 4. Bottom 3-column panel: Relations | Sources | Quick Notes
        var bottomSplit = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0, 10, 0, 0)
        };
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
        bottomSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));

        // Relations Group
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

        // Sources Group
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

        // Notes Group
        var grpNotes = new GroupControl { Text = "Bu Düğüme Ait Kişisel Notlar", Dock = DockStyle.Fill, Margin = new Padding(6, 0, 0, 0) };
        var notesLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        notesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        notesLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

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
        btnSaveNote.Appearance.BackColor = AtlasTheme.NavyPrimary;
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
        root.Controls.Add(headerCard, 0, 1);
        root.Controls.Add(_txtContent, 0, 2);
        root.Controls.Add(bottomSplit, 0, 3);

        Controls.Add(root);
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
        _bannerPanel.BackColor = AtlasTheme.GetNodeTypeColor(d.NodeTypeName);
        _lblBanner.Text = d.EpistemicBanner;

        _lblTitle.Text = $"{d.Title}";
        var completedInfo = d.CompletedAt.HasValue
            ? $" • Tamamlandı: {d.CompletedAt.Value.ToLocalTime():dd.MM.yyyy HH:mm}"
            : string.Empty;
        _lblMeta.Text = $"Tür: {d.NodeTypeName}  |  Alan: {d.DomainName}  |  Zorluk: {d.DifficultyName}  |  İlerleme: {d.ProgressStatus.ToDisplayName()}{completedInfo}  |  Etiketler: {(string.IsNullOrWhiteSpace(d.Tags) ? "-" : d.Tags)}";

        _btnBookmark.Text = d.IsBookmarked ? "★ Yer İmlerinde" : "☆ Yer İmine Ekle";
        _btnCompareHyp.Visible = d.NodeTypeName == "Hipotez";

        var lines = new List<string>
        {
            "GENEL ÖZET",
            d.Summary,
            ""
        };

        if (d.NodeTypeName == "Soru")
        {
            lines.Add("ANA SORU");
            lines.Add(d.QuestionText ?? d.Title);
            lines.Add("");
            lines.Add("ÖĞRENME HEDEFİ");
            lines.Add(d.LearningObjective ?? "-");
            lines.Add("");
            lines.Add("NEYİ BİLİYORUZ? (YERLEŞİK BİLİMSEL ÇERÇEVE)");
            lines.Add(d.WhatWeKnow ?? "-");
            lines.Add("");
            lines.Add("NEYİ HENÜZ BİLMİYORUZ? (AÇIK SINIRLAR VE BELİRSİZLİK)");
            lines.Add(d.WhatWeDoNotKnow ?? "-");
        }
        else if (d.NodeTypeName == "Kavram")
        {
            lines.Add("BİLİMSEL TANIM");
            lines.Add(d.Definition ?? "-");
            lines.Add("");
            lines.Add("TEMEL ÇIKARIM");
            lines.Add(d.KeyTakeaway ?? "-");
        }
        else if (d.NodeTypeName == "Hipotez")
        {
            lines.Add("HİPOTEZ İDDİASI");
            lines.Add(d.Claim ?? "-");
            lines.Add("");
            lines.Add("BELİRSİZLİK VE SINIRLILIK NOTU (KESİNLEŞMİŞ GERÇEK DEĞİLDİR)");
            lines.Add(d.UncertaintyNote ?? "-");
            lines.Add("");
            lines.Add("SINANABİLİRLİK / NASIL TEST EDİLİYOR?");
            lines.Add(d.FalsifiabilityNote ?? "-");
        }
        else if (d.NodeTypeName == "Kanıt")
        {
            lines.Add($"KANIT GÜCÜ: {d.EvidenceStrength?.ToDisplayName() ?? "-"}");
            lines.Add("");
            lines.Add("GÖZLEMSEL / DENEYSEL BULGU");
            lines.Add(d.EvidenceDescription ?? "-");
            lines.Add("");
            lines.Add("YÖNTEM NOTU");
            lines.Add(d.MethodologyNote ?? "-");
        }

        _txtContent.Text = string.Join(Environment.NewLine, lines);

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
