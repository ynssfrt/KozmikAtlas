# 04 — Veri Modeli Taslağı

## Ana varlıklar

| Varlık | Temel alanlar | İlişki / kural |
|---|---|---|
| `KnowledgeNode` (abstract) | Id, Title, Summary, Domain, Difficulty, CreatedAt, UpdatedAt | TPH ile tür ayrımı düşünülebilir. Başlık zorunlu, uzunluk sınırı tanımlanır. |
| `QuestionNode` | QuestionText, LearningObjective | `KnowledgeNode` türevi. |
| `ConceptNode` | Definition | `KnowledgeNode` türevi. |
| `HypothesisNode` | Claim, UncertaintyNote | `KnowledgeNode` türevi; kesinleşmiş gerçek gibi gösterilmez. |
| `EvidenceNode` | EvidenceDescription, EvidenceStrength | `KnowledgeNode` türevi; kaynak bağlantısı olmalı. |
| `KnowledgeRelation` | Id, SourceNodeId, TargetNodeId, RelationType, Label | Düğümler arası yönlü bağlantı; kendine bağlantı varsayılan olarak engellenir. |
| `Source` | Id, Title, AuthorOrOrganization, Publisher, Url, PublishedAt?, AccessedAt, ReliabilityNote | URL ve kaynak künyesi doğrulanır. |
| `EvidenceSource` | EvidenceNodeId, SourceId, Note | Kanıt-kaynak çoktan çoğa bağlantısı. |
| `ExplorationPath` | Id, Title, Description, Difficulty, Status, EstimatedMinutes | `PathStep` koleksiyonu. |
| `PathStep` | PathId, StepOrder, NodeId, IsOptional, Prompt | Aynı rotada `StepOrder` benzersiz olmalı. |
| `ExplorerProfile` | Id, DisplayName?, CreatedAt | Tek cihazdaki yerel keşif sahibi; giriş/kullanıcı hesabı sistemi MVP'de yok. |
| `NodeProgress` | Id, ProfileId, NodeId, Status, LastViewedAt?, CompletedAt? | Profil ve düğüm çifti benzersiz olmalı. |
| `Bookmark` | Id, ProfileId, NodeId, CreatedAt | Aynı düğüm iki kez yer imine eklenmemeli. |
| `JournalEntry` | Id, ProfileId, NodeId?, Title, Body, CreatedAt, UpdatedAt | Nota düğüm bağlanabilir ama zorunlu değildir. |

## Temel ilişkiler

- `KnowledgeNode` 1 — 0..* `KnowledgeRelation` kaynak düğümü; aynı zamanda 1 — 0..* hedef düğümü rolünde bulunabilir.
- `KnowledgeNode` 1 — 0..* `PathStep`; `ExplorationPath` 1 — 1..* `PathStep` (yayınlanan rota boş adım içeremez).
- `EvidenceNode` * — * `Source`, arada `EvidenceSource` ile.
- `ExplorerProfile` 1 — 0..* `NodeProgress`, `Bookmark`, `JournalEntry`.
- `KnowledgeNode` 1 — 0..* `NodeProgress`, `Bookmark`; `JournalEntry` ile opsiyonel ilişki.

## Veri bütünlüğü kuralları

1. Kaynak URL'si boş olmayan ve geçerli bir mutlak URI olmalı.
2. Rota adımları pozitif, sıralı ve benzersiz olmalı.
3. `Completed` durumuna geçişte tamamlanma zamanı yazılmalı; yeniden açıldığında kural net olmalı.
4. Bir düğüm silinecekse bağlantı/rota/not/yer imi davranışı açıkça belirlenmeli. MVP için UI'da önce ilişkileri gösterip onay almak; veri kaybı istemeden silmeyi önlemek önerilir.
5. İlk açılışta veritabanı migration/oluşturma ve başlangıç içerik yükleme tekrar çalıştırıldığında veri çoğaltmamalı.
6. Tüm tarih-saat alanları UTC saklanıp kullanıcıya yerel saatle gösterilmeli.

## Veritabanı seçimi

SQLite + EF Core başlangıç tercihi. Microsoft'un WinForms rehberi, WinForms arayüzünden EF Core aracılığıyla SQLite verisine erişim ve değişiklikleri kalıcılaştırma akışını örneklendiriyor: https://learn.microsoft.com/en-us/ef/core/get-started/winforms
