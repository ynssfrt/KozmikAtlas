using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Entities;

public abstract class KnowledgeNode
{
    public Guid Id { get; protected set; }
    public string Title { get; protected set; } = string.Empty;
    public string Summary { get; protected set; } = string.Empty;
    public DomainKind Domain { get; protected set; }
    public DifficultyLevel Difficulty { get; protected set; }
    public string Tags { get; protected set; } = string.Empty;
    public DateTime CreatedAt { get; protected set; }
    public DateTime UpdatedAt { get; protected set; }

    public ICollection<KnowledgeRelation> OutgoingRelations { get; protected set; } = new List<KnowledgeRelation>();
    public ICollection<KnowledgeRelation> IncomingRelations { get; protected set; } = new List<KnowledgeRelation>();
    public ICollection<PathStep> PathSteps { get; protected set; } = new List<PathStep>();
    public ICollection<NodeProgress> ProgressRecords { get; protected set; } = new List<NodeProgress>();
    public ICollection<Bookmark> Bookmarks { get; protected set; } = new List<Bookmark>();
    public ICollection<JournalEntry> JournalEntries { get; protected set; } = new List<JournalEntry>();

    protected KnowledgeNode()
    {
    }

    protected KnowledgeNode(
        Guid id,
        string title,
        string summary,
        DomainKind domain,
        DifficultyLevel difficulty,
        string? tags = null,
        DateTime? createdAtUtc = null)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Rename(title);
        UpdateSummary(summary);
        Domain = domain;
        Difficulty = difficulty;
        Tags = NormalizeTags(tags);
        var now = createdAtUtc ?? DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public abstract string NodeTypeName { get; }
    public abstract KnowledgeEpistemicStatus EpistemicStatus { get; }

    public abstract string GetDisplaySummary();
    public abstract string GetEpistemicBanner();

    public void Rename(string title)
    {
        var trimmed = (title ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            throw new DomainValidationException("Bilgi düğümü başlığı boş olamaz.");
        if (trimmed.Length < 3 || trimmed.Length > 200)
            throw new DomainValidationException("Bilgi düğümü başlığı 3 ile 200 karakter arasında olmalıdır.");

        Title = trimmed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateSummary(string summary)
    {
        var trimmed = (summary ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            throw new DomainValidationException("Bilgi düğümü özeti boş olamaz.");
        if (trimmed.Length < 10 || trimmed.Length > 2000)
            throw new DomainValidationException("Bilgi düğümü özeti 10 ile 2000 karakter arasında olmalıdır.");

        Summary = trimmed;
        UpdatedAt = DateTime.UtcNow;
    }

    public void UpdateMetadata(DomainKind domain, DifficultyLevel difficulty, string? tags)
    {
        if (!Enum.IsDefined(typeof(DomainKind), domain))
            throw new DomainValidationException("Geçersiz keşif alanı seçildi.");
        if (!Enum.IsDefined(typeof(DifficultyLevel), difficulty))
            throw new DomainValidationException("Geçersiz zorluk düzeyi seçildi.");

        Domain = domain;
        Difficulty = difficulty;
        Tags = NormalizeTags(tags);
        UpdatedAt = DateTime.UtcNow;
    }

    public IReadOnlyList<string> GetTagList()
    {
        if (string.IsNullOrWhiteSpace(Tags))
            return Array.Empty<string>();

        return Tags
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static string NormalizeTags(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags))
            return string.Empty;

        var normalized = tags
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(t => t.ToLowerInvariant())
            .Distinct()
            .ToArray();

        return string.Join(", ", normalized);
    }
}
