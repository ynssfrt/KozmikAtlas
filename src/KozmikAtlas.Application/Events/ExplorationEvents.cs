using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.Application.Events;

public abstract record ExplorationEvent(DateTime OccurredAtUtc, string Category, string Description);

public sealed record NodeProgressChangedEvent(
    Guid NodeId,
    ProgressStatus NewStatus,
    DateTime OccurredAtUtc)
    : ExplorationEvent(OccurredAtUtc, "Progress", $"Düğüm ilerlemesi güncellendi: {NewStatus.ToDisplayName()}");

public sealed record BookmarkToggledEvent(
    Guid NodeId,
    bool IsBookmarked,
    DateTime OccurredAtUtc)
    : ExplorationEvent(OccurredAtUtc, "Bookmark", IsBookmarked ? "Düğüm yer imlerine eklendi." : "Düğüm yer imlerinden kaldırıldı.");

public sealed record KnowledgeNodeMutatedEvent(
    Guid NodeId,
    string NodeTitle,
    string Action,
    DateTime OccurredAtUtc)
    : ExplorationEvent(OccurredAtUtc, "CRUD", $"Bilgi düğümü {Action}: {NodeTitle}");

public sealed record AiGuidanceGeneratedEvent(
    Guid NodeId,
    string ModelName,
    bool IsSuccess,
    DateTime OccurredAtUtc)
    : ExplorationEvent(OccurredAtUtc, "AI", IsSuccess ? $"AI yanıtı üretildi ({ModelName})." : $"AI yanıtı alınamadı ({ModelName}).");

/// <summary>
/// GoF Observer Pattern: Subscriber interface receiving domain/application exploration events.
/// </summary>
public interface IExplorationObserver
{
    void OnEvent(ExplorationEvent explorationEvent);
}

/// <summary>
/// GoF Observer Pattern: Subject/Publisher coordinating decoupled event notifications.
/// </summary>
public interface IExplorationEventPublisher
{
    void Subscribe(IExplorationObserver observer);
    void Unsubscribe(IExplorationObserver observer);
    void Publish(ExplorationEvent explorationEvent);
}

public sealed class ExplorationEventBus : IExplorationEventPublisher
{
    private readonly object _sync = new();
    private readonly List<IExplorationObserver> _observers = new();

    public ExplorationEventBus(IEnumerable<IExplorationObserver>? initialObservers = null)
    {
        if (initialObservers is not null)
        {
            foreach (var obs in initialObservers)
                Subscribe(obs);
        }
    }

    public void Subscribe(IExplorationObserver observer)
    {
        if (observer is null)
            return;

        lock (_sync)
        {
            if (!_observers.Contains(observer))
                _observers.Add(observer);
        }
    }

    public void Unsubscribe(IExplorationObserver observer)
    {
        if (observer is null)
            return;

        lock (_sync)
        {
            _observers.Remove(observer);
        }
    }

    public void Publish(ExplorationEvent explorationEvent)
    {
        IExplorationObserver[] snapshot;
        lock (_sync)
        {
            snapshot = _observers.ToArray();
        }

        foreach (var observer in snapshot)
        {
            try
            {
                observer.OnEvent(explorationEvent);
            }
            catch
            {
                // Fault isolation: one failing observer must never break core workflows.
            }
        }
    }
}
