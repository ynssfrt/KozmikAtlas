using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;
using KozmikAtlas.Domain.Strategies;

namespace KozmikAtlas.Application.Services;

public sealed class ExplorationService
{
    private readonly IKnowledgeRepository _knowledgeRepo;
    private readonly IPersonalExplorationRepository _personalRepo;
    private readonly IReadOnlyList<IExplorationStrategy> _strategies;
    private readonly IAppLogger _logger;

    public ExplorationService(
        IKnowledgeRepository knowledgeRepo,
        IPersonalExplorationRepository personalRepo,
        IEnumerable<IExplorationStrategy> strategies,
        IAppLogger logger)
    {
        _knowledgeRepo = knowledgeRepo;
        _personalRepo = personalRepo;
        _strategies = strategies.ToList();
        _logger = logger;
    }

    public IReadOnlyList<IExplorationStrategy> GetAvailableStrategies() => _strategies;

    public async Task<NodeSummaryDto?> GetContinueExploringAsync(CancellationToken ct = default)
    {
        var nodes = await _knowledgeRepo.GetAllNodesAsync(ct);
        if (nodes.Count == 0)
            return null;

        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var progressList = await _personalRepo.GetAllProgressAsync(profile.Id, ct);
        var progressMap = progressList.ToDictionary(p => p.NodeId, p => p.Status);
        var bookmarkSet = (await _personalRepo.GetBookmarksAsync(profile.Id, ct)).Select(b => b.NodeId).ToHashSet();
        var nodeMap = nodes.ToDictionary(n => n.Id);

        // 1. Prefer most recently viewed InProgress node
        var recentInProgress = progressList
            .Where(p => p.Status == ProgressStatus.InProgress && nodeMap.ContainsKey(p.NodeId))
            .OrderByDescending(p => p.LastViewedAt ?? DateTime.MinValue)
            .FirstOrDefault();

        if (recentInProgress is not null)
            return MapSummary(nodeMap[recentInProgress.NodeId], progressMap, bookmarkSet);

        // 2. Otherwise first uncompleted starting QuestionNode
        var nextQuestion = nodes
            .OfType<QuestionNode>()
            .FirstOrDefault(q => progressMap.GetValueOrDefault(q.Id, ProgressStatus.NotStarted) != ProgressStatus.Completed);

        var chosen = (KnowledgeNode?)nextQuestion ?? nodes[0];
        return MapSummary(chosen, progressMap, bookmarkSet);
    }

    public async Task<NodeSummaryDto?> GetCuriositySparkAsync(Guid? excludeNodeId = null, CancellationToken ct = default)
    {
        var nodes = await _knowledgeRepo.GetAllNodesAsync(ct);
        if (nodes.Count == 0)
            return null;

        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var progressMap = (await _personalRepo.GetAllProgressAsync(profile.Id, ct))
            .ToDictionary(p => p.NodeId, p => p.Status);
        var bookmarkSet = (await _personalRepo.GetBookmarksAsync(profile.Id, ct)).Select(b => b.NodeId).ToHashSet();

        var pool = nodes
            .Where(n => (n is QuestionNode or HypothesisNode) &&
                        (!excludeNodeId.HasValue || n.Id != excludeNodeId.Value) &&
                        progressMap.GetValueOrDefault(n.Id, ProgressStatus.NotStarted) != ProgressStatus.Completed)
            .ToList();

        if (pool.Count == 0)
            pool = nodes.Where(n => !excludeNodeId.HasValue || n.Id != excludeNodeId.Value).ToList();
        if (pool.Count == 0)
            pool = nodes.ToList();

        var chosen = pool[Random.Shared.Next(pool.Count)];
        return MapSummary(chosen, progressMap, bookmarkSet);
    }

    public async Task<IReadOnlyList<DomainOverviewDto>> GetDomainOverviewsAsync(CancellationToken ct = default)
    {
        var nodes = await _knowledgeRepo.GetAllNodesAsync(ct);
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var progressList = await _personalRepo.GetAllProgressAsync(profile.Id, ct);
        var completedIds = progressList.Where(p => p.Status == ProgressStatus.Completed).Select(p => p.NodeId).ToHashSet();

        return Enum.GetValues<DomainKind>()
            .Select(d =>
            {
                var domainNodes = nodes.Where(n => n.Domain == d).ToList();
                return new DomainOverviewDto(
                    d,
                    d.ToDisplayName(),
                    GetDomainTagline(d),
                    domainNodes.Count,
                    domainNodes.OfType<QuestionNode>().Count(),
                    domainNodes.Count(n => completedIds.Contains(n.Id)));
            })
            .ToList();
    }

