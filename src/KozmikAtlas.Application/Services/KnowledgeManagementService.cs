using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Events;
using KozmikAtlas.Domain.Builders;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;
using KozmikAtlas.Domain.Factories;

namespace KozmikAtlas.Application.Services;

public sealed class KnowledgeManagementService
{
    private readonly IKnowledgeRepository _repo;
    private readonly IKnowledgeNodeFactory _nodeFactory;
    private readonly IExplorationEventPublisher _eventPublisher;
    private readonly IAppLogger _logger;

    public KnowledgeManagementService(
        IKnowledgeRepository repo,
        IKnowledgeNodeFactory nodeFactory,
        IExplorationEventPublisher eventPublisher,
        IAppLogger logger)
    {
        _repo = repo;
        _nodeFactory = nodeFactory;
        _eventPublisher = eventPublisher;
        _logger = logger;
    }

    public async Task<OperationResult<Guid>> SaveNodeAsync(SaveNodeRequest request, CancellationToken ct = default)
    {
        try
        {
            if (!request.Id.HasValue || request.Id.Value == Guid.Empty)
            {
                var spec = new KnowledgeNodeCreationSpec(
                    request.NodeType,
                    request.Title,
                    request.Summary,
                    request.Domain,
                    request.Difficulty,
                    request.Tags,
                    request.QuestionText,
                    request.LearningObjective,
                    request.WhatWeKnow,
                    request.WhatWeDoNotKnow,
                    request.Definition,
                    request.KeyTakeaway,
                    request.Claim,
                    request.UncertaintyNote,
                    request.FalsifiabilityNote,
                    request.EvidenceDescription,
                    request.EvidenceStrength,
                    request.MethodologyNote);

                KnowledgeNode created = _nodeFactory.Create(spec);
                await _repo.AddNodeAsync(created, ct);
                _eventPublisher.Publish(new KnowledgeNodeMutatedEvent(created.Id, created.Title, "eklendi", DateTime.UtcNow));
                return OperationResult<Guid>.Ok(created.Id, $"'{created.Title}' düğümü başarıyla oluşturuldu.");
            }

            var existing = await _repo.GetNodeByIdAsync(request.Id.Value, ct);
            if (existing is null)
                return OperationResult<Guid>.Fail("Güncellenecek bilgi düğümü bulunamadı.");

            existing.Rename(request.Title);
            existing.UpdateSummary(request.Summary);
            existing.UpdateMetadata(request.Domain, request.Difficulty, request.Tags);

            switch (existing)
            {
                case QuestionNode q:
                    q.UpdateQuestionDetails(
                        request.QuestionText ?? request.Title,
                        request.LearningObjective ?? "Sorunun bilimsel çerçevesini kavramak",
                        request.WhatWeKnow ?? string.Empty,
                        request.WhatWeDoNotKnow ?? string.Empty);
                    break;
                case ConceptNode c:
                    c.UpdateConceptDetails(request.Definition ?? request.Summary, request.KeyTakeaway);
                    break;
                case HypothesisNode h:
                    h.UpdateHypothesisDetails(
                        request.Claim ?? string.Empty,
                        request.UncertaintyNote ?? string.Empty,
                        request.FalsifiabilityNote);
                    break;
                case EvidenceNode e:
                    e.UpdateEvidenceDetails(
                        request.EvidenceDescription ?? string.Empty,
                        request.EvidenceStrength ?? EvidenceStrength.Orta,
                        request.MethodologyNote);
                    break;
            }

            await _repo.UpdateNodeAsync(existing, ct);
            _eventPublisher.Publish(new KnowledgeNodeMutatedEvent(existing.Id, existing.Title, "güncellendi", DateTime.UtcNow));
            return OperationResult<Guid>.Ok(existing.Id, $"'{existing.Title}' düğümü güncellendi.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<Guid>.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Bilgi düğümü kaydedilirken hata oluştu.", ex);
            return OperationResult<Guid>.Fail("Bilgi düğümü kaydedilirken beklenmeyen bir veritabanı hatası oluştu.");
        }
    }

