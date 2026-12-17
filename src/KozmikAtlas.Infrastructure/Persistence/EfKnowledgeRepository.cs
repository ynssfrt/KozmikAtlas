using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace KozmikAtlas.Infrastructure.Persistence;

public sealed class EfKnowledgeRepository : IKnowledgeRepository
{
    private readonly IDbContextFactory<AtlasDbContext> _factory;

    public EfKnowledgeRepository(IDbContextFactory<AtlasDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<IReadOnlyList<KnowledgeNode>> GetAllNodesAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var nodes = await db.KnowledgeNodes.AsNoTracking().OrderBy(n => n.Domain).ThenBy(n => n.Title).ToListAsync(ct);

        // Attach evidence source counts for polymorphic GetDisplaySummary() accuracy
        var esLinks = await db.EvidenceSources.AsNoTracking().ToListAsync(ct);
        var byEvidence = esLinks.GroupBy(es => es.EvidenceNodeId).ToDictionary(g => g.Key, g => g.ToList());
        foreach (var ev in nodes.OfType<EvidenceNode>())
        {
            if (byEvidence.TryGetValue(ev.Id, out var list))
            {
                foreach (var item in list)
                    ev.EvidenceSources.Add(item);
            }
        }

        return nodes;
    }

    public async Task<KnowledgeNode?> GetNodeByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.KnowledgeNodes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id, ct);
    }

    public async Task<KnowledgeNode?> GetWithSourcesAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var node = await db.KnowledgeNodes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == id, ct);
        if (node is EvidenceNode evidence)
        {
            var links = await db.EvidenceSources
                .AsNoTracking()
                .Include(es => es.Source)
                .Where(es => es.EvidenceNodeId == id)
                .ToListAsync(ct);
            foreach (var link in links)
                evidence.EvidenceSources.Add(link);
        }

        return node;
    }

    public async Task<IReadOnlyList<KnowledgeNode>> SearchAsync(KnowledgeSearchCriteria criteria, CancellationToken ct = default)
    {
        var all = await GetAllNodesAsync(ct);
        IEnumerable<KnowledgeNode> query = all;

        if (criteria.Domain.HasValue)
            query = query.Where(n => n.Domain == criteria.Domain.Value);

        if (criteria.Difficulty.HasValue)
            query = query.Where(n => n.Difficulty == criteria.Difficulty.Value);

        if (!string.IsNullOrWhiteSpace(criteria.NodeType) &&
            !string.Equals(criteria.NodeType, "Tümü", StringComparison.OrdinalIgnoreCase))
        {
            var t = criteria.NodeType.Trim();
            query = query.Where(n =>
                string.Equals(n.NodeTypeName, t, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(n.GetType().Name, t, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Tag))
        {
            var tag = criteria.Tag.Trim();
            query = query.Where(n => n.Tags.Contains(tag, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(criteria.Query))
        {
            var q = criteria.Query.Trim();
            query = query.Where(n =>
                n.Title.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                n.Summary.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                n.Tags.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                n.GetDisplaySummary().Contains(q, StringComparison.OrdinalIgnoreCase));
        }

        return query.ToList();
    }

    public async Task<IReadOnlyList<KnowledgeRelation>> GetAllRelationsAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.KnowledgeRelations
            .AsNoTracking()
            .Include(r => r.SourceNode)
            .Include(r => r.TargetNode)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<KnowledgeRelation>> GetRelationsForNodeAsync(Guid nodeId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.KnowledgeRelations
            .AsNoTracking()
            .Include(r => r.SourceNode)
            .Include(r => r.TargetNode)
            .Where(r => r.SourceNodeId == nodeId || r.TargetNodeId == nodeId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Source>> GetAllSourcesAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Sources.AsNoTracking().OrderBy(s => s.Title).ToListAsync(ct);
    }

    public async Task<Source?> GetSourceByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Sources.AsNoTracking().FirstOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<IReadOnlyList<Source>> GetSourcesForNodeAsync(Guid nodeId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);

        // Direct sources (if EvidenceNode)
        var directSources = await db.EvidenceSources
            .AsNoTracking()
            .Where(es => es.EvidenceNodeId == nodeId)
            .Include(es => es.Source)
            .Select(es => es.Source!)
            .ToListAsync(ct);

        if (directSources.Count > 0)
            return directSources.DistinctBy(s => s.Id).OrderBy(s => s.Title).ToList();

        // Connected 1-hop or 2-hop EvidenceNode sources so every Question/Concept/Hypothesis displays verifiable sources
        var firstHopIds = await db.KnowledgeRelations
            .AsNoTracking()
            .Where(r => r.SourceNodeId == nodeId || r.TargetNodeId == nodeId)
            .Select(r => r.SourceNodeId == nodeId ? r.TargetNodeId : r.SourceNodeId)
            .Distinct()
            .ToListAsync(ct);

        var candidateIds = new HashSet<Guid>(firstHopIds);

        var indirectSources = await db.EvidenceSources
            .AsNoTracking()
            .Where(es => candidateIds.Contains(es.EvidenceNodeId))
            .Include(es => es.Source)
            .Select(es => es.Source!)
            .ToListAsync(ct);

        if (indirectSources.Count == 0 && firstHopIds.Count > 0)
        {
            var secondHopIds = await db.KnowledgeRelations
                .AsNoTracking()
                .Where(r => firstHopIds.Contains(r.SourceNodeId) || firstHopIds.Contains(r.TargetNodeId))
                .Select(r => firstHopIds.Contains(r.SourceNodeId) ? r.TargetNodeId : r.SourceNodeId)
                .Distinct()
                .ToListAsync(ct);

            foreach (var id in secondHopIds)
                candidateIds.Add(id);

            indirectSources = await db.EvidenceSources
                .AsNoTracking()
                .Where(es => candidateIds.Contains(es.EvidenceNodeId))
                .Include(es => es.Source)
                .Select(es => es.Source!)
                .ToListAsync(ct);
        }

        return indirectSources.DistinctBy(s => s.Id).OrderBy(s => s.Title).ToList();
    }

    public async Task<IReadOnlyList<ExplorationPath>> GetAllPathsAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.ExplorationPaths
            .AsNoTracking()
            .Include(p => p.Steps)
            .OrderBy(p => p.Status)
            .ThenBy(p => p.Title)
            .ToListAsync(ct);
    }

    public async Task<ExplorationPath?> GetPathByIdAsync(Guid id, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.ExplorationPaths
            .AsNoTracking()
            .Include(p => p.Steps)
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task AddNodeAsync(KnowledgeNode node, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.KnowledgeNodes.Add(node);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateNodeAsync(KnowledgeNode node, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.KnowledgeNodes.Update(node);
        await db.SaveChangesAsync(ct);
    }

    public async Task<NodeDependencySummary> GetNodeDependenciesAsync(Guid nodeId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var node = await db.KnowledgeNodes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == nodeId, ct);
        var relCount = await db.KnowledgeRelations.CountAsync(r => r.SourceNodeId == nodeId || r.TargetNodeId == nodeId, ct);
        var stepCount = await db.PathSteps.CountAsync(ps => ps.NodeId == nodeId, ct);
        var progCount = await db.NodeProgresses.CountAsync(p => p.NodeId == nodeId, ct);
        var bmCount = await db.Bookmarks.CountAsync(b => b.NodeId == nodeId, ct);
        var journalCount = await db.JournalEntries.CountAsync(j => j.NodeId == nodeId, ct);
        var esCount = await db.EvidenceSources.CountAsync(es => es.EvidenceNodeId == nodeId, ct);

        return new NodeDependencySummary(
            nodeId,
            node?.Title ?? string.Empty,
            relCount,
            stepCount,
            progCount,
            bmCount,
            journalCount,
            esCount);
    }

    public async Task DeleteNodeAsync(Guid nodeId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var node = await db.KnowledgeNodes.FirstOrDefaultAsync(n => n.Id == nodeId, ct);
        if (node is null)
            return;

        db.KnowledgeNodes.Remove(node);
        await db.SaveChangesAsync(ct);
    }

    public async Task AddRelationAsync(KnowledgeRelation relation, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.KnowledgeRelations.Add(relation);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateRelationAsync(KnowledgeRelation relation, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.KnowledgeRelations.FirstOrDefaultAsync(r => r.Id == relation.Id, ct);
        if (existing is null)
            return;

        existing.Update(relation.RelationType, relation.Label);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteRelationAsync(Guid relationId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var rel = await db.KnowledgeRelations.FirstOrDefaultAsync(r => r.Id == relationId, ct);
        if (rel is null)
            return;

        db.KnowledgeRelations.Remove(rel);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> RelationExistsAsync(
        Guid sourceNodeId,
        Guid targetNodeId,
        RelationType relationType,
        Guid? excludeId = null,
        CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.KnowledgeRelations.AnyAsync(
            r => r.SourceNodeId == sourceNodeId &&
                 r.TargetNodeId == targetNodeId &&
                 r.RelationType == relationType &&
                 (!excludeId.HasValue || r.Id != excludeId.Value),
            ct);
    }

    public async Task AddSourceAsync(Source source, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Sources.Add(source);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateSourceAsync(Source source, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.Sources.Update(source);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteSourceAsync(Guid sourceId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var source = await db.Sources.FirstOrDefaultAsync(s => s.Id == sourceId, ct);
        if (source is null)
            return;

        db.Sources.Remove(source);
        await db.SaveChangesAsync(ct);
    }

    public async Task LinkSourceToEvidenceAsync(Guid evidenceNodeId, Guid sourceId, string? note, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.EvidenceSources.FirstOrDefaultAsync(
            es => es.EvidenceNodeId == evidenceNodeId && es.SourceId == sourceId, ct);

        if (existing is not null)
        {
            existing.UpdateNote(note);
        }
        else
        {
            db.EvidenceSources.Add(new EvidenceSource(evidenceNodeId, sourceId, note));
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task UnlinkSourceFromEvidenceAsync(Guid evidenceNodeId, Guid sourceId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.EvidenceSources.FirstOrDefaultAsync(
            es => es.EvidenceNodeId == evidenceNodeId && es.SourceId == sourceId, ct);
        if (existing is null)
            return;

        db.EvidenceSources.Remove(existing);
        await db.SaveChangesAsync(ct);
    }

    public async Task SavePathAsync(ExplorationPath path, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        db.ExplorationPaths.Add(path);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task UpdatePathAsync(ExplorationPath path, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        await using var tx = await db.Database.BeginTransactionAsync(ct);

        var existing = await db.ExplorationPaths.Include(p => p.Steps).FirstOrDefaultAsync(p => p.Id == path.Id, ct);
        if (existing is null)
            return;

        existing.UpdateInfo(path.Title, path.Description, path.Domain, path.Difficulty, path.EstimatedMinutes);
        db.PathSteps.RemoveRange(existing.Steps);
        await db.SaveChangesAsync(ct);

        foreach (var step in path.Steps.OrderBy(s => s.StepOrder))
        {
            db.PathSteps.Add(new PathStep(existing.Id, step.StepOrder, step.NodeId, step.IsOptional, step.Prompt));
        }

        if (path.Status == PathStatus.Published && existing.Status != PathStatus.Published)
            existing.Publish();
        else if (path.Status == PathStatus.Archived && existing.Status != PathStatus.Archived)
            existing.Archive();

        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }

    public async Task DeletePathAsync(Guid pathId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.ExplorationPaths.FirstOrDefaultAsync(p => p.Id == pathId, ct);
        if (existing is null)
            return;

        db.ExplorationPaths.Remove(existing);
        await db.SaveChangesAsync(ct);
    }
}
