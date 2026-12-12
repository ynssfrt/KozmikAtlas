using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Events;
using KozmikAtlas.Application.Facade;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;
using KozmikAtlas.Domain.Factories;
using KozmikAtlas.Domain.States;
using KozmikAtlas.Infrastructure;
using KozmikAtlas.Infrastructure.AI;
using KozmikAtlas.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.Tests;

public sealed class DesignPatternsTests
{
    [Fact]
    public void FactoryPattern_Creates_All_Four_Concrete_Subtypes_And_Rejects_Invalid_Type()
    {
        IKnowledgeNodeFactory factory = new KnowledgeNodeFactory();

        var q = factory.Create(new KnowledgeNodeCreationSpec("Soru", "Soru Başlığı", "Detaylı soru özeti burada yer alır.", DomainKind.Evren, DifficultyLevel.Baslangic, QuestionText: "Neden?", LearningObjective: "Öğrenmek"));
        var c = factory.Create(new KnowledgeNodeCreationSpec("Kavram", "Kavram Başlığı", "Detaylı kavram özeti burada yer alır.", DomainKind.Yasam, DifficultyLevel.Baslangic, Definition: "Temel tanım"));
        var h = factory.Create(new KnowledgeNodeCreationSpec("Hipotez", "Hipotez Başlığı", "Detaylı hipotez özeti burada yer alır.", DomainKind.Bilinc, DifficultyLevel.Orta, Claim: "İddia", UncertaintyNote: "Belirsiz"));
        var e = factory.Create(new KnowledgeNodeCreationSpec("Kanıt", "Kanıt Başlığı", "Detaylı kanıt özeti burada yer alır.", DomainKind.InsanliginGelecegi, DifficultyLevel.Orta, EvidenceDescription: "Ölçüm verisi", EvidenceStrength: EvidenceStrength.Guclu));

        Assert.IsType<QuestionNode>(q);
        Assert.IsType<ConceptNode>(c);
        Assert.IsType<HypothesisNode>(h);
        Assert.IsType<EvidenceNode>(e);

        Assert.Throws<DomainValidationException>(() =>
            factory.Create(new KnowledgeNodeCreationSpec("BilinmeyenTur", "Başlık", "Yeterince uzun özet.", DomainKind.Evren, DifficultyLevel.Baslangic)));
    }

