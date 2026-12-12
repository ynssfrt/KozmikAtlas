using DevExpress.XtraEditors;
using KozmikAtlas.Application.Facade;
using KozmikAtlas.WinForms.Theme;

namespace KozmikAtlas.WinForms.Dialogs;

public sealed class BackupAndProfileDialog : XtraForm
{
    private readonly IAtlasFacade _atlas;
    private readonly TextEdit _txtProfileName = new();
    private readonly LabelControl _lblStatus = new();

    public bool DatabaseRestored { get; private set; }

    public BackupAndProfileDialog(IAtlasFacade atlas)
    {
        _atlas = atlas;
        InitializeLayout();
        Load += async (_, _) => _txtProfileName.Text = await _atlas.Progress.GetProfileNameAsync();
    }

    private void InitializeLayout()
    {
        Text = "Gezgin Profili, SQLite Yedekleme ve Kısayollar";
        Size = new Size(590, 445);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        Padding = new Padding(14);

        // 1. Profile Group
        var grpProfile = new GroupControl
        {
            Text = "Yerel Gezgin Profili",
            Location = new Point(14, 12),
            Size = new Size(546, 86)
        };
        var lblName = new LabelControl { Text = "Görünen Ad:", Location = new Point(14, 40) };
        lblName.Appearance.Font = AtlasTheme.BoldBodyFont;

        _txtProfileName.Location = new Point(110, 36);
        _txtProfileName.Size = new Size(285, 26);

        var btnSaveProfile = new SimpleButton { Text = "Profili Kaydet", Location = new Point(405, 35), Size = new Size(125, 28) };
        btnSaveProfile.Appearance.BackColor = Color.FromArgb(15, 30, 54);
        btnSaveProfile.Appearance.ForeColor = Color.White;
        btnSaveProfile.Appearance.Options.UseBackColor = true;
        btnSaveProfile.Appearance.Options.UseForeColor = true;
        btnSaveProfile.Click += async (_, _) => await SaveProfileAsync();

        grpProfile.Controls.AddRange(new Control[] { lblName, _txtProfileName, btnSaveProfile });

        // 2. SQLite Backup & Restore Group
        var grpBackup = new GroupControl
        {
            Text = "SQLite Veritabanı Yedekleme ve Geri Yükleme",
            Location = new Point(14, 108),
            Size = new Size(546, 134)
        };

        var lblDbPath = new LabelControl
        {
            Text = $"Etkin Veritabanı: {_atlas.Settings.GetDatabaseFilePath()}",
            Location = new Point(14, 32),
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Size = new Size(518, 34)
        };
        lblDbPath.Appearance.Font = AtlasTheme.CaptionFont;
        lblDbPath.Appearance.ForeColor = AtlasTheme.TextMuted;
        lblDbPath.Appearance.TextOptions.WordWrap = DevExpress.Utils.WordWrap.Wrap;

        var btnBackup = new SimpleButton { Text = "💾 Yedek Al (.db)", Location = new Point(14, 78), Size = new Size(165, 34) };
        btnBackup.Appearance.BackColor = Color.FromArgb(4, 120, 87);
        btnBackup.Appearance.ForeColor = Color.White;
        btnBackup.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnBackup.Appearance.Options.UseBackColor = true;
        btnBackup.Appearance.Options.UseForeColor = true;
        btnBackup.Click += async (_, _) => await BackupAsync();

        var btnRestore = new SimpleButton { Text = "↺ Yedekten Geri Yükle", Location = new Point(190, 78), Size = new Size(180, 34) };
        btnRestore.Appearance.BackColor = Color.FromArgb(180, 83, 9);
        btnRestore.Appearance.ForeColor = Color.White;
        btnRestore.Appearance.Font = AtlasTheme.BoldBodyFont;
        btnRestore.Appearance.Options.UseBackColor = true;
        btnRestore.Appearance.Options.UseForeColor = true;
        btnRestore.Click += async (_, _) => await RestoreAsync();

        grpBackup.Controls.AddRange(new Control[] { lblDbPath, btnBackup, btnRestore });

        // 3. Keyboard Shortcuts Group
        var grpShortcuts = new GroupControl
        {
            Text = "Uygulama İçi Klavye Kısayolları",
            Location = new Point(14, 252),
            Size = new Size(546, 102)
        };

        var lblKeys = new LabelControl
        {
            Location = new Point(14, 30),
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Size = new Size(518, 64),
            Text = "Ctrl + K : Hızlı aramaya odaklan    |    Ctrl + D : Keşif Ana Ekranı\r\n" +
                   "Ctrl + M : 2B Bilgi Haritası         |    Ctrl + T : Koyu / Açık Tema Değiştir\r\n" +
                   "Ctrl + B : Profil ve SQLite Yedekleme    |    F1 : Kısayol Yardımı"
        };
        lblKeys.Appearance.Font = new Font("Segoe UI", 9.25f);
        grpShortcuts.Controls.Add(lblKeys);

        _lblStatus.Location = new Point(14, 366);
        _lblStatus.Size = new Size(430, 26);
        _lblStatus.Appearance.Font = AtlasTheme.BoldBodyFont;

        var btnClose = new SimpleButton { Text = "Kapat", Location = new Point(468, 362), Size = new Size(92, 30) };
        btnClose.Click += (_, _) => Close();

        Controls.AddRange(new Control[] { grpProfile, grpBackup, grpShortcuts, _lblStatus, btnClose });
    }

