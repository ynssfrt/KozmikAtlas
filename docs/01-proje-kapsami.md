# 01 — Proje Kapsamı

## Ürün fikri

**Kozmik Atlas:** “Büyük sorulara kişisel bir keşif yolculuğu.” Kullanıcı yalnızca ansiklopedi maddesi okumaz; bir sorudan bağlantılı kavramlara, kanıtlara, alternatif açıklamalara ve takip sorularına ilerler. Uygulama merak uyandırır ama bilimsel olarak bilinenler, hipotezler ve açık sorular arasındaki farkı açıkça gösterir.

## Hedef deneyim

1. Kullanıcı bir başlangıç sorusu seçer: “Evrenin başlangıcından önce ne vardı?”, “Yaşam nasıl başladı?”, “Bilinç neden öznel bir deneyim gibi hissedilir?” gibi.
2. Soru; sade bir açıklama, neyi bildiğimiz / bilmediğimiz ayrımı ve kaynaklarla açılır.
3. Haritadaki ilişkili kavram, hipotez ve kanıtlara geçilebilir.
4. Kullanıcı keşif rotası oluşturur ya da hazır bir rotayı takip eder.
5. İlerleme, yer imleri ve kişisel notlar kaydedilir.
6. AI rehberi, seçili içerik ve kaynak bağlamına dayanarak takip soruları veya açıklama üretir.

## MVP — teslim kapsamı

- Dört içerik alanı: **Evren, Yaşam, Bilinç, İnsanlığın Geleceği**.
- 20–24 ana soru; toplam yaklaşık 40–60 soru/kavram/hipotez/kanıt düğümü. Bu rakamlar planlama hedefidir.
- Her içerik için en az bir güvenilir kaynak kaydı; kritik iddialarda birden fazla kaynak tercih edilir.
- Arama, alan/etiket/zorluk filtresi ve içerik ayrıntı ekranı.
- DevExpress tabanlı 2B bilgi haritası; düğüm seçme ve ilişkili düğüme geçme.
- En az iki rota üretim yaklaşımı: merak odaklı ve dengeli öğrenme. Tercih edilebilir strateji arayüz üzerinden seçilir.
- Rota adımları ve kişisel keşif ilerlemesi.
- Yer imleri ve içeriklere bağlı kişisel notlar.
- Hipotezleri, dayanaklarını ve belirsizliklerini yan yana görme.
- İçerik, kaynak, ilişki ve rota kayıtları için doğrulamalı CRUD yönetimi.
- Bir çalışan AI kullanım senaryosu: seçili içerik hakkında açıklama / takip soruları. Gerçek API/servis anahtarı kullanıcı yapılandırmasıyla sağlanır, repoya konulmaz.
- Basit ilerleme/keşif özeti ve raporu.
- İlk çalıştırmada veritabanı oluşturma/örnek veri yükleme; yayın paketi ve temiz ortam testi.

## Sonraki aşama — yalnızca MVP tamamlanırsa

- Zaman çizelgesi ve ölçek gezgini.
- İçerik paketlerinin dışa/içe aktarımı.
- Daha gelişmiş kişiselleştirme ve görsel efektler.
- Harita düzenleme/otomatik yerleşim iyileştirmeleri.

## Kapsam dışı

- 3B evren simülasyonu veya fizik motoru.
- Sosyal ağ, çok kullanıcılı çevrimiçi profil, takipçi/yorum sistemi.
- AI'ın bağımsız bilimsel gerçeklik kaynağı gibi gösterilmesi.
- İnternette sınırsız otomatik tarama ve kaynakların otomatik olarak doğrulanmış sayılması.
- Mobil uygulama ve web uygulaması.

## Kapsamı koruma kuralı

MVP'nin tüm uçtan uca senaryoları çalışmadan sonraki aşama özellikleri eklenmeyecek. Sunum etkisi üç güçlü deneyim üzerinden kurulacak: **soru → harita → keşif rotası**, **hipotez → kanıt/kaynak karşılaştırması**, **bağlamlı AI rehberi**.
