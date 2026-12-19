using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;
using KozmikAtlas.Application.Services;
using KozmikAtlas.Infrastructure;
using KozmikAtlas.Infrastructure.AI;
using KozmikAtlas.Infrastructure.Configuration;
using KozmikAtlas.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;

namespace KozmikAtlas.Tests;

public sealed class AiGuideAndArchitectureTests : IDisposable
{
    private readonly string _tempRoot;
    private readonly ServiceProvider _sp;

    public AiGuideAndArchitectureTests()
    {
        _tempRoot = Path.Combine(Path.GetTempPath(), $"KozmikAtlas_AiTest_{Guid.NewGuid():N}");
        var services = new ServiceCollection();
        services.AddKozmikAtlasServices(_tempRoot);
        _sp = services.BuildServiceProvider();

        _sp.GetRequiredService<AtlasDatabaseInitializer>().InitializeAsync().GetAwaiter().GetResult();
    }

    [Fact]
    public async Task AiGuideService_Returns_Grounded_Answer_With_Sources_And_Disclaimer()
    {
        var repo = _sp.GetRequiredService<IKnowledgeRepository>();
        var logger = _sp.GetRequiredService<IAppLogger>();
        var firstQuestion = (await repo.GetAllNodesAsync()).First(n => n.NodeTypeName == "Soru");

        var fakeGen = new FakeAiGenerator(new AiGeneratorResult(
            true,
            "1. Bilinenler: CMB gözlemleri erken evreni destekler.\n2. Belirsizlikler: Planck öncesi bilinmiyor.\n3. Takip Soruları: ...",
            null,
            null,
            "gemini-2.5-flash"));

        var guide = new AiGuideService(repo, fakeGen, logger);
        var answer = await guide.ExplainAsync(firstQuestion.Id, "Sade dille açıkla");

        Assert.True(answer.IsSuccess);
        Assert.Contains("CMB", answer.Content);
        Assert.NotEmpty(answer.ContextSources);
        Assert.Contains("doğrulanmış bilimsel kaynak yerine geçmez", answer.EpistemicDisclaimer);
        Assert.NotNull(fakeGen.LastContext);
        Assert.Equal(firstQuestion.Title, fakeGen.LastContext!.NodeTitle);
    }

    [Fact]
    public async Task GeminiGenerator_Handles_Missing_ApiKey_Gracefully_Without_Throwing()
    {
        var repo = _sp.GetRequiredService<IKnowledgeRepository>();
        var guide = _sp.GetRequiredService<IAiGuide>();
        var firstNode = (await repo.GetAllNodesAsync()).First();

        // Default temp settings have NO API key
        var answer = await guide.ExplainAsync(firstNode.Id, "Bunu açıklar mısın?");

        Assert.False(answer.IsSuccess);
        Assert.Equal("MISSING_API_KEY", answer.ErrorCode);
        Assert.Contains("AI Ayarları", answer.ErrorMessage);
    }

    [Fact]
    public async Task GeminiGenerator_TestConnection_Rejects_Empty_Key_And_SettingsStore_Persists_Theme()
    {
        var generator = _sp.GetRequiredService<IAiTextGenerator>();
        var settingsStore = _sp.GetRequiredService<IUserSettingsStore>();

        var testRes = await generator.TestConnectionAsync(new AiSettingsDto("Google Gemini", "gemini-2.5-flash", "", 15, true));
        Assert.False(testRes.IsSuccess);
        Assert.Contains("API anahtarı", testRes.Message);

        await settingsStore.SaveAiSettingsAsync(new AiSettingsDto("Google Gemini", "gemini-2.5-pro", "", 25, IsDarkTheme: true));
        var reloaded = await settingsStore.LoadAiSettingsAsync();
        Assert.True(reloaded.IsDarkTheme);
        Assert.Equal("gemini-2.5-pro", reloaded.ModelName);
        Assert.Equal(25, reloaded.TimeoutSeconds);
    }

