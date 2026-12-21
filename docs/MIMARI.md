# VetNexus Masaüstü: Mimari

Kaynak: `docs/ANALIZ.md`. Kapsam kararı (kullanıcı, 21.12.2026): **tam kapsam**. Saha planı, laboratuvar, antibiyogram ve
egzotik dahil bütün modüller taşınır; ses kapsam dışıdır. Proje dönem projesi föyüne uyar (`docs/FOY_UYUM.md`): föy
**DevExpress** ve **yapay zeka** desteğini zorunlu tuttuğu için ikisi de kapsamdadır (bölüm 12).

## 1. Teknolojiler

| Konu | Seçim |
|---|---|
| Çalışma zamanı | .NET 8, Windows Forms (`net8.0-windows`) |
| Veri erişimi | Entity Framework Core 8, Code First |
| Veritabanı | SQL Server LocalDB (`(localdb)\MSSQLLocalDB`, veritabanı `VetNexusDesktop`) |
| Parola | BCrypt.Net-Next |
| Bağımlılık yönetimi | Microsoft.Extensions.DependencyInjection |
| Arayüz | DevExpress WinForms 26.1 (`XtraForm`, `AccordionControl`, `GridControl`, `XtraEditors`) |
| Rapor, PDF, Excel | DevExpress XtraReports |
| Grafik | DevExpress `ChartControl` |
| Yapay zeka | `HttpClient` ile Ollama (yerel) ya da Gemini (bulut) |

## 2. Solution yapısı

```
desktop/
├── VetNexus.sln
├── VetNexus.Entities/     entity sınıfları, enum'lar (Türkçe görünen adlarıyla), saf değer tipleri
├── VetNexus.DataAccess/   VetNexusDbContext, Fluent API konfigürasyonları, migration'lar, Repository, UnitOfWork, seed
├── VetNexus.Business/     servisler, iş kuralları, DTO'lar, Result, yapay zeka, DI kaydı
├── VetNexus.UI/           giriş formu, ana form, modül sayfaları, dialoglar, XtraReport raporları, Theme
└── VetNexus.Tests/        xUnit: iş kuralı ve LocalDB senaryo testleri, ekran açılış testleri
```

Referans yönü: `UI → Business → DataAccess → Entities`. UI, enum ve DTO alan tipleri için `Entities` projesini de
görür; `DataAccess` projesini **göremez**. Bu kural yalnız sözleşme değildir: UI projesinde
`DisableTransitiveProjectReferences` açıktır, `DbContext` ya da `Repository` kullanan bir UI kodu derlenmez.

| Proje | Sorumluluk | Yapmaz |
|---|---|---|
| Entities | Veri şekli, enum, `BaseEntity` | Veritabanı, iş akışı |
| DataAccess | Eşleme, sorgu altyapısı, kayıt zaman damgası, yumuşak silme süzgeci, seed | İş kuralı |
| Business | Doğrulama, hesap, durum geçişi, yetki, rapor verisi, yapay zeka istemcileri | Kontrol, mesaj kutusu |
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
  Dialoglar alan hatalarını `DXErrorProvider` ile ilgili kontrolün yanında gösterir.
- **Ortak iş yardımcıları** (aynı UnitOfWork içinde çalışır, böylece tek işlemde kaydolur): `StockLedger` (FEFO düşüm),
  `AccountRules` (bakiye, FIFO kapama, ters kayıt), `ServiceBilling` (hizmet fiyatı ve borç), `ReproductionTimeline`.
  Web'deki domain olaylarının (Observer) yerini bu doğrudan çağrılar alır: masaüstünde tek süreç vardır, sıra açıkça okunur.

## 4. Web → masaüstü eşleme

Tabloda standart adla geçen kontroller DevExpress karşılıklarıyla yazılır: DataGridView → `GridControl`/`GridView`,
TextBox → `TextEdit`/`MemoEdit`, ComboBox → `LookUpEdit`/`ImageComboBoxEdit`, DateTimePicker → `DateEdit`,
NumericUpDown → `SpinEdit`, CheckedListBox → `CheckedListBoxControl`, TabControl → `XtraTabControl`, Button → `SimpleButton`.

