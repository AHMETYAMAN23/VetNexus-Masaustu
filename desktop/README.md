# VetNexus Masaüstü

Karma veteriner kliniği otomasyonu: C#, .NET 8 Windows Forms, DevExpress, Entity Framework Core, SQL Server LocalDB.
Geliştirme sürüyor; biten modüller `docs/ILERLEME.md` dosyasındadır.

## Gerekenler

- Windows 10/11 (64 bit)
- Visual Studio 2022 (17.8+) ya da 2026, ".NET masaüstü geliştirme" iş yüküyle. SQL Server LocalDB bu iş yüküyle gelir.
- İlk derlemede internet: DevExpress ve diğer paketler nuget.org'dan iner. DevExpress'in ayrıca kurulması gerekmez;
  lisans kayıtlı değilse deneme uyarısı görünür.

## Çalıştırma

1. `VetNexus.UI/appsettings.example.json` dosyasını aynı klasörde `appsettings.json` adıyla kopyalayıp değerleri doldurun.
   LocalDB için sunucu adı `(localdb)\MSSQLLocalDB`'dir. Bu dosya repoya girmez.
2. `VetNexus.sln` dosyasını Visual Studio ile açın.
3. `VetNexus.UI` projesine sağ tıklayıp "Başlangıç Projesi Olarak Ayarla" deyin.
4. F5. İlk açılışta veritabanı kurulur ve örnek veri yüklenir; bu biraz sürebilir.
5. `admin` kullanıcısı ve `appsettings.json` içindeki `Seed:AdminPassword` ile girin. Örnek kullanıcılar (`yonetici`,
   `dr.ayse`, `dr.mehmet`, `sekreter`) `Seed:DemoPassword` parolasını kullanır.

## Testler

Test veritabanının bağlantı dizesi `VETNEXUS_TEST_CONNECTION` ortam değişkeninden okunur. Testler bu veritabanını silip
yeniden kurar; uygulamanın veritabanını göstermeyin.
