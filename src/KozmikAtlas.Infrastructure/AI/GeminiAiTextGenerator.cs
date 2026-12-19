using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;

namespace KozmikAtlas.Infrastructure.AI;

public sealed class GeminiAiTextGenerator : IAiTextGenerator
{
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
                $"Google Gemini API'den {liveModels.Count} güncel model çekildi.");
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
        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
        var payload = new
        {
            contents = new[]
            {
                new { role = "user", parts = new[] { new { text = "Yalnızca 'Hazır' yaz." } } }
            },
            generationConfig = new { temperature = 0.0, maxOutputTokens = 128 }
        };

        var timeout = settingsToTest.TimeoutSeconds is < 5 or > 120 ? 15 : settingsToTest.TimeoutSeconds;
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(timeout));

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            request.Headers.Add("x-goog-api-key", settingsToTest.ApiKey.Trim());
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
            var responseBody = await response.Content.ReadAsStringAsync(timeoutCts.Token);
            sw.Stop();

            if (response.IsSuccessStatusCode)
            {
                return new AiConnectionTestResult(
                    true,
                    $"Bağlantı başarılı! Google Gemini ({model}) {sw.ElapsedMilliseconds} ms içinde yanıt verdi.",
                    model,
                    sw.ElapsedMilliseconds);
            }

            var mapped = MapHttpError(response.StatusCode, model, responseBody);
            return new AiConnectionTestResult(
                false,
                mapped.UserFriendlyError ?? $"HTTP {(int)response.StatusCode} hatası.",
                model,
                sw.ElapsedMilliseconds);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            sw.Stop();
            return new AiConnectionTestResult(false, $"Bağlantı {timeout} sn içinde zaman aşımına uğradı.", model, sw.ElapsedMilliseconds);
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

        var endpoint = $"https://generativelanguage.googleapis.com/v1beta/models/{Uri.EscapeDataString(model)}:generateContent";
        var contents = BuildGeminiContents(context);

        var payload = new
        {
            systemInstruction = new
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
            },
            contents,
            generationConfig = new
            {
                temperature = 0.4,
                maxOutputTokens = 2048
            }
        };

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(settings.TimeoutSeconds));

        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
            // Send API key in header rather than query string so URLs never carry secrets
            request.Headers.Add("x-goog-api-key", settings.ApiKey);
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var response = await _httpClient.SendAsync(request, timeoutCts.Token);
            var responseBody = await response.Content.ReadAsStringAsync(timeoutCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                _logger.Warn($"Gemini API HTTP {(int)response.StatusCode} döndürdü (model: {model}).");
                return MapHttpError(response.StatusCode, model, responseBody);
            }

            var text = ExtractCandidateText(responseBody);
            if (string.IsNullOrWhiteSpace(text))
            {
                return new AiGeneratorResult(
                    false,
                    null,
                    "EMPTY_RESPONSE",
                    "Gemini servisinden boş yanıt döndü. Lütfen sorunuzu biraz daha açık yazarak yeniden deneyin.",
                    model);
            }

            return new AiGeneratorResult(true, text, null, null, model);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.Warn($"Gemini API zaman aşımına uğradı ({settings.TimeoutSeconds} sn).");
            return new AiGeneratorResult(
                false,
                null,
                "TIMEOUT",
                $"Gemini servisi {settings.TimeoutSeconds} saniye içinde yanıt vermedi. İnternet bağlantınızı kontrol edip yeniden deneyebilirsiniz.",
                model);
        }
        catch (HttpRequestException ex)
        {
            _logger.Error("Gemini API ağ bağlantı hatası.", ex);
            return new AiGeneratorResult(
                false,
                null,
                "NETWORK_ERROR",
                "Gemini sunucusuna bağlanılamadı. İnternet bağlantınızı kontrol edin; temel keşif özellikleri çevrimdışı çalışmaya devam eder.",
                model);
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
        var models = new List<string>();
        try
        {
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("models", out var arr) || arr.ValueKind != JsonValueKind.Array)
                return models;

            foreach (var item in arr.EnumerateArray())
            {
                if (!item.TryGetProperty("name", out var nameProp) || nameProp.ValueKind != JsonValueKind.String)
                    continue;

                var rawName = nameProp.GetString() ?? string.Empty;
                var id = rawName.StartsWith("models/", StringComparison.OrdinalIgnoreCase)
                    ? rawName["models/".Length..]
                    : rawName;

                if (!id.StartsWith("gemini-", StringComparison.OrdinalIgnoreCase))
                    continue;

                // Exclude specialized non-chat models (embedding, image-only, tts, robotics, veo)
                if (id.Contains("embedding", StringComparison.OrdinalIgnoreCase) ||
                    id.Contains("tts", StringComparison.OrdinalIgnoreCase) ||
                    id.Contains("image", StringComparison.OrdinalIgnoreCase) ||
                    id.Contains("robotics", StringComparison.OrdinalIgnoreCase) ||
                    id.StartsWith("gemini-1.", StringComparison.OrdinalIgnoreCase) ||
                    id.StartsWith("gemini-2.0", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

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

                if (supportsGenerate)
                    models.Add(id);
            }
        }
        catch
        {
            return models;
        }

        // Order newest generations first (e.g. gemini-4 -> gemini-3.8 -> gemini-3.1 -> gemini-3 -> gemini-2.5)
        return models
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(m => m, StringComparer.OrdinalIgnoreCase)
            .ToList();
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

    private static string? ExtractCandidateText(string json)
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
            if (part.TryGetProperty("text", out var textProp) && textProp.ValueKind == JsonValueKind.String)
                sb.AppendLine(textProp.GetString());
        }

        return sb.ToString().Trim();
    }
}
