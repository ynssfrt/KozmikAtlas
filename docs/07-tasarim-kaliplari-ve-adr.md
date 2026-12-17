# 07 — Tasarım Kalıpları Katalogu ve Mimari Karar Kayıtları (ADR)

Bu belge, **Kozmik Atlas** projesinde **Yazılım Tasarım ve Mimarisi (YTM)** kapsamında bilinçli olarak uygulanan GoF (Gang of Four) ve mimari tasarım kalıplarını, çözdükleri gerçek problemleri, kod konumlarını, UML karşılıklarını ve doğrulama testlerini belgeler.

---

## 1. Uygulanan GoF ve Mimari Tasarım Kalıpları Özeti

| # | Kategori | Tasarım Kalıbı | Kod Karşılığı | Çözdüğü Somut Problem | Doğrulama Testi |
|---|---|---|---|---|---|
| 1 | **Creational** | **Factory Method / Simple Factory** | `IKnowledgeNodeFactory`, `KnowledgeNodeFactory` | 4 farklı `KnowledgeNode` alt türünün (`QuestionNode`, `ConceptNode`, `HypothesisNode`, `EvidenceNode`) doğrulamalı ve merkezi biçimde üretilmesi; `KnowledgeManagementService`'in somut kuruculara doğrudan bağımlılığının kaldırılması. | `DesignPatternsTests.FactoryPattern_Creates_All_Four_Concrete_Subtypes_And_Rejects_Invalid_Type` |
| 2 | **Creational** | **Builder** | `IExplorationPathBuilder`, `ExplorationPathBuilder` | Çok adımlı `ExplorationPath` + `PathStep` agregalarının stratejiler ve `PathEditorDialog` tarafından yinelenen adım olmadan, akıcı (fluent) ve doğrulamalı biçimde adım adım kurulması. | `BuilderAndPathEditorTests.ExplorationPathBuilder_Builds_Ordered_Published_Path_And_Enforces_Invariants` |
| 2 | **Structural** | **Adapter** | `IAiTextGenerator` ← `GeminiAiTextGenerator` | Google Gemini REST JSON API protokolünü (`x-goog-api-key`, `candidates/content/parts`) uygulamanın sağlayıcıdan bağımsız `AiPromptContext` / `AiGeneratorResult` arayüzüne uyarlar. | `AiGuideAndArchitectureTests.GeminiGenerator_Handles_Missing_ApiKey_Gracefully_Without_Throwing` |
| 3 | **Structural** | **Decorator** | `CachingAiTextGeneratorDecorator`, `LoggingAiTextGeneratorDecorator` | `GeminiAiTextGenerator` kodunu değiştirmeden (Open/Closed Principle) üstüne **bellek içi yanıt önbellekleme** (API kotası koruma) ve **süre/hata telemetri loglaması** katmanları ekler. | `DesignPatternsTests.DecoratorPattern_Caches_Successful_Responses_And_Logs_Telemetry` |
| 4 | **Structural** | **Facade** | `IAtlasFacade`, `AtlasFacade` | WinForms sunum katmanının (`MainForm`) 7–8 ayrı uygulama servisine doğrudan bağlanmasını engeller; tüm alt sistemlere tek birleşik ve tutarlı bir giriş noktası sunar. | `DesignPatternsTests.FacadePattern_Coordinates_Subsystems_And_Publishes_Domain_Events` |
| 5 | **Behavioral** | **Strategy** | `IExplorationStrategy` ← `CuriosityFirstStrategy`, `BalancedLearningStrategy` | Aynı keşif rotası üretim akışının çalışma zamanında farklı pedagojik sıralama algoritmalarıyla (`Merak Odaklı` vs `Dengeli Öğrenme`) çalışmasını sağlar. | `DomainAndOopTests.Strategies_Produce_Distinct_Ordered_Valid_Paths_Without_Duplicate_Steps` |
| 6 | **Behavioral** | **State** | `INodeProgressState` ← `NotStartedState`, `InProgressState`, `CompletedState` | `NodeProgress` yaşam döngüsündeki durum geçişlerini (`MarkInProgress`, `MarkCompleted`, `Reset`) ve `CompletedAt` kurallarını durum nesnelerine dağıtır. | `DesignPatternsTests.StatePattern_Transitions_Concrete_State_Objects_Accurately` |
| 7 | **Behavioral** | **Observer** | `IExplorationEventPublisher`, `ExplorationEventBus`, `IExplorationObserver` (`AuditLoggingObserver`, `MainForm`) | İlerleme, yer imi, CRUD ve AI olaylarını üretici servislerden ayırarak hem yerel denetim günlüğüne hem de UI durum çubuğuna gevşek bağlı olarak iletir. | `DesignPatternsTests.ObserverPattern_Notifies_Subscribers_Isolates_Faults_And_Supports_Unsubscribe` |
| 8 | **Behavioral** | **Template Method** | `AbstractAtlasReportExporter` ← `HtmlDiscoveryReportExporter`, `MarkdownDiscoveryReportExporter` | Keşif raporu dışa aktarma iskeletini (başlık → KPI → alan kırılımı → tamamlananlar → rotalar → alt bilgi) sabit tutup biçim detaylarını alt sınıflara devreder. | `TemplateMethodAndBackupTests.TemplateMethod_Exporters_Produce_Html_And_Markdown_Reports` |
| 9 | **Architectural** | **Repository + Layered Modular Monolith + DI** | `IKnowledgeRepository`, `IPersonalExplorationRepository`, `AddKozmikAtlasServices` | UI'ı EF Core/SQLite ve dış HTTP çağrılarından ayırır (NFR-05); birim ve entegrasyon testlerini kolaylaştırır. | `AiGuideAndArchitectureTests.Nfr05_WinForms_Views_And_Dialogs_Do_Not_Reference_DbContext_Or_HttpClient_Directly` |

