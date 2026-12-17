using KozmikAtlas.Domain.Builders;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Domain.Strategies;

public sealed record ExplorationPreferences(
    DomainKind? PreferredDomain = null,
    DifficultyLevel? MaxDifficulty = null,
    int MaxSteps = 6,
    Guid? StartingNodeId = null,
    bool IncludeHypotheses = true,
    string? CustomTitle = null);

public interface IExplorationStrategy
{
    string Key { get; }
    string Name { get; }
    string Description { get; }

    ExplorationPath BuildPath(
        IReadOnlyList<KnowledgeNode> candidates,
        IReadOnlyList<KnowledgeRelation> relations,
        ExplorationPreferences preferences);
}

public sealed class CuriosityFirstStrategy : IExplorationStrategy
{
    public string Key => "curiosity-first";
    public string Name => "Merak Odaklı Keşif";
    public string Description =>
        "Büyük sorular ve cesur bilimsel hipotezlerle başlar; harita bağlantıları üzerinden kanıt ve kavramlara doğru genişler.";

    public ExplorationPath BuildPath(
        IReadOnlyList<KnowledgeNode> candidates,
        IReadOnlyList<KnowledgeRelation> relations,
        ExplorationPreferences preferences)
    {
        ValidatePreferences(preferences);

        var filtered = FilterCandidates(candidates, preferences);
        if (filtered.Count == 0)
            throw new DomainValidationException("Seçilen ölçütlere uygun bilgi düğümü bulunamadı.");

        var byId = filtered.ToDictionary(n => n.Id);
        var adjacency = BuildAdjacency(byId.Keys.ToHashSet(), relations);

        var ordered = new List<KnowledgeNode>();
        var visited = new HashSet<Guid>();

        // Pick starting node: explicit starting node -> highest-connected QuestionNode -> HypothesisNode -> first
        KnowledgeNode? start = null;
        if (preferences.StartingNodeId.HasValue && byId.TryGetValue(preferences.StartingNodeId.Value, out var requested))
        {
            start = requested;
        }
        else
        {
            start = filtered
                .OrderBy(n => CuriosityPriority(n))
                .ThenByDescending(n => adjacency.TryGetValue(n.Id, out var neighbors) ? neighbors.Count : 0)
                .ThenBy(n => n.Difficulty)
                .First();
        }

        // BFS-like curiosity walk preferring hypotheses, questions, then connected evidences/concepts
        var frontier = new Queue<KnowledgeNode>();
        frontier.Enqueue(start);
        visited.Add(start.Id);

        while (frontier.Count > 0 && ordered.Count < preferences.MaxSteps)
        {
            var current = frontier.Dequeue();
            ordered.Add(current);

            if (adjacency.TryGetValue(current.Id, out var neighbors))
            {
                var nextNodes = neighbors
                    .Where(id => !visited.Contains(id) && byId.ContainsKey(id))
                    .Select(id => byId[id])
                    .OrderBy(CuriosityPriority)
                    .ThenBy(n => n.Difficulty);

                foreach (var next in nextNodes)
                {
                    if (visited.Add(next.Id))
                        frontier.Enqueue(next);
                }
            }
        }

        // Fill remaining slots with highest curiosity priority unvisited nodes
        if (ordered.Count < preferences.MaxSteps)
        {
            var remaining = filtered
                .Where(n => !visited.Contains(n.Id))
                .OrderBy(CuriosityPriority)
                .ThenBy(n => n.Difficulty)
                .Take(preferences.MaxSteps - ordered.Count);

            ordered.AddRange(remaining);
        }

        var domainLabel = preferences.PreferredDomain?.ToDisplayName() ?? "Tüm Alanlar";
        var title = string.IsNullOrWhiteSpace(preferences.CustomTitle)
            ? $"{domainLabel} — Merak Odaklı Rota"
            : preferences.CustomTitle.Trim();

        var builder = new ExplorationPathBuilder()
            .WithInfo(
                title,
                $"Büyük bir sorudan başlayarak bağlantılı hipotez, kanıt ve kavramlara uzanan {ordered.Count} adımlı merak odaklı keşif rotası.",
                preferences.PreferredDomain,
                ordered.Max(n => n.Difficulty),
                Math.Max(10, ordered.Count * 7))
            .WithStrategy(Name);

        for (var i = 0; i < ordered.Count; i++)
        {
            var node = ordered[i];
            var prompt = node switch
            {
                QuestionNode => "Bu büyük soruda neyi bildiğimizi ve nerede hâlâ belirsizlik olduğunu incele.",
                HypothesisNode => "Bu hipotezin iddiasını ve belirsizlik sınırlarını kritik gözle değerlendir.",
                EvidenceNode => "Bu kanıtın gücünü ve bağlı bilimsel kaynaklarını kontrol et.",
                ConceptNode => "Soruyu ve hipotezleri daha iyi kavramak için bu temel kavramı sindir.",
                _ => "Düğümün bağlantılı ilişkilerini haritada incele."
            };

            builder.AddStep(node.Id, prompt, isOptional: i >= ordered.Count - 1 && ordered.Count >= 5);
        }

        return builder.Build();
    }

