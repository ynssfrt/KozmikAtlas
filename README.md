# Kozmik Atlas — Başlangıç Paketi

**Sürüm:** 0.1 (kapsam ve tasarım taslağı)  
**Tarih:** 18 Ekim 2026  
**Tür:** Bireysel Windows masaüstü uygulaması

Kozmik Atlas, kullanıcıyı evren, yaşam, bilinç ve insanlığın geleceği hakkındaki büyük sorular boyunca yönlendiren kişisel bir keşif rehberidir. Etkileşimli bilgi haritası, rehber deneyimini destekler; ürünün merkezinde soru keşfetme, kaynakları anlama ve kişinin kendi keşif izini oluşturması vardır.

## Bu pakette ne var?

- `Kozmik_Atlas_Proje_Tanimlama_ve_Tasarim_Baslangic_Paketi.docx`: proje tanımı, kapsam, gereksinimler, mimari, OOP yaklaşımı, veri modeli, teslim/kurulum planı.
- `docs/01-proje-kapsami.md`: MVP ve sonraki aşama sınırları.
- `docs/02-gereksinimler.md`: işlevsel/işlevsel olmayan gereksinimler ve kabul ölçütleri.
- `docs/03-mimari-ve-oop.md`: katmanlar, sınıf sorumlulukları ve OOP'nin somut karşılıkları.
- `docs/04-veri-modeli.md`: ana varlıklar, ilişkiler ve SQLite taslağı.
- `docs/05-uygulama-plani.md`: kilometre taşları, riskler ve demo senaryosu.
- `docs/UML/*.puml`: düzenlenebilir PlantUML UML/ER kaynakları.

## Ön kararlar

- **Arayüz:** C# + Windows Forms + DevExpress (NTP föyü zorunluluğu).
- **Veri erişimi:** EF Core + SQLite (Access hariç veritabanı zorunluluğunu karşılayan, yerel kurulum için pratik aday).
- **Mimari:** UI / Application / Domain / Infrastructure katmanları olan modüler monolit.
- **Harita:** ilk aşamada 2B etkileşimli ilişki haritası; 3B evren simülasyonu kapsam dışı.
- **Yapay zekâ:** kaynağı belli içerik bağlamıyla çalışan, sağlayıcıdan bağımsız bir uygulama servisi; gerçek sağlayıcı ve anahtar yapılandırması kodlama öncesi seçilecek.
- **Dağıtım:** yayımlanmış uygulama ve kurulum yönergesi; ilk açılışta veritabanı hazırlama; temiz Windows ortamında test.

## Önemli sınır

NTP föyü resmî gereksinim kaynağıdır. YTM için resmî proje yönergesi bu paketi oluştururken bulunmadığından, YTM dokümantasyon listesi **öneri** olarak işaretlenmiştir. YTM föyü edinildiğinde izlenebilirlik matrisi güncellenecektir.

## Diyagram kaynaklarını görüntüleme

PlantUML dosyaları `.puml` uzantılıdır. Bir PlantUML görüntüleyici veya editör eklentisiyle PNG/SVG olarak dışa aktarılabilir. Diyagramlar kod geliştikçe gerçek sınıflar ve akışlarla eşleştirilmelidir.

## Resmî teknik kaynaklar

- Microsoft, EF Core ile WinForms + SQLite: https://learn.microsoft.com/en-us/ef/core/get-started/winforms
- Microsoft, .NET sürüm yaşam döngüsü: https://learn.microsoft.com/en-us/lifecycle/products/microsoft-net-and-net-core
- DevExpress, WinForms DiagramControl: https://docs.devexpress.com/WindowsForms/DevExpress.XtraDiagram.DiagramControl
- DevExpress, lisans anahtarı ve deneme lisansı: https://docs.devexpress.com/GeneralInformation/405494/trial-register/set-up-your-dev-express-license-key

Bu kaynaklar teknik başlangıç referanslarıdır; proje oluşturulurken Visual Studio, DevExpress, hedef .NET ve EF Core sürümlerinin birbiriyle uyumluluğu yeniden kontrol edilmelidir.
