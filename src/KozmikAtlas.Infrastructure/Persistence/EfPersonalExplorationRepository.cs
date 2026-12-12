using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace KozmikAtlas.Infrastructure.Persistence;

public sealed class EfPersonalExplorationRepository : IPersonalExplorationRepository
{
    public static readonly Guid DefaultProfileId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly IDbContextFactory<AtlasDbContext> _factory;

    public EfPersonalExplorationRepository(IDbContextFactory<AtlasDbContext> factory)
    {
        _factory = factory;
    }

    public async Task<ExplorerProfile> GetOrCreateDefaultProfileAsync(CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var profile = await db.ExplorerProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        if (profile is not null)
            return profile;

        profile = new ExplorerProfile(DefaultProfileId, "Yerel Gezgin", DateTime.UtcNow);
        db.ExplorerProfiles.Add(profile);
        await db.SaveChangesAsync(ct);
        return profile;
    }

    public async Task UpdateProfileNameAsync(Guid profileId, string newDisplayName, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.ExplorerProfiles.FirstOrDefaultAsync(p => p.Id == profileId, ct);
        if (existing is null)
            return;

        existing.Rename(newDisplayName);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<NodeProgress>> GetAllProgressAsync(Guid profileId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.NodeProgresses
            .AsNoTracking()
            .Where(p => p.ProfileId == profileId)
            .ToListAsync(ct);
    }

    public async Task<NodeProgress?> GetProgressAsync(Guid profileId, Guid nodeId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.NodeProgresses
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.ProfileId == profileId && p.NodeId == nodeId, ct);
    }

    public async Task SaveProgressAsync(NodeProgress progress, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.NodeProgresses
            .FirstOrDefaultAsync(p => p.ProfileId == progress.ProfileId && p.NodeId == progress.NodeId, ct);

        if (existing is null)
        {
            db.NodeProgresses.Add(progress);
        }
        else
        {
            switch (progress.Status)
            {
                case Domain.Enums.ProgressStatus.NotStarted:
                    existing.Reset(progress.LastViewedAt);
                    break;
                case Domain.Enums.ProgressStatus.InProgress:
                    existing.MarkInProgress(progress.LastViewedAt);
                    break;
                case Domain.Enums.ProgressStatus.Completed:
                    existing.MarkCompleted(progress.CompletedAt ?? DateTime.UtcNow);
                    break;
            }
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<Bookmark>> GetBookmarksAsync(Guid profileId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Bookmarks
            .AsNoTracking()
            .Include(b => b.Node)
            .Where(b => b.ProfileId == profileId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<bool> IsBookmarkedAsync(Guid profileId, Guid nodeId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.Bookmarks.AnyAsync(b => b.ProfileId == profileId && b.NodeId == nodeId, ct);
    }

    public async Task AddBookmarkAsync(Bookmark bookmark, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var exists = await db.Bookmarks.AnyAsync(
            b => b.ProfileId == bookmark.ProfileId && b.NodeId == bookmark.NodeId, ct);
        if (exists)
            return;

        db.Bookmarks.Add(bookmark);
        await db.SaveChangesAsync(ct);
    }

    public async Task RemoveBookmarkAsync(Guid profileId, Guid nodeId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var bm = await db.Bookmarks.FirstOrDefaultAsync(b => b.ProfileId == profileId && b.NodeId == nodeId, ct);
        if (bm is null)
            return;

        db.Bookmarks.Remove(bm);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<JournalEntry>> GetJournalEntriesAsync(
        Guid profileId,
        Guid? nodeId = null,
        CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var q = db.JournalEntries.AsNoTracking().Where(j => j.ProfileId == profileId);
        if (nodeId.HasValue)
            q = q.Where(j => j.NodeId == nodeId.Value);

        return await q.OrderByDescending(j => j.UpdatedAt).ToListAsync(ct);
    }

    public async Task<JournalEntry?> GetJournalEntryByIdAsync(Guid entryId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        return await db.JournalEntries.AsNoTracking().FirstOrDefaultAsync(j => j.Id == entryId, ct);
    }

    public async Task AddJournalEntryAsync(JournalEntry entry, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.JournalEntries.Add(entry);
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateJournalEntryAsync(JournalEntry entry, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        db.JournalEntries.Update(entry);
        await db.SaveChangesAsync(ct);
    }

    public async Task DeleteJournalEntryAsync(Guid entryId, CancellationToken ct = default)
    {
        await using var db = await _factory.CreateDbContextAsync(ct);
        var existing = await db.JournalEntries.FirstOrDefaultAsync(j => j.Id == entryId, ct);
        if (existing is null)
            return;

        db.JournalEntries.Remove(existing);
        await db.SaveChangesAsync(ct);
    }
}
