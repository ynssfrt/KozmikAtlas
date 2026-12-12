using DevExpress.Diagram.Core;
using DevExpress.Diagram.Core.Layout;
using DevExpress.Utils;
using DevExpress.XtraDiagram;
using DevExpress.XtraEditors;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class AtlasMapView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly INavigationHost _nav;

    private readonly PanelControl _toolbar = new();
    private readonly PanelControl _inspector = new();
    private readonly FlowLayoutPanel _legendBar = new();
    private readonly ComboBoxEdit _cmbDomain = new();
    private readonly CheckEdit _chkNeighborhood = new();
    private readonly TextEdit _txtMapSearch = new();
    private readonly CheckEdit _chkShowQ = new();
    private readonly CheckEdit _chkShowC = new();
    private readonly CheckEdit _chkShowH = new();
    private readonly CheckEdit _chkShowE = new();
    private readonly DiagramControl _diagram = new();
    private readonly LabelControl _lblMapStats = new();

    // Right inspector
    private readonly LabelControl _lblInspType = new();
    private readonly LabelControl _lblInspTitle = new();
    private readonly LabelControl _lblInspMeta = new();
    private readonly MemoEdit _txtInspSummary = new();
    private readonly SimpleButton _btnInspOpen = new();
    private readonly SimpleButton _btnInspFocus = new();
    private readonly SimpleButton _btnInspAi = new();

    private Guid? _focusNodeId;
    private Guid? _selectedNodeId;
    private MapGraphDto? _currentGraph;

    public AtlasMapView(ExplorationService explorationService, INavigationHost nav)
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
        Padding = new Padding(12);

        // Two-row toolbar: Row 1 = Domain + Neighborhood + Layout; Row 2 = Search + Type Filters
        _toolbar.Dock = DockStyle.Top;
        _toolbar.Height = 88;
        _toolbar.Padding = new Padding(10, 6, 10, 6);

        var lblDom = new LabelControl { Text = "Keşif Alanı:", Location = new Point(12, 14) };
        lblDom.Appearance.Font = AtlasTheme.BoldBodyFont;

        _cmbDomain.Location = new Point(92, 10);
        _cmbDomain.Size = new Size(158, 26);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Tüm Alanlar", "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 1;
        _cmbDomain.SelectedIndexChanged += async (_, _) =>
        {
            if (!_chkNeighborhood.Checked)
                await ReloadMapAsync();
        };

        _chkNeighborhood.Text = "Sadece odak düğüm çevresi";
        _chkNeighborhood.Location = new Point(260, 12);
        _chkNeighborhood.Size = new Size(195, 22);
        _chkNeighborhood.CheckedChanged += async (_, _) => await ReloadMapAsync();

        var btnReload = new SimpleButton { Text = "Tümünü Yenile", Location = new Point(462, 9), Size = new Size(105, 28) };
        btnReload.Click += async (_, _) =>
        {
            _focusNodeId = null;
            _chkNeighborhood.Checked = false;
            await ReloadMapAsync();
        };

        var btnSugiyama = new SimpleButton { Text = "Katmanlı Düzen", Location = new Point(575, 9), Size = new Size(110, 28) };
        btnSugiyama.Click += (_, _) => ApplyLayout(isTree: false);

        var btnTree = new SimpleButton { Text = "Ağaç Düzeni", Location = new Point(692, 9), Size = new Size(96, 28) };
        btnTree.Click += (_, _) => ApplyLayout(isTree: true);

        var btnFit = new SimpleButton { Text = "Ekrana Sığdır", Location = new Point(795, 9), Size = new Size(100, 28) };
        btnFit.Click += (_, _) => _diagram.FitToDrawing();

        _lblMapStats.Location = new Point(908, 15);
        _lblMapStats.Appearance.Font = AtlasTheme.CaptionFont;

        // Row 2: Live Map Search + Node Type Filters
        var lblSearch = new LabelControl { Text = "Haritada Bul:", Location = new Point(12, 52) };
        lblSearch.Appearance.Font = AtlasTheme.BoldBodyFont;

        _txtMapSearch.Location = new Point(98, 48);
        _txtMapSearch.Size = new Size(215, 26);
        _txtMapSearch.Properties.NullValuePrompt = "Düğüm adı yaz ve Enter'a bas...";
        _txtMapSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                FocusMatchingNodeOnMap();
            }
        };

        var btnFind = new SimpleButton { Text = "Bul", Location = new Point(319, 47), Size = new Size(54, 27) };
        btnFind.Click += (_, _) => FocusMatchingNodeOnMap();

        var lblTypes = new LabelControl { Text = "Göster:", Location = new Point(392, 52) };
        lblTypes.Appearance.Font = AtlasTheme.BoldBodyFont;

        ConfigureTypeFilter(_chkShowQ, "Soru", 448, AtlasTheme.QuestionColor);
        ConfigureTypeFilter(_chkShowC, "Kavram", 518, AtlasTheme.ConceptColor);
        ConfigureTypeFilter(_chkShowH, "Hipotez", 602, AtlasTheme.HypothesisColor);
        ConfigureTypeFilter(_chkShowE, "Kanıt", 686, AtlasTheme.EvidenceColor);

        _toolbar.Controls.AddRange(new Control[]
        {
            lblDom, _cmbDomain, _chkNeighborhood, btnReload, btnSugiyama, btnTree, btnFit, _lblMapStats,
            lblSearch, _txtMapSearch, btnFind, lblTypes, _chkShowQ, _chkShowC, _chkShowH, _chkShowE
        });

        // Legend bar
        _legendBar.Dock = DockStyle.Bottom;
        _legendBar.Height = 30;
        _legendBar.Padding = new Padding(10, 5, 10, 4);
        RebuildLegendBar();

        // Main Split: DiagramControl (Left) + Inspector Panel (Right)
        var body = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            FixedPanel = SplitFixedPanel.Panel2,
            SplitterPosition = 820
        };

        _diagram.Dock = DockStyle.Fill;
        _diagram.OptionsView.ShowGrid = false;
        _diagram.OptionsView.ShowRulers = false;
        _diagram.OptionsView.ShowPageBreaks = false;
        _diagram.OptionsView.CanvasSizeMode = CanvasSizeMode.AutoSize;
        _diagram.OptionsBehavior.AllowPropertiesPanel = false;
        _diagram.OptionsProtection.AllowAddRemoveItems = false;
        _diagram.OptionsProtection.AllowEditItems = false;
        _diagram.OptionsProtection.AllowMoveItems = true;
        _diagram.OptionsProtection.AllowResizeItems = false;
        _diagram.OptionsProtection.AllowRotateItems = false;

        _diagram.SelectionChanged += async (_, _) => await OnDiagramSelectionChangedAsync();
        _diagram.DoubleClick += async (_, _) =>
        {
            if (_selectedNodeId.HasValue)
                await _nav.OpenNodeDetailAsync(_selectedNodeId.Value);
        };

        body.Panel1.Controls.Add(_diagram);

        // Right Inspector Panel
        _inspector.Dock = DockStyle.Fill;
        _inspector.Padding = new Padding(12);

        var lblInspHeader = new LabelControl { Text = "Seçili Düğüm Önizlemesi", Location = new Point(12, 12) };
        lblInspHeader.Appearance.Font = AtlasTheme.SectionFont;

        _lblInspType.Location = new Point(12, 42);
        _lblInspType.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblInspType.Text = "Haritadan bir düğüm seçin";

        _lblInspTitle.Location = new Point(12, 66);
        _lblInspTitle.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblInspTitle.Size = new Size(275, 48);
        _lblInspTitle.Appearance.Font = new Font("Segoe UI", 11f, FontStyle.Bold);
        _lblInspTitle.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblInspTitle.Text = "-";

        _lblInspMeta.Location = new Point(12, 118);
        _lblInspMeta.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblInspMeta.Size = new Size(275, 36);
        _lblInspMeta.Appearance.Font = AtlasTheme.CaptionFont;
        _lblInspMeta.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        _txtInspSummary.Location = new Point(12, 160);
        _txtInspSummary.Size = new Size(275, 220);
        _txtInspSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _txtInspSummary.Properties.ReadOnly = true;
        _txtInspSummary.Properties.ScrollBars = ScrollBars.Vertical;
        _txtInspSummary.Text = "Haritada bir düğüme tıkladığınızda türü, bilimsel statüsü ve özeti burada görünür.\r\n\r\nÇift tıklayarak tam içerik ve kaynak sayfasına geçebilirsiniz.";

        _btnInspOpen.Text = "Ayrıntı Sayfasını Aç →";
        _btnInspOpen.Location = new Point(12, 392);
        _btnInspOpen.Size = new Size(275, 34);
        _btnInspOpen.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _btnInspOpen.Enabled = false;
        _btnInspOpen.Appearance.BackColor = Color.FromArgb(15, 30, 54);
        _btnInspOpen.Appearance.ForeColor = Color.White;
        _btnInspOpen.Appearance.Font = AtlasTheme.BoldBodyFont;
        _btnInspOpen.Appearance.Options.UseBackColor = true;
        _btnInspOpen.Appearance.Options.UseForeColor = true;
        _btnInspOpen.Click += async (_, _) =>
        {
            if (_selectedNodeId.HasValue)
                await _nav.OpenNodeDetailAsync(_selectedNodeId.Value);
        };

        _btnInspFocus.Text = "Bu Düğümün Çevresine Odaklan";
        _btnInspFocus.Location = new Point(12, 432);
        _btnInspFocus.Size = new Size(275, 30);
        _btnInspFocus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _btnInspFocus.Enabled = false;
        _btnInspFocus.Click += async (_, _) =>
        {
            if (_selectedNodeId.HasValue)
            {
                _focusNodeId = _selectedNodeId;
                _chkNeighborhood.Checked = true;
                await ReloadMapAsync();
            }
        };

        _btnInspAi.Text = "✦ AI Rehberine Sor";
        _btnInspAi.Location = new Point(12, 468);
        _btnInspAi.Size = new Size(275, 30);
        _btnInspAi.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _btnInspAi.Enabled = false;
        _btnInspAi.Appearance.BackColor = Color.FromArgb(67, 56, 202);
        _btnInspAi.Appearance.ForeColor = Color.White;
        _btnInspAi.Appearance.Options.UseBackColor = true;
        _btnInspAi.Appearance.Options.UseForeColor = true;
        _btnInspAi.Click += async (_, _) =>
        {
            if (_selectedNodeId.HasValue)
                await _nav.OpenAiGuideAsync(_selectedNodeId.Value);
        };

        _inspector.Controls.AddRange(new Control[]
        {
            lblInspHeader, _lblInspType, _lblInspTitle, _lblInspMeta, _txtInspSummary,
            _btnInspOpen, _btnInspFocus, _btnInspAi
        });
        body.Panel2.Controls.Add(_inspector);

        Controls.Add(body);
        Controls.Add(_legendBar);
        Controls.Add(_toolbar);
    }

    private void ConfigureTypeFilter(CheckEdit chk, string text, int x, Color color)
    {
        chk.Text = text;
        chk.Checked = true;
        chk.Location = new Point(x, 50);
        chk.Size = new Size(78, 22);
        chk.Properties.Appearance.ForeColor = color;
        chk.Properties.Appearance.Font = AtlasTheme.BoldBodyFont;
        chk.CheckedChanged += (_, _) =>
        {
            if (_currentGraph is not null)
                RenderDiagram(_currentGraph);
        };
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _toolbar.Appearance.BackColor = AtlasTheme.CardBg;
        _toolbar.Appearance.Options.UseBackColor = true;
        _inspector.Appearance.BackColor = AtlasTheme.CardBg;
        _inspector.Appearance.Options.UseBackColor = true;
        _legendBar.BackColor = AtlasTheme.CardBg;
        _diagram.BackColor = AtlasTheme.CardAltBg;
        _lblMapStats.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblInspMeta.Appearance.ForeColor = AtlasTheme.TextMuted;

        RebuildLegendBar();
        if (_currentGraph is not null)
            RenderDiagram(_currentGraph);
    }

    private void RebuildLegendBar()
    {
        _legendBar.SuspendLayout();
        _legendBar.Controls.Clear();
        AddLegendPill(_legendBar, "■ Soru (Açık Soru)", AtlasTheme.QuestionColor);
        AddLegendPill(_legendBar, "■ Kavram (Yerleşik Bilgi)", AtlasTheme.ConceptColor);
        AddLegendPill(_legendBar, "■ Hipotez (Belirsizlik İçerir)", AtlasTheme.HypothesisColor);
        AddLegendPill(_legendBar, "■ Kanıt (Kaynak Bağlı)", AtlasTheme.EvidenceColor);
        var lblHint = new LabelControl { Text = "   |   İpucu: Tek tıkla önizle, çift tıkla ayrıntıya geç.", Margin = new Padding(8, 2, 0, 0) };
        lblHint.Appearance.ForeColor = AtlasTheme.TextMuted;
        _legendBar.Controls.Add(lblHint);
        _legendBar.ResumeLayout();
    }

    private static void AddLegendPill(FlowLayoutPanel bar, string text, Color color)
    {
        var lbl = new LabelControl { Text = text, Margin = new Padding(0, 2, 14, 0) };
        lbl.Appearance.ForeColor = color;
        lbl.Appearance.Font = AtlasTheme.BoldBodyFont;
        bar.Controls.Add(lbl);
    }

    public async Task LoadMapAsync(DomainKind? domain, Guid? focusNodeId, bool neighborhoodOnly)
    {
        _focusNodeId = focusNodeId;
        _cmbDomain.SelectedIndex = domain switch
        {
            DomainKind.Evren => 1,
            DomainKind.Yasam => 2,
            DomainKind.Bilinc => 3,
            DomainKind.InsanliginGelecegi => 4,
            _ => 0
        };
        _chkNeighborhood.Checked = neighborhoodOnly && focusNodeId.HasValue;
        await ReloadMapAsync();
    }

    public async Task ReloadMapAsync()
    {
        DomainKind? domain = _cmbDomain.SelectedIndex switch
        {
            1 => DomainKind.Evren,
            2 => DomainKind.Yasam,
            3 => DomainKind.Bilinc,
            4 => DomainKind.InsanliginGelecegi,
            _ => null
        };

        _currentGraph = await _explorationService.GetKnowledgeMapAsync(
            domain,
            _focusNodeId,
            _chkNeighborhood.Checked && _focusNodeId.HasValue);

        RenderDiagram(_currentGraph);
    }

    private void FocusMatchingNodeOnMap()
    {
        var term = (_txtMapSearch.Text ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(term))
            return;

        var match = _diagram.Items.OfType<DiagramShape>()
            .FirstOrDefault(s => (s.Content ?? string.Empty).Contains(term, StringComparison.OrdinalIgnoreCase));

        if (match is null)
        {
            _nav.ShowStatus($"Haritada '{term}' içeren bir düğüm bulunamadı.", isError: true);
            return;
        }

        _diagram.SelectItem(match);
        _diagram.BringItemsIntoView(new[] { match });
        _nav.ShowStatus($"Haritada '{term}' eşleşmesine odaklanıldı.");
    }

    private bool IsTypeVisible(string nodeTypeName) => nodeTypeName switch
    {
        "Soru" => _chkShowQ.Checked,
        "Kavram" => _chkShowC.Checked,
        "Hipotez" => _chkShowH.Checked,
        "Kanıt" => _chkShowE.Checked,
        _ => true
    };

    private void RenderDiagram(MapGraphDto graph)
    {
        _diagram.BeginUpdate();
        try
        {
            _diagram.Items.Clear();
            var shapesById = new Dictionary<Guid, DiagramShape>();
            var visibleNodes = graph.Nodes.Where(n => IsTypeVisible(n.NodeTypeName)).ToList();

            foreach (var node in visibleNodes)
            {
                var statusMark = node.ProgressStatus == ProgressStatus.Completed ? " ✓" : string.Empty;
                var shape = new DiagramShape
                {
                    Shape = BasicShapes.RoundedRectangle,
                    Width = 224,
                    Height = 76,
                    Content = $"[{node.NodeTypeName.ToUpperInvariant()}]{statusMark}\n{node.Title}",
                    Tag = node.Id
                };

                var accent = AtlasTheme.GetNodeTypeColor(node.NodeTypeName);
                var focusedBg = AtlasTheme.GetNodeTypeBannerBg(node.NodeTypeName);
                shape.Appearance.BackColor = node.IsFocused ? focusedBg : AtlasTheme.GetNodeTypeSoftFill(node.NodeTypeName);
                shape.Appearance.ForeColor = node.IsFocused ? Color.White : AtlasTheme.TextPrimary;
                shape.Appearance.BorderColor = accent;
                shape.Appearance.BorderSize = node.IsFocused ? 3 : 2;
                shape.Appearance.Font = new Font("Segoe UI", 8.75f, node.IsFocused ? FontStyle.Bold : FontStyle.Regular);
                shape.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

                _diagram.Items.Add(shape);
                shapesById[node.Id] = shape;
            }

            var edgeCount = 0;
            foreach (var edge in graph.Edges)
            {
                if (!shapesById.TryGetValue(edge.SourceNodeId, out var src) ||
                    !shapesById.TryGetValue(edge.TargetNodeId, out var dst))
                {
                    continue;
                }

                var connector = new DiagramConnector
                {
                    BeginItem = src,
                    EndItem = dst,
                    Type = ConnectorType.Curved,
                    EndArrow = ArrowDescriptions.Filled90,
                    Content = edge.RelationType.ToDisplayName()
                };
                connector.Appearance.BorderColor = edge.RelationType switch
                {
                    RelationType.Destekler => AtlasTheme.EvidenceColor,
                    RelationType.Sorgular => AtlasTheme.ChallengeColor,
                    RelationType.Alternatiftir => AtlasTheme.HypothesisColor,
                    RelationType.OnKosuldur => AtlasTheme.ConceptColor,
                    _ => AtlasTheme.TextMuted
                };
                connector.Appearance.ForeColor = AtlasTheme.TextPrimary;
                connector.Appearance.Font = new Font("Segoe UI", 7.75f, FontStyle.Bold);

                _diagram.Items.Add(connector);
                edgeCount++;
            }

            _lblMapStats.Text = $"{visibleNodes.Count} düğüm • {edgeCount} bağlantı";
        }
        finally
        {
            _diagram.EndUpdate();
        }

        ApplyLayout(isTree: false);

        if (_focusNodeId.HasValue)
        {
            var focusedShape = _diagram.Items.OfType<DiagramShape>()
                .FirstOrDefault(s => s.Tag is Guid id && id == _focusNodeId.Value);
            if (focusedShape is not null)
                _diagram.SelectItem(focusedShape);
        }
    }

    private void ApplyLayout(bool isTree)
    {
        if (_diagram.Items.Count == 0)
            return;

        try
        {
            if (isTree)
            {
                _diagram.OptionsTreeLayout.Direction = LayoutDirection.TopToBottom;
                _diagram.OptionsTreeLayout.HorizontalSpacing = 60;
                _diagram.OptionsTreeLayout.VerticalSpacing = 50;
                _diagram.ApplyTreeLayout();
            }
            else
            {
                _diagram.ApplySugiyamaLayout(new SugiyamaLayoutSettings(75, 55, LayoutDirection.LeftToRight));
            }

            _diagram.FitToDrawing();
        }
        catch
        {
            _diagram.FitToDrawing();
        }
    }

    private async Task OnDiagramSelectionChangedAsync()
    {
        var selectedShape = _diagram.SelectedItems.OfType<DiagramShape>().FirstOrDefault();
        if (selectedShape?.Tag is not Guid nodeId)
        {
            _selectedNodeId = null;
            _btnInspOpen.Enabled = false;
            _btnInspFocus.Enabled = false;
            _btnInspAi.Enabled = false;
            return;
        }

        _selectedNodeId = nodeId;
        var detail = await _explorationService.GetNodeDetailAsync(nodeId, markViewed: false);
        if (detail is null)
            return;

        _lblInspType.Text = $"{detail.NodeTypeName.ToUpperInvariant()} • {detail.EpistemicStatus.ToDisplayName()}";
        _lblInspType.Appearance.ForeColor = AtlasTheme.GetNodeTypeColor(detail.NodeTypeName);
        _lblInspTitle.Text = detail.Title;
        _lblInspMeta.Text = $"Alan: {detail.DomainName} | Zorluk: {detail.DifficultyName}\nİlerleme: {detail.ProgressStatus.ToDisplayName()} | Bağlantı: {detail.Relations.Count} | Kaynak: {detail.Sources.Count}";
        _txtInspSummary.Text = $"{detail.Summary}\r\n\r\n{detail.DisplaySummary}";

        _btnInspOpen.Enabled = true;
        _btnInspFocus.Enabled = true;
        _btnInspAi.Enabled = true;
    }
}
