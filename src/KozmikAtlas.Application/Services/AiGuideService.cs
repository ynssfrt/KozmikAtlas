using System.Text;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Events;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.Application.Services;

public sealed class AiGuideService : IAiGuide
{
    public const string DefaultEpistemicDisclaimer =
        "Not: AI rehberi anlatımı kolaylaştırır ve takip soruları üretir; ancak doğrulanmış bilimsel kaynak yerine geçmez. Aşağıdaki kaynak bağlantılarından bilgileri doğrulayabilirsiniz.";

    private readonly IKnowledgeRepository _knowledgeRepo;
    private readonly IAiTextGenerator _generator;
    private readonly IAppLogger _logger;
    private readonly IExplorationEventPublisher? _eventPublisher;

    public AiGuideService(
        IKnowledgeRepository knowledgeRepo,
        IAiTextGenerator generator,
        IAppLogger logger,
        IExplorationEventPublisher? eventPublisher = null)
    {
        _knowledgeRepo = knowledgeRepo;
        _generator = generator;
        _logger = logger;
        _eventPublisher = eventPublisher;
    }

    public Task<AiAnswer> ExplainAsync(
        Guid nodeId,
        string userQuestion,
        CancellationToken cancellationToken = default) =>
        ExplainWithHistoryAsync(nodeId, userQuestion, Array.Empty<AiConversationTurn>(), cancellationToken);

    public async Task<AiAnswer> ExplainWithHistoryAsync(
        Guid nodeId,
        string userQuestion,
        IReadOnlyList<AiConversationTurn> conversationHistory,
        CancellationToken cancellationToken = default)
    {
        var question = (userQuestion ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(question))
        {
            return new AiAnswer(
                false,
                string.Empty,
                _generator.ProviderName,
                string.Empty,
                DefaultEpistemicDisclaimer,
                Array.Empty<SourceDto>(),
                "INVALID_QUESTION",
                "Lütfen AI rehberine sormak istediğiniz soruyu veya açıklama talebini yazın.");
        }

        var node = await _knowledgeRepo.GetWithSourcesAsync(nodeId, cancellationToken);
        if (node is null)
        {
            return new AiAnswer(
                false,
                string.Empty,
                _generator.ProviderName,
                string.Empty,
                DefaultEpistemicDisclaimer,
                Array.Empty<SourceDto>(),
                "NODE_NOT_FOUND",
                "Seçili bilgi düğümü bulunamadı.");
        }

        var sources = await _knowledgeRepo.GetSourcesForNodeAsync(nodeId, cancellationToken);
        var relations = await _knowledgeRepo.GetRelationsForNodeAsync(nodeId, cancellationToken);

        var sourceDtos = sources.Select(s => new SourceDto(
            s.Id, s.Title, s.AuthorOrOrganization, s.Publisher, s.Url,
            s.PublishedAt, s.AccessedAt, s.ReliabilityNote)).ToList();

        var relatedTitles = relations
            .Select(r =>
            {
                var other = r.SourceNodeId == nodeId ? r.TargetNode : r.SourceNode;
                return other is null ? null : $"{other.Title} ({other.NodeTypeName} — {r.Label})";
            })
            .Where(t => t is not null)
            .Cast<string>()
            .Distinct()
            .ToList();

        var recentHistory = (conversationHistory ?? Array.Empty<AiConversationTurn>())
            .TakeLast(6)
            .ToList();

        var detailedContent = BuildDetailedContext(node);
        var promptContext = new AiPromptContext(
            node.Title,
            node.NodeTypeName,
            node.Domain.ToDisplayName(),
            node.GetEpistemicBanner(),
            node.Summary,
            detailedContent,
            sourceDtos,
            relatedTitles,
            question,
            recentHistory);

        return await ExecuteGeneratorAsync(nodeId, promptContext, sourceDtos, cancellationToken);
    }

