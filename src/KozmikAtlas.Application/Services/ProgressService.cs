using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Events;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Application.Services;

public sealed class ProgressService
{
    private readonly IPersonalExplorationRepository _personalRepo;
    private readonly IKnowledgeRepository _knowledgeRepo;
    private readonly IExplorationEventPublisher _eventPublisher;
    private readonly IAppLogger _logger;

    public ProgressService(
        IPersonalExplorationRepository personalRepo,
        IKnowledgeRepository knowledgeRepo,
        IExplorationEventPublisher eventPublisher,
        IAppLogger logger)
    {
        _personalRepo = personalRepo;
        _knowledgeRepo = knowledgeRepo;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<string> GetProfileNameAsync(CancellationToken ct = default)
    {
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        return profile.DisplayName;
    }

    public async Task<OperationResult<string>> UpdateProfileNameAsync(string newDisplayName, CancellationToken ct = default)
    {
        try
        {
            var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
            profile.Rename(newDisplayName);
            await _personalRepo.UpdateProfileNameAsync(profile.Id, profile.DisplayName, ct);
            return OperationResult<string>.Ok(profile.DisplayName, $"Gezgin profil adı '{profile.DisplayName}' olarak güncellendi.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<string>.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Profil adı güncellenirken hata oluştu.", ex);
            return OperationResult<string>.Fail("Profil adı güncellenemedi.");
        }
    }

    public async Task<OperationResult<ProgressStatus>> SetNodeProgressAsync(
        Guid nodeId,
        ProgressStatus targetStatus,
        CancellationToken ct = default)
    {
        try
        {
            var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
            var progress = await _personalRepo.GetProgressAsync(profile.Id, nodeId, ct)
                ?? new NodeProgress(Guid.NewGuid(), profile.Id, nodeId);

            switch (targetStatus)
            {
                case ProgressStatus.NotStarted:
                    progress.Reset(DateTime.UtcNow);
                    break;
                case ProgressStatus.InProgress:
                    progress.MarkInProgress(DateTime.UtcNow);
                    break;
                case ProgressStatus.Completed:
                    progress.MarkCompleted(DateTime.UtcNow);
                    break;
                default:
                    return OperationResult<ProgressStatus>.Fail("Geçersiz ilerleme durumu.");
            }

            await _personalRepo.SaveProgressAsync(progress, ct);
            _eventPublisher.Publish(new NodeProgressChangedEvent(nodeId, progress.Status, DateTime.UtcNow));
            return OperationResult<ProgressStatus>.Ok(
                progress.Status,
                $"İlerleme durumu '{progress.Status.ToDisplayName()}' olarak kaydedildi.");
        }
        catch (Exception ex)
        {
            _logger.Error("İlerleme kaydedilirken hata oluştu.", ex);
            return OperationResult<ProgressStatus>.Fail("İlerleme durumu kaydedilemedi.");
        }
    }

    public async Task<OperationResult<bool>> ToggleBookmarkAsync(Guid nodeId, CancellationToken ct = default)
    {
        try
        {
            var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
            var exists = await _personalRepo.IsBookmarkedAsync(profile.Id, nodeId, ct);
            if (exists)
            {
                await _personalRepo.RemoveBookmarkAsync(profile.Id, nodeId, ct);
                _eventPublisher.Publish(new BookmarkToggledEvent(nodeId, false, DateTime.UtcNow));
                return OperationResult<bool>.Ok(false, "Yer imi kaldırıldı.");
            }

            var bookmark = new Bookmark(Guid.NewGuid(), profile.Id, nodeId, DateTime.UtcNow);
            await _personalRepo.AddBookmarkAsync(bookmark, ct);
            _eventPublisher.Publish(new BookmarkToggledEvent(nodeId, true, DateTime.UtcNow));
            return OperationResult<bool>.Ok(true, "Düğüm yer imlerine eklendi.");
        }
        catch (Exception ex)
        {
            _logger.Error("Yer imi güncellenirken hata oluştu.", ex);
            return OperationResult<bool>.Fail("Yer imi işlemi gerçekleştirilemedi.");
        }
    }

    public async Task<IReadOnlyList<BookmarkDto>> GetBookmarksAsync(CancellationToken ct = default)
    {
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var bookmarks = await _personalRepo.GetBookmarksAsync(profile.Id, ct);
        var progressMap = (await _personalRepo.GetAllProgressAsync(profile.Id, ct))
            .ToDictionary(p => p.NodeId, p => p.Status);

        return bookmarks
            .Where(b => b.Node is not null)
            .Select(b => new BookmarkDto(
                b.Id,
                b.NodeId,
                b.Node!.Title,
                b.Node.NodeTypeName,
                b.Node.Domain,
                b.Node.Domain.ToDisplayName(),
                progressMap.GetValueOrDefault(b.NodeId, ProgressStatus.NotStarted),
                b.CreatedAt))
            .OrderByDescending(b => b.CreatedAt)
            .ToList();
    }

    public async Task<IReadOnlyList<JournalEntryDto>> GetJournalEntriesAsync(Guid? nodeId = null, CancellationToken ct = default)
    {
        var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
        var entries = await _personalRepo.GetJournalEntriesAsync(profile.Id, nodeId, ct);
        var nodes = (await _knowledgeRepo.GetAllNodesAsync(ct)).ToDictionary(n => n.Id, n => n.Title);

        return entries
            .OrderByDescending(e => e.UpdatedAt)
            .Select(e => new JournalEntryDto(
                e.Id,
                e.NodeId,
                e.NodeId.HasValue && nodes.TryGetValue(e.NodeId.Value, out var title) ? title : null,
                e.Title,
                e.Body,
                e.CreatedAt,
                e.UpdatedAt))
            .ToList();
    }

    public async Task<OperationResult<Guid>> SaveJournalEntryAsync(
        Guid? entryId,
        Guid? nodeId,
        string title,
        string body,
        CancellationToken ct = default)
    {
        try
        {
            var profile = await _personalRepo.GetOrCreateDefaultProfileAsync(ct);
            if (!entryId.HasValue || entryId.Value == Guid.Empty)
            {
                var entry = new JournalEntry(Guid.NewGuid(), profile.Id, nodeId, title, body, DateTime.UtcNow);
                await _personalRepo.AddJournalEntryAsync(entry, ct);
                return OperationResult<Guid>.Ok(entry.Id, "Kişisel not kaydedildi.");
            }

            var existing = await _personalRepo.GetJournalEntryByIdAsync(entryId.Value, ct);
            if (existing is null)
                return OperationResult<Guid>.Fail("Güncellenecek not bulunamadı.");

            existing.Update(title, body, nodeId);
            await _personalRepo.UpdateJournalEntryAsync(existing, ct);
            return OperationResult<Guid>.Ok(existing.Id, "Kişisel not güncellendi.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<Guid>.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Günlük notu kaydedilirken hata oluştu.", ex);
            return OperationResult<Guid>.Fail("Not kaydedilirken bir hata oluştu.");
        }
    }

    public async Task<OperationResult> DeleteJournalEntryAsync(Guid entryId, CancellationToken ct = default)
    {
        try
        {
            await _personalRepo.DeleteJournalEntryAsync(entryId, ct);
            return OperationResult.Ok("Kişisel not silindi.");
        }
        catch (Exception ex)
        {
            _logger.Error("Günlük notu silinirken hata oluştu.", ex);
            return OperationResult.Fail("Not silinirken bir hata oluştu.");
        }
    }
}
