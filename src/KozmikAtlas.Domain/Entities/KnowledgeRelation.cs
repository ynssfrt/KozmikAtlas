using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Entities;

public sealed class KnowledgeRelation
{
    public Guid Id { get; private set; }
    public Guid SourceNodeId { get; private set; }
    public Guid TargetNodeId { get; private set; }
    public RelationType RelationType { get; private set; }
    public string Label { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }

    public KnowledgeNode? SourceNode { get; private set; }
    public KnowledgeNode? TargetNode { get; private set; }

    private KnowledgeRelation()
    {
    }

    public KnowledgeRelation(
        Guid id,
        Guid sourceNodeId,
        Guid targetNodeId,
        RelationType relationType,
        string? label = null,
        DateTime? createdAtUtc = null)
    {
        if (sourceNodeId == Guid.Empty || targetNodeId == Guid.Empty)
            throw new DomainValidationException("İlişki için geçerli kaynak ve hedef düğüm seçilmelidir.");
        if (sourceNodeId == targetNodeId)
            throw new DomainValidationException("Bir bilgi düğümü kendisine bağlanamaz.");
        if (!Enum.IsDefined(typeof(RelationType), relationType))
            throw new DomainValidationException("Geçersiz ilişki türü seçildi.");

        Id = id == Guid.Empty ? Guid.NewGuid() : id;
        SourceNodeId = sourceNodeId;
        TargetNodeId = targetNodeId;
        RelationType = relationType;
        Label = string.IsNullOrWhiteSpace(label) ? relationType.ToDisplayName() : label.Trim();
        CreatedAt = createdAtUtc ?? DateTime.UtcNow;
    }

    public void Update(RelationType relationType, string? label)
    {
        if (!Enum.IsDefined(typeof(RelationType), relationType))
            throw new DomainValidationException("Geçersiz ilişki türü seçildi.");

        RelationType = relationType;
        Label = string.IsNullOrWhiteSpace(label) ? relationType.ToDisplayName() : label.Trim();
    }
}
