---
universite: FIRAT ÜNİVERSİTESİ
fakulte: TEKNOLOJİ FAKÜLTESİ
bolum: Yazılım Mühendisliği Bölümü
ders: YMH219 – NESNE TABANLI PROGRAMLAMA
alt: Dersi Proje Uygulaması ve Dokümantasyonu
proje: VetNexus: Karma Veteriner Kliniği Otomasyonu
gelistiren: "250541014 Ahmet YAMAN"
yurutuculer: "Dr. Öğr. Üyesi V. Cem BAYDOĞAN; Arş. Gör. Beyzanur DURMUŞ"
tarih: ARALIK – 2026
---

## ÖNSÖZ VE TEŞEKKÜR

Hayatım boyunca ve bu çalışma süresince desteklerini esirgemeyen ailem ve arkadaşlarıma teşekkürü bir borç bilirim. Bu
projeyi gerçekleştirme aşamasında yararlandığım her kaynağı kaynaklar kısmında bildirdiğimi taahhüt ederim.

Ahmet YAMAN

## İÇİNDEKİLER

## 1. GİRİŞ

### 1.1. Projenin Tanıtılması

VetNexus, hem kedi köpek hem de çiftlik hayvanı bakan karma bir veteriner kliniğinin günlük işlerini tek programda
toplayan bir Windows masaüstü uygulamasıdır. Büyükbaş, küçükbaş, kanatlı, at, evcil ve egzotik hayvanlar aynı programda
izlenir. Müşteri ve hayvan kaydından randevuya, muayeneden stok düşümüne ve tahsilata kadar bütün adımlar birbirine
bağlıdır: bir tedavi kaydedildiğinde ilaç stoktan düşer, müşteriye borç yazılır ve hayvanın süt ile et arınma süresi
hesaplanır.

Uygulama aynı adlı bir web demosunun masaüstü sürümüdür; kod C# ve Windows Forms için yeniden yazılmıştır.

Başlıca sayılar: 32 menü sayfası, 69 veritabanı tablosu, 15 yazdırılabilir belge, 244 otomatik test.

### 1.2. Projenin Amacı

- Derste görülen nesne tabanlı programlama kavramlarını (kapsülleme, kalıtım, çok biçimlilik, soyut sınıf, arayüz,
  generic yapılar, istisna yönetimi) gerçek bir ihtiyacı karşılayan, veritabanına bağlı ve katmanlı bir uygulamada bir
  araya getirmek.
- Kliniğin kâğıt ve tablo üzerinde yürüyen işlerini tek yerde toplamak; aşı, arınma, borç gibi tarihe bağlı işlerin
  unutulmasını engellemek.
- Yapay zekayı kullanıcının yerine karar veren değil, taslak hazırlayan ve kullanıcı onayı bekleyen bir yardımcı olarak
  kullanmak.

### 1.3. Projenin Kapsamı

| Alan | Kapsam |
|---|---|
| Kayıtlar | Müşteri, işletme, hayvan; tek tek ya da seri küpe ile ekleme, nakil ve kayıttan çıkarma |
| Klinik | Randevu takvimi, muayene, tedavi, süt/et arınma süresi, operasyon, imzalı onam, yatış, taburcu talimatı |
| Koruyucu hekimlik | Aşı ve parazit takvimi, sürüye toplu uygulama ve geri alma |
| Üreme | Tohumlama, gebelik, kuruya ayırma, senkronizasyon protokolü, süt verimi |
| Laboratuvar | Numune, cihaz CSV aktarımı, referans aralığı, antibiyogram ve direnç tablosu |
| Saha | Önceliğe ve biyogüvenliğe göre günlük rota, bölgesel risk |
| Finans ve depo | Borç, tahsilat, çek/senet, kasa, son kullanma tarihine göre stok düşümü, sperma ve azot tankı |
| Yapay zeka | Randevuda aciliyet önerisi, muayene notunu alanlara dağıtma, taburcu talimatı, klinik asistanı |
| Raporlar | 15 belge; önizleme, PDF, Excel ve yazıcı |

Kapsam dışında kalanlar: gerçek SMS/WhatsApp gönderimi (simülasyondur), saha rotasının haritada çizimi, fotoğraftan laboratuvar sonucu okuma ve
çok şubeli kullanım.

### 1.4. Kullanılacak Teknolojiler

| Alan | Teknoloji | Neden |
|---|---|---|
| Geliştirme ortamı | Visual Studio, C# 12, .NET 8 Windows Forms | Ders föyü gereği |
| Arayüz | DevExpress WinForms 26.1 | `GridControl` listelerde, `AccordionControl` menüde, `SchedulerControl` randevu takviminde, `ChartControl` grafiklerde, `XtraReport` belgelerde |
| Veritabanı | SQL Server LocalDB | Ücretsiz, Visual Studio ile gelir, kurulum paketine eklenebilir |
| Veri erişimi | Entity Framework Core 8, Code First | Tablolar sınıflardan üretilir, şema değişiklikleri migration ile izlenir |
| Yapay zeka | Ollama (yerel model) ya da Google Gemini (bulut) | `HttpClient` ile çağrılır, sağlayıcı ayar dosyasından seçilir |
| Parola saklama | BCrypt | Parolanın kendisi veritabanında durmaz |
| Test | xUnit | İş kuralları gerçek SQL Server üzerinde denenir |
| Kurulum | Inno Setup 6 | Ücretsiz, betikle tekrar tekrar derlenebilir; ders notlarında anlatılan araç |
| Sürüm kontrolü | Git, GitHub | Her modül ayrı commit |

