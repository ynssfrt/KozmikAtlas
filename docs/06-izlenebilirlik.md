# 06 — Gereksinim / Tasarım / Test İzlenebilirliği (Güncel MVP)

| Gereksinim | Gerçekleştirilen Kod Karşılığı | Doğrulama / Test Karşılığı |
|---|---|---|
| FR-01 | `DashboardView`, `ExplorationService.GetDomainOverviewsAsync` | `SqliteIntegrationTests.Seeding_Is_Idempotent_And_Populates_All_Four_Domains` |
| FR-02 | `NodeDetailView`, `KnowledgeNode` alt türleri (`GetDisplaySummary`, `GetEpistemicBanner`) | `DomainAndOopTests.KnowledgeNode_Subtypes_Exhibit_Polymorphic_DisplaySummary_And_EpistemicStatus` |
| FR-03 | `SearchExplorerView`, `ExplorationService.SearchNodesAsync`, `EfKnowledgeRepository.SearchAsync` | `SqliteIntegrationTests.Search_And_Filters_Return_Accurate_Results` |
| FR-04 | `AtlasMapView` (`DiagramControl`: 1-adım vurgulama, ısı haritası, PNG/SVG dışa aktarma), `KnowledgeMapAnalyzer`, `ExplorationService.GetKnowledgeMapAsync` | `KnowledgeMapAnalyzerTests` (1-adım komşuluk, ısı haritası istatistikleri, en kısa yol) |
| FR-05 | `RoutesView`, `PathEditorDialog`, `IExplorationPathBuilder`, `IExplorationStrategy` (`CuriosityFirst`, `BalancedLearning`) | `DomainAndOopTests` & `BuilderAndPathEditorTests` (stratejiler, özel rota oluşturma/sıralama/yayınlama/arşivleme) |
| FR-06 | `NodeProgress`, `ProgressService.SetNodeProgressAsync`, `NodeDetailView`, `RoutesView` | `DomainAndOopTests.NodeProgress_Follows_StateMachine_Transitions` & `SqliteIntegrationTests.Progress_Bookmarks_And_Journal_Persist_Across_Service_Reloads` |
| FR-07 | `Bookmark`, `JournalEntry`, `PersonalTraceView`, `NodeDetailView` | `SqliteIntegrationTests.Progress_Bookmarks_And_Journal_Persist_Across_Service_Reloads` |
| FR-08 | `ContentManagementView`, `NodeEditorDialog`, `RelationEditorDialog`, `KnowledgeManagementService` | `SqliteIntegrationTests.Crud_Validation_And_Source_Evidence_Linking_Work_EndToEnd` & `DomainAndOopTests.Encapsulation_Rejects_Invalid_Title_Summary_Url_SelfLink_And_EmptyPathPublish` |
| FR-09 | `Source`, `EvidenceSource`, `SourceEditorDialog`, `ContentManagementView` | `SqliteIntegrationTests.Crud_Validation_And_Source_Evidence_Linking_Work_EndToEnd` |
| FR-10 | `AiGuideView` (çok turlu sohbet), `AiSettingsDialog`, `AiGuideService`, `GeminiAiTextGenerator` | `AiGuideAndArchitectureTests` & `AiMultiTurnAndSynthesisTests` (çok turlu geçmiş, önbellek ayrımı, anahtarsız mod) |
| FR-11 | `HypothesisCompareView` (kartlar + `✦ Gemini ile Sentezle`), `ExplorationService.CompareHypothesesAsync`, `AiGuideService.SynthesizeHypothesesAsync` | `SqliteIntegrationTests` & `AiMultiTurnAndSynthesisTests` |
| FR-12 | `ReportSummaryView`, `ReportService.GetDiscoveryReportAsync` | `SqliteIntegrationTests.Progress_Bookmarks_And_Journal_Persist_Across_Service_Reloads` |
| FR-13 | `AiGuideView` (doğrulanabilir kaynak tablosu + epistemik uyarı şeridi) | `AiGuideAndArchitectureTests.AiGuideService_Returns_Grounded_Answer_With_Sources_And_Disclaimer` |
| FR-14 | `TimelineAndScaleView`, `CosmicTimelineAndScaleService`, `ContentPackageService` (JSON), `ReportExportService` (HTML) | `NextStageFeaturesTests` (Zaman/Ölçek, JSON paket içe/dışa aktarma, HTML rapor) |
| NFR-01 | `KnowledgeEpistemicStatus`, renk kodlu rozetler ve `GetEpistemicBanner()` | `DomainAndOopTests` |
| NFR-02 | `%LocalAppData%\KozmikAtlas\atlas.db` (EF Core + SQLite) | `SqliteIntegrationTests` (yeni `ServiceProvider` ile yeniden açılış doğrulaması) |
| NFR-03 | `DomainValidationException` ve Türkçe hata mesajları | `DomainAndOopTests` & `SqliteIntegrationTests` |
| NFR-04 | `OperationResult`, `Program.ThreadException`, `GeminiAiTextGenerator` hata eşleme, `FileAppLogger` | `AiGuideAndArchitectureTests` (hata/anahtar yok senaryoları + anahtar maskeleme) |
| NFR-05 | Katmanlı çözüm; `IAtlasFacade`; UI projesi `DbContext`/`HttpClient` kullanmaz | `AiGuideAndArchitectureTests.Nfr05_WinForms_Views_And_Dialogs_Do_Not_Reference_DbContext_Or_HttpClient_Directly` |
| NFR-06 | `JsonUserSettingsStore`, `FileAppLogger`, `.gitignore`, `.github/workflows/ci.yml` | `scripts/verify-clean-env.ps1` (Git + publish gizli anahtar taraması) & `AiGuideAndArchitectureTests` |
| NFR-07 | `scripts/publish-release.ps1` (`win-x64` self-contained) & `docs/08-kurulum-ve-kullanim-kilavuzu.md` | `scripts/verify-clean-env.ps1` (izole `LOCALAPPDATA` ile ilk açılış DB + log doğrulaması) |
| NFR-08 | `AiGuideView` (`CancellationTokenSource` iptal, yeniden deneme, bekleme durumu) & `CachingAiTextGeneratorDecorator` | `DesignPatternsTests.DecoratorPattern_Caches_Successful_Responses_And_Logs_Telemetry` |
| NFR-09 | `LocalDataPaths` (`%LocalAppData%\KozmikAtlas\atlas.db`, `Settings`, `Logs`) | `scripts/verify-clean-env.ps1` (izole kullanıcı dizini doğrulaması) |
| YTM-DP | 9 GoF Tasarım Kalıbı: Factory, Builder, Strategy, State, Adapter, Decorator, Facade, Observer, Template Method (`docs/07-tasarim-kaliplari-ve-adr.md`, `docs/UML/09-design-patterns.puml`) | `DesignPatternsTests`, `TemplateMethodAndBackupTests`, `BuilderAndPathEditorTests` |
