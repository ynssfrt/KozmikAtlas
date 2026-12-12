using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.Events;
using KozmikAtlas.Application.Services;

namespace KozmikAtlas.Application.Facade;

/// <summary>
/// GoF Facade Pattern: Provides a unified, cohesive entry point for the presentation layer
/// over Kozmik Atlas's exploration, management, progress, AI, reporting, timeline/scale,
/// import/export, settings, and event subsystems.
/// </summary>
public interface IAtlasFacade
{
    ExplorationService Exploration { get; }
    KnowledgeManagementService Management { get; }
    ProgressService Progress { get; }
    IAiGuide AiGuide { get; }
    IAiTextGenerator AiGenerator { get; }
    ReportService Reports { get; }
    ReportExportService ReportExport { get; }
    CosmicTimelineAndScaleService TimelineAndScale { get; }
    ContentPackageService ContentPackages { get; }
    IDatabaseBackupService Backup { get; }
    IUserSettingsStore Settings { get; }
    IExplorationEventPublisher Events { get; }
}

public sealed class AtlasFacade : IAtlasFacade
{
    public AtlasFacade(
        ExplorationService exploration,
        KnowledgeManagementService management,
        ProgressService progress,
        IAiGuide aiGuide,
        IAiTextGenerator aiGenerator,
        ReportService reports,
        ReportExportService reportExport,
        CosmicTimelineAndScaleService timelineAndScale,
        ContentPackageService contentPackages,
        IDatabaseBackupService backup,
        IUserSettingsStore settings,
        IExplorationEventPublisher events)
    {
        Exploration = exploration;
        Management = management;
        Progress = progress;
        AiGuide = aiGuide;
        AiGenerator = aiGenerator;
        Reports = reports;
        ReportExport = reportExport;
        TimelineAndScale = timelineAndScale;
        ContentPackages = contentPackages;
        Backup = backup;
        Settings = settings;
        Events = events;
    }

    public ExplorationService Exploration { get; }
    public KnowledgeManagementService Management { get; }
    public ProgressService Progress { get; }
    public IAiGuide AiGuide { get; }
    public IAiTextGenerator AiGenerator { get; }
    public ReportService Reports { get; }
    public ReportExportService ReportExport { get; }
    public CosmicTimelineAndScaleService TimelineAndScale { get; }
    public ContentPackageService ContentPackages { get; }
    public IDatabaseBackupService Backup { get; }
    public IUserSettingsStore Settings { get; }
    public IExplorationEventPublisher Events { get; }
}
