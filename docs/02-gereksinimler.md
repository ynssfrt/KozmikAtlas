# 02 — Gereksinimler ve Kabul Ölçütleri

Öncelik: **Z** = zorunlu MVP, **Ö** = önerilen MVP, **S** = sonraki aşama.

## İşlevsel gereksinimler

| ID | Öncelik | Gereksinim | Kabul ölçütü |
|---|---|---|---|
| FR-01 | Z | Keşif ana ekranı ve dört alanı gösterme | Kullanıcı alan seçip o alandaki başlangıç sorularını açabilir. |
| FR-02 | Z | Bilgi düğümü ayrıntısı gösterme | Başlık, açıklama, içerik türü, belirsizlik durumu ve kaynaklar görünür. |
| FR-03 | Z | Arama ve filtreleme | Başlık/açıklama araması ve alan/tür/zorluk filtreleri sonuç verir. |
| FR-04 | Z | Etkileşimli haritada gezinme | Düğüm seçilir; ilişkiler görünür; ilişkili düğümün ayrıntısına geçilir. |
| FR-05 | Z | Keşif rotası açma/oluşturma | Kullanıcı hazır rota seçebilir; stratejiyle bir rota taslağı üretebilir. |
| FR-06 | Z | İlerleme kaydetme | Bir düğümün durumu başlatılmadı/sürüyor/tamamlandı olarak kaydedilir. |
| FR-07 | Z | Yer imi ve kişisel not | Kaydedilen öğe/not uygulama kapatılıp açıldıktan sonra kalır. |
| FR-08 | Z | İçerik CRUD | Yetkili içerik ekranından düğüm eklenir, listelenir, güncellenir ve silinir; ilişkili veri kuralları korunur. |
| FR-09 | Z | Kaynak CRUD ve ilişkilendirme | Kaynak künyesi, URL ve erişim tarihi yönetilir; kanıt düğümlerine bağlanabilir. |
| FR-10 | Z | AI rehberi | Seçili düğüm bağlamında açıklama/takip sorusu üretilir; hata halinde kullanıcıya anlaşılır mesaj gösterilir. |
| FR-11 | Z | Hipotez/kanıt karşılaştırma | En az iki hipotez ve her biriyle ilgili kanıt/kaynak aynı görünümde karşılaştırılır. |
| FR-12 | Ö | Keşif özeti | Tamamlanan düğümler, izlenen rotalar ve yer imleri özetlenir. |
| FR-13 | Ö | Kaynaklı cevap görünümü | AI yanıtında kullanıldığı söylenen kaynaklar arayüzde doğrulanabilir bağlantılar olarak sunulur; modelin kaynak iddiası bağımsız doğrulama yerine geçmez. |
| FR-14 | S | Zaman çizelgesi / ölçek gezgini | MVP sonrası ayrı kapsam kararıyla geliştirilir. |

## İşlevsel olmayan gereksinimler

| ID | Gereksinim | Kabul ölçütü |
|---|---|---|
| NFR-01 | Bilimsel dürüstlük | Bilinen olgular, hipotezler ve açık sorular UI'da ayırt edilir. |
| NFR-02 | Veri kalıcılığı | Not, yer imi ve ilerleme yeniden başlatma sonrası korunur. |
| NFR-03 | Veri doğrulama | Boş başlık, hatalı URL, yinelenen rota adımı gibi geçersiz girdiler kaydedilmez; Türkçe açıklama gösterilir. |
| NFR-04 | Hata yönetimi | Veritabanı ve AI servis hataları yakalanır; kullanıcıya anlamlı mesaj verilir; gizli anahtar/log içeriği açığa çıkmaz. |
| NFR-05 | Katman ayrımı | Formlar doğrudan EF Core sorguları veya AI HTTP çağrıları yapmaz; Application/Infrastructure servisleri üzerinden ilerler. |
| NFR-06 | Anahtar güvenliği | API anahtarı kaynak kod, commit, ekran görüntüsü ve dağıtım paketine gömülmez; yerel kullanıcı yapılandırmasından okunur. |
| NFR-07 | Kurulum | Yayın paketi, geliştirici aracı açılmadan açılıp ana senaryoyu çalıştırabilir; ilk çalıştırmada DB hazırlanır. |
| NFR-08 | Performans algısı | Uzun süren AI isteğinde ilerleme/bekleme durumu ve iptal/yeniden deneme yolu sunulur. |
| NFR-09 | Yerel veri gizliliği | Notlar ve ilerleme varsayılan olarak kullanıcının yerel veri klasöründe tutulur. |

## Temel kabul senaryoları

1. **Yeni kurulum:** Kurulumdan sonra uygulama açılır, SQLite veritabanı oluşur ve içerik paketi yüklenir.
2. **Keşif:** Kullanıcı “Evren” alanından bir soru açar, haritadaki kavrama tıklar ve kaynağı görüntüler.
3. **Kişisel kayıt:** Bir düğüm yer imine alınır, not yazılır, uygulama kapatılıp yeniden açılır; kayıtlar korunur.
4. **CRUD:** İçerik yöneticisi geçerli bir soru ekler, düzenler ve siler; geçersiz başlıkta kullanıcıya anlaşılır uyarı gösterilir.
5. **AI:** Anahtar yapılandırılmışken seçili konu hakkında açıklama alınır; anahtar yoksa/bağlantı başarısızsa uygulama çökmez ve durum açıklanır.
6. **Karşılaştırma:** İki hipotez; iddiaları, belirsizlikleri, dayanak kanıtları ve kaynaklarıyla karşılaştırılır.
7. **Teslim ortamı:** Uygulama temiz bir Windows hesabında veya test makinesinde çalıştırılır; Visual Studio açmak gerekmez.