    public async Task<AiAnswer> SynthesizeHypothesesAsync(
        Guid leftHypothesisId,
        Guid rightHypothesisId,
        CancellationToken cancellationToken = default)
    {
        if (leftHypothesisId == Guid.Empty || rightHypothesisId == Guid.Empty || leftHypothesisId == rightHypothesisId)
        {
            return new AiAnswer(
                false,
                string.Empty,
                _generator.ProviderName,
                string.Empty,
                DefaultEpistemicDisclaimer,
                Array.Empty<SourceDto>(),
                "INVALID_HYPOTHESIS_PAIR",
                "Sentez için iki farklı hipotez düğümü seçilmelidir.");
        }

        var allNodes = await _knowledgeRepo.GetAllNodesAsync(cancellationToken);
        var allRelations = await _knowledgeRepo.GetAllRelationsAsync(cancellationToken);

        var left = allNodes.FirstOrDefault(n => n.Id == leftHypothesisId) as HypothesisNode;
        var right = allNodes.FirstOrDefault(n => n.Id == rightHypothesisId) as HypothesisNode;
        if (left is null || right is null)
        {
            return new AiAnswer(
                false,
                string.Empty,
                _generator.ProviderName,
                string.Empty,
                DefaultEpistemicDisclaimer,
                Array.Empty<SourceDto>(),
                "HYPOTHESIS_NOT_FOUND",
                "Seçilen kayıtlardan biri geçerli bir hipotez düğümü değil.");
        }

        var leftSources = await _knowledgeRepo.GetSourcesForNodeAsync(left.Id, cancellationToken);
        var rightSources = await _knowledgeRepo.GetSourcesForNodeAsync(right.Id, cancellationToken);
        var combinedSources = leftSources
            .Concat(rightSources)
            .DistinctBy(s => s.Id)
            .OrderBy(s => s.Title)
            .Select(s => new SourceDto(
                s.Id, s.Title, s.AuthorOrOrganization, s.Publisher, s.Url,
                s.PublishedAt, s.AccessedAt, s.ReliabilityNote))
            .ToList();

        var nodeMap = allNodes.ToDictionary(n => n.Id);
        var sb = new StringBuilder();
        AppendHypothesisBlock(sb, "1. HİPOTEZ", left, nodeMap, allRelations);
        sb.AppendLine();
        AppendHypothesisBlock(sb, "2. HİPOTEZ", right, nodeMap, allRelations);

        var synthContext = new AiPromptContext(
            $"{left.Title} vs {right.Title}",
            "Hipotez Karşılaştırması",
            left.Domain == right.Domain
                ? left.Domain.ToDisplayName()
                : $"{left.Domain.ToDisplayName()} & {right.Domain.ToDisplayName()}",
            "HİPOTEZ SENTEZİ — Her iki yaklaşım da bilimsel sınamaya açık hipotezlerdir; kesin hüküm verilmez.",
            $"İki rakip/farklı bilimsel hipotezin iddiaları, belirsizlik sınırları ve kanıt dengesi karşılaştırması.",
            sb.ToString().Trim(),
            combinedSources,
            new[] { left.Title, right.Title },
            "Bu iki hipotezi yalnızca verilen kanıtlar ve kaynaklar ışığında tarafsızca sentezle: (1) Temel fark ve ortak zemin, (2) Mevcut kanıt dengesi, (3) Hangi gelecek gözlem veya deney bu iki hipotezi daha net ayırt edebilir?");

        return await ExecuteGeneratorAsync(left.Id, synthContext, combinedSources, cancellationToken);
    }

