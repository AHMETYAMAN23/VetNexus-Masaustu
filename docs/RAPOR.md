# VetNexus: Veteriner Klinik Otomasyonu

Nesne Tabanlı Programlama, Dönem Projesi Raporu

| | |
|---|---|
| Ad soyad | **[DOLDURULACAK]** |
| Öğrenci numarası | **[DOLDURULACAK]** |
| Proje adı | VetNexus Veteriner Klinik Otomasyonu |
| Proje türü | Bireysel |
| Teslim tarihi | **[DOLDURULACAK]** |

## 1. Özet ve projenin amacı

VetNexus, hem kedi köpek hem de çiftlik hayvanı bakan karma bir veteriner kliniğinin günlük işlerini tek programda toplayan
bir Windows masaüstü uygulamasıdır. Müşteri ve hayvan kaydından randevuya, muayeneden stok düşümüne ve tahsilata kadar
bütün adımlar birbirine bağlıdır: bir tedavi kaydedildiğinde ilaç stoktan düşer, müşteriye borç yazılır ve hayvanın süt ile
et arınma süresi hesaplanır.

Projenin amacı, derste görülen nesne tabanlı programlama kavramlarını gerçek bir ihtiyacı karşılayan, veritabanına bağlı ve
katmanlı bir uygulamada bir araya getirmektir. Uygulama aynı adlı bir web demosunun masaüstü sürümüdür; kod C# Windows Forms
için yeniden yazılmıştır.

Başlıca sayılar: 31 menü sayfası, 69 veritabanı tablosu, 15 yazdırılabilir belge, 233 otomatik test.

## 2. Kullanılan teknolojiler

| Alan | Teknoloji | Neden |
|---|---|---|
| Geliştirme ortamı | Visual Studio, C# 12, .NET 8 Windows Forms | Föy gereği |
| Arayüz | DevExpress WinForms 26.1 | Föy gereği. `GridControl` listelerde, `AccordionControl` menüde, `SchedulerControl` randevu takviminde, `ChartControl` grafiklerde, `XtraReport` belgelerde kullanıldı |
| Veritabanı | SQL Server LocalDB | Ücretsiz, Visual Studio ile gelir |
| Veri erişimi | Entity Framework Core 8, Code First | Tablolar sınıflardan üretilir, şema değişiklikleri migration ile izlenir |
| Yapay zeka | Ollama (yerel model) ya da Google Gemini (bulut) | `HttpClient` ile çağrılır, sağlayıcı ayar dosyasından seçilir |
| Parola saklama | BCrypt | Parolanın kendisi veritabanında durmaz |
| Test | xUnit | İş kuralları gerçek SQL Server üzerinde denenir |
| Sürüm kontrolü | Git, GitHub | Her modül ayrı commit |

## 3. Veritabanı tasarımı

Veritabanı 69 tablodan oluşur. Şemada en önemli 24 tablo vardır; bazı ikincil bağlar okunurluk için çizilmemiştir. Kesikli
çizgi isteğe bağlı ilişkiyi gösterir.

![ER şeması](sema/er.png)

Öne çıkan kararlar:

- **Kalıtım tek tabloda tutulur.** Altı hayvan türü `RegisteredAnimal`, iki müşteri türü `Customer` tablosundadır; hangisi
  olduğunu bir ayırıcı sütun söyler. Böylece muayene, tedavi ve tahlil tek bir `AnimalId` ile bütün türlere bağlanır.
- **Bütün ilişkilerde yabancı anahtar vardır.** Varsayılan silme davranışı `Restrict`'tir: kullanılan bir kayıt silinemez.
- **Çoktan çoğa ilişki** ara tabloyla kurulur. Bir ödeme birden çok borcu, bir borç birden çok ödemeyle kapanabilir;
  `PaymentAllocation` hangi ödemenin hangi borcun ne kadarını kapattığını tutar.
- **Finans ve stok hareketleri silinmez.** Yanlış kayıt, ters hareketle iptal edilir.
- **Eşzamanlı değişiklik** `RowVersion` sütunuyla yakalanır; ikinci kullanıcı "Bu kayıt başka bir kullanıcı tarafından
  değiştirildi" uyarısını görür.

## 4. Sınıf yapısı ve mimari

