using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Infrastructure;
using KozmikAtlas.Infrastructure.AI;
using KozmikAtlas.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.Tests;

public sealed class AiMultiTurnAndSynthesisTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly ServiceProvider _sp;

    public AiMultiTurnAndSynthesisTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"KozmikAtlas_AiMulti_{Guid.NewGuid():N}");
        var services = new ServiceCollection();
        services.AddKozmikAtlasServices(_tempRoot);
        _sp = services.BuildServiceProvider();
        _sp.GetRequiredService<AtlasDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task ExplainWithHistoryAsync_Forwards_ConversationTurns_And_Cache_Distinguishes_Turns()
    {
        var repo = _sp.GetRequiredService<IKnowledgeRepository>();
        var logger = _sp.GetRequiredService<IAppLogger>();
        var node = (await repo.GetAllNodesAsync()).First(n => n.NodeTypeName == "Soru");

        var spy = new SpyAiGenerator();
        var cached = new CachingAiTextGeneratorDecorator(spy, TimeSpan.FromMinutes(5));
        var guide = new AiGuideService(repo, cached, logger);

        // Turn 1 (no history)
        var r1 = await guide.ExplainWithHistoryAsync(node.Id, "Bunu sadeleştir", Array.Empty<AiConversationTurn>());
        Assert.True(r1.IsSuccess);
        Assert.Equal(1, spy.CallCount);
        Assert.Empty(spy.LastContext!.ConversationHistory!);

        // Turn 2 (same prompt text, but with prior conversation history -> must NOT hit turn-1 cache!)
        var history = new[]
        {
            new AiConversationTurn("user", "Bunu sadeleştir", DateTime.UtcNow.AddMinutes(-1)),
            new AiConversationTurn("assistant", "İlk açıklama", DateTime.UtcNow.AddSeconds(-30))
        };
        var r2 = await guide.ExplainWithHistoryAsync(node.Id, "Bunu sadeleştir", history);
        Assert.True(r2.IsSuccess);
        Assert.Equal(2, spy.CallCount);
        Assert.Equal(2, spy.LastContext!.ConversationHistory!.Count);
    }

    [Fact]
    public async Task SynthesizeHypothesesAsync_Combines_Both_Claims_Evidences_And_Sources()
    {
        var repo = _sp.GetRequiredService<IKnowledgeRepository>();
        var exploration = _sp.GetRequiredService<ExplorationService>();
        var logger = _sp.GetRequiredService<IAppLogger>();

        var hypotheses = await exploration.GetHypothesesAsync(DomainKind.Evren);
        var darkMatter = hypotheses.First(h => h.Title.Contains("Karanlık Madde"));
        var mond = hypotheses.First(h => h.Title.Contains("MOND"));

        var spy = new SpyAiGenerator();
        var guide = new AiGuideService(repo, spy, logger);

        var synthesis = await guide.SynthesizeHypothesesAsync(darkMatter.Id, mond.Id);

        Assert.True(synthesis.IsSuccess);
        Assert.NotEmpty(synthesis.ContextSources);
        Assert.NotNull(spy.LastContext);
        Assert.Contains("1. HİPOTEZ", spy.LastContext!.DetailedContent);
        Assert.Contains("2. HİPOTEZ", spy.LastContext.DetailedContent);
        Assert.Contains("Kurşun Kümesi", spy.LastContext.DetailedContent);
        Assert.Contains("doğrulanmış bilimsel kaynak yerine geçmez", synthesis.EpistemicDisclaimer);
    }

    [Fact]
    public async Task SynthesizeHypothesesAsync_Rejects_Identical_Or_NonHypothesis_Ids()
    {
        var repo = _sp.GetRequiredService<IKnowledgeRepository>();
        var logger = _sp.GetRequiredService<IAppLogger>();
        var guide = new AiGuideService(repo, new SpyAiGenerator(), logger);

        var question = (await repo.GetAllNodesAsync()).First(n => n.NodeTypeName == "Soru");
        var hyp = (await repo.GetAllNodesAsync()).First(n => n.NodeTypeName == "Hipotez");

        var sameRes = await guide.SynthesizeHypothesesAsync(hyp.Id, hyp.Id);
        Assert.False(sameRes.IsSuccess);
        Assert.Equal("INVALID_HYPOTHESIS_PAIR", sameRes.ErrorCode);

        var wrongTypeRes = await guide.SynthesizeHypothesesAsync(hyp.Id, question.Id);
        Assert.False(wrongTypeRes.IsSuccess);
        Assert.Equal("HYPOTHESIS_NOT_FOUND", wrongTypeRes.ErrorCode);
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

    private sealed class SpyAiGenerator : IAiTextGenerator
    {
        public int CallCount { get; private set; }
        public AiPromptContext? LastContext { get; private set; }
        public string ProviderName => "Google Gemini (Spy)";

        public Task<AiGeneratorResult> GenerateAsync(AiPromptContext context, CancellationToken cancellationToken = default)
        {
            CallCount++;
            LastContext = context;
            return Task.FromResult(new AiGeneratorResult(
                true,
                $"1. Bilinenler: {context.NodeTitle}\n2. Belirsizlikler: Açık noktalar mevcut.\n3. Takip Soruları: Devam sorusu?",
                null,
                null,
                "gemini-2.5-flash"));
        }

        public Task<AiConnectionTestResult> TestConnectionAsync(AiSettingsDto settingsToTest, CancellationToken cancellationToken = default) =>
            Task.FromResult(new AiConnectionTestResult(true, "OK", settingsToTest.ModelName, 8));
    }
}
