# VetNexus Masaüstü

Karma veteriner kliniği otomasyonu: büyükbaş, küçükbaş, kanatlı, at, evcil ve egzotik hayvanlar için kayıt, klinik,
saha, depo ve finans işlemleri. C# ve Windows Forms ile yazılmış, Nesne Tabanlı Programlama dersi dönem projesidir.

![Gösterge paneli](../docs/ekran/02-gosterge-paneli.png)

## Özellikler

- **Kayıtlar:** müşteri, işletme, hayvan; tek tek ya da seri küpe ile ekleme, nakil ve kayıttan çıkarma
- **Klinik:** randevu takvimi, muayene, tedavi, süt/et arınma süresi, operasyon, imzalı onam, yatış, taburcu talimatı
- **Koruyucu hekimlik:** aşı ve parazit takvimi, sürüye toplu uygulama ve geri alma
- **Üreme:** tohumlama, gebelik, kuruya ayırma, senkronizasyon protokolü, süt verimi
- **Laboratuvar:** numune, cihaz CSV aktarımı, referans aralığı, antibiyogram ve direnç tablosu
- **Saha:** önceliğe ve biyogüvenliğe göre günlük rota, Elazığ haritasında bölgesel risk
- **Finans ve depo:** borç, tahsilat, çek/senet, kasa, son kullanma tarihine göre stok düşümü, sperma ve azot tankı
- **Yapay zeka:** randevuda aciliyet önerisi, muayene notunu alanlara dağıtma, taburcu talimatı, klinik asistanı
- **Raporlar:** 15 belge; önizleme, PDF, Excel ve yazıcı

## Teknolojiler

.NET 8, Windows Forms, DevExpress WinForms 26.1 (Grid, Scheduler, Charts, Map, Reporting), Entity Framework Core 8,
SQL Server LocalDB, BCrypt, xUnit. Yapay zeka: Ollama (yerel) ya da Google Gemini (bulut).

## Gerekenler

- Windows 10/11 (64 bit)
- Visual Studio 2022 (17.8+) ya da 2026, ".NET masaüstü geliştirme" iş yüküyle. .NET 8 SDK ve SQL Server LocalDB bununla gelir.
- İlk derlemede internet: DevExpress ve diğer paketler nuget.org'dan iner. Lisans kayıtlı değilse deneme uyarısı görünür.
- İsteğe bağlı: [Ollama](https://ollama.com) ve bir model. Yapay zeka kapalıysa aynı özellikler kural tabanlı çalışır.

## Kurulum

1. Depoyu klonlayın.
2. `VetNexus.UI/appsettings.example.json` dosyasını aynı klasörde `appsettings.json` adıyla kopyalayıp doldurun.
   Bu dosya repoya girmez.

   | Anahtar | Değer |
   |---|---|
   | `ConnectionStrings:VetNexus` | SQL Server bağlantı dizesi. LocalDB sunucu adı: `(localdb)\MSSQLLocalDB` |
   | `Ai:Provider` | `Ollama`, `Gemini` ya da `None` |
   | `Ai:OllamaModel` | `ollama list` çıktısındaki model adı |
   | `Ai:GeminiModel`, `Ai:GeminiApiKey` | Yalnız Gemini seçilirse |
   | `Seed:AdminPassword`, `Seed:DemoPassword` | İlk kurulumda verilecek parolalar |

3. `VetNexus.sln` dosyasını açın, `VetNexus.UI` projesini başlangıç projesi yapıp F5'e basın.

Veritabanı ilk açılışta kendiliğinden kurulur ve örnek veri yüklenir; ayrıca `dotnet ef database update` gerekmez.
Örnek veriyi baştan kurmak için veritabanını silip uygulamayı açmak yeterlidir.

## Kurulum dosyası (setup.exe)

Programı başka bir bilgisayara kurmak için tek dosyalık kurulum üretilir. Kurulum .NET 8'i programla birlikte getirir,
SQL Server LocalDB yoksa onu da kurar ve kendi `appsettings.json` dosyasını koyar (yapay zeka kapalı, demo parolaları
`Admin123` / `Demo123`).

1. Inno Setup 6'yı kurun: `winget install JRSoftware.InnoSetup`
2. `SqlLocalDB.msi` dosyasını `kurulum/` klasörüne koyun. Microsoft'un SQL Server Express kurulum aracı indirir:
   `SQL2022-SSEI-Expr.exe /ACTION=Download /MEDIATYPE=LocalDB /QUIET /MEDIAPATH=<klasör>`
3. `kurulum/derle.ps1` betiğini çalıştırın. Çıktı: `kurulum/cikti/VetNexus-Kurulum-1.0.0.exe`

Windows Akıllı Uygulama Denetimi açık olan bilgisayarlar imzasız programları engeller; kurulum orada çalışmaz.
Adım adım kurulum ekranları: [RAPOR.md, bölüm 5](../docs/RAPOR.md).

## Giriş

| Kullanıcı | Rol | Parola |
|---|---|---|
| `admin`, `yonetici` | Yönetici | `admin` için `Seed:AdminPassword`, ötekiler için `Seed:DemoPassword` |
| `dr.ayse`, `dr.mehmet` | Veteriner | `Seed:DemoPassword` |
| `sekreter` | Sekreter | `Seed:DemoPassword` |
| `uretici` | Üretici (yalnız kendi çiftliği, salt okunur; randevu talebi) | `Seed:DemoPassword` |

## Mimari

```
VetNexus.UI          formlar ve sayfalar
VetNexus.Business    iş kuralları, doğrulama, yetki, raporların içeriği, yapay zeka
VetNexus.DataAccess  DbContext, migration, Repository, UnitOfWork, örnek veri
VetNexus.Entities    varlıklar ve enum'lar
VetNexus.Tests       otomatik testler
```

Her katman yalnız altındakini kullanır. UI projesi `DbContext` ya da `Repository` göremez; denerse derlenmez.
Ayrıntı: [MIMARI.md](../docs/MIMARI.md). Web sürümüyle farklar: [KARSILASTIRMA.md](../docs/KARSILASTIRMA.md).

## Ekranlar

| | |
|---|---|
| ![Randevular](../docs/ekran/04-randevular.png) | ![Hayvanlar](../docs/ekran/03-hayvanlar.png) |
| ![Saha planı](../docs/ekran/09-saha-plani.png) | ![Cari hesap](../docs/ekran/10-cari-hesap.png) |
| ![Yapay zeka taslağı](../docs/ekran/06-yapay-zeka-taslagi.png) | ![Klinik asistanı](../docs/ekran/07-klinik-asistani.png) |

![Bölgesel risk haritası](../docs/ekran/12-risk-haritasi.png)

## Testler

Test veritabanının bağlantı dizesi `VETNEXUS_TEST_CONNECTION` ortam değişkeninden okunur. Testler bu veritabanını silip
yeniden kurar; uygulamanın veritabanını göstermeyin.