    private static int CuriosityPriority(KnowledgeNode node) => node switch
    {
        QuestionNode => 0,
        HypothesisNode => 1,
        EvidenceNode => 2,
        ConceptNode => 3,
        _ => 4
    };

    internal static void ValidatePreferences(ExplorationPreferences preferences)
    {
        if (preferences.MaxSteps < 2 || preferences.MaxSteps > 12)
            throw new DomainValidationException("Rota adım sayısı 2 ile 12 arasında olmalıdır.");
    }

    internal static List<KnowledgeNode> FilterCandidates(
        IReadOnlyList<KnowledgeNode> candidates,
        ExplorationPreferences preferences)
    {
        return candidates
            .Where(n => !preferences.PreferredDomain.HasValue || n.Domain == preferences.PreferredDomain.Value)
            .Where(n => !preferences.MaxDifficulty.HasValue || n.Difficulty <= preferences.MaxDifficulty.Value)
            .Where(n => preferences.IncludeHypotheses || n is not HypothesisNode)
            .ToList();
    }

    internal static Dictionary<Guid, HashSet<Guid>> BuildAdjacency(
        HashSet<Guid> validIds,
        IReadOnlyList<KnowledgeRelation> relations)
    {
        var map = new Dictionary<Guid, HashSet<Guid>>();
        foreach (var rel in relations)
        {
            if (!validIds.Contains(rel.SourceNodeId) || !validIds.Contains(rel.TargetNodeId))
                continue;

            if (!map.TryGetValue(rel.SourceNodeId, out var sSet))
                map[rel.SourceNodeId] = sSet = new HashSet<Guid>();
            sSet.Add(rel.TargetNodeId);

            if (!map.TryGetValue(rel.TargetNodeId, out var tSet))
                map[rel.TargetNodeId] = tSet = new HashSet<Guid>();
            tSet.Add(rel.SourceNodeId);
        }

        return map;
    }
}

public sealed class BalancedLearningStrategy : IExplorationStrategy
{
    public string Key => "balanced-learning";
    public string Name => "Dengeli Öğrenme Rotası";
    public string Description =>
        "Önce temel kavramlarla zemin kurar, sonra ana soruya, kanıtlara ve en son hipotezlere kademeli zorlukla ilerler.";