    public async Task<IReadOnlyList<NodeSummaryDto>> SearchNodesAsync(
        KnowledgeSearchCriteria criteria,
        CancellationToken ct = default)
    {
        var nodes = await _knowledgeRepo.SearchAsync(criteria, ct);
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var progressMap = (await _personalRepo.GetAllProgressAsync(profile.Id, ct))
            .ToDictionary(p => p.NodeId, p => p.Status);
        var bookmarkSet = (await _personalRepo.GetBookmarksAsync(profile.Id, ct))
            .Select(b => b.NodeId)
            .ToHashSet();

        return nodes.Select(n => MapSummary(n, progressMap, bookmarkSet)).ToList();
    }

    public async Task<NodeDetailDto?> GetNodeDetailAsync(Guid nodeId, bool markViewed = true, CancellationToken ct = default)
    {
        var node = await _knowledgeRepo.GetWithSourcesAsync(nodeId, ct);
        if (node is null)
            return null;

        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var progress = await _personalRepo.GetProgressAsync(profile.Id, nodeId, ct);
        if (markViewed)
        {
            if (progress is null)
            {
                progress = new NodeProgress(Guid.NewGuid(), profile.Id, nodeId);
                progress.MarkInProgress(DateTime.UtcNow);
                await _personalRepo.SaveProgressAsync(progress, ct);
            }
            else if (progress.Status == ProgressStatus.NotStarted)
            {
                progress.MarkInProgress(DateTime.UtcNow);
                await _personalRepo.SaveProgressAsync(progress, ct);
            }
        }

        var relations = await _knowledgeRepo.GetRelationsForNodeAsync(nodeId, ct);
        var sources = await _knowledgeRepo.GetSourcesForNodeAsync(nodeId, ct);
        var isBookmarked = await _personalRepo.IsBookmarkedAsync(profile.Id, nodeId, ct);
        var journalEntries = await _personalRepo.GetJournalEntriesAsync(profile.Id, nodeId, ct);

        var relatedDtos = new List<RelatedNodeDto>();
        foreach (var rel in relations)
        {
            var isOutgoing = rel.SourceNodeId == nodeId;
            var other = isOutgoing ? rel.TargetNode : rel.SourceNode;
            if (other is null)
                continue;

            relatedDtos.Add(new RelatedNodeDto(
                rel.Id,
                other.Id,
                other.Title,
                other.NodeTypeName,
                other.Domain,
                rel.RelationType,
                rel.RelationType.ToDisplayName(),
                rel.Label,
                isOutgoing));
        }

        var sourceDtos = BuildSourceDtos(node, sources);

        var q = node as QuestionNode;
        var c = node as ConceptNode;
        var h = node as HypothesisNode;
        var e = node as EvidenceNode;

        return new NodeDetailDto(
            node.Id,
            node.Title,
            node.Summary,
            node.NodeTypeName,
            node.Domain,
            node.Domain.ToDisplayName(),
            node.Difficulty,
            node.Difficulty.ToDisplayName(),
            node.EpistemicStatus,
            node.GetEpistemicBanner(),
            node.GetDisplaySummary(),
            node.Tags,
            node.CreatedAt,
            node.UpdatedAt,
            q?.QuestionText,
            q?.LearningObjective,
            q?.WhatWeKnow,
            q?.WhatWeDoNotKnow,
            c?.Definition,
            c?.KeyTakeaway,
            h?.Claim,
            h?.UncertaintyNote,
            h?.FalsifiabilityNote,
            e?.EvidenceDescription,
            e?.Strength,
            e?.MethodologyNote,
            relatedDtos,
            sourceDtos,
            progress?.Status ?? ProgressStatus.NotStarted,
            progress?.LastViewedAt,
            progress?.CompletedAt,
            isBookmarked,
            journalEntries.Select(j => new JournalEntryDto(
                j.Id, j.NodeId, node.Title, j.Title, j.Body, j.CreatedAt, j.UpdatedAt)).ToList());
    }

