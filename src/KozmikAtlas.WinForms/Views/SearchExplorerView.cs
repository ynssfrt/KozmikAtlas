using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class SearchExplorerView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly INavigationHost _nav;

    private readonly PanelControl _filterPanel = new();
    private readonly TextEdit _txtQuery = new();
    private readonly ComboBoxEdit _cmbDomain = new();
    private readonly ComboBoxEdit _cmbType = new();
    private readonly ComboBoxEdit _cmbDifficulty = new();
    private readonly TextEdit _txtTag = new();
    private readonly LabelControl _lblCount = new();
    private readonly GridControl _grid = new();
    private readonly GridView _view = new();

    public SearchExplorerView(ExplorationService explorationService, INavigationHost nav)
    {
        _explorationService = explorationService;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += ApplyThemeColors;
        ApplyThemeColors();
    }

    private void ApplyThemeColors()
    {
        BackColor = AtlasTheme.SurfaceBg;
        _filterPanel.Appearance.BackColor = AtlasTheme.CardBg;
        _filterPanel.Appearance.Options.UseBackColor = true;
        _lblCount.Appearance.ForeColor = AtlasTheme.TextMuted;
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = AtlasTheme.SurfaceBg;
        Padding = new Padding(16);

        _filterPanel.Dock = DockStyle.Top;
        _filterPanel.Height = 98;
        _filterPanel.Padding = new Padding(10, 6, 10, 6);
        var filterPanel = _filterPanel;

        var topRow = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, WrapContents = false, BackColor = Color.Transparent };
        _txtQuery.Size = new Size(220, 26);
        _txtQuery.Margin = new Padding(2, 3, 6, 0);
        _txtQuery.Properties.NullValuePrompt = "Başlık, açıklama veya özet ara...";
        _txtQuery.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
                await ApplySearchAsync();
        };

        _cmbDomain.Size = new Size(145, 26);
        _cmbDomain.Margin = new Padding(0, 3, 6, 0);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Tüm Alanlar", "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 0;

        _cmbType.Size = new Size(105, 26);
        _cmbType.Margin = new Padding(0, 3, 6, 0);
        _cmbType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbType.Properties.Items.AddRange(new object[] { "Tümü", "Soru", "Kavram", "Hipotez", "Kanıt" });
        _cmbType.SelectedIndex = 0;

        _cmbDifficulty.Size = new Size(108, 26);
        _cmbDifficulty.Margin = new Padding(0, 3, 6, 0);
        _cmbDifficulty.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDifficulty.Properties.Items.AddRange(new object[] { "Tüm Zorluklar", "Başlangıç", "Orta", "İleri" });
        _cmbDifficulty.SelectedIndex = 0;

        _txtTag.Size = new Size(115, 26);
        _txtTag.Margin = new Padding(0, 3, 6, 0);
        _txtTag.Properties.NullValuePrompt = "Etiket...";

        var btnSearch = new SimpleButton { Text = "Ara / Filtrele", Size = new Size(96, 27), Margin = new Padding(0, 2, 6, 0) };
        btnSearch.Appearance.BackColor = Color.FromArgb(15, 30, 54);
        btnSearch.Appearance.ForeColor = Color.White;
        btnSearch.Appearance.Options.UseBackColor = true;
        btnSearch.Appearance.Options.UseForeColor = true;
        btnSearch.Click += async (_, _) => await ApplySearchAsync();

        var btnClear = new SimpleButton { Text = "Temizle", Size = new Size(70, 27), Margin = new Padding(0, 2, 0, 0) };
        btnClear.Click += async (_, _) =>
        {
            _txtQuery.Text = string.Empty;
            _txtTag.Text = string.Empty;
            _cmbDomain.SelectedIndex = 0;
            _cmbType.SelectedIndex = 0;
            _cmbDifficulty.SelectedIndex = 0;
            await ApplySearchAsync();
        };

        topRow.Controls.AddRange(new Control[] { _txtQuery, _cmbDomain, _cmbType, _cmbDifficulty, _txtTag, btnSearch, btnClear });

        var bottomRow = new Panel { Dock = DockStyle.Bottom, Height = 32, BackColor = Color.Transparent };
        _lblCount.Dock = DockStyle.Left;
        _lblCount.Padding = new Padding(4, 7, 0, 0);
        _lblCount.Appearance.Font = AtlasTheme.CaptionFont;

        var rightBtns = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 240, FlowDirection = FlowDirection.RightToLeft, WrapContents = false, BackColor = Color.Transparent };
        var btnOpenMap = new SimpleButton { Text = "◎ Haritada Gör", Size = new Size(116, 26), Margin = new Padding(6, 2, 0, 0) };
        btnOpenMap.Click += async (_, _) =>
        {
            if (_view.GetFocusedRow() is SearchRow row)
                await _nav.OpenMapAsync(row.Domain, row.Id, true);
        };
        var btnOpenDetail = new SimpleButton { Text = "Ayrıntıyı Aç →", Size = new Size(106, 26), Margin = new Padding(0, 2, 0, 0) };
        btnOpenDetail.Click += async (_, _) =>
        {
            if (_view.GetFocusedRow() is SearchRow row)
                await _nav.OpenNodeDetailAsync(row.Id);
        };
        rightBtns.Controls.AddRange(new Control[] { btnOpenMap, btnOpenDetail });
        bottomRow.Controls.AddRange(new Control[] { rightBtns, _lblCount });

        filterPanel.Controls.Add(bottomRow);
        filterPanel.Controls.Add(topRow);

        _grid.Dock = DockStyle.Fill;
        _grid.MainView = _view;
        _grid.ViewCollection.Add(_view);
        _view.OptionsBehavior.Editable = false;
        _view.OptionsView.ShowGroupPanel = false;
        _view.OptionsView.EnableAppearanceEvenRow = true;
        _view.RowHeight = 30;
        _view.DoubleClick += async (_, _) =>
        {
            if (_view.GetFocusedRow() is SearchRow row)
                await _nav.OpenNodeDetailAsync(row.Id);
        };
        _view.RowCellStyle += (_, e) =>
        {
            if (e.Column.FieldName == "Tür" && e.CellValue is string t)
            {
                e.Appearance.ForeColor = AtlasTheme.GetNodeTypeColor(t);
                e.Appearance.Font = AtlasTheme.BoldBodyFont;
            }
        };

        var spacer = new Panel { Dock = DockStyle.Top, Height = 10, BackColor = Color.Transparent };
        Controls.Add(_grid);
        Controls.Add(spacer);
        Controls.Add(filterPanel);
    }

    public async Task SearchWithPresetAsync(DomainKind? domain, string? query, string? tag = null)
    {
        _txtQuery.Text = query ?? string.Empty;
        _txtTag.Text = tag ?? string.Empty;
        _cmbDomain.SelectedIndex = domain switch
        {
            DomainKind.Evren => 1,
            DomainKind.Yasam => 2,
            DomainKind.Bilinc => 3,
            DomainKind.InsanliginGelecegi => 4,
            _ => 0
        };
        await ApplySearchAsync();
    }

    public async Task ApplySearchAsync()
    {
        DomainKind? domain = _cmbDomain.SelectedIndex switch
        {
            1 => DomainKind.Evren,
            2 => DomainKind.Yasam,
            3 => DomainKind.Bilinc,
            4 => DomainKind.InsanliginGelecegi,
            _ => null
        };

        DifficultyLevel? diff = _cmbDifficulty.SelectedIndex switch
        {
            1 => DifficultyLevel.Baslangic,
            2 => DifficultyLevel.Orta,
            3 => DifficultyLevel.Ileri,
            _ => null
        };

        var nodeType = _cmbType.SelectedIndex == 0 ? null : _cmbType.Text;
        var results = await _explorationService.SearchNodesAsync(new KnowledgeSearchCriteria(
            _txtQuery.Text,
            domain,
            nodeType,
            diff,
            _txtTag.Text));

        _lblCount.Text = $"{results.Count} bilgi düğümü bulundu. Ayrıntı için satıra çift tıklayın.";

        var rows = results.Select(n => new SearchRow(
            n.Id,
            n.Domain,
            n.NodeTypeName,
            n.DomainName,
            n.Title,
            n.EpistemicLabel,
            n.DifficultyName,
            n.ProgressStatus.ToDisplayName(),
            n.DisplaySummary)).ToList();

        _grid.DataSource = rows;
        _view.PopulateColumns();
        if (_view.Columns["Id"] is { } cId) cId.Visible = false;
        if (_view.Columns["Domain"] is { } cDom) cDom.Visible = false;
        if (_view.Columns["Tür"] is { } cType) { cType.Width = 80; cType.MaxWidth = 95; }
        if (_view.Columns["Alan"] is { } cArea) { cArea.Width = 135; cArea.MaxWidth = 160; }
        if (_view.Columns["Başlık"] is { } cTitle) { cTitle.Width = 260; }
        if (_view.Columns["BilimselStatü"] is { } cStat) { cStat.Caption = "Bilimsel Statü"; cStat.Width = 155; }
        if (_view.Columns["Zorluk"] is { } cDiff) { cDiff.Width = 80; cDiff.MaxWidth = 95; }
        if (_view.Columns["İlerleme"] is { } cProg) { cProg.Width = 95; cProg.MaxWidth = 115; }
        if (_view.Columns["ÇokBiçimliÖzet"] is { } cPoly) { cPoly.Caption = "Özet (GetDisplaySummary)"; cPoly.Width = 380; }
    }

    private sealed record SearchRow(
        Guid Id,
        DomainKind Domain,
        string Tür,
        string Alan,
        string Başlık,
        string BilimselStatü,
        string Zorluk,
        string İlerleme,
        string ÇokBiçimliÖzet);
}
