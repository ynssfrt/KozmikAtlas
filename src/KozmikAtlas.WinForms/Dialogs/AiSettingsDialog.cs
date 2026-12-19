using DevExpress.XtraEditors;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Dialogs;

public sealed class AiSettingsDialog : XtraForm
{
    private readonly IUserSettingsStore _settingsStore;
    private readonly IAiTextGenerator _aiGenerator;

    private readonly TextEdit _txtApiKey = new();
    private readonly CheckEdit _chkShowKey = new();
    private readonly ComboBoxEdit _cmbModel = new();
    private readonly SimpleButton _btnFetchModels = new();
    private readonly SpinEdit _spnTimeout = new();
    private readonly LabelControl _lblTestResult = new();
    private readonly SimpleButton _btnTest = new();
    private readonly LabelControl _lblPath = new();

    private bool _currentIsDarkTheme;

    public AiSettingsDialog(IUserSettingsStore settingsStore, IAiTextGenerator aiGenerator)
    {
        _settingsStore = settingsStore;
        _aiGenerator = aiGenerator;
        InitializeLayout();
        Load += async (_, _) => await LoadCurrentAsync();
    }

    private void InitializeLayout()
    {
        Text = "Google Gemini API Ayarları ve Canlı Bağlantı Testi";
        Size = new Size(585, 420);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(16);

        var lblInfo = new LabelControl
        {
            Text = "API anahtarınız yalnızca bu bilgisayardaki yerel kullanıcı profil klasöründe saklanır; kaynak kod, Git commit'leri veya yayın paketine asla gömülmez. Google Gemini API kullanımı hesabınızın kota/ücretlendirme koşullarına tabidir.",
            Location = new Point(16, 14),
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Size = new Size(535, 54)
        };
        lblInfo.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        lblInfo.Appearance.ForeColor = AtlasTheme.TextMuted;

        var lblKey = new LabelControl { Text = "Gemini API Anahtarı:", Location = new Point(16, 82) };
        lblKey.Appearance.Font = AtlasTheme.BoldBodyFont;

        _txtApiKey.Location = new Point(168, 78);
        _txtApiKey.Size = new Size(382, 26);
        _txtApiKey.Properties.UseSystemPasswordChar = true;
        _txtApiKey.Properties.NullValuePrompt = "AIza... (boş bırakılırsa AI çevrimdışı modda kalır)";

        _chkShowKey.Text = "Anahtarı göster";
        _chkShowKey.Location = new Point(168, 110);
        _chkShowKey.Size = new Size(165, 22);
        _chkShowKey.Properties.AutoWidth = true;
        _chkShowKey.CheckedChanged += (_, _) => _txtApiKey.Properties.UseSystemPasswordChar = !_chkShowKey.Checked;

        var lblModel = new LabelControl { Text = "Gemini Modeli:", Location = new Point(16, 146) };
        lblModel.Appearance.Font = AtlasTheme.BoldBodyFont;

        _cmbModel.Location = new Point(168, 142);
        _cmbModel.Size = new Size(224, 26);
        _cmbModel.Properties.Items.AddRange(GeminiModelCatalog.CuratedModels.Cast<object>().ToArray());

        _btnFetchModels.Text = "↻  Modelleri Getir";
        _btnFetchModels.Location = new Point(400, 141);
        _btnFetchModels.Size = new Size(150, 28);
        _btnFetchModels.ToolTip = "API anahtarınızla Google Gemini'deki en güncel 3 sohbet modelini otomatik listeler";
        _btnFetchModels.Click += async (_, _) => await FetchLiveModelsAsync();

        var lblTimeout = new LabelControl { Text = "Zaman Aşımı (sn):", Location = new Point(16, 184) };
        lblTimeout.Appearance.Font = AtlasTheme.BoldBodyFont;

        _spnTimeout.Location = new Point(168, 180);
        _spnTimeout.Size = new Size(90, 26);
        _spnTimeout.Properties.MinValue = 5;
        _spnTimeout.Properties.MaxValue = 120;
        _spnTimeout.Properties.IsFloatValue = false;
        _spnTimeout.Value = 30;

        _btnTest.Text = "⚡  Bağlantıyı Test Et";
        _btnTest.Location = new Point(274, 179);
        _btnTest.Size = new Size(168, 28);
        _btnTest.Appearance.BackColor = Color.FromArgb(13, 122, 122);
        _btnTest.Appearance.ForeColor = Color.White;
        _btnTest.Appearance.Font = new Font("Segoe UI", 8.75f, FontStyle.Bold);
        _btnTest.Appearance.Options.UseBackColor = true;
        _btnTest.Appearance.Options.UseForeColor = true;
        _btnTest.Click += async (_, _) => await TestConnectionAsync();

        _lblTestResult.Location = new Point(16, 220);
        _lblTestResult.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblTestResult.Size = new Size(535, 44);
        _lblTestResult.Appearance.Font = AtlasTheme.BoldBodyFont;
        _lblTestResult.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblTestResult.Text = string.Empty;

        _lblPath.Location = new Point(16, 274);
        _lblPath.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblPath.Size = new Size(535, 36);
        _lblPath.Appearance.Font = AtlasTheme.CaptionFont;
        _lblPath.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblPath.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblPath.Text = $"Ayar dosyası: {_settingsStore.GetSettingsFilePath()}";

        var btnClearKey = new SimpleButton { Text = "Anahtarı Temizle", Location = new Point(16, 330), Size = new Size(135, 30) };
        btnClearKey.Click += (_, _) =>
        {
            _txtApiKey.Text = string.Empty;
            _lblTestResult.Text = string.Empty;
        };

        var btnSave = new SimpleButton { Text = "Kaydet", Location = new Point(362, 330), Size = new Size(92, 30) };
        btnSave.Appearance.BackColor = Color.FromArgb(15, 30, 54);
        btnSave.Appearance.ForeColor = Color.White;
        btnSave.Appearance.Options.UseBackColor = true;
        btnSave.Appearance.Options.UseForeColor = true;
        btnSave.Click += async (_, _) =>
        {
            var dto = BuildCurrentDto();
            await _settingsStore.SaveAiSettingsAsync(dto);
            DialogResult = DialogResult.OK;
            Close();
        };

        var btnCancel = new SimpleButton { Text = "Vazgeç", Location = new Point(462, 330), Size = new Size(88, 30) };
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        Controls.AddRange(new Control[]
        {
            lblInfo, lblKey, _txtApiKey, _chkShowKey, lblModel, _cmbModel, _btnFetchModels,
            lblTimeout, _spnTimeout, _btnTest, _lblTestResult, _lblPath,
            btnClearKey, btnSave, btnCancel
        });
    }

