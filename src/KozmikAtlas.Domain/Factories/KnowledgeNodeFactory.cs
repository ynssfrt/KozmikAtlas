using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Factories;

public sealed record KnowledgeNodeCreationSpec(
    string NodeType,
    string Title,
    string Summary,
    DomainKind Domain,
    DifficultyLevel Difficulty,
    string? Tags = null,
    string? QuestionText = null,
    string? LearningObjective = null,
    string? WhatWeKnow = null,
    string? WhatWeDoNotKnow = null,
    string? Definition = null,
    string? KeyTakeaway = null,
    string? Claim = null,
    string? UncertaintyNote = null,
    string? FalsifiabilityNote = null,
    string? EvidenceDescription = null,
    EvidenceStrength? EvidenceStrength = null,
    string? MethodologyNote = null);

/// <summary>
/// GoF Factory Pattern: Centralizes polymorphic instantiation of concrete <see cref="KnowledgeNode"/> subtypes.
/// </summary>
public interface IKnowledgeNodeFactory
{
    KnowledgeNode Create(KnowledgeNodeCreationSpec spec);
}

public sealed class KnowledgeNodeFactory : IKnowledgeNodeFactory
{
    public KnowledgeNode Create(KnowledgeNodeCreationSpec spec)
    {
        if (spec is null)
            throw new DomainValidationException("Bilgi düğümü oluşturma bilgisi boş olamaz.");

        var normalizedType = (spec.NodeType ?? string.Empty).Trim().ToLowerInvariant();
        return normalizedType switch
        {
            "question" or "soru" => new QuestionNode(
                Guid.NewGuid(),
                spec.Title,
                spec.Summary,
                spec.Domain,
                spec.Difficulty,
                spec.QuestionText ?? string.Empty,
                spec.LearningObjective ?? string.Empty,
                spec.WhatWeKnow ?? string.Empty,
                spec.WhatWeDoNotKnow ?? string.Empty,
                spec.Tags),

            "concept" or "kavram" => new ConceptNode(
                Guid.NewGuid(),
                spec.Title,
                spec.Summary,
                spec.Domain,
                spec.Difficulty,
                spec.Definition ?? string.Empty,
                spec.KeyTakeaway,
                spec.Tags),

            "hypothesis" or "hipotez" => new HypothesisNode(
                Guid.NewGuid(),
                spec.Title,
                spec.Summary,
                spec.Domain,
                spec.Difficulty,
                spec.Claim ?? string.Empty,
                spec.UncertaintyNote ?? string.Empty,
                spec.FalsifiabilityNote,
                spec.Tags),

            "evidence" or "kanıt" or "kanit" => new EvidenceNode(
                Guid.NewGuid(),
                spec.Title,
                spec.Summary,
                spec.Domain,
                spec.Difficulty,
                spec.EvidenceDescription ?? string.Empty,
                spec.EvidenceStrength ?? EvidenceStrength.Orta,
                spec.MethodologyNote,
                spec.Tags),

            _ => throw new DomainValidationException(
                "Geçersiz bilgi düğümü türü. Soru, Kavram, Hipotez veya Kanıt seçilmelidir.")
        };
    }
}
