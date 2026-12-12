using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;
using KozmikAtlas.Domain.Strategies;

namespace KozmikAtlas.Tests;

public sealed class DomainAndOopTests
{
    [Fact]
    public void KnowledgeNode_Subtypes_Exhibit_Polymorphic_DisplaySummary_And_EpistemicStatus()
    {
        IReadOnlyList<KnowledgeNode> nodes = new KnowledgeNode[]
        {
            new QuestionNode(Guid.NewGuid(), "Büyük Patlama öncesi", "Evrenin erken evresi üzerine temel soru.", DomainKind.Evren, DifficultyLevel.Baslangic, "Büyük Patlama öncesi ne vardı?", "Sınırları tanımak", "CMB ve genişleme biliniyor.", "Planck öncesi bilinmiyor."),
            new ConceptNode(Guid.NewGuid(), "Kozmik Mikrodalga Arkaplanı", "Evrenin 380 bin yıllık fosil ışımasıdır.", DomainKind.Evren, DifficultyLevel.Baslangic, "2.725K termal kalıntı ışıma."),
            new HypothesisNode(Guid.NewGuid(), "Kozmik Şişme", "Erken evrende üstel genişleme önerir.", DomainKind.Evren, DifficultyLevel.Orta, "Enflaton alanı evreni düzleştirdi.", "İlksel B-modu henüz kesinleşmedi."),
            new EvidenceNode(Guid.NewGuid(), "Planck CMB Haritası", "ESA Planck uydu ölçümleri özeti.", DomainKind.Evren, DifficultyLevel.Baslangic, "Düz geometri ve sıcaklık dalgalanmaları ölçüldü.", EvidenceStrength.Guclu)
        };

        var summaries = nodes.Select(n => n.GetDisplaySummary()).ToList();

        Assert.StartsWith("[Soru]", summaries[0]);
        Assert.StartsWith("[Kavram]", summaries[1]);
        Assert.StartsWith("[Hipotez]", summaries[2]);
        Assert.StartsWith("[Kanıt", summaries[3]);

        Assert.Equal(KnowledgeEpistemicStatus.AcikSoru, nodes[0].EpistemicStatus);
        Assert.Equal(KnowledgeEpistemicStatus.YerlesikBilgi, nodes[1].EpistemicStatus);
        Assert.Equal(KnowledgeEpistemicStatus.BilimselHipotez, nodes[2].EpistemicStatus);
        Assert.Equal(KnowledgeEpistemicStatus.KanitBulgusu, nodes[3].EpistemicStatus);
    }

    [Fact]
    public void Encapsulation_Rejects_Invalid_Title_Summary_Url_SelfLink_And_EmptyPathPublish()
    {
        var node = new ConceptNode(Guid.NewGuid(), "Geçerli Kavram", "Yeterince uzun geçerli bir kavram özetidir.", DomainKind.Yasam, DifficultyLevel.Baslangic, "Temel tanım");

        Assert.Throws<DomainValidationException>(() => node.Rename("  "));
        Assert.Throws<DomainValidationException>(() => node.Rename("ab"));
        Assert.Throws<DomainValidationException>(() => node.UpdateSummary("kısa"));

        Assert.Throws<DomainValidationException>(() =>
            new Source(Guid.NewGuid(), "Başlık", "NASA", "NASA", "not-a-valid-url", DateTime.UtcNow));

        Assert.Throws<DomainValidationException>(() =>
            new KnowledgeRelation(Guid.NewGuid(), node.Id, node.Id, RelationType.Aciklar, "Kendine bağ"));

        var emptyPath = new ExplorationPath(Guid.NewGuid(), "Boş Rota", "Henüz adım eklenmemiş rota.", DomainKind.Evren, DifficultyLevel.Baslangic, 20);
        Assert.Throws<DomainValidationException>(() => emptyPath.Publish());

        emptyPath.AddStep(1, node.Id, "İlk adım");
        Assert.Throws<DomainValidationException>(() => emptyPath.AddStep(1, Guid.NewGuid(), "Çakışan sıra"));
        Assert.Throws<DomainValidationException>(() => emptyPath.AddStep(2, node.Id, "Yinelenen düğüm"));

        emptyPath.Publish();
        Assert.Equal(PathStatus.Published, emptyPath.Status);
    }

