using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Entities;

public sealed class Source
{
    public Guid Id { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string AuthorOrOrganization { get; private set; } = string.Empty;
    public string Publisher { get; private set; } = string.Empty;
    public string Url { get; private set; } = string.Empty;
    public DateTime? PublishedAt { get; private set; }
    public DateTime AccessedAt { get; private set; }
    public string ReliabilityNote { get; private set; } = string.Empty;

    public ICollection<EvidenceSource> EvidenceSources { get; private set; } = new List<EvidenceSource>();

    private Source()
    {
    }

    public Source(
        Guid id,
        string title,
        string authorOrOrganization,
        string publisher,
        string url,
        DateTime accessedAtUtc,
        string? reliabilityNote = null,
        DateTime? publishedAtUtc = null)
    {
        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        Update(title, authorOrOrganization, publisher, url, accessedAtUtc, reliabilityNote, publishedAtUtc);
    }

    public void Update(
        string title,
        string authorOrOrganization,
        string publisher,
        string url,
        DateTime accessedAtUtc,
        string? reliabilityNote = null,
        DateTime? publishedAtUtc = null)
    {
        var t = (title ?? string.Empty).Trim();
        var author = (authorOrOrganization ?? string.Empty).Trim();
        var pub = (publisher ?? string.Empty).Trim();
        var u = (url ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(t))
            throw new DomainValidationException("Kaynak başlığı boş olamaz.");
        if (string.IsNullOrWhiteSpace(author))
            throw new DomainValidationException("Yazar veya kurum bilgisi boş olamaz.");
        if (string.IsNullOrWhiteSpace(u) || !Uri.TryCreate(u, UriKind.Absolute, out var parsed) ||
            (parsed.Scheme != Uri.UriSchemeHttp && parsed.Scheme != Uri.UriSchemeHttps))
        {
            throw new DomainValidationException("Kaynak URL'si geçerli bir http veya https adresi olmalıdır.");
        }

        Title = t;
        AuthorOrOrganization = author;
        Publisher = string.IsNullOrWhiteSpace(pub) ? author : pub;
        Url = parsed.AbsoluteUri;
        PublishedAt = publishedAtUtc;
        AccessedAt = accessedAtUtc == default ? DateTime.UtcNow : accessedAtUtc;
        ReliabilityNote = string.IsNullOrWhiteSpace(reliabilityNote)
            ? "Hakemli veya resmî bilimsel kurum kaynağı."
            : reliabilityNote.Trim();
    }
}

public sealed class EvidenceSource
{
    public Guid EvidenceNodeId { get; private set; }
    public Guid SourceId { get; private set; }
    public string Note { get; private set; } = string.Empty;

    public EvidenceNode? EvidenceNode { get; private set; }
    public Source? Source { get; private set; }

    private EvidenceSource()
    {
    }

    public EvidenceSource(Guid evidenceNodeId, Guid sourceId, string? note = null)
    {
        if (evidenceNodeId == Guid.Empty || sourceId == Guid.Empty)
            throw new DomainValidationException("Kanıt ve kaynak kimlikleri geçerli olmalıdır.");

        EvidenceNodeId = evidenceNodeId;
        SourceId = sourceId;
        Note = (note ?? string.Empty).Trim();
    }

    public void UpdateNote(string? note) => Note = (note ?? string.Empty).Trim();
}