    [Fact]
    public async Task GeminiModelCatalog_Upgrades_Legacy_Models_And_Parses_Live_Model_List()
    {
        Assert.Equal(GeminiModelCatalog.DefaultModel, GeminiModelCatalog.NormalizeOrUpgradeModel(""));
        Assert.Equal(GeminiModelCatalog.DefaultModel, GeminiModelCatalog.NormalizeOrUpgradeModel("gemini-2.0-flash"));
        Assert.Equal(GeminiModelCatalog.DefaultModel, GeminiModelCatalog.NormalizeOrUpgradeModel("gemini-1.5-pro"));
        Assert.Equal("gemini-3.1-pro-preview", GeminiModelCatalog.NormalizeOrUpgradeModel("gemini-3.1-pro-preview"));
        Assert.Equal("gemini-2.5-flash", GeminiModelCatalog.NormalizeOrUpgradeModel("gemini-2.5-flash"));

        const string sampleJson = """
        {
          "models": [
            { "name": "models/gemini-2.0-flash", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-2.5-flash", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-2.5-flash-lite", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-2.5-pro", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-3-flash-preview", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-3.1-pro-preview", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-3.1-flash-lite-preview", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-4-hydrogen", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/nano-banana-pro-preview", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-3.1-flash-image-preview", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-2.5-computer-use-preview", "supportedGenerationMethods": ["generateContent"] },
            { "name": "models/gemini-embedding-001", "supportedGenerationMethods": ["embedContent"] }
          ]
        }
        """;

        var parsed = GeminiAiTextGenerator.ExtractAvailableGeminiModels(sampleJson);
        Assert.Equal(3, parsed.Count);
        Assert.Equal("gemini-3-flash-preview", parsed[0]);
        Assert.Equal("gemini-3.1-pro-preview", parsed[1]);
        Assert.Equal("gemini-3.1-flash-lite-preview", parsed[2]);
        Assert.DoesNotContain("gemini-2.0-flash", parsed);
        Assert.DoesNotContain("gemini-4-hydrogen", parsed);
        Assert.DoesNotContain("nano-banana-pro-preview", parsed);
        Assert.DoesNotContain("gemini-3.1-flash-image-preview", parsed);
        Assert.DoesNotContain("gemini-2.5-computer-use-preview", parsed);
        Assert.DoesNotContain("gemini-embedding-001", parsed);

        var generator = _sp.GetRequiredService<IAiTextGenerator>();
        var emptyRes = await generator.ListAvailableModelsAsync("");
        Assert.False(emptyRes.IsSuccess);
        Assert.NotEmpty(emptyRes.Models);

        // Verify Gemini 3+ config uses thinkingLevel=LOW across all tiers and skips thought parts in responses
        var g3Json = System.Text.Json.JsonSerializer.Serialize(GeminiAiTextGenerator.BuildGenerationConfig("gemini-3.8-flash", isConnectionTest: true));
        Assert.Contains("\"thinkingLevel\":\"LOW\"", g3Json);
        Assert.Contains("\"temperature\":1", g3Json);

        var g3ProJson = System.Text.Json.JsonSerializer.Serialize(GeminiAiTextGenerator.BuildGenerationConfig("gemini-3.1-pro-preview", isConnectionTest: true));
        Assert.Contains("\"thinkingLevel\":\"LOW\"", g3ProJson);

        const string thoughtResponse = """
        {
          "candidates": [
            {
              "content": {
                "parts": [
                  { "thought": true, "text": "Internal reasoning..." },
                  { "text": "Hazır" }
                ]
              }
            }
          ]
        }
        """;
        Assert.Equal("Hazır", GeminiAiTextGenerator.ExtractCandidateText(thoughtResponse));
    }

    [Fact]
    public void FileAppLogger_Redacts_Gemini_ApiKeys_From_Logs()
    {
        var paths = new LocalDataPaths(_tempRoot);
        var logger = new FileAppLogger(paths);
        const string fakeKey = "AIzaSyFakeTestKey1234567890ABCDEFGHIJ";

        logger.Error($"Test hata mesajı anahtar sızmamalı: {fakeKey}");

        var logFiles = Directory.GetFiles(paths.LogsDirectory, "app-*.log");
        Assert.NotEmpty(logFiles);
        var content = File.ReadAllText(logFiles[0]);
        Assert.DoesNotContain(fakeKey, content);
        Assert.Contains("[REDACTED_KEY]", content);
    }

    [Fact]
    public void Nfr05_WinForms_Views_And_Dialogs_Do_Not_Reference_DbContext_Or_HttpClient_Directly()
    {
        // Locate repository root from test bin folder
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "KozmikAtlas.sln")))
            dir = dir.Parent;

        Assert.NotNull(dir);
        var uiRoot = Path.Combine(dir!.FullName, "src", "KozmikAtlas.WinForms");
        var uiFiles = Directory.GetFiles(uiRoot, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.EndsWith("Program.cs", StringComparison.OrdinalIgnoreCase) && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}"))
            .ToList();

        Assert.NotEmpty(uiFiles);
        foreach (var file in uiFiles)
        {
            var code = File.ReadAllText(file);
            Assert.DoesNotContain("AtlasDbContext", code);
            Assert.DoesNotContain("HttpClient", code);
            Assert.DoesNotContain("Microsoft.EntityFrameworkCore", code);
        }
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

    private sealed class FakeAiGenerator : IAiTextGenerator
    {
        private readonly AiGeneratorResult _result;
        public AiPromptContext? LastContext { get; private set; }
        public string ProviderName => "Google Gemini (Mock)";

        public FakeAiGenerator(AiGeneratorResult result) => _result = result;

        public Task<AiGeneratorResult> GenerateAsync(AiPromptContext context, CancellationToken cancellationToken = default)
        {
            LastContext = context;
            return Task.FromResult(_result);
        }

        public Task<AiConnectionTestResult> TestConnectionAsync(AiSettingsDto settingsToTest, CancellationToken cancellationToken = default) =>
            Task.FromResult(new AiConnectionTestResult(true, "Mock OK", settingsToTest.ModelName, 5));
    }
}