Çözüm dört katman ve bir test projesinden oluşur. Her katman yalnız altındakini kullanır; arayüz projesi `DbContext` sınıfını
göremez, kullanmaya çalışan kod derlenmez. Aşağıda randevu modülünün katmanlardan geçişi görülüyor.

![Katmanlar](sema/katmanlar.png)

| Katman | Görev |
|---|---|
| `VetNexus.Entities` | Varlıklar ve enum'lar |
| `VetNexus.DataAccess` | `DbContext`, tablo eşlemeleri, `Repository<T>`, `UnitOfWork`, örnek veri |
| `VetNexus.Business` | İş kuralları, doğrulama, yetki, rapor içeriği, yapay zeka |
| `VetNexus.UI` | Formlar, sayfalar, rapor çizimi |
| `VetNexus.Tests` | Otomatik testler |

Varlıklardaki kalıtım:

![Sınıf şeması](sema/siniflar.png)

### OOP kavramları nerede kullanıldı

| Kavram | Projedeki yeri |
|---|---|
| Kapsülleme | `Session.CurrentUser` yalnız `Start` ve `End` ile değişir. `Result` nesnesi yalnız kendi `Ok` / `Fail` yöntemleriyle oluşur |
| Kalıtım | `BaseEntity` → `RegisteredAnimal` → `Animal` → `Cattle`, `Pet`, `Horse`… 40 servis `ServiceBase`'den, kayıt pencereleri `EditDialog`'dan türer |
| Çok biçimlilik | Hayvan türleri `Matches` ve `GivesMilk` yöntemlerini gerektiğinde kendine göre ezer. Koruyucu takvim, altı `ScheduleRule` alt sınıfını türünü sormadan çalıştırır |
| Soyut sınıf | `ServiceBase`, `ModulePage`, `EditDialog`, `ClinicReport`, `AiClientBase` |
| Arayüz | Her servisin bir arayüzü vardır. `IClock` ve `ICurrentUser` sayesinde testler saati ve kullanıcıyı belirler |
| Generic | `Repository<T>`, `Result<T>`, `Choice<T>` |
| Koleksiyon | Alan hataları `Dictionary` ile, rapor bölümleri `List` ile taşınır |
| İstisna yönetimi | `ServiceBase.Write` veritabanı hatalarını Türkçe mesaja çevirir. `GlobalExceptionHandler` beklenmeyen hatayı günlüğe yazar |

### Yapay zeka

Dört özellik vardır: randevuda şikayetten aciliyet önerisi, serbest muayene notunun alanlara dağıtılması, taburcu talimatı
taslağı ve klinik kayıtlarıyla soru yanıtlayan asistan. Ortak kurallar:

- Modele gitmeden önce kişi adı, telefon, kimlik numarası ve adres metinden çıkarılır.
- Modelin yazdığı hiçbir şey kendiliğinden kaydedilmez; kullanıcı düzenleyip onaylar.
- Taslakta nottakinden farklı bir sayı varsa uyarı çıkar.
- Asistan rakam üretmez. Model yalnız sorunun konusunu seçer, yanıtı uygulamanın servisleri veritabanından hazırlar.
- Hayati tehlike sözcüğü geçen bir şikayetin aciliyetini model düşüremez.
- Model kapalıysa dört özellik de kural tabanlı çalışır.

## 5. Ekran görüntüleri ile tanıtım

Ekranlardaki kişi ve işletmeler örnek veridir.

**Giriş.** Kullanıcı rolüne göre menüyü görür.

![Giriş](ekran/01-giris.png)

**Gösterge paneli.** Günün randevuları, geciken işler, stok ve laboratuvar uyarıları, alacakların yaşı.

![Gösterge paneli](ekran/02-gosterge-paneli.png)

**Hayvanlar.** Kırmızı satırlar arınma süresi dolmamış hayvanlardır. Sağda künye, geçmiş ve koruyucu takvim durur.

![Hayvanlar](ekran/03-hayvanlar.png)

**Randevular.** Haftalık takvim. Dolu ya da mesai dışı saat seçilirse en yakın boş saatler önerilir.

![Randevular](ekran/04-randevular.png)

**Doğrulama.** Hatalı alanlar işaretlenir, imleç ilk hataya gider, kayıt yapılmaz.

![Doğrulama](ekran/05-dogrulama.png)

