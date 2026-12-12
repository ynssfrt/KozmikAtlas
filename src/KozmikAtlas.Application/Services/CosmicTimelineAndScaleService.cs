using KozmikAtlas.Application.Abstractions;
using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;

namespace KozmikAtlas.Application.Services;

public sealed record CosmicMilestoneNodeLink(Guid NodeId, string Title, string NodeTypeName);

public sealed record CosmicTimelineEpochDto(
    int Order,
    string TimeLabel,
    string Title,
    DomainKind PrimaryDomain,
    string DomainName,
    string Summary,
    string EpistemicNote,
    IReadOnlyList<CosmicMilestoneNodeLink> LinkedNodes);

public sealed record CosmicScaleLevelDto(
    int Order,
    int ExponentMeters,
    string ScaleLabel,
    string Title,
    DomainKind PrimaryDomain,
    string DomainName,
    string Summary,
    string ComparisonExample,
    IReadOnlyList<CosmicMilestoneNodeLink> LinkedNodes);

public sealed class CosmicTimelineAndScaleService
{
    private readonly IKnowledgeRepository _knowledgeRepo;

    public CosmicTimelineAndScaleService(IKnowledgeRepository knowledgeRepo)
    {
        _knowledgeRepo = knowledgeRepo;
    }

    public async Task<IReadOnlyList<CosmicTimelineEpochDto>> GetTimelineAsync(CancellationToken ct = default)
    {
        var nodes = await _knowledgeRepo.GetAllNodesAsync(ct);

        var specs = new (string Time, string Title, DomainKind Domain, string Summary, string Note, string[] Keywords)[]
        {
            ("t = 0 – 10⁻³² sn", "Planck Çağı ve Erken Kozmik Genişleme", DomainKind.Evren,
                "Evrenin en erken anı; genel görelilik ile kuantum mekaniğinin kesiştiği sınır ve kozmik şişme / sıçrama modelleri.",
                "Açık sınır: Planck ölçeğinin öncesi henüz doğrudan gözlemlenemedi.",
                new[] { "Evrenin başlangıcından", "Kozmik Şişme", "Döngüsel" }),

            ("~380.000 yıl", "Kozmik Mikrodalga Arkaplanının (CMB) Salımı", DomainKind.Evren,
                "Evren yeterince soğuyup nötr atomlar oluşunca ışık serbest kaldı ve tüm gökyüzünü kaplayan fosil CMB ışıması doğdu.",
                "Yerleşik gözlem: ESA Planck haritası yüksek hassasiyetle doğruladı.",
                new[] { "Kozmik Mikrodalga", "Planck Uydusu" }),

            ("200 Mn – 1 Mr yıl", "İlk Yıldızlar, Galaksiler ve Karanlık Madde İskeleti", DomainKind.Evren,
                "Kütleçekimi yoğunluk dalgalanmalarını büyüterek ilk galaksileri ve kozmik ağı ördü; karanlık madde tartışması bu ölçekte belirginleşir.",
                "Hipotez/Gözlem dengesi: Kütleçekim etkisi kesin, parçacık kimliği açık.",
                new[] { "Karanlık madde", "Kütleçekimsel Mercekleme", "Kurşun Kümesi", "MOND" }),

            ("~4,6 Milyar yıl önce", "Güneş Sistemi, Kara Delikler ve Gezegen Oluşumu", DomainKind.Evren,
                "Önceki nesil yıldızların sentezlediği ağır elementler (karbon, oksijen, demir) yeni gezegen sistemlerinin yapı taşlarını oluşturdu.",
                "Yerleşik astrofizik + süregelen ötegezegen atmosfer araştırmaları.",
                new[] { "Kara deliklerin", "Olay Ufku", "LIGO", "Karanlık enerji" }),

            ("~4,0 Milyar yıl önce", "Abiyogenez ve Son Evrensel Ortak Ata (LUCA)", DomainKind.Yasam,
                "Cansız organik kimyadan kendini kopyalayan ve enerji kullanan ilk hücresel sistemlere geçiş.",
                "Hipotez alanı: RNA Dünyası ile Hidrotermal Baca senaryoları yarışıyor.",
                new[] { "Cansız kimyadan", "LUCA", "RNA Dünyası", "Hidrotermal", "Ribozom" }),

            ("~2,0 Milyar yıl önce", "Endosimbiyoz ve Ökaryotik Karmaşıklık", DomainKind.Yasam,
                "Bir hücrenin başka bir bakteriyi mitokondri olarak içine almasıyla enerji bütçesi sıçradı ve çok hücreli yaşamın önü açıldı.",
                "Güçlü biyolojik kanıt: Mitokondrilerin kendi DNA'sı ve çift zarı var.",
                new[] { "Evrim neden", "Endosimbiyoz", "Yaşlanma" }),

            ("~540 Milyon yıl önce", "Karmaşık Sinir Sistemleri ve Hayvan Çeşitlenmesi", DomainKind.Bilinc,
                "Kambriyen çeşitlenmesiyle duyusal organlar, merkezi sinir ağları ve çevreyi modelleyen beyinler evrimleşti.",
                "Aktif araştırma: Hayvanlarda öznel deneyimin kapsamı inceleniyor.",
                new[] { "Hayvanlar ne ölçüde", "Nöral Korelatları" }),

            ("~300.000 yıl önce – Bugün", "İnsan Bilinci, Öznel Deneyim ve Bilimsel Yöntem", DomainKind.Bilinc,
                "Dil, metabiliş ve birinci tekil şahıs deneyimi (qualia); bilincin sinirbilimsel kuramları (GNWT ve IIT) bugün çekişmeli deneylerle sınanıyor.",
                "Zor problem açık: Nöral korelatlar biliniyor, öznel hissin nedeni açık.",
                new[] { "Bilinç neden", "Bilinçli deneyim", "Qualia", "GNWT", "Bütünleşik Bilgi", "Cogitate" }),

            ("21. Yüzyıl", "Gezegensel Sınırlar, Biyoteknoloji ve Yapay Zekâ", DomainKind.InsanliginGelecegi,
                "İnsanlık ilk kez gezegenin iklimini, kendi genomunu ve yüksek yetenekli yapay zekâ sistemlerini doğrudan etkileyebilecek eşiğe ulaştı.",
                "Yüksek aciliyet: IPCC verileri güçlü, AI hizalama açık mühendislik sorunu.",
                new[] { "İklim ve biyosfer", "Gezegensel Sınırlar", "IPCC", "hizalanabilir", "Genetik mühendislik" }),

            ("Uzak Gelecek", "Çok Gezegenli Uygarlık, Kardaşev Ölçeği ve Büyük Filtre", DomainKind.InsanliginGelecegi,
                "Uzay yerleşimleri, yıldızlararası yaşam arayışı (JWST/SETI) ve uygarlıkların uzun vadeli hayatta kalma soruları.",
                "Spekülatif/gözlemsel sınır: Doğrulanmış Dünya dışı teknoişaret henüz yok.",
                new[] { "Fermi Paradoksu", "çok gezegenli", "Kardaşev", "Büyük Filtre", "Breakthrough Listen" })
        };

        var result = new List<CosmicTimelineEpochDto>();
        for (var i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            result.Add(new CosmicTimelineEpochDto(
                i + 1,
                s.Time,
                s.Title,
                s.Domain,
                s.Domain.ToDisplayName(),
                s.Summary,
                s.Note,
                MatchNodes(nodes, s.Keywords)));
        }

        return result;
    }