## 2. PROJE PLANI

### 2.1. Sistemin Kullanıcıları

Her kullanıcı rolüne göre menüyü ve düğmeleri görür. Yetki denetimi yalnız arayüzde değil, iş katmanında da yapılır:
yetkisi olmayan bir kullanıcının isteği servis tarafından geri çevrilir.

Hayvan kaydını yalnız veteriner açar ve değiştirir. Küpe, ırk, doğum tarihi ve sürü bilgisi aşı, arınma ve üreme
hesaplarının temeli olduğu için bu bilgilerin yalnız hayvanı muayene eden hekim tarafından girilmesi, verinin sonradan
değiştirilmesini önler. Kilo ve ölüm kaydı gibi günlük girişler bütün klinik kullanıcılarına açıktır.

| Rol | Yapabildikleri |
|---|---|
| Yönetici | Hayvan ekleme ve düzenleme dışında her şey. Ayrıca veteriner ekleme ve düzenleme, hizmet fiyatları, ayarlar, hiç işlem görmemiş hayvanı kalıcı silme |
| Veteriner | Klinik kayıtları (randevu, muayene, tedavi, stok, cari), hayvan ekleme (tek tek ya da seri küpe ile) ve düzenleme, hayvanı kayıttan çıkarma |
| Sekreter | Klinik kayıtları, müşteri ekleme, düzenleme ve pasifleştirme |
| Üretici | Yalnız bağlı olduğu müşterinin işletmelerini, hayvanlarını, hayvanların sağlık geçmişini, aşı ve parazit takvimini, arınmadaki hayvanlarını, kliniğe borcunu ve randevularını görür. Hiçbir kaydı ekleyemez ve değiştiremez; yalnız randevu talebi gönderebilir |

