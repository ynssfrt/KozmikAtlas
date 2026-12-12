using System.Diagnostics;
using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.WinForms.Theme;

public static class AtlasTheme
{
    public static readonly Color NavyPrimary = Color.FromArgb(15, 30, 54);
    public static readonly Color NavySecondary = Color.FromArgb(26, 48, 82);
    public static readonly Color TealAccent = Color.FromArgb(13, 122, 122);
    public static readonly Color SurfaceBg = Color.FromArgb(245, 247, 251);
    public static readonly Color CardBg = Color.White;
    public static readonly Color BorderMuted = Color.FromArgb(218, 226, 238);
    public static readonly Color TextPrimary = Color.FromArgb(20, 30, 48);
    public static readonly Color TextMuted = Color.FromArgb(90, 104, 126);

    // Epistemic & NodeType palette (NFR-01)
    public static readonly Color QuestionColor = Color.FromArgb(79, 70, 229);     // Indigo
    public static readonly Color ConceptColor = Color.FromArgb(2, 132, 199);      // Ocean Blue
    public static readonly Color HypothesisColor = Color.FromArgb(217, 119, 6);   // Amber
    public static readonly Color EvidenceColor = Color.FromArgb(5, 150, 105);     // Emerald

    public static readonly Font TitleFont = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 11.5f, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.75f, FontStyle.Regular);
    public static readonly Font BoldBodyFont = new("Segoe UI", 9.75f, FontStyle.Bold);
    public static readonly Font CaptionFont = new("Segoe UI", 8.5f, FontStyle.Regular);

    public static Color GetNodeTypeColor(string nodeTypeName) => nodeTypeName switch
    {
        "Soru" => QuestionColor,
        "Kavram" => ConceptColor,
        "Hipotez" => HypothesisColor,
        "Kanıt" => EvidenceColor,
        _ => NavySecondary
    };

    public static Color GetNodeTypeSoftFill(string nodeTypeName) => nodeTypeName switch
    {
        "Soru" => Color.FromArgb(238, 242, 255),
        "Kavram" => Color.FromArgb(224, 242, 254),
        "Hipotez" => Color.FromArgb(254, 243, 199),
        "Kanıt" => Color.FromArgb(209, 250, 229),
        _ => Color.FromArgb(241, 245, 249)
    };

    public static Color GetDomainColor(DomainKind domain) => domain switch
    {
        DomainKind.Evren => Color.FromArgb(49, 46, 129),
        DomainKind.Yasam => Color.FromArgb(6, 95, 70),
        DomainKind.Bilinc => Color.FromArgb(124, 58, 237),
        DomainKind.InsanliginGelecegi => Color.FromArgb(180, 83, 9),
        _ => NavyPrimary
    };

    public static void OpenExternalUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return;

        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch
        {
            // Browser launch failed; handled silently or caller displays message
        }
    }
}
