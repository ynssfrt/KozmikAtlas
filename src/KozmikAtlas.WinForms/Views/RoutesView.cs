using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Strategies;
using KozmikAtlas.WinForms.Controls;
using KozmikAtlas.WinForms.Dialogs;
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
    private readonly CosmicRouteStepper _routeStepper = new();
    private readonly SimpleButton _btnSaveDraft = new();
    private readonly SimpleButton _btnEditSelected = new();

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
        AtlasTheme.ThemeChanged += () =>
        {
            BackColor = AtlasTheme.SurfaceBg;
            _routeStepper.Invalidate();
        };
        BackColor = AtlasTheme.SurfaceBg;
    }

    private void InitializeLayout()
    {
        Dock = DockStyle.Fill;
        Padding = new Padding(14);

        // Top Generator Panel (responsive 2-row FlowLayout — zero clipping at any DPI!)
        var genPanel = new GroupControl
        {
            Text = "Keşif Rotası Üret veya Özel Rota Oluştur (Strategy + Builder)",
            Dock = DockStyle.Top,
            Height = 112,
            Padding = new Padding(8, 6, 8, 6)
        };

        var genRow1 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, WrapContents = false, BackColor = Color.Transparent };
        var lblStrat = new LabelControl { Text = "Strateji:", Margin = new Padding(2, 7, 4, 0) };
        _cmbStrategy.Size = new Size(195, 26);
        _cmbStrategy.Margin = new Padding(0, 2, 10, 0);
        _cmbStrategy.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        var lblDom = new LabelControl { Text = "Alan:", Margin = new Padding(0, 7, 4, 0) };
        _cmbDomain.Size = new Size(145, 26);
        _cmbDomain.Margin = new Padding(0, 2, 10, 0);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Tüm Alanlar", "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 0;

        var lblDiff = new LabelControl { Text = "Zorluk:", Margin = new Padding(0, 7, 4, 0) };
        _cmbDifficulty.Size = new Size(105, 26);
        _cmbDifficulty.Margin = new Padding(0, 2, 10, 0);
        _cmbDifficulty.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDifficulty.Properties.Items.AddRange(new object[] { "Tümü", "Başlangıç", "Orta", "İleri" });
        _cmbDifficulty.SelectedIndex = 0;

        var lblSteps = new LabelControl { Text = "Adım:", Margin = new Padding(0, 7, 4, 0) };
        _spnSteps.Size = new Size(58, 26);
        _spnSteps.Margin = new Padding(0, 2, 0, 0);
        _spnSteps.Properties.MinValue = 2;
        _spnSteps.Properties.MaxValue = 10;
        _spnSteps.Properties.IsFloatValue = false;
        _spnSteps.Value = 5;

        genRow1.Controls.AddRange(new Control[] { lblStrat, _cmbStrategy, lblDom, _cmbDomain, lblDiff, _cmbDifficulty, lblSteps, _spnSteps });

        var genRow2 = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 36, WrapContents = false, BackColor = Color.Transparent };
        _txtCustomTitle.Size = new Size(320, 26);
        _txtCustomTitle.Margin = new Padding(2, 3, 8, 0);
        _txtCustomTitle.Properties.NullValuePrompt = "İsteğe bağlı özel rota başlığı...";

        var btnGenerate = new SimpleButton { Text = "Taslak Üret", Size = new Size(105, 27), Margin = new Padding(0, 2, 6, 0) };
        btnGenerate.Appearance.BackColor = Color.FromArgb(13, 122, 122);
        btnGenerate.Appearance.ForeColor = Color.White;
        btnGenerate.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnGenerate.Appearance.Options.UseBackColor = true;
        btnGenerate.Appearance.Options.UseForeColor = true;
        btnGenerate.Click += async (_, _) => await GenerateDraftAsync();

        _btnSaveDraft.Text = "Taslağı Kaydet";
        _btnSaveDraft.Size = new Size(112, 27);
        _btnSaveDraft.Margin = new Padding(0, 2, 6, 0);
        _btnSaveDraft.Enabled = false;
        _btnSaveDraft.Appearance.BackColor = Color.FromArgb(15, 30, 54);
        _btnSaveDraft.Appearance.ForeColor = Color.White;
        _btnSaveDraft.Appearance.Options.UseBackColor = true;
        _btnSaveDraft.Appearance.Options.UseForeColor = true;
        _btnSaveDraft.Click += async (_, _) => await SaveCurrentDraftAsync();

        var btnCreateCustom = new SimpleButton { Text = "+ Özel Rota", Size = new Size(112, 27), Margin = new Padding(0, 2, 6, 0) };
        btnCreateCustom.Appearance.BackColor = Color.FromArgb(4, 120, 87);
        btnCreateCustom.Appearance.ForeColor = Color.White;
        btnCreateCustom.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnCreateCustom.Appearance.Options.UseBackColor = true;
        btnCreateCustom.Appearance.Options.UseForeColor = true;
        btnCreateCustom.Click += async (_, _) => await CreateOrEditCustomPathAsync(null);

        _btnEditSelected.Text = "✎ Düzenle";
        _btnEditSelected.Size = new Size(98, 27);
        _btnEditSelected.Margin = new Padding(0, 2, 0, 0);
        _btnEditSelected.Enabled = false;
        _btnEditSelected.Click += async (_, _) =>
        {
            if (_currentDetail is not null && !_isUnsavedDraft)
                await CreateOrEditCustomPathAsync(_currentDetail);
        };

        genRow2.Controls.AddRange(new Control[] { _txtCustomTitle, btnGenerate, _btnSaveDraft, btnCreateCustom, _btnEditSelected });

        genPanel.Controls.Add(genRow2);
        genPanel.Controls.Add(genRow1);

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

        // Right panel: Path Details + Interactive Cosmic Route Stepper + Steps
        var grpSteps = new GroupControl { Text = "Rota Adımları ve Görsel İlerleme", Dock = DockStyle.Fill };
        var stepsHeader = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 122,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(8, 6, 8, 4)
        };
        stepsHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        stepsHeader.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        stepsHeader.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        _lblActivePathTitle.Dock = DockStyle.Top;
        _lblActivePathTitle.Appearance.Font = AtlasTheme.SectionFont;
        _lblActivePathTitle.Text = "Bir rota seçin veya yukarıdan yeni rota üretin";

        _lblActivePathDesc.Dock = DockStyle.Top;
        _lblActivePathDesc.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblActivePathDesc.Padding = new Padding(0, 2, 0, 4);
        _lblActivePathDesc.Appearance.Font = AtlasTheme.CaptionFont;
        _lblActivePathDesc.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblActivePathDesc.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        _routeStepper.Dock = DockStyle.Fill;
        _routeStepper.StepClicked += idx =>
        {
            if (idx >= 0 && idx < _stepsView.RowCount)
                _stepsView.FocusedRowHandle = idx;
        };

        stepsHeader.Controls.Add(_lblActivePathTitle, 0, 0);
        stepsHeader.Controls.Add(_lblActivePathDesc, 0, 1);
        stepsHeader.Controls.Add(_routeStepper, 0, 2);

        var stepButtons = new Panel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(6) };

        var btnContinueNext = new SimpleButton { Text = "▶ Sıradaki Adıma Devam Et →", Location = new Point(6, 6), Size = new Size(205, 28) };
        btnContinueNext.Appearance.BackColor = Color.FromArgb(13, 122, 122);
        btnContinueNext.Appearance.ForeColor = Color.White;
        btnContinueNext.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnContinueNext.Appearance.Options.UseBackColor = true;
        btnContinueNext.Appearance.Options.UseForeColor = true;
        btnContinueNext.Click += async (_, _) => await ContinueNextIncompleteStepAsync();

        var btnOpenStep = new SimpleButton { Text = "Seçili Adımı Aç →", Location = new Point(219, 6), Size = new Size(140, 28) };
        btnOpenStep.Appearance.BackColor = Color.FromArgb(67, 56, 202);
        btnOpenStep.Appearance.ForeColor = Color.White;
        btnOpenStep.Appearance.Options.UseBackColor = true;
        btnOpenStep.Appearance.Options.UseForeColor = true;
        btnOpenStep.Click += async (_, _) =>
        {
            if (_stepsView.GetFocusedRow() is StepRow step)
                await _nav.OpenNodeDetailAsync(step.NodeId);
        };

        var btnCompleteStep = new SimpleButton { Text = "✓ Adımı Tamamlandı İşaretle", Location = new Point(367, 6), Size = new Size(195, 28) };
        btnCompleteStep.Appearance.BackColor = Color.FromArgb(4, 120, 87);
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

        stepButtons.Controls.AddRange(new Control[] { btnContinueNext, btnOpenStep, btnCompleteStep });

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
            await LoadSavedPathDetailAsync(pathId.Value);
        else if (rows.Count > 0)
            await LoadSavedPathDetailAsync(rows[0].Id);
    }

    private async Task CreateOrEditCustomPathAsync(PathDetailDto? existing)
    {
        var allNodes = await _explorationService.SearchNodesAsync(new KnowledgeSearchCriteria());
        using var dlg = new PathEditorDialog(allNodes, existing);
        if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.ResultRequest is null)
            return;

        var res = await _managementService.SavePathAsync(dlg.ResultRequest);
        _nav.ShowStatus(res.Message, !res.IsSuccess);
        if (!res.IsSuccess)
        {
            XtraMessageBox.Show(res.Message, "Rota Doğrulama Uyarısı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        await RefreshDataAsync(res.Data);
    }

    private async Task ContinueNextIncompleteStepAsync()
    {
        if (_currentDetail is null || _currentDetail.Steps.Count == 0)
            return;

        var nextStep = _currentDetail.Steps
            .OrderBy(s => s.StepOrder)
            .FirstOrDefault(s => s.ProgressStatus != ProgressStatus.Completed);

        if (nextStep is null)
        {
            XtraMessageBox.Show(
                $"Tebrikler! '{_currentDetail.Title}' rotasındaki tüm adımları tamamladınız.",
                "Rota Tamamlandı",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        await _nav.OpenNodeDetailAsync(nextStep.NodeId);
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
        _btnEditSelected.Enabled = false;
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
        _btnEditSelected.Enabled = true;
        DisplayPathDetail(detail, isDraft: false);
    }

    private void DisplayPathDetail(PathDetailDto detail, bool isDraft)
    {
        _currentDetail = detail;
        var draftBadge = isDraft ? " [KAYDEDİLMEMİŞ TASLAK]" : $" [{detail.StatusName}]";
        _lblActivePathTitle.Text = $"{detail.Title}{draftBadge}";
        _lblActivePathDesc.Text = $"{detail.Description}  •  Strateji: {detail.StrategyName}  •  Tahmini Süre: {detail.EstimatedMinutes} dk";

        var completedCount = detail.Steps.Count(s => s.ProgressStatus == ProgressStatus.Completed);
        var pct = detail.Steps.Count == 0 ? 0 : (int)Math.Round(completedCount * 100.0 / detail.Steps.Count);
        _lblActivePathDesc.Text = $"{detail.Description}  •  Strateji: {detail.StrategyName}  •  {completedCount}/{detail.Steps.Count} tamamlandı (%{pct})  •  ~{detail.EstimatedMinutes} dk";

        _routeStepper.SetSteps(detail.Steps
            .OrderBy(s => s.StepOrder)
            .Select(s => new CosmicRouteStepper.StepVisual(
                s.NodeId,
                s.StepOrder,
                s.NodeTitle,
                s.ProgressStatus == ProgressStatus.Completed,
                s.ProgressStatus == ProgressStatus.InProgress))
            .ToList());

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
            await RefreshDataAsync();
        else
            await RefreshDataAsync(_currentDetail.Id);
    }

    private sealed record PathRow(Guid Id, string Başlık, string Alan, string Strateji, string İlerleme, string Süre, string Durum);
    private sealed record StepRow(Guid NodeId, int Sıra, string Tür, string Düğüm, string Durum, string Öncelik, string RehberNotu);
}