    private async Task<AiAnswer> ExecuteGeneratorAsync(
        Guid eventNodeId,
        AiPromptContext promptContext,
        IReadOnlyList<SourceDto> sourceDtos,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _generator.GenerateAsync(promptContext, cancellationToken);
            if (!result.IsSuccess || string.IsNullOrWhiteSpace(result.GeneratedText))
            {
                _eventPublisher?.Publish(new AiGuidanceGeneratedEvent(eventNodeId, result.ModelUsed, false, DateTime.UtcNow));
                return new AiAnswer(
                    false,
                    string.Empty,
                    _generator.ProviderName,
                    result.ModelUsed,
                    DefaultEpistemicDisclaimer,
                    sourceDtos,
                    result.ErrorCode ?? "AI_UNAVAILABLE",
                    result.UserFriendlyError ?? "AI servisi şu anda yanıt veremiyor. Temel keşif akışlarını kullanmaya devam edebilirsiniz.");
            }

            _eventPublisher?.Publish(new AiGuidanceGeneratedEvent(eventNodeId, result.ModelUsed, true, DateTime.UtcNow));
            return new AiAnswer(
                true,
                result.GeneratedText.Trim(),
                _generator.ProviderName,
                result.ModelUsed,
                DefaultEpistemicDisclaimer,
                sourceDtos);
        }
        catch (OperationCanceledException)
        {
            return new AiAnswer(
                false,
                string.Empty,
                _generator.ProviderName,
                string.Empty,
                DefaultEpistemicDisclaimer,
                sourceDtos,
                "CANCELLED",
                "AI isteği kullanıcı tarafından iptal edildi.");
        }
        catch (Exception ex)
        {
            _logger.Error("AI rehberi çağrısında beklenmeyen hata oluştu.", ex);
            return new AiAnswer(
                false,
                string.Empty,
                _generator.ProviderName,
                string.Empty,
                DefaultEpistemicDisclaimer,
                sourceDtos,
                "UNEXPECTED_ERROR",
                "AI servisine ulaşılırken beklenmeyen bir hata oluştu. Temel keşif özellikleri çalışmaya devam ediyor.");
        }
    }

    private static void AppendHypothesisBlock(
        StringBuilder sb,
        string label,
        HypothesisNode h,
        Dictionary<Guid, KnowledgeNode> nodeMap,
        IReadOnlyList<KnowledgeRelation> allRelations)
    {
        sb.AppendLine($"{label}: {h.Title} ({h.Domain.ToDisplayName()})");
        sb.AppendLine($"- İddia: {h.Claim}");
        sb.AppendLine($"- Belirsizlik Notu: {h.UncertaintyNote}");
        sb.AppendLine($"- Sınanabilirlik: {h.FalsifiabilityNote}");

        var evLines = allRelations
            .Where(r => r.SourceNodeId == h.Id || r.TargetNodeId == h.Id)
            .Select(r =>
            {
                var otherId = r.SourceNodeId == h.Id ? r.TargetNodeId : r.SourceNodeId;
                return nodeMap.TryGetValue(otherId, out var other) && other is EvidenceNode ev
                    ? $"  * [{r.RelationType.ToDisplayName()} • {ev.Strength.ToDisplayName()}] {ev.Title}: {ev.EvidenceDescription}"
                    : null;
            })
            .Where(x => x is not null)
            .ToList();

        if (evLines.Count > 0)
        {
            sb.AppendLine("- İlişkili Kanıtlar:");
            foreach (var line in evLines)
                sb.AppendLine(line);
        }
    }

    private static string BuildDetailedContext(KnowledgeNode node)
    {
        var sb = new StringBuilder();
        switch (node)
        {
            case QuestionNode q:
                sb.AppendLine($"Ana Soru: {q.QuestionText}");
                sb.AppendLine($"Öğrenme Hedefi: {q.LearningObjective}");
                sb.AppendLine($"Neyi Biliyoruz: {q.WhatWeKnow}");
                sb.AppendLine($"Neyi Henüz Bilmiyoruz: {q.WhatWeDoNotKnow}");
                break;
            case ConceptNode c:
                sb.AppendLine($"Kavram Tanımı: {c.Definition}");
                sb.AppendLine($"Temel Çıkarım: {c.KeyTakeaway}");
                break;
            case HypothesisNode h:
                sb.AppendLine($"Hipotez İddiası: {h.Claim}");
                sb.AppendLine($"Belirsizlik Notu: {h.UncertaintyNote}");
                sb.AppendLine($"Sınanabilirlik Notu: {h.FalsifiabilityNote}");
                break;
            case EvidenceNode e:
                sb.AppendLine($"Kanıt Açıklaması: {e.EvidenceDescription}");
                sb.AppendLine($"Kanıt Gücü: {e.Strength.ToDisplayName()}");
                sb.AppendLine($"Yöntem Notu: {e.MethodologyNote}");
                break;
        }

        return sb.ToString().Trim();
    }
}
