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
        _filterPanel.Padding = new Padding(12);
        var filterPanel = _filterPanel;
        filterPanel.Appearance.BackColor = AtlasTheme.CardBg;
        filterPanel.Appearance.Options.UseBackColor = true;

        var lblTitle = new LabelControl
        {
            Text = "Arama ve Filtreleme (Soru, Kavram, Hipotez, Kanıt)",
            Location = new Point(12, 8)
        };
        lblTitle.Appearance.Font = AtlasTheme.SectionFont;

        _txtQuery.Location = new Point(12, 38);
        _txtQuery.Size = new Size(260, 26);
        _txtQuery.Properties.NullValuePrompt = "Başlık, açıklama veya özet ara...";
        _txtQuery.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
                await ApplySearchAsync();
        };

        _cmbDomain.Location = new Point(282, 38);
        _cmbDomain.Size = new Size(155, 26);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Tüm Alanlar", "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 0;

        _cmbType.Location = new Point(447, 38);
        _cmbType.Size = new Size(120, 26);
        _cmbType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbType.Properties.Items.AddRange(new object[] { "Tümü", "Soru", "Kavram", "Hipotez", "Kanıt" });
        _cmbType.SelectedIndex = 0;

        _cmbDifficulty.Location = new Point(577, 38);
        _cmbDifficulty.Size = new Size(120, 26);
        _cmbDifficulty.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDifficulty.Properties.Items.AddRange(new object[] { "Tüm Zorluklar", "Başlangıç", "Orta", "İleri" });
        _cmbDifficulty.SelectedIndex = 0;

        _txtTag.Location = new Point(707, 38);
        _txtTag.Size = new Size(130, 26);
        _txtTag.Properties.NullValuePrompt = "Etiket (örn. cmb)";

        var btnSearch = new SimpleButton
        {
            Text = "Ara / Filtrele",
            Location = new Point(847, 36),
            Size = new Size(105, 28)
        };
        btnSearch.Appearance.BackColor = AtlasTheme.NavyPrimary;
        btnSearch.Appearance.ForeColor = Color.White;
        btnSearch.Appearance.Options.UseBackColor = true;
        btnSearch.Appearance.Options.UseForeColor = true;
        btnSearch.Click += async (_, _) => await ApplySearchAsync();

        var btnClear = new SimpleButton
        {
            Text = "Temizle",
            Location = new Point(958, 36),
            Size = new Size(76, 28)
        };
        btnClear.Click += async (_, _) =>
        {
            _txtQuery.Text = string.Empty;
            _txtTag.Text = string.Empty;
            _cmbDomain.SelectedIndex = 0;
            _cmbType.SelectedIndex = 0;
            _cmbDifficulty.SelectedIndex = 0;
            await ApplySearchAsync();
        };

        _lblCount.Location = new Point(12, 72);
        _lblCount.Appearance.Font = AtlasTheme.CaptionFont;
        _lblCount.Appearance.ForeColor = AtlasTheme.TextMuted;

        var btnOpenDetail = new SimpleButton
        {
            Text = "Ayrıntıyı Aç",
            Location = new Point(740, 68),
            Size = new Size(100, 24)
        };
        btnOpenDetail.Click += async (_, _) =>
        {
            if (_view.GetFocusedRow() is SearchRow row)
                await _nav.OpenNodeDetailAsync(row.Id);
        };

        var btnOpenMap = new SimpleButton
        {
            Text = "Haritada Göster",
            Location = new Point(847, 68),
            Size = new Size(115, 24)
        };
        btnOpenMap.Click += async (_, _) =>
        {
            if (_view.GetFocusedRow() is SearchRow row)
                await _nav.OpenMapAsync(row.Domain, row.Id, true);
        };

        filterPanel.Controls.AddRange(new Control[]
        {
            lblTitle, _txtQuery, _cmbDomain, _cmbType, _cmbDifficulty, _txtTag,
            btnSearch, btnClear, _lblCount, btnOpenDetail, btnOpenMap
        });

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
