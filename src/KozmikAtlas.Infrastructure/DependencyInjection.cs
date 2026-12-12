using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.Events;
using KozmikAtlas.Application.Exporters;
using KozmikAtlas.Application.Facade;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Factories;
using KozmikAtlas.Domain.Strategies;
using KozmikAtlas.Infrastructure.AI;
using KozmikAtlas.Infrastructure.Configuration;
using KozmikAtlas.Infrastructure.Observers;
using KozmikAtlas.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddKozmikAtlasServices(
        this IServiceCollection services,
        string? customDataRoot = null)
    {
        var paths = new LocalDataPaths(customDataRoot);
        paths.EnsureDirectoriesExist();

        services.AddSingleton(paths);
        services.AddSingleton<IUserSettingsStore, JsonUserSettingsStore>();
        services.AddSingleton<IAppLogger, FileAppLogger>();

        // EF Core SQLite & Repository Pattern
        services.AddDbContextFactory<AtlasDbContext>(options =>
            options.UseSqlite($"Data Source={paths.DatabasePath}"));

        services.AddSingleton<AtlasDatabaseInitializer>();
        services.AddSingleton<IDatabaseBackupService, SqliteDatabaseBackupService>();
        services.AddSingleton<IKnowledgeRepository, EfKnowledgeRepository>();
        services.AddSingleton<IPersonalExplorationRepository, EfPersonalExplorationRepository>();

        // GoF Factory Pattern
        services.AddSingleton<IKnowledgeNodeFactory, KnowledgeNodeFactory>();

        // GoF Strategy Pattern
        services.AddSingleton<IExplorationStrategy, CuriosityFirstStrategy>();
        services.AddSingleton<IExplorationStrategy, BalancedLearningStrategy>();

        // GoF Observer Pattern
        services.AddSingleton<IExplorationObserver, AuditLoggingObserver>();
        services.AddSingleton<IExplorationEventPublisher, ExplorationEventBus>();

        // GoF Adapter + Decorator Chain:
        // CachingAiTextGeneratorDecorator -> LoggingAiTextGeneratorDecorator -> GeminiAiTextGenerator (Adapter)
        services.AddSingleton(new HttpClient());
        services.AddSingleton<GeminiAiTextGenerator>();
        services.AddSingleton<IAiTextGenerator>(sp =>
        {
            IAiTextGenerator adapter = sp.GetRequiredService<GeminiAiTextGenerator>();
            IAiTextGenerator logged = new LoggingAiTextGeneratorDecorator(adapter, sp.GetRequiredService<IAppLogger>());
            return new CachingAiTextGeneratorDecorator(logged, TimeSpan.FromMinutes(10));
        });

        // GoF Template Method Pattern (Report Exporters)
        services.AddSingleton<AbstractAtlasReportExporter, HtmlDiscoveryReportExporter>();
        services.AddSingleton<AbstractAtlasReportExporter, MarkdownDiscoveryReportExporter>();

        // Application Services & GoF Facade Pattern
        services.AddSingleton<ExplorationService>();
        services.AddSingleton<KnowledgeManagementService>();
        services.AddSingleton<ProgressService>();
        services.AddSingleton<AiGuideService>();
        services.AddSingleton<IAiGuide>(sp => sp.GetRequiredService<AiGuideService>());
        services.AddSingleton<ReportService>();
        services.AddSingleton<ReportExportService>();
        services.AddSingleton<CosmicTimelineAndScaleService>();
        services.AddSingleton<ContentPackageService>();
        services.AddSingleton<IAtlasFacade, AtlasFacade>();

        return services;
    }
}
