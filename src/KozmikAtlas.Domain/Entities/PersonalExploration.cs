using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;
using KozmikAtlas.Domain.States;

namespace KozmikAtlas.Domain.Entities;

public sealed class ExplorerProfile
{
    public Guid Id { get; private set; }
    public string DisplayName { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    public ICollection<NodeProgress> ProgressRecords { get; private set; } = new List<NodeProgress>();
    public ICollection<Bookmark> Bookmarks { get; private set; } = new List<Bookmark>();
    public ICollection<JournalEntry> JournalEntries { get; private set; } = new List<JournalEntry>();

    private ExplorerProfile()
    {
    }

    public ExplorerProfile(Guid id, string displayName, DateTime? createdAtUtc = null)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Rename(displayName);
        CreatedAt = createdAtUtc ?? DateTime.UtcNow;
    }

    public void Rename(string displayName)
    {
        var name = (displayName ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainValidationException("Gezgin profil adı boş olamaz.");
        DisplayName = name;
    }
}

public sealed class NodeProgress
{
    public Guid Id { get; private set; }
    public Guid ProfileId { get; private set; }
    public Guid NodeId { get; private set; }
    public ProgressStatus Status { get; private set; }
    public DateTime? LastViewedAt { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public ExplorerProfile? Profile { get; private set; }
    public KnowledgeNode? Node { get; private set; }

    private NodeProgress()
    {
    }

    public NodeProgress(Guid id, Guid profileId, Guid nodeId)
    {
        if (profileId == Guid.Empty || nodeId == Guid.Empty)
            throw new DomainValidationException("İlerleme kaydı için geçerli profil ve düğüm kimliği gereklidir.");

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        ProfileId = profileId;
        NodeId = nodeId;
        Status = ProgressStatus.NotStarted;
    }

    public INodeProgressState CurrentState => NodeProgressStateResolver.Resolve(Status);

    public void MarkInProgress(DateTime? utcNow = null) =>
        CurrentState.MarkInProgress(this, utcNow ?? DateTime.UtcNow);

    public void MarkCompleted(DateTime? utcNow = null) =>
        CurrentState.MarkCompleted(this, utcNow ?? DateTime.UtcNow);

    public void Reset(DateTime? utcNow = null) =>
        CurrentState.Reset(this, utcNow ?? DateTime.UtcNow);

    internal void ApplyState(ProgressStatus status, DateTime? lastViewedAtUtc, DateTime? completedAtUtc)
    {
        Status = status;
        LastViewedAt = lastViewedAtUtc;
        CompletedAt = completedAtUtc;
    }
}

public sealed class Bookmark
{
    public Guid Id { get; private set; }
    public Guid ProfileId { get; private set; }
    public Guid NodeId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public ExplorerProfile? Profile { get; private set; }
    public KnowledgeNode? Node { get; private set; }

    private Bookmark()
    {
    }

    public Bookmark(Guid id, Guid profileId, Guid nodeId, DateTime? createdAtUtc = null)
    {
        if (profileId == Guid.Empty || nodeId == Guid.Empty)
            throw new DomainValidationException("Yer imi için geçerli profil ve düğüm kimliği gereklidir.");

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        ProfileId = profileId;
        NodeId = nodeId;
        CreatedAt = createdAtUtc ?? DateTime.UtcNow;
    }
}

public sealed class JournalEntry
{
    public Guid Id { get; private set; }
    public Guid ProfileId { get; private set; }
    public Guid? NodeId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Body { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }

    public ExplorerProfile? Profile { get; private set; }
    public KnowledgeNode? Node { get; private set; }

    private JournalEntry()
    {
    }

    public JournalEntry(
        Guid id,
        Guid profileId,
        Guid? nodeId,
        string title,
        string body,
        DateTime? createdAtUtc = null)
    {
        if (profileId == Guid.Empty)
            throw new DomainValidationException("Günlük notu için geçerli profil kimliği gereklidir.");

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        ProfileId = profileId;
        Update(title, body, nodeId);
        var now = createdAtUtc ?? DateTime.UtcNow;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public void Update(string title, string body, Guid? nodeId)
    {
        var t = (title ?? string.Empty).Trim();
        var b = (body ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(t))
            throw new DomainValidationException("Not başlığı boş olamaz.");
        if (string.IsNullOrWhiteSpace(b))
            throw new DomainValidationException("Not içeriği boş olamaz.");

        Title = t;
        Body = b;
        NodeId = nodeId == Guid.Empty ? null : nodeId;
        UpdatedAt = DateTime.UtcNow;
    }
}
