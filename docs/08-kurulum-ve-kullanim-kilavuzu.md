# 08 — Kurulum, Kullanım Kılavuzu ve Demo Akışı

## 1. Sistem Gereksinimleri

- **İşletim Sistemi:** Windows 10 veya Windows 11 (64-bit / `win-x64`)
- **Çalışma Zamanı:**
  - *Self-contained* (`KozmikAtlas-win-x64-sc`) paketi `.NET 8 Windows Desktop Runtime` bileşenlerini içinde taşır; hedef bilgisayarda Visual Studio veya ayrı `.NET` kurulumu gerekmez.
  - Kaynaktan derleme için Visual Studio 2026, `.NET 8 SDK` ve yerel `DevExpress 26.1.6` paketleri gerekir.
- **İnternet Bağlantısı:** Temel keşif, 2B harita, rota, yer imi, günlük, hipotez karşılaştırma ve CRUD özellikleri **tamamen çevrimdışı** çalışır. Yalnızca **Google Gemini AI Rehberi** internet bağlantısı ve kullanıcının kendi Gemini API anahtarını gerektirir.

---

## 2. Yayın Paketiyle Kurulum (Visual Studio Olmadan)

1. `KozmikAtlas-win-x64-sc.zip` arşivini kullanıcı yazma izni olan bir klasöre çıkarın (ör. `C:\Apps\KozmikAtlas` veya Masaüstü).
2. `KozmikAtlas.WinForms.exe` dosyasına çift tıklayın.
3. İlk açılışta uygulama otomatik olarak yerel kullanıcı veri klasörünüzde veritabanını oluşturur ve başlangıç içeriğini (52 bilgi düğümü, 16 kaynak, 60+ ilişki, 4 hazır rota) yükler:
   - **Veritabanı:** `%LocalAppData%\KozmikAtlas\atlas.db`
   - **Ayarlar (Tema + Gemini API):** `%LocalAppData%\KozmikAtlas\Settings\settings.json`
   - **Teşhis Günlükleri:** `%LocalAppData%\KozmikAtlas\Logs\app-YYYYMMDD.log`
   - *(İsteğe bağlı — temiz ortam / taşınabilir test için `KOZMIK_ATLAS_DATA_DIR` ortam değişkeniyle özel bir veri klasörü belirtilebilir.)*

> **DevExpress Lisans Notu:** Proje geliştirme ortamında DevExpress 26.1.6 bileşenleriyle derlenmiştir. Teslim ve dağıtım öncesi DevExpress lisans/deneme süresi koşulları (`DX1000`) kontrol edilmelidir.

---

## 3. Yayın Paketi Oluşturma (Geliştirici İçin)

Proje kök klasöründe PowerShell ile:

```powershell
# Self-contained win-x64 yayın klasörü ve ZIP arşivi üretir (önce 19 testi çalıştırır)
powershell -ExecutionPolicy Bypass -File .\scripts\publish-release.ps1 -CreateZip
```

Çıktılar `.gitignore` kapsamındaki `publish\` klasöründe oluşur; Git reposuna ikili dosya veya kullanıcı veritabanı eklenmez.

---

## 4. Google Gemini API Anahtarı Yapılandırması (İsteğe Bağlı)

1. Uygulamanın sağ üst köşesindeki **⚙ Gemini Ayarları** butonuna tıklayın.
2. Google AI Studio'dan aldığınız kendi Gemini API anahtarınızı girin ve modeli seçin (varsayılan `gemini-2.5-flash`).
3. **⚡ Bağlantıyı Test Et** butonuyla bağlantıyı ve yanıt süresini canlı doğrulayın.
4. **Kaydet**'e basın. Anahtar yalnızca `%LocalAppData%\KozmikAtlas\Settings\settings.json` dosyasına yazılır; kaynak koda, Git commit'lerine veya yayın paketine asla gömülmez.
5. Google Gemini API kullanımı hesabınızın ücretsiz/ücretli kota koşullarına tabidir.

---

## 5. Sunum / Demo Akışı (5–7 Dakika)

1. **Açılış & Keşif (FR-01/02):** Üst çubuktan **☾ Koyu Tema** geçişini gösterin; *Evren* alanından *"Evrenin başlangıcından önce ne vardı?"* sorusunu açıp **"Neyi Biliyoruz?" / "Neyi Henüz Bilmiyoruz?"** ayrımını ve doğrulanabilir kaynakları gösterin.
2. **Soru → 2B Harita → Rota (FR-04/05):** Düğüm ayrıntısından **◎ 2B Haritada Göster**'e basın (`DevExpress DiagramControl`); komşu düğüme çift tıklayın, ardından **Rota Üret** ile `Merak Odaklı` ve `Dengeli Öğrenme` stratejilerinin farkını gösterip taslağı kaydedin.
3. **Kişisel Keşif İzi & Rapor (FR-06/07/12):** Bir adımı **✓ Tamamlandı** yapın, yer imi ve kısa bir kişisel not ekleyin; **Keşif Özeti ve Rapor** ekranında `DevExpress ChartControl` grafiğini gösterin.
4. **Hipotez → Kanıt → Kaynak Karşılaştırması (FR-11):** **Hipotez Karşılaştırma** ekranında tek tıkla **Karanlık Madde vs MOND** veya **GNWT vs IIT** çiftini açıp iddialar, belirsizlik notları ve destekleyen/sorgulayan kanıtları yan yana gösterin.
5. **Bağlamlı Gemini AI Rehberi (FR-10/13):** Seçili düğümden **✦ AI Rehberine Sor** ile açıklama/takip sorusu alın (anahtarsız durumda çökmeden bilgi verdiğini, anahtarlı durumda kaynak bağlantıları ve epistemik uyarıyla yanıt verdiğini gösterin).
6. **Mimari ve YTM Özeti:** `docs/07-tasarim-kaliplari-ve-adr.md` ve `docs/UML/09-design-patterns.puml` üzerinden 7 GoF kalıbını (`Factory`, `Strategy`, `State`, `Adapter`, `Decorator`, `Facade`, `Observer`), `19 / 19` testi ve temiz ortam yayın paketini özetleyin.
