using KozmikAtlas.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KozmikAtlas.Infrastructure.Persistence;

public sealed class AtlasDbContext : DbContext
{
    public AtlasDbContext(DbContextOptions<AtlasDbContext> options) : base(options)
    {
    }

    public DbSet<KnowledgeNode> KnowledgeNodes => Set<KnowledgeNode>();
    public DbSet<QuestionNode> QuestionNodes => Set<QuestionNode>();
    public DbSet<ConceptNode> ConceptNodes => Set<ConceptNode>();
    public DbSet<HypothesisNode> HypothesisNodes => Set<HypothesisNode>();
    public DbSet<EvidenceNode> EvidenceNodes => Set<EvidenceNode>();
    public DbSet<KnowledgeRelation> KnowledgeRelations => Set<KnowledgeRelation>();
    public DbSet<Source> Sources => Set<Source>();
    public DbSet<EvidenceSource> EvidenceSources => Set<EvidenceSource>();
    public DbSet<ExplorationPath> ExplorationPaths => Set<ExplorationPath>();
    public DbSet<PathStep> PathSteps => Set<PathStep>();
    public DbSet<ExplorerProfile> ExplorerProfiles => Set<ExplorerProfile>();
    public DbSet<NodeProgress> NodeProgresses => Set<NodeProgress>();
    public DbSet<Bookmark> Bookmarks => Set<Bookmark>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // KnowledgeNode TPH hierarchy
        modelBuilder.Entity<KnowledgeNode>(entity =>
        {
            entity.ToTable("KnowledgeNodes");
            entity.HasKey(n => n.Id);
            entity.Property(n => n.Title).IsRequired().HasMaxLength(200);
            entity.Property(n => n.Summary).IsRequired().HasMaxLength(2000);
            entity.Property(n => n.Tags).HasMaxLength(500);
            entity.HasDiscriminator<string>("NodeType")
                .HasValue<QuestionNode>("Question")
                .HasValue<ConceptNode>("Concept")
                .HasValue<HypothesisNode>("Hypothesis")
                .HasValue<EvidenceNode>("Evidence");

            entity.HasIndex(n => n.Domain);
            entity.HasIndex(n => n.Title);
        });

        modelBuilder.Entity<QuestionNode>(entity =>
        {
            entity.Property(q => q.QuestionText).HasMaxLength(500);
            entity.Property(q => q.LearningObjective).HasMaxLength(500);
            entity.Property(q => q.WhatWeKnow).HasMaxLength(2000);
            entity.Property(q => q.WhatWeDoNotKnow).HasMaxLength(2000);
        });

        modelBuilder.Entity<ConceptNode>(entity =>
        {
            entity.Property(c => c.Definition).HasMaxLength(2000);
            entity.Property(c => c.KeyTakeaway).HasMaxLength(1000);
        });

        modelBuilder.Entity<HypothesisNode>(entity =>
        {
            entity.Property(h => h.Claim).HasMaxLength(1500);
            entity.Property(h => h.UncertaintyNote).HasMaxLength(1500);
            entity.Property(h => h.FalsifiabilityNote).HasMaxLength(1000);
        });

        modelBuilder.Entity<EvidenceNode>(entity =>
        {
            entity.Property(e => e.EvidenceDescription).HasMaxLength(2000);
            entity.Property(e => e.MethodologyNote).HasMaxLength(1000);
        });

        // KnowledgeRelation
        modelBuilder.Entity<KnowledgeRelation>(entity =>
        {
            entity.ToTable("KnowledgeRelations");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Label).IsRequired().HasMaxLength(150);

            entity.HasOne(r => r.SourceNode)
                .WithMany(n => n.OutgoingRelations)
                .HasForeignKey(r => r.SourceNodeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.TargetNode)
                .WithMany(n => n.IncomingRelations)
                .HasForeignKey(r => r.TargetNodeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(r => new { r.SourceNodeId, r.TargetNodeId, r.RelationType }).IsUnique();
        });

