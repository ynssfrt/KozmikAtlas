using DevExpress.XtraEditors;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Dialogs;

public sealed class AiSettingsDialog : XtraForm
{
    private readonly IUserSettingsStore _settingsStore;

    private readonly TextEdit _txtApiKey = new();
    private readonly CheckEdit _chkShowKey = new();
    private readonly ComboBoxEdit _cmbModel = new();
    private readonly SpinEdit _spnTimeout = new();
    private readonly LabelControl _lblPath = new();

    public AiSettingsDialog(IUserSettingsStore settingsStore)
    {
        _settingsStore = settingsStore;
        InitializeLayout();
        Load += async (_, _) => await LoadCurrentAsync();
    }

    private void InitializeLayout()
    {
        Text = "Google Gemini API Ayarları";
        Size = new Size(560, 360);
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
            Size = new Size(510, 54)
        };
        lblInfo.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        lblInfo.Appearance.ForeColor = AtlasTheme.TextMuted;

        var lblKey = new LabelControl { Text = "Gemini API Anahtarı:", Location = new Point(16, 82) };
        lblKey.Appearance.Font = AtlasTheme.BoldBodyFont;

        _txtApiKey.Location = new Point(165, 78);
        _txtApiKey.Size = new Size(360, 26);
        _txtApiKey.Properties.UseSystemPasswordChar = true;
        _txtApiKey.Properties.NullValuePrompt = "AIza... (boş bırakılırsa AI çevrimdışı modda kalır)";

        _chkShowKey.Text = "Anahtarı göster";
        _chkShowKey.Location = new Point(165, 110);
        _chkShowKey.CheckedChanged += (_, _) => _txtApiKey.Properties.UseSystemPasswordChar = !_chkShowKey.Checked;

        var lblModel = new LabelControl { Text = "Gemini Modeli:", Location = new Point(16, 146) };
        lblModel.Appearance.Font = AtlasTheme.BoldBodyFont;

        _cmbModel.Location = new Point(165, 142);
        _cmbModel.Size = new Size(260, 26);
        _cmbModel.Properties.Items.AddRange(new object[]
        {
            "gemini-2.5-flash",
            "gemini-2.5-pro",
            "gemini-2.0-flash"
        });

        var lblTimeout = new LabelControl { Text = "Zaman Aşımı (sn):", Location = new Point(16, 184) };
        lblTimeout.Appearance.Font = AtlasTheme.BoldBodyFont;

        _spnTimeout.Location = new Point(165, 180);
        _spnTimeout.Size = new Size(90, 26);
        _spnTimeout.Properties.MinValue = 5;
        _spnTimeout.Properties.MaxValue = 120;
        _spnTimeout.Properties.IsFloatValue = false;
        _spnTimeout.Value = 30;

        _lblPath.Location = new Point(16, 224);
        _lblPath.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _lblPath.Size = new Size(510, 36);
        _lblPath.Appearance.Font = AtlasTheme.CaptionFont;
        _lblPath.Appearance.ForeColor = AtlasTheme.TextMuted;
        _lblPath.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;
        _lblPath.Text = $"Ayar dosyası: {_settingsStore.GetSettingsFilePath()}";

        var btnClearKey = new SimpleButton { Text = "Anahtarı Temizle", Location = new Point(16, 274), Size = new Size(130, 30) };
        btnClearKey.Click += (_, _) => _txtApiKey.Text = string.Empty;

        var btnSave = new SimpleButton { Text = "Kaydet", Location = new Point(342, 274), Size = new Size(90, 30) };
        btnSave.Appearance.BackColor = AtlasTheme.NavyPrimary;
        btnSave.Appearance.ForeColor = Color.White;
        btnSave.Appearance.Options.UseBackColor = true;
        btnSave.Appearance.Options.UseForeColor = true;
        btnSave.Click += async (_, _) =>
        {
            var dto = new AiSettingsDto(
                "Google Gemini",
                string.IsNullOrWhiteSpace(_cmbModel.Text) ? "gemini-2.5-flash" : _cmbModel.Text.Trim(),
                _txtApiKey.Text.Trim(),
                Convert.ToInt32(_spnTimeout.Value));

            await _settingsStore.SaveAiSettingsAsync(dto);
            DialogResult = DialogResult.OK;
            Close();
        };

        var btnCancel = new SimpleButton { Text = "Vazgeç", Location = new Point(440, 274), Size = new Size(85, 30) };
        btnCancel.Click += (_, _) =>
        {
            DialogResult = DialogResult.Cancel;
            Close();
        };

        Controls.AddRange(new Control[]
        {
            lblInfo, lblKey, _txtApiKey, _chkShowKey, lblModel, _cmbModel,
            lblTimeout, _spnTimeout, _lblPath, btnClearKey, btnSave, btnCancel
        });
    }

    private async Task LoadCurrentAsync()
    {
        var s = await _settingsStore.LoadAiSettingsAsync();
        _txtApiKey.Text = s.ApiKey;
        _cmbModel.Text = s.ModelName;
        _spnTimeout.Value = s.TimeoutSeconds;
    }
}
