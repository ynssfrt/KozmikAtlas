using System.Text;
using KozmikAtlas.Application.DTOs;

namespace KozmikAtlas.Application.Exporters;

/// <summary>
/// GoF Template Method Pattern: Defines the invariant report export skeleton while subclasses
/// customize formatting for HTML, Markdown, or future formats.
/// </summary>
public abstract class AbstractAtlasReportExporter
{
    public abstract string FormatKey { get; }
    public abstract string DisplayName { get; }
    public abstract string FileExtension { get; }
    public abstract string FileDialogFilter { get; }

    // Template Method (sealed skeleton)
    public string Export(DiscoveryReportDto report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sb = new StringBuilder();
        WriteHeader(sb, report);
        WriteKpiSummary(sb, report);
        WriteDomainBreakdown(sb, report);
        WriteCompletedNodes(sb, report);
        WriteSavedPaths(sb, report);
        WriteFooter(sb, report);
        return sb.ToString();
    }

    protected abstract void WriteHeader(StringBuilder sb, DiscoveryReportDto report);
    protected abstract void WriteKpiSummary(StringBuilder sb, DiscoveryReportDto report);
    protected abstract void WriteDomainBreakdown(StringBuilder sb, DiscoveryReportDto report);
    protected abstract void WriteCompletedNodes(StringBuilder sb, DiscoveryReportDto report);
    protected abstract void WriteSavedPaths(StringBuilder sb, DiscoveryReportDto report);
    protected abstract void WriteFooter(StringBuilder sb, DiscoveryReportDto report);
}

public sealed class HtmlDiscoveryReportExporter : AbstractAtlasReportExporter
{
    public override string FormatKey => "html";
    public override string DisplayName => "HTML (PDF Yazdırılabilir)";
    public override string FileExtension => ".html";
    public override string FileDialogFilter => "HTML Raporu (*.html)|*.html";

    private static string H(string? s) => (s ?? string.Empty)
        .Replace("&", "&amp;")
        .Replace("<", "&lt;")
        .Replace(">", "&gt;")
        .Replace("\"", "&quot;")
        .Replace("'", "&#39;");

