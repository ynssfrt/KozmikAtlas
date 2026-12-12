# 06 — Gereksinim / Tasarım / Test İzlenebilirliği (Başlangıç)

| Gereksinim | Tasarım karşılığı | Planlanan doğrulama |
|---|---|---|
| FR-01/02 | DashboardForm, QuestionDetailForm, KnowledgeNode | UI testi: dört alan, tür ve kaynak bilgisi görünür. |
| FR-03 | SearchService / search criteria | Test: başlık, açıklama ve filtre birleşimi. |
| FR-04 | AtlasMapForm + KnowledgeRelation + DiagramControl | Entegrasyon testi: düğüm seçimi ve komşu düğüm açma. |
| FR-05 | IExplorationStrategy + iki strateji | Birim testi: rota adım sayısı, yinelenen adım yok, filtre tercihi korunur. |
| FR-06 | NodeProgress + ProgressService | DB entegrasyon testi: durum ve timestamp kalıcılığı. |
| FR-07 | Bookmark / JournalEntry | DB entegrasyon testi: ekle/sil ve restart sonrası okuma. |
| FR-08/09 | KnowledgeManagementService + EF repository | CRUD entegrasyon testleri ve invalid input testleri. |
| FR-10 | IAiGuide + AI provider adapter | Başarılı yanıt, missing key, timeout ve rate-limit testleri. |
| FR-11 | HypothesisComparisonService / KnowledgeRelation | İki hipotezin kaynakları ve belirsizlikleri görüntülenir. |
| NFR-05 | Solution katman bağımlılıkları | Kod inceleme: WinForms projesinde DbContext/HttpClient doğrudan çağrısı yok. |
| NFR-06 | User settings + .gitignore | Git geçmişi ve publish klasörü gizli anahtar taraması. |
| NFR-07 | Publish/setup test senaryosu | İkinci/temiz Windows hesabında kurulum kabul listesi. |

Bu tablo ilk tasarımdır. Sınıf ve dosya adları gerçek uygulamaya dönüştükçe güncellenecektir.
