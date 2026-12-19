using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.Application.DTOs;

public sealed record OperationResult(bool IsSuccess, string Message)
{
    public static OperationResult Ok(string message = "İşlem başarıyla tamamlandı.") => new(true, message);
    public static OperationResult Fail(string message) => new(false, message);
}

public sealed record OperationResult<T>(bool IsSuccess, string Message, T? Data = default)
{
    public static OperationResult<T> Ok(T data, string message = "İşlem başarıyla tamamlandı.") => new(true, message, data);
    public static OperationResult<T> Fail(string message) => new(false, message, default);
}

public sealed record KnowledgeSearchCriteria(
    string? Query = null,
    DomainKind? Domain = null,
    string? NodeType = null,
    DifficultyLevel? Difficulty = null,
    string? Tag = null);

public sealed record DomainOverviewDto(
    DomainKind Domain,
    string DisplayName,
    string Tagline,
    int TotalNodes,
    int QuestionCount,
    int CompletedCount);

public sealed record NodeSummaryDto(
    Guid Id,
    string Title,
    string NodeTypeName,
    DomainKind Domain,
    string DomainName,
    DifficultyLevel Difficulty,
    string DifficultyName,
    KnowledgeEpistemicStatus EpistemicStatus,
    string EpistemicLabel,
    string Summary,
    string DisplaySummary,
    string Tags,
    ProgressStatus ProgressStatus,
    bool IsBookmarked);

public sealed record SourceDto(
    Guid Id,
    string Title,
    string AuthorOrOrganization,
    string Publisher,
    string Url,
    DateTime? PublishedAt,
    DateTime AccessedAt,
    string ReliabilityNote,
    string? EvidenceNote = null);

public sealed record RelatedNodeDto(
    Guid RelationId,
    Guid OtherNodeId,
    string OtherNodeTitle,
    string OtherNodeTypeName,
    DomainKind OtherNodeDomain,
    RelationType RelationType,
    string RelationTypeName,
    string Label,
    bool IsOutgoing);

public sealed record NodeDetailDto(
    Guid Id,
    string Title,
    string Summary,
    string NodeTypeName,
    DomainKind Domain,
    string DomainName,
    DifficultyLevel Difficulty,
    string DifficultyName,
    KnowledgeEpistemicStatus EpistemicStatus,
    string EpistemicBanner,
    string DisplaySummary,
    string Tags,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    // Subtype-specific fields
    string? QuestionText,
    string? LearningObjective,
    string? WhatWeKnow,
    string? WhatWeDoNotKnow,
    string? Definition,
    string? KeyTakeaway,
    string? Claim,
    string? UncertaintyNote,
    string? FalsifiabilityNote,
    string? EvidenceDescription,
    EvidenceStrength? EvidenceStrength,
    string? MethodologyNote,
    // Related data
    IReadOnlyList<RelatedNodeDto> Relations,
    IReadOnlyList<SourceDto> Sources,
    ProgressStatus ProgressStatus,
    DateTime? LastViewedAt,
    DateTime? CompletedAt,
    bool IsBookmarked,
    IReadOnlyList<JournalEntryDto> RelatedNotes);

public sealed record RelationDto(
    Guid Id,
    Guid SourceNodeId,
    string SourceNodeTitle,
    string SourceNodeType,
    Guid TargetNodeId,
    string TargetNodeTitle,
    string TargetNodeType,
    RelationType RelationType,
    string RelationTypeName,
    string Label);

public sealed record MapNodeDto(
    Guid Id,
    string Title,
    string NodeTypeName,
    DomainKind Domain,
    DifficultyLevel Difficulty,
    string EpistemicLabel,
    ProgressStatus ProgressStatus,
    bool IsFocused);

public sealed record MapEdgeDto(
    Guid Id,
    Guid SourceNodeId,
    Guid TargetNodeId,
    RelationType RelationType,
    string Label);

public sealed record MapGraphDto(
    IReadOnlyList<MapNodeDto> Nodes,
    IReadOnlyList<MapEdgeDto> Edges);

public sealed record EvidenceSummaryDto(
    Guid EvidenceNodeId,
    string Title,
    string Description,
    EvidenceStrength Strength,
    string StrengthName,
    RelationType RelationToHypothesis,
    string RelationLabel,
    IReadOnlyList<SourceDto> Sources);

public sealed record HypothesisComparisonItemDto(
    Guid Id,
    string Title,
    DomainKind Domain,
    string DomainName,
    DifficultyLevel Difficulty,
    string Claim,
    string UncertaintyNote,
    string FalsifiabilityNote,
    IReadOnlyList<EvidenceSummaryDto> SupportingEvidences,
    IReadOnlyList<EvidenceSummaryDto> ChallengingEvidences,
    IReadOnlyList<SourceDto> AllSources);

public sealed record HypothesisComparisonDto(
    HypothesisComparisonItemDto Left,
    HypothesisComparisonItemDto Right,
    IReadOnlyList<string> SharedSourceTitles,
    bool AreDirectlyAlternative);

public sealed record PathStepDto(
    int StepOrder,
    Guid NodeId,
    string NodeTitle,
    string NodeTypeName,
    DomainKind NodeDomain,
    DifficultyLevel NodeDifficulty,
    bool IsOptional,
    string Prompt,
    ProgressStatus ProgressStatus);

public sealed record PathSummaryDto(
    Guid Id,
    string Title,
    string Description,
    DomainKind? Domain,
    string DomainName,
    DifficultyLevel Difficulty,
    PathStatus Status,
    string StatusName,
    int EstimatedMinutes,
    string StrategyName,
    int TotalSteps,
    int CompletedSteps);

