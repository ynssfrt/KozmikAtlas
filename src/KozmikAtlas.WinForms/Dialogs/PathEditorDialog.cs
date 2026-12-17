using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Dialogs;

public sealed class PathEditorDialog : XtraForm
{
    private readonly Guid? _editingId;
    private readonly IReadOnlyList<NodeSummaryDto> _allNodes;
    private readonly Dictionary<Guid, NodeSummaryDto> _nodesById;

    private readonly TextEdit _txtTitle = new();
    private readonly MemoEdit _txtDescription = new();
    private readonly ComboBoxEdit _cmbDomain = new();
    private readonly ComboBoxEdit _cmbDifficulty = new();
    private readonly SpinEdit _spnMinutes = new();
    private readonly CheckEdit _chkPublish = new();

    private readonly LookUpEdit _lkpAvailableNode = new();
    private readonly TextEdit _txtStepPrompt = new();
    private readonly CheckEdit _chkStepOptional = new();

    private readonly GridControl _stepsGrid = new();
    private readonly GridView _stepsView = new();

    private readonly List<EditableStep> _steps = new();

    public SavePathRequest? ResultRequest { get; private set; }

    public PathEditorDialog(IReadOnlyList<NodeSummaryDto> allNodes, PathDetailDto? existing = null)
    {
        _allNodes = allNodes;
        _nodesById = allNodes.ToDictionary(n => n.Id);
        _editingId = existing?.Id;

        InitializeLayout();
        if (existing is not null)
            PopulateExisting(existing);
    }

