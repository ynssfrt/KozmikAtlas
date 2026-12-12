using System.Diagnostics;
using DevExpress.LookAndFeel;
using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.WinForms.Theme;

public static class AtlasTheme
{
    public static bool IsDark { get; private set; }
    public static event Action? ThemeChanged;

    public static void ApplyTheme(bool isDark)
    {
        IsDark = isDark;
        if (isDark)
        {
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Darkness);
        }
        else
        {
            UserLookAndFeel.Default.SetSkinStyle(SkinStyle.WXI, SkinSvgPalette.WXI.Default);
        }

        ThemeChanged?.Invoke();
    }

    // Dynamic palette adapting cleanly between Light & Dark Cosmic themes
    public static Color NavyPrimary => IsDark ? Color.FromArgb(14, 21, 37) : Color.FromArgb(15, 30, 54);
    public static Color NavySecondary => IsDark ? Color.FromArgb(30, 44, 72) : Color.FromArgb(26, 48, 82);
    public static Color TealAccent => IsDark ? Color.FromArgb(20, 184, 166) : Color.FromArgb(13, 122, 122);
    public static Color SurfaceBg => IsDark ? Color.FromArgb(18, 24, 38) : Color.FromArgb(245, 247, 251);
    public static Color CardBg => IsDark ? Color.FromArgb(26, 34, 52) : Color.White;
    public static Color CardAltBg => IsDark ? Color.FromArgb(32, 42, 64) : Color.FromArgb(248, 250, 253);
    public static Color StatusBarBg => IsDark ? Color.FromArgb(22, 29, 45) : Color.FromArgb(236, 241, 248);
    public static Color BorderMuted => IsDark ? Color.FromArgb(52, 66, 94) : Color.FromArgb(218, 226, 238);
    public static Color TextPrimary => IsDark ? Color.FromArgb(236, 242, 252) : Color.FromArgb(20, 30, 48);
    public static Color TextMuted => IsDark ? Color.FromArgb(156, 174, 202) : Color.FromArgb(90, 104, 126);

    // Epistemic & NodeType palette (NFR-01)
    public static Color QuestionColor => IsDark ? Color.FromArgb(129, 140, 248) : Color.FromArgb(79, 70, 229);
    public static Color ConceptColor => IsDark ? Color.FromArgb(56, 189, 248) : Color.FromArgb(2, 132, 199);
    public static Color HypothesisColor => IsDark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(217, 119, 6);
    public static Color EvidenceColor => IsDark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(5, 150, 105);
    public static Color ChallengeColor => IsDark ? Color.FromArgb(248, 113, 113) : Color.FromArgb(220, 38, 38);

    // Stronger button/banner backgrounds that keep white text readable in both themes
    public static Color GetNodeTypeBannerBg(string nodeTypeName) => nodeTypeName switch
    {
        "Soru" => Color.FromArgb(67, 56, 202),
        "Kavram" => Color.FromArgb(3, 105, 161),
        "Hipotez" => Color.FromArgb(180, 83, 9),
        "Kanıt" => Color.FromArgb(4, 120, 87),
        _ => NavySecondary
    };

    public static Color GetNodeTypeColor(string nodeTypeName) => nodeTypeName switch
    {
        "Soru" => QuestionColor,
        "Kavram" => ConceptColor,
        "Hipotez" => HypothesisColor,
        "Kanıt" => EvidenceColor,
        _ => NavySecondary
    };

    public static Color GetNodeTypeSoftFill(string nodeTypeName) => IsDark
        ? nodeTypeName switch
        {
            "Soru" => Color.FromArgb(36, 39, 78),
            "Kavram" => Color.FromArgb(22, 48, 72),
            "Hipotez" => Color.FromArgb(66, 46, 22),
            "Kanıt" => Color.FromArgb(18, 56, 46),
            _ => Color.FromArgb(32, 41, 58)
        }
        : nodeTypeName switch
        {
            "Soru" => Color.FromArgb(238, 242, 255),
            "Kavram" => Color.FromArgb(224, 242, 254),
            "Hipotez" => Color.FromArgb(254, 243, 199),
            "Kanıt" => Color.FromArgb(209, 250, 229),
            _ => Color.FromArgb(241, 245, 249)
        };

    public static Color WarningBannerBg => IsDark ? Color.FromArgb(66, 46, 20) : Color.FromArgb(254, 243, 199);
    public static Color WarningBannerFg => IsDark ? Color.FromArgb(253, 224, 140) : Color.FromArgb(146, 64, 14);

    public static readonly Font TitleFont = new("Segoe UI", 16f, FontStyle.Bold);
    public static readonly Font SectionFont = new("Segoe UI", 11.5f, FontStyle.Bold);
    public static readonly Font BodyFont = new("Segoe UI", 9.75f, FontStyle.Regular);
    public static readonly Font BoldBodyFont = new("Segoe UI", 9.75f, FontStyle.Bold);
    public static readonly Font CaptionFont = new("Segoe UI", 8.5f, FontStyle.Regular);

    public static Color GetDomainColor(DomainKind domain) => domain switch
    {
        DomainKind.Evren => IsDark ? Color.FromArgb(129, 140, 248) : Color.FromArgb(49, 46, 129),
        DomainKind.Yasam => IsDark ? Color.FromArgb(52, 211, 153) : Color.FromArgb(6, 95, 70),
        DomainKind.Bilinc => IsDark ? Color.FromArgb(192, 132, 252) : Color.FromArgb(124, 58, 237),
        DomainKind.InsanliginGelecegi => IsDark ? Color.FromArgb(251, 191, 36) : Color.FromArgb(180, 83, 9),
        _ => NavyPrimary
    };

    public static string EscapeHtml(string? text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;
        return text
            .Replace("&", "&amp;")
            .Replace("<", "&lt;")
            .Replace(">", "&gt;");
    }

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
            // Browser launch failed silently
        }
    }
}
