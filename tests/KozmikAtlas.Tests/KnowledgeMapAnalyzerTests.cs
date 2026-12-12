using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.Tests;

public sealed class KnowledgeMapAnalyzerTests
{
    private static MapGraphDto CreateSampleGraph(out Guid n1, out Guid n2, out Guid n3, out Guid n4)
    {
        n1 = Guid.NewGuid();
        n2 = Guid.NewGuid();
        n3 = Guid.NewGuid();
        n4 = Guid.NewGuid(); // isolated

        var nodes = new List<MapNodeDto>
        {
            new(n1, "Soru 1", "Soru", DomainKind.Evren, DifficultyLevel.Baslangic, "Açık Soru", ProgressStatus.Completed, false),
            new(n2, "Kavram 1", "Kavram", DomainKind.Evren, DifficultyLevel.Baslangic, "Yerleşik", ProgressStatus.InProgress, false),
            new(n3, "Kanıt 1", "Kanıt", DomainKind.Evren, DifficultyLevel.Orta, "Kanıt", ProgressStatus.NotStarted, false),
            new(n4, "İzole Düğüm", "Hipotez", DomainKind.Evren, DifficultyLevel.Ileri, "Hipotez", ProgressStatus.NotStarted, false)
        };

        var edges = new List<MapEdgeDto>
        {
            new(Guid.NewGuid(), n2, n1, RelationType.OnKosuldur, "Ön koşul"),
            new(Guid.NewGuid(), n3, n2, RelationType.Destekler, "Destekler")
        };

        return new MapGraphDto(nodes, edges);
    }

    [Fact]
    public void GetOneHopNeighborhood_Returns_Exact_Incident_Nodes_Edges_And_Directions()
    {
        var graph = CreateSampleGraph(out var n1, out var n2, out var n3, out var n4);

        var hop = KnowledgeMapAnalyzer.GetOneHopNeighborhood(graph, n2);

        Assert.Equal(n2, hop.FocusedNodeId);
        Assert.Equal(1, hop.IncomingCount); // n3 -> n2
        Assert.Equal(1, hop.OutgoingCount); // n2 -> n1
        Assert.Contains(n1, hop.HighlightedNodeIds);
        Assert.Contains(n2, hop.HighlightedNodeIds);
        Assert.Contains(n3, hop.HighlightedNodeIds);
        Assert.DoesNotContain(n4, hop.HighlightedNodeIds);
        Assert.Equal(2, hop.HighlightedEdgeIds.Count);
    }

    [Fact]
    public void ComputeProgressHeatmapStats_Computes_Accurate_Counts_And_Percentage()
    {
        var graph = CreateSampleGraph(out _, out _, out _, out _);

        var stats = KnowledgeMapAnalyzer.ComputeProgressHeatmapStats(graph);

        Assert.Equal(4, stats.TotalNodes);
        Assert.Equal(1, stats.CompletedCount);
        Assert.Equal(1, stats.InProgressCount);
        Assert.Equal(2, stats.NotStartedCount);
        Assert.Equal(25.0, stats.CompletionPercent);
    }

    [Fact]
    public void FindShortestPath_Finds_MultiHop_Path_And_Empty_For_Isolated_Node()
    {
        var graph = CreateSampleGraph(out var n1, out var n2, out var n3, out var n4);

        var path = KnowledgeMapAnalyzer.FindShortestPath(graph, n1, n3);
        Assert.Equal(new[] { n1, n2, n3 }, path);

        var unreachable = KnowledgeMapAnalyzer.FindShortestPath(graph, n1, n4);
        Assert.Empty(unreachable);
    }
}
