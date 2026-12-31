# VetNexus

Karma veteriner klinikleri için masaüstü otomasyon sistemi. Büyükbaş, küçükbaş, kanatlı, at, evcil ve egzotik
hayvanların kaydını, klinik işlemlerini, saha ziyaretlerini, deposunu ve finansını tek programda yürütür.

C#, .NET 8 Windows Forms ve DevExpress ile yazılmıştır; veriler Entity Framework Core ile SQL Server LocalDB'de
tutulur. Nesne Tabanlı Programlama dersi dönem projesidir.

![Gösterge paneli](docs/ekran/02-gosterge-paneli.png)

## Neler yapar

| Bölüm | İçerik |
|---|---|
| Kayıtlar | Müşteri, işletme ve hayvan; seri küpeyle toplu ekleme, nakil, kayıttan çıkarma |
| Klinik | Randevu takvimi, muayene ve tedavi, süt/et arınma süresi, operasyon, yatış, taburcu talimatı |
| Koruyucu hekimlik | Aşı ve parazit takvimi, sürüye toplu uygulama ve geri alma |
| Üreme | Tohumlama, gebelik, kuruya ayırma, senkronizasyon protokolü, süt verimi |
| Laboratuvar | Numune, cihaz CSV aktarımı, referans aralığı, antibiyogram |
| Saha | Önceliğe ve biyogüvenliğe göre günlük rota; Elazığ haritasında işletmelerin hastalık riski |
| Finans ve depo | Cari hesap, tahsilat, çek/senet, kasa; son kullanma tarihine göre stok düşümü |
| Yapay zeka | Randevu aciliyeti, muayene notunu alanlara dağıtma, taburcu talimatı, klinik asistanı |
| Raporlar | 15 belge; önizleme, PDF, Excel ve yazıcı |
| Üretici girişi | Çiftlik sahibi kendi hayvanlarını ve hesabını görür, randevu talep eder |

Dört rol vardır: yönetici, veteriner, sekreter ve üretici. Her rol yalnız kendi yetkisindeki ekranları ve
düğmeleri görür.

## Çalıştırma

### Kurulum dosyasıyla

`kurulum/derle.ps1` betiği tek dosyalık `VetNexus-Kurulum-1.0.0.exe` üretir. Kurulum .NET 8'i programla
birlikte getirir, bilgisayarda SQL Server LocalDB yoksa onu da kurar. Kurulumdan sonra masaüstündeki simgeyle
açılır; ilk açılışta veritabanı kurulup örnek veri yüklendiği için biraz bekletir. Ayrıntı:
[desktop/README.md](desktop/README.md#kurulum-dosyası-setupexe).

### Kaynak koddan

1. Visual Studio 2022 (17.8 ve üstü) ".NET masaüstü geliştirme" iş yüküyle kurulu olmalı.
2. `desktop/VetNexus.UI/appsettings.example.json` dosyasını aynı klasöre `appsettings.json` adıyla kopyalayın.
3. `desktop/VetNexus.sln` dosyasını açın, `VetNexus.UI` projesini başlangıç projesi yapıp **F5**'e basın.

Ayar anahtarlarının açıklaması: [desktop/README.md](desktop/README.md#kurulum).

## Demo hesapları

| Kullanıcı | Rol | Kurulum dosyasıyla parola |
|---|---|---|
| `admin` | Yönetici | `Admin123` |
| `yonetici` | Yönetici | `Demo123` |
| `dr.ayse`, `dr.mehmet` | Veteriner | `Demo123` |
| `sekreter` | Sekreter | `Demo123` |
| `uretici` | Üretici | `Demo123` |

Kaynak koddan çalıştırırken parolalar `appsettings.json` içindeki `Seed:AdminPassword` ve `Seed:DemoPassword`
değerleridir.

DevExpress lisansı kayıtlı olmayan bilgisayarda açılışta deneme sürümü uyarısı çıkar; kapatınca program normal
çalışır.

## Yapay zeka

`Ai:Provider` ayarı `Ollama` (bilgisayarda çalışan yerel model), `Gemini` (Google, API anahtarıyla) ya da
`None` olabilir. Yapay zeka kapalıyken ya da yanıt vermediğinde aynı özellikler kural tabanlı çalışır ve sonucun
nereden geldiği ekranda yazar.

## Teknolojiler

.NET 8, Windows Forms, DevExpress WinForms 26.1 (Grid, Scheduler, Charts, Map, Reporting), Entity Framework Core 8
(Code First, migration), SQL Server LocalDB, BCrypt, xUnit, Inno Setup.

## Proje yapısı

```
desktop/
  VetNexus.Entities     varlıklar ve enum'lar
  VetNexus.DataAccess   DbContext, migration, Repository, UnitOfWork, örnek veri
  VetNexus.Business     iş kuralları, doğrulama, yetki, raporlar, yapay zeka
  VetNexus.UI           formlar ve sayfalar
  VetNexus.Tests        otomatik testler
docs/                   rapor, mimari, demo senaryosu, ekran görüntüleri, şemalar
kurulum/                Inno Setup betiği ve kurulum ayarları
```

Her katman yalnız altındaki katmanı kullanır; arayüz veritabanına doğrudan erişemez.

## Belgeler

- [Proje raporu](docs/RAPOR.md) ([PDF](docs/RAPOR.pdf))
- [Mimari](docs/MIMARI.md)
- [Demo senaryosu](docs/DEMO.md)
- [Gereksinim analizi](docs/ANALIZ.md)
- [Web sürümüyle karşılaştırma](docs/KARSILASTIRMA.md)
- [Dönem projesi yönergesine uyum](docs/FOY_UYUM.md)

## Testler

`desktop/VetNexus.Tests` altında iş kurallarını gerçek bir test veritabanı üzerinde deneyen 252 test vardır.
Bağlantı dizesi `VETNEXUS_TEST_CONNECTION` ortam değişkeninden okunur; testler bu veritabanını silip yeniden
kurduğu için uygulamanın veritabanını göstermeyin.

```powershell
$env:VETNEXUS_TEST_CONNECTION = 'Server=(localdb)\MSSQLLocalDB;Database=VetNexusTest;Trusted_Connection=True;TrustServerCertificate=True'
dotnet test desktop/VetNexus.Tests
```
