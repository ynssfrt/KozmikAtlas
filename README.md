# Kozmik Atlas — Büyük Sorulara Kişisel Bir Keşif Yolculuğu

**Sürüm:** 1.0-mvp (M1–M6 tamamlandı)  
**Platform:** C# • .NET 8 (`net8.0-windows`) • Windows Forms • DevExpress 26.1.6 • EF Core 8 + SQLite • Google Gemini API  
**Tür:** Bireysel Windows masaüstü uygulaması

Kozmik Atlas; **Evren, Yaşam, Bilinç ve İnsanlığın Geleceği** alanlarındaki büyük soruları, yerleşik kavramları, bilimsel hipotezleri ve gözlemsel/deneysel kanıtları doğrulanabilir kaynaklarla birlikte sunan kişisel bir keşif rehberidir. Uygulama bilimsel dürüstlüğü merkeze alır: bilinen olgular, belirsizlik içeren hipotezler ve açık sorular her ekranda görsel ve metinsel olarak ayrılır.

## Çözüm Mimarisi (Katmanlı Modüler Monolit)

```text
KozmikAtlas.sln
├── src/
│   ├── KozmikAtlas.Domain/          Soyut KnowledgeNode hiyerarşisi, iş kuralları, IExplorationStrategy
│   ├── KozmikAtlas.Application/     Exploration, KnowledgeManagement, Progress, AiGuide, Report servisleri
│   ├── KozmikAtlas.Infrastructure/  EF Core/SQLite (AtlasDbContext), 52 düğümlü tohum veri, GeminiAiTextGenerator
│   └── KozmikAtlas.WinForms/        DevExpress 26.1.6 UI (AccordionControl, GridControl, DiagramControl, WXI tema)
├── tests/
│   └── KozmikAtlas.Tests/           Domain OOP, SQLite entegrasyon, Gemini AI hata/güvenlik ve NFR-05 testleri
└── docs/                            Kapsam, gereksinimler, mimari, veri modeli, izlenebilirlik ve UML (.puml)
```

## Öne Çıkan Özellikler (MVP)

- **Dört Keşif Alanı ve 52 Kürasyonlu Düğüm:** 20 ana soru, 12 temel kavram, 10 bilimsel hipotez, 10 kanıt, 16 doğrulanabilir bilimsel kaynak, 60+ yönlü ilişki ve 4 hazır keşif rotası.
- **Zengin Kartlı Arayüz ve Koyu/Açık Tema:** DevExpress `WXI` / `WXI Darkness` tema geçişi (kalıcı yerel tercih), Düğüm Ayrıntısında renk kodlu epistemik bilgi kartları, tıklanabilir etiket rozetleri ve alan ilerleme çubukları.
- **Gelişmiş 2B Etkileşimli Bilgi Haritası (`DevExpress DiagramControl`):** Renk kodlu düğümler, **İlerleme Isı Haritası Modu**, seçili düğüm için **1-adım bağlantı vurgulama**, harita içi canlı arama, düğüm türü filtreleri, yakınlaştırma (`+`/`−`), tıklanabilir komşu listesi ve **PNG/SVG görsel dışa aktarma**.
- **Strateji Tabanlı Rota Üretimi ve Özel Rota Düzenleyici (`Strategy` + `Builder`):** `CuriosityFirstStrategy` (Merak Odaklı) ve `BalancedLearningStrategy` (Dengeli Öğrenme) stratejileriyle taslak üretme; `PathEditorDialog` ile özel rota oluşturma/düzenleme (`▲/▼` sıralama, yayınla/arşivle), canlı rota ilerleme çubuğu ve **▶ Sıradaki Adıma Devam Et** kısayolu.
- **Hipotez / Kanıt / Kaynak Karşılaştırması ve Gemini Sentezi:** Tek tıkla hazır bilimsel tartışma çiftleri (`Şişme vs Döngüsel`, `Karanlık Madde vs MOND`, `RNA vs Hidrotermal`, `GNWT vs IIT`), destekleyen/sorgulayan kanıt kartları ve **✦ Gemini ile Sentezle** özelliği.
- **Kişisel Keşif İzi, Yedekleme ve Grafikli Rapor (`DevExpress ChartControl`):** Dashboard'da **Kaldığın Yerden Devam Et** & **Merak Kıvılcımı**, profil adı düzenleme, **SQLite çevrimiçi yedek alma / geri yükleme**, global klavye kısayolları (`Ctrl+K`, `Ctrl+D`, `Ctrl+M`, `Ctrl+T`, `Ctrl+B`, `F1`) ve GoF **Template Method** ile **HTML / Markdown (`.md`) Keşif Raporu dışa aktarma**.
- **Kozmik Zaman Çizelgesi ve Ölçek Gezgini (`FR-14`):** Büyük Patlama'dan uzak geleceğe 10 kozmik çağ ve $10^{-35}\text{ m}$'den $10^{26}\text{ m}$'ye 10 logaritmik ölçek basamağı; her basamak ilgili bilgi düğümlerine doğrudan bağlıdır.
- **Doğrulamalı CRUD ve JSON İçerik Paketi İçe/Dışa Aktarma:** Düğüm, ilişki, kaynak (ve kanıt-kaynak bağı) ile rota yönetimi; silme öncesi bağımlılık özeti uyarısı ve idempotent JSON içerik paketi paylaşımı.
- **Çok Turlu Google Gemini AI Rehberi:** Düğüm bazlı çok turlu keşif sohbet geçmişi, kaynak bağlamlı açıklama/takip sorusu üretimi, **Canlı Bağlantı Testi**, tüm sohbeti panoya kopyalama veya tek tıkla kişisel günlüğe kaydetme ve API anahtarı olmadan kesintisiz çevrimdışı keşif.