    public async Task<IReadOnlyList<CosmicScaleLevelDto>> GetScalesAsync(CancellationToken ct = default)
    {
        var nodes = await _knowledgeRepo.GetAllNodesAsync(ct);

        var specs = new (int Exp, string Label, string Title, DomainKind Domain, string Summary, string Example, string[] Keywords)[]
        {
            (-35, "10⁻³⁵ m", "Planck Uzunluğu", DomainKind.Evren,
                "Klasik uzay-zaman kavramının anlamını yitirdiği tahmin edilen en küçük kuramsal uzunluk ölçeği.",
                "Bir protonun boyutundan yaklaşık 10²⁰ kat daha küçük.",
                new[] { "Evrenin başlangıcından", "Fizik yasaları", "Döngüsel" }),

            (-15, "10⁻¹⁵ m", "Atom Çekirdeği ve Kuantum Alanlar", DomainKind.Evren,
                "Proton, nötron ve güçlü nükleer kuvvetin hüküm sürdüğü temel parçacık fiziği ölçeği.",
                "Bir atomun toplam çapının yaklaşık yüz binde biri.",
                new[] { "Karanlık madde", "Fizik yasaları", "Kozmik Şişme" }),

            (-9, "10⁻⁹ m (1 nm)", "Moleküler Biyoloji: RNA ve Ribozom", DomainKind.Yasam,
                "DNA çift sarmalı, RNA ribozimleri ve proteinleri sentezleyen ribozom makinelerinin çalıştığı nanometre dünyası.",
                "İnsan saç telinin kalınlığından ~80.000 kat ince.",
                new[] { "RNA Dünyası", "Ribozom", "Genetik mühendislik" }),

            (-5, "10⁻⁵ m (10 µm)", "Canlı Hücre ve Mitokondri", DomainKind.Yasam,
                "Metabolizma, zar bütünlüğü ve genetik bilginin birleştiği ökaryot hücre ölçeği.",
                "Tek bir insan hücresi çıplak gözle görülmez ama milyarlarca molekülü koordine eder.",
                new[] { "Cansız kimyadan", "LUCA", "Endosimbiyoz", "Yaşlanma" }),

            (-1, "10⁻¹ m (15 cm)", "İnsan Beyni ve Bilinçli Sinir Ağları", DomainKind.Bilinc,
                "Yaklaşık 86 milyar nöron ve yüz trilyon sinapsın öznel deneyimi ve metabilişi ürettiği organ ölçeği.",
                "Yaklaşık 1,4 kg ağırlığında; 20 watt enerjiyle çalışır.",
                new[] { "Bilinç neden", "Bilinçli deneyim", "Nöral Korelatları", "GNWT", "Bütünleşik Bilgi", "PCI" }),

            (7, "10⁷ m (12.742 km)", "Gezegen Ölçeği: Dünya ve Biyosfer", DomainKind.InsanliginGelecegi,
                "Atmosfer, okyanuslar, karbon döngüsü ve insan uygarlığının gezegensel sınırlarının işlediği ölçek.",
                "Işık Dünya'nın ekvatoru çevresini saniyede ~7,5 kez döner.",
                new[] { "İklim ve biyosfer", "Gezegensel Sınırlar", "IPCC", "çok gezegenli" }),

            (9, "10⁹ – 10¹³ m", "Yıldızlar ve Kara Delik Olay Ufukları", DomainKind.Evren,
                "Güneş büyüklüğünden süper kütleli M87* kara deliğinin olay ufkuna uzanan aşırı kütleçekim ölçeği.",
                "M87* kara deliğinin gölgesi Güneş Sistemi'nden daha geniştir.",
                new[] { "Kara deliklerin", "Olay Ufku", "LIGO" }),

            (16, "10¹⁶ m (~1 Işık Yılı)", "Yıldızlararası Uzay ve Ötegezegenler", DomainKind.Yasam,
                "Komşu yıldız sistemleri, yaşanabilir bölgedeki kayalık ötegezegenler ve JWST biyoişaret taramaları.",
                "En yakın yıldız Proxima Centauri 4,24 ışık yılı uzaklıktadır.",
                new[] { "Evrende bizden başka", "Biyoişaret", "Ötegezegen", "Breakthrough Listen" }),

            (21, "10²¹ m (~100.000 Iy)", "Galaksi Ölçeği: Samanyolu", DomainKind.InsanliginGelecegi,
                "Yüz milyarlarca yıldızı, karanlık madde halesini ve Fermi Paradoksu'nun sahnesini barındıran galaktik ölçek.",
                "Işığın Samanyolu'nun bir ucundan diğerine gitmesi ~100.000 yıl sürer.",
                new[] { "Fermi Paradoksu", "Kardaşev", "Büyük Filtre", "Karanlık madde" }),

            (26, "10²⁶ m (~93 Mr Iy)", "Gözlemlenebilir Evren ve Kozmik Ağ", DomainKind.Evren,
                "Galaksi kümeleri, kozmik boşluklar, karanlık enerji ivmelenmesi ve CMB ufkunun kapsadığı en büyük ölçek.",
                "Planck uzunluğundan tam 61 mertebe (10⁶¹ kat) daha büyük!",
                new[] { "Kozmik Mikrodalga", "Planck Uydusu", "Kurşun Kümesi", "Karanlık enerji" })
        };

        var result = new List<CosmicScaleLevelDto>();
        for (var i = 0; i < specs.Length; i++)
        {
            var s = specs[i];
            result.Add(new CosmicScaleLevelDto(
                i + 1,
                s.Exp,
                s.Label,
                s.Title,
                s.Domain,
                s.Domain.ToDisplayName(),
                s.Summary,
                s.Example,
                MatchNodes(nodes, s.Keywords)));
        }

        return result;
    }

    private static IReadOnlyList<CosmicMilestoneNodeLink> MatchNodes(
        IReadOnlyList<KnowledgeNode> allNodes,
        string[] keywords)
    {
        return allNodes
            .Where(n => keywords.Any(k => n.Title.Contains(k, StringComparison.OrdinalIgnoreCase)))
            .Take(6)
            .Select(n => new CosmicMilestoneNodeLink(n.Id, n.Title, n.NodeTypeName))
            .ToList();
    }
}