    protected override void WriteHeader(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"tr\">");
        sb.AppendLine("<head>");
        sb.AppendLine("  <meta charset=\"utf-8\" />");
        sb.AppendLine("  <meta name=\"viewport\" content=\"width=device-width, initial-scale=1\" />");
        sb.AppendLine("  <title>Kozmik Atlas — Kişisel Keşif Raporu</title>");
        sb.AppendLine("  <style>");
        sb.AppendLine("    body { font-family: 'Segoe UI', Arial, sans-serif; background: #f5f7fb; color: #141e30; margin: 0; padding: 28px; }");
        sb.AppendLine("    .wrap { max-width: 980px; margin: 0 auto; background: #fff; border-radius: 12px; box-shadow: 0 4px 20px rgba(15,30,54,.08); overflow: hidden; }");
        sb.AppendLine("    .hero { background: #0f1e36; color: #fff; padding: 24px 28px; }");
        sb.AppendLine("    .hero h1 { margin: 0 0 6px; font-size: 24px; }");
        sb.AppendLine("    .hero p { margin: 0; color: #bfd4ee; font-size: 13px; }");
        sb.AppendLine("    .content { padding: 24px 28px; }");
        sb.AppendLine("    .kpis { display: grid; grid-template-columns: repeat(5, 1fr); gap: 12px; margin-bottom: 24px; }");
        sb.AppendLine("    .kpi { border: 1px solid #dbe4f0; border-top: 4px solid #0d7a7a; border-radius: 8px; padding: 12px; background: #fafcff; }");
        sb.AppendLine("    .kpi .val { font-size: 22px; font-weight: 700; color: #0f1e36; }");
        sb.AppendLine("    .kpi .lbl { font-size: 12px; color: #5a687e; margin-top: 4px; }");
        sb.AppendLine("    h2 { font-size: 16px; color: #0f1e36; border-bottom: 2px solid #e6edf7; padding-bottom: 6px; margin-top: 24px; }");
        sb.AppendLine("    table { width: 100%; border-collapse: collapse; margin-top: 10px; font-size: 13px; }");
        sb.AppendLine("    th, td { border-bottom: 1px solid #e6edf7; padding: 9px 10px; text-align: left; }");
        sb.AppendLine("    th { background: #f1f5fb; color: #334155; font-weight: 600; }");
        sb.AppendLine("    .bar-bg { background: #e2e8f0; border-radius: 6px; height: 10px; width: 130px; overflow: hidden; display: inline-block; vertical-align: middle; margin-right: 8px; }");
        sb.AppendLine("    .bar-fill { background: #059669; height: 100%; }");
        sb.AppendLine("    .footer { padding: 16px 28px; background: #f8fafd; color: #64748b; font-size: 12px; border-top: 1px solid #e6edf7; }");
        sb.AppendLine("    @media print { body { background: #fff; padding: 0; } .wrap { box-shadow: none; } }");
        sb.AppendLine("  </style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine("  <div class=\"wrap\">");
        sb.AppendLine("    <div class=\"hero\">");
        sb.AppendLine("      <h1>✦ Kozmik Atlas — Kişisel Keşif Özeti ve Raporu</h1>");
        sb.AppendLine($"      <p>Gezgin: {H(r.ProfileName)} • Oluşturulma Tarihi: {r.GeneratedAtUtc.ToLocalTime():dd.MM.yyyy HH:mm}</p>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"content\">");
    }

    protected override void WriteKpiSummary(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine("      <div class=\"kpis\">");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.CompletedNodes} / {r.TotalNodes}</div><div class=\"lbl\">Tamamlanan Düğüm</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.InProgressNodes}</div><div class=\"lbl\">Devam Eden Keşif</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.BookmarkCount}</div><div class=\"lbl\">Yer İmi</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.JournalEntryCount}</div><div class=\"lbl\">Günlük Notu</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.CompletedPaths} / {r.TotalPaths}</div><div class=\"lbl\">Biten Rota</div></div>");
        sb.AppendLine("      </div>");
    }

    protected override void WriteDomainBreakdown(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine("      <h2>Keşif Alanlarına Göre İlerleme</h2>");
        sb.AppendLine("      <table><thead><tr><th>Keşif Alanı</th><th>Toplam</th><th>Tamamlandı</th><th>Sürüyor</th><th>İlerleme</th></tr></thead><tbody>");
        foreach (var d in r.DomainBreakdown)
        {
            var pct = Math.Clamp(d.CompletionPercent, 0, 100);
            sb.AppendLine($"        <tr><td><strong>{H(d.DomainName)}</strong></td><td>{d.TotalNodes}</td><td>{d.CompletedNodes}</td><td>{d.InProgressNodes}</td><td><span class=\"bar-bg\"><span class=\"bar-fill\" style=\"width:{pct:0.#}%\"></span></span>%{pct:0.#}</td></tr>");
        }
        sb.AppendLine("      </tbody></table>");
    }

    protected override void WriteCompletedNodes(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine($"      <h2>Tamamlanan Bilgi Düğümleri ({r.CompletedNodeList.Count})</h2>");
        if (r.CompletedNodeList.Count == 0)
        {
            sb.AppendLine("      <p>Henüz tamamlandı olarak işaretlenmiş bilgi düğümü bulunmuyor.</p>");
            return;
        }

        sb.AppendLine("      <table><thead><tr><th>Tür</th><th>Alan</th><th>Başlık</th><th>Zorluk</th></tr></thead><tbody>");
        foreach (var n in r.CompletedNodeList)
            sb.AppendLine($"        <tr><td>{H(n.NodeTypeName)}</td><td>{H(n.DomainName)}</td><td>{H(n.Title)}</td><td>{H(n.DifficultyName)}</td></tr>");
        sb.AppendLine("      </tbody></table>");
    }

    protected override void WriteSavedPaths(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine($"      <h2>Kayıtlı Keşif Rotaları ({r.SavedPaths.Count})</h2>");
        sb.AppendLine("      <table><thead><tr><th>Rota</th><th>Alan</th><th>Strateji</th><th>İlerleme</th><th>Durum</th></tr></thead><tbody>");
        foreach (var p in r.SavedPaths)
            sb.AppendLine($"        <tr><td><strong>{H(p.Title)}</strong></td><td>{H(p.DomainName)}</td><td>{H(p.StrategyName)}</td><td>{p.CompletedSteps} / {p.TotalSteps}</td><td>{H(p.StatusName)}</td></tr>");
        sb.AppendLine("      </tbody></table>");
    }

    protected override void WriteFooter(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"footer\">Bu rapor Kozmik Atlas masaüstü uygulaması tarafından yerel SQLite verilerinden üretilmiştir. Tarayıcıdan Ctrl+P ile PDF olarak kaydedebilirsiniz.</div>");
        sb.AppendLine("  </div>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");
    }
}

