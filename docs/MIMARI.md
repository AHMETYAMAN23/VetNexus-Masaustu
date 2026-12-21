# VetNexus Masaüstü: Mimari

Kaynak: `docs/ANALIZ.md`. Kapsam kararı (kullanıcı, 21.12.2026): **tam kapsam**. Saha planı, laboratuvar, antibiyogram ve
egzotik dahil bütün modüller taşınır; yapay zeka (LLM, ML.NET) ve ses kapsam dışıdır (bkz. bölüm 10).

## 1. Teknolojiler

| Konu | Seçim |
|---|---|
| Çalışma zamanı | .NET 8, Windows Forms (`net8.0-windows`) |
| Veri erişimi | Entity Framework Core 8, Code First |
| Veritabanı | SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, veritabanı `VetNexusDesktop`) |
| Parola | BCrypt.Net-Next |
| Bağımlılık yönetimi | Microsoft.Extensions.DependencyInjection |
| PDF | QuestPDF (web'de de kullanılıyor) |
| Grafik | LiveChartsCore.SkiaSharpView.WinForms |

## 2. Solution yapısı

```
desktop/
├── VetNexus.sln
├── VetNexus.Entities/     entity sınıfları, enum'lar (Türkçe görünen adlarıyla), saf değer tipleri
├── VetNexus.DataAccess/   VetNexusDbContext, Fluent API konfigürasyonları, migration'lar, Repository, UnitOfWork, seed
├── VetNexus.Business/     servisler, iş kuralları, DTO'lar, Result, PDF raporları, DI kaydı
├── VetNexus.UI/           giriş formu, ana form, modül sayfaları (UserControl), dialoglar, Theme
└── VetNexus.Tests/        xUnit: iş kuralı ve LocalDB senaryo testleri, ekran açılış testleri
```

Referans yönü: `UI → Business → DataAccess → Entities`. UI, enum ve DTO alan tipleri için `Entities` projesini de
görür; `DataAccess` projesini **göremez**. Bu kural yalnız sözleşme değildir: UI projesinde
`DisableTransitiveProjectReferences` açıktır, `DbContext` ya da `Repository` kullanan bir UI kodu derlenmez.

| Proje | Sorumluluk | Yapmaz |
|---|---|---|
| Entities | Veri şekli, enum, `BaseEntity` | Veritabanı, iş akışı |
| DataAccess | Eşleme, sorgu altyapısı, kayıt zaman damgası, yumuşak silme süzgeci, seed | İş kuralı |
| Business | Doğrulama, hesap, durum geçişi, yetki, rapor üretimi | Kontrol, mesaj kutusu |
| UI | Gösterim, veri girişi, servis çağrısı | Sorgu, kural |

`VetNexus.Tests` görev dosyasındaki dört projeye ek olarak konmuştur: her modülün "ekle → listele → düzenle → sil"
senaryosu ve hesap kuralları bununla doğrulanır.

## 3. Temel yapı taşları

- **BaseEntity:** `Id` (sıralı Guid), `CreatedAt`, `UpdatedAt`, `IsDeleted`, `RowVersion`. Web'deki `AktifMi` alanının
  tersi `IsDeleted`'dır. Yumuşak silme web'de olduğu tablolarda sorgu süzgeciyle uygulanır (`ISoftDelete`).
- **IUnitOfWork / IUnitOfWorkFactory:** her servis metodu kendi `DbContext`'ini açar ve kapatır. Masaüstünde uzun yaşayan
  tek context bayat veri ve başarısız kayıttan sonra kirli izleme üretir; bu yüzden context form ömrüne bağlanmaz.
- **Repository<T>:** `Query()`, `Find()`, `Add()`, `Remove()`. Varlığa özel depo gerekmedikçe eklenmez.
- **Result / Result<T>:** servisler iş hatasında exception fırlatmaz; Türkçe mesaj ve alan bazlı hata sözlüğü döner.
  Dialoglar alan hatalarını `ErrorProvider` ile ilgili kontrolün yanında gösterir.
- **Ortak iş yardımcıları** (aynı UnitOfWork içinde çalışır, böylece tek işlemde kaydolur): `StockLedger` (FEFO düşüm),
  `AccountLedger` (borç, FIFO kapama, ters kayıt), `PriceBook` (hizmet fiyatı), `ReproductionTimeline`.
  Web'deki domain olaylarının (Observer) yerini bu doğrudan çağrılar alır: masaüstünde tek süreç vardır, sıra açıkça okunur.

## 4. Web → masaüstü eşleme

| Web sayfası | Masaüstü formu | Kontroller | Business servisi |
|---|---|---|---|
| `/giris` | `LoginForm` | TextBox, CheckBox, Button | `IAuthService` |
| `/` Komuta Merkezi | `DashboardPage` | Özet kartları, DataGridView, grafik | `IDashboardService` |
| `/hayvanlar` | `AnimalsPage`, `AnimalDialog`, `AnimalCardForm` | TabControl, DataGridView, ComboBox, DateTimePicker | `IAnimalService` |
| `/koruyucu` | `PreventivePage`, `PreventiveApplyDialog` | DataGridView, ComboBox | `IPreventiveService` |
| `/randevular` | `AppointmentsPage`, `AppointmentDialog` | Haftalık DataGridView, DateTimePicker, ComboBox | `IAppointmentService` |
| `/randevular` muayene, hayvan kartı | `ExaminationDialog`, `TreatmentDialog` | TextBox, NumericUpDown, ComboBox | `IExaminationService`, `ITreatmentService` |
| `/ureme` | `ReproductionPage` ve dialogları | TabControl, DataGridView | `IReproductionService`, `IInseminationService`, `IMilkService` |
| `/operasyon` | `SurgeryPage`, `ConsentDialog` (fareyle imza) | TabControl, DataGridView, Panel | `ISurgeryService`, `IHospitalizationService`, `IConsentService`, `IDischargeService` |
| `/toplu-islem` | `BulkApplicationPage` | ComboBox, CheckedListBox/DataGridView | `IBulkApplicationService` |
| `/depo` | `StockPage` ve dialogları | TabControl, DataGridView, NumericUpDown | `IStockService` |
| `/arinma` | `WithdrawalPage` | TabControl, DataGridView, DateTimePicker | `IWithdrawalService` |
| `/saha-plani` | `FieldPlanPage` | DataGridView, DateTimePicker | `IFieldPlanService` |
| `/risk-haritasi` | `RegionalRiskPage` (tablo) | DataGridView, ComboBox | `IRegionalRiskService` |
| `/antibiyogram` | `AntibiogramPage` | Renkli DataGridView | `IAntibiogramService` |
| `/laboratuvar` | `LaboratoryPage`, `LabResultDialog`, `LabCsvImportDialog` | TabControl, DataGridView, OpenFileDialog | `ILaboratoryService` |
| `/musteriler` | `CustomersPage`, `CustomerDialog`, `CustomerDetailForm` | DataGridView, ComboBox | `ICustomerService` |
| `/isletmeler/*` | `FarmsPage`, `FarmDialog` | DataGridView, ComboBox | `IFarmService` |
| `/cari-hesap` | `AccountsPage` ve dialogları | TabControl, DataGridView | `IAccountService`, `ICashService` |
| `/mesajlar` | `MessagesPage` | DataGridView, ComboBox, TextBox | `IMessageService` |
| `/raporlar` | `ReportsPage` | ListBox, ComboBox, DateTimePicker | `IReportService` |
| `/veterinerler` | `VeterinariansPage`, `VeterinarianDialog` | DataGridView, CheckedListBox | `IVeterinarianService` |
| `/ayarlar/*` | `SettingsPage` | TabControl, DataGridView | `ISettingsService` |
| – (web'de yalnız servis) | `ChangePasswordDialog` | TextBox | `IAuthService` |

## 5. Navigasyon

`MainForm`: solda sabit menü paneli (web'deki gruplama ve sıra), üstte kullanıcı adı, rolü, parola değiştir ve çıkış,
ortada içerik paneli. Menü öğesi seçilince ilgili `ModulePage` (UserControl) DI kapsayıcısından üretilip panele
yerleştirilir, öncekisi `Dispose` edilir. Menü tanımı tek listededir (`Navigation`): başlık, simge, sayfa tipi, izinli roller.

## 6. Giriş ve yetki

- `AuthService.Login` kullanıcıyı bulur, `BCrypt.Verify` ile doğrular; hata mesajı kullanıcı adının var olup olmadığını
  ele vermez: "Kullanıcı adı veya parola hatalı."
- `Session.CurrentUser` (Business, `ICurrentUser` arayüzüyle) oturumdaki kullanıcıyı tutar.
- Yetki iki yerde uygulanır: UI menü ve düğmeleri gizler; servis `Permissions` sınıfıyla yeniden denetler.

| İzin | Yönetici | Veteriner | Sekreter | Çiftçi |
|---|---|---|---|---|
| Sayfaları görüntüleme | ✔ | ✔ | ✔ | ✔ |
| Ayarlar | ✔ | – | – | – |
| Hayvan ekle/düzenle | ✔ | ✔ | ✔ | – |
| Hayvan kayıttan çıkar | ✔ | ✔ | – | – |
| Hayvan kalıcı sil | ✔ | – | – | – |
| Müşteri yazma | ✔ | – | ✔ | – |
| Veteriner yazma | ✔ | – | – | – |
| Diğer yazma işlemleri | ✔ | ✔ | ✔ | – (VARSAYIM, ANALIZ 10) |

## 7. Bağımlılık yönetimi

`Program.cs` → `services.AddVetNexus(connectionString)` (Business; DataAccess kaydını da içerir) → formlar ve sayfalar.
Servisler durumsuzdur ve `Singleton` kaydedilir; context'i `IUnitOfWorkFactory` üretir. Sayfalar `Transient`'tır.

## 8. Hata yönetimi

- `Application.ThreadException` ve `AppDomain.UnhandledException` tek `GlobalExceptionHandler`'a bağlanır: ayrıntı
  `%LOCALAPPDATA%\VetNexus\logs` altına yazılır, kullanıcıya Türkçe mesaj gösterilir.
- Veritabanı hataları çevrilir: eşzamanlı değişiklik ("Bu kayıt başka bir kullanıcı tarafından değiştirildi."),
  benzersiz alan, ilişkili kayıt, bağlantı.
- Uzun işlemler `ModulePage.RunAsync` ile arka planda yapılır; imleç bekleme durumuna geçer, sayfa kilitlenir.

## 9. Modül uygulama sırası

1. Kullanıcı ve oturum (ADIM 5)
2. Veterinerler
3. Müşteriler
4. İşletmeler
5. Hayvanlar (ırk, kilo, kanatlı ölüm, egzotik tür)
6. Cari hesap (hizmet fiyatı, çek/senet, gider, kasa)
7. Depo
8. Koruyucu hekimlik
9. Randevular
10. Muayene, tedavi, arınma
11. Toplu işlem
12. Operasyon ve yatış (onam, taburcu talimatı)
13. Üreme, tohumlama, süt verimi
14. Antibiyogram ve akılcı antibiyotik skoru
15. Laboratuvar
16. Egzotik hayvan takibi
17. Saha planı ve bölgesel risk
18. Mesajlar
19. Ayarlar

Ardından ADIM 7: gösterge paneli ve raporlar. Sıra bağımlılığa göredir: cari ve depo, borç ve stok hareketi üreten
klinik modüllerden önce gelir.

## 10. Bilinçli farklar

| Konu | Web | Masaüstü | Gerekçe |
|---|---|---|---|
| Yapay zeka (triyaj, SOAP, akıllı arama, sağlık raporu metni), sesli asistan | Gemini/Ollama/Whisper | Yok | Kullanıcı kararı |
| ML.NET hayvan risk skoru | Model | Yok | Kullanıcı kararı; bu skora dayanan sütunlar da yoktur |
| Taburcu talimatı | LLM, olmazsa kural tabanlı | Yalnız kural tabanlı üretici | Web'deki yedek yol taşınır |
| Lab sonucu fotoğraf/PDF okuma (OCR, görüntü modeli) | Var | CSV aktarımı ve elle giriş | Yapay zeka kapsam dışı |
| Risk haritası | Leaflet harita | Aynı hesabın tablosu | Harita bileşeni web'e özgü |
| Müşteri portalı | Anahtarlı bağlantı | Yok | Masaüstü uygulaması dışarıya sayfa sunmaz |
| Kamera ile karekod | ZXing | USB okuyucu/elle giriş kutusu, aynı GS1 ayrıştırıcı | Klavye gibi yazan okuyucu yeterli |
| Zamanlanmış mesaj tetikleyicisi | BackgroundService | Elle çalıştırılan düğme | Uygulama her zaman açık değildir |
| Parola özeti | PBKDF2 | BCrypt | Görev dosyası |
| Veritabanı | SQLite | SQL Server LocalDB | Görev dosyası |
| Yabancı anahtarlar | Çoğu ilişki FK'siz Guid | Gerçek FK, `Restrict` | Bütünlüğü veritabanı da korur |
| Adlandırma | Türkçe kod | İngilizce kod, Türkçe arayüz | Görev dosyası |

## 11. Şema sapmaları

ADIM 4'te doldurulur.
