using System.Net;
using System.Text;
using KozmikAtlas.Application.DTOs;

namespace KozmikAtlas.Application.Services;

public sealed class ReportExportService
{
    private readonly ReportService _reportService;

    public ReportExportService(ReportService reportService)
    {
        _reportService = reportService;
    }

    public async Task<string> GenerateHtmlReportAsync(CancellationToken ct = default)
    {
        var r = await _reportService.GetDiscoveryReportAsync(ct);
        return RenderHtml(r);
    }

    public static string RenderHtml(DiscoveryReportDto r)
    {
        static string H(string? s) => (s ?? string.Empty)
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;")
            .Replace("\"", "&quot;")
            .Replace("'", "&#39;");

        var sb = new StringBuilder();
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
        sb.AppendLine("      <div class=\"kpis\">");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.CompletedNodes} / {r.TotalNodes}</div><div class=\"lbl\">Tamamlanan Düğüm</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.InProgressNodes}</div><div class=\"lbl\">Devam Eden Keşif</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.BookmarkCount}</div><div class=\"lbl\">Yer İmi</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.JournalEntryCount}</div><div class=\"lbl\">Günlük Notu</div></div>");
        sb.AppendLine($"        <div class=\"kpi\"><div class=\"val\">{r.CompletedPaths} / {r.TotalPaths}</div><div class=\"lbl\">Biten Rota</div></div>");
        sb.AppendLine("      </div>");

        sb.AppendLine("      <h2>Keşif Alanlarına Göre İlerleme</h2>");
        sb.AppendLine("      <table><thead><tr><th>Keşif Alanı</th><th>Toplam</th><th>Tamamlandı</th><th>Sürüyor</th><th>İlerleme</th></tr></thead><tbody>");
        foreach (var d in r.DomainBreakdown)
        {
            var pct = Math.Clamp(d.CompletionPercent, 0, 100);
            sb.AppendLine($"        <tr><td><strong>{H(d.DomainName)}</strong></td><td>{d.TotalNodes}</td><td>{d.CompletedNodes}</td><td>{d.InProgressNodes}</td><td><span class=\"bar-bg\"><span class=\"bar-fill\" style=\"width:{pct:0.#}%\"></span></span>%{pct:0.#}</td></tr>");
        }
        sb.AppendLine("      </tbody></table>");

        sb.AppendLine($"      <h2>Tamamlanan Bilgi Düğümleri ({r.CompletedNodeList.Count})</h2>");
        if (r.CompletedNodeList.Count == 0)
        {
            sb.AppendLine("      <p>Henüz tamamlandı olarak işaretlenmiş bilgi düğümü bulunmuyor.</p>");
        }
        else
        {
            sb.AppendLine("      <table><thead><tr><th>Tür</th><th>Alan</th><th>Başlık</th><th>Zorluk</th></tr></thead><tbody>");
            foreach (var n in r.CompletedNodeList)
                sb.AppendLine($"        <tr><td>{H(n.NodeTypeName)}</td><td>{H(n.DomainName)}</td><td>{H(n.Title)}</td><td>{H(n.DifficultyName)}</td></tr>");
            sb.AppendLine("      </tbody></table>");
        }

        sb.AppendLine($"      <h2>Kayıtlı Keşif Rotaları ({r.SavedPaths.Count})</h2>");
        sb.AppendLine("      <table><thead><tr><th>Rota</th><th>Alan</th><th>Strateji</th><th>İlerleme</th><th>Durum</th></tr></thead><tbody>");
        foreach (var p in r.SavedPaths)
            sb.AppendLine($"        <tr><td><strong>{H(p.Title)}</strong></td><td>{H(p.DomainName)}</td><td>{H(p.StrategyName)}</td><td>{p.CompletedSteps} / {p.TotalSteps}</td><td>{H(p.StatusName)}</td></tr>");
        sb.AppendLine("      </tbody></table>");

        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"footer\">Bu rapor Kozmik Atlas masaüstü uygulaması tarafından yerel SQLite verilerinden üretilmiştir. Tarayıcıdan Ctrl+P ile PDF olarak kaydedebilirsiniz.</div>");
        sb.AppendLine("  </div>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");
        return sb.ToString();
    }
}
