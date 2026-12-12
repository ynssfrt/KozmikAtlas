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
- **2B Etkileşimli Bilgi Haritası (`DevExpress DiagramControl`):** Renk kodlu düğümler, yönlü ilişki okları, Sugiyama/Ağaç otomatik yerleşimi, odak düğüm çevresi filtresi ve çift tıkla ayrıntıya geçiş.
- **Strateji Tabanlı Rota Üretimi (`IExplorationStrategy`):** `CuriosityFirstStrategy` (Merak Odaklı) ve `BalancedLearningStrategy` (Dengeli Öğrenme) stratejileriyle taslak üretme ve veritabanına kaydetme.
- **Hipotez / Kanıt / Kaynak Karşılaştırması:** İki hipotezin iddiası, belirsizlik notu, sınanabilirliği, destekleyen/sorgulayan kanıtları ve kaynaklarının yan yana incelenmesi.
- **Kişisel Keşif İzi:** İlerleme durum makinesi (`Başlatılmadı` / `Sürüyor` / `Tamamlandı`), yer imleri, düğüme bağlı veya genel kişisel günlük notları ve keşif özet raporu.
- **Doğrulamalı CRUD Yönetimi:** Düğüm, ilişki, kaynak (ve kanıt-kaynak bağı) ile rota ekleme/düzenleme/silme; silme öncesi bağımlılık özeti uyarısı.
- **Bağlamlı Google Gemini AI Rehberi:** Seçili düğüm ve kayıtlı kaynak bağlamıyla açıklama ve takip sorusu üretimi; kaynak uydurmayı engelleyen bağlam kısıtı, iptal/yeniden deneme ve API anahtarı olmadan kesintisiz çevrimdışı keşif.

## Çalıştırma ve Geliştirme

1. Visual Studio 2026 ile `KozmikAtlas.sln` dosyasını açın veya terminalden çalıştırın:
   ```powershell
   dotnet build KozmikAtlas.sln
   dotnet test KozmikAtlas.sln
   dotnet run --project src/KozmikAtlas.WinForms/KozmikAtlas.WinForms.csproj
   ```
2. İlk açılışta veritabanı otomatik olarak `%LocalAppData%\KozmikAtlas\atlas.db` konumunda oluşturulur ve başlangıç içeriği yüklenir.

## Google Gemini API Yapılandırması ve Güvenlik

- API anahtarı kaynak koda, Git geçmişine veya yayın paketine **asla yazılmaz**.
- Uygulama içindeki **⚙ Gemini AI Ayarları** penceresinden kendi Google Gemini API anahtarınızı ve modelinizi (varsayılan `gemini-2.5-flash`) kaydedebilirsiniz; ayarlar yalnızca `%LocalAppData%\KozmikAtlas\Settings\settings.json` dosyasında saklanır.
- API kullanımı Google hesabınızın kota ve ücretlendirme koşullarına tabidir. Anahtar girilmeden de tüm keşif, harita, rota, CRUD ve hipotez karşılaştırma özellikleri çalışır.