Örnek veride altı kullanıcı vardır: `admin` ve `yonetici` (Yönetici), `dr.ayse` ve `dr.mehmet` (Veteriner), `sekreter`
(Sekreter) ve `uretici` (Üretici, Yılmaz Tarım A.Ş.'ye bağlı). Parolalar Bölüm 5'te verilmiştir.

Üretici hesabı için yetki iki katta denetlenir. Menüde üretici yalnız "Çiftliğim" sayfasını görür. İş katmanı da üretici
oturumundan gelen bütün okuma isteklerini reddeder; yalnız üretici servisi, sonucu o üreticinin müşteri kaydına süzerek
okuyabilir. Böylece üretici başka bir müşterinin hayvanına, borcuna ya da telefonuna hiçbir yoldan ulaşamaz.

### 2.2. GANT İş Akış Diyagramı

Takvim, projenin Git geçmişindeki commit tarihlerinden çıkarılmıştır. Analiz 20 Aralık'ta, modüllerin tamamı 21 Aralık'ta
yazıldı; 22 ve 23 Aralık kurulum paketine, Windows'ta denemeye ve rapora ayrıldı.

![Geliştirme takvimi](sema/gantt.png)

### 2.3. İşlevsel İhtiyaçlar (Olmazsa Olmazlar)

1. Kullanıcı adı ve parolayla giriş; role göre menü ve yetki.
2. Müşteri, işletme ve hayvan kaydı; hayvan türüne göre farklı alanlar (küpe, mikroçip, halka numarası, parti).
3. Veteriner takvimine göre randevu; dolu ya da mesai dışı saatte en yakın boş saatlerin önerilmesi.
4. Muayene ve tedavi kaydı; ilacın stoktan düşmesi, borcun yazılması, süt ve et arınma süresinin hesaplanması.
5. Koruyucu hekimlik takvimi: yaklaşan ve geciken aşı ve parazit uygulamaları.
6. Depo: parti ve son kullanma tarihi takibi, en yakın tarihli partiden düşüm, kritik seviye uyarısı.
7. Cari hesap: borç, tahsilat, vadesi geçen alacak, makbuz ve ekstre.
8. Her hatalı girişte alanın işaretlenmesi ve kaydın yapılmaması (doğrulama).
9. Raporların önizlenmesi ve PDF ya da Excel olarak kaydedilmesi.

### 2.4. İşlevsel Olmayan İhtiyaçlar (İlave Özellikler)

- **Yapay zeka:** randevuda şikayetten aciliyet önerisi, muayene notunun alanlara dağıtılması, taburcu talimatı taslağı,
  klinik asistanı. Model kapalıyken aynı özellikler kural tabanlı çalışır.
- **Kişisel verinin korunması:** modele gitmeden önce ad, telefon, kimlik numarası ve adres metinden çıkarılır.
- **Eşzamanlı düzenleme:** aynı kaydı iki kişi değiştirirse ikinciye uyarı verilir (`RowVersion`).
- **Veri bütünlüğü:** bir tedavinin stok, borç ve arınma kayıtları tek veritabanı işleminde yazılır; finans ve stok
  hareketleri silinmez, ters kayıtla iptal edilir.
- **Kolay kurulum:** tek bir `setup.exe`; .NET programın içinde gelir, LocalDB yoksa kurulum onu da kurar, veritabanı ilk
  açılışta kendiliğinden oluşur.
- **Güvenlik:** parolalar BCrypt ile saklanır; bağlantı dizesi ve API anahtarı repoya girmez.
- **Üretici hesabı:** üretici kendi işletmesinin bilgilerini salt okunur görür ve kliniğe randevu talebi gönderir; talep
  veteriner ya da sekreter onaylayınca kesinleşir. Kayıtlar yalnız klinikte girildiği için veriler üretici tarafından
  değiştirilemez.
- **Test edilebilirlik:** 244 otomatik test; saat ve kullanıcı arayüz üzerinden verildiği için testler bunları belirler.

### 2.5. UML Diyagramları

#### 2.5.1. Sınıf (Class) diyagramı

Varlıklardaki kalıtım: altı hayvan türü ortak bir soyut sınıftan türer, müşteri kişi ya da kurum olabilir.

![Sınıf diyagramı: varlıklar](sema/siniflar.png)

Randevu modülünün katmanlardan geçişi. Her katman yalnız altındakini kullanır; arayüz projesi `DbContext` sınıfını
göremez, kullanmaya çalışan kod derlenmez.

![Sınıf diyagramı: katmanlar ve randevu modülü](sema/katmanlar.png)

#### 2.5.2. Kullanım durumu (Use-Case) diyagramı

Ortak işler genel "Kullanıcı" aktöründedir; Veteriner, Sekreter ve Yönetici bu aktörden türer ve kendilerine özgü işleri
ekler. Yapay zeka dış sistem olarak gösterilmiştir; iki kullanım durumunu genişletir (`«extend»`).

![Kullanım durumu diyagramı](sema/kullanim.png)

#### 2.5.3. Aktivite (Activity) diyagramı

Tedavi kaydı. Doğrulama ve stok denetimi geçilince stok düşümü, borç ve arınma hesabı birlikte yapılır ve tek işlemde
kaydedilir.

![Aktivite diyagramı: tedavi kaydı](sema/aktivite.png)

#### 2.5.4. Sıralı (Sequence) diyagram

Randevu oluşturma: arayüz isteği servise iletir; servis yetkiyi, alanları ve veterinerin müsaitliğini denetler, sonra kaydı
yazar ve sonucu `Result` nesnesiyle döndürür.

![Sıralı diyagram: randevu oluşturma](sema/sirali.png)

#### 2.5.5. Etkileşim (Interaction Overview) diyagramı

Uygulamanın genel akışı: giriş, role göre süzülen menü ve sayfaların her biri ayrı bir etkileşim olarak.

![Etkileşim diyagramı](sema/etkilesim.png)

## 3. PROJE GERÇEKLEŞTİRİLMESİ

### 3.1. Modüllerin ve Tüm Formların Tasarımı

Ekran görüntüleri kurulum dosyasıyla kurulan program üzerinde, Windows 11'de (ekran ölçeği %125) alınmıştır; sonradan eklenen üretici sayfasının görüntüleri aynı bilgisayarda geliştirme derlemesinden alınmıştır.
Ekranlardaki kişi ve işletmeler örnek veridir. Ana pencerede solda gruplanmış menü, sağda seçilen sayfa durur; sayfaların
hepsi aynı düzeni izler: üstte işlem düğmeleri ve süzgeçler, ortada liste, gerekiyorsa sağda ya da altta seçili kaydın
ayrıntısı.

#### Giriş formu

Kullanıcı adı ve parola istenir. Hatalı girişte "Kullanıcı adı veya parola hatalı" uyarısı çıkar.

![Giriş formu](ekran/kurulum/k06-giris.png)

#### Genel

**Gösterge paneli.** Açılış ekranı. Üstte günün sayıları (randevu, geciken koruyucu işlem, yatan hayvan, arınmadaki hayvan,
azalan stok, açık alacak); altta günün ajandası, ilgilenilmesi gereken uyarılar, hayvan varlığı ve alacak yaşlandırma
grafiği. Bir satıra çift tıklanınca ilgili sayfa açılır.

![Gösterge paneli](ekran/formlar/01-gosterge-paneli.png)

**Raporlar.** Dönem, gün, müşteri ve işletme seçilerek klinik raporları önizlenir.

![Raporlar](ekran/formlar/02-raporlar.png)

#### Kayıtlar

**Müşteriler.** Kişi ve kurum müşteriler; altta seçili müşterinin işletmeleri, hayvanları ve hesabı. Değişiklikler yalnız
yönetici ve sekretere açıktır.

![Müşteriler](ekran/formlar/03-musteriler.png)

**İşletmeler.** Çiftlikler, işletme numarası, konum ve sorumlu veteriner; altta işletmedeki hayvanlar.

![İşletmeler](ekran/formlar/04-isletmeler.png)

**Hayvanlar.** Bütün türler tek listede. Kırmızı satırlar arınma süresi dolmamış hayvanlardır. Sağda künye, geçmiş ve
koruyucu takvim durur. "Yeni hayvan", "Seri ekle" ve "Düzenle" düğmeleri yalnız veteriner hesabında görünür.

![Hayvanlar](ekran/formlar/05-hayvanlar.png)

#### Klinik

**Randevular.** Haftalık takvim ve liste. Dolu ya da mesai dışı saat seçilirse en yakın boş saatler önerilir. Üreticinin
gönderdiği talepler "TALEP" etiketiyle sarı görünür; "Talebi onayla" düğmesiyle kesinleşir, gerekirse önce başka bir saate
alınır ya da gerekçe yazılarak reddedilir.

![Randevular](ekran/formlar/06-randevular.png)

**Muayene ve tedavi.** Bütün hayvanların muayene ve tedavi kayıtları; sağda seçili muayenenin bulguları.

![Muayene ve tedavi](ekran/formlar/07-muayene-tedavi.png)

**Arınma takvimi.** Sütü ya da eti henüz kullanılamayan hayvanlar ve kurban (kesim) öncesi et arınması kontrolü.

![Arınma takvimi](ekran/formlar/08-arinma-takvimi.png)

**Koruyucu hekimlik.** Aşı ve parazit takvimi; geciken uygulamalar kırmızıyla gösterilir.

![Koruyucu hekimlik](ekran/formlar/09-koruyucu-hekimlik.png)

**Toplu işlem.** Bir işletmedeki hayvanlara aynı koruyucu işlemi tek seferde uygulama ve gerekirse geri alma.

![Toplu işlem](ekran/formlar/10-toplu-islem.png)

**Operasyon ve yatış.** Operasyonlar, yatan hayvanlar, onam ve taburcu işlemleri.

![Operasyon ve yatış](ekran/formlar/11-operasyon-yatis.png)

**Üreme ve tohumlama.** Bekleyen üreme işleri, tohumlama ve gebelik kayıtları, senkronizasyon protokolleri.

![Üreme ve tohumlama](ekran/formlar/12-ureme-tohumlama.png)

**Süt verimi.** İşletme bazında günlük süt ölçümü girişi, süt grafiği ve verim düşüşü uyarıları.

![Süt verimi](ekran/formlar/13-sut-verimi.png)

**Antibiyogram ve direnç.** Bölgesel direnç tablosu, antibiyogram kayıtları ve işletmelerin akılcı antibiyotik skoru.

![Antibiyogram ve direnç](ekran/formlar/14-antibiyogram.png)

**Laboratuvar.** Sonuçlar, cihazdan gelenlerin onayı, numuneler ve cihaz tanımları; referans dışı değerler renklenir ve
seçili parametrenin eğilimi grafikte görülür.

![Laboratuvar](ekran/formlar/15-laboratuvar.png)

**Egzotik takip.** Egzotik hayvanların uyarıları, bakım koşulları (sıcaklık, nem, UVB) ve türe özel kayıtları.

![Egzotik takip](ekran/formlar/16-egzotik-takip.png)

#### Saha

**Saha planı.** Bekleyen saha işlerinden önceliğe göre günün rotası çıkarılır; şüpheli işletmeler biyogüvenlik için en
sona kalır.

![Saha planı](ekran/formlar/17-saha-plani.png)

**Bölgesel risk.** İlçelerin ve işletmelerin hastalık riski, puanı ve nedenleri.

![Bölgesel risk](ekran/formlar/18-bolgesel-risk.png)

#### Finans

**Cari hesap.** Müşteri bakiyeleri; altta seçili müşterinin hareketleri, ekstresi ve borç yaşlandırması.

![Cari hesap](ekran/formlar/19-cari-hesap.png)

**Hesap hareketleri.** Bütün müşterilerin borç ve tahsilat hareketleri, tarih ve türe göre süzülerek.

![Hesap hareketleri](ekran/formlar/20-hesap-hareketleri.png)

**Çek ve senetler.** Alınan çek ve senetler, vadesi ve durumu (portföyde, tahsil edildi, karşılıksız).

![Çek ve senetler](ekran/formlar/21-cek-senet.png)

**Kasa ve giderler.** Seçilen günün nakit kasası (açılış, tahsilat, gider, kapanış) ve o ayın giderleri.

![Kasa ve giderler](ekran/formlar/22-kasa-giderler.png)

#### Depo

**Depo.** Aşı, ilaç ve sarf kalemleri; sağda seçili kalemin partileri. Tükenen, kritik seviyenin altına inen ve son
kullanma tarihi yaklaşan kalemler renklenir.

![Depo](ekran/formlar/23-depo.png)

**Stok hareketleri.** Giriş, uygulama, satış, sayım ve imha hareketleri.

![Stok hareketleri](ekran/formlar/24-stok-hareketleri.png)

**Boğalar ve azot tankları.** Boğalar, azot tankları, payetlerin tanktaki yeri ve tohumlayıcılar.

![Boğalar ve azot tankları](ekran/formlar/25-bogalar-azot.png)

**ATS dışa aktarım.** Seçilen aralıktaki aşıları Bakanlık Aşı Takip Sistemi'ne aktarılacak CSV dosyasına yazar.

![ATS dışa aktarım](ekran/formlar/26-ats-disa-aktarim.png)

#### Yönetim

**Klinik asistanı.** Türkçe soru yazılır; yanıt klinik kayıtlarından gelir ve ilgili sayfa tek düğmeyle açılır. Sağda
örnek sorular durur.

![Klinik asistanı](ekran/formlar/27-klinik-asistani.png)

**Mesajlar.** Giden kutusu, günlük otomatik mesajlar (yarınki aşı ve randevu hatırlatması, borç hatırlatması, arınması biten hayvan bildirimi) ve şablonlar.

![Mesajlar](ekran/formlar/28-mesajlar.png)

**Veterinerler.** Veteriner listesi, uzmanlık alanları ve takvim rengi. Ekleme, düzenleme, çalışma saati ve izin yalnız
yöneticiye açıktır.

![Veterinerler](ekran/formlar/29-veterinerler.png)

**Hizmet fiyatları.** Muayene, aşı gibi hizmetlerin, borç kendiliğinden yazılırken kullanılan fiyatları. Yalnız yönetici
görür.

![Hizmet fiyatları](ekran/formlar/30-hizmet-fiyatlari.png)

**Ayarlar.** Yöneticinin düzenlediği süreler, eşikler ve tanım listeleri. Her değerin izin verilen aralığı yanında yazar.

![Ayarlar](ekran/formlar/31-ayarlar.png)

#### Üretici

Üretici hesabıyla giriş yapılınca menüde yalnız **Çiftliğim** sayfası görünür. Üstteki kartlarda hayvan sayısı, kliniğe
borç, geciken ve yaklaşan bakım uygulamaları ile arınmadaki hayvan sayısı yer alır.

**Hayvanlarım ve sağlık geçmişi.** Üreticinin bütün işletmelerindeki hayvanlar. Arınma süresi dolmamış hayvanlar kırmızı
görünür. Bir hayvan seçilince sağda muayene, tedavi, aşı, parazit uygulaması ve tahlil geçmişi tarih sırasıyla listelenir.

![Çiftliğim: hayvanlar ve sağlık geçmişi](ekran/formlar/33-ciftligim.png)

**Aşı ve parazit takvimi, Arınmadakiler.** Geciken uygulamalar kırmızı, bir hafta içinde yapılacaklar sarı görünür. Arınma
sekmesinde sütü, eti ya da yumurtası henüz kullanılamayan hayvanlar ve ne zamana kadar kullanılamayacakları yer alır.

**Hesabım.** Kliniğe borcun ekstresi ve açık bakiyenin vadesine göre dağılımı. Ekstre Excel'e aktarılabilir.

![Çiftliğim: hesap ekstresi](ekran/formlar/34-ciftligim-hesap.png)

**Randevularım.** Son 60 günün ve ileri tarihli randevular. "Randevu talebi" ile hayvan, gün, saat ve şikayet girilir.
Sistem işletmenin sorumlu veterinerini, o saatte dolu ise hayvanın türüne bakan başka bir boş veterineri atar. Kimse boş
değilse en yakın boş saatleri önerir. Onaylanmamış talep geri çekilebilir.

![Çiftliğim: randevular](ekran/formlar/35-ciftligim-randevu.png)

#### Kayıt pencereleri

Ekleme ve düzenleme pencereleri ortak bir soyut sınıftan (`EditDialog`) türer. Hatalı alanlar işaretlenir, imleç ilk
hataya gider ve kayıt yapılmaz.

![Doğrulama: kayıt penceresinde hatalı alanlar](ekran/05-dogrulama.png)

Yapay zeka taslağı: üstteki serbest muayene notu alttaki alanlara dağıtılır; kullanıcı düzenleyip onaylamadan hiçbir şey
kaydedilmez.

![Yapay zeka taslağı](ekran/06-yapay-zeka-taslagi.png)

### 3.2. Veritabanı Tasarımı (ER Diyagramı)

Veritabanı 69 tablodan oluşur. Şemada en önemli 24 tablo vardır; bazı ikincil bağlar okunurluk için çizilmemiştir.
Kesikli çizgi isteğe bağlı ilişkiyi gösterir.

![ER diyagramı](sema/er.png)

Öne çıkan kararlar:

- **Kalıtım tek tabloda tutulur.** Altı hayvan türü `RegisteredAnimal`, iki müşteri türü `Customer` tablosundadır; hangisi
  olduğunu bir ayırıcı sütun söyler. Böylece muayene, tedavi ve tahlil tek bir `AnimalId` ile bütün türlere bağlanır.
- **Bütün ilişkilerde yabancı anahtar vardır.** Varsayılan silme davranışı `Restrict`'tir: kullanılan bir kayıt silinemez.
- **Çoktan çoğa ilişki** ara tabloyla kurulur. Bir ödeme birden çok borcu, bir borç birden çok ödemeyle kapanabilir;
  `PaymentAllocation` hangi ödemenin hangi borcun ne kadarını kapattığını tutar.
- **Finans ve stok hareketleri silinmez.** Yanlış kayıt, ters hareketle iptal edilir.
- **Eşzamanlı değişiklik** `RowVersion` sütunuyla yakalanır.

### 3.3. Çıktılar & Raporlar

Uygulama 15 belge üretir. Her belge önce önizlenir; önizleme penceresinden PDF ya da Excel olarak kaydedilir veya
yazdırılır. Belgelerin hepsi ortak bir soyut sınıftan (`ClinicReport`) türer; başlık, klinik adı ve sayfa numarası bu
sınıftan gelir.

| Belge | Nereden alınır |
|---|---|
| Cari hesap ekstresi, alacak yaşlandırma raporu, gün sonu kasa raporu, veteriner performans raporu, akılcı antibiyotik skorları, işletme sağlık raporu, süt kullanım yasağı listesi, kurban kontrol listesi | Raporlar sayfası |
| Reçete / tedavi talimatı | Muayene ve tedavi |
| Onam formu, taburcu talimatı | Operasyon ve yatış |
| Aşı karnesi | Hayvanlar |
| Laboratuvar sonuç raporu | Laboratuvar |
| Tahsilat makbuzu | Cari hesap |
| Saha listesi | Saha planı |

Örnek: alacak yaşlandırma raporunun önizlemesi. Bu raporun PDF çıktısı proje klasöründe
`docs/ornek-cikti/alacak-yaslandirma-raporu.pdf` olarak teslim edilmiştir.

![Rapor önizleme ve PDF olarak kaydetme](ekran/formlar/32-rapor-onizleme.png)

## 4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER

### 4.1. Proje planında yapılması planlanmış ancak eksik kalan modüllerin listesi

- **SMS ve WhatsApp gönderimi:** mesajlar oluşturulur ve giden kutusuna yazılır, ancak gerçek bir servise gönderilmez
  (simülasyon).
- **Harita:** bölgesel risk, ilçe tablosunun yanında Elazığ haritasında gösterilir (zemin için internet gerekir); saha planı ise sıralı liste olarak kalır.
- **Fotoğraftan laboratuvar sonucu okuma:** sonuçlar cihazın CSV dosyasından ya da elle girilir.
- **Üretici hesabı açma ekranı:** örnek veride bir üretici hesabı (`uretici`) hazır gelir, ancak yeni üretici hesabını
  program içinden açan bir ekran yapılmadı.
- **DevExpress lisansı:** projede kullanılan DevExpress sürümü deneme lisansıyla derlendi. Program açılışta DevExpress'in
  deneme penceresini gösterir ve belgelerin altında "For evaluation purposes only" yazısı çıkar.

### 4.2. Projeye eklenmesi içeriği zenginleştirecek modüllerin listesi

- Gerçek SMS/WhatsApp sağlayıcısıyla bağlantı ve randevu hatırlatma.
- Harita üzerinde saha rotası (ör. OpenStreetMap).
- Çok şubeli klinik ve şubeler arası stok aktarımı.
- Üretici sayfasının web ya da mobil sürümü: üretici bugün kliniğin bilgisayarındaki programdan giriş yapar; kendi
  çiftliğinden bağlanabilmesi için verinin sunucuda tutulması gerekir.
- Laboratuvar cihazlarıyla doğrudan (seri port / HL7) bağlantı.
- Otomatik veritabanı yedeği ve geri yükleme ekranı.
- Kod imzalama sertifikası: kurulum dosyasının Windows Akıllı Uygulama Denetimi açık bilgisayarlarda da çalışması için.

## 5. PROJE TESLİM

Proje, kaynak kodlarla birlikte tek bir kurulum dosyası olarak teslim edilmiştir.

| Teslim edilen | Açıklama |
|---|---|
| `VetNexus-Kurulum-1.0.0.exe` | Kurulum dosyası (yaklaşık 160 MB). Programı, .NET 8'i ve gerekirse SQL Server LocalDB'yi kurar |
| Kaynak kod | `desktop/` klasörü ve `VetNexus.sln`; depo: https://github.com/AHMETYAMAN23/VetNexus-Masaustu |
| Kurulum betiği | `kurulum/VetNexus.iss` (Inno Setup) ve onu derleyen `kurulum/derle.ps1` |
| Örnek PDF çıktısı | `docs/ornek-cikti/alacak-yaslandirma-raporu.pdf` |

### 5.1. Kurulum dosyasının nasıl hazırlandığı

Ders notlarındaki Inno Setup yöntemi izlendi; .NET Framework kurulumunu `[Run]` bölümüne eklemek yerine günümüzdeki
karşılıkları kullanıldı:

1. **Program kendi .NET'iyle derlenir:** `dotnet publish -c Release -r win-x64 --self-contained true`. Hedef bilgisayarda
   .NET kurulu olması gerekmez.
2. **Veritabanı sunucusu kuruluma eklenir:** Microsoft'un SQL Server Express LocalDB kurulum dosyası (`SqlLocalDB.msi`)
   pakete konur. `[Run]` bölümünde, bilgisayarda LocalDB yoksa sessizce kurulur; varsa atlanır.
3. **Ayar dosyası kuruluma özeldir:** LocalDB bağlantısı ve demo parolaları içerir. Geliştiricinin kendi ayar dosyası
   (API anahtarı içerebilir) yayına hiç girmez.
4. Betik `kurulum/derle.ps1` ile derlenir; çıktı `kurulum/cikti/VetNexus-Kurulum-1.0.0.exe` dosyasıdır.

### 5.2. Kurulum adımları

**1. Kurulum dosyasını çalıştırın.** `VetNexus-Kurulum-1.0.0.exe` dosyasına çift tıklayın. Windows yönetici onayı ister;
**Evet** deyin.

**2. Bilgiler.** Kurulumun ne yapacağı ve giriş bilgileri gösterilir. **Sonraki**'ye tıklayın.

![Kurulum: bilgiler](ekran/kurulum/k01-bilgi.png)

**3. Kurulum konumu.** Varsayılan klasör `C:\Program Files\VetNexus`'tur; istenirse **Göz at** ile değiştirilir. (Görüntü,
yönetici onayı istemeyen deneme derlemesinden alındığı için kullanıcı klasörünü gösteriyor.)