**Yapay zeka taslağı.** Üstteki serbest not, alttaki alanlara dağıtıldı; ateş değeri de ayrı alana yazıldı.

![Yapay zeka taslağı](ekran/06-yapay-zeka-taslagi.png)

**Klinik asistanı.** Türkçe soru yazılır; yanıt klinik kayıtlarından gelir ve ilgili sayfa tek düğmeyle açılır.

![Klinik asistanı](ekran/07-klinik-asistani.png)

**Antibiyogram.** Etkene göre antibiyotik direnci. Az sayıda örnekte oran gösterilmez.

![Antibiyogram](ekran/08-antibiyogram.png)

**Saha planı.** İşletmeler önceliğe göre seçilir; şüpheli işletmeler en sona kalacak biçimde rota çıkarılır.

![Saha planı](ekran/09-saha-plani.png)

**Cari hesap.** Borç, tahsilat, vadesi geçen alacak ve hesap hareketleri.

![Cari hesap](ekran/10-cari-hesap.png)

**Raporlar.** Her belge önce önizlenir; PDF ya da Excel olarak kaydedilir veya yazdırılır.

![İşletme raporu](ekran/11-isletme-raporu.png)

## 6. Karşılaşılan zorluklar ve çözümler

| Zorluk | Çözüm |
|---|---|
| Altı hayvan türünün hem ortak hem kendine özgü alanları var | Soyut sınıftan türetme ve tek tabloda saklama. Tür farkı `if` zincirleriyle değil ezilen yöntemlerle çözülür |
| Bir tedavi aynı anda stok, borç ve arınma kaydı üretir | Hepsi tek veritabanı işleminde yazılır; biri başarısız olursa hiçbiri kalmaz |
| Stoktan hangi partinin düşeceği | Son kullanma tarihi en yakın olan önce düşer, tarihi geçmiş olan kullanılmaz |
| Yalnız alt kayıtlar değişince eşzamanlı düzenleme fark edilmiyordu | Üst kaydın damgası da yenilenir; test eklendi |
| Yapay zeka notta olmayan sayı yazabilir | Taslaktaki sayılar notla karşılaştırılır, fazlası uyarı olarak gösterilir |
| Geliştirme bilgisayarında Windows Akıllı Uygulama Denetimi imzasız programı engelledi | Güvenlik ayarı kapatılmadı. Ekranlar ayrı bir kapsayıcıda Wine ile açılıp denendi; ekran görüntüleri oradan alındı |
| DevExpress deneme süresi doldu | Uygulama çalışır, ancak belgelerin altında deneme yazısı çıkar |
| Parola ve anahtarların repoya girmemesi | `appsettings.json` repoya alınmaz; yerine değerleri boş bir örnek dosya bulunur |

## 7. Sonuç

Klinik işlerinin kayıttan tahsilata bütün halkaları çalışır durumdadır ve 233 otomatik testle denetlenir. Katmanlı yapı en
çok sonradan eklenen özelliklerde işe yaradı: randevuya aciliyet önerisi eklenirken veritabanına ve öteki modüllere
dokunulmadı.

Bilinen sınırlar: SMS ve WhatsApp gönderimi simülasyondur. Harita yerine tablo kullanılır. Laboratuvar sonucu fotoğraftan
okunmaz, CSV dosyasından ya da elle girilir.

### Yapay zeka araçlarının kullanımı

Bu proje geliştirilirken Claude Code (Anthropic) kullanıldı. Kodun, testlerin ve belgelerin büyük bölümü bu araçla yazıldı;
commit mesajlarında ortak yazar olarak görünür. Uygulamanın içindeki yapay zeka özellikleri ise Ollama ve Gemini'yi çağırır.

**[DOLDURULACAK: kendi katkılarınızı ve aracı nasıl kullandığınızı bir iki cümleyle yazın.]**

### Repo bağlantısı

https://github.com/AHMETYAMAN23/VetNexus-Masaustu

### Kaynaklar

- Microsoft, Entity Framework Core belgeleri: https://learn.microsoft.com/ef/core
- Microsoft, Windows Forms belgeleri: https://learn.microsoft.com/dotnet/desktop/winforms
- DevExpress WinForms belgeleri: https://docs.devexpress.com/WindowsForms
- Ollama: https://ollama.com
- VetNexus web demosu: https://github.com/AHMETYAMAN23/VetNexusweb
