using System.Text.Json;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Events;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;
using KozmikAtlas.Domain.Factories;

namespace KozmikAtlas.Application.Services;

public sealed record ContentPackageImportSummary(
    int AddedNodes,
    int SkippedNodes,
    int AddedSources,
    int SkippedSources,
    int AddedRelations,
    int SkippedRelations);

public sealed class ContentPackageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly IKnowledgeRepository _repo;
    private readonly IKnowledgeNodeFactory _nodeFactory;
    private readonly IExplorationEventPublisher _eventPublisher;
    private readonly IAppLogger _logger;

    public ContentPackageService(
        IKnowledgeRepository repo,
        IKnowledgeNodeFactory nodeFactory,
        IExplorationEventPublisher eventPublisher,
        IAppLogger logger)
    {
        _repo = repo;
        _nodeFactory = nodeFactory;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<string> ExportPackageJsonAsync(DomainKind? domainFilter = null, CancellationToken ct = default)
    {
        var allNodes = await _repo.GetAllNodesAsync(ct);
        var filteredNodes = domainFilter.HasValue
            ? allNodes.Where(n => n.Domain == domainFilter.Value).ToList()
            : allNodes.ToList();

        var nodeIds = filteredNodes.Select(n => n.Id).ToHashSet();
        var allRelations = await _repo.GetAllRelationsAsync(ct);
        var relations = allRelations
            .Where(r => nodeIds.Contains(r.SourceNodeId) && nodeIds.Contains(r.TargetNodeId))
            .ToList();

        var sources = await _repo.GetAllSourcesAsync(ct);
        var nodeTitleById = filteredNodes.ToDictionary(n => n.Id, n => n.Title);

        var package = new AtlasContentPackage(
            SchemaVersion: "1.0",
            ExportedAtUtc: DateTime.UtcNow,
            DomainFilter: domainFilter?.ToDisplayName() ?? "Tüm Alanlar",
            Nodes: filteredNodes.Select(MapNode).ToList(),
            Sources: sources.Select(s => new ExportedSource(
                s.Title, s.AuthorOrOrganization, s.Publisher, s.Url,
                s.AccessedAt, s.ReliabilityNote, s.PublishedAt)).ToList(),
            Relations: relations.Select(r => new ExportedRelation(
                nodeTitleById[r.SourceNodeId],
                nodeTitleById[r.TargetNodeId],
                r.RelationType,
                r.Label)).ToList());

        return JsonSerializer.Serialize(package, JsonOptions);
    }

    public async Task<OperationResult<ContentPackageImportSummary>> ImportPackageJsonAsync(
        string json,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(json))
            return OperationResult<ContentPackageImportSummary>.Fail("İçe aktarılacak JSON içeriği boş.");

        AtlasContentPackage? package;
        try
        {
            package = JsonSerializer.Deserialize<AtlasContentPackage>(json, JsonOptions);
        }
        catch (JsonException)
        {
            return OperationResult<ContentPackageImportSummary>.Fail("Geçersiz JSON dosya biçimi. Lütfen geçerli bir Kozmik Atlas içerik paketi seçin.");
        }

        if (package is null || (package.Nodes.Count == 0 && package.Sources.Count == 0))
            return OperationResult<ContentPackageImportSummary>.Fail("JSON paketi içinde içe aktarılacak düğüm veya kaynak bulunamadı.");

        try
        {
            var existingNodes = (await _repo.GetAllNodesAsync(ct)).ToList();
            var nodeByTitle = existingNodes.ToDictionary(n => n.Title.Trim(), n => n, StringComparer.OrdinalIgnoreCase);

            var addedNodes = 0;
            var skippedNodes = 0;
            foreach (var item in package.Nodes)
            {
                var key = (item.Title ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(key) || nodeByTitle.ContainsKey(key))
                {
                    skippedNodes++;
                    continue;
                }

                var created = _nodeFactory.Create(new KnowledgeNodeCreationSpec(
                    item.NodeType,
                    key,
                    item.Summary,
                    item.Domain,
                    item.Difficulty,
                    item.Tags,
                    item.QuestionText,
                    item.LearningObjective,
                    item.WhatWeKnow,
                    item.WhatWeDoNotKnow,
                    item.Definition,
                    item.KeyTakeaway,
                    item.Claim,
                    item.UncertaintyNote,
                    item.FalsifiabilityNote,
                    item.EvidenceDescription,
                    item.EvidenceStrength,
                    item.MethodologyNote));

                await _repo.AddNodeAsync(created, ct);
                nodeByTitle[created.Title] = created;
                addedNodes++;
            }

            var existingSources = (await _repo.GetAllSourcesAsync(ct))
                .Select(s => s.Url.Trim())
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var addedSources = 0;
            var skippedSources = 0;
            foreach (var s in package.Sources)
            {
                var urlKey = (s.Url ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(urlKey) || existingSources.Contains(urlKey))
                {
                    skippedSources++;
                    continue;
                }

                var createdSrc = new Source(
                    Guid.NewGuid(),
                    s.Title,
                    s.AuthorOrOrganization,
                    s.Publisher,
                    urlKey,
                    s.AccessedAtUtc,
                    s.ReliabilityNote,
                    s.PublishedAtUtc);

                await _repo.AddSourceAsync(createdSrc, ct);
                existingSources.Add(createdSrc.Url);
                addedSources++;
            }

            var addedRelations = 0;
            var skippedRelations = 0;
            foreach (var r in package.Relations)
            {
                if (!nodeByTitle.TryGetValue(r.SourceTitle.Trim(), out var src) ||
                    !nodeByTitle.TryGetValue(r.TargetTitle.Trim(), out var dst) ||
                    src.Id == dst.Id)
                {
                    skippedRelations++;
                    continue;
                }

                if (await _repo.RelationExistsAsync(src.Id, dst.Id, r.RelationType, null, ct))
                {
                    skippedRelations++;
                    continue;
                }

                await _repo.AddRelationAsync(new KnowledgeRelation(
                    Guid.NewGuid(), src.Id, dst.Id, r.RelationType, r.Label), ct);
                addedRelations++;
            }

            var summary = new ContentPackageImportSummary(
                addedNodes, skippedNodes, addedSources, skippedSources, addedRelations, skippedRelations);

            _eventPublisher.Publish(new KnowledgeNodeMutatedEvent(
                Guid.Empty,
                $"JSON Paketi (+{addedNodes} düğüm, +{addedSources} kaynak, +{addedRelations} ilişki)",
                "içe aktarıldı",
                DateTime.UtcNow));

            return OperationResult<ContentPackageImportSummary>.Ok(
                summary,
                $"İçe aktarma tamamlandı: {addedNodes} yeni düğüm, {addedSources} yeni kaynak, {addedRelations} yeni ilişki eklendi ({skippedNodes} mevcut düğüm korundu).");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<ContentPackageImportSummary>.Fail($"Paket doğrulama hatası: {ex.Message}");
        }
        catch (Exception ex)
        {
            _logger.Error("JSON içerik paketi içe aktarılırken hata oluştu.", ex);
            return OperationResult<ContentPackageImportSummary>.Fail("İçerik paketi içe aktarılırken beklenmeyen bir hata oluştu.");
        }
    }

    private static ExportedNode MapNode(KnowledgeNode n)
    {
        var q = n as QuestionNode;
        var c = n as ConceptNode;
        var h = n as HypothesisNode;
        var e = n as EvidenceNode;

        return new ExportedNode(
            n.NodeTypeName,
            n.Title,
            n.Summary,
            n.Domain,
            n.Difficulty,
            n.Tags,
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
            e?.MethodologyNote);
    }

    private sealed record AtlasContentPackage(
        string SchemaVersion,
        DateTime ExportedAtUtc,
        string DomainFilter,
        List<ExportedNode> Nodes,
        List<ExportedSource> Sources,
        List<ExportedRelation> Relations);

    private sealed record ExportedNode(
        string NodeType,
        string Title,
        string Summary,
        DomainKind Domain,
        DifficultyLevel Difficulty,
        string Tags,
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
        string? MethodologyNote);

    private sealed record ExportedSource(
        string Title,
        string AuthorOrOrganization,
        string Publisher,
        string Url,
        DateTime AccessedAtUtc,
        string ReliabilityNote,
        DateTime? PublishedAtUtc);

    private sealed record ExportedRelation(
        string SourceTitle,
        string TargetTitle,
        RelationType RelationType,
        string Label);
}
