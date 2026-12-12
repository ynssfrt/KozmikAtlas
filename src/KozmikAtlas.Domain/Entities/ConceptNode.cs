using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Entities;

public sealed class ConceptNode : KnowledgeNode
{
    public string Definition { get; private set; } = string.Empty;
    public string KeyTakeaway { get; private set; } = string.Empty;

    private ConceptNode()
    {
    }

    public ConceptNode(
        Guid id,
        string title,
        string summary,
        DomainKind domain,
        DifficultyLevel difficulty,
        string definition,
        string? keyTakeaway = null,
        string? tags = null,
        DateTime? createdAtUtc = null)
        : base(id, title, summary, domain, difficulty, tags, createdAtUtc)
    {
        UpdateConceptDetails(definition, keyTakeaway ?? summary);
    }

    public override string NodeTypeName => "Kavram";
    public override KnowledgeEpistemicStatus EpistemicStatus => KnowledgeEpistemicStatus.YerlesikBilgi;

    public void UpdateConceptDetails(string definition, string? keyTakeaway)
    {
        var def = (definition ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(def))
            throw new DomainValidationException("Kavram tanımı boş olamaz.");

        Definition = def;
        KeyTakeaway = string.IsNullOrWhiteSpace(keyTakeaway) ? def : keyTakeaway.Trim();
        UpdatedAt = DateTime.UtcNow;
    }

    public override string GetDisplaySummary() =>
        $"[Kavram] {Definition}";

    public override string GetEpistemicBanner() =>
        "YERLEŞİK KAVRAM — Güncel bilimsel literatürde temel çerçeve olarak kabul edilen tanım.";
}
