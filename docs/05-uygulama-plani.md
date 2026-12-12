# 05 — Uygulama, Risk ve Demo Planı

## Uygulama kilometre taşları

| Aşama | Çıktı | Bitiş ölçütü |
|---|---|---|
| M0 — kapsam ve tasarım | Bu başlangıç paketi, gereksinim kimlikleri, UML v0.1 | Gereksinimler ve sınıf/ER taslağı arasında tutarlılık sağlandı. |
| M1 — çözüm iskeleti | WinForms + DevExpress solution; katman projeleri; GitHub README | Temiz derleme ve ilk anlamlı commit. |
| M2 — domain/veri | Domain sınıfları, EF Core/SQLite, migration/seed | Yeniden açınca veri kalıcı; ilişkiler testli. |
| M3 — CRUD | Düğüm/kaynak/ilişki/rota yönetim ekranları | Ekle/listele/güncelle/sil; doğrulama ve hata mesajları testli. |
| M4 — keşif deneyimi | Dashboard, içerik sayfası, arama, harita | Soru -> ilişki -> başka düğüm akışı tamamlanıyor. |
| M5 — kişiselleştirme | Rota, ilerleme, yer imi, günlük/not | Uygulama yeniden başlatılınca kayıtlar korunuyor. |
| M6 — karşılaştırma ve AI | Hipotez/kanıt ekranı, bir çalışan AI sağlayıcısı | Kaynak bağlamıyla yanıt, hata/anahtar yok senaryosu testli. |
| M7 — kalite ve teslim | test, rapor, ekran görüntüleri, setup/publish | Temiz Windows ortamında ana demo çalışıyor. |

## Önerilen demo akışı (5–7 dakika)

1. Açılışta “Bir sorunun peşine düş” yaklaşımını göster; dört alandan birini seç.
2. Büyük bir soru aç; “bildiklerimiz / belirsizlikler” içeriğini ve kaynakları göster.
3. Bilgi haritasında soru -> kavram -> hipotez/kanıt bağlantılarını canlı gez.
4. Merak odaklı bir keşif rotası oluştur; ilk adımı tamamla.
5. Bir kavramı yer imine ekle ve kısa bir kişisel not kaydet.
6. İki hipotezi karşılaştır, ardından AI rehberinden kaynak bağlamlı bir takip sorusu iste.
7. Teknik bölümde OOP hiyerarşisi, strateji arayüzü, SQLite ilişkileri ve kurulum paketini kısaca göster.

## Risk kayıtları

| Risk | Etki | Azaltım |
|---|---|---|
| DevExpress deneme süresi/lisansı | Derleme veya teslimde uyarı/filigran | Deneme/lisans koşulunu ilk haftada doğrula; geliştirme ve teslim takvimini buna göre planla. |
| DevExpress ile hedef .NET uyumu | Paket/sürüm çakışması | Proje iskeletinde ilk iş küçük WinForms + DiagramControl spike'ı; NuGet sürümlerini sabitle. |
| AI API maliyeti/anahtar bulunmaması | AI senaryosu çalışmaz | Sağlayıcı ve maliyeti erken seç; anahtarı kullanıcı ayarından al; AI dışı temel akışları çalışır tut; demo için güvenli ve gerçek bir yapılandırma planla. |
| Kapsam büyümesi | Proje bitmez | 3 ana demo akışı dışında özellik eklemeden önce MVP kabul ölçütlerini bitir. |
| İçerik kalitesi ve kaynak doğruluğu | Bilimsel güven kaybı | İçerik kürasyonu, kaynak/erişim tarihi, iddia-belirsizlik ayrımı; AI çıktısının doğrulanmış gerçek olmadığı notu. |
| Kurulumun başka makinede başarısız olması | Sunum riski | Yayın paketini temiz Windows hesabında, internetsiz ve AI anahtarsız senaryoda test et; AI anahtarlı senaryoyu ayrıca test et. |
| Diyagram-kod tutarsızlığı | YTM/rapor güvenilirliği | Gereksinim ID'leri ve sınıf adlarını tek kaynakta tut; her milestone sonunda UML'yi güncelle. |

## YTM belgelendirmesi için öneri — resmî şart değil

YTM yönergesi elde edildiğinde doğrulanacak belge paketi: kapsam ve gereksinim belirtimi; use-case; sınıf; etkinlik; sequence; durum; bileşen; dağıtım diyagramları; ER modeli; mimari karar kayıtları (ADR); test stratejisi; gereksinim-test izlenebilirlik matrisi. Bu liste şu aşamada dersin resmî teslim listesi değildir.

## Kurulum ve dağıtım kabul listesi

- [x] Yayınlama yöntemi seçildi (`scripts/publish-release.ps1` ile self-contained `win-x64` yayın + ZIP arşivi; framework-dependent seçeneği de desteklenir).
- [x] SQLite dosyası Program Files altına değil, kullanıcıya ait yerel veri klasörüne (`%LocalAppData%\KozmikAtlas\atlas.db`) yerleştirildi.
- [x] İlk açılışta veritabanı oluşturma ve 52 düğümlü tohum yükleme işlemi idempotent biçimde çalışıyor.
- [x] API anahtarı kaynak kodda, Git geçmişinde veya yayın paketinde bulunmuyor (`scripts/verify-clean-env.ps1` ve GitHub CI taramasıyla doğrulandı).
- [x] Uygulama kapatılıp açıldığında kişisel kayıtlar (ilerleme, yer imi, günlük, tema) korunuyor (`SqliteIntegrationTests` ile doğrulandı).
- [x] AI bağlantısı/anahtarı olmadan tüm temel keşif akışları çalışıyor; AI ekranı durumu anlaşılır Türkçe mesajla gösteriyor.
- [x] İzole temiz ortam kurulum ve ilk açılış testi `scripts/verify-clean-env.ps1` ile çalıştırıldı (farklı makine/hesapta da aynı adımlarla doğrulanabilir).
- [ ] DevExpress 26.1.6 deneme/lisans (`DX1000`) ve dağıtım koşulları final teslim tarihine göre son kez gözden geçirilecek.
- [x] Kurulum yönergesi, kullanıcı kılavuzu ve 5–7 dakikalık demo senaryosu eklendi (`docs/08-kurulum-ve-kullanim-kilavuzu.md`).
