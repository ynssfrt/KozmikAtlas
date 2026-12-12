using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Strategies;
using KozmikAtlas.Infrastructure;
using KozmikAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.Tests;

public sealed class SqliteIntegrationTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly ServiceProvider _sp;

    public SqliteIntegrationTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"KozmikAtlas_Test_{Guid.NewGuid():N}");
        var services = new ServiceCollection();
        services.AddKozmikAtlasServices(_tempRoot);
        _sp = services.BuildServiceProvider();

        var init = _sp.GetRequiredService<AtlasDatabaseInitializer>();
        init.InitializeAsync().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task Seeding_Is_Idempotent_And_Populates_All_Four_Domains()
    {
        var init = _sp.GetRequiredService<AtlasDatabaseInitializer>();
        await init.InitializeAsync(); // Second run must NOT duplicate!

        var exploration = _sp.GetRequiredService<ExplorationService>();
        var overviews = await exploration.GetDomainOverviewsAsync();

        Assert.Equal(4, overviews.Count);
        Assert.All(overviews, o =>
        {
            Assert.True(o.QuestionCount >= 5, $"{o.DisplayName} en az 5 ana soru içermeli.");
            Assert.True(o.TotalNodes >= 10, $"{o.DisplayName} en az 10 düğüm içermeli.");
        });

        var allNodes = await exploration.SearchNodesAsync(new KnowledgeSearchCriteria());
        Assert.Equal(52, allNodes.Count);

        var paths = await exploration.GetAllPathsAsync();
        Assert.Equal(4, paths.Count);
    }

    [Fact]
    public async Task Search_And_Filters_Return_Accurate_Results()
    {
        var exploration = _sp.GetRequiredService<ExplorationService>();

        var res = await exploration.SearchNodesAsync(new KnowledgeSearchCriteria(
            Query: "Planck",
            Domain: DomainKind.Evren,
            NodeType: "Kanıt"));

        Assert.Single(res);
        Assert.Contains("Planck", res[0].Title);
    }

    [Fact]
    public async Task Progress_Bookmarks_And_Journal_Persist_Across_Service_Reloads()
    {
        var exploration = _sp.GetRequiredService<ExplorationService>();
        var progress = _sp.GetRequiredService<ProgressService>();
        var report = _sp.GetRequiredService<ReportService>();

        var firstQuestion = (await exploration.SearchNodesAsync(new KnowledgeSearchCriteria(Domain: DomainKind.Evren, NodeType: "Soru"))).First();

        var pRes = await progress.SetNodeProgressAsync(firstQuestion.Id, ProgressStatus.Completed);
        Assert.True(pRes.IsSuccess);

        var bmRes = await progress.ToggleBookmarkAsync(firstQuestion.Id);
        Assert.True(bmRes.IsSuccess);
        Assert.True(bmRes.Data);

        var noteRes = await progress.SaveJournalEntryAsync(null, firstQuestion.Id, "İlk Keşif Notum", "CMB haritası çok etkileyici.");
        Assert.True(noteRes.IsSuccess);

        // Simulate restart with fresh service provider pointing to same SQLite file!
        var freshServices = new ServiceCollection();
        freshServices.AddKozmikAtlasServices(_tempRoot);
        using var freshSp = freshServices.BuildServiceProvider();

        var freshExploration = freshSp.GetRequiredService<ExplorationService>();
        var freshProgress = freshSp.GetRequiredService<ProgressService>();
        var freshReport = freshSp.GetRequiredService<ReportService>();

        var detail = await freshExploration.GetNodeDetailAsync(firstQuestion.Id, markViewed: false);
        Assert.NotNull(detail);
        Assert.Equal(ProgressStatus.Completed, detail!.ProgressStatus);
        Assert.True(detail.IsBookmarked);
        Assert.Single(detail.RelatedNotes);

        var bookmarks = await freshProgress.GetBookmarksAsync();
        Assert.Single(bookmarks);

        var summary = await freshReport.GetDiscoveryReportAsync();
        Assert.Equal(1, summary.CompletedNodes);
        Assert.Equal(1, summary.BookmarkCount);
        Assert.Equal(1, summary.JournalEntryCount);
    }

    [Fact]
    public async Task Crud_Validation_And_Source_Evidence_Linking_Work_EndToEnd()
    {
        var mgmt = _sp.GetRequiredService<KnowledgeManagementService>();
        var exploration = _sp.GetRequiredService<ExplorationService>();

        // Invalid title must fail cleanly
        var badNode = await mgmt.SaveNodeAsync(new SaveNodeRequest(
            null, "Kavram", " ", "Kısa", DomainKind.Yasam, DifficultyLevel.Baslangic, null, Definition: "Tanım"));
        Assert.False(badNode.IsSuccess);

        // Create valid EvidenceNode
        var evCreate = await mgmt.SaveNodeAsync(new SaveNodeRequest(
            null, "Kanıt", "Test Spektroskopi Bulgusu", "Ötegezegen atmosferinde yeni gözlem özeti.",
            DomainKind.Yasam, DifficultyLevel.Orta, "test, jwst",
            EvidenceDescription: "Kızılötesi geçiş spektrumunda su buharı imzası.",
            EvidenceStrength: EvidenceStrength.Orta));
        Assert.True(evCreate.IsSuccess);
        var evId = evCreate.Data;

        // Invalid URL source must fail cleanly
        var badSource = await mgmt.SaveSourceAsync(new SaveSourceRequest(
            null, "Hatalı Kaynak", "Test Kurum", "Yayın", "ftp://invalid", DateTime.UtcNow, "Not"));
        Assert.False(badSource.IsSuccess);

        // Valid Source + Link to EvidenceNode
        var srcCreate = await mgmt.SaveSourceAsync(new SaveSourceRequest(
            null, "Test NASA Makalesi", "NASA", "ApJ", "https://science.nasa.gov/test", DateTime.UtcNow, "Hakemli"));
        Assert.True(srcCreate.IsSuccess);

        var linkRes = await mgmt.LinkSourceToEvidenceAsync(evId, srcCreate.Data, "Doğrulama bağlantısı");
        Assert.True(linkRes.IsSuccess);

        var detail = await exploration.GetNodeDetailAsync(evId, markViewed: false);
        Assert.NotNull(detail);
        Assert.Single(detail!.Sources);
        Assert.Equal("Test NASA Makalesi", detail.Sources[0].Title);

        // Delete EvidenceNode and verify cleanup
        var delRes = await mgmt.DeleteNodeAsync(evId);
        Assert.True(delRes.IsSuccess);
        Assert.Null(await exploration.GetNodeDetailAsync(evId, markViewed: false));
    }

    [Fact]
    public async Task HypothesisComparison_Shows_Alternative_Pair_Evidences_And_Sources()
    {
        var exploration = _sp.GetRequiredService<ExplorationService>();
        var hypotheses = await exploration.GetHypothesesAsync(DomainKind.Evren);

        var darkMatter = hypotheses.First(h => h.Title.Contains("Karanlık Madde"));
        var mond = hypotheses.First(h => h.Title.Contains("MOND"));

        var cmp = await exploration.CompareHypothesesAsync(darkMatter.Id, mond.Id);
        Assert.True(cmp.IsSuccess);
        Assert.NotNull(cmp.Data);
        Assert.True(cmp.Data!.AreDirectlyAlternative);
        Assert.NotEmpty(cmp.Data.Left.SupportingEvidences);
        Assert.NotEmpty(cmp.Data.Right.ChallengingEvidences);
        Assert.NotEmpty(cmp.Data.Left.AllSources);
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
