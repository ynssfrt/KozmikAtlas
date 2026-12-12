using KozmikAtlas.Application.Facade;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Infrastructure;
using KozmikAtlas.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.Tests;

public sealed class NextStageFeaturesTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly ServiceProvider _sp;

    public NextStageFeaturesTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"KozmikAtlas_Fr14_{Guid.NewGuid():N}");
        var services = new ServiceCollection();
        services.AddKozmikAtlasServices(_tempRoot);
        _sp = services.BuildServiceProvider();
        _sp.GetRequiredService<AtlasDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task CosmicTimeline_And_ScaleExplorer_Return_Ten_Levels_With_Linked_Nodes()
    {
        var facade = _sp.GetRequiredService<IAtlasFacade>();

        var epochs = await facade.TimelineAndScale.GetTimelineAsync();
        var scales = await facade.TimelineAndScale.GetScalesAsync();

        Assert.Equal(10, epochs.Count);
        Assert.Equal(10, scales.Count);
        Assert.Equal(-35, scales.First().ExponentMeters);
        Assert.Equal(26, scales.Last().ExponentMeters);

        Assert.All(epochs, e => Assert.NotEmpty(e.LinkedNodes));
        Assert.All(scales, s => Assert.NotEmpty(s.LinkedNodes));
    }

    [Fact]
    public async Task ContentPackageService_Exports_And_Imports_Idempotently_And_Adds_New_Items()
    {
        var facade = _sp.GetRequiredService<IAtlasFacade>();

        // Export Evren domain
        var json = await facade.ContentPackages.ExportPackageJsonAsync(DomainKind.Evren);
        Assert.Contains("Kozmik Mikrodalga", json);

        // Re-importing existing items must skip duplicates
        var reimport = await facade.ContentPackages.ImportPackageJsonAsync(json);
        Assert.True(reimport.IsSuccess);
        Assert.Equal(0, reimport.Data!.AddedNodes);
        Assert.True(reimport.Data.SkippedNodes > 0);

        // Invalid JSON rejected cleanly
        var bad = await facade.ContentPackages.ImportPackageJsonAsync("{ not valid json");
        Assert.False(bad.IsSuccess);

        // New package with 1 new concept + 1 new source
        var customJson = """
        {
          "SchemaVersion": "1.0",
          "ExportedAtUtc": "2026-12-12T12:00:00Z",
          "DomainFilter": "Evren",
          "Nodes": [
            {
              "NodeType": "Kavram",
              "Title": "Kırmızıya Kayma (Redshift)",
              "Summary": "Uzak galaksilerden gelen ışığın dalga boyunun evrenin genişlemesiyle uzamasıdır.",
              "Domain": 1,
              "Difficulty": 1,
              "Tags": "kozmoloji, genişleme",
              "Definition": "Uzay-zamanın genişlemesi sonucu ışığın spektrumunun kırmızı uca kayması.",
              "KeyTakeaway": "Hubble yasasının temel gözlemsel kanıtıdır."
            }
          ],
          "Sources": [
            {
              "Title": "Hubble Expansion Overview",
              "AuthorOrOrganization": "NASA",
              "Publisher": "NASA Science",
              "Url": "https://science.nasa.gov/universe/expansion-test/",
              "AccessedAtUtc": "2026-12-12T12:00:00Z",
              "ReliabilityNote": "Resmî uzay ajansı kaynağı"
            }
          ],
          "Relations": [
            {
              "SourceTitle": "Kırmızıya Kayma (Redshift)",
              "TargetTitle": "Evrenin başlangıcından önce ne vardı?",
              "RelationType": 4,
              "Label": "Genişleyen evrenin gözlemsel temeli"
            }
          ]
        }
        """;

        var added = await facade.ContentPackages.ImportPackageJsonAsync(customJson);
        Assert.True(added.IsSuccess);
        Assert.Equal(1, added.Data!.AddedNodes);
        Assert.Equal(1, added.Data.AddedSources);
        Assert.Equal(1, added.Data.AddedRelations);
    }

    [Fact]
    public async Task ReportExportService_Generates_Complete_Standalone_Html_Report()
    {
        var facade = _sp.GetRequiredService<IAtlasFacade>();
        var firstNode = (await facade.Exploration.SearchNodesAsync(new Application.DTOs.KnowledgeSearchCriteria(NodeType: "Soru"))).First();
        await facade.Progress.SetNodeProgressAsync(firstNode.Id, ProgressStatus.Completed);

        var html = await facade.ReportExport.GenerateHtmlReportAsync();

        Assert.Contains("<!DOCTYPE html>", html);
        Assert.Contains("Kozmik Atlas", html);
        Assert.Contains("Evren", html);
        Assert.Contains(firstNode.Title, html);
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
