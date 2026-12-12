using KozmikAtlas.Application.Exporters;

namespace KozmikAtlas.Application.Services;

public sealed class ReportExportService
{
    private readonly ReportService _reportService;
    private readonly IReadOnlyList<AbstractAtlasReportExporter> _exporters;

    public ReportExportService(
        ReportService reportService,
        IEnumerable<AbstractAtlasReportExporter> exporters)
    {
        _reportService = reportService;
        _exporters = exporters.ToList();
    }

    public IReadOnlyList<AbstractAtlasReportExporter> GetAvailableExporters() => _exporters;

    public async Task<string> ExportAsync(string formatKey, CancellationToken ct = default)
    {
        var exporter = _exporters.FirstOrDefault(e =>
            string.Equals(e.FormatKey, formatKey, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Desteklenmeyen rapor biçimi: {formatKey}");

        var report = await _reportService.GetDiscoveryReportAsync(ct);
        return exporter.Export(report);
    }

    public Task<string> GenerateHtmlReportAsync(CancellationToken ct = default) =>
        ExportAsync("html", ct);

    public Task<string> GenerateMarkdownReportAsync(CancellationToken ct = default) =>
        ExportAsync("markdown", ct);
}