---

## 2. Decorator + Adapter Zinciri (AI Alt Sistemi)

`KozmikAtlas.Infrastructure/DependencyInjection.cs` içinde kurulan çalışma zamanı zinciri:

```text
AiGuideService
  └── IAiTextGenerator
        └── CachingAiTextGeneratorDecorator      (GoF Decorator: 10 dk TTL önbellek; hataları önbelleklemez)
              └── LoggingAiTextGeneratorDecorator (GoF Decorator: ms cinsinden süre ve güvenli log)
                    └── GeminiAiTextGenerator     (GoF Adapter: Google Gemini v1beta HTTPS REST)
```

Bu yapı sayesinde:
- Yeni bir AI sağlayıcı eklendiğinde yalnızca `IAiTextGenerator` uygulayan yeni bir **Adapter** yazılır; önbellekleme, loglama ve `AiGuideService` değişmeden çalışır.
- Testlerde dış ağa çıkmadan sahte `IAiTextGenerator` enjekte edilebilir.

---

## 3. Mimari Karar Kayıtları (ADR)

### ADR-001: Katmanlı Modüler Monolit ve Bağımlılık Yönü
- **Durum:** Kabul edildi ve doğrulandı.
- **Bağlam:** Tek kullanıcılı bir Windows masaüstü uygulamasında mikroservis mimarisi gereksiz dağıtım/ağ karmaşıklığı yaratır; buna karşın tüm kodun WinForms formlarına yazılması bakım ve test edilebilirliği bozar.
- **Karar:** `Domain` ← `Application` ← `Infrastructure` ve `WinForms` katmanları ayrıldı. `WinForms` formları doğrudan `AtlasDbContext` veya `HttpClient` kullanamaz; bu kural otomatik mimari testiyle (`Nfr05_WinForms_Views_And_Dialogs_Do_Not_Reference_DbContext_Or_HttpClient_Directly`) korunur.

### ADR-002: EF Core 8 TPH (Table-Per-Hierarchy) ve Yerel SQLite
- **Durum:** Kabul edildi ve doğrulandı.
- **Bağlam:** `KnowledgeNode` hiyerarşisindeki 4 alt tür (`QuestionNode`, `ConceptNode`, `HypothesisNode`, `EvidenceNode`) sık sık karma listelerde (arama, 2B harita, rota adımları) birlikte sorgulanmaktadır.
- **Karar:** Çoklu tablo join maliyetini önlemek için `KnowledgeNodes` tablosunda `NodeType` ayrımcısıyla TPH eşlemesi seçildi; veritabanı kurulum klasörü yerine `%LocalAppData%\KozmikAtlas\atlas.db` yoluna yerleştirildi.

### ADR-003: Facade ve Observer ile Gevşek Bağlı Sunum Katmanı
- **Durum:** Kabul edildi ve doğrulandı.
- **Bağlam:** `MainForm` büyüdükçe 7+ servis bağımlılığı ve ekranlar arası durum bildirimi sıkı bağımlılık riski oluşturdu.
- **Karar:** `IAtlasFacade` ile sunum katmanı için tek tutarlı servis giriş noktası oluşturuldu; `ExplorationEventBus` (`Observer`) üzerinden `AuditLoggingObserver` ve `MainForm` olaylara abone edilerek hata izolasyonu sağlandı.

### ADR-004: State ve Factory Kalıplarıyla Domain Bütünlüğü
- **Durum:** Kabul edildi ve doğrulandı.
- **Bağlam:** Düğüm üretimi ve ilerleme durum geçişleri büyüdükçe servis katmanında dağınık `if/switch` blokları oluşma riski vardı.
- **Karar:** Düğüm oluşturma `IKnowledgeNodeFactory`'ye, ilerleme durum geçişleri `INodeProgressState` (`NotStartedState` / `InProgressState` / `CompletedState`) nesnelerine devredildi.

### ADR-005: API Anahtarı Güvenliği ve Çevrimdışı Dayanıklılık
- **Durum:** Kabul edildi ve doğrulandı.
- **Bağlam:** Google Gemini API anahtarı hassas bir kimlik bilgisidir; repo veya kurulum paketine sızmamalı, anahtar yokken de uygulama çökmemelidir.
- **Karar:** Anahtar yalnızca `%LocalAppData%\KozmikAtlas\Settings\settings.json` içinde tutulur, HTTP isteklerinde URL yerine `x-goog-api-key` başlığında gönderilir, `FileAppLogger` regex ile olası anahtar sızıntılarını `[REDACTED_KEY]` olarak maskeler.

---

## 4. Güncel UML Diyagram Listesi (`docs/UML/`)

1. `01-use-case.puml` — Kullanım Senaryosu Diyagramı
2. `02-domain-class-diagram.puml` — Domain Sınıf Diyagramı (Varlıklar + Factory, Strategy, State)
3. `03-activity-create-route.puml` — Strateji Tabanlı Keşif Rotası Üretimi Etkinlik Diyagramı
4. `04-sequence-ai-guide.puml` — Gemini AI Rehberi Sıralama Diyagramı (Decorator + Adapter + Observer)
5. `05-state-node-progress.puml` — `NodeProgress` Durum Makinesi Diyagramı (State Kalıbı)
6. `06-component-architecture.puml` — Katmanlı Bileşen Mimarisi Diyagramı
7. `07-deployment.puml` — Windows Dağıtım ve Yerel Veri Mimarisi Diyagramı
8. `08-er-diagram.puml` — SQLite İlişkisel Veri Modeli (ER Diyagramı)
9. `09-design-patterns.puml` — GoF Tasarım Kalıpları Özet Sınıf Diyagramı