![Kurulum: konum seçimi](ekran/kurulum/k02-klasor.png)

**4. Ek işlemler.** Masaüstü kısayolu isteğe bağlıdır.

![Kurulum: ek işlemler](ekran/kurulum/k03-islemler.png)

**5. Kurulmaya hazır.** Seçimler özetlenir. **Kur**'a tıklayın. Bilgisayarda LocalDB yoksa bu adımda o da kurulur; bu bir
iki dakika sürebilir.

![Kurulum: kurulmaya hazır](ekran/kurulum/k04-hazir.png)

**6. Tamamlandı.** "VetNexus uygulamasını çalıştır" işaretliyken **Bitti**'ye tıklayın.

![Kurulum: tamamlandı](ekran/kurulum/k05-son.png)

**7. İlk açılış.** DevExpress'in deneme penceresi çıkarsa kapatın. Veritabanı ilk açılışta kendiliğinden kurulur ve örnek
veri yüklenir; bu bir iki dakika sürebilir. Ardından giriş formu açılır.

![DevExpress deneme penceresi](ekran/kurulum/k07-devexpress.png)

**8. Giriş.** Aşağıdaki kullanıcılardan biriyle giriş yapın.

| Kullanıcı adı | Rol | Parola |
|---|---|---|
| `admin` | Yönetici | `Admin123` |
| `yonetici` | Yönetici | `Demo123` |
| `dr.ayse`, `dr.mehmet` | Veteriner | `Demo123` |
| `sekreter` | Sekreter | `Demo123` |
| `uretici` | Üretici | `Demo123` |

