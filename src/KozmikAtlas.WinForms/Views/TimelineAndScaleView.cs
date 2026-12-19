using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using KozmikAtlas.Application.Services;
using KozmikAtlas.WinForms.Controls;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class TimelineAndScaleView : XtraUserControl
{
    private readonly CosmicTimelineAndScaleService _service;
    private readonly INavigationHost _nav;

    // Timeline controls
    private readonly PanelControl _timeHeaderPanel = new();
    private readonly CosmicTimelineRibbon _timelineRibbon = new();
    private readonly LabelControl _lblTimeCurrent = new();
    private readonly GridControl _timeGrid = new();
    private readonly GridView _timeView = new();
    private readonly PanelControl _timeCard = new();
    private readonly LabelControl _lblEpochBadge = new();
    private readonly LabelControl _lblEpochTitle = new();
    private readonly LabelControl _lblEpochSummary = new();
    private readonly LabelControl _lblEpochNote = new();
    private readonly GridControl _timeLinksGrid = new();
    private readonly GridView _timeLinksView = new();

    // Scale controls
    private readonly PanelControl _scaleHeaderPanel = new();
    private readonly TrackBarControl _trkScale = new();
    private readonly LabelControl _lblScaleCurrent = new();
    private readonly GridControl _scaleGrid = new();
    private readonly GridView _scaleView = new();
    private readonly CosmicScaleVisualizer _scaleVisualizer = new();
    private readonly PanelControl _scaleCard = new();
    private readonly LabelControl _lblScaleTitle = new();
    private readonly LabelControl _lblScaleSummary = new();
    private readonly LabelControl _lblScaleCompare = new();
    private readonly GridControl _scaleLinksGrid = new();
    private readonly GridView _scaleLinksView = new();

    private IReadOnlyList<CosmicTimelineEpochDto> _epochs = Array.Empty<CosmicTimelineEpochDto>();
    private IReadOnlyList<CosmicScaleLevelDto> _scales = Array.Empty<CosmicScaleLevelDto>();
    private int _currentEpochIndex;
    private int _currentScaleIndex;
    private bool _syncingSelection;

    public TimelineAndScaleView(CosmicTimelineAndScaleService service, INavigationHost nav)
    {
        _service = service;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += ApplyThemeColors;
        ApplyThemeColors();
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(12);

        var tabs = new XtraTabControl { Dock = DockStyle.Fill };

        var tabTime = new XtraTabPage { Text = "⏳   Kozmik Zaman Çizelgesi (t = 0 → Uzak Gelecek)" };
        BuildTimelineTab(tabTime);

        var tabScale = new XtraTabPage { Text = "🔭   Kozmik Ölçek Gezgini (10⁻³⁵ m → 10²⁶ m)" };
        BuildScaleTab(tabScale);

        tabs.TabPages.AddRange(new[] { tabTime, tabScale });
        Controls.Add(tabs);
    }

    private void BuildTimelineTab(XtraTabPage page)
    {
        _timeHeaderPanel.Dock = DockStyle.Top;
        _timeHeaderPanel.Height = 114;
        _timeHeaderPanel.Padding = new Padding(12, 8, 12, 6);

        var topRow = new Panel { Dock = DockStyle.Top, Height = 30, BackColor = Color.Transparent };
        _lblTimeCurrent.Dock = DockStyle.Fill;
        _lblTimeCurrent.Appearance.Font = AtlasTheme.SectionFont;
        _lblTimeCurrent.Text = "Kozmik Zaman Çizelgesi — Bir çağa tıklayın";

        var navBtns = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 195,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        var btnNext = new SimpleButton { Text = "Sonraki ▶", Size = new Size(90, 26), Margin = new Padding(6, 0, 0, 0) };
        btnNext.Click += (_, _) =>
        {
            if (_epochs.Count > 0)
                SelectEpoch(Math.Min(_epochs.Count - 1, _currentEpochIndex + 1));
        };
        var btnPrev = new SimpleButton { Text = "◀ Önceki", Size = new Size(90, 26) };
        btnPrev.Click += (_, _) =>
        {
            if (_epochs.Count > 0)
                SelectEpoch(Math.Max(0, _currentEpochIndex - 1));
        };
        navBtns.Controls.AddRange(new Control[] { btnNext, btnPrev });
        topRow.Controls.Add(_lblTimeCurrent);
        topRow.Controls.Add(navBtns);

        _timelineRibbon.Dock = DockStyle.Fill;
        _timelineRibbon.EpochClicked += idx => SelectEpoch(idx);

        _timeHeaderPanel.Controls.Add(_timelineRibbon);
        _timeHeaderPanel.Controls.Add(topRow);

        var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 440 };

        _timeGrid.Dock = DockStyle.Fill;
        _timeGrid.MainView = _timeView;
        _timeGrid.ViewCollection.Add(_timeView);
        _timeView.OptionsBehavior.Editable = false;
        _timeView.OptionsView.ShowGroupPanel = false;
        _timeView.RowHeight = 32;
        _timeView.FocusedRowChanged += (_, _) =>
        {
            if (_syncingSelection || _timeView.FocusedRowHandle < 0 || _timeView.FocusedRowHandle >= _epochs.Count)
                return;
            SelectEpoch(_timeView.FocusedRowHandle);
        };
        split.Panel1.Controls.Add(_timeGrid);

        var rightLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 46));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 54));

        _timeCard.Dock = DockStyle.Fill;
        _timeCard.Padding = new Padding(16);

        var cardStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, BackColor = Color.Transparent };
        cardStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cardStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        cardStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        cardStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblEpochBadge.Dock = DockStyle.Top;
        _lblEpochBadge.Appearance.Font = AtlasTheme.BoldBodyFont;

        _lblEpochTitle.Dock = DockStyle.Top;
        _lblEpochTitle.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblEpochTitle.Padding = new Padding(0, 4, 0, 6);
        _lblEpochTitle.Appearance.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        _lblEpochTitle.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        _lblEpochSummary.Dock = DockStyle.Fill;
        _lblEpochSummary.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblEpochSummary.Appearance.Font = new Font("Segoe UI", 10f);
        _lblEpochSummary.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        _lblEpochNote.Dock = DockStyle.Bottom;
        _lblEpochNote.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblEpochNote.Padding = new Padding(0, 6, 0, 0);
        _lblEpochNote.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        _lblEpochNote.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        cardStack.Controls.Add(_lblEpochBadge, 0, 0);
        cardStack.Controls.Add(_lblEpochTitle, 0, 1);
        cardStack.Controls.Add(_lblEpochSummary, 0, 2);
        cardStack.Controls.Add(_lblEpochNote, 0, 3);
        _timeCard.Controls.Add(cardStack);

        var grpLinks = new GroupControl { Text = "Bu Çağla İlgili Bilgi Düğümleri (Çift tıkla → İncele)", Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 0) };
        _timeLinksGrid.Dock = DockStyle.Fill;
        _timeLinksGrid.MainView = _timeLinksView;
        _timeLinksGrid.ViewCollection.Add(_timeLinksView);
        _timeLinksView.OptionsBehavior.Editable = false;
        _timeLinksView.OptionsView.ShowGroupPanel = false;
        _timeLinksView.RowHeight = 30;
        _timeLinksView.DoubleClick += async (_, _) =>
        {
            if (_timeLinksView.GetFocusedRow() is LinkRow r)
                await _nav.OpenNodeDetailAsync(r.NodeId);
        };
        grpLinks.Controls.Add(_timeLinksGrid);

        rightLayout.Controls.Add(_timeCard, 0, 0);
        rightLayout.Controls.Add(grpLinks, 0, 1);
        split.Panel2.Controls.Add(rightLayout);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 8 };
        page.Controls.Add(split);
        page.Controls.Add(spacer);
        page.Controls.Add(_timeHeaderPanel);
    }

    private void BuildScaleTab(XtraTabPage page)
    {
        _scaleHeaderPanel.Dock = DockStyle.Top;
        _scaleHeaderPanel.Height = 82;
        _scaleHeaderPanel.Padding = new Padding(12, 8, 12, 6);

        var topRow = new Panel { Dock = DockStyle.Top, Height = 28, BackColor = Color.Transparent };
        _lblScaleCurrent.Dock = DockStyle.Fill;
        _lblScaleCurrent.Appearance.Font = AtlasTheme.SectionFont;
        _lblScaleCurrent.Text = "Kozmik Ölçek Basamakları (61 Mertebe: Planck Uzunluğu → Gözlemlenebilir Evren)";

        var navBtns = new FlowLayoutPanel
        {
            Dock = DockStyle.Right,
            Width = 195,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false,
            BackColor = Color.Transparent
        };
        var btnGrow = new SimpleButton { Text = "Büyüt ▶", Size = new Size(90, 26), Margin = new Padding(6, 0, 0, 0) };
        btnGrow.Click += (_, _) =>
        {
            if (_scales.Count > 0)
                SelectScale(Math.Min(_scales.Count - 1, _currentScaleIndex + 1));
        };
        var btnShrink = new SimpleButton { Text = "◀ Küçült", Size = new Size(90, 26) };
        btnShrink.Click += (_, _) =>
        {
            if (_scales.Count > 0)
                SelectScale(Math.Max(0, _currentScaleIndex - 1));
        };
        navBtns.Controls.AddRange(new Control[] { btnGrow, btnShrink });
        topRow.Controls.Add(_lblScaleCurrent);
        topRow.Controls.Add(navBtns);

        _trkScale.Dock = DockStyle.Fill;
        _trkScale.Properties.Minimum = 0;
        _trkScale.Properties.Maximum = 9;
        _trkScale.Properties.TickFrequency = 1;
        _trkScale.Properties.ShowLabels = true;
        _trkScale.EditValueChanged += (_, _) =>
        {
            if (_syncingSelection || _scales.Count == 0)
                return;
            SelectScale(Math.Clamp(_trkScale.Value, 0, _scales.Count - 1));
        };

        _scaleHeaderPanel.Controls.Add(_trkScale);
        _scaleHeaderPanel.Controls.Add(topRow);

        var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 420 };

        _scaleGrid.Dock = DockStyle.Fill;
        _scaleGrid.MainView = _scaleView;
        _scaleGrid.ViewCollection.Add(_scaleView);
        _scaleView.OptionsBehavior.Editable = false;
        _scaleView.OptionsView.ShowGroupPanel = false;
        _scaleView.RowHeight = 32;
        _scaleView.FocusedRowChanged += (_, _) =>
        {
            if (_syncingSelection || _scaleView.FocusedRowHandle < 0 || _scaleView.FocusedRowHandle >= _scales.Count)
                return;
            SelectScale(_scaleView.FocusedRowHandle);
        };
        split.Panel1.Controls.Add(_scaleGrid);

        // Right side: Animated Concentric Scale Canvas + Info Card (top) | Linked Nodes (bottom)
        var rightLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var topVisualSplit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        topVisualSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        topVisualSplit.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 56));

        _scaleVisualizer.Dock = DockStyle.Fill;
        _scaleVisualizer.Margin = new Padding(0, 0, 8, 0);

        _scaleCard.Dock = DockStyle.Fill;
        _scaleCard.Padding = new Padding(14);
        var scaleStack = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Color.Transparent };
        scaleStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        scaleStack.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        scaleStack.RowStyles.Add(new RowStyle(SizeType.AutoSize));

        _lblScaleTitle.Dock = DockStyle.Top;
        _lblScaleTitle.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblScaleTitle.Padding = new Padding(0, 0, 0, 8);
        _lblScaleTitle.Appearance.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        _lblScaleTitle.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        _lblScaleSummary.Dock = DockStyle.Fill;
        _lblScaleSummary.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblScaleSummary.Appearance.Font = new Font("Segoe UI", 9.75f);
        _lblScaleSummary.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        _lblScaleCompare.Dock = DockStyle.Bottom;
        _lblScaleCompare.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblScaleCompare.Padding = new Padding(0, 8, 0, 0);
        _lblScaleCompare.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        _lblScaleCompare.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        scaleStack.Controls.Add(_lblScaleTitle, 0, 0);
        scaleStack.Controls.Add(_lblScaleSummary, 0, 1);
        scaleStack.Controls.Add(_lblScaleCompare, 0, 2);
        _scaleCard.Controls.Add(scaleStack);

        topVisualSplit.Controls.Add(_scaleVisualizer, 0, 0);
        topVisualSplit.Controls.Add(_scaleCard, 1, 0);

        var grpLinks = new GroupControl { Text = "Bu Ölçekteki İlişkili Bilgi Düğümleri (Çift tıkla → İncele)", Dock = DockStyle.Fill, Margin = new Padding(0, 8, 0, 0) };
        _scaleLinksGrid.Dock = DockStyle.Fill;
        _scaleLinksGrid.MainView = _scaleLinksView;
        _scaleLinksGrid.ViewCollection.Add(_scaleLinksView);
        _scaleLinksView.OptionsBehavior.Editable = false;
        _scaleLinksView.OptionsView.ShowGroupPanel = false;
        _scaleLinksView.RowHeight = 30;
        _scaleLinksView.DoubleClick += async (_, _) =>
        {
            if (_scaleLinksView.GetFocusedRow() is LinkRow r)
                await _nav.OpenNodeDetailAsync(r.NodeId);
        };
        grpLinks.Controls.Add(_scaleLinksGrid);

        rightLayout.Controls.Add(topVisualSplit, 0, 0);
        rightLayout.Controls.Add(grpLinks, 0, 1);
        split.Panel2.Controls.Add(rightLayout);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 8 };
        page.Controls.Add(split);
        page.Controls.Add(spacer);
        page.Controls.Add(_scaleHeaderPanel);
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _timeHeaderPanel.Appearance.BackColor = AtlasTheme.CardBg;
        _timeHeaderPanel.Appearance.Options.UseBackColor = true;
        _scaleHeaderPanel.Appearance.BackColor = AtlasTheme.CardBg;
        _scaleHeaderPanel.Appearance.Options.UseBackColor = true;
        _timeCard.Appearance.BackColor = AtlasTheme.CardBg;
        _timeCard.Appearance.Options.UseBackColor = true;
        _scaleCard.Appearance.BackColor = AtlasTheme.CardBg;
        _scaleCard.Appearance.Options.UseBackColor = true;
        _lblEpochTitle.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblEpochSummary.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblEpochNote.Appearance.ForeColor = AtlasTheme.HypothesisColor;
        _lblScaleTitle.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblScaleSummary.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblScaleCompare.Appearance.ForeColor = AtlasTheme.ConceptColor;

        if (_epochs.Count > 0)
            ConfigureRibbonPalette();
        _timelineRibbon.Invalidate();
        _scaleVisualizer.Invalidate();
    }

    private void ConfigureRibbonPalette()
    {
        var shortLabels = new[]
        {
            "t = 0", "380 bin y", "1 Mr y", "4,6 Mr ö", "LUCA",
            "2 Mr ö", "540 Mn ö", "Bilinç", "21. yy", "Gelecek"
        };
        var colors = _epochs.Select(e => AtlasTheme.GetDomainColor(e.PrimaryDomain)).ToArray();
        _timelineRibbon.Configure(shortLabels, colors);
    }

    public async Task RefreshDataAsync()
    {
        _epochs = await _service.GetTimelineAsync();
        _scales = await _service.GetScalesAsync();

        ConfigureRibbonPalette();

        _timeGrid.DataSource = _epochs.Select(e => new
        {
            Sıra = e.Order,
            Zaman = e.TimeLabel,
            Çağ = e.Title,
            Alan = e.DomainName,
            Düğüm = e.LinkedNodes.Count
        }).ToList();
        _timeView.PopulateColumns();

        _scaleGrid.DataSource = _scales.Select(s => new
        {
            Sıra = s.Order,
            Ölçek = s.ScaleLabel,
            Basamak = s.Title,
            Alan = s.DomainName,
            Düğüm = s.LinkedNodes.Count
        }).ToList();
        _scaleView.PopulateColumns();

        if (_epochs.Count > 0)
            SelectEpoch(0);
        if (_scales.Count > 0)
            SelectScale(0);
    }

    private void SelectEpoch(int index)
    {
        _syncingSelection = true;
        try
        {
            _currentEpochIndex = index;
            var e = _epochs[index];
            _timelineRibbon.SetSelectedIndex(index);
            _timeView.FocusedRowHandle = index;
            _lblTimeCurrent.Text = $"⏳   Çağ {e.Order}/{_epochs.Count}: {e.TimeLabel} — {e.Title}";
            _lblEpochBadge.Text = $"{e.TimeLabel}  •  {e.DomainName.ToUpperInvariant()}";
            _lblEpochBadge.Appearance.ForeColor = AtlasTheme.GetDomainColor(e.PrimaryDomain);
            _lblEpochTitle.Text = e.Title;
            _lblEpochSummary.Text = e.Summary;
            _lblEpochNote.Text = $"Epistemik Not: {e.EpistemicNote}";

            _timeLinksGrid.DataSource = e.LinkedNodes.Select(n => new LinkRow(n.NodeId, n.NodeTypeName, n.Title)).ToList();
            _timeLinksView.PopulateColumns();
            if (_timeLinksView.Columns["NodeId"] is { } cId) cId.Visible = false;
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    private void SelectScale(int index)
    {
        _syncingSelection = true;
        try
        {
            _currentScaleIndex = index;
            var s = _scales[index];
            _trkScale.Value = index;
            _scaleView.FocusedRowHandle = index;
            _lblScaleCurrent.Text = $"🔭   Ölçek {s.Order}/{_scales.Count}: {s.ScaleLabel} — {s.Title}";
            _scaleVisualizer.SetScale(s.ExponentMeters, s.ScaleLabel, s.Title, AtlasTheme.GetDomainColor(s.PrimaryDomain));
            _lblScaleTitle.Text = $"{s.Title} ({s.DomainName})";
            _lblScaleSummary.Text = s.Summary;
            _lblScaleCompare.Text = $"Karşılaştırma: {s.ComparisonExample}";

            _scaleLinksGrid.DataSource = s.LinkedNodes.Select(n => new LinkRow(n.NodeId, n.NodeTypeName, n.Title)).ToList();
            _scaleLinksView.PopulateColumns();
            if (_scaleLinksView.Columns["NodeId"] is { } cId) cId.Visible = false;
        }
        finally
        {
            _syncingSelection = false;
        }
    }

    private sealed record LinkRow(Guid NodeId, string Tür, string Başlık);
}
