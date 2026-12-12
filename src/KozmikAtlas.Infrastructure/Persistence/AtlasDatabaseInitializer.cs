using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Infrastructure.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace KozmikAtlas.Infrastructure.Persistence;

public sealed class AtlasDatabaseInitializer
{
    private readonly IDbContextFactory<AtlasDbContext> _factory;
    private readonly LocalDataPaths _paths;
    private readonly IAppLogger _logger;

    public AtlasDatabaseInitializer(
        IDbContextFactory<AtlasDbContext> factory,
        LocalDataPaths paths,
        IAppLogger logger)
    {
        _factory = factory;
        _paths = paths;
        _logger = logger;
    }

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        _paths.EnsureDirectoriesExist();
        await using var db = await _factory.CreateDbContextAsync(ct);

        var migrations = db.Database.GetMigrations();
        if (migrations.Any())
        {
            await db.Database.MigrateAsync(ct);
        }
        else
        {
            await db.Database.EnsureCreatedAsync(ct);
        }

        await AtlasSeeder.SeedAsync(db, ct);
        _logger.Info($"Veritabanı hazırlandı: {_paths.DatabasePath}");
    }
}

public sealed class AtlasDbContextFactory : IDesignTimeDbContextFactory<AtlasDbContext>
{
    public AtlasDbContext CreateDbContext(string[] args)
    {
        var paths = new LocalDataPaths();
        paths.EnsureDirectoriesExist();
        var options = new DbContextOptionsBuilder<AtlasDbContext>()
            .UseSqlite($"Data Source={paths.DatabasePath}")
            .Options;
        return new AtlasDbContext(options);
    }
}