### 5.3. Kurulumla ilgili notlar

- **Sistem gereksinimi:** Windows 10 ya da 11, 64 bit, yaklaşık 300 MB boş alan.
- **Windows Akıllı Uygulama Denetimi:** Bu koruma açık olan bilgisayarlarda, dijital imzası olmayan programlar
  engellenir. Kurulum dosyası imzalı olmadığı için bu bilgisayarlarda çalışmaz. Koruma Windows Güvenliği → Uygulama ve
  tarayıcı denetimi → Akıllı Uygulama Denetimi sayfasından kapatılabilir.
- **Kaldırma:** Ayarlar → Uygulamalar listesinden ya da Başlat menüsündeki "VetNexus uygulamasını kaldır" kısayoluyla. Veritabanı
  kaldırma sırasında silinmez.
- **Yapay zeka:** Kurulumda yapay zeka kapalı gelir; özellikler kural tabanlı çalışır. Ollama kuruluysa
  `C:\Program Files\VetNexus\appsettings.json` dosyasında `Ai:Provider` değeri `Ollama` yapılarak açılır.
- **Denendiği ortam:** Windows 11 26H2. Teslim edilen kurulum dosyası programı `C:\Program Files\VetNexus` klasörüne
  kurdu ve program buradan açıldı. Yönetici onayı istemeyen deneme derlemesiyle ayrıca kurma, kaldırma ve yeniden kurma
  denendi; veritabanı ilk açılışta kendiliğinden kuruldu. LocalDB'nin kurulum tarafından kurulduğu adım denenemedi,
  çünkü bu bilgisayarda LocalDB zaten kuruluydu; teslimden önce temiz bir bilgisayarda denenmesi önerilir.
