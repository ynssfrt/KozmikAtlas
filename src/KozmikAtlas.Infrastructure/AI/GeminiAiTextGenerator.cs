using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;

namespace KozmikAtlas.Infrastructure.AI;

public sealed class GeminiAiTextGenerator : IAiTextGenerator
{
    // Matches only standard general-purpose Gemini chat models (Flash, Pro, Flash-Lite) —
    // automatically excludes nano-banana, image, tts, audio, robotics, computer-use, embeddings, dated snapshots, etc.
    private static readonly Regex StandardChatModelRegex = new(
        @"^gemini-(?<maj>\d+)(?:\.(?<min>\d+))?-(?<tier>flash-lite|flash|pro)(?<preview>-preview)?$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private readonly HttpClient _httpClient;
    private readonly IUserSettingsStore _settingsStore;
    private readonly IAppLogger _logger;

    public GeminiAiTextGenerator(
        HttpClient httpClient,
        IUserSettingsStore settingsStore,
        IAppLogger logger)
    {
        _httpClient = httpClient;
        _settingsStore = settingsStore;
        _logger = logger;
    }

    public string ProviderName => "Google Gemini";

    public async Task<AiModelsListResult> ListAvailableModelsAsync(
        string apiKey,
        CancellationToken cancellationToken = default)
    {
        var key = (apiKey ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(key))
        {
            return new AiModelsListResult(
                false,
                GeminiModelCatalog.CuratedModels,
                "Canlı model listesi çekmek için önce Google Gemini API anahtarınızı girin.");
        }

        const string endpoint = "https://generativelanguage.googleapis.com/v1beta/models?pageSize=100";
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
            request.Headers.Add("x-goog-api-key", key);

            using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                var detail = ExtractApiErrorMessage(body);
                return new AiModelsListResult(
                    false,
                    GeminiModelCatalog.CuratedModels,
                    string.IsNullOrWhiteSpace(detail)
                        ? $"Model listesi alınamadı (HTTP {(int)response.StatusCode})."
                        : $"Model listesi alınamadı: {detail}");
            }

            var liveModels = ExtractAvailableGeminiModels(body);
            if (liveModels.Count == 0)
            {
                return new AiModelsListResult(
                    true,
                    GeminiModelCatalog.CuratedModels,
                    "Hesabınız için uyumlu metin modeli bulunamadı; önerilen liste korundu.");
            }

            return new AiModelsListResult(
                true,
                liveModels,
                $"Google Gemini API'den en güncel {liveModels.Count} sohbet modeli seçildi.");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new AiModelsListResult(false, GeminiModelCatalog.CuratedModels, "Model listesi isteği zaman aşımına uğradı.");
        }
        catch (HttpRequestException ex)
        {
            _logger.Error("Gemini model listesi ağ hatası.", ex);
            return new AiModelsListResult(false, GeminiModelCatalog.CuratedModels, "Google Gemini sunucusuna ulaşılamadı. İnternet bağlantınızı kontrol edin.");
        }
    }

    public async Task<AiConnectionTestResult> TestConnectionAsync(
        AiSettingsDto settingsToTest,
        CancellationToken cancellationToken = default)
    {
        var model = GeminiModelCatalog.NormalizeOrUpgradeModel(settingsToTest.ModelName);

        if (!settingsToTest.HasApiKey)
        {
            return new AiConnectionTestResult(
                false,
                "Test için önce bir Google Gemini API anahtarı girin.",
                model,
                0);
        }

        var sw = Stopwatch.StartNew();
        var perAttemptTimeoutSec = Math.Clamp(settingsToTest.TimeoutSeconds, 8, 15);

        // Build candidate list: selected model first, then fast stable fallbacks if overloaded / timed out / quota-limited
        var modelsToTry = new List<string> { model };
        foreach (var fb in new[] { GeminiModelCatalog.StableFallbackModel, "gemini-2.5-flash-lite" })
        {
            if (!modelsToTry.Contains(fb, StringComparer.OrdinalIgnoreCase))
                modelsToTry.Add(fb);
        }

        HttpStatusCode lastStatus = HttpStatusCode.ServiceUnavailable;
        string lastBody = string.Empty;
        string lastModel = model;
        bool timedOut = false;

        try
        {
            for (var i = 0; i < modelsToTry.Count; i++)
            {
                var candidate = modelsToTry[i];
                lastModel = candidate;
                var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(candidate)}:generateContent";
                var payload = new
                {
                    contents = new[]
                    {
                        new { role = "user", parts = new[] { new { text = "Yalnızca 'Hazır' yaz." } } }
                    },
                    generationConfig = BuildGenerationConfig(candidate, isConnectionTest: true)
                };

                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attemptCts.CancelAfter(TimeSpan.FromSeconds(perAttemptTimeoutSec));

                try
                {
                    var (statusCode, responseBody) = await PostGenerateWithRetryAsync(
                        endpoint,
                        settingsToTest.ApiKey.Trim(),
                        JsonSerializer.Serialize(payload),
                        attemptCts.Token);

                    // If a newer Gemini model rejects thinkingConfig with HTTP 400, retry once with plain generationConfig
                    if (statusCode == HttpStatusCode.BadRequest)
                    {
                        var plainPayload = new
                        {
                            contents = payload.contents,
                            generationConfig = new { temperature = 1.0, maxOutputTokens = 128 }
                        };
                        (statusCode, responseBody) = await PostGenerateWithRetryAsync(
                            endpoint,
                            settingsToTest.ApiKey.Trim(),
                            JsonSerializer.Serialize(plainPayload),
                            attemptCts.Token);
                    }

                    lastStatus = statusCode;
                    lastBody = responseBody;

                    if ((int)statusCode is >= 200 and < 300)
                    {
                        sw.Stop();
                        var msg = i == 0
                            ? $"Bağlantı başarılı! Google Gemini ({candidate}) {sw.ElapsedMilliseconds} ms içinde yanıt verdi."
                            : $"Bağlantı başarılı! '{model}' geçici yoğun/kotalı olduğu için '{candidate}' seçildi ({sw.ElapsedMilliseconds} ms). 'Kaydet'e basarak kaydedin.";
                        return new AiConnectionTestResult(true, msg, candidate, sw.ElapsedMilliseconds);
                    }

                    // Do not fallback on invalid API key (401/403)
                    if (statusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                        break;

                    // Fallback on 503 (overloaded), 429 (quota on specific model e.g. Pro), or 404 (unavailable model)
                    if (statusCode is not (HttpStatusCode.ServiceUnavailable or HttpStatusCode.TooManyRequests or HttpStatusCode.NotFound))
                        break;

                    _logger.Warn($"Bağlantı testinde '{candidate}' HTTP {(int)statusCode} döndürdü; sonraki kararlı model deneniyor.");
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
                {
                    timedOut = true;
                    _logger.Warn($"Bağlantı testinde '{candidate}' {perAttemptTimeoutSec} sn içinde yanıt vermedi; sonraki kararlı model deneniyor.");
                }
            }

            sw.Stop();
            if (timedOut && lastStatus == HttpStatusCode.ServiceUnavailable && string.IsNullOrEmpty(lastBody))
            {
                return new AiConnectionTestResult(
                    false,
                    $"Google Gemini modelleri {perAttemptTimeoutSec} sn içinde yanıt vermedi. İnternet/VPN ayarınızı kontrol edip tekrar deneyin.",
                    lastModel,
                    sw.ElapsedMilliseconds);
            }

            var mapped = MapHttpError(lastStatus, lastModel, lastBody);
            return new AiConnectionTestResult(
                false,
                mapped.UserFriendlyError ?? $"HTTP {(int)lastStatus} hatası.",
                lastModel,
                sw.ElapsedMilliseconds);
        }
        catch (HttpRequestException ex)
        {
            sw.Stop();
            _logger.Error("Gemini bağlantı testi ağ hatası.", ex);
            return new AiConnectionTestResult(false, "Google Gemini sunucusuna ulaşılamadı. İnternet bağlantınızı kontrol edin.", model, sw.ElapsedMilliseconds);
        }
    }

    public async Task<AiGeneratorResult> GenerateAsync(
        AiPromptContext context,
        CancellationToken cancellationToken = default)
    {
        var settings = await _settingsStore.LoadAiSettingsAsync(cancellationToken);
        var model = GeminiModelCatalog.NormalizeOrUpgradeModel(settings.ModelName);

        if (!settings.HasApiKey)
        {
            return new AiGeneratorResult(
                false,
                null,
                "MISSING_API_KEY",
                "Google Gemini API anahtarı henüz yapılandırılmamış. Sağ üstteki 'AI Ayarları' penceresinden kendi Gemini API anahtarınızı yerel olarak kaydedebilirsiniz. API anahtarı olmadan da tüm keşif, harita, rota ve karşılaştırma özellikleri çalışmaya devam eder.",
                model);
        }

        var contents = BuildGeminiContents(context);
        var systemInstruction = new
        {
            parts = new[]
            {
                new
                {
                    text = "Sen Kozmik Atlas masaüstü uygulamasının bilimsel keşif rehberisin. " +
                           "Türkçe, anlaşılır, merak uyandıran ama bilimsel dürüstlüğü koruyan bir dille yanıt ver. " +
                           "SANA VERİLEN KAYNAKLAR DIŞINDA YENİ KAYNAK VEYA URL UYDURMA. " +
                           "Kesinleşmiş bilimsel olgularla hipotezleri ve açık soruları birbirine karıştırma. " +
                           "Yanıtını şu 3 kısa başlıkla düzenle:\n" +
                           "1. Bilinenler ve Açıklama\n" +
                           "2. Belirsizlikler ve Açık Noktalar\n" +
                           "3. Merak Uyandıran 2–3 Takip Sorusu"
                }
            }
        };

        var modelsToTry = new List<string> { model };
        if (!modelsToTry.Contains(GeminiModelCatalog.StableFallbackModel, StringComparer.OrdinalIgnoreCase))
            modelsToTry.Add(GeminiModelCatalog.StableFallbackModel);

        HttpStatusCode lastStatus = HttpStatusCode.ServiceUnavailable;
        string lastBody = string.Empty;
        string lastModel = model;

        try
        {
            for (var i = 0; i < modelsToTry.Count; i++)
            {
                var candidate = modelsToTry[i];
                lastModel = candidate;
                var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(candidate)}:generateContent";
                var payload = new
                {
                    systemInstruction,
                    contents,
                    generationConfig = BuildGenerationConfig(candidate, isConnectionTest: false)
                };

                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                attemptCts.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

                try
                {
                    var (statusCode, responseBody) = await PostGenerateWithRetryAsync(
                        endpoint,
                        settings.ApiKey,
                        JsonSerializer.Serialize(payload),
                        attemptCts.Token);

                    // If a model rejects thinkingConfig with HTTP 400, retry once with plain generationConfig
                    if (statusCode == HttpStatusCode.BadRequest)
                    {
                        var plainPayload = new
                        {
                            systemInstruction,
                            contents,
                            generationConfig = new { temperature = 1.0, maxOutputTokens = 2048 }
                        };
                        (statusCode, responseBody) = await PostGenerateWithRetryAsync(
                            endpoint,
                            settings.ApiKey,
                            JsonSerializer.Serialize(plainPayload),
                            attemptCts.Token);
                    }

                    lastStatus = statusCode;
                    lastBody = responseBody;

                    if ((int)statusCode is >= 200 and < 300)
                    {
                        var text = ExtractCandidateText(responseBody);
                        if (string.IsNullOrWhiteSpace(text))
                        {
                            return new AiGeneratorResult(
                                false,
                                null,
                                "EMPTY_RESPONSE",
                                "Gemini servisinden boş yanıt döndü. Lütfen sorunuzu biraz daha açık yazarak yeniden deneyin.",
                                candidate);
                        }

                        return new AiGeneratorResult(true, text, null, null, candidate);
                    }

                    if (statusCode is HttpStatusCode.ServiceUnavailable or HttpStatusCode.TooManyRequests && i + 1 < modelsToTry.Count)
                    {
                        _logger.Warn($"'{candidate}' HTTP {(int)statusCode} döndürdü; kararlı yedek modele ({modelsToTry[i + 1]}) geçiliyor.");
                        continue;
                    }

                    _logger.Warn($"Gemini API HTTP {(int)statusCode} döndürdü (model: {candidate}).");
                    return MapHttpError(statusCode, candidate, responseBody);
                }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested && i + 1 < modelsToTry.Count)
                {
                    _logger.Warn($"'{candidate}' zaman aşımına uğradı; kararlı yedek modele ({modelsToTry[i + 1]}) geçiliyor.");
                }
            }

            return MapHttpError(lastStatus, lastModel, lastBody);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.Warn($"Gemini API zaman aşımına uğradı ({settings.TimeoutSeconds} sn).");
            return new AiGeneratorResult(
                false,
                null,
                "TIMEOUT",
                $"Gemini servisi {settings.TimeoutSeconds} saniye içinde yanıt vermedi. İnternet bağlantınızı kontrol edip yeniden deneyebilirsiniz.",
                lastModel);
        }
        catch (HttpRequestException ex)
        {
            _logger.Error("Gemini API ağ bağlantı hatası.", ex);
            return new AiGeneratorResult(
                false,
                null,
                "NETWORK_ERROR",
                "Gemini sunucusuna bağlanılamadı. İnternet bağlantınızı kontrol edin; temel keşif özellikleri çevrimdışı çalışmaya devam eder.",
                lastModel);
        }
    }

    private static List<object> BuildGeminiContents(AiPromptContext ctx)
    {
        var contents = new List<object>();

        if (ctx.ConversationHistory is { Count: > 0 })
        {
            // Seed grounded scientific context on the initial user turn, then replay recent conversation turns
            contents.Add(new
            {
                role = "user",
                parts = new[] { new { text = BuildGroundedContextHeader(ctx) } }
            });
            contents.Add(new
            {
                role = "model",
                parts = new[] { new { text = "Bağlamı ve doğrulanabilir kaynak listesini aldım; sorularınızı bu çerçevede yanıtlamaya hazırım." } }
            });

            foreach (var turn in ctx.ConversationHistory)
            {
                var geminiRole = string.Equals(turn.Role, "assistant", StringComparison.OrdinalIgnoreCase)
                    ? "model"
                    : "user";
                contents.Add(new
                {
                    role = geminiRole,
                    parts = new[] { new { text = turn.Text } }
                });
            }

            contents.Add(new
            {
                role = "user",
                parts = new[] { new { text = ctx.UserQuestion } }
            });

            return contents;
        }

        contents.Add(new
        {
            role = "user",
            parts = new[] { new { text = BuildGroundedPrompt(ctx) } }
        });

        return contents;
    }

    private static string BuildGroundedContextHeader(AiPromptContext ctx)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Keşif Alanı: {ctx.DomainName}");
        sb.AppendLine($"Düğüm Türü: {ctx.NodeTypeName}");
        sb.AppendLine($"Başlık: {ctx.NodeTitle}");
        sb.AppendLine($"Bilimsel Statü: {ctx.EpistemicBanner}");
        sb.AppendLine($"Özet: {ctx.NodeSummary}");
        sb.AppendLine();
        sb.AppendLine("Ayrıntılı Bağlam:");
        sb.AppendLine(ctx.DetailedContent);

        if (ctx.RelatedTitles.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Haritadaki İlişkili Düğümler:");
            foreach (var rel in ctx.RelatedTitles.Take(8))
                sb.AppendLine($"- {rel}");
        }

        sb.AppendLine();
        sb.AppendLine("Doğrulanabilir Kaynak Listesi (sadece bunlara atıf yap, yeni URL uydurma):");
        if (ctx.Sources.Count == 0)
        {
            sb.AppendLine("- Bu düğüme doğrudan bağlı kaynak kaydı henüz eklenmemiş.");
        }
        else
        {
            foreach (var src in ctx.Sources)
                sb.AppendLine($"- {src.Title} | {src.AuthorOrOrganization} ({src.Publisher}) | Güvenilirlik: {src.ReliabilityNote}");
        }

        return sb.ToString();
    }

    private static string BuildGroundedPrompt(AiPromptContext ctx)
    {
        var sb = new StringBuilder(BuildGroundedContextHeader(ctx));
        sb.AppendLine();
        sb.AppendLine($"Kullanıcının Sorusu / İsteği: {ctx.UserQuestion}");
        return sb.ToString();
    }

    private async Task<(HttpStatusCode StatusCode, string Body)> PostGenerateWithRetryAsync(
        string endpoint,
        string apiKey,
        string payloadJson,
        CancellationToken cancellationToken)
    {
        HttpStatusCode lastStatus = HttpStatusCode.ServiceUnavailable;
        string lastBody = string.Empty;

        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("x-goog-api-key", apiKey);
            request.Content = new StringContent(payloadJson, Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, cancellationToken);
            lastStatus = response.StatusCode;
            lastBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (response.IsSuccessStatusCode || response.StatusCode != HttpStatusCode.ServiceUnavailable)
                return (lastStatus, lastBody);

            if (attempt == 0)
                await Task.Delay(800, cancellationToken);
        }

        return (lastStatus, lastBody);
    }

    private static AiGeneratorResult MapHttpError(HttpStatusCode statusCode, string model, string? responseBody = null)
    {
        var apiDetail = ExtractApiErrorMessage(responseBody);
        var detailSuffix = string.IsNullOrWhiteSpace(apiDetail) ? string.Empty : $" ({apiDetail})";

        return statusCode switch
        {
            HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.BadRequest or HttpStatusCode.NotFound =>
                new AiGeneratorResult(
                    false,
                    null,
                    "AUTH_OR_REQUEST_ERROR",
                    $"Gemini API anahtarı geçersiz veya '{model}' modeli bu hesapta etkin değil{detailSuffix}. 'Gemini Ayarları'ndan '↻ Modelleri Getir' ile güncel modelleri çekebilirsiniz.",
                    model),
            HttpStatusCode.TooManyRequests =>
                new AiGeneratorResult(
                    false,
                    null,
                    "RATE_LIMITED",
                    "Gemini API kullanım kotası veya hız sınırına ulaşıldı. Kısa bir süre bekleyip tekrar deneyebilirsiniz.",
                    model),
            HttpStatusCode.ServiceUnavailable =>
                new AiGeneratorResult(
                    false,
                    null,
                    "OVERLOADED_503",
                    $"'{model}' modeli şu an Google sunucularında geçici olarak çok yoğun (HTTP 503). Listeden 'gemini-2.5-flash' modelini seçip tekrar deneyebilirsiniz.",
                    model),
            _ =>
                new AiGeneratorResult(
                    false,
                    null,
                    $"HTTP_{(int)statusCode}",
                    $"Gemini servisi geçici bir hata döndürdü (HTTP {(int)statusCode}){detailSuffix}. Lütfen daha sonra yeniden deneyin.",
                    model)
        };
    }

    public static IReadOnlyList<string> ExtractAvailableGeminiModels(string json)
    {
        var candidates = new List<(string Id, int Major, int Minor, string Tier, bool IsPreview)>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("models", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return Array.Empty<string>();

            foreach (var item in arr.EnumerateArray())
            {
                if (!item.TryGetProperty("name", out var nameProp) || nameProp.ValueKind != JsonValueKind.String)
                    continue;

                var rawName = nameProp.GetString() ?? string.Empty;
                var id = rawName.StartsWith("models/", StringComparison.OrdinalIgnoreCase)
                    ? rawName["models/".Length..]
                    : rawName;

                var match = StandardChatModelRegex.Match(id);
                if (!match.Success)
                    continue;

                var major = int.Parse(match.Groups["maj"].Value);
                var minor = match.Groups["min"].Success ? int.Parse(match.Groups["min"].Value) : 0;

                // Keep only modern generations (2.5+)
                if (major < 2 || (major == 2 && minor < 5))
                    continue;

                var supportsGenerate = false;
                if (item.TryGetProperty("supportedGenerationMethods", out var methods) && methods.ValueKind == JsonValueKind.Array)
                {
                    foreach (var m in methods.EnumerateArray())
                    {
                        if (string.Equals(m.GetString(), "generateContent", StringComparison.OrdinalIgnoreCase))
                        {
                            supportsGenerate = true;
                            break;
                        }
                    }
                }

                if (!supportsGenerate)
                    continue;

                var tier = match.Groups["tier"].Value.ToLowerInvariant();
                var isPreview = match.Groups["preview"].Success;
                candidates.Add((id, major, minor, tier, isPreview));
            }
        }
        catch
        {
            return Array.Empty<string>();
        }

        // Select at most 3 cleanest, newest models across the 3 core tiers:
        // 1. Best Flash (default fast model), 2. Best Pro (deep reasoning), 3. Best Flash-Lite (lightweight)
        var picked = new List<string>();
        foreach (var tier in new[] { "flash", "pro", "flash-lite" })
        {
            var best = candidates
                .Where(c => c.Tier == tier)
                .OrderByDescending(c => c.Major)
                .ThenByDescending(c => c.Minor)
                .ThenBy(c => c.IsPreview ? 1 : 0) // prefer GA over preview at same version
                .FirstOrDefault();

            if (!string.IsNullOrEmpty(best.Id))
                picked.Add(best.Id);
        }

        // If fewer than 3 tiers were returned, fill remaining slots (up to 3 total) with stable 2.5-flash if present
        if (picked.Count < 3)
        {
            foreach (var extra in candidates
                         .OrderByDescending(c => c.Major)
                         .ThenByDescending(c => c.Minor)
                         .ThenBy(c => c.IsPreview ? 1 : 0)
                         .Select(c => c.Id))
            {
                if (picked.Count >= 3)
                    break;
                if (!picked.Contains(extra, StringComparer.OrdinalIgnoreCase))
                    picked.Add(extra);
            }
        }

        return picked.Take(3).ToList();
    }

    private static string? ExtractApiErrorMessage(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("error", out var err) &&
                err.TryGetProperty("message", out var msg) &&
                msg.ValueKind == JsonValueKind.String)
            {
                var text = msg.GetString()?.Trim();
                if (!string.IsNullOrWhiteSpace(text) && !text.Contains("AIza", StringComparison.Ordinal))
                    return text.Length <= 160 ? text : text[..157] + "...";
            }
        }
        catch
        {
        }

        return null;
    }

    public static object BuildGenerationConfig(string model, bool isConnectionTest)
    {
        var isGemini3OrNewer =
            model.StartsWith("gemini-3", StringComparison.OrdinalIgnoreCase) ||
            model.StartsWith("gemini-4", StringComparison.OrdinalIgnoreCase);
        var isPro = model.Contains("-pro", StringComparison.OrdinalIgnoreCase);

        if (isGemini3OrNewer)
        {
            // Google recommends temperature=1.0 and thinkingLevel="LOW" across all Gemini 3+ tiers
            // (Flash, Flash-Lite, and Pro) for fast, reliable responses without 400 errors.
            return new
            {
                temperature = 1.0,
                maxOutputTokens = isConnectionTest ? 128 : 2048,
                thinkingConfig = new { thinkingLevel = "LOW" }
            };
        }

        if (model.StartsWith("gemini-2.5", StringComparison.OrdinalIgnoreCase) && !isPro)
        {
            return new
            {
                temperature = isConnectionTest ? 0.2 : 0.4,
                maxOutputTokens = isConnectionTest ? 64 : 2048,
                thinkingConfig = new { thinkingBudget = isConnectionTest ? 0 : 256 }
            };
        }

        return new
        {
            temperature = isConnectionTest ? 0.2 : 0.4,
            maxOutputTokens = isConnectionTest ? 256 : 2048
        };
    }

    public static string? ExtractCandidateText(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
            candidates.ValueKind != JsonValueKind.Array ||
            candidates.GetArrayLength() == 0)
        {
            return null;
        }

        var first = candidates[0];
        if (!first.TryGetProperty("content", out var content) ||
            !content.TryGetProperty("parts", out var parts) ||
            parts.ValueKind != JsonValueKind.Array)
        {
            return null;
        }

        var sb = new StringBuilder();
        foreach (var part in parts.EnumerateArray())
        {
            // Skip internal model thought blocks so only the clean user-facing answer is returned
            if (part.TryGetProperty("thought", out var thoughtProp) &&
                thoughtProp.ValueKind == JsonValueKind.True)
            {
                continue;
            }

            if (part.TryGetProperty("text", out var textProp) && textProp.ValueKind == JsonValueKind.String)
                sb.AppendLine(textProp.GetString());
        }

        return sb.ToString().Trim();
    }
}
