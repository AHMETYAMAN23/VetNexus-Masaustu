# Dönem Projesi Föyüne Uyum

Kaynak: Nesne Tabanlı Programlama, Dönem Projesi Yönergesi (kullanıcı, 21.12.2026: "buna uygun olacak").
Föy ile `VETNEXUS_PROMPT.md` çelişirse **föy geçerlidir**.

| Föy maddesi | Karşılığı | Durum |
|---|---|---|
| 2.1 Visual Studio, C#, Windows Forms | .NET 8 WinForms, `desktop/VetNexus.sln` | Var |
| 2.2 DevExpress zorunlu | DevExpress WinForms 26.1: `XtraForm`, `AccordionControl`, `GridControl`, editörler, `DXErrorProvider` | Altyapı yazıldı; grafik ve raporlar ADIM 7 |
| 2.3 Access dışında veritabanı, EF Core önerilir | SQL Server LocalDB, EF Core 8 Code First | Var |
| 2.4 GitHub reposu, süreç içinde commit, README | Adım ve modül başına commit | Uzak repo yok; push için kullanıcı onayı gerekir |
| 2.4 Bağlantı dizesi, parola, API anahtarı repoda olmaz | `appsettings.json` `.gitignore`'da, `appsettings.example.json` repoda | Var (geçmişle ilgili not aşağıda) |
| 2.5 Yapay zeka zorunlu | MIMARI.md bölüm 12 | Bekliyor |
| 3 OOP kavramları | Aşağıdaki tablo | Sürüyor |
| 5 CRUD, ilişkili tablolar, doğrulama, anlamlı mesaj | 69 tablo, `Validator`, `Result` | Sürüyor |
| 5 Raporlama / dışa aktarma (isteğe bağlı) | `XtraReport` önizleme, PDF ve Excel | ADIM 7 |
| 6.2 Yazılı rapor (8 başlık) | `docs/RAPOR.md` | ADIM 10; öğrenci no ve ekran görüntüleri kullanıcıdan |
| 6.3 Sunum / demo | Demo senaryosu | ADIM 10 |
| 8 Yapay zeka araçlarından yararlanma raporda belirtilir | Raporda "Yapay zeka araçlarının kullanımı" bölümü | ADIM 10 |

## OOP kavramları nerede

| Kavram | Örnek |
|---|---|
| Kalıtım | `BaseEntity` → `RegisteredAnimal` → `Animal` → `Cattle`, `Pet` ...; `Customer` → `PersonCustomer`, `CompanyCustomer` |
| Çok biçimlilik | Hayvan ve müşteri türlerinde ezilen üyeler; yapay zeka istemcileri |
| Soyut sınıf | `ServiceBase`, `EntityConfiguration<T>`, `ModulePage`, `EditDialog` |
| Arayüz | `IUnitOfWork`, `IRepository<T>`, `ICurrentUser`, `IClock`, `IAuthService` |
| Kapsülleme | `Session.CurrentUser` yalnız `Start`/`End` ile değişir; `Result` kurucuları dışarıya kapalı |
| Generic ve koleksiyon | `Repository<T>`, `Result<T>`, `Choice<T>`, alan hataları sözlüğü |
| İstisna yönetimi | `ServiceBase.Write` veritabanı hatalarını çevirir, `GlobalExceptionHandler` beklenmeyeni yakalar |

## Dikkat edilecekler

- **DevExpress denemesi:** 26.1.5, 30.09.2026'da kurulmuş. Derleme DX1000 uyarısı veriyor: "For evaluation purposes only".
  Lisans deneme lisansıdır; 30 gün 30.10.2026'da dolmuş görünüyor, bu yüzden ekranda ve raporlarda filigran çıkabilir.
  Uyarı bastırılmadı. Lisans kaydedilmeden ADIM 10'daki "sıfır uyarı" hedefi tutmaz.
- **Visual Studio:** föy 2026 diyor, bilgisayarda 2022 (17.14) var. DevExpress 26.1 ikisini de destekler.
- **Git geçmişi:** `86ebf69` commit'inde parolasız LocalDB bağlantı dizesi, ilk commit'teki ANALIZ.md'de web demosunun örnek
  parolaları durur. Push edilmeden önce geçmişin temizlenip temizlenmeyeceği kullanıcıya sorulacak.
