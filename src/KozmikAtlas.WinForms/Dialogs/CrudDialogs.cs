using DevExpress.XtraEditors;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Dialogs;

public sealed class NodeEditorDialog : XtraForm
{
    private readonly Guid? _editingId;

    private readonly ComboBoxEdit _cmbType = new();
    private readonly ComboBoxEdit _cmbDomain = new();
    private readonly ComboBoxEdit _cmbDifficulty = new();
    private readonly TextEdit _txtTitle = new();
    private readonly TextEdit _txtTags = new();
    private readonly MemoEdit _txtSummary = new();

    // Dynamic subtype controls
    private readonly LabelControl _lblField1 = new();
    private readonly MemoEdit _txtField1 = new();
    private readonly LabelControl _lblField2 = new();
    private readonly MemoEdit _txtField2 = new();
    private readonly LabelControl _lblField3 = new();
    private readonly MemoEdit _txtField3 = new();
    private readonly LabelControl _lblField4 = new();
    private readonly MemoEdit _txtField4 = new();
    private readonly ComboBoxEdit _cmbStrength = new();

    public SaveNodeRequest? ResultRequest { get; private set; }

    public NodeEditorDialog(NodeDetailDto? existing = null)
    {
        _editingId = existing?.Id;
        InitializeLayout();
        if (existing is not null)
            PopulateExisting(existing);
        else
            UpdateDynamicFields();
    }

