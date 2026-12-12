using System.Diagnostics;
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
    private readonly ComboBoxEdit _cmbColorMode = new();
    private readonly CheckEdit _chkNeighborhood = new();
    private readonly CheckEdit _chkHighlight1Hop = new();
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
    private readonly LabelControl _lblNeighborsHead = new();
    private readonly ListBoxControl _lstNeighbors = new();
    private readonly SimpleButton _btnInspOpen = new();
    private readonly SimpleButton _btnInspFocus = new();
    private readonly SimpleButton _btnInspAi = new();

    private Guid? _focusNodeId;
    private Guid? _selectedNodeId;
    private MapGraphDto? _currentGraph;
    private MapGraphDto? _visibleGraph;
    private Dictionary<Guid, MapNodeDto> _visibleNodesById = new();
    private Dictionary<Guid, MapEdgeDto> _visibleEdgesById = new();

    private bool IsHeatmapMode => _cmbColorMode.SelectedIndex == 1;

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

        // Two-row toolbar
        _toolbar.Dock = DockStyle.Top;
        _toolbar.Height = 90;
        _toolbar.Padding = new Padding(10, 6, 10, 6);

        // Row 1: Domain + Color Mode + Neighborhood + Layout + Zoom + Export
        var lblDom = new LabelControl { Text = "Alan:", Location = new Point(12, 14) };
        lblDom.Appearance.Font = AtlasTheme.BoldBodyFont;

        _cmbDomain.Location = new Point(52, 10);
        _cmbDomain.Size = new Size(148, 26);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Tüm Alanlar", "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 1;
        _cmbDomain.SelectedIndexChanged += async (_, _) =>
        {
            if (!_chkNeighborhood.Checked)
                await ReloadMapAsync();
        };

        _cmbColorMode.Location = new Point(208, 10);
        _cmbColorMode.Size = new Size(202, 26);
        _cmbColorMode.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbColorMode.Properties.Items.AddRange(new object[]
        {
            "Renk: Düğüm Türü (Epistemik)",
            "Renk: İlerleme Isı Haritası"
        });
        _cmbColorMode.SelectedIndex = 0;
        _cmbColorMode.SelectedIndexChanged += (_, _) =>
        {
            RebuildLegendBar();
            ApplyVisualStyles(_selectedNodeId);
        };

        var btnReload = new SimpleButton { Text = "Yenile", Location = new Point(418, 9), Size = new Size(70, 28) };
        btnReload.Click += async (_, _) =>
        {
            _focusNodeId = null;
            _chkNeighborhood.Checked = false;
            await ReloadMapAsync();
        };

        var btnSugiyama = new SimpleButton { Text = "Katmanlı", Location = new Point(494, 9), Size = new Size(78, 28) };
        btnSugiyama.Click += (_, _) => ApplyLayout(isTree: false);

        var btnTree = new SimpleButton { Text = "Ağaç", Location = new Point(578, 9), Size = new Size(62, 28) };
        btnTree.Click += (_, _) => ApplyLayout(isTree: true);

        var btnZoomIn = new SimpleButton { Text = "+", Location = new Point(646, 9), Size = new Size(30, 28) };
        btnZoomIn.Click += (_, _) => AdjustZoom(0.15f);

        var btnZoomOut = new SimpleButton { Text = "−", Location = new Point(680, 9), Size = new Size(30, 28) };
        btnZoomOut.Click += (_, _) => AdjustZoom(-0.15f);

        var btnFit = new SimpleButton { Text = "Sığdır", Location = new Point(714, 9), Size = new Size(64, 28) };
        btnFit.Click += (_, _) => _diagram.FitToDrawing();

        var btnExport = new SimpleButton { Text = "⬇ PNG / SVG", Location = new Point(786, 9), Size = new Size(105, 28) };
        btnExport.Appearance.BackColor = Color.FromArgb(13, 122, 122);
        btnExport.Appearance.ForeColor = Color.White;
        btnExport.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        btnExport.Appearance.Options.UseBackColor = true;
        btnExport.Appearance.Options.UseForeColor = true;
        btnExport.Click += (_, _) => ExportDiagramImage();

        _lblMapStats.Location = new Point(900, 15);
        _lblMapStats.Appearance.Font = AtlasTheme.CaptionFont;

        // Row 2: Live Map Search + Node Type Filters + 1-hop Highlight + Neighborhood
        var lblSearch = new LabelControl { Text = "Haritada Bul:", Location = new Point(12, 52) };
        lblSearch.Appearance.Font = AtlasTheme.BoldBodyFont;

        _txtMapSearch.Location = new Point(96, 48);
        _txtMapSearch.Size = new Size(195, 26);
        _txtMapSearch.Properties.NullValuePrompt = "Düğüm adı yaz ve Enter...";
        _txtMapSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                FocusMatchingNodeOnMap();
            }
        };

        var btnFind = new SimpleButton { Text = "Bul", Location = new Point(297, 47), Size = new Size(48, 27) };
        btnFind.Click += (_, _) => FocusMatchingNodeOnMap();

        ConfigureTypeFilter(_chkShowQ, "Soru", 358, AtlasTheme.QuestionColor);
        ConfigureTypeFilter(_chkShowC, "Kavram", 422, AtlasTheme.ConceptColor);
        ConfigureTypeFilter(_chkShowH, "Hipotez", 500, AtlasTheme.HypothesisColor);
        ConfigureTypeFilter(_chkShowE, "Kanıt", 578, AtlasTheme.EvidenceColor);

        _chkHighlight1Hop.Text = "1-Adım bağlantıları vurgula";
        _chkHighlight1Hop.Checked = true;
        _chkHighlight1Hop.Location = new Point(656, 50);
        _chkHighlight1Hop.Size = new Size(185, 22);
        _chkHighlight1Hop.CheckedChanged += (_, _) => ApplyVisualStyles(_selectedNodeId);

        _chkNeighborhood.Text = "Sadece odak çevresi";
        _chkNeighborhood.Location = new Point(846, 50);
        _chkNeighborhood.Size = new Size(155, 22);
        _chkNeighborhood.CheckedChanged += async (_, _) => await ReloadMapAsync();

        _toolbar.Controls.AddRange(new Control[]
        {
            lblDom, _cmbDomain, _cmbColorMode, btnReload, btnSugiyama, btnTree,
            btnZoomIn, btnZoomOut, btnFit, btnExport, _lblMapStats,
            lblSearch, _txtMapSearch, btnFind, _chkShowQ, _chkShowC, _chkShowH, _chkShowE,
            _chkHighlight1Hop, _chkNeighborhood
        });

        // Legend bar
        _legendBar.Dock = DockStyle.Bottom;
        _legendBar.Height = 32;
        _legendBar.Padding = new Padding(10, 6, 10, 4);
        RebuildLegendBar();

        // Main Split: DiagramControl (Left) + Inspector Panel (Right)
        var body = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            FixedPanel = SplitFixedPanel.Panel2,
            SplitterPosition = 815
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

        var lblInspHeader = new LabelControl { Text = "Seçili Düğüm Önizlemesi", Location = new Point(12, 10) };
        lblInspHeader.Appearance.Font = AtlasTheme.SectionFont;

        _lblInspType.Location = new Point(12, 38);
        _lblInspType.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblInspType.Text = "Haritadan bir düğüm seçin";

        _lblInspTitle.Location = new Point(12, 60);
        _lblInspTitle.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblInspTitle.Size = new Size(280, 44);
        _lblInspTitle.Appearance.Font = new Font("Segoe UI", 10.75f, FontStyle.Bold);
        _lblInspTitle.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblInspTitle.Text = "-";

        _lblInspMeta.Location = new Point(12, 108);
        _lblInspMeta.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblInspMeta.Size = new Size(280, 40);
        _lblInspMeta.Appearance.Font = AtlasTheme.CaptionFont;
        _lblInspMeta.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        _txtInspSummary.Location = new Point(12, 152);
        _txtInspSummary.Size = new Size(280, 128);
        _txtInspSummary.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _txtInspSummary.Properties.ReadOnly = true;
        _txtInspSummary.Properties.ScrollBars = ScrollBars.Vertical;
        _txtInspSummary.Text = "Haritada bir düğüme tıkladığınızda doğrudan bağlı 1-adım ilişkileri vurgulanır.\r\n\r\nÇift tıklayarak tam içerik ve kaynak sayfasına geçebilirsiniz.";

        _lblNeighborsHead.Text = "Doğrudan Bağlı Komşular (Tıkla → Seç):";
        _lblNeighborsHead.Location = new Point(12, 288);
        _lblNeighborsHead.Appearance.Font = AtlasTheme.BoldBodyFont;

        _lstNeighbors.Location = new Point(12, 310);
        _lstNeighbors.Size = new Size(280, 110);
        _lstNeighbors.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;
        _lstNeighbors.DisplayMember = "Label";
        _lstNeighbors.SelectedIndexChanged += (_, _) =>
        {
            if (_lstNeighbors.SelectedItem is NeighborListItem item)
                SelectShapeById(item.NodeId);
        };
        _lstNeighbors.DoubleClick += async (_, _) =>
        {
            if (_lstNeighbors.SelectedItem is NeighborListItem item)
                await _nav.OpenNodeDetailAsync(item.NodeId);
        };

        _btnInspOpen.Text = "Ayrıntı Sayfasını Aç →";
        _btnInspOpen.Location = new Point(12, 428);
        _btnInspOpen.Size = new Size(280, 32);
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
        _btnInspFocus.Location = new Point(12, 466);
        _btnInspFocus.Size = new Size(280, 28);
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
        _btnInspAi.Location = new Point(12, 500);
        _btnInspAi.Size = new Size(280, 28);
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
            _lblNeighborsHead, _lstNeighbors, _btnInspOpen, _btnInspFocus, _btnInspAi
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
        chk.Size = new Size(74, 22);
        chk.Properties.Appearance.ForeColor = color;
        chk.Properties.Appearance.Font = AtlasTheme.BoldBodyFont;
        chk.CheckedChanged += (_, _) =>
        {
            if (_currentGraph is not null)
                RenderDiagram(_currentGraph);
        };
    }

    private void AdjustZoom(float delta)
    {
        var current = _diagram.OptionsView.ZoomFactor;
        _diagram.OptionsView.ZoomFactor = Math.Clamp(current + delta, 0.25f, 2.5f);
    }

    private void ExportDiagramImage()
    {
        if (_diagram.Items.Count == 0)
        {
            XtraMessageBox.Show("Dışa aktarılacak harita düğümü bulunmuyor.", "Boş Harita",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var sfd = new SaveFileDialog
        {
            Title = "2B Bilgi Haritasını Görsel Olarak Dışa Aktar",
            Filter = "PNG Görseli (*.png)|*.png|SVG Vektör (*.svg)|*.svg",
            FileName = $"KozmikAtlas_Harita_{DateTime.Now:yyyyMMdd_HHmm}.png"
        };

        if (sfd.ShowDialog(FindForm()) != DialogResult.OK)
            return;

        try
        {
            _diagram.ExportDiagram(sfd.FileName);
            _nav.ShowStatus($"2B Bilgi Haritası dışa aktarıldı: {sfd.FileName}");

            if (XtraMessageBox.Show(
                    $"Harita görseli başarıyla kaydedildi:\n{sfd.FileName}\n\nŞimdi açmak ister misiniz?",
                    "Harita Dışa Aktarıldı",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information) == DialogResult.Yes)
            {
                try { Process.Start(new ProcessStartInfo(sfd.FileName) { UseShellExecute = true }); } catch { }
            }
        }
        catch (Exception ex)
        {
            _nav.ShowStatus($"Harita dışa aktarılırken hata oluştu: {ex.Message}", isError: true);
            XtraMessageBox.Show($"Harita dışa aktarılamadı:\n{ex.Message}", "Dışa Aktarma Hatası",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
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
        ApplyVisualStyles(_selectedNodeId);
    }

    private void RebuildLegendBar()
    {
        _legendBar.SuspendLayout();
        _legendBar.Controls.Clear();

        if (IsHeatmapMode)
        {
            AddLegendPill(_legendBar, "■ ✓ Tamamlandı", AtlasTheme.EvidenceColor);
            AddLegendPill(_legendBar, "■ ◐ Sürüyor", AtlasTheme.ConceptColor);
            AddLegendPill(_legendBar, "■ ○ Başlatılmadı", AtlasTheme.TextMuted);

            if (_visibleGraph is not null)
            {
                var stats = KnowledgeMapAnalyzer.ComputeProgressHeatmapStats(_visibleGraph);
                var summary = new LabelControl
                {
                    Text = $"   |   Isı Haritası: {stats.CompletedCount} tamamlandı • {stats.InProgressCount} sürüyor • {stats.NotStartedCount} keşfedilmedi (%{stats.CompletionPercent:0.#})",
                    Margin = new Padding(8, 2, 0, 0)
                };
                summary.Appearance.Font = AtlasTheme.BoldBodyFont;
                summary.Appearance.ForeColor = AtlasTheme.TealAccent;
                _legendBar.Controls.Add(summary);
            }
        }
        else
        {
            AddLegendPill(_legendBar, "■ Soru (Açık Soru)", AtlasTheme.QuestionColor);
            AddLegendPill(_legendBar, "■ Kavram (Yerleşik Bilgi)", AtlasTheme.ConceptColor);
            AddLegendPill(_legendBar, "■ Hipotez (Belirsizlik İçerir)", AtlasTheme.HypothesisColor);
            AddLegendPill(_legendBar, "■ Kanıt (Kaynak Bağlı)", AtlasTheme.EvidenceColor);
            var lblHint = new LabelControl { Text = "   |   Tek tıkla 1-adım bağlantıları vurgula, çift tıkla ayrıntıya geç.", Margin = new Padding(8, 2, 0, 0) };
            lblHint.Appearance.ForeColor = AtlasTheme.TextMuted;
            _legendBar.Controls.Add(lblHint);
        }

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

    private void SelectShapeById(Guid nodeId)
    {
        var shape = _diagram.Items.OfType<DiagramShape>()
            .FirstOrDefault(s => s.Tag is Guid id && id == nodeId);
        if (shape is not null)
        {
            _diagram.SelectItem(shape);
            _diagram.BringItemsIntoView(new[] { shape });
        }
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
        var visibleNodes = graph.Nodes.Where(n => IsTypeVisible(n.NodeTypeName)).ToList();
        var visibleNodeIds = visibleNodes.Select(n => n.Id).ToHashSet();
        var visibleEdges = graph.Edges
            .Where(e => visibleNodeIds.Contains(e.SourceNodeId) && visibleNodeIds.Contains(e.TargetNodeId))
            .ToList();

        _visibleGraph = new MapGraphDto(visibleNodes, visibleEdges);
        _visibleNodesById = visibleNodes.ToDictionary(n => n.Id);
        _visibleEdgesById = visibleEdges.ToDictionary(e => e.Id);

        _diagram.BeginUpdate();
        try
        {
            _diagram.Items.Clear();
            var shapesById = new Dictionary<Guid, DiagramShape>();

            foreach (var node in visibleNodes)
            {
                var statusMark = node.ProgressStatus switch
                {
                    ProgressStatus.Completed => " ✓",
                    ProgressStatus.InProgress => " ◐",
                    _ => string.Empty
                };

                var shape = new DiagramShape
                {
                    Shape = BasicShapes.RoundedRectangle,
                    Width = 224,
                    Height = 76,
                    Content = $"[{node.NodeTypeName.ToUpperInvariant()}]{statusMark}\n{node.Title}",
                    Tag = node.Id
                };
                shape.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

                _diagram.Items.Add(shape);
                shapesById[node.Id] = shape;
            }

            foreach (var edge in visibleEdges)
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
                    Content = edge.RelationType.ToDisplayName(),
                    Tag = edge.Id
                };

                _diagram.Items.Add(connector);
            }

            _lblMapStats.Text = $"{visibleNodes.Count} düğüm • {visibleEdges.Count} bağlantı";
        }
        finally
        {
            _diagram.EndUpdate();
        }

        ApplyVisualStyles(_focusNodeId ?? _selectedNodeId);
        RebuildLegendBar();
        ApplyLayout(isTree: false);

        if (_focusNodeId.HasValue)
            SelectShapeById(_focusNodeId.Value);
    }

    private void ApplyVisualStyles(Guid? activeNodeId)
    {
        if (_visibleGraph is null)
            return;

        OneHopHighlightResult? highlight = null;
        if (_chkHighlight1Hop.Checked && activeNodeId.HasValue && _visibleNodesById.ContainsKey(activeNodeId.Value))
        {
            highlight = KnowledgeMapAnalyzer.GetOneHopNeighborhood(_visibleGraph, activeNodeId.Value);
        }

        var dimFill = AtlasTheme.IsDark ? Color.FromArgb(24, 30, 42) : Color.FromArgb(241, 244, 249);
        var dimBorder = AtlasTheme.IsDark ? Color.FromArgb(48, 58, 76) : Color.FromArgb(203, 213, 225);
        var dimText = AtlasTheme.IsDark ? Color.FromArgb(92, 106, 128) : Color.FromArgb(148, 163, 184);

        _diagram.BeginUpdate();
        try
        {
            foreach (var shape in _diagram.Items.OfType<DiagramShape>())
            {
                if (shape.Tag is not Guid nodeId || !_visibleNodesById.TryGetValue(nodeId, out var node))
                    continue;

                var isSelected = activeNodeId.HasValue && nodeId == activeNodeId.Value;
                var isDimmed = highlight is not null && !highlight.HighlightedNodeIds.Contains(nodeId);

                if (isDimmed)
                {
                    shape.Appearance.BackColor = dimFill;
                    shape.Appearance.BorderColor = dimBorder;
                    shape.Appearance.ForeColor = dimText;
                    shape.Appearance.BorderSize = 1;
                    shape.Appearance.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
                    continue;
                }

                var (fill, border, fg) = ResolveNodeColors(node, isSelected || node.IsFocused);
                shape.Appearance.BackColor = fill;
                shape.Appearance.BorderColor = border;
                shape.Appearance.ForeColor = fg;
                shape.Appearance.BorderSize = isSelected ? 4 : (highlight is not null ? 3 : 2);
                shape.Appearance.Font = new Font("Segoe UI", 8.75f, isSelected || node.IsFocused ? FontStyle.Bold : FontStyle.Regular);
            }

            foreach (var connector in _diagram.Items.OfType<DiagramConnector>())
            {
                if (connector.Tag is not Guid edgeId || !_visibleEdgesById.TryGetValue(edgeId, out var edge))
                    continue;

                var isDimmed = highlight is not null && !highlight.HighlightedEdgeIds.Contains(edgeId);
                if (isDimmed)
                {
                    connector.Appearance.BorderColor = dimBorder;
                    connector.Appearance.ForeColor = dimText;
                    connector.Appearance.BorderSize = 1;
                    connector.Appearance.Font = new Font("Segoe UI", 7.25f, FontStyle.Regular);
                    continue;
                }

                connector.Appearance.BorderColor = edge.RelationType switch
                {
                    RelationType.Destekler => AtlasTheme.EvidenceColor,
                    RelationType.Sorgular => AtlasTheme.ChallengeColor,
                    RelationType.Alternatiftir => AtlasTheme.HypothesisColor,
                    RelationType.OnKosuldur => AtlasTheme.ConceptColor,
                    _ => AtlasTheme.TextMuted
                };
                connector.Appearance.ForeColor = AtlasTheme.TextPrimary;
                connector.Appearance.BorderSize = highlight is not null ? 3 : 2;
                connector.Appearance.Font = new Font("Segoe UI", 7.75f, FontStyle.Bold);
            }
        }
        finally
        {
            _diagram.EndUpdate();
        }
    }

    private (Color Fill, Color Border, Color Fore) ResolveNodeColors(MapNodeDto node, bool isEmphasized)
    {
        if (IsHeatmapMode)
        {
            return node.ProgressStatus switch
            {
                ProgressStatus.Completed => isEmphasized
                    ? (Color.FromArgb(4, 120, 87), AtlasTheme.EvidenceColor, Color.White)
                    : (AtlasTheme.GetNodeTypeSoftFill("Kanıt"), AtlasTheme.EvidenceColor, AtlasTheme.TextPrimary),
                ProgressStatus.InProgress => isEmphasized
                    ? (Color.FromArgb(3, 105, 161), AtlasTheme.ConceptColor, Color.White)
                    : (AtlasTheme.GetNodeTypeSoftFill("Kavram"), AtlasTheme.ConceptColor, AtlasTheme.TextPrimary),
                _ => isEmphasized
                    ? (Color.FromArgb(71, 85, 105), AtlasTheme.TextMuted, Color.White)
                    : (AtlasTheme.CardBg, AtlasTheme.BorderMuted, AtlasTheme.TextMuted)
            };
        }

        var accent = AtlasTheme.GetNodeTypeColor(node.NodeTypeName);
        var focusedBg = AtlasTheme.GetNodeTypeBannerBg(node.NodeTypeName);
        return isEmphasized
            ? (focusedBg, accent, Color.White)
            : (AtlasTheme.GetNodeTypeSoftFill(node.NodeTypeName), accent, AtlasTheme.TextPrimary);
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
            _lstNeighbors.Items.Clear();
            ApplyVisualStyles(null);
            return;
        }

        _selectedNodeId = nodeId;
        ApplyVisualStyles(nodeId);

        var detail = await _explorationService.GetNodeDetailAsync(nodeId, markViewed: false);
        if (detail is null)
            return;

        var hopInfo = _visibleGraph is not null
            ? KnowledgeMapAnalyzer.GetOneHopNeighborhood(_visibleGraph, nodeId)
            : null;
        var hopText = hopInfo is not null
            ? $" | Gelen: {hopInfo.IncomingCount} • Giden: {hopInfo.OutgoingCount}"
            : string.Empty;

        _lblInspType.Text = $"{detail.NodeTypeName.ToUpperInvariant()} • {detail.EpistemicStatus.ToDisplayName()}";
        _lblInspType.Appearance.ForeColor = AtlasTheme.GetNodeTypeColor(detail.NodeTypeName);
        _lblInspTitle.Text = detail.Title;
        _lblInspMeta.Text = $"Alan: {detail.DomainName} | Zorluk: {detail.DifficultyName}\nİlerleme: {detail.ProgressStatus.ToDisplayName()} | Kaynak: {detail.Sources.Count}{hopText}";
        _txtInspSummary.Text = $"{detail.Summary}\r\n\r\n{detail.DisplaySummary}";

        _lstNeighbors.Items.Clear();
        foreach (var rel in detail.Relations)
        {
            var arrow = rel.IsOutgoing ? "→" : "←";
            _lstNeighbors.Items.Add(new NeighborListItem(
                rel.OtherNodeId,
                $"{arrow} [{rel.RelationTypeName}] {rel.OtherNodeTitle}"));
        }

        _btnInspOpen.Enabled = true;
        _btnInspFocus.Enabled = true;
        _btnInspAi.Enabled = true;
    }

    private sealed record NeighborListItem(Guid NodeId, string Label)
    {
        public override string ToString() => Label;
    }
}
