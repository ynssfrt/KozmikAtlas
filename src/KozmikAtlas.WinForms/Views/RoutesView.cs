using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Strategies;
using KozmikAtlas.WinForms.Navigation;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Views;

public sealed class RoutesView : XtraUserControl
{
    private readonly ExplorationService _explorationService;
    private readonly KnowledgeManagementService _managementService;
    private readonly ProgressService _progressService;
    private readonly INavigationHost _nav;

    private readonly GridControl _pathsGrid = new();
    private readonly GridView _pathsView = new();
    private readonly GridControl _stepsGrid = new();
    private readonly GridView _stepsView = new();

    private readonly ComboBoxEdit _cmbStrategy = new();
    private readonly ComboBoxEdit _cmbDomain = new();
    private readonly ComboBoxEdit _cmbDifficulty = new();
    private readonly SpinEdit _spnSteps = new();
    private readonly TextEdit _txtCustomTitle = new();
    private readonly LabelControl _lblActivePathTitle = new();
    private readonly LabelControl _lblActivePathDesc = new();
    private readonly SimpleButton _btnSaveDraft = new();

    private List<IExplorationStrategy> _strategies = new();
    private PathDetailDto? _currentDetail;
    private bool _isUnsavedDraft;
    private Guid? _seedStartingNodeId;

    public RoutesView(
        ExplorationService explorationService,
        KnowledgeManagementService managementService,
        ProgressService progressService,
        INavigationHost nav)
    {
        _explorationService = explorationService;
        _managementService = managementService;
        _progressService = progressService;
        _nav = nav;
        InitializeLayout();
        AtlasTheme.ThemeChanged += () => BackColor = AtlasTheme.SurfaceBg;
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        BackColor = AtlasTheme.SurfaceBg;
        Padding = new Padding(14);

        // Top Generator Panel (Strategy Pattern UI)
        var genPanel = new GroupControl
        {
            Text = "Strateji Tabanlı Kişisel Keşif Rotası Üret (IExplorationStrategy)",
            Dock = DockStyle.Top,
            Height = 112,
            Padding = new Padding(10)
        };

        var lblStrat = new LabelControl { Text = "Strateji:", Location = new Point(12, 34) };
        _cmbStrategy.Location = new Point(68, 30);
        _cmbStrategy.Size = new Size(205, 26);
        _cmbStrategy.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        var lblDom = new LabelControl { Text = "Alan:", Location = new Point(284, 34) };
        _cmbDomain.Location = new Point(320, 30);
        _cmbDomain.Size = new Size(150, 26);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Tüm Alanlar", "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 0;

        var lblDiff = new LabelControl { Text = "En Fazla Zorluk:", Location = new Point(480, 34) };
        _cmbDifficulty.Location = new Point(575, 30);
        _cmbDifficulty.Size = new Size(110, 26);
        _cmbDifficulty.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDifficulty.Properties.Items.AddRange(new object[] { "Tümü", "Başlangıç", "Orta", "İleri" });
        _cmbDifficulty.SelectedIndex = 0;

        var lblSteps = new LabelControl { Text = "Adım:", Location = new Point(695, 34) };
        _spnSteps.Location = new Point(736, 30);
        _spnSteps.Size = new Size(60, 26);
        _spnSteps.Properties.MinValue = 2;
        _spnSteps.Properties.MaxValue = 10;
        _spnSteps.Properties.IsFloatValue = false;
        _spnSteps.Value = 5;

        _txtCustomTitle.Location = new Point(12, 68);
        _txtCustomTitle.Size = new Size(458, 26);
        _txtCustomTitle.Properties.NullValuePrompt = "İsteğe bağlı özel rota başlığı...";

        var btnGenerate = new SimpleButton
        {
            Text = "Taslak Rota Üret",
            Location = new Point(480, 66),
            Size = new Size(145, 28)
        };
        btnGenerate.Appearance.BackColor = AtlasTheme.TealAccent;
        btnGenerate.Appearance.ForeColor = Color.White;
        btnGenerate.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnGenerate.Appearance.Options.UseBackColor = true;
        btnGenerate.Appearance.Options.UseForeColor = true;
        btnGenerate.Click += async (_, _) => await GenerateDraftAsync();

        _btnSaveDraft.Text = "Taslağı Kaydet";
        _btnSaveDraft.Location = new Point(635, 66);
        _btnSaveDraft.Size = new Size(130, 28);
        _btnSaveDraft.Enabled = false;
        _btnSaveDraft.Appearance.BackColor = AtlasTheme.NavyPrimary;
        _btnSaveDraft.Appearance.ForeColor = Color.White;
        _btnSaveDraft.Appearance.Options.UseBackColor = true;
        _btnSaveDraft.Appearance.Options.UseForeColor = true;
        _btnSaveDraft.Click += async (_, _) => await SaveCurrentDraftAsync();

        genPanel.Controls.AddRange(new Control[]
        {
            lblStrat, _cmbStrategy, lblDom, _cmbDomain, lblDiff, _cmbDifficulty,
            lblSteps, _spnSteps, _txtCustomTitle, btnGenerate, _btnSaveDraft
        });

        // Main Split: Saved/Ready Paths (Left) + Selected Path Steps (Right)
        var split = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            SplitterPosition = 430
        };