    private void InitializeLayout()
    {
        Text = _editingId.HasValue ? "Bilgi Düğümünü Düzenle" : "Yeni Bilgi Düğümü Ekle";
        Size = new Size(700, 680);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(14);

        var y = 14;
        AddLabel("Düğüm Türü:", 16, y + 4);
        _cmbType.Location = new Point(150, y);
        _cmbType.Size = new Size(160, 26);
        _cmbType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbType.Properties.Items.AddRange(new object[] { "Soru", "Kavram", "Hipotez", "Kanıt" });
        _cmbType.SelectedIndex = 0;
        _cmbType.Enabled = !_editingId.HasValue; // TPH discriminator is immutable after creation
        _cmbType.SelectedIndexChanged += (_, _) => UpdateDynamicFields();

        AddLabel("Alan:", 326, y + 4);
        _cmbDomain.Location = new Point(368, y);
        _cmbDomain.Size = new Size(145, 26);
        _cmbDomain.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDomain.Properties.Items.AddRange(new object[] { "Evren", "Yaşam", "Bilinç", "İnsanlığın Geleceği" });
        _cmbDomain.SelectedIndex = 0;

        AddLabel("Zorluk:", 520, y + 4);
        _cmbDifficulty.Location = new Point(568, y);
        _cmbDifficulty.Size = new Size(100, 26);
        _cmbDifficulty.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbDifficulty.Properties.Items.AddRange(new object[] { "Başlangıç", "Orta", "İleri" });
        _cmbDifficulty.SelectedIndex = 0;

        y += 38;
        AddLabel("Başlık *:", 16, y + 4);
        _txtTitle.Location = new Point(150, y);
        _txtTitle.Size = new Size(518, 26);

        y += 36;
        AddLabel("Etiketler:", 16, y + 4);
        _txtTags.Location = new Point(150, y);
        _txtTags.Size = new Size(518, 26);
        _txtTags.Properties.NullValuePrompt = "Virgülle ayırın (örn. kozmos, büyük patlama)";

        y += 36;
        AddLabel("Genel Özet *:", 16, y + 4);
        _txtSummary.Location = new Point(150, y);
        _txtSummary.Size = new Size(518, 66);

        y += 78;
        _lblField1.Location = new Point(16, y + 4);
        _lblField1.Appearance.Font = AtlasTheme.BoldBodyFont;
        _txtField1.Location = new Point(150, y);
        _txtField1.Size = new Size(518, 64);

        y += 74;
        _lblField2.Location = new Point(16, y + 4);
        _lblField2.Appearance.Font = AtlasTheme.BoldBodyFont;
        _txtField2.Location = new Point(150, y);
        _txtField2.Size = new Size(518, 64);
        _cmbStrength.Location = new Point(150, y);
        _cmbStrength.Size = new Size(210, 26);
        _cmbStrength.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbStrength.Properties.Items.AddRange(new object[] { "Zayıf / Dolaylı", "Orta / Destekleyici", "Güçlü / Tekrarlanabilir" });
        _cmbStrength.SelectedIndex = 1;
        _cmbStrength.Visible = false;

        y += 74;
        _lblField3.Location = new Point(16, y + 4);
        _lblField3.Appearance.Font = AtlasTheme.BoldBodyFont;
        _txtField3.Location = new Point(150, y);
        _txtField3.Size = new Size(518, 64);

        y += 74;
        _lblField4.Location = new Point(16, y + 4);
        _lblField4.Appearance.Font = AtlasTheme.BoldBodyFont;
        _txtField4.Location = new Point(150, y);
        _txtField4.Size = new Size(518, 64);

        var btnSave = new SimpleButton { Text = "Kaydet", Location = new Point(478, 594), Size = new Size(92, 32) };
        btnSave.Appearance.BackColor = AtlasTheme.NavyPrimary;
        btnSave.Appearance.ForeColor = Color.White;
        btnSave.Appearance.Options.UseBackColor = true;
        btnSave.Appearance.Options.UseForeColor = true;
        btnSave.Click += (_, _) => Commit();

        var btnCancel = new SimpleButton { Text = "Vazgeç", Location = new Point(578, 594), Size = new Size(90, 32) };
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[]
        {
            _cmbType, _cmbDomain, _cmbDifficulty, _txtTitle, _txtTags, _txtSummary,
            _lblField1, _txtField1, _lblField2, _txtField2, _cmbStrength,
            _lblField3, _txtField3, _lblField4, _txtField4, btnSave, btnCancel
        });
    }

    private void AddLabel(string text, int x, int y)
    {
        var lbl = new LabelControl { Text = text, Location = new Point(x, y) };
        lbl.Appearance.Font = AtlasTheme.BoldBodyFont;
        Controls.Add(lbl);
    }

    private void UpdateDynamicFields()
    {
        var t = _cmbType.Text;
        _cmbStrength.Visible = false;
        _txtField2.Visible = true;
        _lblField3.Visible = true;
        _txtField3.Visible = true;
        _lblField4.Visible = false;
        _txtField4.Visible = false;

        switch (t)
        {
            case "Soru":
                _lblField1.Text = "Soru Metni *:";
                _lblField2.Text = "Öğrenme Hedefi *:";
                _lblField3.Text = "Neyi Biliyoruz?:";
                _lblField4.Text = "Neyi Bilmiyoruz?:";
                _lblField4.Visible = true;
                _txtField4.Visible = true;
                break;
            case "Kavram":
                _lblField1.Text = "Kavram Tanımı *:";
                _lblField2.Text = "Temel Çıkarım:";
                _lblField3.Visible = false;
                _txtField3.Visible = false;
                break;
            case "Hipotez":
                _lblField1.Text = "Hipotez İddiası *:";
                _lblField2.Text = "Belirsizlik Notu *:";
                _lblField3.Text = "Sınanabilirlik:";
                break;
            case "Kanıt":
                _lblField1.Text = "Kanıt Açıklaması *:";
                _lblField2.Text = "Kanıt Gücü *:";
                _txtField2.Visible = false;
                _cmbStrength.Visible = true;
                _lblField3.Text = "Yöntem Notu:";
                break;
        }
    }

    private void PopulateExisting(NodeDetailDto d)
    {
        _cmbType.Text = d.NodeTypeName;
        UpdateDynamicFields();

        _cmbDomain.SelectedIndex = (int)d.Domain - 1;
        _cmbDifficulty.SelectedIndex = (int)d.Difficulty - 1;
        _txtTitle.Text = d.Title;
        _txtTags.Text = d.Tags;
        _txtSummary.Text = d.Summary;

        switch (d.NodeTypeName)
        {
            case "Soru":
                _txtField1.Text = d.QuestionText ?? string.Empty;
                _txtField2.Text = d.LearningObjective ?? string.Empty;
                _txtField3.Text = d.WhatWeKnow ?? string.Empty;
                _txtField4.Text = d.WhatWeDoNotKnow ?? string.Empty;
                break;
            case "Kavram":
                _txtField1.Text = d.Definition ?? string.Empty;
                _txtField2.Text = d.KeyTakeaway ?? string.Empty;
                break;
            case "Hipotez":
                _txtField1.Text = d.Claim ?? string.Empty;
                _txtField2.Text = d.UncertaintyNote ?? string.Empty;
                _txtField3.Text = d.FalsifiabilityNote ?? string.Empty;
                break;
            case "Kanıt":
                _txtField1.Text = d.EvidenceDescription ?? string.Empty;
                _cmbStrength.SelectedIndex = d.EvidenceStrength.HasValue ? (int)d.EvidenceStrength.Value - 1 : 1;
                _txtField3.Text = d.MethodologyNote ?? string.Empty;
                break;
        }
    }

    private void Commit()
    {
        var domain = (DomainKind)(_cmbDomain.SelectedIndex + 1);
        var diff = (DifficultyLevel)(_cmbDifficulty.SelectedIndex + 1);
        var type = _cmbType.Text;

        ResultRequest = type switch
        {
            "Soru" => new SaveNodeRequest(
                _editingId, type, _txtTitle.Text, _txtSummary.Text, domain, diff, _txtTags.Text,
                QuestionText: _txtField1.Text,
                LearningObjective: _txtField2.Text,
                WhatWeKnow: _txtField3.Text,
                WhatWeDoNotKnow: _txtField4.Text),

            "Kavram" => new SaveNodeRequest(
                _editingId, type, _txtTitle.Text, _txtSummary.Text, domain, diff, _txtTags.Text,
                Definition: _txtField1.Text,
                KeyTakeaway: _txtField2.Text),

            "Hipotez" => new SaveNodeRequest(
                _editingId, type, _txtTitle.Text, _txtSummary.Text, domain, diff, _txtTags.Text,
                Claim: _txtField1.Text,
                UncertaintyNote: _txtField2.Text,
                FalsifiabilityNote: _txtField3.Text),

            _ => new SaveNodeRequest(
                _editingId, type, _txtTitle.Text, _txtSummary.Text, domain, diff, _txtTags.Text,
                EvidenceDescription: _txtField1.Text,
                EvidenceStrength: (EvidenceStrength)(_cmbStrength.SelectedIndex + 1),
                MethodologyNote: _txtField3.Text)
        };

        DialogResult = DialogResult.OK;
        Close();
    }
}

