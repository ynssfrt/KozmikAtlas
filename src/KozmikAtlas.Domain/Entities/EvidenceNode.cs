using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Entities;

public sealed class EvidenceNode : KnowledgeNode
{
    public string EvidenceDescription { get; private set; } = string.Empty;
    public EvidenceStrength Strength { get; private set; }
    public string MethodologyNote { get; private set; } = string.Empty;

    public ICollection<EvidenceSource> EvidenceSources { get; private set; } = new List<EvidenceSource>();

    private EvidenceNode()
    {
    }

    public EvidenceNode(
        Guid id,
        string title,
        string summary,
        DomainKind domain,
        DifficultyLevel difficulty,
        string evidenceDescription,
        EvidenceStrength strength,
        string? methodologyNote = null,
        string? tags = null,
        DateTime? createdAtUtc = null)
        : base(id, title, summary, domain, difficulty, tags, createdAtUtc)
    {
        UpdateEvidenceDetails(evidenceDescription, strength, methodologyNote);
    }

    public override string NodeTypeName => "Kanıt";
    public override KnowledgeEpistemicStatus EpistemicStatus => KnowledgeEpistemicStatus.KanitBulgusu;

    public void UpdateEvidenceDetails(
        string evidenceDescription,
        EvidenceStrength strength,
        string? methodologyNote = null)
    {
        var desc = (evidenceDescription ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(desc))
            throw new DomainValidationException("Kanıt açıklaması boş olamaz.");
        if (!Enum.IsDefined(typeof(EvidenceStrength), strength))
            throw new DomainValidationException("Geçersiz kanıt gücü seçildi.");

        EvidenceDescription = desc;
        Strength = strength;
        MethodologyNote = string.IsNullOrWhiteSpace(methodologyNote)
            ? "Gözlem veya deneysel ölçüm verilerine dayanır."
            : methodologyNote.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public override string GetDisplaySummary() =>
        $"[Kanıt • {Strength.ToDisplayName()}] {EvidenceDescription} ({EvidenceSources.Count} kaynak)";

    public override string GetEpistemicBanner() =>
        $"GÖZLEMSEL / DENEYSEL KANIT ({Strength.ToDisplayName()}) — İlgili kaynak bağlantılarıyla doğrulanabilir.";
}
