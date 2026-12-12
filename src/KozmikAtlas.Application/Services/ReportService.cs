using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.Application.Services;

public sealed class ReportService
{
    private readonly IKnowledgeRepository _knowledgeRepo;
    private readonly IPersonalExplorationRepository _personalRepo;

    public ReportService(
        IKnowledgeRepository knowledgeRepo,
        IPersonalExplorationRepository personalRepo)
    {
        _knowledgeRepo = knowledgeRepo;
        _personalRepo = personalRepo;
    }

    public async Task<DiscoveryReportDto> GetDiscoveryReportAsync(CancellationToken ct = default)
    {
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var nodes = await _knowledgeRepo.GetAllNodesAsync(ct);
        var paths = await _knowledgeRepo.GetAllPathsAsync(ct);
        var progressList = await _personalRepo.GetAllProgressAsync(profile.Id, ct);
        var bookmarks = await _personalRepo.GetBookmarksAsync(profile.Id, ct);
        var journals = await _personalRepo.GetJournalEntriesAsync(profile.Id, null, ct);

        var progressMap = progressList.ToDictionary(p => p.NodeId, p => p.Status);
        var bookmarkSet = bookmarks.Select(b => b.NodeId).ToHashSet();
        var completedIds = progressList.Where(p => p.Status == ProgressStatus.Completed).Select(p => p.NodeId).ToHashSet();
        var inProgressIds = progressList.Where(p => p.Status == ProgressStatus.InProgress).Select(p => p.NodeId).ToHashSet();

        var domainBreakdown = Enum.GetValues<DomainKind>()
            .Select(d =>
            {
                var dNodes = nodes.Where(n => n.Domain == d).ToList();
                var comp = dNodes.Count(n => completedIds.Contains(n.Id));
                var prog = dNodes.Count(n => inProgressIds.Contains(n.Id));
                var pct = dNodes.Count == 0 ? 0.0 : Math.Round(comp * 100.0 / dNodes.Count, 1);
                return new DomainProgressDto(d, d.ToDisplayName(), dNodes.Count, comp, prog, pct);
            })
            .ToList();

        var completedNodeList = nodes
            .Where(n => completedIds.Contains(n.Id))
            .Select(n => new NodeSummaryDto(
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
                ProgressStatus.Completed,
                bookmarkSet.Contains(n.Id)))
            .ToList();

        var savedPaths = paths.Select(p => new PathSummaryDto(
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

        var completedPathsCount = savedPaths.Count(p => p.TotalSteps > 0 && p.CompletedSteps == p.TotalSteps);

        return new DiscoveryReportDto(
            profile.DisplayName,
            DateTime.UtcNow,
            nodes.Count,
            completedIds.Count,
            inProgressIds.Count,
            bookmarks.Count,
            journals.Count,
            savedPaths.Count,
            completedPathsCount,
            domainBreakdown,
            completedNodeList,
            savedPaths);
    }
}