    public async Task<MapGraphDto> GetKnowledgeMapAsync(
        DomainKind? domainFilter = null,
        Guid? focusNodeId = null,
        bool focusNeighborhoodOnly = false,
        CancellationToken ct = default)
    {
        var allNodes = await _knowledgeRepo.GetAllNodesAsync(ct);
        var allRelations = await _knowledgeRepo.GetAllRelationsAsync(ct);
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var progressMap = (await _personalRepo.GetAllProgressAsync(profile.Id, ct))
            .ToDictionary(p => p.NodeId, p => p.Status);

        var selectedNodes = allNodes.AsEnumerable();
        if (domainFilter.HasValue)
            selectedNodes = selectedNodes.Where(n => n.Domain == domainFilter.Value);

        var nodeList = selectedNodes.ToList();
        var nodeIdSet = nodeList.Select(n => n.Id).ToHashSet();

        if (focusNodeId.HasValue && focusNeighborhoodOnly)
        {
            var neighborIds = new HashSet<Guid> { focusNodeId.Value };
            foreach (var rel in allRelations)
            {
                if (rel.SourceNodeId == focusNodeId.Value)
                    neighborIds.Add(rel.TargetNodeId);
                else if (rel.TargetNodeId == focusNodeId.Value)
                    neighborIds.Add(rel.SourceNodeId);
            }

            // Include 2-hop for richer neighborhood if small
            if (neighborIds.Count < 6)
            {
                var firstHop = neighborIds.ToList();
                foreach (var rel in allRelations)
                {
                    if (firstHop.Contains(rel.SourceNodeId))
                        neighborIds.Add(rel.TargetNodeId);
                    else if (firstHop.Contains(rel.TargetNodeId))
                        neighborIds.Add(rel.SourceNodeId);
                }
            }

            nodeList = allNodes.Where(n => neighborIds.Contains(n.Id)).ToList();
            nodeIdSet = nodeList.Select(n => n.Id).ToHashSet();
        }

        var edges = allRelations
            .Where(r => nodeIdSet.Contains(r.SourceNodeId) && nodeIdSet.Contains(r.TargetNodeId))
            .Select(r => new MapEdgeDto(r.Id, r.SourceNodeId, r.TargetNodeId, r.RelationType, r.Label))
            .ToList();

        var mapNodes = nodeList.Select(n => new MapNodeDto(
            n.Id,
            n.Title,
            n.NodeTypeName,
            n.Domain,
            n.Difficulty,
            n.EpistemicStatus.ToDisplayName(),
            progressMap.GetValueOrDefault(n.Id, ProgressStatus.NotStarted),
            focusNodeId.HasValue && n.Id == focusNodeId.Value)).ToList();

        return new MapGraphDto(mapNodes, edges);
    }

    public async Task<IReadOnlyList<NodeSummaryDto>> GetHypothesesAsync(DomainKind? domain = null, CancellationToken ct = default)
    {
        return await SearchNodesAsync(new KnowledgeSearchCriteria(Domain: domain, NodeType: "Hipotez"), ct);
    }

    public async Task<OperationResult<HypothesisComparisonDto>> CompareHypothesesAsync(
        Guid leftHypothesisId,
        Guid rightHypothesisId,
        CancellationToken ct = default)
    {
        if (leftHypothesisId == Guid.Empty || rightHypothesisId == Guid.Empty)
            return OperationResult<HypothesisComparisonDto>.Fail("Karşılaştırma için iki hipotez seçilmelidir.");
        if (leftHypothesisId == rightHypothesisId)
            return OperationResult<HypothesisComparisonDto>.Fail("Lütfen karşılaştırmak için iki farklı hipotez seçin.");

        var allNodes = await _knowledgeRepo.GetAllNodesAsync(ct);
        var allRelations = await _knowledgeRepo.GetAllRelationsAsync(ct);

        var leftNode = allNodes.FirstOrDefault(n => n.Id == leftHypothesisId) as HypothesisNode;
        var rightNode = allNodes.FirstOrDefault(n => n.Id == rightHypothesisId) as HypothesisNode;

        if (leftNode is null || rightNode is null)
            return OperationResult<HypothesisComparisonDto>.Fail("Seçilen kayıtlardan biri geçerli bir hipotez düğümü değil.");

        var leftItem = await BuildComparisonItemAsync(leftNode, allNodes, allRelations, ct);
        var rightItem = await BuildComparisonItemAsync(rightNode, allNodes, allRelations, ct);

        var leftSourceTitles = leftItem.AllSources.Select(s => s.Title).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var sharedSources = rightItem.AllSources
            .Where(s => leftSourceTitles.Contains(s.Title))
            .Select(s => s.Title)
            .Distinct()
            .ToList();

        var areDirectlyAlternative = allRelations.Any(r =>
            r.RelationType == RelationType.Alternatiftir &&
            ((r.SourceNodeId == leftHypothesisId && r.TargetNodeId == rightHypothesisId) ||
             (r.SourceNodeId == rightHypothesisId && r.TargetNodeId == leftHypothesisId)));

        return OperationResult<HypothesisComparisonDto>.Ok(
            new HypothesisComparisonDto(leftItem, rightItem, sharedSources, areDirectlyAlternative));
    }