public sealed record PathDetailDto(
    Guid Id,
    string Title,
    string Description,
    DomainKind? Domain,
    string DomainName,
    DifficultyLevel Difficulty,
    PathStatus Status,
    string StatusName,
    int EstimatedMinutes,
    string StrategyName,
    IReadOnlyList<PathStepDto> Steps);

public sealed record BookmarkDto(
    Guid Id,
    Guid NodeId,
    string NodeTitle,
    string NodeTypeName,
    DomainKind Domain,
    string DomainName,
    ProgressStatus ProgressStatus,
    DateTime CreatedAt);

public sealed record JournalEntryDto(
    Guid Id,
    Guid? NodeId,
    string? NodeTitle,
    string Title,
    string Body,
    DateTime CreatedAt,
    DateTime UpdatedAt);

public sealed record DomainProgressDto(
    DomainKind Domain,
    string DomainName,
    int TotalNodes,
    int CompletedNodes,
    int InProgressNodes,
    double CompletionPercent);

public sealed record DiscoveryReportDto(
    string ProfileName,
    DateTime GeneratedAtUtc,
    int TotalNodes,
    int CompletedNodes,
    int InProgressNodes,
    int BookmarkCount,
    int JournalEntryCount,
    int TotalPaths,
    int CompletedPaths,
    IReadOnlyList<DomainProgressDto> DomainBreakdown,
    IReadOnlyList<NodeSummaryDto> CompletedNodeList,
    IReadOnlyList<PathSummaryDto> SavedPaths);

public sealed record NodeDependencySummary(
    Guid NodeId,
    string NodeTitle,
    int RelationCount,
    int PathStepCount,
    int ProgressCount,
    int BookmarkCount,
    int JournalCount,
    int EvidenceSourceCount);

// CRUD Command DTOs
public sealed record SaveNodeRequest(
    Guid? Id,
    string NodeType, // Question, Concept, Hypothesis, Evidence
    string Title,
    string Summary,
    DomainKind Domain,
    DifficultyLevel Difficulty,
    string? Tags,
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

public sealed record SaveRelationRequest(
    Guid? Id,
    Guid SourceNodeId,
    Guid TargetNodeId,
    RelationType RelationType,
    string? Label);

public sealed record SaveSourceRequest(
    Guid? Id,
    string Title,
    string AuthorOrOrganization,
    string Publisher,
    string Url,
    DateTime AccessedAtUtc,
    string? ReliabilityNote,
    DateTime? PublishedAtUtc = null);

public sealed record SavePathRequest(
    Guid? Id,
    string Title,
    string Description,
    DomainKind? Domain,
    DifficultyLevel Difficulty,
    int EstimatedMinutes,
    string? StrategyName,
    bool PublishImmediately,
    IReadOnlyList<SavePathStepRequest> Steps);

public sealed record SavePathStepRequest(
    Guid NodeId,
    string? Prompt,
    bool IsOptional);

// AI & User Preferences DTOs
public sealed record AiSettingsDto(
    string ProviderName,
    string ModelName,
    string ApiKey,
    int TimeoutSeconds = 30,
    bool IsDarkTheme = false)
{
    public bool HasApiKey => !string.IsNullOrWhiteSpace(ApiKey);
}

public sealed record AiConnectionTestResult(
    bool IsSuccess,
    string Message,
    string ModelUsed,
    long ElapsedMilliseconds);

public sealed record AiModelsListResult(
    bool IsSuccess,
    IReadOnlyList<string> Models,
    string Message);

public static class GeminiModelCatalog
{
    public const string DefaultModel = "gemini-3-flash-preview";
    public const string StableFallbackModel = "gemini-2.5-flash";

    public static readonly IReadOnlyList<string> CuratedModels = new[]
    {
        "gemini-3-flash-preview",
        "gemini-3.1-pro-preview",
        "gemini-2.5-flash"
    };

    /// <summary>
    /// Ensures a valid Gemini model ID and upgrades deprecated or non-chat model names to the latest default.
    /// </summary>
    public static string NormalizeOrUpgradeModel(string? modelName)
    {
        if (string.IsNullOrWhiteSpace(modelName))
            return DefaultModel;

        var trimmed = modelName.Trim();
        if (trimmed.StartsWith("gemini-1.", StringComparison.OrdinalIgnoreCase) ||
            trimmed.StartsWith("gemini-2.0", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Equals("gemini-pro", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("banana", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("image", StringComparison.OrdinalIgnoreCase) ||
            trimmed.Contains("embedding", StringComparison.OrdinalIgnoreCase))
        {
            return DefaultModel;
        }

        return trimmed;
    }
}

public sealed record AiConversationTurn(
    string Role, // "user" or "assistant"
    string Text,
    DateTime TimestampUtc);

public sealed record AiPromptContext(
    string NodeTitle,
    string NodeTypeName,
    string DomainName,
    string EpistemicBanner,
    string NodeSummary,
    string DetailedContent,
    IReadOnlyList<SourceDto> Sources,
    IReadOnlyList<string> RelatedTitles,
    string UserQuestion,
    IReadOnlyList<AiConversationTurn>? ConversationHistory = null);

public sealed record AiGeneratorResult(
    bool IsSuccess,
    string? GeneratedText,
    string? ErrorCode,
    string? UserFriendlyError,
    string ModelUsed);

public sealed record AiAnswer(
    bool IsSuccess,
    string Content,
    string ProviderName,
    string ModelName,
    string EpistemicDisclaimer,
    IReadOnlyList<SourceDto> ContextSources,
    string? ErrorCode = null,
    string? ErrorMessage = null);
