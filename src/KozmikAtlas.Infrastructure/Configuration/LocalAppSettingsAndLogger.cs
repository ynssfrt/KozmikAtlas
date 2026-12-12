using System.Text.Json;
using System.Text.RegularExpressions;
using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Application.DTOs;

namespace KozmikAtlas.Infrastructure.Configuration;

public sealed class LocalDataPaths
{
    public string RootDirectory { get; }
    public string DatabasePath { get; }
    public string SettingsDirectory { get; }
    public string SettingsFilePath { get; }
    public string LogsDirectory { get; }

    public LocalDataPaths(string? customRoot = null)
    {
        var envOverride = Environment.GetEnvironmentVariable("KOZMIK_ATLAS_DATA_DIR");
        RootDirectory = !string.IsNullOrWhiteSpace(customRoot)
            ? customRoot
            : !string.IsNullOrWhiteSpace(envOverride)
                ? envOverride
                : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KozmikAtlas");

        DatabasePath = Path.Combine(RootDirectory, "atlas.db");
        SettingsDirectory = Path.Combine(RootDirectory, "Settings");
        SettingsFilePath = Path.Combine(SettingsDirectory, "settings.json");
        LogsDirectory = Path.Combine(RootDirectory, "Logs");
    }

    public void EnsureDirectoriesExist()
    {
        Directory.CreateDirectory(RootDirectory);
        Directory.CreateDirectory(SettingsDirectory);
        Directory.CreateDirectory(LogsDirectory);
    }
}

public sealed class JsonUserSettingsStore : IUserSettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private readonly LocalDataPaths _paths;

    public JsonUserSettingsStore(LocalDataPaths paths)
    {
        _paths = paths;
    }

    public string GetSettingsFilePath() => _paths.SettingsFilePath;
    public string GetDatabaseFilePath() => _paths.DatabasePath;
    public string GetLogsDirectoryPath() => _paths.LogsDirectory;

    public async Task<AiSettingsDto> LoadAiSettingsAsync(CancellationToken ct = default)
    {
        _paths.EnsureDirectoriesExist();

        if (!File.Exists(_paths.SettingsFilePath))
            return CreateDefault();

        try
        {
            await using var stream = File.OpenRead(_paths.SettingsFilePath);
            var dto = await JsonSerializer.DeserializeAsync<AiSettingsDto>(stream, JsonOptions, ct);
            if (dto is null)
                return CreateDefault();

            var model = string.IsNullOrWhiteSpace(dto.ModelName) ? "gemini-2.5-flash" : dto.ModelName.Trim();
            var timeout = dto.TimeoutSeconds is < 5 or > 120 ? 30 : dto.TimeoutSeconds;
            return new AiSettingsDto("Google Gemini", model, dto.ApiKey ?? string.Empty, timeout, dto.IsDarkTheme);
        }
        catch
        {
            return CreateDefault();
        }
    }

    public async Task SaveAiSettingsAsync(AiSettingsDto settings, CancellationToken ct = default)
    {
        _paths.EnsureDirectoriesExist();
        var sanitized = new AiSettingsDto(
            "Google Gemini",
            string.IsNullOrWhiteSpace(settings.ModelName) ? "gemini-2.5-flash" : settings.ModelName.Trim(),
            (settings.ApiKey ?? string.Empty).Trim(),
            settings.TimeoutSeconds is < 5 or > 120 ? 30 : settings.TimeoutSeconds,
            settings.IsDarkTheme);

        await using var stream = File.Create(_paths.SettingsFilePath);
        await JsonSerializer.SerializeAsync(stream, sanitized, JsonOptions, ct);
    }

    private static AiSettingsDto CreateDefault() =>
        new("Google Gemini", "gemini-2.5-flash", string.Empty, 30, false);
}

public sealed class FileAppLogger : IAppLogger
{
    private static readonly object Sync = new();
    private static readonly Regex SecretPattern = new(@"AIza[0-9A-Za-z\-_]{20,}", RegexOptions.Compiled);
    private readonly LocalDataPaths _paths;

    public FileAppLogger(LocalDataPaths paths)
    {
        _paths = paths;
    }

    public void Info(string message) => WriteLine("INFO", message);
    public void Warn(string message) => WriteLine("WARN", message);

    public void Error(string message, Exception? ex = null)
    {
        var text = ex is null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}";
        WriteLine("ERROR", text);
    }

    private void WriteLine(string level, string message)
    {
        try
        {
            _paths.EnsureDirectoriesExist();
            var sanitized = SecretPattern.Replace(message ?? string.Empty, "[REDACTED_KEY]");
            var file = Path.Combine(_paths.LogsDirectory, $"app-{DateTime.UtcNow:yyyyMMdd}.log");
            var line = $"[{DateTime.UtcNow:O}] [{level}] {sanitized}{Environment.NewLine}";
            lock (Sync)
            {
                File.AppendAllText(file, line);
            }
        }
        catch
        {
            // Logging must never crash the desktop app.
        }
    }
}
