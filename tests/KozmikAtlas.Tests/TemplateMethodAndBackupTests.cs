using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Exporters;
using KozmikAtlas.Application.Facade;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Infrastructure;
using KozmikAtlas.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.Tests;

public sealed class TemplateMethodAndBackupTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly ServiceProvider _sp;

    public TemplateMethodAndBackupTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"KozmikAtlas_Pkg4_{Guid.NewGuid():N}");
        var services = new ServiceCollection();
        services.AddKozmikAtlasServices(_tempRoot);
        _sp = services.BuildServiceProvider();
        _sp.GetRequiredService<AtlasDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task TemplateMethod_Exporters_Produce_Html_And_Markdown_Reports()
    {
        var facade = _sp.GetRequiredService<IAtlasFacade>();
        var exporters = facade.ReportExport.GetAvailableExporters();
        Assert.Equal(2, exporters.Count);
        Assert.Contains(exporters, e => e is HtmlDiscoveryReportExporter);
        Assert.Contains(exporters, e => e is MarkdownDiscoveryReportExporter);

        var html = await facade.ReportExport.ExportAsync("html");
        var md = await facade.ReportExport.ExportAsync("markdown");

        Assert.Contains("<!DOCTYPE html>", html);
        Assert.Contains("Keşif Alanlarına Göre İlerleme", html);

        Assert.StartsWith("# ✦ Kozmik Atlas", md);
        Assert.Contains("| Keşif Alanı |", md);
        Assert.Contains("Evren", md);
    }

    [Fact]
    public async Task ProfileRename_ContinueExploring_And_CuriositySpark_Work_EndToEnd()
    {
        var facade = _sp.GetRequiredService<IAtlasFacade>();

        // Empty profile name rejected
        var badRename = await facade.Progress.UpdateProfileNameAsync("   ");
        Assert.False(badRename.IsSuccess);

        var rename = await facade.Progress.UpdateProfileNameAsync("Yunus Kaşif");
        Assert.True(rename.IsSuccess);
        Assert.Equal("Yunus Kaşif", await facade.Progress.GetProfileNameAsync());

        // Mark a specific node InProgress -> Continue Exploring should return it
        var questions = await facade.Exploration.SearchNodesAsync(new KnowledgeSearchCriteria(Domain: DomainKind.Bilinc, NodeType: "Soru"));
        var target = questions.First();
        await facade.Progress.SetNodeProgressAsync(target.Id, ProgressStatus.InProgress);

        var cont = await facade.Exploration.GetContinueExploringAsync();
        Assert.NotNull(cont);
        Assert.Equal(target.Id, cont!.Id);

        // Curiosity spark returns a different node when excluded
        var spark = await facade.Exploration.GetCuriositySparkAsync(target.Id);
        Assert.NotNull(spark);
        Assert.NotEqual(target.Id, spark!.Id);
    }

    [Fact]
    public async Task SqliteDatabaseBackupService_BacksUp_Restores_And_Rejects_Invalid_File()
    {
        var facade = _sp.GetRequiredService<IAtlasFacade>();
        var backupFile = Path.Combine(_tempRoot, "snapshot.db");
        var invalidFile = Path.Combine(_tempRoot, "not-a-db.db");
        await File.WriteAllTextAsync(invalidFile, "bu bir sqlite dosyasi degil");

        // Set initial profile name and take backup
        await facade.Progress.UpdateProfileNameAsync("Yedek Öncesi Gezgin");
        var backupRes = await facade.Backup.BackupToFileAsync(backupFile);
        Assert.True(backupRes.IsSuccess);
        Assert.True(File.Exists(backupFile));

        // Mutate live DB
        await facade.Progress.UpdateProfileNameAsync("Değiştirilmiş Gezgin");
        Assert.Equal("Değiştirilmiş Gezgin", await facade.Progress.GetProfileNameAsync());

        // Invalid restore must fail cleanly without corrupting live DB
        var badRestore = await facade.Backup.RestoreFromFileAsync(invalidFile);
        Assert.False(badRestore.IsSuccess);
        Assert.Equal("Değiştirilmiş Gezgin", await facade.Progress.GetProfileNameAsync());

        // Valid restore reverts live DB to snapshot state
        var restoreRes = await facade.Backup.RestoreFromFileAsync(backupFile);
        Assert.True(restoreRes.IsSuccess);
        Assert.Equal("Yedek Öncesi Gezgin", await facade.Progress.GetProfileNameAsync());
    }

    public void Dispose()
    {
        _sp.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempRoot))
        {
            try { Directory.Delete(_tempRoot, recursive: true); } catch { }
        }
    }
}