- **Yapılan denemeler:** 244 otomatik testin hepsi geçti. Ayrıca bir deneme programı Yönetici, Veteriner, Sekreter ve
  Üretici rolleriyle sırayla giriş yaptı; her rolün menüsündeki bütün sayfaları açtı, bütün sekmeleri gezdi ve görünen her düğmeye
  bastı (yaklaşık 390 düğme, 290 pencere). Açılan kayıt pencerelerinde boş kayıt denendi, onay sorularına hem "Hayır" hem
  "Evet" dendi. Hiçbir denemede beklenmeyen hata çıkmadı; yapılamayan işlemlerde (ör. işlem görmüş hayvanı silmek)
  program nedenini açıklayan bir uyarı gösterdi.

## 6. SONUÇ

### 6.1. Projenin genel değerlendirmesi (artıları, eksileri, tercih edilme sebebi)

Klinik işlerinin kayıttan tahsilata bütün halkaları çalışır durumdadır ve 244 otomatik testle denetlenir. Katmanlı yapı en
çok sonradan eklenen özelliklerde işe yaradı: randevuya aciliyet önerisi eklenirken veritabanına ve öteki modüllere
dokunulmadı.

**Artıları**

- Bir işlemin bütün sonuçları (stok, borç, arınma) tek işlemde ve tutarlı yazılır.
- Hayvan türleri arasındaki fark `if` zincirleriyle değil, kalıtım ve ezilen yöntemlerle çözüldü.
- Yapay zeka kapalıyken de bütün özellikler çalışır; model hiçbir kaydı kullanıcı onayı olmadan yazamaz.
- Tek dosyalık kurulum; hedef bilgisayarda .NET ya da SQL Server bilgisi gerekmez.