| Web sayfası | Masaüstü formu | Kontroller | Business servisi |
|---|---|---|---|
| `/giris` | `LoginForm` | TextBox, CheckBox, Button | `IAuthService` |
| `/` Komuta Merkezi | `DashboardPage` | Özet kartları, DataGridView, grafik | `IDashboardService` |
| `/hayvanlar` | `AnimalsPage`, `AnimalDialog`, `AnimalCardForm` | TabControl, DataGridView, ComboBox, DateTimePicker | `IAnimalService` |
| `/koruyucu` | `PreventivePage`, `PreventiveApplyDialog`, `SkipDialog`, `CampaignMonthsDialog` | GridControl, LookUpEdit | `IPreventiveService` |
| `/randevular` | `AppointmentsPage`, `WeekCalendar`, `AppointmentDialog` | SchedulerControl, GridControl, DateEdit | `IAppointmentService` |
| `/randevular` muayene, hayvan kartı | `ExaminationsPage`, `ExaminationDialog`, `TreatmentDialog` | GridControl, MemoEdit, SpinEdit, LookUpEdit | `IExaminationService`, `ITreatmentService` |
| `/ureme` | `ReproductionPage` ve dialogları | TabControl, DataGridView | `IReproductionService`, `IInseminationService`, `IMilkService` |
| `/operasyon` | `InpatientsPage`, `ConsentDialog` (`SignaturePad` ile fareyle imza) | `XtraTabControl`, `DataGrid` | `ISurgeryService`, `IHospitalizationService`, `IConsentService`, `IDischargeService` |
| `/toplu-islem` | `BulkApplicationPage` | `Choice`, onay kutulu `DataGrid` | `IBulkApplicationService` |
| `/depo` | `StockPage`, `StockMovementsPage`, `VaccineExportPage` ve dialogları | TabControl, DataGridView, NumericUpDown | `IStockService`, `IVaccineExportService` |
| `/arinma` | `WithdrawalsPage` | XtraTabControl, GridControl, DateEdit | `IWithdrawalService` |
| `/saha-plani` | `FieldPlanPage` | DataGridView, DateTimePicker | `IFieldPlanService` |
| `/risk-haritasi` | `RegionalRiskPage` (tablo) | DataGridView, ComboBox | `IRegionalRiskService` |
| `/antibiyogram` | `AntibiogramPage` | Renkli DataGridView | `IAntibiogramService` |
| `/laboratuvar` | `LaboratoryPage`, `LabResultDialog`, `LabCsvImportDialog` | TabControl, DataGridView, OpenFileDialog | `ILaboratoryService` |
| `/musteriler` | `CustomersPage`, `CustomerDialog`, `CustomerDetailForm` | DataGridView, ComboBox | `ICustomerService` |
| `/isletmeler/*` | `FarmsPage`, `FarmDialog` | DataGridView, ComboBox | `IFarmService` |
| `/cari-hesap` | `AccountsPage`, `AccountEntriesPage`, `ChequesPage`, `CashPage`, `ServicePricesPage` | TabControl, DataGridView | `IAccountService`, `IChequeService`, `ICashService`, `IServicePriceService`, `IStockSaleService` |
| `/mesajlar` | `MessagesPage` | DataGridView, ComboBox, TextBox | `IMessageService` |
| `/raporlar` | `ReportsPage` | ListBox, ComboBox, DateTimePicker | `IReportService` |
| `/veterinerler` | `VeterinariansPage`, `VeterinarianDialog` | DataGridView, CheckedListBox | `IVeterinarianService` |
| `/ayarlar/*` | `SettingsPage` | TabControl, DataGridView | `ISettingsService` |
| – (web'de yalnız servis) | `ChangePasswordDialog` | TextBox | `IAuthService` |

## 5. Navigasyon

`MainForm`: solda sabit menü paneli (web'deki gruplama ve sıra), üstte kullanıcı adı, rolü, parola değiştir ve çıkış,
ortada içerik paneli. Menü öğesi seçilince ilgili `ModulePage` (UserControl) DI kapsayıcısından üretilip panele
yerleştirilir, öncekisi `Dispose` edilir. Menü `AccordionControl`'dür; tanımı tek listededir (`Navigation`): grup, başlık, sayfa tipi, gereken izin.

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

Ardından ADIM 7: gösterge paneli ve raporlar (`Business/Reports`, `UI/Reports`). Sıra bağımlılığa göredir: cari ve depo, borç ve stok hareketi üreten
klinik modüllerden önce gelir.

## 10. Bilinçli farklar

| Konu | Web | Masaüstü | Gerekçe |
|---|---|---|---|
| Yapay zeka | Triyaj, SOAP, taburcu talimatı, akıllı arama, sağlık raporu metni, asistan | Triyaj, SOAP taslağı, taburcu talimatı, klinik asistanı (bölüm 12) | Akıllı aramanın işini asistan görür |
| Sesli asistan | Whisper | Yok | Kullanıcı kararı |
| ML.NET hayvan risk skoru | Model | Yok | Kullanıcı kararı; bu skora dayanan sütunlar da yoktur |
| Taburcu talimatı | LLM, olmazsa kural tabanlı | Aynı | – |
| Lab sonucu fotoğraf/PDF okuma (OCR, görüntü modeli) | Var | CSV aktarımı ve elle giriş | Görüntü modeli gerektirir |
| Risk haritası | Leaflet harita | Aynı hesabın tablosu | Harita bileşeni web'e özgü |
| Müşteri portalı | Anahtarlı bağlantı | Yok | Masaüstü uygulaması dışarıya sayfa sunmaz |
| Kamera ile karekod | ZXing | USB okuyucu/elle giriş kutusu, aynı GS1 ayrıştırıcı | Klavye gibi yazan okuyucu yeterli |
| Zamanlanmış mesaj tetikleyicisi | BackgroundService | Elle çalıştırılan düğme | Uygulama her zaman açık değildir |
| Parola özeti | PBKDF2 | BCrypt | Görev dosyası |
| Veritabanı | SQLite | SQL Server LocalDB | Görev dosyası |
| Yabancı anahtarlar | Çoğu ilişki FK'siz Guid | Gerçek FK, `Restrict` | Bütünlüğü veritabanı da korur |
| PDF'ler | QuestPDF, her belge ayrı çizim kodu | Tek `ReportDocument` modeli, XtraReports ile çizim | Görünüm bir yerde; içerik arayüzsüz test edilir |
| Veteriner performans raporu | Sayılar sıfır, "memnuniyet" sütunu | Kayıtlardan gerçek sayılar, memnuniyet yok | Memnuniyet verisi hiçbir yerde toplanmıyor |
| İşletme sağlık raporu | Modelin yazdığı metin | Kayıtlardan sayılar, tanılar, geciken işler | Web modele yalnız iki sayı veriyor; metnin geri kalanı kayda dayanmıyor |
| Taburcu formu ve talimatı | İki ayrı PDF | Tek belge | Aynı bilgiyi tekrar ediyordu |
| Numune etiketi | PDF | Yok | Etiket yazıcısı gerektirir; numune numarası listededir |
| Laboratuvar klasörü izleme | Arka plan servisi | Sayfa açılınca okunur | Uygulama her zaman açık değildir |
| Asistanın kayıt yazan komutları | Var | Yalnız soru yanıtlar | Yanlış anlaşılan cümle kayıt değiştirmesin |
| Adlandırma | Türkçe kod | İngilizce kod, Türkçe arayüz | Görev dosyası |

## 11. Şema sapmaları

Webdeki tablolara göre bilinçli farklar (69 tablo):

- **Hayvanlar** tek tabloda (TPH): `RegisteredAnimal` altında `Cattle`, `SmallRuminant`, `Horse`, `Pet`, `ExoticAnimal`,
  `PoultryFlock`. Web'de klinik kayıtlar `HayvanId`/`KanatliPartiId` çifti taşır; burada tek `AnimalId` yabancı anahtarı vardır.
  `Kind` ve `Identity` arama için saklanır.
- **Müşteriler** tek tabloda: `PersonCustomer`, `CompanyCustomer`; `DisplayName` ve `IdentityNo` saklanır.
- Küpe, ad, mikroçip ve pasaport numarası `Animal` sınıfına taşındı.
- Para alanları `decimal(18,2)` ve yalnız TL; web'deki para birimi alanı yok.
- Tarih-saatler yerel saattir (web UTC tutar).
- Kullanıcı–veteriner bağı tek yönlü: `User.VeterinarianId`.
- Koruyucu uygulamada "UYGULANMAYACAK" metni yerine `IsSkipped` alanı.
- Yabancı anahtarlar varsayılan `Restrict`; yalnız üst kaydı olmadan anlamsız 13 alt ilişki `Cascade`.
- Portal erişimi, sesli asistan ve model kayıtlarının tabloları yok.

## 12. Yapay zeka

Föy 2.5'in "bulut API" ve "yerel LLM" yaklaşımları birlikte kullanılır.

- `IAiClient` arayüzü ve ortak `HttpClient`, zaman aşımı ve hata işlemesini taşıyan soyut `AiClientBase`; ondan türeyen
  `OllamaClient` ve `GeminiClient`. Sağlayıcı `appsettings.json` ile seçilir; anahtar repoya girmez.
- **SOAP taslağı:** serbest muayene notunu şikayet/bulgu/tanı/plan alanlarına dağıtır, son laboratuvar özetlerini ekler. Notta olmayan
  sayı ve atlanan bölüm uyarı olarak gösterilir.
- **Taburcu talimatı:** beslenme, belirti ve bakım bölümlerinin hazır metnini hastaya uyarlar. İlaç, kontrol günü ve arınma bölümleri
  modele yazdırılmaz.
- **Triyaj:** randevu yazılırken şikayetten aciliyet ve süre önerir. Hayati tehlike sözcüğü geçen şikayetin aciliyetini model düşüremez.
- **Klinik asistanı:** model soruyu 11 konudan birine bağlar; yanıtı o konunun sınıfı uygulamanın servislerinden üretir.
- Model kapalıysa ya da yanıt vermezse dört özellik de kural tabanlı çalışır.
- Buluta giden metinden kişi adı, telefon, TC/vergi no ve adres çıkarılır (web'deki `Anonimlestirici`).
- Yanıt kayda kendiliğinden yazılmaz: hekim düzenleyip onaylar. Ekranda "Yapay zeka taslağı" ibaresi durur.
