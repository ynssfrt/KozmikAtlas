namespace KozmikAtlas.Domain.Enums;

public enum DomainKind
{
    Evren = 1,
    Yasam = 2,
    Bilinc = 3,
    InsanliginGelecegi = 4
}

public enum DifficultyLevel
{
    Baslangic = 1,
    Orta = 2,
    Ileri = 3
}

public enum EvidenceStrength
{
    Zayif = 1,
    Orta = 2,
    Guclu = 3
}

public enum RelationType
{
    Aciklar = 1,
    Destekler = 2,
    Sorgular = 3,
    OnKosuldur = 4,
    Iliskilidir = 5,
    Alternatiftir = 6
}

public enum PathStatus
{
    Draft = 1,
    Published = 2,
    Archived = 3
}

public enum ProgressStatus
{
    NotStarted = 0,
    InProgress = 1,
    Completed = 2
}

public enum KnowledgeEpistemicStatus
{
    YerlesikBilgi = 1,
    BilimselHipotez = 2,
    AcikSoru = 3,
    KanitBulgusu = 4
}

public static class DomainEnumDisplay
{
    public static string ToDisplayName(this DomainKind domain) => domain switch
    {
        DomainKind.Evren => "Evren",
        DomainKind.Yasam => "Yaşam",
        DomainKind.Bilinc => "Bilinç",
        DomainKind.InsanliginGelecegi => "İnsanlığın Geleceği",
        _ => domain.ToString()
    };

    public static string ToDisplayName(this DifficultyLevel difficulty) => difficulty switch
    {
        DifficultyLevel.Baslangic => "Başlangıç",
        DifficultyLevel.Orta => "Orta",
        DifficultyLevel.Ileri => "İleri",
        _ => difficulty.ToString()
    };

    public static string ToDisplayName(this EvidenceStrength strength) => strength switch
    {
        EvidenceStrength.Zayif => "Zayıf / Dolaylı",
        EvidenceStrength.Orta => "Orta / Destekleyici",
        EvidenceStrength.Guclu => "Güçlü / Tekrarlanabilir",
        _ => strength.ToString()
    };

    public static string ToDisplayName(this RelationType relationType) => relationType switch
    {
        RelationType.Aciklar => "Açıklar",
        RelationType.Destekler => "Destekler",
        RelationType.Sorgular => "Sorgular",
        RelationType.OnKosuldur => "Ön Koşuldur",
        RelationType.Iliskilidir => "İlişkilidir",
        RelationType.Alternatiftir => "Alternatiftir",
        _ => relationType.ToString()
    };

    public static string ToDisplayName(this PathStatus status) => status switch
    {
        PathStatus.Draft => "Taslak",
        PathStatus.Published => "Yayında",
        PathStatus.Archived => "Arşiv",
        _ => status.ToString()
    };

    public static string ToDisplayName(this ProgressStatus status) => status switch
    {
        ProgressStatus.NotStarted => "Başlatılmadı",
        ProgressStatus.InProgress => "Sürüyor",
        ProgressStatus.Completed => "Tamamlandı",
        _ => status.ToString()
    };

    public static string ToDisplayName(this KnowledgeEpistemicStatus status) => status switch
    {
        KnowledgeEpistemicStatus.YerlesikBilgi => "Yerleşik Bilimsel Bilgi",
        KnowledgeEpistemicStatus.BilimselHipotez => "Bilimsel Hipotez",
        KnowledgeEpistemicStatus.AcikSoru => "Açık Soru",
        KnowledgeEpistemicStatus.KanitBulgusu => "Gözlemsel / Deneysel Kanıt",
        _ => status.ToString()
    };
}