**Eksileri**

- DevExpress deneme lisansı: açılışta deneme penceresi ve belgelerde deneme yazısı.
- Kurulum dosyası imzasız; Akıllı Uygulama Denetimi açık bilgisayarlarda engellenir.
- SMS ve fotoğraftan okuma simülasyon düzeyinde kaldı; saha rotası haritada değil listede.

**Tercih edilme sebebi.** Karma klinikler hem evcil hem çiftlik hayvanına bakar; piyasadaki programların çoğu bunlardan
yalnız birine göre tasarlanmıştır. VetNexus arınma süresi, sürüye toplu aşı, tohumlama ve saha rotası gibi çiftlik
işlerini evcil hayvan kliniğinin randevu ve muayene akışıyla aynı programda toplar.

**Karşılaşılan zorluklar ve çözümler**

| Zorluk | Çözüm |
|---|---|
| Altı hayvan türünün hem ortak hem kendine özgü alanları var | Soyut sınıftan türetme ve tek tabloda saklama |
| Bir tedavi aynı anda stok, borç ve arınma kaydı üretir | Hepsi tek veritabanı işleminde yazılır; biri başarısız olursa hiçbiri kalmaz |
| Stoktan hangi partinin düşeceği | Son kullanma tarihi en yakın olan önce düşer, tarihi geçmiş olan kullanılmaz |
| Yapay zeka notta olmayan sayı yazabilir | Taslaktaki sayılar notla karşılaştırılır, fazlası uyarı olarak gösterilir |
| Geliştirme bilgisayarında Akıllı Uygulama Denetimi imzasız programı engelledi | Geliştirme sırasında ekranlar Docker içinde Wine ile denendi; teslimden önce koruma kapatılarak program Windows'ta doğrudan kuruldu ve denendi |
| Windows'ta ilk denemede iki hata bulundu: süt verimi grafiği boşken yeniden çizilince hata veriyordu; %125 ekran ölçeğinde tarih kutuları dar kalıyordu | Grafik serisi artık gizlenmiyor; süzgeç genişlikleri ekran ölçeğine göre büyütülüyor |
| Parola ve anahtarların repoya girmemesi | `appsettings.json` repoya ve kurulum paketine alınmaz; kurulum kendi ayar dosyasını koyar |