    public async Task<OperationResult<PathDetailDto>> GenerateDraftPathAsync(
        string strategyKey,
        ExplorationPreferences preferences,
        CancellationToken ct = default)
    {
        try
        {
            var strategy = _strategies.FirstOrDefault(s =>
                string.Equals(s.Key, strategyKey, StringComparison.OrdinalIgnoreCase))
                ?? _strategies.FirstOrDefault();

            if (strategy is null)
                return OperationResult<PathDetailDto>.Fail("Kullanılabilir rota stratejisi bulunamadı.");

            var nodes = await _knowledgeRepo.GetAllNodesAsync(ct);
            var relations = await _knowledgeRepo.GetAllRelationsAsync(ct);
            var draft = strategy.BuildPath(nodes, relations, preferences);

            var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
            var progressMap = (await _personalRepo.GetAllProgressAsync(profile.Id, ct))
                .ToDictionary(p => p.NodeId, p => p.Status);
            var nodeMap = nodes.ToDictionary(n => n.Id);

            return OperationResult<PathDetailDto>.Ok(
                MapPathDetail(draft, nodeMap, progressMap),
                $"'{strategy.Name}' ile {draft.Steps.Count} adımlı rota taslağı oluşturuldu.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<PathDetailDto>.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Rota taslağı üretilirken hata oluştu.", ex);
            return OperationResult<PathDetailDto>.Fail("Rota üretilirken beklenmeyen bir hata oluştu.");
        }
    }

    public async Task<IReadOnlyList<PathSummaryDto>> GetAllPathsAsync(CancellationToken ct = default)
    {
        var paths = await _knowledgeRepo.GetAllPathsAsync(ct);
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var completedIds = (await _personalRepo.GetAllProgressAsync(profile.Id, ct))
            .Where(p => p.Status == ProgressStatus.Completed)
            .Select(p => p.NodeId)
            .ToHashSet();

        return paths.Select(p => new PathSummaryDto(
            p.Id,
            p.Title,
            p.Description,
            p.Domain,
            p.Domain?.ToDisplayName() ?? "Karma / Tüm Alanlar",
            p.Difficulty,
            p.Status,
            p.Status.ToDisplayName(),
            p.EstimatedMinutes,
            p.StrategyName,
            p.Steps.Count,
            p.Steps.Count(s => completedIds.Contains(s.NodeId)))).ToList();
    }

    public async Task<PathDetailDto?> GetPathDetailAsync(Guid pathId, CancellationToken ct = default)
    {
        var path = await _knowledgeRepo.GetPathByIdAsync(pathId, ct);
        if (path is null)
            return null;

        var nodes = await _knowledgeRepo.GetAllNodesAsync(ct);
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var progressMap = (await _personalRepo.GetAllProgressAsync(profile.Id, ct))
            .ToDictionary(p => p.NodeId, p => p.Status);

        return MapPathDetail(path, nodes.ToDictionary(n => n.Id), progressMap);
    }

    private async Task<HypothesisComparisonItemDto> BuildComparisonItemAsync(
        HypothesisNode hypothesis,
        IReadOnlyList<KnowledgeNode> allNodes,
        IReadOnlyList<KnowledgeRelation> allRelations,
        CancellationToken ct)
    {
        var nodeMap = allNodes.ToDictionary(n => n.Id);
        var supporting = new List<EvidenceSummaryDto>();
        var challenging = new List<EvidenceSummaryDto>();
        var allSources = new Dictionary<Guid, SourceDto>();

        var connectedRelations = allRelations
            .Where(r => r.SourceNodeId == hypothesis.Id || r.TargetNodeId == hypothesis.Id)
            .ToList();

        foreach (var rel in connectedRelations)
        {
            var otherId = rel.SourceNodeId == hypothesis.Id ? rel.TargetNodeId : rel.SourceNodeId;
            if (!nodeMap.TryGetValue(otherId, out var otherNode) || otherNode is not EvidenceNode evidence)
                continue;

            var sources = await _knowledgeRepo.GetSourcesForNodeAsync(evidence.Id, ct);
            var sourceDtos = sources.Select(s => new SourceDto(
                s.Id, s.Title, s.AuthorOrOrganization, s.Publisher, s.Url,
                s.PublishedAt, s.AccessedAt, s.ReliabilityNote)).ToList();

            foreach (var s in sourceDtos)
                allSources[s.Id] = s;

            var summary = new EvidenceSummaryDto(
                evidence.Id,
                evidence.Title,
                evidence.EvidenceDescription,
                evidence.Strength,
                evidence.Strength.ToDisplayName(),
                rel.RelationType,
                rel.Label,
                sourceDtos);

            if (rel.RelationType == RelationType.Sorgular)
                challenging.Add(summary);
            else
                supporting.Add(summary);
        }

        return new HypothesisComparisonItemDto(
            hypothesis.Id,
            hypothesis.Title,
            hypothesis.Domain,
            hypothesis.Domain.ToDisplayName(),
            hypothesis.Difficulty,
            hypothesis.Claim,
            hypothesis.UncertaintyNote,
            hypothesis.FalsifiabilityNote,
            supporting,
            challenging,
            allSources.Values.ToList());
    }

