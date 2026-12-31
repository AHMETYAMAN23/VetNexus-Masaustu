# Web ile Masaüstü Karşılaştırması

Kaynak: [ANALIZ.md](ANALIZ.md) (web kodundan çıkarılan envanter) ve `desktop/` kodu.
**Var**: aynı iş yapılır. **Farklı**: bilinçli fark, gerekçesi "Not" sütununda. **Eksik** satır yoktur.

## Özet

- Webdeki bütün sayfaların masaüstünde karşılığı var; tek istisna dışarıya açılan müşteri portalı.
- İş kuralları `VetNexus.Business` katmanında yeniden yazıldı ve otomatik testlerle denetlenir.
- Karşılaştırma sırasında bulunup tamamlanan eksikler: randevuda şikayetten aciliyet önerisi (triyaj) ve işletme sağlık raporu.

## Sayfalar

| Web sayfası | Masaüstü karşılığı | Durum | Not |
|---|---|---|---|
| Giriş | `LoginForm` | Var | |
| Komuta merkezi | Gösterge paneli | Farklı | Yüksek ML riski kartı yok (ML.NET modeli kapsam dışı); grafikler DevExpress Charts |
| Hayvanlar, hayvan kartı | Hayvanlar, Egzotik takip | Farklı | Akıllı arama yerine metin araması ve klinik asistanı; diğerleri aynı |
| Koruyucu hekimlik | Koruyucu hekimlik | Var | Takvim, uygulama, "uygulanmayacak", kampanya kapsamı |
| Randevular | Randevular | Var | Haftalık takvim, erteleme, iptal, en yakın boş saat, aciliyet önerisi |
| Üreme | Üreme ve tohumlama; Süt verimi; Boğalar ve azot tankları | Var | Tek sayfa üçe bölündü |
| Operasyon ve yatış | Operasyon ve yatış | Var | İmzalı onam, acilde sonradan onam, yatış notu, taburcu talimatı |
| Toplu işlem | Toplu işlem | Var | Aynı gün geri alma dahil |
| Depo | Depo; Stok hareketleri; ATS dışa aktarım | Var | |
| Arınma takvimi | Arınma takvimi | Var | Kurban kontrolü dahil |
| Saha planı | Saha planı | Farklı | Rota haritada değil sıralı listede |
| Risk haritası | Bölgesel risk | Var | Aynı hesap; ilçe tablosunun yanında DevExpress MapControl ile OpenStreetMap haritası (web'de Leaflet) |
| Antibiyogram | Antibiyogram ve direnç | Var | Direnç tablosu, en etkili üç antibiyotik |
| Laboratuvar ve doğrulama | Laboratuvar | Farklı | CSV ve elle giriş var; fotoğraf/PDF okuma yok (görüntü modeli gerektirir) |
| Müşteriler | Müşteriler | Farklı | Portal bağlantısı yok |
| İşletme | İşletmeler | Var | |
| Cari hesap (5 sekme) | Cari hesap; Hesap hareketleri; Çek ve senetler; Kasa ve giderler | Var | |
| Mesajlar | Mesajlar | Farklı | Günlük mesajlar zamanlayıcıyla değil düğmeyle; uygulama her zaman açık değildir |
| Raporlar | Raporlar ve ilgili sayfalardaki yazdırma düğmeleri | Var | Belge farkları aşağıda |
| Veterinerler | Veterinerler | Var | Çalışma saatleri ve izinler dahil |
| Ayarlar | Ayarlar; Hizmet fiyatları | Farklı | Yapay zeka sağlayıcısı `appsettings.json` ile seçilir; "Demo" sekmesi yok (veritabanı silinince demo verisi yeniden kurulur) |
| Portal, QR kod | – | Farklı | Masaüstü uygulaması dışarıya sayfa sunmaz |
| Yetkisiz, Hata | Gizlenen menü ve düğmeler, hata penceresi ve günlük | Farklı | Sayfa yönlendirme web'e özgü |
| – | Klinik asistanı | Farklı | Web'de her sayfadaki pencere; masaüstünde ayrı sayfa |
| – | Parola değiştir | Farklı | Web'de servisi var, ekranı yok; görev dosyası gereği eklendi |

## Varlıklar

| Web varlığı | Masaüstü karşılığı | Durum | Not |
|---|---|---|---|
| Kullanici | `User` | Farklı | BCrypt (web PBKDF2) |
| Veteriner, VeterinerCalismaSaati, VeterinerIzin | `Veterinarian`, `VeterinarianWorkingHour`, `VeterinarianLeave` | Var | |
| Musteri (Sahis, Kurum) | `Customer` → `PersonCustomer`, `CompanyCustomer` | Var | Tek tablo, kalıtım |
| Isletme | `Farm` | Var | |
| KayitliCanli, Hayvan, Buyukbas, Kucukbas, At, Evcil, Egzotik, KanatliParti | `RegisteredAnimal`, `Animal`, `Cattle`, `SmallRuminant`, `Horse`, `Pet`, `ExoticAnimal`, `PoultryFlock` | Var | Tek tablo, kalıtım |
| Irk, KiloOlcumu, KanatliOlumKaydi, SutOlcumu | `Breed`, `WeightMeasurement`, `PoultryDeath`, `MilkMeasurement` | Var | |
| EgzotikTurTanimi, EgzotikAyari, BakimKosulu, DeriDegistirmeKaydi, EgzotikDegerlendirme | `ExoticSpecies`, `ExoticSettings`, `CareCondition`, `MoltRecord`, `ExoticAssessment` | Var | |
| Randevu | `Appointment` | Farklı | Öneri kategorisi ve gerekçesi saklanmaz; yalnız kullanıcının onayladığı aciliyet yazılır |
| Muayene, TedaviUygulamasi, TedaviKaydi | `Examination`, `ExaminationPrescription`, `Treatment` | Var | |
| Operasyon, Yatis, YatisNotu, OnamSablonu, OnamFormu, TaburcuTalimati | `Surgery`, `Hospitalization`, `HospitalizationNote`, `ConsentTemplate`, `ConsentForm`, `DischargeInstruction` | Var | |
| TahlilSonucu, AntibiyotikDuyarliligi, LabDegeri, KritikAntibiyotik | `TestResult`, `AntibioticSusceptibility`, `LabValue`, `CriticalAntibiotic` | Var | |
| KurbanBayramiTarihi | `FeastOfSacrificeDate` | Var | |
| KoruyucuIslemTanimi, KoruyucuIslemUygulamasi, Urun | `PreventiveProcedure`, `PreventiveApplication`, `Product` | Var | "UYGULANMAYACAK" metni yerine `IsSkipped` |
| CariHareket, OdemeKapama, CekSenet, Gider, HizmetFiyati | `AccountEntry`, `PaymentAllocation`, `ChequeNote`, `Expense`, `ServicePrice` | Farklı | Yalnız TL; para birimi alanı yok |
| StokKalemi, StokArinmaSuresi, StokPartisi, StokHareketi, AzotTanki | `StockItem`, `StockWithdrawalPeriod`, `StockBatch`, `StockMovement`, `NitrogenTank` | Var | |
| UremeKaydi, UremeParametresi, Boga, Tohumlayici, TohumlamaAyari | `ReproductionRecord`, `ReproductionParameter`, `Bull`, `Inseminator`, `InseminationSettings` | Var | |
| SenkronizasyonProtokolu, ProtokolAdimi, ProtokolUygulamasi, ProtokolGorevi | `SyncProtocol`, `SyncProtocolStep`, `SyncProtocolRun`, `SyncProtocolTask` | Var | |
| SahaPlani, SahaGorevi, SahaAyari, TopluIslem | `FieldPlan`, `FieldTask`, `FieldSettings`, `BulkApplication` | Var | |
| MesajSablonu, GidenMesaj | `MessageTemplate`, `OutgoingMessage` | Var | |
| PortalErisimi | – | Farklı | Portal yok |
| LabPaneli, LabParametresi, ReferansAraligi, LabAyari, Numune, LabDosyasi, CihazProfili, SutunEslesmesi, GelenSonuc, IzlenenKlasor | `LabPanel`, `LabParameter`, `LabReferenceRange`, `LabSettings`, `Sample`, `LabFile`, `DeviceProfile`, `DeviceColumnMapping`, `IncomingResult`, `WatchedFolder` | Var | |
| AsistanKaydi, AsistanAyari, DemoBilgisi | – | Farklı | Ses ve kayıt yazan komut olmadığından denetim izi gerekmez |
| BaseEntity, AuditableEntity | `BaseEntity`, `ISoftDelete` | Farklı | Kaydı oluşturan/güncelleyen kullanıcı tutulmaz; görev dosyası `CreatedAt`, `UpdatedAt`, `IsDeleted` ister. `RowVersion` aynıdır |

## İş kuralları

| Kural kümesi (ANALIZ bölümü) | Masaüstü karşılığı | Durum | Not |
|---|---|---|---|
| Kayıt kuralları: benzersiz kimlik, küpe biçimi, tür/ırk uyumu, nakil, seri ekleme (7.1) | `Business/People`, `Business/Animals` | Var | |
| Randevu çakışması, izin, çalışma saati, durum geçişi (7.2) | `AppointmentService` | Var | |
| Aciliyet önerisi (7.2) | `Ai/TriageAdviser` | Var | Modele ulaşılamazsa web "Normal" der; burada anahtar sözcük kuralları çalışır ve hayati tehlike sözcüğü geçen şikayetin aciliyeti düşürülemez |
| Tedavi, arınma, direnç uyarısı (7.3) | `TreatmentService`, `WithdrawalService`, `ResistanceRules` | Var | |
| Koruyucu takvimin altı kural türü, toplu işlem (7.4) | `PreventiveCalendar`, `BulkApplicationService` | Var | |
| FIFO kapama, ters kayıt, çek/senet, yaşlandırma, gün sonu (7.5) | `AccountService`, `ChequeService`, `CashService` | Var | |
| FEFO, sayım, fire, imha, ürün satışı (7.6) | `StockLedger`, `StockService`, `StockSaleService` | Var | |
| Operasyon, onam, yatış, taburcu (7.7) | `SurgeryService`, `ConsentService`, `HospitalizationService`, `DischargeService` | Var | |
| Üreme, akrabalık, tekrarlayan, süt düşüşü (7.8) | `ReproductionService`, `InseminationRules`, `MilkRules` | Var | |
| Görev havuzu, öncelik, rota (7.9) | `FieldPlanService`, `RoutePlanner` | Var | |
| İletişim izni, şablon, günlük mesajlar (7.10) | `MessageService`, `DailyMessages` | Var | Gönderim ikisinde de simülasyon |
| Referans aralığı, ketozis/hipokalsemi, antibiyogram, akılcı antibiyotik skoru (7.11) | `Business/Laboratory` | Var | |
| Egzotik doz, kilo kaybı, UVB, CITES (7.12) | `ExoticRules`, `ExoticService` | Var | |
| Domain olaylarıyla otomatik borç ve stok (7.13) | Aynı `Write` işlemi içinde doğrudan çağrı | Farklı | Tek veritabanı işlemi; biri başarısızsa hiçbiri yazılmaz |
| Roller ve yetkiler (2) | `Permissions` | Farklı | Web'de çoğu serviste rol denetimi yok; masaüstünde her yazma işlemi denetlenir |

## Raporlar

| Web belgesi | Masaüstü karşılığı | Durum | Not |
|---|---|---|---|
| Ekstre, yaşlandırma, makbuz, gün sonu, saha listesi, aşı karnesi, süt yasağı, kurban listesi, reçete, onam, akılcı antibiyotik | Aynı adlı belgeler | Var | Önizleme, PDF, Excel, yazıcı |
| Taburcu formu ve taburcu talimatı | Tek belge | Farklı | Aynı bilgiyi iki kez veriyordu |
| Veteriner performans raporu | Aynı ad | Farklı | Web'de sayılar sıfır; burada kayıtlardan hesaplanır. Memnuniyet verisi toplanmadığından o sütun yok |
| İşletme sağlık raporu | Aynı ad | Farklı | Web'de model yalnız muayene ve hayvan sayısından metin yazar; burada tanılar, geciken işler ve arınmalar kayıtlardan listelenir, yorum yazılmaz |
| Evcil hayvan yıllık özeti | – | Farklı | Web'de servisi var, hiçbir sayfa kullanmıyor; hayvanın geçmişi Hayvanlar sayfasındadır |
| Numune etiketi | – | Farklı | Etiket yazıcısı gerektirir; numune numarası listede |
| – | Laboratuvar sonuç belgesi | Farklı | Masaüstünde eklendi |

## Teknik farklar

| Konu | Web | Masaüstü | Not |
|---|---|---|---|
| Arayüz | Blazor | WinForms + DevExpress | Föy ve görev dosyası |
| Veritabanı | SQLite | SQL Server LocalDB | Görev dosyası |
| Yabancı anahtar | Çoğu ilişkide yok | Bütün ilişkilerde var | Bütünlüğü veritabanı da korur |
| PDF | QuestPDF | XtraReports | Tek belge modeli |
| Kamera ile karekod | ZXing | USB okuyucu ya da elle giriş | Okuyucu klavye gibi yazar; GS1 ayrıştırma aynı |
| Sesli asistan, sağlık riski modeli | Var | Yok | Kullanıcı kararı |
| Asistanın kayıt yazan komutları | Var | Yok | Yanlış anlaşılan cümle kayıt değiştirmesin |
| Laboratuvar klasörü | Arka planda izlenir | Sayfa açılınca okunur | Uygulama her zaman açık değildir |
| Kod dili | Türkçe | İngilizce kod, Türkçe arayüz | Görev dosyası |
