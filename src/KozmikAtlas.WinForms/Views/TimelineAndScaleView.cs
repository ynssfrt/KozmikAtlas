using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using KozmikAtlas.Application.Services;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class TimelineAndScaleView : XtraUserControl
{
    private readonly CosmicTimelineAndScaleService _service;
    private readonly INavigationHost _nav;

    // Timeline controls
    private readonly TrackBarControl _trkTime = new();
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
    private readonly TrackBarControl _trkScale = new();
    private readonly LabelControl _lblScaleCurrent = new();
    private readonly GridControl _scaleGrid = new();
    private readonly GridView _scaleView = new();
    private readonly PanelControl _scaleCard = new();
    private readonly LabelControl _lblScaleExponent = new();
    private readonly LabelControl _lblScaleTitle = new();
    private readonly LabelControl _lblScaleSummary = new();
    private readonly LabelControl _lblScaleCompare = new();
    private readonly GridControl _scaleLinksGrid = new();
    private readonly GridView _scaleLinksView = new();

    private IReadOnlyList<CosmicTimelineEpochDto> _epochs = Array.Empty<CosmicTimelineEpochDto>();
    private IReadOnlyList<CosmicScaleLevelDto> _scales = Array.Empty<CosmicScaleLevelDto>();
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

        var tabTime = new XtraTabPage { Text = "⏳ Kozmik Zaman Çizelgesi (t = 0 → Uzak Gelecek)" };
        BuildTimelineTab(tabTime);

        var tabScale = new XtraTabPage { Text = "🔭 Kozmik Ölçek Gezgini (10⁻³⁵ m → 10²⁶ m)" };
        BuildScaleTab(tabScale);

        tabs.TabPages.AddRange(new[] { tabTime, tabScale });
        Controls.Add(tabs);
    }

    private void BuildTimelineTab(XtraTabPage page)
    {
        var sliderPanel = new PanelControl { Dock = DockStyle.Top, Height = 82, Padding = new Padding(14, 8, 14, 8) };
        _lblTimeCurrent.Location = new Point(14, 8);
        _lblTimeCurrent.Appearance.Font = AtlasTheme.SectionFont;
        _lblTimeCurrent.Text = "Zaman Çizelgesinde Gezinin (13,8 Milyar Yıllık Yolculuk)";

        _trkTime.Location = new Point(12, 34);
        _trkTime.Size = new Size(1060, 40);
        _trkTime.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _trkTime.Properties.Minimum = 0;
        _trkTime.Properties.Maximum = 9;
        _trkTime.Properties.TickFrequency = 1;
        _trkTime.Properties.ShowLabels = true;
        _trkTime.EditValueChanged += (_, _) =>
        {
            if (_syncingSelection || _epochs.Count == 0)
                return;
            SelectEpoch(Math.Clamp(_trkTime.Value, 0, _epochs.Count - 1));
        };

        sliderPanel.Controls.AddRange(new Control[] { _lblTimeCurrent, _trkTime });

        var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 480 };

        _timeGrid.Dock = DockStyle.Fill;
        _timeGrid.MainView = _timeView;
        _timeGrid.ViewCollection.Add(_timeView);
        _timeView.OptionsBehavior.Editable = false;
        _timeView.OptionsView.ShowGroupPanel = false;
        _timeView.RowHeight = 30;
        _timeView.FocusedRowChanged += (_, _) =>
        {
            if (_syncingSelection || _timeView.FocusedRowHandle < 0 || _timeView.FocusedRowHandle >= _epochs.Count)
                return;
            SelectEpoch(_timeView.FocusedRowHandle);
        };
        split.Panel1.Controls.Add(_timeGrid);

        // Right Detail + Linked Nodes
        var rightLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 52));

        _timeCard.Dock = DockStyle.Fill;
        _timeCard.Padding = new Padding(16);
        _lblEpochBadge.Location = new Point(16, 14);
        _lblEpochBadge.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblEpochTitle.Location = new Point(16, 40);
        _lblEpochTitle.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblEpochTitle.Size = new Size(540, 34);
        _lblEpochTitle.Appearance.Font = new Font("Segoe UI", 14f, FontStyle.Bold);
        _lblEpochSummary.Location = new Point(16, 82);
        _lblEpochSummary.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblEpochSummary.Size = new Size(540, 72);
        _lblEpochSummary.Appearance.Font = new Font("Segoe UI", 10f);
        _lblEpochSummary.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblEpochNote.Location = new Point(16, 162);
        _lblEpochNote.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblEpochNote.Size = new Size(540, 44);
        _lblEpochNote.Appearance.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
        _lblEpochNote.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _timeCard.Controls.AddRange(new Control[] { _lblEpochBadge, _lblEpochTitle, _lblEpochSummary, _lblEpochNote });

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
        page.Controls.Add(sliderPanel);
    }

    private void BuildScaleTab(XtraTabPage page)
    {
        var sliderPanel = new PanelControl { Dock = DockStyle.Top, Height = 82, Padding = new Padding(14, 8, 14, 8) };
        _lblScaleCurrent.Location = new Point(14, 8);
        _lblScaleCurrent.Appearance.Font = AtlasTheme.SectionFont;
        _lblScaleCurrent.Text = "Kozmik Ölçek Basamakları (61 Mertebe: Planck Uzunluğundan Gözlemlenebilir Evrene)";

        _trkScale.Location = new Point(12, 34);
        _trkScale.Size = new Size(1060, 40);
        _trkScale.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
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

        sliderPanel.Controls.AddRange(new Control[] { _lblScaleCurrent, _trkScale });

        var split = new SplitContainerControl { Dock = DockStyle.Fill, SplitterPosition = 480 };

        _scaleGrid.Dock = DockStyle.Fill;
        _scaleGrid.MainView = _scaleView;
        _scaleGrid.ViewCollection.Add(_scaleView);
        _scaleView.OptionsBehavior.Editable = false;
        _scaleView.OptionsView.ShowGroupPanel = false;
        _scaleView.RowHeight = 30;
        _scaleView.FocusedRowChanged += (_, _) =>
        {
            if (_syncingSelection || _scaleView.FocusedRowHandle < 0 || _scaleView.FocusedRowHandle >= _scales.Count)
                return;
            SelectScale(_scaleView.FocusedRowHandle);
        };
        split.Panel1.Controls.Add(_scaleGrid);

        var rightLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
        rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 52));

        _scaleCard.Dock = DockStyle.Fill;
        _scaleCard.Padding = new Padding(16);
        _lblScaleExponent.Location = new Point(16, 12);
        _lblScaleExponent.Appearance.Font = new Font("Segoe UI", 18f, FontStyle.Bold);
        _lblScaleTitle.Location = new Point(16, 50);
        _lblScaleTitle.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblScaleTitle.Size = new Size(540, 32);
        _lblScaleTitle.Appearance.Font = new Font("Segoe UI", 13.5f, FontStyle.Bold);
        _lblScaleSummary.Location = new Point(16, 90);
        _lblScaleSummary.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblScaleSummary.Size = new Size(540, 68);
        _lblScaleSummary.Appearance.Font = new Font("Segoe UI", 10f);
        _lblScaleSummary.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblScaleCompare.Location = new Point(16, 164);
        _lblScaleCompare.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblScaleCompare.Size = new Size(540, 44);
        _lblScaleCompare.Appearance.Font = new Font("Segoe UI", 9.25f, FontStyle.Bold);
        _lblScaleCompare.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _scaleCard.Controls.AddRange(new Control[] { _lblScaleExponent, _lblScaleTitle, _lblScaleSummary, _lblScaleCompare });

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

        rightLayout.Controls.Add(_scaleCard, 0, 0);
        rightLayout.Controls.Add(grpLinks, 0, 1);
        split.Panel2.Controls.Add(rightLayout);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 8 };
        page.Controls.Add(split);
        page.Controls.Add(spacer);
        page.Controls.Add(sliderPanel);
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _timeCard.Appearance.BackColor = AtlasTheme.CardBg;
        _timeCard.Appearance.Options.UseBackColor = true;
        _scaleCard.Appearance.BackColor = AtlasTheme.CardBg;
        _scaleCard.Appearance.Options.UseBackColor = true;
        _lblEpochTitle.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblEpochSummary.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblEpochNote.Appearance.ForeColor = AtlasTheme.HypothesisColor;
        _lblScaleExponent.Appearance.ForeColor = AtlasTheme.TealAccent;
        _lblScaleTitle.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblScaleSummary.Appearance.ForeColor = AtlasTheme.TextPrimary;
        _lblScaleCompare.Appearance.ForeColor = AtlasTheme.ConceptColor;
    }

    public async Task RefreshDataAsync()
    {
        _epochs = await _service.GetTimelineAsync();
        _scales = await _service.GetScalesAsync();

        _timeGrid.DataSource = _epochs.Select(e => new
        {
            Sıra = e.Order,
            Zaman = e.TimeLabel,
            Çağ = e.Title,
            Alan = e.DomainName,
            BağlıDüğüm = e.LinkedNodes.Count
        }).ToList();
        _timeView.PopulateColumns();

        _scaleGrid.DataSource = _scales.Select(s => new
        {
            Sıra = s.Order,
            Ölçek = s.ScaleLabel,
            Basamak = s.Title,
            Alan = s.DomainName,
            BağlıDüğüm = s.LinkedNodes.Count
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
            var e = _epochs[index];
            _trkTime.Value = index;
            _timeView.FocusedRowHandle = index;
            _lblTimeCurrent.Text = $"⏳ Çağ {e.Order}/{_epochs.Count}: {e.TimeLabel} — {e.Title}";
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
            var s = _scales[index];
            _trkScale.Value = index;
            _scaleView.FocusedRowHandle = index;
            _lblScaleCurrent.Text = $"🔭 Ölçek {s.Order}/{_scales.Count}: {s.ScaleLabel} — {s.Title}";
            _lblScaleExponent.Text = $"{s.ScaleLabel}  •  {s.DomainName}";
            _lblScaleTitle.Text = s.Title;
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
