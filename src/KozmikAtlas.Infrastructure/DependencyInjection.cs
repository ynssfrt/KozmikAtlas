using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Strategies;
using KozmikAtlas.Infrastructure.AI;
using KozmikAtlas.Infrastructure.Configuration;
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

        services.AddDbContextFactory<AtlasDbContext>(options =>
            options.UseSqlite($"Data Source={paths.DatabasePath}"));

        services.AddSingleton<AtlasDatabaseInitializer>();
        services.AddSingleton<IKnowledgeRepository, EfKnowledgeRepository>();
        services.AddSingleton<IPersonalExplorationRepository, EfPersonalExplorationRepository>();

        // Polymorphic exploration strategies
        services.AddSingleton<IExplorationStrategy, CuriosityFirstStrategy>();
        services.AddSingleton<IExplorationStrategy, BalancedLearningStrategy>();

        // Gemini AI HTTP client adapter
        services.AddSingleton(new HttpClient());
        services.AddSingleton<IAiTextGenerator, GeminiAiTextGenerator>();

        // Application services
        services.AddSingleton<ExplorationService>();
        services.AddSingleton<KnowledgeManagementService>();
        services.AddSingleton<ProgressService>();
        services.AddSingleton<AiGuideService>();
        services.AddSingleton<IAiGuide>(sp => sp.GetRequiredService<AiGuideService>());
        services.AddSingleton<ReportService>();

        return services;
    }
}
