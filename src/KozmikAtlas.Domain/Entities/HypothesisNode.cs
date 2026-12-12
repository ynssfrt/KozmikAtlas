using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Entities;

public sealed class HypothesisNode : KnowledgeNode
{
    public string Claim { get; private set; } = string.Empty;
    public string UncertaintyNote { get; private set; } = string.Empty;
    public string FalsifiabilityNote { get; private set; } = string.Empty;

    private HypothesisNode()
    {
    }

    public HypothesisNode(
        Guid id,
        string title,
        string summary,
        DomainKind domain,
        DifficultyLevel difficulty,
        string claim,
        string uncertaintyNote,
        string? falsifiabilityNote = null,
        string? tags = null,
        DateTime? createdAtUtc = null)
        : base(id, title, summary, domain, difficulty, tags, createdAtUtc)
    {
        UpdateHypothesisDetails(claim, uncertaintyNote, falsifiabilityNote);
    }

    public override string NodeTypeName => "Hipotez";
    public override KnowledgeEpistemicStatus EpistemicStatus => KnowledgeEpistemicStatus.BilimselHipotez;

    public void UpdateHypothesisDetails(string claim, string uncertaintyNote, string? falsifiabilityNote = null)
    {
        var c = (claim ?? string.Empty).Trim();
        var u = (uncertaintyNote ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(c))
            throw new DomainValidationException("Hipotez iddiası boş olamaz.");
        if (string.IsNullOrWhiteSpace(u))
            throw new DomainValidationException("Hipotez için belirsizlik notu zorunludur.");

        Claim = c;
        UncertaintyNote = u;
        FalsifiabilityNote = string.IsNullOrWhiteSpace(falsifiabilityNote)
            ? "Doğrudan veya dolaylı gözlemsel sınamalarla desteklenebilir ya da sınırlandırılabilir."
            : falsifiabilityNote.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public override string GetDisplaySummary() =>
        $"[Hipotez] İddia: {Claim} | Belirsizlik: {UncertaintyNote}";

    public override string GetEpistemicBanner() =>
        "BİLİMSEL HİPOTEZ — Kesinleşmiş gerçek değildir; belirsizlik notu ve dayanak kanıtlarıyla değerlendirilmelidir.";
}