public sealed class SourceEditorDialog : XtraForm
{
    private readonly Guid? _editingId;

    private readonly TextEdit _txtTitle = new();
    private readonly TextEdit _txtAuthor = new();
    private readonly TextEdit _txtPublisher = new();
    private readonly TextEdit _txtUrl = new();
    private readonly DateEdit _dtAccessed = new();
    private readonly MemoEdit _txtReliability = new();

    public SaveSourceRequest? ResultRequest { get; private set; }

    public SourceEditorDialog(SourceDto? existing = null)
    {
        _editingId = existing?.Id;
        InitializeLayout();
        if (existing is not null)
        {
            _txtTitle.Text = existing.Title;
            _txtAuthor.Text = existing.AuthorOrOrganization;
            _txtPublisher.Text = existing.Publisher;
            _txtUrl.Text = existing.Url;
            _dtAccessed.DateTime = existing.AccessedAt.ToLocalTime();
            _txtReliability.Text = existing.ReliabilityNote;
        }
        else
        {
            _dtAccessed.DateTime = DateTime.Now;
        }
    }

    private void InitializeLayout()
    {
        Text = _editingId.HasValue ? "Kaynağı Düzenle" : "Yeni Bilimsel Kaynak Ekle";
        Size = new Size(580, 390);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var y = 18;
        AddField("Başlık *:", _txtTitle, ref y);
        AddField("Yazar / Kurum *:", _txtAuthor, ref y);
        AddField("Yayıncı / Dergi:", _txtPublisher, ref y);
        AddField("URL (https://...) *:", _txtUrl, ref y);

        var lblDate = new LabelControl { Text = "Erişim Tarihi:", Location = new Point(16, y + 4) };
        lblDate.Appearance.Font = AtlasTheme.BoldBodyFont;
        _dtAccessed.Location = new Point(155, y);
        _dtAccessed.Size = new Size(180, 26);
        Controls.AddRange(new Control[] { lblDate, _dtAccessed });
        y += 38;

        var lblRel = new LabelControl { Text = "Güvenilirlik Notu:", Location = new Point(16, y + 4) };
        lblRel.Appearance.Font = AtlasTheme.BoldBodyFont;
        _txtReliability.Location = new Point(155, y);
        _txtReliability.Size = new Size(390, 74);
        Controls.AddRange(new Control[] { lblRel, _txtReliability });

        var btnSave = new SimpleButton { Text = "Kaydet", Location = new Point(358, 304), Size = new Size(90, 30) };
        btnSave.Appearance.BackColor = AtlasTheme.NavyPrimary;
        btnSave.Appearance.ForeColor = Color.White;
        btnSave.Appearance.Options.UseBackColor = true;
        btnSave.Appearance.Options.UseForeColor = true;
        btnSave.Click += (_, _) =>
        {
            ResultRequest = new SaveSourceRequest(
                _editingId,
                _txtTitle.Text,
                _txtAuthor.Text,
                _txtPublisher.Text,
                _txtUrl.Text,
                _dtAccessed.DateTime.ToUniversalTime(),
                _txtReliability.Text);
            DialogResult = DialogResult.OK;
            Close();
        };

        var btnCancel = new SimpleButton { Text = "Vazgeç", Location = new Point(455, 304), Size = new Size(90, 30) };
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[] { btnSave, btnCancel });
    }

    private void AddField(string label, TextEdit edit, ref int y)
    {
        var lbl = new LabelControl { Text = label, Location = new Point(16, y + 4) };
        lbl.Appearance.Font = AtlasTheme.BoldBodyFont;
        edit.Location = new Point(155, y);
        edit.Size = new Size(390, 26);
        Controls.AddRange(new Control[] { lbl, edit });
        y += 38;
    }
}