    [Fact]
    public void StatePattern_Transitions_Concrete_State_Objects_Accurately()
    {
        var progress = new NodeProgress(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.IsType<NotStartedState>(progress.CurrentState);
        Assert.False(progress.CurrentState.IsCompleted);

        progress.MarkInProgress(DateTime.UtcNow);
        Assert.IsType<InProgressState>(progress.CurrentState);

        progress.MarkCompleted(DateTime.UtcNow);
        Assert.IsType<CompletedState>(progress.CurrentState);
        Assert.True(progress.CurrentState.IsCompleted);
        Assert.NotNull(progress.CompletedAt);

        progress.MarkInProgress(DateTime.UtcNow);
        Assert.IsType<InProgressState>(progress.CurrentState);
        Assert.Null(progress.CompletedAt);

        progress.Reset(DateTime.UtcNow);
        Assert.IsType<NotStartedState>(progress.CurrentState);
    }

    [Fact]
    public async Task DecoratorPattern_Caches_Successful_Responses_And_Logs_Telemetry()
    {
        var inner = new CountingAiGenerator();
        var logger = new MemoryLogger();

        IAiTextGenerator decorated = new CachingAiTextGeneratorDecorator(
            new LoggingAiTextGeneratorDecorator(inner, logger),
            TimeSpan.FromMinutes(5));

        var ctx = new AiPromptContext(
            "CMB", "Kavram", "Evren", "YERLEŞİK", "Özet", "Detay",
            Array.Empty<SourceDto>(), Array.Empty<string>(), "Kısaca açıkla");

        var first = await decorated.GenerateAsync(ctx);
        var second = await decorated.GenerateAsync(ctx);

        Assert.True(first.IsSuccess);
        Assert.True(second.IsSuccess);
        Assert.Equal(1, inner.CallCount); // Served from CachingAiTextGeneratorDecorator on 2nd call!
        Assert.Single(logger.InfoMessages);

        // Failed responses must NOT be cached
        inner.ShouldFail = true;
        var errCtx = ctx with { UserQuestion = "Hata testi sorusu" };
        var fail1 = await decorated.GenerateAsync(errCtx);
        var fail2 = await decorated.GenerateAsync(errCtx);

        Assert.False(fail1.IsSuccess);
        Assert.False(fail2.IsSuccess);
        Assert.Equal(3, inner.CallCount); // 1 success + 2 uncached failures
        Assert.Equal(2, logger.WarnMessages.Count);
    }

    [Fact]
    public void ObserverPattern_Notifies_Subscribers_Isolates_Faults_And_Supports_Unsubscribe()
    {
        var bus = new ExplorationEventBus();
        var received = new List<ExplorationEvent>();
        var goodObserver = new CaptureObserver(received);
        var faultyObserver = new ThrowingObserver();

        bus.Subscribe(faultyObserver);
        bus.Subscribe(goodObserver);

        var ev1 = new BookmarkToggledEvent(Guid.NewGuid(), true, DateTime.UtcNow);
        bus.Publish(ev1);

        Assert.Single(received);
        Assert.Same(ev1, received[0]);

        bus.Unsubscribe(goodObserver);
        bus.Publish(new BookmarkToggledEvent(Guid.NewGuid(), false, DateTime.UtcNow));
        Assert.Single(received);
    }

    [Fact]
    public async Task FacadePattern_Coordinates_Subsystems_And_Publishes_Domain_Events()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), $"KozmikAtlas_FacadeTest_{Guid.NewGuid():N}");
        try
        {
            var services = new ServiceCollection();
            services.AddKozmikAtlasServices(tempRoot);
            using var sp = services.BuildServiceProvider();

            await sp.GetRequiredService<AtlasDatabaseInitializer>().InitializeAsync();

            var facade = sp.GetRequiredService<IAtlasFacade>();
            Assert.IsType<CachingAiTextGeneratorDecorator>(facade.AiGenerator);

            var captured = new List<ExplorationEvent>();
            facade.Events.Subscribe(new CaptureObserver(captured));

            var firstNode = (await facade.Exploration.SearchNodesAsync(new KnowledgeSearchCriteria(NodeType: "Soru"))).First();
            await facade.Progress.SetNodeProgressAsync(firstNode.Id, ProgressStatus.Completed);
            await facade.Progress.ToggleBookmarkAsync(firstNode.Id);

            Assert.Contains(captured, e => e is NodeProgressChangedEvent p && p.NodeId == firstNode.Id && p.NewStatus == ProgressStatus.Completed);
            Assert.Contains(captured, e => e is BookmarkToggledEvent b && b.NodeId == firstNode.Id && b.IsBookmarked);
        }
        finally
        {
            Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempRoot))
            {
                try { Directory.Delete(tempRoot, recursive: true); } catch { }
            }
        }
    }

    private sealed class CountingAiGenerator : IAiTextGenerator
    {
        public int CallCount { get; private set; }
        public bool ShouldFail { get; set; }
        public string ProviderName => "Google Gemini (Test)";

        public Task<AiGeneratorResult> GenerateAsync(AiPromptContext context, CancellationToken cancellationToken = default)
        {
            CallCount++;
            return Task.FromResult(ShouldFail
                ? new AiGeneratorResult(false, null, "RATE_LIMITED", "Kota aşıldı", "gemini-2.5-flash")
                : new AiGeneratorResult(true, "Bilimsel yanıt metni", null, null, "gemini-2.5-flash"));
        }

        public Task<AiConnectionTestResult> TestConnectionAsync(AiSettingsDto settingsToTest, CancellationToken cancellationToken = default) =>
            Task.FromResult(new AiConnectionTestResult(true, "OK", settingsToTest.ModelName, 10));
    }

    private sealed class MemoryLogger : IAppLogger
    {
        public List<string> InfoMessages { get; } = new();
        public List<string> WarnMessages { get; } = new();
        public void Info(string message) => InfoMessages.Add(message);
        public void Warn(string message) => WarnMessages.Add(message);
        public void Error(string message, Exception? ex = null) => WarnMessages.Add(message);
    }

    private sealed class CaptureObserver : IExplorationObserver
    {
        private readonly List<ExplorationEvent> _target;
        public CaptureObserver(List<ExplorationEvent> target) => _target = target;
        public void OnEvent(ExplorationEvent explorationEvent) => _target.Add(explorationEvent);
    }

    private sealed class ThrowingObserver : IExplorationObserver
    {
        public void OnEvent(ExplorationEvent explorationEvent) => throw new InvalidOperationException("Simulated observer failure");
    }
}
