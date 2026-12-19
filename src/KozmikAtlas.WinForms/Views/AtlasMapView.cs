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
    private readonly Panel _canvasNavBar = new();
    private readonly SimpleButton _btnPanToggle = new();
    private readonly TrackBarControl _trkZoom = new();
    private readonly LabelControl _lblZoomPct = new();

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
    private bool _populatingNeighbors;
    private bool _suppressReload;
    private bool _syncingZoom;
    private bool _isPanMode;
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

        // Two clean responsive FlowLayout rows (zero DPI/width clipping!)
        _toolbar.Dock = DockStyle.Top;
        _toolbar.Height = 86;
        _toolbar.Padding = new Padding(8, 6, 8, 6);

        var row1 = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 36,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        var lblDom = new LabelControl { Text = "Alan:", Margin = new Padding(2, 7, 4, 0) };
        lblDom.Appearance.Font = AtlasTheme.BoldBodyFont;

        _cmbDomain.Size = new Size(142, 26);
        _cmbDomain.Margin = new Padding(0, 2, 8, 0);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Tüm Alanlar", "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 1;
        _cmbDomain.SelectedIndexChanged += async (_, _) =>
        {
            if (!_suppressReload && !_chkNeighborhood.Checked)
                await ReloadMapAsync();
        };

        _cmbColorMode.Size = new Size(188, 26);
        _cmbColorMode.Margin = new Padding(0, 2, 8, 0);
        _cmbColorMode.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbColorMode.Properties.Items.AddRange(new object[]
        {
            "Renk: Düğüm Türü",
            "Renk: İlerleme Isı Haritası"
        });
        _cmbColorMode.SelectedIndex = 0;
        _cmbColorMode.SelectedIndexChanged += (_, _) =>
        {
            RebuildLegendBar();
            ApplyVisualStyles(_selectedNodeId);
        };

        var btnReload = new SimpleButton { Text = "Yenile", Size = new Size(68, 27), Margin = new Padding(0, 2, 6, 0) };
        btnReload.Click += async (_, _) =>
        {
            _suppressReload = true;
            try
            {
                _focusNodeId = null;
                _chkNeighborhood.Checked = false;
            }
            finally
            {
                _suppressReload = false;
            }
            await ReloadMapAsync();
        };

        var btnSugiyama = new SimpleButton { Text = "Dikey", Size = new Size(64, 27), Margin = new Padding(0, 2, 6, 0) };
        btnSugiyama.ToolTip = "Dikey katmanlı akış düzeni (önerilen)";
        btnSugiyama.Click += (_, _) => ApplyLayout(MapLayoutMode.TopToBottom, focusAfter: true);

        var btnHorizontal = new SimpleButton { Text = "Yatay", Size = new Size(64, 27), Margin = new Padding(0, 2, 6, 0) };
        btnHorizontal.ToolTip = "Yatay katmanlı akış düzeni";
        btnHorizontal.Click += (_, _) => ApplyLayout(MapLayoutMode.LeftToRight, focusAfter: true);

        var btnTree = new SimpleButton { Text = "Ağaç", Size = new Size(60, 27), Margin = new Padding(0, 2, 6, 0) };
        btnTree.ToolTip = "Hiyerarşik ağaç düzeni";
        btnTree.Click += (_, _) => ApplyLayout(MapLayoutMode.Tree, focusAfter: true);

        var btnExport = new SimpleButton { Text = "⬇ PNG / SVG", Size = new Size(102, 27), Margin = new Padding(0, 2, 10, 0) };
        btnExport.Appearance.BackColor = Color.FromArgb(13, 122, 122);
        btnExport.Appearance.ForeColor = Color.White;
        btnExport.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        btnExport.Appearance.Options.UseBackColor = true;
        btnExport.Appearance.Options.UseForeColor = true;
        btnExport.Click += (_, _) => ExportDiagramImage();

        _lblMapStats.Margin = new Padding(4, 7, 0, 0);
        _lblMapStats.Appearance.Font = AtlasTheme.CaptionFont;

        row1.Controls.AddRange(new Control[]
        {
            lblDom, _cmbDomain, _cmbColorMode, btnReload, btnSugiyama, btnHorizontal, btnTree, btnExport, _lblMapStats
        });

        var row2 = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 36,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _txtMapSearch.Size = new Size(195, 26);
        _txtMapSearch.Margin = new Padding(2, 3, 4, 0);
        _txtMapSearch.Properties.NullValuePrompt = "Haritada düğüm ara (Enter)...";
        _txtMapSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                FocusMatchingNodeOnMap();
            }
        };

        var btnFind = new SimpleButton { Text = "Bul", Size = new Size(46, 26), Margin = new Padding(0, 3, 12, 0) };
        btnFind.Click += (_, _) => FocusMatchingNodeOnMap();

        ConfigureTypeFilter(_chkShowQ, "Soru", 0, AtlasTheme.QuestionColor);
        ConfigureTypeFilter(_chkShowC, "Kavram", 0, AtlasTheme.ConceptColor);
        ConfigureTypeFilter(_chkShowH, "Hipotez", 0, AtlasTheme.HypothesisColor);
        ConfigureTypeFilter(_chkShowE, "Kanıt", 0, AtlasTheme.EvidenceColor);

        _chkHighlight1Hop.Text = "1-Adım Vurgula";
        _chkHighlight1Hop.Checked = true;
        _chkHighlight1Hop.AutoSizeInLayoutControl = true;
        _chkHighlight1Hop.Size = new Size(118, 22);
        _chkHighlight1Hop.Margin = new Padding(10, 5, 8, 0);
        _chkHighlight1Hop.CheckedChanged += (_, _) => ApplyVisualStyles(_selectedNodeId);

        _chkNeighborhood.Text = "Odak Çevresi";
        _chkNeighborhood.Size = new Size(106, 22);
        _chkNeighborhood.Margin = new Padding(0, 5, 0, 0);
        _chkNeighborhood.CheckedChanged += async (_, _) =>
        {
            if (!_suppressReload)
                await ReloadMapAsync();
        };

        row2.Controls.AddRange(new Control[]
        {
            _txtMapSearch, btnFind, _chkShowQ, _chkShowC, _chkShowH, _chkShowE, _chkHighlight1Hop, _chkNeighborhood
        });

        _toolbar.Controls.Add(row2);
        _toolbar.Controls.Add(row1);

        // Legend bar
        _legendBar.Dock = DockStyle.Bottom;
        _legendBar.Height = 32;
        _legendBar.Padding = new Padding(10, 6, 10, 4);
        RebuildLegendBar();

        // Main Split: DiagramControl + Interactive Nav/Zoom Bar (Left) | Collapsible Inspector (Right)
        var body = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            FixedPanel = SplitFixedPanel.Panel2,
            CollapsePanel = SplitCollapsePanel.Panel2,
            SplitterPosition = 850
        };

        _diagram.Dock = DockStyle.Fill;
        _diagram.OptionsView.ShowGrid = false;
        _diagram.OptionsView.ShowRulers = false;
        _diagram.OptionsView.ShowPageBreaks = false;
        _diagram.OptionsView.CanvasSizeMode = CanvasSizeMode.AutoSize;
        _diagram.OptionsView.MinZoomFactor = 0.25f;
        _diagram.OptionsView.MaxZoomFactor = 2.0f;
        _diagram.OptionsBehavior.AllowPropertiesPanel = false;
        _diagram.OptionsBehavior.ScrollMode = DiagramScrollMode.Content;
        _diagram.OptionsProtection.AllowAddRemoveItems = false;
        _diagram.OptionsProtection.AllowEditItems = false;
        _diagram.OptionsProtection.AllowMoveItems = true;
        _diagram.OptionsProtection.AllowResizeItems = false;
        _diagram.OptionsProtection.AllowRotateItems = false;

        _diagram.ZoomFactorChanged += (_, _) => SyncZoomControlsFromDiagram();
        _diagram.SelectionChanged += async (_, _) => await OnDiagramSelectionChangedAsync();
        _diagram.DoubleClick += async (_, _) =>
        {
            if (_selectedNodeId.HasValue)
                await _nav.OpenNodeDetailAsync(_selectedNodeId.Value);
        };

        // Sleek interactive Zoom & Pan bar directly under the diagram canvas
        _canvasNavBar.Dock = DockStyle.Bottom;
        _canvasNavBar.Height = 40;
        _canvasNavBar.Padding = new Padding(8, 5, 8, 5);

        var navFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            WrapContents = false,
            BackColor = Color.Transparent
        };

        _btnPanToggle.Text = "✋ Sürükle-Gez";
        _btnPanToggle.Size = new Size(118, 28);
        _btnPanToggle.Margin = new Padding(0, 0, 10, 0);
        _btnPanToggle.ToolTip = "Haritayı fareyle sürükleyerek kaydırma modunu aç/kapat";
        _btnPanToggle.Click += (_, _) => SetPanMode(!_isPanMode);

        var btnZoomOut = new SimpleButton { Text = "−", Size = new Size(30, 28), Margin = new Padding(0, 0, 4, 0) };
        btnZoomOut.Appearance.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        btnZoomOut.Click += (_, _) => SetZoomFactor(_diagram.OptionsView.ZoomFactor - 0.15f);

        _trkZoom.Size = new Size(150, 26);
        _trkZoom.Margin = new Padding(0, 1, 4, 0);
        _trkZoom.Properties.Minimum = 35;
        _trkZoom.Properties.Maximum = 180;
        _trkZoom.Properties.TickFrequency = 25;
        _trkZoom.Properties.ShowLabels = false;
        _trkZoom.Value = 95;
        _trkZoom.EditValueChanged += (_, _) =>
        {
            if (_syncingZoom)
                return;
            SetZoomFactor(_trkZoom.Value / 100f);
        };

        var btnZoomIn = new SimpleButton { Text = "+", Size = new Size(30, 28), Margin = new Padding(0, 0, 6, 0) };
        btnZoomIn.Appearance.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        btnZoomIn.Click += (_, _) => SetZoomFactor(_diagram.OptionsView.ZoomFactor + 0.15f);

        _lblZoomPct.Text = "95%";
        _lblZoomPct.AutoSizeMode = LabelAutoSizeMode.None;
        _lblZoomPct.Size = new Size(44, 24);
        _lblZoomPct.Margin = new Padding(0, 5, 8, 0);
        _lblZoomPct.Appearance.Font = AtlasTheme.BoldBodyFont;

        var btnZoom100 = new SimpleButton { Text = "100%", Size = new Size(54, 28), Margin = new Padding(0, 0, 6, 0) };
        btnZoom100.ToolTip = "Rahat okuma boyutu (%100)";
        btnZoom100.Click += (_, _) => FocusAtComfortableZoom(_selectedNodeId ?? _focusNodeId, 1.0f);

        var btnFocusSelected = new SimpleButton { Text = "◎ Seçiliye Yaklaş", Size = new Size(124, 28), Margin = new Padding(0, 0, 6, 0) };
        btnFocusSelected.Appearance.BackColor = Color.FromArgb(67, 56, 202);
        btnFocusSelected.Appearance.ForeColor = Color.White;
        btnFocusSelected.Appearance.Font = new Font("Segoe UI", 8.5f, FontStyle.Bold);
        btnFocusSelected.Appearance.Options.UseBackColor = true;
        btnFocusSelected.Appearance.Options.UseForeColor = true;
        btnFocusSelected.Click += (_, _) => FocusAtComfortableZoom(_selectedNodeId ?? _focusNodeId, 1.05f);

        var btnFitAll = new SimpleButton { Text = "⊞ Tümünü Sığdır", Size = new Size(118, 28), Margin = new Padding(0, 0, 0, 0) };
        btnFitAll.ToolTip = "Haritanın tamamını kuş bakışı göster";
        btnFitAll.Click += (_, _) =>
        {
            _diagram.FitToDrawing();
            SyncZoomControlsFromDiagram();
        };

        navFlow.Controls.AddRange(new Control[]
        {
            _btnPanToggle, btnZoomOut, _trkZoom, btnZoomIn, _lblZoomPct, btnZoom100, btnFocusSelected, btnFitAll
        });
        _canvasNavBar.Controls.Add(navFlow);

        body.Panel1.Controls.Add(_diagram);
        body.Panel1.Controls.Add(_canvasNavBar);

        // Right Inspector Panel (clean responsive TableLayoutPanel — zero overlap on resize!)
        _inspector.Dock = DockStyle.Fill;
        _inspector.Padding = new Padding(12);

        var inspTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 9,
            BackColor = Color.Transparent
        };
        inspTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inspTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inspTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inspTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inspTable.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
        inspTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inspTable.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
        inspTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        inspTable.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        var lblInspHeader = new LabelControl { Text = "Seçili Düğüm Önizlemesi", Dock = DockStyle.Top, Padding = new Padding(0, 0, 0, 4) };
        lblInspHeader.Appearance.Font = AtlasTheme.SectionFont;

        _lblInspType.Dock = DockStyle.Top;
        _lblInspType.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblInspType.Text = "Haritadan bir düğüm seçin";

        _lblInspTitle.Dock = DockStyle.Top;
        _lblInspTitle.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblInspTitle.Padding = new Padding(0, 4, 0, 4);
        _lblInspTitle.Appearance.Font = new Font("Segoe UI", 10.75f, FontStyle.Bold);
        _lblInspTitle.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblInspTitle.Text = "-";

        _lblInspMeta.Dock = DockStyle.Top;
        _lblInspMeta.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblInspMeta.Padding = new Padding(0, 0, 0, 6);
        _lblInspMeta.Appearance.Font = AtlasTheme.CaptionFont;
        _lblInspMeta.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        _txtInspSummary.Dock = DockStyle.Fill;
        _txtInspSummary.Properties.ReadOnly = true;
        _txtInspSummary.Properties.ScrollBars = ScrollBars.Vertical;
        _txtInspSummary.Text = "Haritada bir düğüme tıkladığınızda doğrudan bağlı 1-adım ilişkileri vurgulanır.\r\n\r\nÇift tıklayarak tam içerik ve kaynak sayfasına geçebilirsiniz.";

        _lblNeighborsHead.Text = "Doğrudan Bağlı Komşular (Tıkla → Odakla):";
        _lblNeighborsHead.Dock = DockStyle.Top;
        _lblNeighborsHead.Padding = new Padding(0, 8, 0, 4);
        _lblNeighborsHead.Appearance.Font = AtlasTheme.BoldBodyFont;

        _lstNeighbors.Dock = DockStyle.Fill;
        _lstNeighbors.DisplayMember = "Label";
        _lstNeighbors.SelectedIndexChanged += (_, _) =>
        {
            if (_populatingNeighbors)
                return;
            if (_lstNeighbors.SelectedItem is NeighborListItem item && item.NodeId != _selectedNodeId)
                SelectShapeById(item.NodeId);
        };
        _lstNeighbors.DoubleClick += async (_, _) =>
        {
            if (_lstNeighbors.SelectedItem is NeighborListItem item)
                await _nav.OpenNodeDetailAsync(item.NodeId);
        };

        _btnInspOpen.Text = "Ayrıntı Sayfasını Aç →";
        _btnInspOpen.Dock = DockStyle.Top;
        _btnInspOpen.Height = 32;
        _btnInspOpen.Margin = new Padding(0, 8, 0, 4);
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

        var secondaryBtns = new TableLayoutPanel { Dock = DockStyle.Top, Height = 30, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 2, 0, 0) };
        secondaryBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        secondaryBtns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

        _btnInspFocus.Text = "Çevresine Odaklan";
        _btnInspFocus.Dock = DockStyle.Fill;
        _btnInspFocus.Margin = new Padding(0, 0, 3, 0);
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

        _btnInspAi.Text = "✦ AI Rehberi";
        _btnInspAi.Dock = DockStyle.Fill;
        _btnInspAi.Margin = new Padding(3, 0, 0, 0);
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

        secondaryBtns.Controls.Add(_btnInspFocus, 0, 0);
        secondaryBtns.Controls.Add(_btnInspAi, 1, 0);

        inspTable.Controls.Add(lblInspHeader, 0, 0);
        inspTable.Controls.Add(_lblInspType, 0, 1);
        inspTable.Controls.Add(_lblInspTitle, 0, 2);
        inspTable.Controls.Add(_lblInspMeta, 0, 3);
        inspTable.Controls.Add(_txtInspSummary, 0, 4);
        inspTable.Controls.Add(_lblNeighborsHead, 0, 5);
        inspTable.Controls.Add(_lstNeighbors, 0, 6);
        inspTable.Controls.Add(_btnInspOpen, 0, 7);
        inspTable.Controls.Add(secondaryBtns, 0, 8);
        _inspector.Controls.Add(inspTable);
        body.Panel2.Controls.Add(_inspector);

        Controls.Add(body);
        Controls.Add(_legendBar);
        Controls.Add(_toolbar);
    }

    private void ConfigureTypeFilter(CheckEdit chk, string text, int _, Color color)
    {
        chk.Text = text;
        chk.Checked = true;
        chk.Size = new Size(Math.Max(64, text.Length * 9 + 24), 22);
        chk.Margin = new Padding(0, 5, 4, 0);
        chk.Properties.Appearance.ForeColor = color;
        chk.Properties.Appearance.Font = AtlasTheme.BoldBodyFont;
        chk.CheckedChanged += (_, _) =>
        {
            if (_currentGraph is not null)
                RenderDiagram(_currentGraph);
        };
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
        _canvasNavBar.BackColor = AtlasTheme.CardBg;
        _lblZoomPct.Appearance.ForeColor = AtlasTheme.TealAccent;
        _legendBar.BackColor = AtlasTheme.CardBg;
        _diagram.BackColor = AtlasTheme.CardAltBg;
        _lblMapStats.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblInspMeta.Appearance.ForeColor = AtlasTheme.TextMuted;
        UpdatePanButtonVisual();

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
        _suppressReload = true;
        try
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
        }
        finally
        {
            _suppressReload = false;
        }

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
        if (_diagram.OptionsView.ZoomFactor < 0.85f)
            SetZoomFactor(0.95f);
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
            if (_diagram.OptionsView.ZoomFactor < 0.82f)
                SetZoomFactor(0.92f);
            _diagram.BringItemsIntoView(new[] { shape });
        }
    }

    private void SetPanMode(bool enabled)
    {
        _isPanMode = enabled;
        _diagram.OptionsBehavior.ActiveTool = enabled
            ? _diagram.OptionsBehavior.PanTool
            : _diagram.OptionsBehavior.PointerTool;
        UpdatePanButtonVisual();
        _nav.ShowStatus(enabled
            ? "Sürükle-Gez modu açık: Haritayı fareyle tutup kaydırabilirsiniz."
            : "Seçim modu açık: Düğümlere tıklayıp inceleyebilirsiniz.");
    }

    private void UpdatePanButtonVisual()
    {
        _btnPanToggle.Text = _isPanMode ? "✋ Kaydırma: AÇIK" : "✋ Sürükle-Gez";
        _btnPanToggle.Appearance.BackColor = _isPanMode ? AtlasTheme.TealAccent : AtlasTheme.CardAltBg;
        _btnPanToggle.Appearance.ForeColor = _isPanMode ? Color.White : AtlasTheme.TextPrimary;
        _btnPanToggle.Appearance.Font = AtlasTheme.BoldBodyFont;
        _btnPanToggle.Appearance.Options.UseBackColor = true;
        _btnPanToggle.Appearance.Options.UseForeColor = true;
    }

    private void SetZoomFactor(float factor)
    {
        var clamped = Math.Clamp(factor, 0.30f, 1.80f);
        _diagram.OptionsView.ZoomFactor = clamped;
        SyncZoomControlsFromDiagram();
    }

    private void SyncZoomControlsFromDiagram()
    {
        if (_syncingZoom)
            return;

        _syncingZoom = true;
        try
        {
            var pct = (int)Math.Round(_diagram.OptionsView.ZoomFactor * 100f);
            _lblZoomPct.Text = $"{pct}%";
            _trkZoom.Value = Math.Clamp(pct, _trkZoom.Properties.Minimum, _trkZoom.Properties.Maximum);
        }
        finally
        {
            _syncingZoom = false;
        }
    }

    private void FocusAtComfortableZoom(Guid? targetNodeId, float desiredZoom)
    {
        var targetShape = targetNodeId.HasValue
            ? _diagram.Items.OfType<DiagramShape>().FirstOrDefault(s => s.Tag is Guid id && id == targetNodeId.Value)
            : null;

        targetShape ??= _diagram.Items.OfType<DiagramShape>()
            .FirstOrDefault(s => s.Tag is Guid id &&
                                 _visibleNodesById.TryGetValue(id, out var n) &&
                                 n.NodeTypeName == "Soru")
            ?? _diagram.Items.OfType<DiagramShape>().FirstOrDefault();

        SetZoomFactor(desiredZoom);
        if (targetShape is not null)
        {
            _diagram.BringItemsIntoView(new[] { targetShape });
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

                var typeBadge = node.NodeTypeName switch
                {
                    "Soru" => "✦ SORU",
                    "Kavram" => "◆ KAVRAM",
                    "Hipotez" => "◇ HİPOTEZ",
                    "Kanıt" => "✓ KANIT",
                    _ => node.NodeTypeName.ToUpperInvariant()
                };

                var shape = new DiagramShape
                {
                    Shape = BasicShapes.RoundedRectangle,
                    Width = 248,
                    Height = 84,
                    Content = $"{typeBadge}{statusMark}\n{node.Title}",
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
        ApplyLayout(MapLayoutMode.TopToBottom, focusAfter: true);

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
                shape.Appearance.Font = new Font("Segoe UI", 9.25f, isSelected || node.IsFocused || node.NodeTypeName == "Soru" ? FontStyle.Bold : FontStyle.Regular);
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

    private enum MapLayoutMode
    {
        TopToBottom,
        LeftToRight,
        Tree
    }

    private void ApplyLayout(MapLayoutMode mode, bool focusAfter)
    {
        if (_diagram.Items.Count == 0)
            return;

        try
        {
            switch (mode)
            {
                case MapLayoutMode.Tree:
                    _diagram.OptionsTreeLayout.Direction = LayoutDirection.TopToBottom;
                    _diagram.OptionsTreeLayout.HorizontalSpacing = 44;
                    _diagram.OptionsTreeLayout.VerticalSpacing = 54;
                    _diagram.ApplyTreeLayout();
                    break;
                case MapLayoutMode.LeftToRight:
                    _diagram.ApplySugiyamaLayout(new SugiyamaLayoutSettings(54, 42, LayoutDirection.LeftToRight));
                    break;
                default:
                    _diagram.ApplySugiyamaLayout(new SugiyamaLayoutSettings(42, 56, LayoutDirection.TopToBottom));
                    break;
            }

            _diagram.FitToDrawing();

            // Prevent unreadable zoomed-out graphs: ensure comfortable reading zoom centered on focal/question node!
            if (focusAfter && _diagram.OptionsView.ZoomFactor < 0.84f)
            {
                var desired = _chkNeighborhood.Checked ? 1.0f : 0.92f;
                FocusAtComfortableZoom(_focusNodeId ?? _selectedNodeId, desired);
            }
            else
            {
                SyncZoomControlsFromDiagram();
            }
        }
        catch
        {
            _diagram.FitToDrawing();
            SyncZoomControlsFromDiagram();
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

        _populatingNeighbors = true;
        _lstNeighbors.BeginUpdate();
        try
        {
            _lstNeighbors.Items.Clear();
            foreach (var rel in detail.Relations)
            {
                var arrow = rel.IsOutgoing ? "→" : "←";
                _lstNeighbors.Items.Add(new NeighborListItem(
                    rel.OtherNodeId,
                    $"{arrow} [{rel.RelationTypeName}] {rel.OtherNodeTitle}"));
            }

            _lstNeighbors.SelectedIndex = -1;
        }
        finally
        {
            _lstNeighbors.EndUpdate();
            _populatingNeighbors = false;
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