    public async Task<NodeDependencySummary> GetNodeDependenciesAsync(Guid nodeId, CancellationToken ct = default) =>
        await _repo.GetNodeDependenciesAsync(nodeId, ct);

    public async Task<OperationResult> DeleteNodeAsync(Guid nodeId, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repo.GetNodeByIdAsync(nodeId, ct);
            if (existing is null)
                return OperationResult.Fail("Silinecek bilgi düğümü bulunamadı.");

            await _repo.DeleteNodeAsync(nodeId, ct);
            _eventPublisher.Publish(new KnowledgeNodeMutatedEvent(existing.Id, existing.Title, "silindi", DateTime.UtcNow));
            return OperationResult.Ok($"'{existing.Title}' düğümü ve ilişkili bağlantıları temizlenerek silindi.");
        }
        catch (Exception ex)
        {
            _logger.Error("Bilgi düğümü silinirken hata oluştu.", ex);
            return OperationResult.Fail("Bilgi düğümü silinirken bir hata oluştu.");
        }
    }

    public async Task<IReadOnlyList<RelationDto>> GetAllRelationsAsync(CancellationToken ct = default)
    {
        var relations = await _repo.GetAllRelationsAsync(ct);
        return relations
            .Where(r => r.SourceNode is not null && r.TargetNode is not null)
            .Select(r => new RelationDto(
                r.Id,
                r.SourceNodeId,
                r.SourceNode!.Title,
                r.SourceNode.NodeTypeName,
                r.TargetNodeId,
                r.TargetNode!.Title,
                r.TargetNode.NodeTypeName,
                r.RelationType,
                r.RelationType.ToDisplayName(),
                r.Label))
            .OrderBy(r => r.SourceNodeTitle)
            .ToList();
    }

    public async Task<OperationResult<Guid>> SaveRelationAsync(SaveRelationRequest request, CancellationToken ct = default)
    {
        try
        {
            if (await _repo.RelationExistsAsync(request.SourceNodeId, request.TargetNodeId, request.RelationType, request.Id, ct))
                return OperationResult<Guid>.Fail("Aynı düğümler arasında bu türde bir ilişki zaten tanımlı.");

            if (!request.Id.HasValue || request.Id.Value == Guid.Empty)
            {
                var rel = new KnowledgeRelation(
                    Guid.NewGuid(),
                    request.SourceNodeId,
                    request.TargetNodeId,
                    request.RelationType,
                    request.Label);

                await _repo.AddRelationAsync(rel, ct);
                return OperationResult<Guid>.Ok(rel.Id, "Yeni bilgi ilişkisi eklendi.");
            }

            var all = await _repo.GetAllRelationsAsync(ct);
            var existing = all.FirstOrDefault(r => r.Id == request.Id.Value);
            if (existing is null)
                return OperationResult<Guid>.Fail("Güncellenecek ilişki kaydı bulunamadı.");

            existing.Update(request.RelationType, request.Label);
            await _repo.UpdateRelationAsync(existing, ct);
            return OperationResult<Guid>.Ok(existing.Id, "İlişki kaydı güncellendi.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<Guid>.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("İlişki kaydedilirken hata oluştu.", ex);
            return OperationResult<Guid>.Fail("İlişki kaydedilirken beklenmeyen bir hata oluştu.");
        }
    }

    public async Task<OperationResult> DeleteRelationAsync(Guid relationId, CancellationToken ct = default)
    {
        try
        {
            await _repo.DeleteRelationAsync(relationId, ct);
            return OperationResult.Ok("İlişki silindi.");
        }
        catch (Exception ex)
        {
            _logger.Error("İlişki silinirken hata oluştu.", ex);
            return OperationResult.Fail("İlişki silinirken bir hata oluştu.");
        }
    }

    public async Task<IReadOnlyList<SourceDto>> GetAllSourcesAsync(CancellationToken ct = default)
    {
        var sources = await _repo.GetAllSourcesAsync(ct);
        return sources.Select(s => new SourceDto(
            s.Id,
            s.Title,
            s.AuthorOrOrganization,
            s.Publisher,
            s.Url,
            s.PublishedAt,
            s.AccessedAt,
            s.ReliabilityNote)).ToList();
    }

    public async Task<OperationResult<Guid>> SaveSourceAsync(SaveSourceRequest request, CancellationToken ct = default)
    {
        try
        {
            if (!request.Id.HasValue || request.Id.Value == Guid.Empty)
            {
                var source = new Source(
                    Guid.NewGuid(),
                    request.Title,
                    request.AuthorOrOrganization,
                    request.Publisher,
                    request.Url,
                    request.AccessedAtUtc,
                    request.ReliabilityNote,
                    request.PublishedAtUtc);

                await _repo.AddSourceAsync(source, ct);
                return OperationResult<Guid>.Ok(source.Id, $"'{source.Title}' kaynağı eklendi.");
            }

            var existing = await _repo.GetSourceByIdAsync(request.Id.Value, ct);
            if (existing is null)
                return OperationResult<Guid>.Fail("Güncellenecek kaynak bulunamadı.");

            existing.Update(
                request.Title,
                request.AuthorOrOrganization,
                request.Publisher,
                request.Url,
                request.AccessedAtUtc,
                request.ReliabilityNote,
                request.PublishedAtUtc);

            await _repo.UpdateSourceAsync(existing, ct);
            return OperationResult<Guid>.Ok(existing.Id, $"'{existing.Title}' kaynağı güncellendi.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<Guid>.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Kaynak kaydedilirken hata oluştu.", ex);
            return OperationResult<Guid>.Fail("Kaynak kaydedilirken bir hata oluştu.");
        }
    }

    public async Task<OperationResult> DeleteSourceAsync(Guid sourceId, CancellationToken ct = default)
    {
        try
        {
            await _repo.DeleteSourceAsync(sourceId, ct);
            return OperationResult.Ok("Kaynak kaydı silindi.");
        }
        catch (Exception ex)
        {
            _logger.Error("Kaynak silinirken hata oluştu.", ex);
            return OperationResult.Fail("Kaynak silinirken bir hata oluştu.");
        }
    }

    public async Task<OperationResult> LinkSourceToEvidenceAsync(
        Guid evidenceNodeId,
        Guid sourceId,
        string? note,
        CancellationToken ct = default)
    {
        try
        {
            var node = await _repo.GetNodeByIdAsync(evidenceNodeId, ct);
            if (node is not EvidenceNode)
                return OperationResult.Fail("Kaynak yalnızca bir Kanıt düğümüne doğrudan bağlanabilir.");

            var source = await _repo.GetSourceByIdAsync(sourceId, ct);
            if (source is null)
                return OperationResult.Fail("Seçilen kaynak bulunamadı.");

            await _repo.LinkSourceToEvidenceAsync(evidenceNodeId, sourceId, note, ct);
            return OperationResult.Ok("Kaynak, kanıt düğümüne başarıyla bağlandı.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Kanıt-kaynak bağlantısı eklenirken hata oluştu.", ex);
            return OperationResult.Fail("Kaynak kanıta bağlanırken bir hata oluştu.");
        }
    }

    public async Task<OperationResult> UnlinkSourceFromEvidenceAsync(
        Guid evidenceNodeId,
        Guid sourceId,
        CancellationToken ct = default)
    {
        try
        {
            await _repo.UnlinkSourceFromEvidenceAsync(evidenceNodeId, sourceId, ct);
            return OperationResult.Ok("Kanıt-kaynak bağlantısı kaldırıldı.");
        }
        catch (Exception ex)
        {
            _logger.Error("Kanıt-kaynak bağlantısı kaldırılırken hata oluştu.", ex);
            return OperationResult.Fail("Bağlantı kaldırılırken bir hata oluştu.");
        }
    }

    public async Task<OperationResult<Guid>> SavePathAsync(SavePathRequest request, CancellationToken ct = default)
    {
        try
        {
            if (request.Steps.Count == 0)
                return OperationResult<Guid>.Fail("Bir keşif rotası en az bir adım içermelidir.");

            if (!request.Id.HasValue || request.Id.Value == Guid.Empty)
            {
                var builder = new ExplorationPathBuilder()
                    .WithInfo(request.Title, request.Description, request.Domain, request.Difficulty, request.EstimatedMinutes)
                    .WithStrategy(request.StrategyName)
                    .PublishOnBuild(request.PublishImmediately);

                foreach (var step in request.Steps)
                    builder.AddStep(step.NodeId, step.Prompt, step.IsOptional);

                var path = builder.Build();
                await _repo.SavePathAsync(path, ct);
                _eventPublisher.Publish(new KnowledgeNodeMutatedEvent(path.Id, path.Title, "rota oluşturuldu", DateTime.UtcNow));
                return OperationResult<Guid>.Ok(path.Id, $"'{path.Title}' keşif rotası kaydedildi.");
            }

            var existing = await _repo.GetPathByIdAsync(request.Id.Value, ct);
            if (existing is null)
                return OperationResult<Guid>.Fail("Güncellenecek rota bulunamadı.");

            existing.UpdateInfo(request.Title, request.Description, request.Domain, request.Difficulty, request.EstimatedMinutes);
            existing.ReplaceSteps(request.Steps.Select(s => (s.NodeId, s.Prompt, s.IsOptional)));

            if (request.PublishImmediately && existing.Status == PathStatus.Draft)
                existing.Publish();

            await _repo.UpdatePathAsync(existing, ct);
            return OperationResult<Guid>.Ok(existing.Id, $"'{existing.Title}' keşif rotası güncellendi.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult<Guid>.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Keşif rotası kaydedilirken hata oluştu.", ex);
            return OperationResult<Guid>.Fail("Keşif rotası kaydedilirken bir hata oluştu.");
        }
    }

    public async Task<OperationResult> SetPathStatusAsync(Guid pathId, PathStatus targetStatus, CancellationToken ct = default)
    {
        try
        {
            var existing = await _repo.GetPathByIdAsync(pathId, ct);
            if (existing is null)
                return OperationResult.Fail("Durumu güncellenecek keşif rotası bulunamadı.");

            switch (targetStatus)
            {
                case PathStatus.Published:
                    existing.Publish();
                    break;
                case PathStatus.Archived:
                    existing.Archive();
                    break;
                default:
                    return OperationResult.Fail("Yalnızca Yayında veya Arşiv durumuna geçiş desteklenir.");
            }

            await _repo.UpdatePathAsync(existing, ct);
            _eventPublisher.Publish(new KnowledgeNodeMutatedEvent(existing.Id, existing.Title, $"rota durumu: {existing.Status.ToDisplayName()}", DateTime.UtcNow));
            return OperationResult.Ok($"'{existing.Title}' rotası '{existing.Status.ToDisplayName()}' durumuna alındı.");
        }
        catch (DomainValidationException ex)
        {
            return OperationResult.Fail(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.Error("Rota durumu güncellenirken hata oluştu.", ex);
            return OperationResult.Fail("Rota durumu güncellenemedi.");
        }
    }

    public async Task<OperationResult> DeletePathAsync(Guid pathId, CancellationToken ct = default)
    {
        try
        {
            await _repo.DeletePathAsync(pathId, ct);
            return OperationResult.Ok("Keşif rotası silindi.");
        }
        catch (Exception ex)
        {
            _logger.Error("Keşif rotası silinirken hata oluştu.", ex);
            return OperationResult.Fail("Keşif rotası silinirken bir hata oluştu.");
        }
    }
}
