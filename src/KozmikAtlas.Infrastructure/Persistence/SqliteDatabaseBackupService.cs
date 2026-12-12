using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Infrastructure.Configuration;
using Microsoft.Data.Sqlite;

namespace KozmikAtlas.Infrastructure.Persistence;

public sealed class SqliteDatabaseBackupService : IDatabaseBackupService
{
    private readonly LocalDataPaths _paths;
    private readonly IAppLogger _logger;

    public SqliteDatabaseBackupService(LocalDataPaths paths, IAppLogger logger)
    {
        _paths = paths;
        _logger = logger;
    }

    public async Task<OperationResult> BackupToFileAsync(string destinationFilePath, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(destinationFilePath))
                return OperationResult.Fail("Geçerli bir yedek dosya yolu seçilmelidir.");

            if (!File.Exists(_paths.DatabasePath))
                return OperationResult.Fail("Yerel veritabanı dosyası henüz oluşturulmamış.");

            var fullTarget = Path.GetFullPath(destinationFilePath);
            if (string.Equals(fullTarget, Path.GetFullPath(_paths.DatabasePath), StringComparison.OrdinalIgnoreCase))
                return OperationResult.Fail("Yedek dosyası etkin veritabanı dosyasının üzerine yazılamaz; farklı bir konum seçin.");

            var targetDir = Path.GetDirectoryName(fullTarget);
            if (!string.IsNullOrWhiteSpace(targetDir))
                Directory.CreateDirectory(targetDir);

            if (File.Exists(fullTarget))
                File.Delete(fullTarget);

            await using var sourceConn = new SqliteConnection($"Data Source={_paths.DatabasePath}");
            await using var targetConn = new SqliteConnection($"Data Source={fullTarget}");
            await sourceConn.OpenAsync(ct);
            await targetConn.OpenAsync(ct);

            sourceConn.BackupDatabase(targetConn);
            await targetConn.CloseAsync();
            await sourceConn.CloseAsync();
            SqliteConnection.ClearAllPools();

            _logger.Info($"SQLite veritabanı yedeklendi: {fullTarget}");
            return OperationResult.Ok($"Veritabanı başarıyla yedeklendi:\n{fullTarget}");
        }
        catch (Exception ex)
        {
            _logger.Error("SQLite veritabanı yedeklenirken hata oluştu.", ex);
            return OperationResult.Fail($"Yedekleme sırasında hata oluştu: {ex.Message}");
        }
    }

    public async Task<OperationResult> RestoreFromFileAsync(string sourceFilePath, CancellationToken ct = default)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(sourceFilePath) || !File.Exists(sourceFilePath))
                return OperationResult.Fail("Geri yüklenecek yedek dosyası bulunamadı.");

            var fullSource = Path.GetFullPath(sourceFilePath);
            if (string.Equals(fullSource, Path.GetFullPath(_paths.DatabasePath), StringComparison.OrdinalIgnoreCase))
                return OperationResult.Fail("Etkin veritabanının kendisi geri yükleme kaynağı olamaz.");

            // Validate SQLite file integrity & KozmikAtlas schema before overwriting live DB
            await using (var checkConn = new SqliteConnection($"Data Source={fullSource};Mode=ReadOnly"))
            {
                await checkConn.OpenAsync(ct);
                await using var cmd = checkConn.CreateCommand();
                cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='KnowledgeNodes';";
                var tableCount = Convert.ToInt64(await cmd.ExecuteScalarAsync(ct));
                if (tableCount == 0)
                    return OperationResult.Fail("Seçilen dosya geçerli bir Kozmik Atlas veritabanı yedeği değil (KnowledgeNodes tablosu bulunamadı).");
            }

            _paths.EnsureDirectoriesExist();
            SqliteConnection.ClearAllPools();

            await using var sourceConn = new SqliteConnection($"Data Source={fullSource};Mode=ReadOnly");
            await using var targetConn = new SqliteConnection($"Data Source={_paths.DatabasePath}");
            await sourceConn.OpenAsync(ct);
            await targetConn.OpenAsync(ct);

            sourceConn.BackupDatabase(targetConn);
            await targetConn.CloseAsync();
            await sourceConn.CloseAsync();
            SqliteConnection.ClearAllPools();

            _logger.Info($"SQLite veritabanı yedekten geri yüklendi: {fullSource}");
            return OperationResult.Ok("Veritabanı seçilen yedekten başarıyla geri yüklendi.");
        }
        catch (SqliteException)
        {
            return OperationResult.Fail("Seçilen dosya geçerli bir SQLite veritabanı değil veya bozuk.");
        }
        catch (Exception ex)
        {
            _logger.Error("SQLite veritabanı geri yüklenirken hata oluştu.", ex);
            return OperationResult.Fail($"Geri yükleme sırasında hata oluştu: {ex.Message}");
        }
    }
}
