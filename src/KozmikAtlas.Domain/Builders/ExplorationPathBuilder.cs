using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Builders;

/// <summary>
/// GoF Builder Pattern (Creational): Step-by-step fluent builder for constructing valid
/// <see cref="ExplorationPath"/> aggregates with ordered, unique <see cref="PathStep"/> items.
/// </summary>
public interface IExplorationPathBuilder
{
    IExplorationPathBuilder Reset();
    IExplorationPathBuilder WithId(Guid id);
    IExplorationPathBuilder WithInfo(string title, string description, DomainKind? domain, DifficultyLevel difficulty, int estimatedMinutes);
    IExplorationPathBuilder WithStrategy(string? strategyName);
    IExplorationPathBuilder AddStep(Guid nodeId, string? prompt = null, bool isOptional = false);
    IExplorationPathBuilder PublishOnBuild(bool publish = true);
    IExplorationPathBuilder ArchiveOnBuild();
    ExplorationPath Build();
}

public sealed class ExplorationPathBuilder : IExplorationPathBuilder
{
    private Guid _id = Guid.NewGuid();
    private string _title = string.Empty;
    private string _description = string.Empty;
    private DomainKind? _domain;
    private DifficultyLevel _difficulty = DifficultyLevel.Baslangic;
    private int _estimatedMinutes = 20;
    private string? _strategyName;
    private PathStatus _targetStatus = PathStatus.Draft;
    private readonly List<(Guid NodeId, string? Prompt, bool IsOptional)> _steps = new();

    public IExplorationPathBuilder Reset()
    {
        _id = Guid.NewGuid();
        _title = string.Empty;
        _description = string.Empty;
        _domain = null;
        _difficulty = DifficultyLevel.Baslangic;
        _estimatedMinutes = 20;
        _strategyName = null;
        _targetStatus = PathStatus.Draft;
        _steps.Clear();
        return this;
    }

    public IExplorationPathBuilder WithId(Guid id)
    {
        _id = id == Guid.Empty ? Guid.NewGuid() : id;
        return this;
    }

    public IExplorationPathBuilder WithInfo(
        string title,
        string description,
        DomainKind? domain,
        DifficultyLevel difficulty,
        int estimatedMinutes)
    {
        _title = title;
        _description = description;
        _domain = domain;
        _difficulty = difficulty;
        _estimatedMinutes = estimatedMinutes;
        return this;
    }

    public IExplorationPathBuilder WithStrategy(string? strategyName)
    {
        _strategyName = strategyName;
        return this;
    }

    public IExplorationPathBuilder AddStep(Guid nodeId, string? prompt = null, bool isOptional = false)
    {
        if (nodeId == Guid.Empty)
            throw new DomainValidationException("Rota adımı için geçerli bir bilgi düğümü seçilmelidir.");
        if (_steps.Any(s => s.NodeId == nodeId))
            throw new DomainValidationException("Aynı bilgi düğümü bir rotaya birden fazla kez eklenemez.");

        _steps.Add((nodeId, prompt, isOptional));
        return this;
    }

    public IExplorationPathBuilder PublishOnBuild(bool publish = true)
    {
        _targetStatus = publish ? PathStatus.Published : PathStatus.Draft;
        return this;
    }

    public IExplorationPathBuilder ArchiveOnBuild()
    {
        _targetStatus = PathStatus.Archived;
        return this;
    }

    public ExplorationPath Build()
    {
        var path = new ExplorationPath(
            _id,
            _title,
            _description,
            _domain,
            _difficulty,
            _estimatedMinutes,
            _strategyName);

        var order = 1;
        foreach (var step in _steps)
            path.AddStep(order++, step.NodeId, step.Prompt, step.IsOptional);

        if (_targetStatus == PathStatus.Published)
            path.Publish();
        else if (_targetStatus == PathStatus.Archived)
            path.Archive();

        return path;
    }
}