    private static List<SourceDto> BuildSourceDtos(KnowledgeNode node, IReadOnlyList<Source> sources)
    {
        var noteBySourceId = new Dictionary<Guid, string>();
        if (node is EvidenceNode evidence)
        {
            foreach (var es in evidence.EvidenceSources)
                noteBySourceId[es.SourceId] = es.Note;
        }

        return sources.Select(s => new SourceDto(
            s.Id,
            s.Title,
            s.AuthorOrOrganization,
            s.Publisher,
            s.Url,
            s.PublishedAt,
            s.AccessedAt,
            s.ReliabilityNote,
            noteBySourceId.GetValueOrDefault(s.Id))).ToList();
    }

    private static NodeSummaryDto MapSummary(
        KnowledgeNode n,
        IReadOnlyDictionary<Guid, ProgressStatus> progressMap,
        IReadOnlySet<Guid> bookmarkSet)
    {
        return new NodeSummaryDto(
            n.Id,
            n.Title,
            n.NodeTypeName,
            n.Domain,
            n.Domain.ToDisplayName(),
            n.Difficulty,
            n.Difficulty.ToDisplayName(),
            n.EpistemicStatus,
            n.EpistemicStatus.ToDisplayName(),
            n.Summary,
            n.GetDisplaySummary(),
            n.Tags,
            progressMap.GetValueOrDefault(n.Id, ProgressStatus.NotStarted),
            bookmarkSet.Contains(n.Id));
    }

    private static PathDetailDto MapPathDetail(
        ExplorationPath path,
        IReadOnlyDictionary<Guid, KnowledgeNode> nodeMap,
        IReadOnlyDictionary<Guid, ProgressStatus> progressMap)
    {
        var steps = path.Steps
            .OrderBy(s => s.StepOrder)
            .Select(s =>
            {
                var hasNode = nodeMap.TryGetValue(s.NodeId, out var node);
                return new PathStepDto(
                    s.StepOrder,
                    s.NodeId,
                    hasNode ? node!.Title : "(Silinmiş düğüm)",
                    hasNode ? node!.NodeTypeName : "-",
                    hasNode ? node!.Domain : DomainKind.Evren,
                    hasNode ? node!.Difficulty : DifficultyLevel.Baslangic,
                    s.IsOptional,
                    s.Prompt,
                    progressMap.GetValueOrDefault(s.NodeId, ProgressStatus.NotStarted));
            })
            .ToList();

        return new PathDetailDto(
            path.Id,
            path.Title,
            path.Description,
            path.Domain,
            path.Domain?.ToDisplayName() ?? "Karma / Tüm Alanlar",
            path.Difficulty,
            path.Status,
            path.Status.ToDisplayName(),
            path.EstimatedMinutes,
            path.StrategyName,
            steps);
    }

    private static string GetDomainTagline(DomainKind domain) => domain switch
    {
        DomainKind.Evren => "Zamanın kökeni, karanlık kozmos ve fizik yasalarının sınırları",
        DomainKind.Yasam => "Cansız kimyadan canlılığa, evrim ve evrende başka yaşam arayışı",
        DomainKind.Bilinc => "Öznel deneyim, sinir ağları ve zihnin doğası",
        DomainKind.InsanliginGelecegi => "Yapay zekâ, gezegenler arası gelecek ve uygarlık ölçeği",
        _ => string.Empty
    };
}
