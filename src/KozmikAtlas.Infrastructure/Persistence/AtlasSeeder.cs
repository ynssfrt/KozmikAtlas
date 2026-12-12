using KozmikAtlas.Domain.Entities;
using KozmikAtlas.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace KozmikAtlas.Infrastructure.Persistence;

public static class AtlasSeeder
{
    private static readonly DateTime SeedTimestamp = new(2026, 10, 18, 12, 0, 0, DateTimeKind.Utc);

    // Helper for deterministic GUIDs so re-seeding is 100% idempotent
    private static Guid Id(string prefix, int number) =>
        Guid.Parse($"{prefix}-0000-4000-8000-{number:D12}");

    public static async Task SeedAsync(AtlasDbContext db, CancellationToken ct = default)
    {
        if (!await db.ExplorerProfiles.AnyAsync(ct))
        {
            db.ExplorerProfiles.Add(new ExplorerProfile(
                EfPersonalExplorationRepository.DefaultProfileId,
                "Yerel Gezgin",
                SeedTimestamp));
            await db.SaveChangesAsync(ct);
        }

        // Only seed curated base catalog if KnowledgeNodes is empty (idempotent check)
        if (await db.KnowledgeNodes.AnyAsync(ct))
            return;

        var nodes = BuildNodes();
        var sources = BuildSources();
        var evidenceSources = BuildEvidenceSources();
        var relations = BuildRelations();
        var paths = BuildExplorationPaths();

        db.KnowledgeNodes.AddRange(nodes);
        db.Sources.AddRange(sources);
        await db.SaveChangesAsync(ct);

        db.EvidenceSources.AddRange(evidenceSources);
        db.KnowledgeRelations.AddRange(relations);
        db.ExplorationPaths.AddRange(paths);
        await db.SaveChangesAsync(ct);
    }

    // Prefix legend:
    // 10000000 = QuestionNode (1..20)
    // 20000000 = ConceptNode  (1..12)
    // 30000000 = HypothesisNode (1..10)
    // 40000000 = EvidenceNode (1..10)
    // 50000000 = Source (1..16)
    // 60000000 = KnowledgeRelation
    // 70000000 = ExplorationPath (1..4)