    private void InitializeLayout()
    {
        Text = _editingId.HasValue ? "Keşif Rotasını Düzenle" : "Yeni Özel Keşif Rotası Oluştur";
        Size = new Size(920, 670);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(14);

        // Top Metadata Group
        var grpInfo = new GroupControl
        {
            Text = "Rota Bilgileri",
            Location = new Point(14, 12),
            Size = new Size(876, 152)
        };

        AddLabel(grpInfo, "Rota Başlığı *:", 14, 34);
        _txtTitle.Location = new Point(120, 30);
        _txtTitle.Size = new Size(410, 26);

        AddLabel(grpInfo, "Alan:", 545, 34);
        _cmbDomain.Location = new Point(588, 30);
        _cmbDomain.Size = new Size(140, 26);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Karma / Tümü", "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 0;

        AddLabel(grpInfo, "Zorluk:", 738, 34);
        _cmbDifficulty.Location = new Point(786, 30);
        _cmbDifficulty.Size = new Size(76, 26);
        _cmbDifficulty.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDifficulty.Properties.Items.AddRange(new object[] { "Başlangıç", "Orta", "İleri" });
        _cmbDifficulty.SelectedIndex = 0;

        AddLabel(grpInfo, "Açıklama *:", 14, 68);
        _txtDescription.Location = new Point(120, 66);
        _txtDescription.Size = new Size(510, 68);

        AddLabel(grpInfo, "Süre (dk):", 646, 70);
        _spnMinutes.Location = new Point(718, 66);
        _spnMinutes.Size = new Size(76, 26);
        _spnMinutes.Properties.MinValue = 5;
        _spnMinutes.Properties.MaxValue = 300;
        _spnMinutes.Properties.IsFloatValue = false;
        _spnMinutes.Value = 30;

        _chkPublish.Text = "Kaydederken hemen yayınla";
        _chkPublish.Checked = true;
        _chkPublish.Location = new Point(646, 106);
        _chkPublish.Size = new Size(210, 22);

        grpInfo.Controls.AddRange(new Control[]
        {
            _txtTitle, _cmbDomain, _cmbDifficulty, _txtDescription, _spnMinutes, _chkPublish
        });

        // Middle: Add Step Panel
        var grpAdd = new GroupControl
        {
            Text = "Adım Ekle (Sıralı Keşif Adımları)",
            Location = new Point(14, 172),
            Size = new Size(876, 102)
        };

        AddLabel(grpAdd, "Bilgi Düğümü:", 14, 34);
        _lkpAvailableNode.Location = new Point(116, 30);
        _lkpAvailableNode.Size = new Size(440, 26);
        _lkpAvailableNode.Properties.DataSource = _allNodes
            .Select(n => new NodePickItem(n.Id, $"[{n.NodeTypeName}] [{n.DomainName}] {n.Title}"))
            .ToList();
        _lkpAvailableNode.Properties.DisplayMember = "Display";
        _lkpAvailableNode.Properties.ValueMember = "Id";
        _lkpAvailableNode.Properties.ShowHeader = false;
        _lkpAvailableNode.Properties.NullText = "Eklenecek düğümü seçin...";

        _chkStepOptional.Text = "İsteğe bağlı adım";
        _chkStepOptional.Location = new Point(570, 32);
        _chkStepOptional.Size = new Size(135, 22);

        var btnAddStep = new SimpleButton { Text = "+ Adımı Ekle", Location = new Point(724, 29), Size = new Size(136, 28) };
        btnAddStep.Appearance.BackColor = Color.FromArgb(4, 120, 87);
        btnAddStep.Appearance.ForeColor = Color.White;
        btnAddStep.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnAddStep.Appearance.Options.UseBackColor = true;
        btnAddStep.Appearance.Options.UseForeColor = true;
        btnAddStep.Click += (_, _) => AddSelectedStep();

        AddLabel(grpAdd, "Rehber Notu:", 14, 68);
        _txtStepPrompt.Location = new Point(116, 64);
        _txtStepPrompt.Size = new Size(744, 26);
        _txtStepPrompt.Properties.NullValuePrompt = "Bu adımda gezginin dikkat etmesi gereken kısa rehber notu...";

        grpAdd.Controls.AddRange(new Control[] { _lkpAvailableNode, _chkStepOptional, btnAddStep, _txtStepPrompt });

        // Bottom: Ordered Steps Grid + Reorder Buttons
        var grpSteps = new GroupControl
        {
            Text = "Rota Adım Sırası",
            Location = new Point(14, 282),
            Size = new Size(876, 292)
        };

        var stepToolbar = new Panel { Dock = DockStyle.Top, Height = 38 };
        var btnUp = new SimpleButton { Text = "▲ Yukarı Taşı", Location = new Point(8, 5), Size = new Size(110, 26) };
        btnUp.Click += (_, _) => MoveSelectedStep(-1);

        var btnDown = new SimpleButton { Text = "▼ Aşağı Taşı", Location = new Point(124, 5), Size = new Size(110, 26) };
        btnDown.Click += (_, _) => MoveSelectedStep(1);

        var btnRemove = new SimpleButton { Text = "✕ Adımı Çıkar", Location = new Point(242, 5), Size = new Size(115, 26) };
        btnRemove.Appearance.BackColor = Color.FromArgb(185, 28, 28);
        btnRemove.Appearance.ForeColor = Color.White;
        btnRemove.Appearance.Options.UseBackColor = true;
        btnRemove.Appearance.Options.UseForeColor = true;
        btnRemove.Click += (_, _) => RemoveSelectedStep();

        stepToolbar.Controls.AddRange(new Control[] { btnUp, btnDown, btnRemove });

        _stepsGrid.Dock = DockStyle.Fill;
        _stepsGrid.MainView = _stepsView;
        _stepsGrid.ViewCollection.Add(_stepsView);
        _stepsView.OptionsBehavior.Editable = false;
        _stepsView.OptionsView.ShowGroupPanel = false;
        _stepsView.RowHeight = 28;

        grpSteps.Controls.Add(_stepsGrid);
        grpSteps.Controls.Add(stepToolbar);

        // Dialog Buttons
        var btnSave = new SimpleButton { Text = "Rotayı Kaydet", Location = new Point(668, 586), Size = new Size(125, 32) };
        btnSave.Appearance.BackColor = Color.FromArgb(15, 30, 54);
        btnSave.Appearance.ForeColor = Color.White;
        btnSave.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnSave.Appearance.Options.UseBackColor = true;
        btnSave.Appearance.Options.UseForeColor = true;
        btnSave.Click += (_, _) => Commit();

        var btnCancel = new SimpleButton { Text = "Vazgeç", Location = new Point(800, 586), Size = new Size(90, 32) };
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[] { grpInfo, grpAdd, grpSteps, btnSave, btnCancel });
    }

    private static void AddLabel(Control parent, string text, int x, int y)
    {
        var lbl = new LabelControl { Text = text, Location = new Point(x, y) };
        lbl.Appearance.Font = AtlasTheme.BoldBodyFont;
        parent.Controls.Add(lbl);
    }

    private void PopulateExisting(PathDetailDto existing)
    {
        _txtTitle.Text = existing.Title;
        _txtDescription.Text = existing.Description;
        _cmbDomain.SelectedIndex = existing.Domain.HasValue ? (int)existing.Domain.Value : 0;
        _cmbDifficulty.SelectedIndex = (int)existing.Difficulty - 1;
        _spnMinutes.Value = existing.EstimatedMinutes;
        _chkPublish.Checked = existing.Status == PathStatus.Published;

        _steps.Clear();
        foreach (var step in existing.Steps.OrderBy(s => s.StepOrder))
        {
            _steps.Add(new EditableStep(
                step.NodeId,
                step.NodeTypeName,
                step.NodeTitle,
                step.IsOptional,
                step.Prompt));
        }

        BindStepsGrid();
    }

    private void AddSelectedStep()
    {
        if (_lkpAvailableNode.EditValue is not Guid nodeId || !_nodesById.TryGetValue(nodeId, out var node))
        {
            XtraMessageBox.Show("Lütfen eklenecek bir bilgi düğümü seçin.", "Düğüm Seçin",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (_steps.Any(s => s.NodeId == nodeId))
        {
            XtraMessageBox.Show("Bu bilgi düğümü zaten rota adımları arasında bulunuyor.", "Yinelenen Adım",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var prompt = string.IsNullOrWhiteSpace(_txtStepPrompt.Text)
            ? "Bu düğümün ayrıntılarını ve kaynaklarını incele."
            : _txtStepPrompt.Text.Trim();

        _steps.Add(new EditableStep(node.Id, node.NodeTypeName, node.Title, _chkStepOptional.Checked, prompt));
        _txtStepPrompt.Text = string.Empty;
        _chkStepOptional.Checked = false;
        BindStepsGrid(_steps.Count - 1);
    }

    private void MoveSelectedStep(int delta)
    {
        var idx = _stepsView.FocusedRowHandle;
        if (idx < 0 || idx >= _steps.Count)
            return;

        var target = idx + delta;
        if (target < 0 || target >= _steps.Count)
            return;

        (_steps[idx], _steps[target]) = (_steps[target], _steps[idx]);
        BindStepsGrid(target);
    }

    private void RemoveSelectedStep()
    {
        var idx = _stepsView.FocusedRowHandle;
        if (idx < 0 || idx >= _steps.Count)
            return;

        _steps.RemoveAt(idx);
        BindStepsGrid(Math.Min(idx, _steps.Count - 1));
    }

    private void BindStepsGrid(int focusIndex = 0)
    {
        var rows = _steps.Select((s, i) => new StepGridRow(
            i + 1,
            s.NodeTypeName,
            s.NodeTitle,
            s.IsOptional ? "İsteğe bağlı" : "Temel",
            s.Prompt)).ToList();

        _stepsGrid.DataSource = rows;
        _stepsView.PopulateColumns();
        if (_stepsView.Columns["Sıra"] is { } c1) { c1.Width = 48; c1.MaxWidth = 58; }
        if (_stepsView.Columns["Tür"] is { } c2) { c2.Width = 75; c2.MaxWidth = 90; }
        if (_stepsView.Columns["Başlık"] is { } c3) c3.Width = 260;
        if (_stepsView.Columns["Öncelik"] is { } c4) { c4.Width = 88; c4.MaxWidth = 105; }

        if (focusIndex >= 0 && focusIndex < rows.Count)
            _stepsView.FocusedRowHandle = focusIndex;
    }

    private void Commit()
    {
        if (_steps.Count == 0)
        {
            XtraMessageBox.Show("Lütfen rotaya en az bir bilgi düğümü adımı ekleyin.", "Eksik Adım",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        DomainKind? domain = _cmbDomain.SelectedIndex == 0 ? null : (DomainKind)_cmbDomain.SelectedIndex;
        var diff = (DifficultyLevel)(_cmbDifficulty.SelectedIndex + 1);

        ResultRequest = new SavePathRequest(
            _editingId,
            _txtTitle.Text,
            _txtDescription.Text,
            domain,
            diff,
            Convert.ToInt32(_spnMinutes.Value),
            _editingId.HasValue ? "Özelleştirilmiş Rota" : "Özel Rota Düzenleyici (Builder)",
            _chkPublish.Checked,
            _steps.Select(s => new SavePathStepRequest(s.NodeId, s.Prompt, s.IsOptional)).ToList());

        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record NodePickItem(Guid Id, string Display);
    private sealed record EditableStep(Guid NodeId, string NodeTypeName, string NodeTitle, bool IsOptional, string Prompt);
    private sealed record StepGridRow(int Sıra, string Tür, string Başlık, string Öncelik, string RehberNotu);
}