    public ExplorationPath BuildPath(
        IReadOnlyList<KnowledgeNode> candidates,
        IReadOnlyList<KnowledgeRelation> relations,
        ExplorationPreferences preferences)
    {
        CuriosityFirstStrategy.ValidatePreferences(preferences);

        var filtered = CuriosityFirstStrategy.FilterCandidates(candidates, preferences);
        if (filtered.Count == 0)
            throw new DomainValidationException("Seçilen ölçütlere uygun bilgi düğümü bulunamadı.");

        var byId = filtered.ToDictionary(n => n.Id);
        var prerequisites = new Dictionary<Guid, List<Guid>>();
        foreach (var rel in relations.Where(r => r.RelationType == RelationType.OnKosuldur))
        {
            if (byId.ContainsKey(rel.SourceNodeId) && byId.ContainsKey(rel.TargetNodeId))
            {
                if (!prerequisites.TryGetValue(rel.TargetNodeId, out var list))
                    prerequisites[rel.TargetNodeId] = list = new List<Guid>();
                list.Add(rel.SourceNodeId);
            }
        }

        // Pedagogical buckets: Concepts -> Questions -> Evidences -> Hypotheses, sorted by Difficulty ascending
        var concepts = filtered.OfType<ConceptNode>().OrderBy(n => n.Difficulty).ThenBy(n => n.Title).Cast<KnowledgeNode>().ToList();
        var questions = filtered.OfType<QuestionNode>().OrderBy(n => n.Difficulty).ThenBy(n => n.Title).Cast<KnowledgeNode>().ToList();
        var evidences = filtered.OfType<EvidenceNode>().OrderBy(n => n.Difficulty).ThenBy(n => n.Title).Cast<KnowledgeNode>().ToList();
        var hypotheses = filtered.OfType<HypothesisNode>().OrderBy(n => n.Difficulty).ThenBy(n => n.Title).Cast<KnowledgeNode>().ToList();

        var selected = new List<KnowledgeNode>();
        var used = new HashSet<Guid>();

        void TryAddWithPrereqs(KnowledgeNode node)
        {
            if (selected.Count >= preferences.MaxSteps || used.Contains(node.Id))
                return;

            if (prerequisites.TryGetValue(node.Id, out var prereqIds))
            {
                foreach (var pid in prereqIds)
                {
                    if (selected.Count >= preferences.MaxSteps)
                        return;
                    if (!used.Contains(pid) && byId.TryGetValue(pid, out var prereq))
                    {
                        used.Add(pid);
                        selected.Add(prereq);
                    }
                }
            }

            if (selected.Count < preferences.MaxSteps && used.Add(node.Id))
                selected.Add(node);
        }

        if (preferences.StartingNodeId.HasValue && byId.TryGetValue(preferences.StartingNodeId.Value, out var explicitStart))
        {
            TryAddWithPrereqs(explicitStart);
        }

        // Balanced round-robin: Concept -> Question -> Evidence -> Hypothesis
        var buckets = new[] { concepts, questions, evidences, hypotheses };
        var progressed = true;
        while (selected.Count < preferences.MaxSteps && progressed)
        {
            progressed = false;
            foreach (var bucket in buckets)
            {
                var next = bucket.FirstOrDefault(n => !used.Contains(n.Id));
                if (next is not null)
                {
                    TryAddWithPrereqs(next);
                    progressed = true;
                    if (selected.Count >= preferences.MaxSteps)
                        break;
                }
            }
        }

        // Re-order final selection pedagogically: Concept (0) -> Question (1) -> Evidence (2) -> Hypothesis (3), then Difficulty
        var ordered = selected
            .OrderBy(PedagogicalStage)
            .ThenBy(n => n.Difficulty)
            .ThenBy(n => n.Title)
            .ToList();

        var domainLabel = preferences.PreferredDomain?.ToDisplayName() ?? "Tüm Alanlar";
        var title = string.IsNullOrWhiteSpace(preferences.CustomTitle)
            ? $"{domainLabel} — Dengeli Öğrenme Rotası"
            : preferences.CustomTitle.Trim();

        var builder = new ExplorationPathBuilder()
            .WithInfo(
                title,
                $"Temel kavramlardan başlayıp kanıtlar üzerinden hipotezlere ilerleyen {ordered.Count} adımlı yapılandırılmış öğrenme rotası.",
                preferences.PreferredDomain,
                ordered.Max(n => n.Difficulty),
                Math.Max(12, ordered.Count * 8))
            .WithStrategy(Name);

        for (var i = 0; i < ordered.Count; i++)
        {
            var node = ordered[i];
            var prompt = node switch
            {
                ConceptNode => "Temel kavramı öğren: sonraki soru ve kanıtların dayandığı kavramsal çerçeve.",
                QuestionNode => "Öğrendiğin kavramlarla bu büyük sorunun sınırlarını yeniden düşün.",
                EvidenceNode => "Gözlemsel/deneysel kanıtı ve güvenilirlik notlarını incele.",
                HypothesisNode => "Önceki kanıtların ışığında bu hipotezin güçlü ve zayıf yönlerini tart.",
                _ => "Adımı tamamla ve bir sonraki düğüme geç."
            };

            builder.AddStep(node.Id, prompt, isOptional: false);
        }

        return builder.Build();
    }

    private static int PedagogicalStage(KnowledgeNode node) => node switch
    {
        ConceptNode => 0,
        QuestionNode => 1,
        EvidenceNode => 2,
        HypothesisNode => 3,
        _ => 4
    };
}
