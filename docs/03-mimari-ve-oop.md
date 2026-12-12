# 03 — Mimari ve OOP Tasarımı

## Önerilen mimari

**Katmanlı modüler monolit**: dağıtım ve geliştirme tek uygulama olarak kalır; sorumluluklar projeler arasında ayrılır.

```text
KozmikAtlas.sln
src/
  KozmikAtlas.WinForms/       DevExpress formları, kullanıcı etkileşimi
  KozmikAtlas.Application/    Kullanım senaryoları, DTO'lar, servis arayüzleri
  KozmikAtlas.Domain/         Varlıklar, enum'lar, iş kuralları
  KozmikAtlas.Infrastructure/ EF Core/SQLite, AI sağlayıcı adaptörü, içerik tohumu, ayarlar
 tests/
  KozmikAtlas.Tests/          Domain/Application birim testleri
 docs/
  UML/                        PlantUML kaynakları
```

## Katman sorumlulukları

- **WinForms/UI:** DevExpress GridControl, DiagramControl, Ribbon/Navigation ve formlar. Girdiyi toplar, servis çağırır, sonucu gösterir. Doğrudan SQL/HTTP yapmaz.
- **Application:** `ExplorationService`, `KnowledgeManagementService`, `ProgressService`, `AiGuideService`, `ReportService`. İş akışlarını birleştirir, sınırları doğrular, domain nesneleriyle çalışır.
- **Domain:** `KnowledgeNode` hiyerarşisi, `KnowledgeRelation`, `Source`, `ExplorationPath`, `PathStep`, `NodeProgress`, `Bookmark`, `JournalEntry`, iş kuralları ve enum'lar.
- **Infrastructure:** `AtlasDbContext`, EF Core eşlemesi/migration, SQLite dosyası, başlangıç içerikleri, `IAiTextGenerator` uygulaması, kullanıcı ayarları ve loglama.

## OOP beklentilerinin görünür karşılıkları

| Kavram | Projedeki somut kullanım | Neden anlamlı? |
|---|---|---|
| Sınıf/nesne | `KnowledgeNode`, `Source`, `ExplorationPath`, `JournalEntry` | Gerçek alan kavramlarını temsil eder. |
| Kapsülleme | `Rename`, `UpdateSummary`, `Publish` gibi metotlarda doğrulama; setter'ların kontrol edilmesi | Geçersiz nesne durumunu engeller. |
| Kalıtım | Soyut `KnowledgeNode`; türev `QuestionNode`, `ConceptNode`, `HypothesisNode`, `EvidenceNode` | Ortak kimlik/açıklama davranışı paylaşılır, türe özgü içerik ayrılır. |
| Çok biçimlilik | `KnowledgeNode.GetDisplaySummary()` türev sınıflarda farklı davranır | UI her düğümü türüne göre `if` zinciri kurmadan sunabilir. |
| Arayüz | `IExplorationStrategy`, `IAiGuide`, `IKnowledgeRepository` | Servisler somut sağlayıcılardan ayrılır, test edilebilir. |
| Çok biçimlilik/Strategy | `CuriosityFirstStrategy`, `BalancedLearningStrategy` | Aynı rota üretim çağrısı farklı algoritmalarla çalışır. |
| Generic koleksiyonlar | `IReadOnlyList<KnowledgeNode>`, `List<PathStep>`, sözlük/indeks koleksiyonları | Harita, rotalar ve ilişkiler üzerinde tip güvenli çalışma sağlar. |
| İstisna yönetimi | EF/AI servis sınırlarında yakalanan hatalar, validation sonuçları | Program çökmeden kullanıcıya anlaşılır mesaj verir. |
| Katmanlı mimari | UI -> Application -> Domain; Infrastructure arayüzleri uygular | UI, veri erişimi ve dış API bağımlılıkları ayrılır. |

**Önemli:** Kalıtım yalnızca OOP puanı için yapay biçimde eklenmeyecek. Her düğüm tipi gerçek anlam taşımalı ve kendi davranışını göstermelidir. `KnowledgeNode` için EF Core TPH eşlemesi değerlendirilebilir; gerçek migration/test aşamasında doğrulanacaktır.

## Örnek servis kontratları

```csharp
public interface IExplorationStrategy
{
    string Name { get; }
    ExplorationPath BuildPath(
        IReadOnlyList<KnowledgeNode> candidates,
        ExplorationPreferences preferences);
}

public interface IAiGuide
{
    Task<AiAnswer> ExplainAsync(
        Guid nodeId, string userQuestion,
        CancellationToken cancellationToken = default);
}

public interface IKnowledgeRepository
{
    Task<KnowledgeNode?> GetWithSourcesAsync(
        Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<KnowledgeNode>> SearchAsync(
        KnowledgeSearchCriteria criteria,
        CancellationToken cancellationToken = default);
}
```

Bu kodlar tasarım örneğidir; nihai sınıf adları ve metot imzaları gerçek proje kurulurken tek kaynakta tutarlı hâle getirilecektir.

## AI sınırı

`AiGuideService`, seçilen düğümün açıklamasını ve ilişkili kaynak metaverisini bir bağlam paketi olarak hazırlar. Dış sağlayıcıya erişim `IAiTextGenerator` gibi bir arayüz üzerinden yapılır. Yanıt, “bilinenler / belirsizlikler / devam soruları” biçiminde istenir. API anahtarı repoya veya ikili dosyaya gömülmez. Gerçek sağlayıcı seçildiğinde API kullanımı ve olası maliyet kullanıcıya açıkça belirtilir.