public sealed class RelationEditorDialog : XtraForm
{
    private readonly LookUpEdit _lkpSource = new();
    private readonly LookUpEdit _lkpTarget = new();
    private readonly ComboBoxEdit _cmbRelationType = new();
    private readonly TextEdit _txtLabel = new();

    public SaveRelationRequest? ResultRequest { get; private set; }

    public RelationEditorDialog(IReadOnlyList<NodeSummaryDto> nodes)
    {
        Text = "Yeni Bilgi İlişkisi Ekle";
        Size = new Size(560, 280);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;

        var items = nodes.Select(n => new { n.Id, Display = $"[{n.NodeTypeName}] {n.Title}" }).ToList();

        var lblSrc = new LabelControl { Text = "Kaynak Düğüm:", Location = new Point(16, 22) };
        lblSrc.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lkpSource.Location = new Point(140, 18);
        _lkpSource.Size = new Size(385, 26);
        _lkpSource.Properties.DataSource = items;
        _lkpSource.Properties.DisplayMember = "Display";
        _lkpSource.Properties.ValueMember = "Id";
        _lkpSource.Properties.ShowHeader = false;

        var lblRel = new LabelControl { Text = "İlişki Türü:", Location = new Point(16, 62) };
        lblRel.Appearance.Font = AtlasTheme.BoldBodyFont;
        _cmbRelationType.Location = new Point(140, 58);
        _cmbRelationType.Size = new Size(220, 26);
        _cmbRelationType.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;
        _cmbRelationType.Properties.Items.AddRange(new object[]
        {
            "Açıklar", "Destekler", "Sorgular", "Ön Koşuldur", "İlişkilidir", "Alternatiftir"
        });
        _cmbRelationType.SelectedIndex = 0;

        var lblDst = new LabelControl { Text = "Hedef Düğüm:", Location = new Point(16, 102) };
        lblDst.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lkpTarget.Location = new Point(140, 98);
        _lkpTarget.Size = new Size(385, 26);
        _lkpTarget.Properties.DataSource = items;
        _lkpTarget.Properties.DisplayMember = "Display";
        _lkpTarget.Properties.ValueMember = "Id";
        _lkpTarget.Properties.ShowHeader = false;

        var lblDesc = new LabelControl { Text = "Açıklama Etiketi:", Location = new Point(16, 142) };
        lblDesc.Appearance.Font = AtlasTheme.BoldBodyFont;
        _txtLabel.Location = new Point(140, 138);
        _txtLabel.Size = new Size(385, 26);
        _txtLabel.Properties.NullValuePrompt = "Kısa ilişki açıklaması...";

        var btnSave = new SimpleButton { Text = "İlişkiyi Ekle", Location = new Point(320, 194), Size = new Size(105, 30) };
        btnSave.Appearance.BackColor = AtlasTheme.NavyPrimary;
        btnSave.Appearance.ForeColor = Color.White;
        btnSave.Appearance.Options.UseBackColor = true;
        btnSave.Appearance.Options.UseForeColor = true;
        btnSave.Click += (_, _) =>
        {
            var srcId = _lkpSource.EditValue is Guid sg ? sg : Guid.Empty;
            var dstId = _lkpTarget.EditValue is Guid dg ? dg : Guid.Empty;
            var relType = (RelationType)(_cmbRelationType.SelectedIndex + 1);
            ResultRequest = new SaveRelationRequest(null, srcId, dstId, relType, _txtLabel.Text);
            DialogResult = DialogResult.OK;
            Close();
        };

        var btnCancel = new SimpleButton { Text = "Vazgeç", Location = new Point(435, 194), Size = new Size(90, 30) };
        btnCancel.Click += (_, _) => { DialogResult = DialogResult.Cancel; Close(); };

        Controls.AddRange(new Control[]
        {
            lblSrc, _lkpSource, lblRel, _cmbRelationType, lblDst, _lkpTarget, lblDesc, _txtLabel, btnSave, btnCancel
        });
    }
}