### 6.2. Projenin geliştirme süresi boyunca bana katkısı

Bu proje, derste ayrı ayrı gördüğüm nesne tabanlı programlama kavramlarını tek bir uygulamada birlikte kullanmamı
sağladı. Soyut sınıf, kalıtım ve çok biçimliliğin altı farklı hayvan türünü tek bir yapıda toplarken ne kadar işe
yaradığını, arayüzlerin ise katmanları birbirinden ayırırken neden gerekli olduğunu uygulamada gördüm.

- **Katmanlı mimari:** Arayüz, iş kuralları ve veri erişimini ayrı projelere bölmeyi; bir katmanı değiştirirken ötekilere
  dokunmadan ilerlemeyi öğrendim.
- **Veritabanı:** Entity Framework Core ile Code First yaklaşımını, ilişkileri, migration'ları ve birden çok kaydın tek
  işlemde (transaction) yazılmasını uyguladım.
- **Arayüz bileşenleri:** DevExpress'in tablo, takvim, grafik ve rapor bileşenleriyle çalıştım; raporları PDF ve Excel
  olarak dışa aktarmayı öğrendim.
- **Test:** İş kurallarını otomatik testlerle denetlemenin, sonradan yapılan değişikliklerde hataları erkenden
  yakaladığını gördüm.
- **Teslim:** Programı kendi .NET'iyle yayımlamayı, Inno Setup ile kurulum dosyası hazırlamayı ve programı başka bir
  bilgisayarda çalışacak hale getirmeyi öğrendim.
- **Yapay zeka:** Yapay zekayı kullanıcının yerine karar vermeyen, taslak hazırlayıp onay bekleyen bir yardımcı olarak
  tasarlamayı ve kişisel verileri modele göndermeden önce temizlemeyi öğrendim.

**Yapay zeka araçlarının kullanımı.** Bu proje geliştirilirken Claude Code (Anthropic) kullanıldı. Kodun, testlerin,
kurulum betiğinin ve belgelerin büyük bölümü bu araçla yazıldı; commit mesajlarında ortak yazar olarak görünür. Projenin
konusunu, kapsamını ve modüllerini ben belirledim; aracın ürettiklerini çalıştırıp denedim, kurulumu kendi bilgisayarımda
yaptım ve gerekli düzeltmeleri istedim. Uygulamanın içindeki yapay zeka özellikleri ise Ollama ve Gemini'yi çağırır.

## 7. KAYNAKLAR

- Microsoft, Entity Framework Core belgeleri: https://learn.microsoft.com/ef/core
- Microsoft, Windows Forms belgeleri: https://learn.microsoft.com/dotnet/desktop/winforms
- Microsoft, .NET uygulama yayımlama (self-contained): https://learn.microsoft.com/dotnet/core/deploying
- Microsoft, SQL Server Express LocalDB: https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb
- DevExpress WinForms belgeleri: https://docs.devexpress.com/WindowsForms
- Inno Setup belgeleri: https://jrsoftware.org/ishelp
- Ollama: https://ollama.com
- YMH219 Nesne Tabanlı Programlama ders notları: "C#'da Setup Hazırlama" (Inno Setup ve Install Creator) bölümü
- VetNexus web demosu: https://github.com/AHMETYAMAN23/VetNexusweb
- Proje deposu: https://github.com/AHMETYAMAN23/VetNexus-Masaustu
