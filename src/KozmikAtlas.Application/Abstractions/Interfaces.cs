using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Domain.Entities;

namespace KozmikAtlas.Application.Abstractions;

public interface IKnowledgeRepository
{
    Task<IReadOnlyList<KnowledgeNode>> GetAllNodesAsync(CancellationToken ct = default);
    Task<KnowledgeNode?> GetNodeByIdAsync(Guid id, CancellationToken ct = default);
    Task<KnowledgeNode?> GetWithSourcesAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeNode>> SearchAsync(KnowledgeSearchCriteria criteria, CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeRelation>> GetAllRelationsAsync(CancellationToken ct = default);
    Task<IReadOnlyList<KnowledgeRelation>> GetRelationsForNodeAsync(Guid nodeId, CancellationToken ct = default);
    Task<IReadOnlyList<Source>> GetAllSourcesAsync(CancellationToken ct = default);
    Task<Source?> GetSourceByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Source>> GetSourcesForNodeAsync(Guid nodeId, CancellationToken ct = default);
    Task<IReadOnlyList<ExplorationPath>> GetAllPathsAsync(CancellationToken ct = default);
    Task<ExplorationPath?> GetPathByIdAsync(Guid id, CancellationToken ct = default);

    Task AddNodeAsync(KnowledgeNode node, CancellationToken ct = default);
    Task UpdateNodeAsync(KnowledgeNode node, CancellationToken ct = default);
    Task<NodeDependencySummary> GetNodeDependenciesAsync(Guid nodeId, CancellationToken ct = default);
    Task DeleteNodeAsync(Guid nodeId, CancellationToken ct = default);

    Task AddRelationAsync(KnowledgeRelation relation, CancellationToken ct = default);
    Task UpdateRelationAsync(KnowledgeRelation relation, CancellationToken ct = default);
    Task DeleteRelationAsync(Guid relationId, CancellationToken ct = default);
    Task<bool> RelationExistsAsync(Guid sourceNodeId, Guid targetNodeId, Domain.Enums.RelationType relationType, Guid? excludeId = null, CancellationToken ct = default);

    Task AddSourceAsync(Source source, CancellationToken ct = default);
    Task UpdateSourceAsync(Source source, CancellationToken ct = default);
    Task DeleteSourceAsync(Guid sourceId, CancellationToken ct = default);
    Task LinkSourceToEvidenceAsync(Guid evidenceNodeId, Guid sourceId, string? note, CancellationToken ct = default);
    Task UnlinkSourceFromEvidenceAsync(Guid evidenceNodeId, Guid sourceId, CancellationToken ct = default);

    Task SavePathAsync(ExplorationPath path, CancellationToken ct = default);
    Task UpdatePathAsync(ExplorationPath path, CancellationToken ct = default);
    Task DeletePathAsync(Guid pathId, CancellationToken ct = default);
}

public interface IPersonalExplorationRepository
{
    Task<ExplorerProfile> GetOrCreateDefaultProfileAsync(CancellationToken ct = default);
    Task UpdateProfileNameAsync(Guid profileId, string newDisplayName, CancellationToken ct = default);
    Task<IReadOnlyList<NodeProgress>> GetAllProgressAsync(Guid profileId, CancellationToken ct = default);
    Task<NodeProgress?> GetProgressAsync(Guid profileId, Guid nodeId, CancellationToken ct = default);
    Task SaveProgressAsync(NodeProgress progress, CancellationToken ct = default);

    Task<IReadOnlyList<Bookmark>> GetBookmarksAsync(Guid profileId, CancellationToken ct = default);
    Task<bool> IsBookmarkedAsync(Guid profileId, Guid nodeId, CancellationToken ct = default);
    Task AddBookmarkAsync(Bookmark bookmark, CancellationToken ct = default);
    Task RemoveBookmarkAsync(Guid profileId, Guid nodeId, CancellationToken ct = default);

    Task<IReadOnlyList<JournalEntry>> GetJournalEntriesAsync(Guid profileId, Guid? nodeId = null, CancellationToken ct = default);
    Task<JournalEntry?> GetJournalEntryByIdAsync(Guid entryId, CancellationToken ct = default);
    Task AddJournalEntryAsync(JournalEntry entry, CancellationToken ct = default);
    Task UpdateJournalEntryAsync(JournalEntry entry, CancellationToken ct = default);
    Task DeleteJournalEntryAsync(Guid entryId, CancellationToken ct = default);
}

public interface IAiGuide
{
    Task<AiAnswer> ExplainAsync(
        Guid nodeId,
        string userQuestion,
        CancellationToken cancellationToken = default);

    Task<AiAnswer> ExplainWithHistoryAsync(
        Guid nodeId,
        string userQuestion,
        IReadOnlyList<AiConversationTurn> conversationHistory,
        CancellationToken cancellationToken = default);

    Task<AiAnswer> SynthesizeHypothesesAsync(
        Guid leftHypothesisId,
        Guid rightHypothesisId,
        CancellationToken cancellationToken = default);
}

public interface IAiTextGenerator
{
    string ProviderName { get; }

    Task<AiGeneratorResult> GenerateAsync(
        AiPromptContext context,
        CancellationToken cancellationToken = default);

    Task<AiConnectionTestResult> TestConnectionAsync(
        AiSettingsDto settingsToTest,
        CancellationToken cancellationToken = default);

    Task<AiModelsListResult> ListAvailableModelsAsync(
        string apiKey,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiModelsListResult(true, GeminiModelCatalog.CuratedModels, "Önerilen Gemini modelleri listelendi."));
}

public interface IUserSettingsStore
{
    Task<AiSettingsDto> LoadAiSettingsAsync(CancellationToken ct = default);
    Task SaveAiSettingsAsync(AiSettingsDto settings, CancellationToken ct = default);
    string GetSettingsFilePath();
    string GetDatabaseFilePath();
    string GetLogsDirectoryPath();
}

public interface IDatabaseBackupService
{
    Task<OperationResult> BackupToFileAsync(string destinationFilePath, CancellationToken ct = default);
    Task<OperationResult> RestoreFromFileAsync(string sourceFilePath, CancellationToken ct = default);
}

public interface IAppLogger
{
    void Info(string message);
    void Warn(string message);
    void Error(string message, Exception? ex = null);
}
