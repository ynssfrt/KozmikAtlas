using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.Events;

namespace KozmikAtlas.Infrastructure.Observers;

/// <summary>
/// GoF Observer Pattern (Concrete Observer): Records key exploration, CRUD, and AI milestones to the local log.
/// </summary>
public sealed class AuditLoggingObserver : IExplorationObserver
{
    private readonly IAppLogger _logger;

    public AuditLoggingObserver(IAppLogger logger)
    {
        _logger = logger;
    }

    public void OnEvent(ExplorationEvent explorationEvent)
    {
        _logger.Info($"[EVENT:{explorationEvent.Category}] {explorationEvent.Description}");
    }
}