        var grpPaths = new GroupControl { Text = "Hazır ve Kayıtlı Keşif Rotaları", Dock = DockStyle.Fill };
        _pathsGrid.Dock = DockStyle.Fill;
        _pathsGrid.MainView = _pathsView;
        _pathsGrid.ViewCollection.Add(_pathsView);
        _pathsView.OptionsBehavior.Editable = false;
        _pathsView.OptionsView.ShowGroupPanel = false;
        _pathsView.RowHeight = 30;
        _pathsView.FocusedRowChanged += async (_, _) =>
        {
            if (_pathsView.GetFocusedRow() is PathRow row)
                await LoadSavedPathDetailAsync(row.Id);
        };
        grpPaths.Controls.Add(_pathsGrid);
        split.Panel1.Controls.Add(grpPaths);

        // Right panel: Path Details + Steps
        var grpSteps = new GroupControl { Text = "Rota Adımları ve İlerleme", Dock = DockStyle.Fill };
        var stepsHeader = new Panel { Dock = DockStyle.Top, Height = 82, Padding = new Padding(8) };

        _lblActivePathTitle.Location = new Point(8, 6);
        _lblActivePathTitle.Appearance.Font = AtlasTheme.SectionFont;
        _lblActivePathTitle.Text = "Bir rota seçin veya yukarıdan yeni rota üretin";