    private static List<KnowledgeNode> BuildNodes()
    {
        var list = new List<KnowledgeNode>
        {
            // ==================== EVREN (5 Soru, 3 Kavram, 4 Hipotez, 3 Kanıt) ====================
            new QuestionNode(
                Id("10000000", 1),
                "Evrenin başlangıcından önce ne vardı?",
                "Büyük Patlama modeli evrenin sıcak ve yoğun bir erken durumdan genişlediğini açıklar; ancak t=0 anı ve öncesi fizik yasalarının sınırında kalır.",
                DomainKind.Evren,
                DifficultyLevel.Baslangic,
                "Büyük Patlama gerçekten zamanın sıfır noktası mıydı, yoksa ondan önce başka bir evre var mıydı?",
                "Büyük Patlama kuramının neyi açıkladığını ve kuantum kütleçekimi sınırının nerede başladığını ayırt edebilmek.",
                "Kozmik mikrodalga arkaplan ışıması, galaksilerin kırmızıya kayması ve hafif element bollukları evrenin 13,8 milyar yıl önce son derece sıcak ve yoğun bir evreden genişlediğini güçlü biçimde gösterir.",
                "Planck ölçeğinden önceki kuantum kütleçekimi rejimi, zamanın kendisinin nasıl ortaya çıktığı ve evrenin bir önceki evreden sıçrayıp sıçramadığı hâlâ çözülememiştir.",
                "kozmos, büyük patlama, zaman, enflasyon",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 2),
                "Karanlık madde gerçekten bir parçacık mı?",
                "Galaksilerin dönüş hızları ve kütleçekimsel mercekleme görünmeyen bir kütle etkisine işaret eder; ancak karanlık madde parçacıkları henüz doğrudan saptanamamıştır.",
                DomainKind.Evren,
                DifficultyLevel.Orta,
                "Evrendeki maddenin yaklaşık %85'ini oluşturan karanlık etki yeni bir temel parçacıktan mı, yoksa kütleçekim yasalarının eksikliğinden mi kaynaklanıyor?",
                "Karanlık madde lehine gözlemsel kanıtlarla alternatif kütleçekim önerilerini karşılaştırabilmek.",
                "Galaksi dönüş eğrileri, kütleçekimsel mercekleme haritaları ve kozmik mikrodalga arkaplan dalgalanmaları görünür maddenin tek başına yeterli olmadığını gösterir.",
                "Karanlık maddenin hangi parçacıktan oluştuğu (WIMP, aksiyon, steril nötrino vb.) laboratuvar dedektörlerinde henüz doğrulanmamıştır.",
                "karanlık madde, galaksi, kütleçekim, kozmoloji",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 3),
                "Kara deliklerin içinde bilgi yok olur mu?",
                "Genel görelilik ile kuantum mekaniği kara delik buharlaşması sırasında bilginin akıbeti konusunda çarpışır.",
                DomainKind.Evren,
                DifficultyLevel.Ileri,
                "Bir kara deliğe düşen maddenin kuantum bilgisi Hawking ışımasıyla evrene geri mi döner, yoksa kalıcı olarak silinir mi?",
                "Genel görelilik ve kuantum mekaniği arasındaki bilgi paradoksunu ana hatlarıyla açıklayabilmek.",
                "Kara deliklerin varlığı LIGO kütleçekim dalgaları ve Olay Ufku Teleskobu görüntüleriyle doğrulanmıştır; kuantum mekaniği bilginin korunmasını (üniterlik) öngörür.",
                "Hawking ışıması doğrudan gözlemlenememiştir; bilginin tam olarak hangi fiziksel mekanizmayla geri kodlandığı kuramsal tartışma konusudur.",
                "kara delik, kuantum, genel görelilik, bilgi paradoksu",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 4),
                "Karanlık enerji evrenin sonunu nasıl belirleyecek?",
                "Uzak süpernova gözlemleri evrenin genişlemesinin yavaşlamadığını, aksine ivmelendiğini ortaya koydu.",
                DomainKind.Evren,
                DifficultyLevel.Orta,
                "Evrenin ivmelenerek genişlemesine neden olan karanlık enerji sabit bir vakum enerjisi mi, yoksa zamanla değişen bir alan mı?",
                "Evrenin ivmelenen genişlemesinin gözlemsel dayanaklarını ve uzun vadeli kozmolojik senaryoları tanımak.",
                "Tip Ia süpernova ölçümleri ve BAO (Baryon Akustik Salınımları) son birkaç milyar yılda genişlemenin hızlandığını doğrulamıştır.",
                "Karanlık enerjinin mikroskobik fiziksel kökeni ve gelecekte sabit kalıp kalmayacağı (Büyük Donma mı, Büyük Yırtılma mı?) bilinmemektedir.",
                "karanlık enerji, genişleme, kozmoloji, evrenin sonu",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 5),
                "Fizik yasaları neden yaşamı mümkün kılacak değerlere sahip?",
                "Temel doğa sabitlerindeki çok küçük değişiklikler yıldızların veya karbon kimyasının oluşmasını engelleyebilirdi.",
                DomainKind.Evren,
                DifficultyLevel.Ileri,
                "Doğanın temel sabitleri tek bir derin fizik yasasıyla mı zorunlu kılınmıştır, yoksa çoklu evren seçilim etkisi mi söz konusudur?",
                "İnce ayar tartışmasının fiziksel içeriğini bilimsel kanıt sınırlarıyla ayırt etmek.",
                "Standart Model ve kozmolojik parametrelerin değerleri yüksek hassasiyetle ölçülmüştür; yıldız nükleosentezi bu değerlere duyarlıdır.",
                "Bu sabitlerin neden tam bu değerleri aldığı ve çoklu evren önerilerinin sınanabilir olup olmadığı hâlâ açık bir sorudur.",
                "ince ayar, fizik sabitleri, çoklu evren",
                SeedTimestamp),

            // Evren Kavramları
            new ConceptNode(
                Id("20000000", 1),
                "Kozmik Mikrodalga Arkaplan Işıması (CMB)",
                "Evrenin yaklaşık 380.000 yaşındayken şeffaflaşmasıyla serbest kalan en eski elektromanyetik ışıktır.",
                DomainKind.Evren,
                DifficultyLevel.Baslangic,
                "CMB, Büyük Patlama'dan kalan ve bugün yaklaşık 2,725 Kelvin sıcaklığına soğumuş olan tüm gökyüzünü kaplayan termal kalıntı ışımadır.",
                "CMB'deki yüz binde birlik sıcaklık dalgalanmaları, bugünkü galaksi ve büyük ölçekli yapıların tohumlarını yansıtır.",
                "cmb, büyük patlama, kozmoloji, radyasyon",
                SeedTimestamp),

            new ConceptNode(
                Id("20000000", 2),
                "Kütleçekimsel Mercekleme",
                "Büyük kütleli gök cisimlerinin uzay-zamanı bükerek arkalarındaki ışık kaynaklarını mercek gibi eğmesi olgusudur.",
                DomainKind.Evren,
                DifficultyLevel.Orta,
                "Genel göreliliğin öngördüğü biçimde, yoğun kütle dağılımları ışığın izlediği yolu bükerek hem görünür hem de görünmeyen (karanlık) kütlenin haritalanmasını sağlar.",
                "Işık saçmayan karanlık maddenin dağılımını doğrudan kütleçekim etkisi üzerinden ölçmemizi mümkün kılar.",
                "mercekleme, genel görelilik, karanlık madde",
                SeedTimestamp),

            new ConceptNode(
                Id("20000000", 3),
                "Olay Ufku ve Uzay-Zaman Eğriliği",
                "Bir kara deliğin çevresinde, kaçış hızının ışık hızına ulaştığı geri dönüşsüz sınırdır.",
                DomainKind.Evren,
                DifficultyLevel.Orta,
                "Olay ufku, içinden hiçbir madde veya elektromanyetik sinyalin dış gözlemciye ulaşamadığı uzay-zaman sınırıdır.",
                "Olay ufku fiziksel bir katı yüzey değil, uzay-zaman geometrisinin nedensellik sınırıdır.",
                "kara delik, olay ufku, genel görelilik",
                SeedTimestamp),

            // Evren Hipotezleri
            new HypothesisNode(
                Id("30000000", 1),
                "Kozmik Şişme (Enflasyon) Kuramı",
                "Erken evrenin saniyenin çok küçük bir kesrinde üstel olarak genişleyerek düzlüğü ve homojenliği açıkladığını öne sürer.",
                DomainKind.Evren,
                DifficultyLevel.Orta,
                "Büyük Patlama'nın ilk 10^-32 saniyesi civarında evren bir skaler alan (enflaton) etkisiyle devasa hızda genişlemiştir.",
                "Enflaton alanının parçacık fiziğindeki kimliği bilinmemekte ve ilksel kütleçekim dalgalarının (B-modu polarizasyon) kesin tespiti henüz yapılamamıştır.",
                "CMB polarizasyonundaki ilksel B-modu sinyallerinin hassas teleskoplarla ölçülmesi şişme modellerinin önemli bir kısmını sınayabilir.",
                "enflasyon, erken evren, büyük patlama, hipotez",
                SeedTimestamp),

            new HypothesisNode(
                Id("30000000", 2),
                "Döngüsel / Sıçrayan Evren Hipotezi",
                "Evrenin bir tekillikten değil, önceki bir büzülme evresinin kuantum sıçramasından doğduğunu öne süren alternatif yaklaşımdır.",
                DomainKind.Evren,
                DifficultyLevel.Ileri,
                "Büyük Patlama mutlak bir başlangıç değil; önceki bir kozmik büzülmenin ardından gerçekleşen bir 'Büyük Sıçrama' (Big Bounce) geçişidir.",
                "Büzülmeden genişlemeye geçişte entropi artışı ve kuantum kütleçekimi denklemleri henüz deneysel olarak doğrulanmamıştır.",
                "İlksel kütleçekim dalgası spektrumunun şişme kuramının öngörüsünden farklı bir imza taşıması bu modelleri ayırt edebilir.",
                "büyük sıçrama, döngüsel evren, kuantum kütleçekimi",
                SeedTimestamp),

            new HypothesisNode(
                Id("30000000", 3),
                "Soğuk Karanlık Madde Parçacık Hipotezi (ΛCDM)",
                "Karanlık maddenin elektromanyetik etkileşime girmeyen, yavaş hareket eden egzotik temel parçacıklardan oluştuğunu öngörür.",
                DomainKind.Evren,
                DifficultyLevel.Orta,
                "Evrenin kütle bütçesinin büyük bölümü, ışıkla etkileşmeyen fakat kütleçekimiyle yapıları bir arada tutan soğuk karanlık madde parçacıklarından oluşur.",
                "Onlarca yıllık yeraltı dedektör ve çarpıştırıcı deneylerine rağmen aday parçacıklar (WIMP, aksiyon) henüz doğrudan yakalanamamıştır.",
                "Doğrudan algılama deneyleri, LHC çarpışmaları ve cüce galaksi gözlemleri aday parçacık kütle aralıklarını daraltmaktadır.",
                "karanlık madde, wimp, aksiyon, lcdm",
                SeedTimestamp),

            new HypothesisNode(
                Id("30000000", 4),
                "Değiştirilmiş Kütleçekim Hipotezi (MOND)",
                "Çok düşük ivmelerde Newton/Einstein kütleçekim yasalarının değiştiğini öne sürerek karanlık madde ihtiyacını azaltmaya çalışır.",
                DomainKind.Evren,
                DifficultyLevel.Ileri,
                "Galaksi kenarlarındaki yüksek dönüş hızları görünmeyen bir parçacıktan değil, çok küçük ivmelerde kütleçekiminin farklı davranmasından kaynaklanır.",
                "Tekil galaksi dönüş eğrilerinde başarılı olsa da galaksi kümeleri, Kurşun Kümesi ve CMB güç spektrumunu karanlık madde olmadan açıklamakta zorlanmaktadır.",
                "Geniş ölçekli kozmik mikrodalga verileri ve galaksi kümesi çarpışmaları saf MOND modellerini ciddi biçimde sınırlandırmaktadır.",
                "mond, kütleçekim, karanlık madde, alternatif",
                SeedTimestamp),

            // Evren Kanıtları
            new EvidenceNode(
                Id("40000000", 1),
                "ESA Planck Uydusu CMB Haritası",
                "Planck uydusu kozmik mikrodalga arkaplanındaki sıcaklık dalgalanmalarını yüksek hassasiyetle haritalamıştır.",
                DomainKind.Evren,
                DifficultyLevel.Baslangic,
                "Planck verileri evrenin geometrisinin düzlüğe çok yakın olduğunu, yaşının ~13,8 milyar yıl olduğunu ve erken evrende ölçekten bağımsıza yakın yoğunluk dalgalanmaları bulunduğunu göstermiştir.",
                EvidenceStrength.Guclu,
                "Uzay tabanlı tam gökyüzü mikrodalga fotometri ve polarizasyon ölçümleri (2009–2013; 2018 nihai veri sürümü).",
                "planck, cmb, esa, gözlem",
                SeedTimestamp),

            new EvidenceNode(
                Id("40000000", 2),
                "Kurşun Kümesi (Bullet Cluster) Gözlemi",
                "Çarpışan iki galaksi kümesinde görünür sıcak gaz ile kütleçekim merkezinin ayrıştığını gösteren gözlemdir.",
                DomainKind.Evren,
                DifficultyLevel.Orta,
                "Chandra X-ışını ve Hubble kütleçekimsel mercekleme verileri, toplam kütlenin ağırlık merkezinin görünür gaz bulutundan ayrıştığını ortaya koymuştur.",
                EvidenceStrength.Guclu,
                "X-ışını görüntüleme ile zayıf kütleçekimsel mercekleme haritasının üst üste bindirilmesi.",
                "bullet cluster, karanlık madde, chandra, mercekleme",
                SeedTimestamp),

            new EvidenceNode(
                Id("40000000", 3),
                "LIGO/Virgo Kütleçekim Dalgaları ve EHT Görüntüsü",
                "İki kara deliğin birleşmesinden yayılan uzay-zaman dalgaları ve M87* gölgesi doğrudan kaydedilmiştir.",
                DomainKind.Evren,
                DifficultyLevel.Orta,
                "GW150914 olayı ve Olay Ufku Teleskobu'nun M87* / Sgr A* gözlemleri genel göreliliğin güçlü kütleçekim öngörülerini doğrulamıştır.",
                EvidenceStrength.Guclu,
                "Lazer interferometri (LIGO/Virgo) ve Dünya çapında çok uzun tabanlı radyo interferometrisi (VLBI).",
                "ligo, eht, kara delik, kütleçekim dalgası",
                SeedTimestamp),

            // ==================== YAŞAM (5 Soru, 3 Kavram, 2 Hipotez, 3 Kanıt) ====================
            new QuestionNode(
                Id("10000000", 6),
                "Cansız kimyadan ilk canlı hücre nasıl ortaya çıktı?",
                "Abiyogenez araştırmaları, basit organik moleküllerin kendini kopyalayan ve zarla çevrili ilkel sistemlere nasıl geçtiğini inceler.",
                DomainKind.Yasam,
                DifficultyLevel.Baslangic,
                "Dünya'daki ilk kendini kopyalayabilen ve metabolizma yürütebilen canlı yapılar cansız kimyadan hangi adımlarla oluştu?",
                "Abiyogenez ile biyolojik evrim arasındaki farkı ve yaşamın kökenine dair ana bilimsel senaryoları ayırt etmek.",
                "Amino asitler ve nükleotit öncülleri prebiyotik koşullarda sentezlenebilmekte, lipit zarlar kendiliğinden kesecikler oluşturabilmektedir.",
                "Bilgi taşıyan polimerler, enerji metabolizması ve hücre zarının ilk kez hangi sırayla ve hangi ortamda birleştiği henüz laboratuvarda eksiksiz yeniden kurulamamıştır.",
                "abiyogenez, yaşamın kökeni, rna, kimya",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 7),
                "Evrende bizden başka yaşam var mı?",
                "Binlerce ötegezegenin keşfiyle birlikte yaşamın kozmik ölçekte yaygın mı yoksa nadir mi olduğu gözlemsel bir soruya dönüştü.",
                DomainKind.Yasam,
                DifficultyLevel.Baslangic,
                "Güneş Sistemi'ndeki buzlu uydularda veya başka yıldızların yörüngesindeki ötegezegenlerde bağımsız bir yaşam ortaya çıkmış olabilir mi?",
                "Yaşanabilir bölge, biyoişaret gazlar ve astrobiyolojik arama yöntemlerini tanımak.",
                "Samanyolu'nda milyarlarca kayalık gezegen bulunduğu, organik moleküllerin uzayda yaygın olduğu ve Europa/Enceladus'ta yeraltı okyanusları bulunduğu bilinmektedir.",
                "Dünya dışında doğrulanmış tek bir biyolojik yaşam veya kesin biyoişaret henüz tespit edilmemiştir.",
                "astrobiyoloji, ötegezegen, yaşam, uzay",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 8),
                "Evrim neden bazen milyarlarca yıl basit kalıp aniden karmaşıklaştı?",
                "Dünya tarihinin büyük kısmında yalnızca tek hücreli canlılar varken, ökaryotların ve Kambriyen çeşitlenmesinin ortaya çıkışı büyük sıçramalar yarattı.",
                DomainKind.Yasam,
                DifficultyLevel.Orta,
                "Tek hücreli yaşamdan çok hücreli karmaşık organizmalara geçiş neden yaklaşık iki milyar yıldan fazla sürdü?",
                "Endosimbiyoz, atmosferik oksijen artışı ve genetik düzenleme ağlarının rolünü kavramak.",
                "Mitokondri endosimbiyozu hücre başına kullanılabilir enerjiyi katbekat artırmış, Büyük Oksidasyon Olayı atmosfer kimyasını dönüştürmüştür.",
                "Bu geçişlerin kaçınılmaz bir evrimsel trend mi yoksa son derece nadir şanslı olaylar mı olduğu tartışmalıdır.",
                "evrim, endosimbiyoz, çok hücrelilik, oksijen",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 9),
                "Yaşamın tanımı nedir; virüsler canlı sayılır mı?",
                "Biyolojide evrensel tek bir yaşam tanımı üzerinde tam uzlaşı yoktur; sınır vakalar tanımı zorlar.",
                DomainKind.Yasam,
                DifficultyLevel.Baslangic,
                "Metabolizma, evrimleşebilme ve kendi başına çoğalma ölçütlerine göre yaşamı cansız kimyadan tam olarak nerede ayırabiliriz?",
                "Yaşamın operasyonel özelliklerini ve sınır durumların (virüsler, yapay hücreler) neden kavramsal olarak öğretici olduğunu görmek.",
                "Hücresel canlılar metabolizma, homeostazi, genetik bilgi ve Darwinci evrim özelliklerini birlikte sergiler.",
                "Virüsler, viroitler ve potansiyel silikon/egzotik kimyalı yaşam adayları karşısında tek kesin sınır çizgisi tartışma konusudur.",
                "yaşam tanımı, virüsler, biyoloji, felsefe",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 10),
                "Yaşlanma biyolojik bir zorunluluk mu?",
                "Bazı canlı türleri ihmal edilebilir yaşlanma gösterirken memelilerde hücresel hasar ve epigenetik bozulma zamanla artar.",
                DomainKind.Yasam,
                DifficultyLevel.Orta,
                "Yaşlanma yalnızca kaçınılmaz termodinamik yıpranma mı, yoksa evrimsel seçilim baskısının zayıfladığı biyolojik süreçlerin birleşimi mi?",
                "Hücresel yaşlanmanın bilinen mekanizmalarını ve sağlıklı yaşam süresi araştırmalarının sınırlarını ayırt etmek.",
                "Telomer kısalması, DNA hasarı birikimi, mitokondriyal işlev kaybı ve hücresel yaşlanma (senesens) yaşlanmanın temel biyolojik göstergelerindendir.",
                "İnsanlarda sağlıklı yaşam süresinin güvenli biçimde ne kadar uzatılabileceği henüz uzun dönemli klinik verilerle kanıtlanmamıştır.",
                "yaşlanma, genetik, hücre biyolojisi, ömür",
                SeedTimestamp),

            // Yaşam Kavramları
            new ConceptNode(
                Id("20000000", 4),
                "LUCA (Son Evrensel Ortak Ata)",
                "Dünya'daki tüm mevcut canlıların yaklaşık 3,8–4,2 milyar yıl önce yaşamış ortak hücresel atasıdır.",
                DomainKind.Yasam,
                DifficultyLevel.Baslangic,
                "LUCA, ilk canlı değil; bugün yaşayan tüm bakteri, arke ve ökaryotların paylaştığı genetik kod ve ribozom mekanizmasının kökenindeki ortak atadır.",
                "Tüm canlıların aynı genetik alfabeyi ve ATP enerji para birimini kullanması ortak kökene işaret eder.",
                "luca, evrim, genetik kod, ortak ata",
                SeedTimestamp),

            new ConceptNode(
                Id("20000000", 5),
                "Endosimbiyoz",
                "Bir hücrenin başka bir mikroorganizmayı içine alarak kalıcı ortakyaşam (organel) geliştirmesi sürecidir.",
                DomainKind.Yasam,
                DifficultyLevel.Orta,
                "Ökaryot hücrelerdeki mitokondri ve kloroplastlar, milyarlarca yıl önce konak hücre içine yerleşmiş serbest bakterilerden evrimleşmiştir.",
                "Mitokondrilerin kendi dairesel DNA'sına ve çift zara sahip olması bu kökenin güçlü göstergesidir.",
                "endosimbiyoz, mitokondri, ökaryot, hücre",
                SeedTimestamp),

            new ConceptNode(
                Id("20000000", 6),
                "Biyoişaret (Biosignature)",
                "Bir gezegenin atmosferinde veya yüzeyinde canlı süreçlerin varlığına işaret edebilecek kimyasal veya fiziksel izdir.",
                DomainKind.Yasam,
                DifficultyLevel.Baslangic,
                "Biyoişaret, örneğin atmosferde aynı anda oksijen ve metan gibi termodinamik dengesizlik oluşturan gaz bileşimlerinin spektroskopik tespitidir.",
                "Tek bir gaz nadiren kesin kanıt sayılır; cansız (abiyotik) üretim yollarının elenmesi şarttır.",
                "biyoişaret, astrobiyoloji, spektroskopi, ötegezegen",
                SeedTimestamp),

            // Yaşam Hipotezleri
            new HypothesisNode(
                Id("30000000", 5),
                "RNA Dünyası Hipotezi",
                "DNA ve proteinlerden önce hem genetik bilgi depolayan hem kimyasal tepkimeleri katalizleyen molekülün RNA olduğunu öne sürer.",
                DomainKind.Yasam,
                DifficultyLevel.Orta,
                "Erken yaşam aşamasında RNA molekülleri (ribozimler) hem kalıtsal bilgiyi taşımış hem de ilkel enzim görevi görmüştür.",
                "Prebiyotik koşullarda uzun ve hatasız kendini kopyalayan RNA zincirlerinin kendiliğinden oluşumu hâlâ önemli kimyasal zorluklar barındırır.",
                "Laboratuvarlarda kendi kendini kopyalayan ribozim sistemlerinin prebiyotik koşullarda kararlı çalışması hipotezi güçlendirebilir.",
                "rna dünyası, abiyogenez, ribozim, hipotez",
                SeedTimestamp),

            new HypothesisNode(
                Id("30000000", 6),
                "Hidrotermal Baca (Metabolizma-Önce) Hipotezi",
                "Yaşamın, derin deniz alkali hidrotermal bacalarındaki doğal proton gradyanları ve mineral katalizörlerle başladığını öne sürer.",
                DomainKind.Yasam,
                DifficultyLevel.Orta,
                "Genetik polimerlerden önce, derin okyanus alkali bacalarındaki demir-sülfür mineralleri ve pH farkları ilkel enerji metabolizmasını başlatmıştır.",
                "Su içinde uzun polimerlerin (RNA/protein) hidrolize uğramadan nasıl biriktiği bu senaryo için hâlâ açık bir sorudur.",
                "Hidrotermal baca koşullarını taklit eden akış reaktörlerinde kendiliğinden metabolik döngü ve zar oluşumu sınanmaktadır.",
                "hidrotermal baca, metabolizma, abiyogenez, hipotez",
                SeedTimestamp),

            // Yaşam Kanıtları
            new EvidenceNode(
                Id("40000000", 4),
                "Ribozomun Katalitik Merkezinin RNA Olması",
                "Tüm canlı hücrelerde protein sentezini gerçekleştiren ribozomun aktif merkezi protein değil RNA'dır.",
                DomainKind.Yasam,
                DifficultyLevel.Orta,
                "Yüksek çözünürlüklü kristalografi çalışmaları, ribozomda peptit bağını kuran aktif bölgenin bir ribozim (rRNA) olduğunu göstermiştir.",
                EvidenceStrength.Guclu,
                "X-ışını kristalografisi ve kriyo-elektron mikroskopisi (2009 Nobel Kimya Ödülü çalışmaları).",
                "ribozom, rna, nobel, moleküler biyoloji",
                SeedTimestamp),

            new EvidenceNode(
                Id("40000000", 5),
                "Alkali Hidrotermal Bacalarda Doğal Proton Gradyanları",
                "Kayıp Şehir (Lost City) benzeri derin deniz bacaları, canlı hücrelerdeki kemiozmoz mekanizmasına benzer doğal elektrokimyasal farklar üretir.",
                DomainKind.Yasam,
                DifficultyLevel.Orta,
                "Serpantinizasyon tepkimeleriyle oluşan alkali baca akışkanları, asidik erken okyanus suyu ile karşılaştığında enerji transferi için doğal proton gradyanı ve hidrojen sağlar.",
                EvidenceStrength.Orta,
                "Derin deniz keşif ölçümleri ve laboratuvar akış reaktörü deneyleri.",
                "hidrotermal baca, lost city, jeokimya, abiyogenez",
                SeedTimestamp),

            new EvidenceNode(
                Id("40000000", 6),
                "NASA Ötegezegen Arşivi ve JWST Atmosfer Spektrumları",
                "5.500'den fazla doğrulanmış ötegezegen ve JWST'nin kızılötesi atmosfer ölçümleri, yaşanabilir bölge araştırmalarını nicel zemine oturtmuştur.",
                DomainKind.Yasam,
                DifficultyLevel.Baslangic,
                "Kepler, TESS ve James Webb Uzay Teleskobu gözlemleri kayalık gezegenlerin yaygınlığını ve ötegezegen atmosferlerindeki su buharı, CO2 ve metan izlerini ortaya koymuştur.",
                EvidenceStrength.Guclu,
                "Geçiş (transit) fotometrisi ve kızılötesi geçiş spektroskopisi.",
                "jwst, ötegezegen, nasa, astrobiyoloji",
                SeedTimestamp),

            // ==================== BİLİNÇ (5 Soru, 3 Kavram, 2 Hipotez, 2 Kanıt) ====================
            new QuestionNode(
                Id("10000000", 11),
                "Bilinç neden öznel bir deneyim gibi hissedilir?",
                "Sinir hücrelerindeki elektrokimyasal sinyallerin nasıl olup da 'kırmızıyı görmek' veya 'acı hissetmek' gibi birinci tekil şahıs deneyimine dönüştüğü hâlâ çözülememiştir.",
                DomainKind.Bilinc,
                DifficultyLevel.Baslangic,
                "Fiziksel beyin süreçleri neden karanlıkta sessizce işlemek yerine öznel bir 'iç deneyim' (qualia) doğuruyor?",
                "Bilincin 'kolay problemleri' (dikkat, bellek, uyanıklık) ile 'zor problemi' (öznel deneyim) arasındaki farkı kavrayabilmek.",
                "Belirli beyin bölgeleri ve nöral ağ dinamiklerinin algı, uyanıklık ve farkındalıkla güçlü korelasyonları (NCC) deneysel olarak haritalanmıştır.",
                "Nöral bilgi işlemenin öznel deneyimi tam olarak neden ve nasıl ürettiğine dair üzerinde uzlaşılmış tek bir bilimsel kuram yoktur.",
                "bilinç, zor problem, qualia, sinirbilim",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 12),
                "Bilinçli deneyim beynin neresinde ve nasıl bütünleşir?",
                "Görsel, işitsel ve duygusal veriler beynin farklı bölgelerinde işlenmesine rağmen tek bir birleşik an olarak deneyimlenir.",
                DomainKind.Bilinc,
                DifficultyLevel.Orta,
                "Farklı duyusal alanlardan gelen sinyaller tek ve kesintisiz bir bilinçli sahneye nasıl birleşiyor?",
                "Bağlama (binding) problemini ve önde gelen sinirbilimsel bilinç kuramlarının beyin öngörülerini karşılaştırmak.",
                "Talamo-kortikal döngüler, geri beslemeli (recurrent) bağlantılar ve uzun erimli ön-arka korteks iletişimi bilinçli algıda kritik rol oynar.",
                "Bilinç için asıl belirleyici bölgenin arka sıcak bölge mi yoksa prefrontal küresel ağ mı olduğu büyük ölçekli karşılaştırmalı deneylerde hâlâ sınanmaktadır.",
                "beyin, sinirbilim, korteks, bütünleşme",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 13),
                "Hayvanlar ne ölçüde bilinçlidir?",
                "Memeliler, kuşlar ve kafadanbacaklılar (ahtapotlar) karmaşık öğrenme, ağrıdan kaçınma ve esnek problem çözme sergiler.",
                DomainKind.Bilinc,
                DifficultyLevel.Baslangic,
                "İnsan dışındaki hayvanların öznel deneyime sahip olup olmadığını bilimsel göstergelerle nasıl değerlendirebiliriz?",
                "Hayvan bilinci araştırmalarında nöroanatomik, davranışsal ve fizyolojik ölçütlerin sınırlarını tanımak.",
                "Tüm omurgalılarda ve ahtapot gibi bazı omurgasızlarda bilinçli deneyim olasılığını destekleyen güçlü davranışsal ve sinirsel göstergeler bulunmuştur.",
                "Sözel bildirim olmadığı için deneyimin niteliğini ve böcekler gibi daha basit sinir sistemlerindeki eşiği doğrudan ölçmek güçtür.",
                "hayvan bilinci, sinirbilim, ahtapot, etik",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 14),
                "Özgür irade nörobilimle nasıl bağdaşır?",
                "Beyin aktivitesinin bilinçli karar bildiriminden milisaniyeler önce değiştiğini gösteren deneyler, irade kavramı üzerine yoğun tartışma başlattı.",
                DomainKind.Bilinc,
                DifficultyLevel.Orta,
                "Kararlarımız tamamen öncül sinirsel süreçlerin ürünü müdür, yoksa bilinçli değerlendirme ve veto mekanizmaları gerçek bir nedensel rol oynar mı?",
                "Libet tipi deneylerin neyi gerçekten ölçtüğünü ve son yıllardaki yeniden yorumları ayırt etmek.",
                "Basit ve rastgele el hareketlerinde hazırlık potansiyeli bilinçli karar anından önce ölçülebilmektedir; ancak karmaşık ve anlamlı kararlarda süreç çok katmanlıdır.",
                "Bilinçli düşünmenin karmaşık uzun vadeli kararlarda fiziksel nedensellik içindeki tam ağırlığı hem sinirbilimde hem felsefede tartışılmaktadır.",
                "özgür irade, karar verme, libet, nörobilim",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 15),
                "Yapay zekâ sistemleri bilinç kazanabilir mi?",
                "Büyük dil modelleri akıcı metin üretebiliyor; ancak dilsel yetkinlik öznel deneyim anlamına gelmez.",
                DomainKind.Bilinc,
                DifficultyLevel.Orta,
                "Yeterince karmaşık bir hesaplamalı mimari öznel bilinç oluşturabilir mi, yoksa bilinç biyolojik sistemlere mi özgüdür?",
                "Zekâ/performans ile bilinçli deneyim (sentience) arasındaki ayrımı netleştirmek.",
                "Mevcut yapay zekâ modelleri ileri örüntü ve dil işleme başarısı gösterir; ancak biyolojik duygu, içsel yaşam veya doğrulanmış bilinç göstergesi taşımaz.",
                "Bilincin yalnızca işlevsel organizasyona mı (hesaplamalı işlevselcilik) yoksa belirli bir fiziksel/biyolojik alt katmana mı bağlı olduğu bilinmemektedir.",
                "yapay zekâ, yapay bilinç, zihin felsefesi",
                SeedTimestamp),

            // Bilinç Kavramları
            new ConceptNode(
                Id("20000000", 7),
                "Bilincin Nöral Korelatları (NCC)",
                "Belirli bir bilinçli algı deneyimi için gerekli ve yeterli en küçük sinirsel olaylar kümesidir.",
                DomainKind.Bilinc,
                DifficultyLevel.Baslangic,
                "NCC, örneğin bir yüzü bilinçli olarak fark ettiğimiz anda beyinde tutarlı biçimde ortaya çıkan, fark etmediğimizde ortaya çıkmayan sinirsel etkinlik örüntüleridir.",
                "Korelasyon bulmak önemli bir bilimsel adımdır ama tek başına nedensel açıklamayı tamamlamaz.",
                "ncc, sinirbilim, bilinç, beyin",
                SeedTimestamp),

            new ConceptNode(
                Id("20000000", 8),
                "Qualia (Öznel Deneyim Nitelikleri)",
                "Bir deneyimin 'nasıl hissettirdiği': sıcak kahvenin kokusu, mavi rengin görüntüsü veya acının niteliği.",
                DomainKind.Bilinc,
                DifficultyLevel.Baslangic,
                "Qualia, bilinçli durumların yalnızca üçüncü şahıs fiziksel ölçümlerle değil, bizzat yaşayan özne tarafından doğrudan hissedilen nitel yönüdür.",
                "Bilinç tartışmalarında bilgi işleme ile öznel his arasındaki boşluğu tanımlamak için kullanılır.",
                "qualia, öznel deneyim, felsefe, bilinç",
                SeedTimestamp),

            new ConceptNode(
                Id("20000000", 9),
                "Metabiliş (Düşünme Üzerine Düşünme)",
                "Bir zihnin kendi bilgi düzeyini, belirsizliğini ve karar süreçlerini izleyip değerlendirebilme yetisidir.",
                DomainKind.Bilinc,
                DifficultyLevel.Orta,
                "Metabiliş, 'bildiğimi biliyorum' ya da 'bu tahminimden emin değilim' biçiminde kendi bilişsel durumunu denetleme kapasitesidir.",
                "Bilimsel düşünme ve hata fark etme süreçlerinin temel yapı taşıdır.",
                "metabiliş, bilişsel bilim, özfarkındalık",
                SeedTimestamp),

            // Bilinç Hipotezleri
            new HypothesisNode(
                Id("30000000", 7),
                "Küresel Nöronal Çalışma Alanı Kuramı (GNWT)",
                "Bilincin, bilginin beynin uzun erimli ön-arka ağına 'yayınlanması' (küresel ateşleme) ile ortaya çıktığını öne sürer.",
                DomainKind.Bilinc,
                DifficultyLevel.Orta,
                "Bir duyusal bilgi prefrontal-parietal ağ üzerinden tüm bilişsel alt sistemlere (bellek, dil, eylem) erişilebilir hâle geldiğinde bilinçli olur.",
                "Erişim bilincini ve raporlanabilirliği iyi açıklasa da öznel deneyimin (qualia) neden bu yayına eşlik ettiği konusunda eleştirilir.",
                "Bilinçli algı sırasında prefrontal kortekste geç (~300 ms) küresel ateşleme imzasının zorunlu olup olmadığı çekişmeli deneylerle sınanmaktadır.",
                "gnwt, küresel çalışma alanı, bilinç, sinirbilim",
                SeedTimestamp),

            new HypothesisNode(
                Id("30000000", 8),
                "Bütünleşik Bilgi Kuramı (IIT)",
                "Bilincin, bir sistemin parçalarının toplamından daha fazla bütünleşik nedensel bilgi (Φ - Phi) üretmesiyle özdeş olduğunu öne sürer.",
                DomainKind.Bilinc,
                DifficultyLevel.Ileri,
                "Bir sistemin bilinç düzeyi, bileşenlerinin karşılıklı nedensel bütünleşme derecesine (Φ) bağlıdır; beyinde özellikle arka kortikal sıcak bölge belirleyicidir.",
                "Büyük ağlarda Φ değerini tam hesaplamak pratikte imkânsızdır ve kuramın panpsişizme yakın sonuçları bilim camiasında yoğun tartışma yaratır.",
                "Arka korteks senkronizasyonunun bilinçli içerikle kesintisiz sürüp sürmediği büyük ölçekli nörogörüntüleme deneyleriyle test edilmektedir.",
                "iit, bütünleşik bilgi, phi, bilinç, hipotez",
                SeedTimestamp),

            // Bilinç Kanıtları
            new EvidenceNode(
                Id("40000000", 7),
                "Cogitate Çekişmeli İşbirliği Deneyi (GNWT vs IIT)",
                "Uluslararası konsorsiyum, iki rakip bilinç kuramının öngörülerini fMRI, MEG ve iEEG ile aynı deney protokolünde test etti.",
                DomainKind.Bilinc,
                DifficultyLevel.Ileri,
                "Ön kayıtlı çok merkezli deneyler, arka duyusal kortekste kesintisiz içerik izleri (IIT ile kısmen uyumlu) ile prefrontal alanda beklenenden farklı dinamikler (GNWT'nin bazı öngörülerine meydan okuyan) ortaya koydu; her iki kuramın da tam doğrulanmadığı görüldü.",
                EvidenceStrength.Orta,
                "Ön kayıtlı (preregistered) çekişmeli işbirliği; fMRI, MEG ve intrakraniyal EEG kayıtları (Nature, 2025).",
                "cogitate, nature, gnwt, iit, sinirbilim",
                SeedTimestamp),

            new EvidenceNode(
                Id("40000000", 8),
                "Pertürbasyonel Karmaşıklık İndeksi (PCI) Klinik Bulguları",
                "TMS-EEG ile ölçülen beyin yanıt karmaşıklığı, uyanıklık, derin uyku ve anestezi durumlarını yüksek doğrulukla ayırt edebilmektedir.",
                DomainKind.Bilinc,
                DifficultyLevel.Orta,
                "Bilinçli durumlarda beyin korteksi hem bütünleşik hem de farklılaşmış karmaşık tepkiler üretirken, derin anestezi veya komada tepki yerel ve tekdüze kalır.",
                EvidenceStrength.Guclu,
                "Transkraniyal manyetik uyarım (TMS) eşliğinde yüksek yoğunluklu EEG kayıtları.",
                "pci, tms-eeg, anestezi, klinik sinirbilim",
                SeedTimestamp),

            // ==================== İNSANLIĞIN GELECEĞİ (5 Soru, 3 Kavram, 2 Hipotez, 2 Kanıt) ====================
            new QuestionNode(
                Id("10000000", 16),
                "Fermi Paradoksu: Başka uygarlıklar varsa neredeler?",
                "Evrendeki yıldız ve gezegen sayısının muazzam büyüklüğüne rağmen teknolojik uygarlıklara dair doğrulanmış hiçbir kanıt görmüyoruz.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Baslangic,
                "Samanyolu milyarlarca yıl yaşında ve milyarlarca gezegene sahipken neden henüz başka bir teknolojik uygarlıkla karşılaşmadık?",
                "Fermi Paradoksu'na getirilen astronomik, biyolojik ve sosyoteknolojik olası açıklamaları sınıflandırmak.",
                "Şimdiye kadar yapılan SETI radyo ve optik taramaları galaksinin yalnızca çok küçük bir kesrini incelemiştir ve doğrulanmış teknoişaret bulunmamıştır.",
                "Sessizliğin yaşamın nadirliğinden mi, yıldızlararası mesafelerden mi yoksa uygarlıkların kısa ömürlü olmasından mı kaynaklandığı bilinmemektedir.",
                "fermi paradoksu, seti, uygarlık, gelecek",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 17),
                "İleri yapay zekâ insan değerleriyle nasıl hizalanabilir?",
                "Yapay zekâ sistemleri daha özerk ve genel yetenekli hâle geldikçe güvenlik, denetlenebilirlik ve değer uyumu kritik mühendislik sorusuna dönüşüyor.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Orta,
                "Çok yetkin yapay zekâ sistemlerinin insan güvenliği, şeffaflık ve toplumsal değerlerle uyumlu çalışması teknik ve kurumsal olarak nasıl garanti edilebilir?",
                "Yapay zekâ hizalama (alignment) probleminin teknik ve yönetişim boyutlarını ayırt etmek.",
                "Mevcut büyük modeller halüsinasyon, ödül istismarı ve beklenmeyen genelleme davranışları gösterebilmekte; yorumlanabilirlik ve değerlendirme yöntemleri aktif olarak geliştirilmektedir.",
                "İnsanüstü uzmanlık alanlarında otomatik denetimin ve kesin güvenlik garantilerinin ölçeklenebilir çözümü henüz açık bir araştırma problemidir.",
                "yapay zekâ güvenliği, hizalama, etik, gelecek",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 18),
                "İnsanlık çok gezegenli bir tür olabilir mi?",
                "Ay ve Mars'ta kalıcı yerleşim kurmak yalnızca roket teknolojisi değil, radyasyon koruması ve kapalı ekosistem mühendisliği gerektirir.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Baslangic,
                "İnsanlar Dünya dışında kendi kendine yeten, uzun vadeli ve sağlıklı yerleşimler kurabilir mi?",
                "Uzay yerleşiminin fiziksel, biyolojik ve ekonomik darboğazlarını gerçekçi verilerle değerlendirmek.",
                "Yeniden kullanılabilir fırlatma sistemleri yörünge maliyetini düşürmüştür; Uluslararası Uzay İstasyonu uzun süreli mikro yerçekimi fizyolojisi hakkında kritik veri sağlamıştır.",
                "Kozmik radyasyona uzun dönemli maruz kalma, düşük yerçekiminde insan üremesi ve tam kapalı biyorejeneratif yaşam destek sistemleri henüz çözülmemiştir.",
                "uzay yerleşimi, mars, ay, çok gezegenli",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 19),
                "İklim ve biyosfer dengesini koruyarak uygarlığımızı sürdürebilir miyiz?",
                "Enerji geçişi, karbon döngüsü ve biyoçeşitlilik kaybı 21. yüzyılın en somut uygarlık ölçeğindeki sınamasıdır.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Baslangic,
                "Küresel enerji ve refah ihtiyacını karşılarken gezegensel iklim ve ekosistem sınırları içinde kalmak nasıl mümkün olabilir?",
                "İklim değişikliğinin fiziksel kanıtlarını, belirsizlik aralıklarını ve teknolojik/politika seçeneklerini ayırt etmek.",
                "Küresel ortalama yüzey sıcaklığı sanayi öncesi döneme göre belirgin biçimde artmıştır; temiz enerji (güneş, rüzgâr, batarya) maliyetleri hızla düşmektedir.",
                "Emisyon azaltım hızının sosyoekonomik dönüşüm hızı ve iklim geri besleme eşiklerinin kesin zamanlaması belirsizlik taşır.",
                "iklim, sürdürülebilirlik, enerji, biyosfer",
                SeedTimestamp),

            new QuestionNode(
                Id("10000000", 20),
                "Genetik mühendislik insan türünün geleceğini nasıl şekillendirecek?",
                "CRISPR ve sentetik biyoloji kalıtsal hastalıkları tedavi etme potansiyeli taşırken derin etik ve güvenlik soruları da doğurur.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Orta,
                "Gen düzenleme teknolojileri yalnızca hastalık tedavisinde mi kalmalı, yoksa insan biyolojisini değiştiren uygulamalara nereye kadar izin verilmeli?",
                "Somatik gen tedavisi ile kalıtsal (germline) düzenleme arasındaki bilimsel ve etik farkı kavramak.",
                "CRISPR tabanlı somatik tedaviler orak hücre anemisi gibi kalıtsal hastalıklarda klinik onay almaya başlamıştır.",
                "Çok genli karmaşık özelliklerde hedef dışı etkiler, uzun vadeli nesiller arası sonuçlar ve küresel etik yönetişim sınırları açık sorulardır.",
                "crispr, biyoteknoloji, genetik, etik",
                SeedTimestamp),

            // İnsanlığın Geleceği Kavramları
            new ConceptNode(
                Id("20000000", 10),
                "Kardaşev Ölçeği",
                "Bir uygarlığın teknolojik gelişmişliğini kontrol edebildiği toplam enerji miktarına göre sınıflandıran teorik ölçektir.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Baslangic,
                "Nikolay Kardaşev tarafından önerilen ölçek; Tip I (gezegen ölçeği), Tip II (yıldız ölçeği) ve Tip III (galaksi ölçeği) enerji kullanım düzeylerini tanımlar.",
                "İnsanlık bugün yaklaşık Tip 0,73 düzeyindedir; enerji verimliliği ve sürdürülebilirlik bu ölçeğin modern tamamlayıcılarıdır.",
                "kardaşev, enerji, uygarlık, astrofizik",
                SeedTimestamp),

            new ConceptNode(
                Id("20000000", 11),
                "Gezegensel Sınırlar (Planetary Boundaries)",
                "İnsanlığın güvenli biçimde faaliyet gösterebileceği dokuz temel Dünya sistemi eşik değerini tanımlayan çerçevedir.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Baslangic,
                "İklim değişikliği, biyoçeşitlilik bütünlüğü, tatlı su kullanımı ve azot-fosfor döngüleri gibi küresel süreçlerde güvenli çalışma alanını izler.",
                "Tek bir metriğe değil, birbiriyle etkileşen sistem eşiklerine odaklanır.",
                "gezegensel sınırlar, iklim, ekoloji, sürdürülebilirlik",
                SeedTimestamp),

            new ConceptNode(
                Id("20000000", 12),
                "Yapay Zekâ Hizalama (AI Alignment)",
                "Yapay zekâ sistemlerinin amaç ve davranışlarının tasarımcıların ve toplumun gerçek niyet ve değerleriyle uyumlu olmasını sağlama alanıdır.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Orta,
                "Hizalama, bir modelin yalnızca sayısal bir ödül ölçütünü maksimize etmesini değil, öngörülemeyen durumlarda da güvenli ve yararlı davranmasını hedefler.",
                "Yetenek artışı otomatik olarak güvenlik artışı sağlamaz; ayrı bir mühendislik disiplini gerektirir.",
                "ai alignment, yapay zekâ, güvenlik",
                SeedTimestamp),

            // İnsanlığın Geleceği Hipotezleri
            new HypothesisNode(
                Id("30000000", 9),
                "Büyük Filtre Hipotezi",
                "Yaşamın başlangıcı ile galaktik uygarlık aşaması arasında aşılması son derece zor en az bir evrimsel veya teknolojik darboğaz bulunduğunu öne sürer.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Orta,
                "Fermi Paradoksu'nun nedeni, cansız kimyadan yıldızlararası uygarlığa uzanan yolda çoğu sistemin geçemediği bir 'Büyük Filtre'dir; bu filtre geçmişimizde (abiyogenez/ökaryotlar) veya geleceğimizde (kendi kendini yok etme) olabilir.",
                "Evrende yalnızca tek bir yaşam örneğine (Dünya) sahip olduğumuz için filtrenin olasılıksal yerini istatistiksel olarak hesaplamak mümkün değildir.",
                "Mars'ta veya buzlu uydularda bağımsız mikrobiyal yaşam bulunması, erken filtrenin zayıf olduğuna ve riskin ileride olabileceğine dair önemli bir ipucu verir.",
                "büyük filtre, fermi paradoksu, varoluşsal risk, hipotez",
                SeedTimestamp),

            new HypothesisNode(
                Id("30000000", 10),
                "Dönüştürücü Yapay Zekâ / Hızlanan Bilişsel Geçiş Hipotezi",
                "Özerk bilimsel keşif ve mühendislik yapabilen genel yapay zekâ sistemlerinin, uygarlık ölçeğinde hızlı bir teknolojik sıçrama yaratabileceğini öngörür.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Orta,
                "Genel amaçlı yapay zekâ sistemleri araştırma ve geliştirme döngülerini hızlandırarak bilim, tıp ve enerji alanında tarihî ölçekte bir dönüşüm başlatabilir; ancak yönetişim ve hizalama eksikliği ciddi riskler doğurur.",
                "Ölçekleme yasalarının donanım, veri ve fiziksel deney darboğazlarında nerede yavaşlayacağı konusunda uzmanlar arasında keskin görüş ayrılıkları vardır.",
                "Modellerin yeni bilimsel keşifler üretme, uzun ufuklu güvenilir akıl yürütme ve güvenlik kıyaslamalarındaki gerçek performansı bu hipotezi zaman içinde sınar.",
                "yapay zekâ, tekillik, gelecek, teknoloji",
                SeedTimestamp),

            // İnsanlığın Geleceği Kanıtları
            new EvidenceNode(
                Id("40000000", 9),
                "IPCC AR6 Küresel İklim Değerlendirme Verileri",
                "Hükümetlerarası İklim Değişikliği Paneli'nin 6. değerlendirme raporu, atmosferik sera gazı artışı ile küresel ısınma arasındaki fiziksel bağı sentezler.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Baslangic,
                "Buz çekirdeği kayıtları, uydu ölçümleri ve okyanus ısı içeriği verileri, sanayi dönemi sonrası ~1,1 °C'yi aşan küresel ısınmanın baskın biçimde insan kaynaklı sera gazı emisyonlarından kaynaklandığını ortaya koymuştur.",
                EvidenceStrength.Guclu,
                "Küresel meteoroloji istasyonları, uydu radyometrisi, paleoklimatoloji ve bağımsız iklim modelleri sentezi.",
                "ipcc, iklim, veri, dünya sistemi",
                SeedTimestamp),

            new EvidenceNode(
                Id("40000000", 10),
                "Breakthrough Listen & SETI Geniş Bant Gözlemleri",
                "Dünya'nın en büyük radyo teleskoplarıyla binlerce yakın yıldızda yapay dar bant radyo sinyali araması yapılmıştır.",
                DomainKind.InsanliginGelecegi,
                DifficultyLevel.Orta,
                "Green Bank ve Parkes teleskoplarıyla yapılan sistematik taramalar, yakın yıldız sistemlerinde yüksek güçlü sürekli radyo vericilerinin yaygın olmadığını göstermiştir.",
                EvidenceStrength.Orta,
                "Yüksek çözünürlüklü radyo spektrometri ve insan kaynaklı radyo paraziti eleme boru hatları.",
                "seti, breakthrough listen, fermi, gözlem",
                SeedTimestamp)
        };

        return list;
    }

    private static List<Source> BuildSources()
    {
        return new List<Source>
        {
            new(Id("50000000", 1),
                "Planck 2018 Results — Cosmological Parameters",
                "Planck Collaboration (ESA)",
                "Astronomy & Astrophysics",
                "https://www.cosmos.esa.int/web/planck",
                SeedTimestamp,
                "ESA resmî uzay görevi ve hakemli kozmoloji konsorsiyumu yayını.",
                new DateTime(2020, 9, 1, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 2),
                "NASA WMAP & Big Bang Cosmology Overview",
                "NASA Goddard Space Flight Center",
                "NASA Science",
                "https://science.nasa.gov/universe/overview/",
                SeedTimestamp,
                "Resmî uzay ajansı bilimsel özet kaynağı."),

            new(Id("50000000", 3),
                "A Direct Empirical Proof of the Existence of Dark Matter (Bullet Cluster)",
                "Clowe et al. / NASA Chandra X-ray Observatory",
                "The Astrophysical Journal Letters",
                "https://chandra.harvard.edu/photo/2006/1e0657/",
                SeedTimestamp,
                "Hakemli astrofizik makalesi ve Chandra gözlemevi arşivi.",
                new DateTime(2006, 8, 21, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 4),
                "Observation of Gravitational Waves from a Binary Black Hole Merger (GW150914)",
                "LIGO Scientific Collaboration & Virgo Collaboration",
                "Physical Review Letters",
                "https://www.ligo.caltech.edu/page/press-release-gw150914",
                SeedTimestamp,
                "2017 Nobel Fizik Ödülü'ne konu olan doğrudan kütleçekim dalgası gözlemi.",
                new DateTime(2016, 2, 11, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 5),
                "First M87 Event Horizon Telescope Results",
                "Event Horizon Telescope Collaboration",
                "The Astrophysical Journal Letters",
                "https://eventhorizontelescope.org/",
                SeedTimestamp,
                "Uluslararası VLBI radyo interferometri konsorsiyumu.",
                new DateTime(2019, 4, 10, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 6),
                "The Nobel Prize in Chemistry 2009 — Structure and Function of the Ribosome",
                "The Royal Swedish Academy of Sciences",
                "NobelPrize.org",
                "https://www.nobelprize.org/prizes/chemistry/2009/summary/",
                SeedTimestamp,
                "Nobel Komitesi bilimsel arka plan özeti.",
                new DateTime(2009, 10, 7, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 7),
                "The Origin of Life at Alkaline Hydrothermal Vents",
                "Martin, Baross, Kelley & Russell",
                "Nature Reviews Microbiology",
                "https://www.nature.com/articles/nrmicro1991",
                SeedTimestamp,
                "Hakemli moleküler evrim ve jeokimya derlemesi.",
                new DateTime(2008, 11, 1, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 8),
                "NASA Exoplanet Archive & Exploration Program",
                "NASA / Caltech IPAC",
                "NASA Exoplanet Science Institute",
                "https://exoplanets.nasa.gov/",
                SeedTimestamp,
                "Doğrulanmış ötegezegen verileri için resmî NASA arşivi."),

            new(Id("50000000", 9),
                "James Webb Space Telescope — Exoplanet Atmospheres",
                "NASA / ESA / CSA",
                "NASA Webb Science",
                "https://science.nasa.gov/mission/webb/",
                SeedTimestamp,
                "Resmî JWST görev ve spektroskopi sayfası."),

            new(Id("50000000", 10),
                "Adversarial Testing of Global Neuronal Workspace and Integrated Information Theories of Consciousness",
                "Cogitate Consortium (Ferrante, Gorska-Klimowska, Melloni et al.)",
                "Nature",
                "https://www.nature.com/articles/s41586-025-08888-1",
                SeedTimestamp,
                "Ön kayıtlı çok merkezli çekişmeli işbirliği sinirbilim çalışması.",
                new DateTime(2025, 4, 30, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 11),
                "A Theoretically Based Index of Consciousness Independent of Sensory Processing and Behavior (PCI)",
                "Casali, Gosseries, Rosanova, Massimini et al.",
                "Science Translational Medicine",
                "https://www.science.org/doi/10.1126/scitranslmed.3006294",
                SeedTimestamp,
                "Hakemli klinik sinirbilim makalesi (TMS-EEG).",
                new DateTime(2013, 8, 14, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 12),
                "Consciousness — Stanford Encyclopedia of Philosophy",
                "Robert Van Gulick",
                "Stanford University",
                "https://plato.stanford.edu/entries/consciousness/",
                SeedTimestamp,
                "Hakemli akademik felsefe ve bilişsel bilim ansiklopedisi."),

            new(Id("50000000", 13),
                "IPCC Sixth Assessment Report (AR6) Synthesis Report",
                "Intergovernmental Panel on Climate Change (IPCC)",
                "IPCC / WMO / UNEP",
                "https://www.ipcc.ch/assessment-report/ar6/",
                SeedTimestamp,
                "Uluslararası hakemli iklim bilimi sentez raporu.",
                new DateTime(2023, 3, 20, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 14),
                "Breakthrough Listen — Search for Extraterrestrial Intelligence Data Archive",
                "UC Berkeley SETI Research Center",
                "Breakthrough Initiatives",
                "https://breakthroughinitiatives.org/initiative/1",
                SeedTimestamp,
                "Açık veri paylaşan akademik SETI gözlem programı."),

            new(Id("50000000", 15),
                "NIST AI Risk Management Framework (AI RMF 1.0)",
                "National Institute of Standards and Technology",
                "U.S. Department of Commerce / NIST",
                "https://www.nist.gov/itl/ai-risk-management-framework",
                SeedTimestamp,
                "Yapay zekâ güvenilirliği ve risk yönetimi için resmî standart çerçevesi.",
                new DateTime(2023, 1, 26, 0, 0, 0, DateTimeKind.Utc)),

            new(Id("50000000", 16),
                "NASA Astrobiology Strategy & Biosignatures",
                "NASA Astrobiology Program",
                "NASA",
                "https://astrobiology.nasa.gov/",
                SeedTimestamp,
                "Resmî NASA astrobiyoloji araştırma kaynağı.")
        };
    }

    private static List<EvidenceSource> BuildEvidenceSources()
    {
        return new List<EvidenceSource>
        {
            // Evren kanıtları -> kaynaklar
            new(Id("40000000", 1), Id("50000000", 1), "Planck 2018 kozmolojik parametreleri ve CMB güç spektrumu."),
            new(Id("40000000", 1), Id("50000000", 2), "Büyük Patlama kozmolojisi genel çerçevesi."),
            new(Id("40000000", 2), Id("50000000", 3), "Chandra X-ışını ve mercekleme ayrışması."),
            new(Id("40000000", 3), Id("50000000", 4), "GW150914 ikili kara delik birleşmesi tespiti."),
            new(Id("40000000", 3), Id("50000000", 5), "M87* olay ufku gölgesi görüntüsü."),

            // Yaşam kanıtları -> kaynaklar
            new(Id("40000000", 4), Id("50000000", 6), "Ribozomun RNA katalitik merkezinin yapısı."),
            new(Id("40000000", 5), Id("50000000", 7), "Alkali hidrotermal baca proton gradyanı modeli."),
            new(Id("40000000", 5), Id("50000000", 16), "NASA astrobiyoloji erken yaşam araştırmaları."),
            new(Id("40000000", 6), Id("50000000", 8), "Doğrulanmış ötegezegen kataloğu."),
            new(Id("40000000", 6), Id("50000000", 9), "JWST kızılötesi atmosfer spektroskopisi."),

            // Bilinç kanıtları -> kaynaklar
            new(Id("40000000", 7), Id("50000000", 10), "Cogitate GNWT-IIT çekişmeli işbirliği sonuçları."),
            new(Id("40000000", 7), Id("50000000", 12), "Bilinç kuramları akademik kavramsal çerçeve."),
            new(Id("40000000", 8), Id("50000000", 11), "TMS-EEG PCI klinik doğrulaması."),

            // İnsanlığın Geleceği kanıtları -> kaynaklar
            new(Id("40000000", 9), Id("50000000", 13), "IPCC AR6 sentez ve fiziksel bilim verileri."),
            new(Id("40000000", 10), Id("50000000", 14), "Breakthrough Listen radyo gözlem arşivi."),
            new(Id("40000000", 10), Id("50000000", 15), "Teknolojik risk yönetimi bağlamı.")
        };
    }

    private static List<KnowledgeRelation> BuildRelations()
    {
        var idx = 1;
        KnowledgeRelation Rel(Guid src, Guid dst, RelationType type, string label) =>
            new(Id("60000000", idx++), src, dst, type, label, SeedTimestamp);

        Guid Q(int n) => Id("10000000", n);
        Guid C(int n) => Id("20000000", n);
        Guid H(int n) => Id("30000000", n);
        Guid E(int n) => Id("40000000", n);

        return new List<KnowledgeRelation>
        {
            // EVREN ilişkileri
            Rel(C(1), Q(1), RelationType.OnKosuldur, "Erken evreni anlamak için temel gözlem"),
            Rel(H(1), Q(1), RelationType.Aciklar, "Erken evrenin düzlüğünü ve genişlemesini açıklar"),
            Rel(H(2), Q(1), RelationType.Aciklar, "Önceki büzülmeden sıçrama önerir"),
            Rel(H(1), H(2), RelationType.Alternatiftir, "Erken evrenin kökeni için alternatif modeller"),
            Rel(E(1), H(1), RelationType.Destekler, "Düzlük ve ölçekten bağımsız dalgalanmaları destekler"),
            Rel(E(1), H(2), RelationType.Sorgular, "Döngüsel modellerin tutarlılık sınırlarını zorlar"),
            Rel(E(1), C(1), RelationType.Destekler, "CMB yüksek hassasiyetli tam haritası"),

            Rel(C(2), Q(2), RelationType.OnKosuldur, "Karanlık kütle dağılımını ölçme aracı"),
            Rel(H(3), Q(2), RelationType.Aciklar, "Karanlık parçacık açıklaması"),
            Rel(H(4), Q(2), RelationType.Aciklar, "Değiştirilmiş kütleçekim açıklaması"),
            Rel(H(3), H(4), RelationType.Alternatiftir, "Parçacık vs kütleçekim yasası tartışması"),
            Rel(E(2), H(3), RelationType.Destekler, "Kütle merkezi ile sıcak gaz ayrışmasını gösterir"),
            Rel(E(2), H(4), RelationType.Sorgular, "Saf MOND açıklamasına güçlü meydan okuma"),
            Rel(E(1), H(3), RelationType.Destekler, "CMB akustik tepe oranlarıyla uyumlu"),
            Rel(E(1), H(4), RelationType.Sorgular, "Karanlık madde olmadan CMB tepe uyumu zor"),

            Rel(C(3), Q(3), RelationType.OnKosuldur, "Kara delik nedensellik sınırı"),
            Rel(E(3), Q(3), RelationType.Destekler, "Kara deliklerin gerçek fiziksel varlığı"),
            Rel(E(3), C(3), RelationType.Destekler, "Olay ufku ölçeğinde doğrudan gözlem"),
            Rel(E(1), Q(4), RelationType.Destekler, "Kozmik enerji bütçesinin ~%68'i karanlık enerji"),
            Rel(H(1), Q(5), RelationType.Iliskilidir, "Sonsuz şişme ve çoklu evren bağlantısı"),

            // YAŞAM ilişkileri
            Rel(C(4), Q(6), RelationType.OnKosuldur, "Tüm canlıların ortak biyokimyasal kökeni"),
            Rel(H(5), Q(6), RelationType.Aciklar, "Genetik bilgi-önce yaklaşımı"),
            Rel(H(6), Q(6), RelationType.Aciklar, "Enerji metabolizması-önce yaklaşımı"),
            Rel(H(5), H(6), RelationType.Alternatiftir, "Bilgi-önce vs metabolizma-önce abiyogenez yaklaşımları"),
            Rel(E(4), H(5), RelationType.Destekler, "Ribozomun RNA katalitik çekirdeği güçlü destek"),
            Rel(E(5), H(6), RelationType.Destekler, "Alkali bacalarda doğal proton gradyanı oluşumu"),
            Rel(E(5), H(5), RelationType.Sorgular, "Sıcak su ortamında serbest RNA kararlılığını sorgular"),

            Rel(C(6), Q(7), RelationType.OnKosuldur, "Uzaktan yaşam tespiti ölçütü"),
            Rel(E(6), Q(7), RelationType.Destekler, "Binlerce kayalık ötegezegen ve atmosfer verisi"),
            Rel(E(6), C(6), RelationType.Destekler, "JWST atmosfer spektroskopisi uygulaması"),
            Rel(C(5), Q(8), RelationType.Aciklar, "Ökaryot enerji sıçramasının temel mekanizması"),
            Rel(C(4), Q(9), RelationType.Iliskilidir, "Yaşamın ortak moleküler çekirdeği"),
            Rel(C(5), Q(10), RelationType.Iliskilidir, "Mitokondriyal işlev ve hücresel yaşlanma"),

            // BİLİNÇ ilişkileri
            Rel(C(7), Q(11), RelationType.OnKosuldur, "Bilinçli deneyimin sinirsel karşılıkları"),
            Rel(C(8), Q(11), RelationType.OnKosuldur, "Öznel deneyimin felsefi/kavramsal tanımı"),
            Rel(H(7), Q(12), RelationType.Aciklar, "Küresel yayın mekanizmasıyla bütünleşme"),
            Rel(H(8), Q(12), RelationType.Aciklar, "Yüksek bütünleşik nedensel bilgi (Φ) yaklaşımı"),
            Rel(H(7), H(8), RelationType.Alternatiftir, "Önde gelen iki rakip sinirbilimsel bilinç kuramı"),
            Rel(E(7), H(7), RelationType.Sorgular, "Prefrontal sürekli ateşleme öngörüsünü sorgular"),
            Rel(E(7), H(8), RelationType.Destekler, "Arka kortekste kesintisiz içerik izlerini kısmen destekler"),
            Rel(E(8), H(8), RelationType.Destekler, "Bütünleşme + farklılaşma karmaşıklığı ile uyumlu"),
            Rel(E(8), H(7), RelationType.Destekler, "Uzun erimli kortikal iletişim kaybını anesteziyle ilişkilendirir"),
            Rel(C(7), Q(13), RelationType.Iliskilidir, "Türler arası nöral bilinç göstergeleri"),
            Rel(C(9), Q(14), RelationType.Iliskilidir, "Bilinçli öz-denetim ve karar değerlendirme"),
            Rel(C(8), Q(15), RelationType.Sorgular, "Dil başarısı ile öznel deneyim arasındaki fark"),
            Rel(H(7), Q(15), RelationType.Iliskilidir, "İşlevsel küresel çalışma alanı mimarisi tartışması"),

            // İNSANLIĞIN GELECEĞİ ilişkileri
            Rel(C(10), Q(16), RelationType.OnKosuldur, "Uygarlıkların enerji ölçeği çerçevesi"),
            Rel(H(9), Q(16), RelationType.Aciklar, "Kozmik sessizlik için evrimsel/teknolojik darboğaz"),
            Rel(E(10), H(9), RelationType.Destekler, "Yakın yıldızlarda güçlü radyo vericisi bulunmaması"),
            Rel(E(6), Q(16), RelationType.Iliskilidir, "Gezegen bolluğu Fermi Paradoksu'nu keskinleştirir"),

            Rel(C(12), Q(17), RelationType.OnKosuldur, "Güvenli yapay zekâ tasarımı çerçevesi"),
            Rel(H(10), Q(17), RelationType.Iliskilidir, "Hızlanan yetenek artışı hizalama aciliyetini büyütür"),
            Rel(H(9), H(10), RelationType.Alternatiftir, "Teknolojik darboğaz riski vs dönüştürücü sıçrama senaryosu"),
            Rel(C(10), Q(18), RelationType.Iliskilidir, "Gezegen ölçeğinden güneş sistemi ölçeğine geçiş"),
            Rel(C(11), Q(19), RelationType.OnKosuldur, "Güvenli Dünya sistemi eşikleri"),
            Rel(E(9), Q(19), RelationType.Destekler, "Küresel ısınmanın fiziksel gözlem ve model kanıtları"),
            Rel(E(9), H(9), RelationType.Iliskilidir, "Gezegensel sürdürülebilirlik gelecekteki filtre tartışması"),
            Rel(C(12), Q(20), RelationType.Iliskilidir, "İleri teknolojilerde yönetişim ve etik sınırlar"),

            // Disiplinlerarası köprüler (haritada 4 alanı birbirine bağlar!)
            Rel(Q(7), Q(16), RelationType.Iliskilidir, "Biyolojik yaşam arayışından teknolojik uygarlık arayışına"),
            Rel(Q(15), Q(17), RelationType.Iliskilidir, "Yapay bilinç tartışmasından yapay zekâ güvenliğine"),
            Rel(Q(6), Q(1), RelationType.Iliskilidir, "Kozmik element sentezinden kimyasal yaşamın doğuşuna")
        };
    }

    private static List<ExplorationPath> BuildExplorationPaths()
    {
        Guid Q(int n) => Id("10000000", n);
        Guid C(int n) => Id("20000000", n);
        Guid H(int n) => Id("30000000", n);
        Guid E(int n) => Id("40000000", n);

        var p1 = new ExplorationPath(
            Id("70000000", 1),
            "Evrenin İlk Anı ve Karanlık Kozmos",
            "Büyük Patlama sorusundan başlayarak CMB kanıtı, şişme kuramı ve karanlık madde tartışmasına uzanan temel kozmoloji yolculuğu.",
            DomainKind.Evren,
            DifficultyLevel.Baslangic,
            35,
            "Hazır Kürasyon Rotası",
            SeedTimestamp);
        p1.AddStep(1, Q(1), "Önce büyük soruyu aç: neyi biliyoruz, t=0 sınırında ne bilinmiyor?");
        p1.AddStep(2, C(1), "Erken evrenin fosil ışığı olan CMB kavramını incele.");
        p1.AddStep(3, E(1), "ESA Planck uydusunun ölçümlerine ve kaynaklarına göz at.");
        p1.AddStep(4, H(1), "Kozmik Şişme hipotezini ve belirsizlik notunu değerlendir.");
        p1.AddStep(5, Q(2), "Şimdi karanlık madde gizemine ve Kurşun Kümesi kanıtına geç.");
        p1.AddStep(6, E(2), "Karanlık madde lehine en güçlü gözlemlerden birini incele.", isOptional: true);
        p1.Publish();

        var p2 = new ExplorationPath(
            Id("70000000", 2),
            "Cansız Kimyadan Yıldızlararası Yaşama",
            "Yaşamın kökeni, iki rakip abiyogenez hipotezi ve ötegezegenlerde biyoişaret arayışı.",
            DomainKind.Yasam,
            DifficultyLevel.Baslangic,
            30,
            "Hazır Kürasyon Rotası",
            SeedTimestamp);
        p2.AddStep(1, Q(6), "Cansız kimyadan canlılığa geçişte ne biliyoruz?");
        p2.AddStep(2, C(4), "Tüm canlıların ortak atası LUCA kavramını tanı.");
        p2.AddStep(3, H(5), "RNA Dünyası hipotezini ve ribozom kanıtını incele.");
        p2.AddStep(4, H(6), "Alternatif Hidrotermal Baca hipoteziyle karşılaştır.");
        p2.AddStep(5, Q(7), "Dünya dışındaki yaşam ve JWST gözlemlerini keşfet.");
        p2.Publish();

        var p3 = new ExplorationPath(
            Id("70000000", 3),
            "Zihnin Sınırları: Bilinç Nasıl Doğar?",
            "Öznel deneyim (qualia) sorusundan modern sinirbilim kuramlarına ve Cogitate deneyine uzanan keşif.",
            DomainKind.Bilinc,
            DifficultyLevel.Orta,
            30,
            "Hazır Kürasyon Rotası",
            SeedTimestamp);
        p3.AddStep(1, Q(11), "Bilincin zor problemini ve bilinen/bilinmeyen ayrımını oku.");
        p3.AddStep(2, C(7), "Nöral korelat (NCC) yaklaşımının gücünü ve sınırını gör.");
        p3.AddStep(3, H(7), "Küresel Nöronal Çalışma Alanı (GNWT) kuramını incele.");
        p3.AddStep(4, H(8), "Bütünleşik Bilgi Kuramı (IIT) ile yan yana karşılaştır.");
        p3.AddStep(5, E(7), "Cogitate çekişmeli deney bulgularına bak.");
        p3.Publish();

        var p4 = new ExplorationPath(
            Id("70000000", 4),
            "İnsanlığın Uzun Vadeli Geleceği",
            "Fermi Paradoksu, gezegensel sınırlar ve yapay zekâ hizalama sorularını birleştiren gelecek rotası.",
            DomainKind.InsanliginGelecegi,
            DifficultyLevel.Baslangic,
            25,
            "Hazır Kürasyon Rotası",
            SeedTimestamp);
        p4.AddStep(1, Q(16), "Kozmik sessizlik ve Fermi Paradoksu ile başla.");
        p4.AddStep(2, H(9), "Büyük Filtre hipotezinin geçmiş ve gelecek senaryolarını tart.");
        p4.AddStep(3, Q(19), "İklim ve gezegensel sınırların fiziksel verilerini incele.");
        p4.AddStep(4, Q(17), "Yapay zekâ hizalama sorusunu ve risk çerçevesini keşfet.");
        p4.Publish();

        return new List<ExplorationPath> { p1, p2, p3, p4 };
    }
}
