using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.Domain.States;

/// <summary>
/// GoF State Pattern: Encapsulates state-specific behavior and transitions for <see cref="NodeProgress"/>.
/// </summary>
public interface INodeProgressState
{
    ProgressStatus Status { get; }
    string DisplayName { get; }
    string RecommendedAction { get; }
    bool IsCompleted { get; }

    INodeProgressState MarkInProgress(NodeProgress context, DateTime utcNow);
    INodeProgressState MarkCompleted(NodeProgress context, DateTime utcNow);
    INodeProgressState Reset(NodeProgress context, DateTime utcNow);
}

public sealed class NotStartedState : INodeProgressState
{
    public static readonly NotStartedState Instance = new();
    private NotStartedState() { }

    public ProgressStatus Status => ProgressStatus.NotStarted;
    public string DisplayName => "Başlatılmadı";
    public string RecommendedAction => "Düğümü açarak keşfe başla";
    public bool IsCompleted => false;

    public INodeProgressState MarkInProgress(NodeProgress context, DateTime utcNow)
    {
        context.ApplyState(ProgressStatus.InProgress, lastViewedAtUtc: utcNow, completedAtUtc: null);
        return InProgressState.Instance;
    }

    public INodeProgressState MarkCompleted(NodeProgress context, DateTime utcNow)
    {
        context.ApplyState(ProgressStatus.Completed, lastViewedAtUtc: utcNow, completedAtUtc: utcNow);
        return CompletedState.Instance;
    }

    public INodeProgressState Reset(NodeProgress context, DateTime utcNow)
    {
        context.ApplyState(ProgressStatus.NotStarted, lastViewedAtUtc: utcNow, completedAtUtc: null);
        return this;
    }
}

public sealed class InProgressState : INodeProgressState
{
    public static readonly InProgressState Instance = new();
    private InProgressState() { }

    public ProgressStatus Status => ProgressStatus.InProgress;
    public string DisplayName => "Sürüyor";
    public string RecommendedAction => "Kaynakları inceleyip tamamlandı olarak işaretle";
    public bool IsCompleted => false;

    public INodeProgressState MarkInProgress(NodeProgress context, DateTime utcNow)
    {
        context.ApplyState(ProgressStatus.InProgress, lastViewedAtUtc: utcNow, completedAtUtc: null);
        return this;
    }

    public INodeProgressState MarkCompleted(NodeProgress context, DateTime utcNow)
    {
        context.ApplyState(ProgressStatus.Completed, lastViewedAtUtc: utcNow, completedAtUtc: utcNow);
        return CompletedState.Instance;
    }

    public INodeProgressState Reset(NodeProgress context, DateTime utcNow)
    {
        context.ApplyState(ProgressStatus.NotStarted, lastViewedAtUtc: utcNow, completedAtUtc: null);
        return NotStartedState.Instance;
    }
}

public sealed class CompletedState : INodeProgressState
{
    public static readonly CompletedState Instance = new();
    private CompletedState() { }

    public ProgressStatus Status => ProgressStatus.Completed;
    public string DisplayName => "Tamamlandı";
    public string RecommendedAction => "İstersen yeniden incele veya ilişkili düğümlere geç";
    public bool IsCompleted => true;

    public INodeProgressState MarkInProgress(NodeProgress context, DateTime utcNow)
    {
        // Reopening a completed node transitions back to InProgress and clears CompletedAt (05-state-node-progress.puml)
        context.ApplyState(ProgressStatus.InProgress, lastViewedAtUtc: utcNow, completedAtUtc: null);
        return InProgressState.Instance;
    }

    public INodeProgressState MarkCompleted(NodeProgress context, DateTime utcNow)
    {
        context.ApplyState(ProgressStatus.Completed, lastViewedAtUtc: utcNow, completedAtUtc: context.CompletedAt ?? utcNow);
        return this;
    }

    public INodeProgressState Reset(NodeProgress context, DateTime utcNow)
    {
        context.ApplyState(ProgressStatus.NotStarted, lastViewedAtUtc: utcNow, completedAtUtc: null);
        return NotStartedState.Instance;
    }
}

public static class NodeProgressStateResolver
{
    public static INodeProgressState Resolve(ProgressStatus status) => status switch
    {
        ProgressStatus.NotStarted => NotStartedState.Instance,
        ProgressStatus.InProgress => InProgressState.Instance,
        ProgressStatus.Completed => CompletedState.Instance,
        _ => NotStartedState.Instance
    };
}