    private async Task SaveProfileAsync()
    {
        var res = await _atlas.Progress.UpdateProfileNameAsync(_txtProfileName.Text);
        _lblStatus.Appearance.ForeColor = res.IsSuccess ? AtlasTheme.EvidenceColor : AtlasTheme.ChallengeColor;
        _lblStatus.Text = res.Message;
    }

    private async Task BackupAsync()
    {
        using var sfd = new SaveFileDialog
        {
            Title = "Kozmik Atlas SQLite Yedeğini Kaydet",
            Filter = "SQLite Veritabanı Yedeği (*.db)|*.db",
            FileName = $"KozmikAtlas_Yedek_{DateTime.Now:yyyyMMdd_HHmm}.db"
        };

        if (sfd.ShowDialog(this) != DialogResult.OK)
            return;

        var res = await _atlas.Backup.BackupToFileAsync(sfd.FileName);
        _lblStatus.Appearance.ForeColor = res.IsSuccess ? AtlasTheme.EvidenceColor : AtlasTheme.ChallengeColor;
        _lblStatus.Text = res.IsSuccess ? "✓ Veritabanı başarıyla yedeklendi." : res.Message;

        XtraMessageBox.Show(res.Message, res.IsSuccess ? "Yedekleme Başarılı" : "Yedekleme Hatası",
            MessageBoxButtons.OK, res.IsSuccess ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    private async Task RestoreAsync()
    {
        using var ofd = new OpenFileDialog
        {
            Title = "Geri Yüklenecek Kozmik Atlas Yedeğini Seç",
            Filter = "SQLite Veritabanı Yedeği (*.db)|*.db"
        };

        if (ofd.ShowDialog(this) != DialogResult.OK)
            return;

        if (XtraMessageBox.Show(
                "Etkin yerel veritabanınız seçilen yedek dosyasıyla değiştirilecektir. Devam etmek istiyor musunuz?",
                "Yedekten Geri Yükleme Onayı",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            return;

        var res = await _atlas.Backup.RestoreFromFileAsync(ofd.FileName);
        _lblStatus.Appearance.ForeColor = res.IsSuccess ? AtlasTheme.EvidenceColor : AtlasTheme.ChallengeColor;
        _lblStatus.Text = res.Message;

        if (res.IsSuccess)
            DatabaseRestored = true;

        XtraMessageBox.Show(res.Message, res.IsSuccess ? "Geri Yükleme Başarılı" : "Geri Yükleme Hatası",
            MessageBoxButtons.OK, res.IsSuccess ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }
}