    [Fact]
    public void NodeProgress_Follows_StateMachine_Transitions()
    {
        var progress = new NodeProgress(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal(ProgressStatus.NotStarted, progress.Status);
        Assert.Null(progress.CompletedAt);

        var t1 = new DateTime(2026, 10, 19, 10, 0, 0, DateTimeKind.Utc);
        progress.MarkInProgress(t1);
        Assert.Equal(ProgressStatus.InProgress, progress.Status);
        Assert.Equal(t1, progress.LastViewedAt);
        Assert.Null(progress.CompletedAt);

        var t2 = t1.AddMinutes(5);
        progress.MarkCompleted(t2);
        Assert.Equal(ProgressStatus.Completed, progress.Status);
        Assert.Equal(t2, progress.CompletedAt);

        var t3 = t2.AddMinutes(3);
        progress.MarkInProgress(t3);
        Assert.Equal(ProgressStatus.InProgress, progress.Status);
        Assert.Null(progress.CompletedAt);

        progress.Reset(t3.AddMinutes(1));
        Assert.Equal(ProgressStatus.NotStarted, progress.Status);
        Assert.Null(progress.CompletedAt);
    }

    [Fact]
    public void Strategies_Produce_Distinct_Ordered_Valid_Paths_Without_Duplicate_Steps()
    {
        var q = new QuestionNode(Guid.NewGuid(), "Bilinç nedir?", "Bilinç üzerine açık soru özeti.", DomainKind.Bilinc, DifficultyLevel.Baslangic, "Bilinç nasıl oluşur?", "Anlamak", "NCC var", "Qualia açık");
        var c = new ConceptNode(Guid.NewGuid(), "Nöral Korelatlar", "Bilinçli algıya eşlik eden sinirsel etkinlik.", DomainKind.Bilinc, DifficultyLevel.Baslangic, "NCC tanımı.");
        var h = new HypothesisNode(Guid.NewGuid(), "GNWT Hipotezi", "Küresel çalışma alanı kuramı açıklaması.", DomainKind.Bilinc, DifficultyLevel.Orta, "Küresel yayın bilinç üretir.", "Prefrontal rol tartışmalı.");
        var e = new EvidenceNode(Guid.NewGuid(), "Cogitate Deneyi", "Çekişmeli işbirliği deneysel bulguları.", DomainKind.Bilinc, DifficultyLevel.Ileri, "fMRI/MEG sonuçları.", EvidenceStrength.Orta);

        var candidates = new KnowledgeNode[] { q, c, h, e };
        var relations = new[]
        {
            new KnowledgeRelation(Guid.NewGuid(), c.Id, q.Id, RelationType.OnKosuldur, "Ön koşul"),
            new KnowledgeRelation(Guid.NewGuid(), h.Id, q.Id, RelationType.Aciklar, "Açıklar"),
            new KnowledgeRelation(Guid.NewGuid(), e.Id, h.Id, RelationType.Sorgular, "Sorgular")
        };

        var prefs = new ExplorationPreferences(DomainKind.Bilinc, MaxSteps: 4);

        IExplorationStrategy curiosity = new CuriosityFirstStrategy();
        IExplorationStrategy balanced = new BalancedLearningStrategy();

        var curiosityPath = curiosity.BuildPath(candidates, relations, prefs);
        var balancedPath = balanced.BuildPath(candidates, relations, prefs);

        Assert.Equal(4, curiosityPath.Steps.Count);
        Assert.Equal(4, balancedPath.Steps.Count);
        Assert.Equal(4, curiosityPath.Steps.Select(s => s.NodeId).Distinct().Count());
        Assert.Equal(4, balancedPath.Steps.Select(s => s.NodeId).Distinct().Count());

        // Curiosity starts with Question; Balanced starts with Concept!
        Assert.Equal(q.Id, curiosityPath.Steps.OrderBy(s => s.StepOrder).First().NodeId);
        Assert.Equal(c.Id, balancedPath.Steps.OrderBy(s => s.StepOrder).First().NodeId);
    }
}
