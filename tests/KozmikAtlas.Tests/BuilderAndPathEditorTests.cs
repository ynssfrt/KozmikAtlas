using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Facade;
using KozmikAtlas.Domain.Builders;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;
using KozmikAtlas.Infrastructure;
using KozmikAtlas.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.Tests;

public sealed class BuilderAndPathEditorTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly ServiceProvider _sp;

    public BuilderAndPathEditorTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"KozmikAtlas_Pkg1_{Guid.NewGuid():N}");
        var services = new ServiceCollection();
        services.AddKozmikAtlasServices(_tempRoot);
        _sp = services.BuildServiceProvider();
        _sp.GetRequiredService<AtlasDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    [Fact]
    public void ExplorationPathBuilder_Builds_Ordered_Published_Path_And_Enforces_Invariants()
    {
        var n1 = Guid.NewGuid();
        var n2 = Guid.NewGuid();

        IExplorationPathBuilder builder = new ExplorationPathBuilder();
        var path = builder
            .WithInfo("Kozmik Başlangıç Rotası", "İki adımlı özel rota açıklaması.", DomainKind.Evren, DifficultyLevel.Orta, 25)
            .WithStrategy("Özel Builder")
            .AddStep(n1, "Birinci adım notu")
            .AddStep(n2, "İkinci adım notu", isOptional: true)
            .PublishOnBuild(true)
            .Build();

        Assert.Equal(PathStatus.Published, path.Status);
        Assert.Equal(2, path.Steps.Count);
        Assert.Equal(n1, path.Steps.OrderBy(s => s.StepOrder).First().NodeId);
        Assert.Equal(n2, path.Steps.OrderBy(s => s.StepOrder).Last().NodeId);
        Assert.True(path.Steps.OrderBy(s => s.StepOrder).Last().IsOptional);

        // Duplicate step rejected
        Assert.Throws<DomainValidationException>(() => builder.AddStep(n1, "Yinelenen"));

        // Reset + Publish with zero steps rejected
        builder.Reset()
            .WithInfo("Adımsız Rota", "Yayınlanmaması gereken boş rota.", null, DifficultyLevel.Baslangic, 15)
            .PublishOnBuild(true);
        Assert.Throws<DomainValidationException>(() => builder.Build());
    }

    [Fact]
    public async Task CustomPath_Create_Reorder_Archive_Republish_And_Delete_Persist_In_Sqlite()
    {
        var facade = _sp.GetRequiredService<IAtlasFacade>();
        var nodes = (await facade.Exploration.SearchNodesAsync(new KnowledgeSearchCriteria(Domain: DomainKind.Bilinc)))
            .Take(3)
            .ToList();
        Assert.Equal(3, nodes.Count);

        // 1. Create custom path
        var createRes = await facade.Management.SavePathAsync(new SavePathRequest(
            null,
            "Özel Bilinç Keşfim",
            "Kendi sıraladığım 3 adımlı bilinç rotası.",
            DomainKind.Bilinc,
            DifficultyLevel.Orta,
            30,
            "Özel Rota Düzenleyici (Builder)",
            PublishImmediately: true,
            new[]
            {
                new SavePathStepRequest(nodes[0].Id, "Adım 1", false),
                new SavePathStepRequest(nodes[1].Id, "Adım 2", false),
                new SavePathStepRequest(nodes[2].Id, "Adım 3", true)
            }));

        Assert.True(createRes.IsSuccess);
        var pathId = createRes.Data;

        // 2. Edit & reverse step order
        var editRes = await facade.Management.SavePathAsync(new SavePathRequest(
            pathId,
            "Özel Bilinç Keşfim (Güncel)",
            "Sırası güncellenmiş rota.",
            DomainKind.Bilinc,
            DifficultyLevel.Ileri,
            35,
            "Özelleştirilmiş Rota",
            PublishImmediately: true,
            new[]
            {
                new SavePathStepRequest(nodes[2].Id, "Yeni İlk Adım", false),
                new SavePathStepRequest(nodes[0].Id, "Yeni İkinci Adım", false)
            }));

        Assert.True(editRes.IsSuccess);

        var reloaded = await facade.Exploration.GetPathDetailAsync(pathId);
        Assert.NotNull(reloaded);
        Assert.Equal("Özel Bilinç Keşfim (Güncel)", reloaded!.Title);
        Assert.Equal(2, reloaded.Steps.Count);
        Assert.Equal(nodes[2].Id, reloaded.Steps[0].NodeId);
        Assert.Equal(nodes[0].Id, reloaded.Steps[1].NodeId);

        // 3. Archive & Re-publish status transitions
        var archiveRes = await facade.Management.SetPathStatusAsync(pathId, PathStatus.Archived);
        Assert.True(archiveRes.IsSuccess);
        Assert.Equal(PathStatus.Archived, (await facade.Exploration.GetPathDetailAsync(pathId))!.Status);

        var pubRes = await facade.Management.SetPathStatusAsync(pathId, PathStatus.Published);
        Assert.True(pubRes.IsSuccess);
        Assert.Equal(PathStatus.Published, (await facade.Exploration.GetPathDetailAsync(pathId))!.Status);

        // 4. Delete
        var delRes = await facade.Management.DeletePathAsync(pathId);
        Assert.True(delRes.IsSuccess);
        Assert.Null(await facade.Exploration.GetPathDetailAsync(pathId));
    }

    public void Dispose()
    {
        _sp.Dispose();
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        if (Directory.Exists(_tempRoot))
        {
            try { Directory.Delete(_tempRoot, recursive: true); } catch { }
        }
    }
}
