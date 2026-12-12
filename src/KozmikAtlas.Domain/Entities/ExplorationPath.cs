using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Entities;

public sealed class ExplorationPath
{
    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DomainKind? Domain { get; private set; }
    public DifficultyLevel Difficulty { get; private set; }
    public PathStatus Status { get; private set; }
    public int EstimatedMinutes { get; private set; }
    public string StrategyName { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public ICollection<PathStep> Steps { get; private set; } = new List<PathStep>();

    private ExplorationPath()
    {
    }

    public ExplorationPath(
        Guid id,
        string title,
        string description,
        DomainKind? domain,
        DifficultyLevel difficulty,
        int estimatedMinutes,
        string? strategyName = null,
        DateTime? createdAtUtc = null)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        UpdateInfo(title, description, domain, difficulty, estimatedMinutes);
        StrategyName = string.IsNullOrWhiteSpace(strategyName) ? "Elle Oluşturuldu" : strategyName.Trim();
        Status = PathStatus.Draft;
        var now = createdAtUtc ?? DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void UpdateInfo(
        string title,
        string description,
        DomainKind? domain,
        DifficultyLevel difficulty,
        int estimatedMinutes)
    {
        var t = (title ?? string.Empty).Trim();
        var d = (description ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(t) || t.Length < 3 || t.Length > 200)
            throw new DomainValidationException("Rota başlığı 3 ile 200 karakter arasında olmalıdır.");
        if (string.IsNullOrWhiteSpace(d))
            throw new DomainValidationException("Rota açıklaması boş olamaz.");
        if (estimatedMinutes <= 0 || estimatedMinutes > 600)
            throw new DomainValidationException("Tahmini süre 1 ile 600 dakika arasında olmalıdır.");

        Title = t;
        Description = d;
        Domain = domain;
        Difficulty = difficulty;
        EstimatedMinutes = estimatedMinutes;
        UpdatedAt = DateTime.UtcNow;
    }

    public PathStep AddStep(int stepOrder, Guid nodeId, string? prompt = null, bool isOptional = false)
    {
        if (stepOrder <= 0)
            throw new DomainValidationException("Rota adım sırası pozitif bir tam sayı olmalıdır.");
        if (nodeId == Guid.Empty)
            throw new DomainValidationException("Rota adımı için geçerli bir bilgi düğümü seçilmelidir.");
        if (Steps.Any(s => s.StepOrder == stepOrder))
            throw new DomainValidationException($"Rota içinde {stepOrder}. sıra zaten kullanılıyor.");
        if (Steps.Any(s => s.NodeId == nodeId))
            throw new DomainValidationException("Aynı bilgi düğümü bir rotaya birden fazla kez eklenemez.");

        var step = new PathStep(Id, stepOrder, nodeId, isOptional, prompt);
        Steps.Add(step);
        UpdatedAt = DateTime.UtcNow;
        return step;
    }

    public void ReplaceSteps(IEnumerable<(Guid NodeId, string? Prompt, bool IsOptional)> orderedSteps)
    {
        var list = orderedSteps.ToList();
        if (list.Select(x => x.NodeId).Distinct().Count() != list.Count)
            throw new DomainValidationException("Rota adımlarında yinelenen bilgi düğümü bulunamaz.");

        Steps.Clear();
        var order = 1;
        foreach (var item in list)
        {
            Steps.Add(new PathStep(Id, order++, item.NodeId, item.IsOptional, item.Prompt));
        }

        UpdatedAt = DateTime.UtcNow;
    }

    public void Publish()
    {
        if (Steps.Count == 0)
            throw new DomainValidationException("Yayınlanan bir keşif rotası en az bir adım içermelidir.");

        Status = PathStatus.Published;
        UpdatedAt = DateTime.UtcNow;
    }

    public void Archive()
    {
        Status = PathStatus.Archived;
        UpdatedAt = DateTime.UtcNow;
    }
}

public sealed class PathStep
{
    public Guid PathId { get; private set; }
    public int StepOrder { get; private set; }
    public Guid NodeId { get; private set; }
    public bool IsOptional { get; private set; }
    public string Prompt { get; private set; } = string.Empty;

    public ExplorationPath? Path { get; private set; }
    public KnowledgeNode? Node { get; private set; }

    private PathStep()
    {
    }

    public PathStep(Guid pathId, int stepOrder, Guid nodeId, bool isOptional = false, string? prompt = null)
    {
        if (pathId == Guid.Empty)
            throw new DomainValidationException("Geçerli bir rota kimliği gereklidir.");
        if (stepOrder <= 0)
            throw new DomainValidationException("Adım sırası 1 veya daha büyük olmalıdır.");
        if (nodeId == Guid.Empty)
            throw new DomainValidationException("Geçerli bir düğüm kimliği gereklidir.");

        PathId = pathId;
        StepOrder = stepOrder;
        NodeId = nodeId;
        IsOptional = isOptional;
        Prompt = (prompt ?? string.Empty).Trim();
    }
}