## Çalıştırma ve Geliştirme

1. Visual Studio 2026 ile `KozmikAtlas.sln` dosyasını açın veya terminalden çalıştırın:
   ```powershell
   dotnet build KozmikAtlas.sln
   dotnet test KozmikAtlas.sln
   dotnet run --project src/KozmikAtlas.WinForms/KozmikAtlas.WinForms.csproj
   ```
2. İlk açılışta veritabanı otomatik olarak `%LocalAppData%\KozmikAtlas\atlas.db` konumunda oluşturulur ve başlangıç içeriği yüklenir.

## Yayın Paketi ve Temiz Ortam Doğrulaması (M7)

Visual Studio gerektirmeyen self-contained `win-x64` yayın paketi ve ZIP arşivi oluşturmak için:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\publish-release.ps1 -CreateZip
```

Yayın paketini izole ve boş bir `LOCALAPPDATA` ortamında test etmek, ilk açılış SQLite veritabanı oluşumunu ve Git/yayın gizli anahtar taramasını (NFR-06/07) doğrulamak için:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\verify-clean-env.ps1
```

Ayrıntılı kurulum, kullanım ve 5–7 dakikalık sunum akışı için bkz. `docs/08-kurulum-ve-kullanim-kilavuzu.md`.
Tasarım kalıpları ve ADR belgeleri için bkz. `docs/07-tasarim-kaliplari-ve-adr.md` ve `docs/UML/09-design-patterns.puml`.

## Google Gemini API Yapılandırması ve Güvenlik

- API anahtarı kaynak koda, Git geçmişine veya yayın paketine **asla yazılmaz**.
- Uygulama içindeki **⚙ Gemini AI Ayarları** penceresinden kendi Google Gemini API anahtarınızı ve modelinizi (varsayılan `gemini-2.5-flash`) kaydedebilirsiniz; ayarlar yalnızca `%LocalAppData%\KozmikAtlas\Settings\settings.json` dosyasında saklanır.
- API kullanımı Google hesabınızın kota ve ücretlendirme koşullarına tabidir. Anahtar girilmeden de tüm keşif, harita, rota, CRUD ve hipotez karşılaştırma özellikleri çalışır.