        _lblActivePathDesc.Location = new Point(8, 30);
        _lblActivePathDesc.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblActivePathDesc.Size = new Size(650, 38);
        _lblActivePathDesc.Appearance.Font = AtlasTheme.CaptionFont;
        _lblActivePathDesc.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblActivePathDesc.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        var stepButtons = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(6) };
        var btnOpenStep = new SimpleButton { Text = "Adım Düğümünü Aç →", Location = new Point(6, 6), Size = new Size(160, 28) };
        btnOpenStep.Appearance.BackColor = AtlasTheme.QuestionColor;
        btnOpenStep.Appearance.ForeColor = Color.White;
        btnOpenStep.Appearance.Options.UseBackColor = true;
        btnOpenStep.Appearance.Options.UseForeColor = true;
        btnOpenStep.Click += async (_, _) =>
        {
            if (_stepsView.GetFocusedRow() is StepRow step)
                await _nav.OpenNodeDetailAsync(step.NodeId);
        };

        var btnCompleteStep = new SimpleButton { Text = "✓ Adımı Tamamlandı İşaretle", Location = new Point(176, 6), Size = new Size(195, 28) };
        btnCompleteStep.Appearance.BackColor = AtlasTheme.EvidenceColor;
        btnCompleteStep.Appearance.ForeColor = Color.White;
        btnCompleteStep.Appearance.Options.UseBackColor = true;
        btnCompleteStep.Appearance.Options.UseForeColor = true;
        btnCompleteStep.Click += async (_, _) =>
        {
            if (_stepsView.GetFocusedRow() is StepRow step)
            {
                var res = await _progressService.SetNodeProgressAsync(step.NodeId, ProgressStatus.Completed);
                _nav.ShowStatus(res.Message, !res.IsSuccess);
                await ReloadCurrentStepsAfterProgressAsync();
            }
        };

        stepButtons.Controls.AddRange(new Control[] { btnOpenStep, btnCompleteStep });
        stepsHeader.Controls.AddRange(new Control[] { _lblActivePathTitle, _lblActivePathDesc });

        _stepsGrid.Dock = DockStyle.Fill;
        _stepsGrid.MainView = _stepsView;
        _stepsGrid.ViewCollection.Add(_stepsView);
        _stepsView.OptionsBehavior.Editable = false;
        _stepsView.OptionsView.ShowGroupPanel = false;
        _stepsView.RowHeight = 32;
        _stepsView.DoubleClick += async (_, _) =>
        {
            if (_stepsView.GetFocusedRow() is StepRow step)
                await _nav.OpenNodeDetailAsync(step.NodeId);
        };

        grpSteps.Controls.Add(_stepsGrid);
        grpSteps.Controls.Add(stepButtons);
        grpSteps.Controls.Add(stepsHeader);
        split.Panel2.Controls.Add(grpSteps);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 10 };
        Controls.Add(split);
        Controls.Add(spacer);
        Controls.Add(genPanel);
    }

    public async Task RefreshDataAsync(Guid? pathId = null, Guid? seedStartingNodeId = null)
    {
        _seedStartingNodeId = seedStartingNodeId;

        if (_strategies.Count == 0)
        {
            _strategies = _explorationService.GetAvailableStrategies().ToList();
            _cmbStrategy.Properties.Items.Clear();
            foreach (var s in _strategies)
                _cmbStrategy.Properties.Items.Add(s.Name);
            if (_strategies.Count > 0)
                _cmbStrategy.SelectedIndex = 0;
        }

        var paths = await _explorationService.GetAllPathsAsync();
        var rows = paths.Select(p => new PathRow(
            p.Id,
            p.Title,
            p.DomainName,
            p.StrategyName,
            $"{p.CompletedSteps}/{p.TotalSteps}",
            $"{p.EstimatedMinutes} dk",
            p.StatusName)).ToList();

        _pathsGrid.DataSource = rows;
        _pathsView.PopulateColumns();
        if (_pathsView.Columns["Id"] is { } cId) cId.Visible = false;

        if (seedStartingNodeId.HasValue)
        {
            await GenerateDraftAsync();
            return;
        }

        if (pathId.HasValue)
        {
            await LoadSavedPathDetailAsync(pathId.Value);
        }
        else if (rows.Count > 0)
        {
            await LoadSavedPathDetailAsync(rows[0].Id);
        }
    }

    private async Task GenerateDraftAsync()
    {
        if (_cmbStrategy.SelectedIndex < 0 || _cmbStrategy.SelectedIndex >= _strategies.Count)
            return;

        var strategy = _strategies[_cmbStrategy.SelectedIndex];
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

        var prefs = new ExplorationPreferences(
            PreferredDomain: domain,
            MaxDifficulty: diff,
            MaxSteps: Convert.ToInt32(_spnSteps.Value),
            StartingNodeId: _seedStartingNodeId,
            IncludeHypotheses: true,
            CustomTitle: _txtCustomTitle.Text);

        var res = await _explorationService.GenerateDraftPathAsync(strategy.Key, prefs);
        _seedStartingNodeId = null;

        if (!res.IsSuccess || res.Data is null)
        {
            XtraMessageBox.Show(res.Message, "Rota Üretilemedi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            _nav.ShowStatus(res.Message, isError: true);
            return;
        }

        _isUnsavedDraft = true;
        _btnSaveDraft.Enabled = true;
        DisplayPathDetail(res.Data, isDraft: true);
        _nav.ShowStatus(res.Message);
    }

    private async Task SaveCurrentDraftAsync()
    {
        if (_currentDetail is null || !_isUnsavedDraft)
            return;

        var req = new SavePathRequest(
            null,
            _currentDetail.Title,
            _currentDetail.Description,
            _currentDetail.Domain,
            _currentDetail.Difficulty,
            _currentDetail.EstimatedMinutes,
            _currentDetail.StrategyName,
            PublishImmediately: true,
            _currentDetail.Steps.Select(s => new SavePathStepRequest(s.NodeId, s.Prompt, s.IsOptional)).ToList());

        var res = await _managementService.SavePathAsync(req);
        _nav.ShowStatus(res.Message, !res.IsSuccess);
        if (!res.IsSuccess)
        {
            XtraMessageBox.Show(res.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        _isUnsavedDraft = false;
        _btnSaveDraft.Enabled = false;
        await RefreshDataAsync(res.Data);
    }

    private async Task LoadSavedPathDetailAsync(Guid pathId)
    {
        var detail = await _explorationService.GetPathDetailAsync(pathId);
        if (detail is null)
            return;

        _isUnsavedDraft = false;
        _btnSaveDraft.Enabled = false;
        DisplayPathDetail(detail, isDraft: false);
    }

    private void DisplayPathDetail(PathDetailDto detail, bool isDraft)
    {
        _currentDetail = detail;
        var draftBadge = isDraft ? " [KAYDEDİLMEMİŞ TASLAK]" : $" [{detail.StatusName}]";
        _lblActivePathTitle.Text = $"{detail.Title}{draftBadge}";
        _lblActivePathDesc.Text = $"{detail.Description}  •  Strateji: {detail.StrategyName}  •  Tahmini Süre: {detail.EstimatedMinutes} dk";

        var stepRows = detail.Steps.Select(s => new StepRow(
            s.NodeId,
            s.StepOrder,
            s.NodeTypeName,
            s.NodeTitle,
            s.ProgressStatus.ToDisplayName(),
            s.IsOptional ? "İsteğe bağlı" : "Temel",
            s.Prompt)).ToList();

        _stepsGrid.DataSource = stepRows;
        _stepsView.PopulateColumns();
        if (_stepsView.Columns["NodeId"] is { } cId) cId.Visible = false;
        if (_stepsView.Columns["Sıra"] is { } cOrd) { cOrd.Width = 45; cOrd.MaxWidth = 55; }
        if (_stepsView.Columns["Tür"] is { } cType) { cType.Width = 75; cType.MaxWidth = 90; }
        if (_stepsView.Columns["Düğüm"] is { } cNode) cNode.Width = 230;
        if (_stepsView.Columns["Durum"] is { } cStat) { cStat.Width = 95; cStat.MaxWidth = 115; }
        if (_stepsView.Columns["Öncelik"] is { } cOpt) { cOpt.Width = 85; cOpt.MaxWidth = 100; }
    }

    private async Task ReloadCurrentStepsAfterProgressAsync()
    {
        if (_currentDetail is null)
            return;

        if (_isUnsavedDraft)
        {
            await RefreshDataAsync();
        }
        else
        {
            var id = _currentDetail.Id;
            await RefreshDataAsync(id);
        }
    }

    private sealed record PathRow(Guid Id, string Başlık, string Alan, string Strateji, string İlerleme, string Süre, string Durum);
    private sealed record StepRow(Guid NodeId, int Sıra, string Tür, string Düğüm, string Durum, string Öncelik, string RehberNotu);
}
