using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Entities;

public sealed class QuestionNode : KnowledgeNode
{
    public string QuestionText { get; private set; } = string.Empty;
    public string LearningObjective { get; private set; } = string.Empty;
    public string WhatWeKnow { get; private set; } = string.Empty;
    public string WhatWeDoNotKnow { get; private set; } = string.Empty;

    private QuestionNode()
    {
    }

    public QuestionNode(
        Guid id,
        string title,
        string summary,
        DomainKind domain,
        DifficultyLevel difficulty,
        string questionText,
        string learningObjective,
        string whatWeKnow,
        string whatWeDoNotKnow,
        string? tags = null,
        DateTime? createdAtUtc = null)
        : base(id, title, summary, domain, difficulty, tags, createdAtUtc)
    {
        UpdateQuestionDetails(questionText, learningObjective, whatWeKnow, whatWeDoNotKnow);
    }

    public override string NodeTypeName => "Soru";
    public override KnowledgeEpistemicStatus EpistemicStatus => KnowledgeEpistemicStatus.AcikSoru;

    public void UpdateQuestionDetails(
        string questionText,
        string learningObjective,
        string whatWeKnow,
        string whatWeDoNotKnow)
    {
        var q = (questionText ?? string.Empty).Trim();
        var objective = (learningObjective ?? string.Empty).Trim();
        var known = (whatWeKnow ?? string.Empty).Trim();
        var unknown = (whatWeDoNotKnow ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(q))
            throw new DomainValidationException("Soru metni boş olamaz.");
        if (string.IsNullOrWhiteSpace(objective))
            throw new DomainValidationException("Öğrenme hedefi boş olamaz.");

        QuestionText = q;
        LearningObjective = objective;
        WhatWeKnow = string.IsNullOrWhiteSpace(known) ? "Mevcut bilimsel gözlemler ve kuramsal çerçeve inceleniyor." : known;
        WhatWeDoNotKnow = string.IsNullOrWhiteSpace(unknown) ? "Bu soruda henüz kesinleşmemiş açık noktalar bulunuyor." : unknown;
        UpdatedAt = DateTime.UtcNow;
    }

    public override string GetDisplaySummary() =>
        $"[Soru] {QuestionText} — Hedef: {LearningObjective}";

    public override string GetEpistemicBanner() =>
        "AÇIK SORU — Neyi bildiğimiz ve neyi henüz bilmediğimiz ayrı başlıklar halinde sunulur.";
}
