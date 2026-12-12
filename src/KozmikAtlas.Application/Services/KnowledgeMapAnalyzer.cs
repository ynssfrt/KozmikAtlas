using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.Application.Services;

public sealed record OneHopHighlightResult(
    Guid FocusedNodeId,
    IReadOnlySet<Guid> HighlightedNodeIds,
    IReadOnlySet<Guid> HighlightedEdgeIds,
    int IncomingCount,
    int OutgoingCount);

public sealed record MapHeatmapStatsDto(
    int TotalNodes,
    int CompletedCount,
    int InProgressCount,
    int NotStartedCount,
    double CompletionPercent);

public static class KnowledgeMapAnalyzer
{
    public static OneHopHighlightResult GetOneHopNeighborhood(MapGraphDto graph, Guid selectedNodeId)
    {
        var nodes = new HashSet<Guid> { selectedNodeId };
        var edges = new HashSet<Guid>();
        var incoming = 0;
        var outgoing = 0;

        foreach (var edge in graph.Edges)
        {
            if (edge.SourceNodeId == selectedNodeId)
            {
                nodes.Add(edge.TargetNodeId);
                edges.Add(edge.Id);
                outgoing++;
            }
            else if (edge.TargetNodeId == selectedNodeId)
            {
                nodes.Add(edge.SourceNodeId);
                edges.Add(edge.Id);
                incoming++;
            }
        }

        return new OneHopHighlightResult(selectedNodeId, nodes, edges, incoming, outgoing);
    }

    public static MapHeatmapStatsDto ComputeProgressHeatmapStats(MapGraphDto graph)
    {
        var total = graph.Nodes.Count;
        var completed = graph.Nodes.Count(n => n.ProgressStatus == ProgressStatus.Completed);
        var inProgress = graph.Nodes.Count(n => n.ProgressStatus == ProgressStatus.InProgress);
        var notStarted = Math.Max(0, total - completed - inProgress);
        var pct = total == 0 ? 0.0 : Math.Round(completed * 100.0 / total, 1);

        return new MapHeatmapStatsDto(total, completed, inProgress, notStarted, pct);
    }

    public static IReadOnlyList<Guid> FindShortestPath(MapGraphDto graph, Guid startNodeId, Guid endNodeId)
    {
        if (startNodeId == endNodeId)
            return new[] { startNodeId };

        var adjacency = new Dictionary<Guid, List<Guid>>();
        foreach (var edge in graph.Edges)
        {
            if (!adjacency.TryGetValue(edge.SourceNodeId, out var sList))
                adjacency[edge.SourceNodeId] = sList = new List<Guid>();
            sList.Add(edge.TargetNodeId);

            if (!adjacency.TryGetValue(edge.TargetNodeId, out var tList))
                adjacency[edge.TargetNodeId] = tList = new List<Guid>();
            tList.Add(edge.SourceNodeId);
        }

        var queue = new Queue<Guid>();
        var parent = new Dictionary<Guid, Guid>();
        var visited = new HashSet<Guid> { startNodeId };
        queue.Enqueue(startNodeId);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            if (!adjacency.TryGetValue(current, out var neighbors))
                continue;

            foreach (var next in neighbors)
            {
                if (!visited.Add(next))
                    continue;

                parent[next] = current;
                if (next == endNodeId)
                {
                    var path = new List<Guid> { endNodeId };
                    var step = endNodeId;
                    while (parent.TryGetValue(step, out var prev))
                    {
                        path.Add(prev);
                        step = prev;
                    }
                    path.Reverse();
                    return path;
                }

                queue.Enqueue(next);
            }
        }

        return Array.Empty<Guid>();
    }
}
