using System.Collections.Concurrent;
using System.Diagnostics;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;

namespace KozmikAtlas.Infrastructure.AI;

/// <summary>
/// GoF Decorator Pattern: Adds latency telemetry and safe structured logging around any <see cref="IAiTextGenerator"/>.
/// </summary>
public sealed class LoggingAiTextGeneratorDecorator : IAiTextGenerator
{
    private readonly IAiTextGenerator _inner;
    private readonly IAppLogger _logger;

    public LoggingAiTextGeneratorDecorator(IAiTextGenerator inner, IAppLogger logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public string ProviderName => _inner.ProviderName;

    public async Task<AiGeneratorResult> GenerateAsync(
        AiPromptContext context,
        CancellationToken cancellationToken = default)
    {
        var sw = Stopwatch.StartNew();
        var result = await _inner.GenerateAsync(context, cancellationToken);
        sw.Stop();

        if (result.IsSuccess)
        {
            _logger.Info($"AI yanıtı üretildi ({ProviderName}/{result.ModelUsed}) • {sw.ElapsedMilliseconds} ms • Düğüm: {context.NodeTitle}");
        }
        else
        {
            _logger.Warn($"AI isteği başarısız ({ProviderName}/{result.ModelUsed}) • Kod: {result.ErrorCode} • {sw.ElapsedMilliseconds} ms");
        }

        return result;
    }

    public async Task<AiConnectionTestResult> TestConnectionAsync(
        AiSettingsDto settingsToTest,
        CancellationToken cancellationToken = default)
    {
        var result = await _inner.TestConnectionAsync(settingsToTest, cancellationToken);
        _logger.Info($"AI bağlantı testi ({ProviderName}/{result.ModelUsed}): {(result.IsSuccess ? "BAŞARILI" : "BAŞARISIZ")} ({result.ElapsedMilliseconds} ms)");
        return result;
    }

    public async Task<AiModelsListResult> ListAvailableModelsAsync(
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        var result = await _inner.ListAvailableModelsAsync(apiKey, cancellationToken);
        _logger.Info($"AI model listesi sorgusu ({ProviderName}): {(result.IsSuccess ? $"{result.Models.Count} model" : "BAŞARISIZ")}");
        return result;
    }
}

/// <summary>
/// GoF Decorator Pattern: Caches successful AI responses in memory per (NodeTitle, Question) to conserve API quota.
/// </summary>
public sealed class CachingAiTextGeneratorDecorator : IAiTextGenerator
{
    private readonly IAiTextGenerator _inner;
    private readonly TimeSpan _ttl;
    private readonly ConcurrentDictionary<string, CacheEntry> _cache = new(StringComparer.OrdinalIgnoreCase);

    public CachingAiTextGeneratorDecorator(IAiTextGenerator inner, TimeSpan? ttl = null)
    {
        _inner = inner;
        _ttl = ttl ?? TimeSpan.FromMinutes(10);
    }

    public string ProviderName => _inner.ProviderName;

    public async Task<AiGeneratorResult> GenerateAsync(
        AiPromptContext context,
        CancellationToken cancellationToken = default)
    {
        var historyCount = context.ConversationHistory?.Count ?? 0;
        var lastTurn = historyCount > 0 ? context.ConversationHistory![historyCount - 1].Text : string.Empty;
        var key = $"{context.NodeTitle}||{historyCount}||{lastTurn.GetHashCode()}||{context.UserQuestion.Trim()}";
        if (_cache.TryGetValue(key, out var entry) && DateTime.UtcNow - entry.StoredAtUtc <= _ttl)
        {
            return entry.Result;
        }

        var fresh = await _inner.GenerateAsync(context, cancellationToken);
        if (fresh.IsSuccess && !string.IsNullOrWhiteSpace(fresh.GeneratedText))
        {
            _cache[key] = new CacheEntry(fresh, DateTime.UtcNow);
        }

        return fresh;
    }

    public Task<AiConnectionTestResult> TestConnectionAsync(
        AiSettingsDto settingsToTest,
        CancellationToken cancellationToken = default) =>
        _inner.TestConnectionAsync(settingsToTest, cancellationToken);

    public Task<AiModelsListResult> ListAvailableModelsAsync(
        string apiKey,
        CancellationToken cancellationToken = default) =>
        _inner.ListAvailableModelsAsync(apiKey, cancellationToken);

    private sealed record CacheEntry(AiGeneratorResult Result, DateTime StoredAtUtc);
}