        // Source & EvidenceSource (M:N)
        modelBuilder.Entity<Source>(entity =>
        {
            entity.ToTable("Sources");
            entity.HasKey(s => s.Id);
            entity.Property(s => s.Title).IsRequired().HasMaxLength(300);
            entity.Property(s => s.AuthorOrOrganization).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Publisher).IsRequired().HasMaxLength(200);
            entity.Property(s => s.Url).IsRequired().HasMaxLength(1000);
            entity.Property(s => s.ReliabilityNote).HasMaxLength(500);
        });

        modelBuilder.Entity<EvidenceSource>(entity =>
        {
            entity.ToTable("EvidenceSources");
            entity.HasKey(es => new { es.EvidenceNodeId, es.SourceId });
            entity.Property(es => es.Note).HasMaxLength(500);

            entity.HasOne(es => es.EvidenceNode)
                .WithMany(e => e.EvidenceSources)
                .HasForeignKey(es => es.EvidenceNodeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(es => es.Source)
                .WithMany(s => s.EvidenceSources)
                .HasForeignKey(es => es.SourceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ExplorationPath & PathStep
        modelBuilder.Entity<ExplorationPath>(entity =>
        {
            entity.ToTable("ExplorationPaths");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Title).IsRequired().HasMaxLength(200);
            entity.Property(p => p.Description).IsRequired().HasMaxLength(1500);
            entity.Property(p => p.StrategyName).HasMaxLength(120);
        });

        modelBuilder.Entity<PathStep>(entity =>
        {
            entity.ToTable("PathSteps");
            entity.HasKey(ps => new { ps.PathId, ps.StepOrder });
            entity.Property(ps => ps.Prompt).HasMaxLength(500);

            entity.HasOne(ps => ps.Path)
                .WithMany(p => p.Steps)
                .HasForeignKey(ps => ps.PathId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(ps => ps.Node)
                .WithMany(n => n.PathSteps)
                .HasForeignKey(ps => ps.NodeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(ps => new { ps.PathId, ps.NodeId }).IsUnique();
        });

        // ExplorerProfile, NodeProgress, Bookmark, JournalEntry
        modelBuilder.Entity<ExplorerProfile>(entity =>
        {
            entity.ToTable("ExplorerProfiles");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.DisplayName).IsRequired().HasMaxLength(120);
        });

        modelBuilder.Entity<NodeProgress>(entity =>
        {
            entity.ToTable("NodeProgresses");
            entity.HasKey(np => np.Id);

            entity.HasOne(np => np.Profile)
                .WithMany(p => p.ProgressRecords)
                .HasForeignKey(np => np.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(np => np.Node)
                .WithMany(n => n.ProgressRecords)
                .HasForeignKey(np => np.NodeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(np => new { np.ProfileId, np.NodeId }).IsUnique();
        });

        modelBuilder.Entity<Bookmark>(entity =>
        {
            entity.ToTable("Bookmarks");
            entity.HasKey(b => b.Id);

            entity.HasOne(b => b.Profile)
                .WithMany(p => p.Bookmarks)
                .HasForeignKey(b => b.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(b => b.Node)
                .WithMany(n => n.Bookmarks)
                .HasForeignKey(b => b.NodeId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(b => new { b.ProfileId, b.NodeId }).IsUnique();
        });

        modelBuilder.Entity<JournalEntry>(entity =>
        {
            entity.ToTable("JournalEntries");
            entity.HasKey(j => j.Id);
            entity.Property(j => j.Title).IsRequired().HasMaxLength(200);
            entity.Property(j => j.Body).IsRequired().HasMaxLength(5000);

            entity.HasOne(j => j.Profile)
                .WithMany(p => p.JournalEntries)
                .HasForeignKey(j => j.ProfileId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(j => j.Node)
                .WithMany(n => n.JournalEntries)
                .HasForeignKey(j => j.NodeId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
