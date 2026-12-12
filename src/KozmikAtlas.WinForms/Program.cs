using DevExpress.Skins;
using DevExpress.UserSkins;
using DevExpress.XtraEditors;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Infrastructure;
using KozmikAtlas.Infrastructure.Persistence;
using KozmikAtlas.WinForms.Theme;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        WindowsFormsSettings.SetDPIAware();
        BonusSkins.Register();
        SkinManager.EnableFormSkins();

        var services = new ServiceCollection();
        services.AddKozmikAtlasServices();
        services.AddSingleton<MainForm>();

        using var serviceProvider = services.BuildServiceProvider();
        var logger = serviceProvider.GetRequiredService<IAppLogger>();

        // Apply saved Light/Dark theme preference before creating forms
        var settingsStore = serviceProvider.GetRequiredService<IUserSettingsStore>();
        var savedSettings = settingsStore.LoadAiSettingsAsync().GetAwaiter().GetResult();
        AtlasTheme.ApplyTheme(savedSettings.IsDarkTheme);

        System.Windows.Forms.Application.ThreadException += (_, args) =>
        {
            logger.Error("UI iş parçacığında yakalanmayan hata.", args.Exception);
            XtraMessageBox.Show(
                "Beklenmeyen bir hata oluştu, ancak uygulama güvenli biçimde çalışmaya devam edebilir.\n\nAyrıntı yerel günlük dosyasına kaydedildi.",
                "Kozmik Atlas — Hata Bildirimi",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        };

        try
        {
            var initializer = serviceProvider.GetRequiredService<AtlasDatabaseInitializer>();
            initializer.InitializeAsync().GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            logger.Error("Veritabanı başlatılırken kritik hata oluştu.", ex);
            XtraMessageBox.Show(
                $"Yerel veritabanı hazırlanırken bir hata oluştu:\n{ex.Message}",
                "Kozmik Atlas — Başlatma Hatası",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        var mainForm = serviceProvider.GetRequiredService<MainForm>();
        System.Windows.Forms.Application.Run(mainForm);
    }
}
