using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using KozmikAtlas.Domain.Exceptions;

namespace KozmikAtlas.Application.Services;

public sealed class KnowledgeManagementService
{
    private readonly IKnowledgeRepository _repo;
    private readonly IAppLogger _logger;

    public KnowledgeManagementService(IKnowledgeRepository repo, IAppLogger logger)
    {
        _repo = repo;
        _logger = logger;
    }

    public async Task<OperationResult<Guid>> SaveNodeAsync(SaveNodeRequest request, CancellationToken ct = default)
    {
        try
        {
            if (!request.Id.HasValue || request.Id.Value == Guid.Empty)
            {
                KnowledgeNode created = CreateNodeFromRequest(request);
                await _repo.AddNodeAsync(created, ct);
                _logger.Info($"Yeni bilgi düğümü eklendi: {created.Title} ({created.NodeTypeName})");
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
            _logger.Info($"Bilgi düğümü güncellendi: {existing.Title}");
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
            _logger.Info($"Bilgi düğümü silindi: {existing.Title}");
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
                var path = new ExplorationPath(
                    Guid.NewGuid(),
                    request.Title,
                    request.Description,
                    request.Domain,
                    request.Difficulty,
                    request.EstimatedMinutes,
                    request.StrategyName);

                var order = 1;
                foreach (var step in request.Steps)
                    path.AddStep(order++, step.NodeId, step.Prompt, step.IsOptional);

                if (request.PublishImmediately)
                    path.Publish();

                await _repo.SavePathAsync(path, ct);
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

    private static KnowledgeNode CreateNodeFromRequest(SaveNodeRequest r)
    {
        return r.NodeType.Trim().ToLowerInvariant() switch
        {
            "question" or "soru" => new QuestionNode(
                Guid.NewGuid(),
                r.Title,
                r.Summary,
                r.Domain,
                r.Difficulty,
                r.QuestionText ?? string.Empty,
                r.LearningObjective ?? string.Empty,
                r.WhatWeKnow ?? string.Empty,
                r.WhatWeDoNotKnow ?? string.Empty,
                r.Tags),

            "concept" or "kavram" => new ConceptNode(
                Guid.NewGuid(),
                r.Title,
                r.Summary,
                r.Domain,
                r.Difficulty,
                r.Definition ?? string.Empty,
                r.KeyTakeaway,
                r.Tags),

            "hypothesis" or "hipotez" => new HypothesisNode(
                Guid.NewGuid(),
                r.Title,
                r.Summary,
                r.Domain,
                r.Difficulty,
                r.Claim ?? string.Empty,
                r.UncertaintyNote ?? string.Empty,
                r.FalsifiabilityNote,
                r.Tags),

            "evidence" or "kanıt" or "kanit" => new EvidenceNode(
                Guid.NewGuid(),
                r.Title,
                r.Summary,
                r.Domain,
                r.Difficulty,
                r.EvidenceDescription ?? string.Empty,
                r.EvidenceStrength ?? EvidenceStrength.Orta,
                r.MethodologyNote,
                r.Tags),

            _ => throw new DomainValidationException("Geçersiz bilgi düğümü türü. Soru, Kavram, Hipotez veya Kanıt seçilmelidir.")
        };
    }
}