public sealed class MarkdownDiscoveryReportExporter : AbstractAtlasReportExporter
{
    public override string FormatKey => "markdown";
    public override string DisplayName => "Markdown (.md)";
    public override string FileExtension => ".md";
    public override string FileDialogFilter => "Markdown Raporu (*.md)|*.md";

    protected override void WriteHeader(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine("# ✦ Kozmik Atlas — Kişisel Keşif Özeti ve Raporu");
        sb.AppendLine();
        sb.AppendLine($"- **Gezgin:** {r.ProfileName}");
        sb.AppendLine($"- **Oluşturulma Tarihi:** {r.GeneratedAtUtc.ToLocalTime():dd.MM.yyyy HH:mm}");
        sb.AppendLine();
    }

    protected override void WriteKpiSummary(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine("## Özet Metrikler");
        sb.AppendLine();
        sb.AppendLine($"- **Tamamlanan Düğüm:** {r.CompletedNodes} / {r.TotalNodes}");
        sb.AppendLine($"- **Devam Eden Keşif:** {r.InProgressNodes}");
        sb.AppendLine($"- **Yer İmi:** {r.BookmarkCount}");
        sb.AppendLine($"- **Günlük Notu:** {r.JournalEntryCount}");
        sb.AppendLine($"- **Tamamlanan Rota:** {r.CompletedPaths} / {r.TotalPaths}");
        sb.AppendLine();
    }

    protected override void WriteDomainBreakdown(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine("## Keşif Alanlarına Göre İlerleme");
        sb.AppendLine();
        sb.AppendLine("| Keşif Alanı | Toplam | Tamamlandı | Sürüyor | Tamamlanma |");
        sb.AppendLine("|---|---:|---:|---:|---:|");
        foreach (var d in r.DomainBreakdown)
            sb.AppendLine($"| {d.DomainName} | {d.TotalNodes} | {d.CompletedNodes} | {d.InProgressNodes} | %{d.CompletionPercent:0.#} |");
        sb.AppendLine();
    }

    protected override void WriteCompletedNodes(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine($"## Tamamlanan Bilgi Düğümleri ({r.CompletedNodeList.Count})");
        sb.AppendLine();
        if (r.CompletedNodeList.Count == 0)
        {
            sb.AppendLine("_Henüz tamamlandı olarak işaretlenmiş bilgi düğümü bulunmuyor._");
            sb.AppendLine();
            return;
        }

        sb.AppendLine("| Tür | Alan | Başlık | Zorluk |");
        sb.AppendLine("|---|---|---|---|");
        foreach (var n in r.CompletedNodeList)
            sb.AppendLine($"| {n.NodeTypeName} | {n.DomainName} | {n.Title} | {n.DifficultyName} |");
        sb.AppendLine();
    }

    protected override void WriteSavedPaths(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine($"## Kayıtlı Keşif Rotaları ({r.SavedPaths.Count})");
        sb.AppendLine();
        sb.AppendLine("| Rota | Alan | Strateji | İlerleme | Durum |");
        sb.AppendLine("|---|---|---|---|---|");
        foreach (var p in r.SavedPaths)
            sb.AppendLine($"| {p.Title} | {p.DomainName} | {p.StrategyName} | {p.CompletedSteps}/{p.TotalSteps} | {p.StatusName} |");
        sb.AppendLine();
    }

    protected override void WriteFooter(StringBuilder sb, DiscoveryReportDto r)
    {
        sb.AppendLine("---");
        sb.AppendLine("_Kozmik Atlas yerel SQLite verilerinden otomatik üretilmiştir._");
    }
}