    private AiSettingsDto BuildCurrentDto() => new(
        "Google Gemini",
        GeminiModelCatalog.NormalizeOrUpgradeModel(_cmbModel.Text),
        _txtApiKey.Text.Trim(),
        Convert.ToInt32(_spnTimeout.Value),
        _currentIsDarkTheme);

    private async Task LoadCurrentAsync()
    {
        var s = await _settingsStore.LoadAiSettingsAsync();
        _txtApiKey.Text = s.ApiKey;
        _cmbModel.Text = s.ModelName;
        _spnTimeout.Value = s.TimeoutSeconds;
        _currentIsDarkTheme = s.IsDarkTheme;
    }

    private async Task FetchLiveModelsAsync()
    {
        _btnFetchModels.Enabled = false;
        _lblTestResult.Appearance.ForeColor = AtlasTheme.QuestionColor;
        _lblTestResult.Text = "⏳ Google Gemini'den güncel model listesi çekiliyor...";

        try
        {
            var res = await _aiGenerator.ListAvailableModelsAsync(_txtApiKey.Text.Trim());
            var previousSelection = _cmbModel.Text.Trim();
            _cmbModel.Properties.Items.Clear();
            _cmbModel.Properties.Items.AddRange(res.Models.Cast<object>().ToArray());

            if (res.IsSuccess && res.Models.Count > 0)
            {
                if (res.Models.Contains(previousSelection, StringComparer.OrdinalIgnoreCase))
                    _cmbModel.Text = previousSelection;
                else
                    _cmbModel.Text = res.Models[0];
            }

            _lblTestResult.Appearance.ForeColor = res.IsSuccess ? AtlasTheme.EvidenceColor : AtlasTheme.HypothesisColor;
            _lblTestResult.Text = res.IsSuccess ? $"✓ {res.Message}" : $"⚠ {res.Message}";
        }
        finally
        {
            _btnFetchModels.Enabled = true;
        }
    }

    private async Task TestConnectionAsync()
    {
        _btnTest.Enabled = false;
        _lblTestResult.Appearance.ForeColor = AtlasTheme.QuestionColor;
        _lblTestResult.Text = "⏳ Google Gemini bağlantısı test ediliyor...";

        try
        {
            var result = await _aiGenerator.TestConnectionAsync(BuildCurrentDto());
            if (result.IsSuccess && !string.IsNullOrWhiteSpace(result.ModelUsed))
            {
                _cmbModel.Text = result.ModelUsed;
                if (!_cmbModel.Properties.Items.Contains(result.ModelUsed))
                    _cmbModel.Properties.Items.Insert(0, result.ModelUsed);
            }

            _lblTestResult.Appearance.ForeColor = result.IsSuccess ? AtlasTheme.EvidenceColor : AtlasTheme.HypothesisColor;
            _lblTestResult.Text = result.IsSuccess ? $"✓ {result.Message}" : $"⚠ {result.Message}";
        }
        finally
        {
            _btnTest.Enabled = true;
        }
    }
}
