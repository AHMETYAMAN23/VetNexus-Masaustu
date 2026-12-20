# VetNexus Web Uygulaması: Analiz

Kaynak: `./web` (GitHub `AHMETYAMAN23/VetNexusweb`, son commit `b8ed9fe`). Bu doküman yalnız koddan çıkarılmıştır;
kodda karşılığı olmayan bilgi `VARSAYIM:` ile işaretlidir.

Taranan katmanlar: `VetKlinik.Core` (entity, enum, değer nesnesi, kural, olay), `VetKlinik.Contracts` (45 servis
arayüzü, 35 DTO dosyası), `VetKlinik.Business` (36 servis, 12 validator, 12 olay işleyici, saf kural sınıfları),
`VetKlinik.DataAccess` (DbContext, 28 Fluent API konfigürasyonu, 45 migration dosyası, seed), `VetKlinik.AI`
(LLM, ML.NET, PDF raporları), `VetKlinik.Web` (25 sayfa, 48 paylaşılan bileşen, JS interop), `docs/MODULLER.md`.

Kod büyüklüğü (migration hariç): yaklaşık 43.000 satır C#/Razor.

---

## 1. Uygulamanın amacı

VetNexus, Elazığ merkezli bir **karma veteriner kliniği** (çiftlik + evcil hayvan) için yazılmış otomasyon demosudur.
Büyükbaş, küçükbaş, kanatlı partisi, at, kedi/köpek ve egzotik hayvanların kaydını; koruyucu hekimlik (aşı/parazit/test)
takvimini; randevu, muayene, tedavi, operasyon ve yatışı; üreme ve suni tohumlamayı; aşı/ilaç deposunu (lot, SKT, FEFO);
müşteri cari hesabını (borç, tahsilat, FIFO kapama, çek/senet, gider, kasa); saha (çiftlik ziyareti) planlamayı;
laboratuvar ve antibiyogram sonuçlarını; SMS/WhatsApp mesajlarını ve PDF raporlarını tek uygulamada toplar.
Yapay zeka (Gemini/Ollama/Demo) triyaj, hızlı kayıt, SOAP taslağı, taburcu talimatı ve sesli asistan için; ML.NET
hayvan risk tahmini için kullanılır.

## 2. Kullanıcı rolleri ve yetkileri

Roller (`Core/Enums/Rol.cs`): **Yönetici, Veteriner, Sekreter, Çiftçi**.

Giriş: `KimlikServisi.GirisYapAsync` `Kullanicilar` tablosunda kullanıcı adını arar, PBKDF2-SHA256 (310.000 tur,
32 bayt tuz) ile parolayı doğrular; hatalıysa "Kullanıcı adı veya parola hatalı." döner. Demo kullanıcılar
(`DemoKullanicilar`): `yonetici`/`<parola>` (Yönetici), `dr.ayse`/`<parola>` ve `dr.mehmet`/`<parola>`
(Veteriner, bir veteriner kaydına bağlı), `sekreter`/`<parola>` (Sekreter). Çiftçi rolünde demo kullanıcı yoktur.

Parola değiştirme servisi vardır (`SifreDegistirAsync`: mevcut parola doğrulanır, yeni parola en az 6 karakter);
**web arayüzünde bu ekranı açan bir sayfa yoktur**.

| Alan | Yönetici | Veteriner | Sekreter | Çiftçi |
|---|---|---|---|---|
| Tüm sayfalar (giriş zorunlu, `[Authorize]`) | ✔ | ✔ | ✔ | ✔ (menü süzülmez) |
| Ayarlar sayfası (`[Authorize(Roles="Yonetici")]`, menüde yalnız yöneticiye görünür) | ✔ | – | – | – |
| Hayvan ekle / düzenle (`KayitKurallari.Yetkiler`) | ✔ | ✔ | ✔ | – |
| Hayvanı kayıttan çıkar | ✔ | ✔ | – | – |
| Hayvanı kalıcı sil (hiç işlem görmemişse) | ✔ | – | – | – |
| Müşteri ekle / düzenle / pasifleştir (`MusteriServisi.YazabilirMi`) | ✔ | – | ✔ | – |
| Veteriner ekle / düzenle / pasifleştir (`VeterinerServisi.YoneticiMi`) | ✔ | – | – | – |
| Demo verisini sıfırla (`DemoVeriServisi`) | ✔ | – | – | – |
| Asistan: tahsilat | ✔ | – | ✔ | – |
| Asistan: tedavi, toplu aşı, tohumlama, stok girişi | ✔ | ✔ | – | – |

Diğer servislerde (randevu, muayene, stok, cari, üreme …) rol denetimi yoktur; giriş yapmış her kullanıcı kullanabilir.

## 3. Varlıklar

Ortak taban sınıflar:

- `BaseEntity`: `Id` (Guid, `Guid.CreateVersion7()`), `RowVersion` (byte[], iyimser eşzamanlılık), domain olay listesi.
- `AuditableEntity : BaseEntity`: `OlusturmaTarihi`, `OlusturanId`, `GuncellemeTarihi?`, `GuncelleyenId?`,
  `AktifMi` (varsayılan `true`). **Soft delete vardır**: `Pasiflestir()`; global sorgu filtresi `AktifMi` olan
  tablolar: Kullanıcı, Veteriner, Müşteri, İşletme, KayitliCanli (tüm hayvanlar), Randevu, SahaPlani,
  KoruyucuIslemUygulamasi, StokKalemi, EgzotikTurTanimi.

Aşağıda "zorunlu" sütunu C# tipinin null olamamasına ve validatorlara göredir. Uzunluklar Fluent API
(`HasMaxLength`) ve validatorlardan alınmıştır; belirtilmemişse sınırsız/varsayılandır.

### 3.1 Kişiler

**Kullanici** (`Kullanicilar`)
| Alan | Tip | Zorunlu | Kısıt / Varsayılan |
|---|---|---|---|
| KullaniciAdi | string | ✔ | |
| ParolaHash, ParolaTuz | byte[] | ✔ | PBKDF2-SHA256, 32 bayt |
| Rol | Rol | ✔ | |
| VeterinerId | Guid? | | veteriner kullanıcısında dolu |
| MusteriId | Guid? | | |
| SonGiris | DateTimeOffset? | | |

**Veteriner** (`Veterinerler`)
| Alan | Tip | Zorunlu | Kısıt / Varsayılan |
|---|---|---|---|
| Ad, Soyad | string | ✔ | tablo 50, validator 100 |
| DiplomaNo | string | ✔ | ≤ 50, **benzersiz** |
| Telefon | string | ✔ | `0` ile başlayan 11 hane |
| Eposta | string? | | e-posta biçimi |
| Uzmanliklar | HayvanGrubu (flags) | ✔ | en az bir alan |
| TakvimRengi | string | ✔ | `#RRGGBB`, ≤ 10, varsayılan `#1F3D2E` |
| SahayaCikarMi | bool | ✔ | varsayılan `true` |
| KullaniciId | Guid? | | |
| GunlukCalismaDakika | int | ✔ | 60–900, varsayılan 480 |

**VeterinerCalismaSaati**: VeterinerId, Gun (DayOfWeek), Baslangic, Bitis (TimeOnly; bitiş > başlangıç).
**VeterinerIzin**: VeterinerId, Aralik (Baslangic/Bitis, bitiş > başlangıç), Neden (zorunlu).

**Musteri** (soyut, TPH `Musteriler`, ayırıcı `Tur` = `Sahis` | `Kurum`)
| Alan | Tip | Zorunlu | Kısıt / Varsayılan |
|---|---|---|---|
| Telefon | string | ✔ | ≤ 20, `0` ile başlayan 11 hane |
| Eposta | string? | | ≤ 100, e-posta biçimi |
| Adres | string? | | ≤ 300 |
| VarsayilanVadeGun | int | ✔ | 0–365, varsayılan 30 |
| TercihEdilenVeterinerId | Guid? | | |
| Not | string? | | ≤ 500 |
| IletisimIzni.Sms / .WhatsApp / .OnayTarihi | bool, bool, DateTimeOffset? | | sahipli tip; yeni kanal açılınca tarih yenilenir, ikisi kapanınca silinir |

`SahisMusteri`: Ad, Soyad (≤ 100), TCKN (11 hane, benzersiz). `KurumMusteri`: Unvan (≤ 200), VergiNo (10 hane,
benzersiz), VergiDairesi?, YetkiliKisi? (≤ 100).

### 3.2 İşletme

**Isletme** (`Isletmeler`): MusteriId (✔), Ad (✔, ≤ 100), Tur (`IsletmeTuru`), IsletmeNo?, Il (✔), Ilce (✔),
Koy, Konum? (Enlem/Boylam; Türkiye sınır kutusu içinde olmalı), SorumluVeterinerId?.

### 3.3 Hayvanlar (TPH `Hayvanlar`, ayırıcı `Tip`)

`KayitliCanli` (soyut): IsletmeId?, SahipMusteriId?, IrkId?, KayitTarihi.

`Hayvan : KayitliCanli` (soyut): Cinsiyet, DogumTarihi (✔, ≤ bugün, 40 yıldan eski değil), AnneId?, BabaBogaId?,
UremeDurumu (varsayılan `Bos`), TahminiDogumTarihi?, CikisTarihi?, CikisNedeni?, Renk? (≤ 100),
AnneKupeNo? (≤ 30, küpe biçimi), OlumNedeni? (≤ 300), NakilIsletmeId?.

| Alt tip (`Tip`) | Özgü alanlar |
|---|---|
| `Buyukbas` (sığır) | KupeNo (≤ 30, `^[A-Z]{2}\d{2}-\d{4,9}$`, yeni kayıtta zorunlu), SagmalMi, Kullanim (Süt/Et/Kombine), LaktasyonNo (≥ 0) |
| `Kucukbas` | KupeNo, AltTur (Koyun/Keçi) |
| `At` | Ad, MikrocipNo? (15 hane), PasaportNo?, Kullanim (Yarış/Binicilik/Tarım/Damızlık) |
| `Evcil` (kedi/köpek) | Ad (✔, ≤ 100), EvcilTur (Kedi/Köpek), MikrocipNo? (15 hane), ResmiKayitNo?, PasaportNo?, Kisirlastirildi, KisirlastirmaTarihi?, YasamAlani (EvIçi/Bahçe/SokaklaTemaslı), Alerjiler? (≤ 300), KronikHastaliklar?, DavranisNotu? (≤ 300), Beslenme?, FotografYolu?, PetvetKayitliMi, PetvetKayitTarihi? |
| `Egzotik` | Ad (✔), EgzotikTurId (✔), Sinif, MikrocipNo?, HalkaNo? (≤ 30), DogumTarihiTahmini, CitesBelgeNo? (≤ 50), GidaAmacli, PetvetKayitliMi, PetvetKayitTarihi? |
| `Kanatli` (KanatliParti, `KayitliCanli`'dan türer) | PartiNo (✔, ≤ 50), BaslangicAdet (1–1.000.000), MevcutAdet, GirisTarihi (≤ bugün), CikisTarihi?, CikisNedeni?, GirisYasGun (0–1000), Kumes (✔, ≤ 50), UretimAmaci (Et/Yumurta/Damızlık) |

Yardımcı tablolar: **Irk** (HayvanTuru, Ad, BoyutSinifi?, DikkatNotu?, YerliIrkMi), **KiloOlcumu** (HayvanId, Tarih,
Kg — 4 ondalık, VeterinerId), **KanatliOlumKaydi** (PartiId, Tarih, Adet > 0), **SutOlcumu** (HayvanId, Tarih,
Sagim? Sabah/Akşam, Litre 0–80, 0,1 hassasiyet), **EgzotikTurTanimi** (Ad ≤ 100, Sinif, CitesKapsaminda,
PetvetKapsaminda, Takip bayrakları, GidaAmacliOlabilir, Sira), **EgzotikAyari** (UVB aralığı 30–730 gün varsayılan
180, kilo kaybı eşiği %0–50 varsayılan 10, küçük hacim eşiği 0–1 ml varsayılan 0,1), **BakimKosulu** (barınak ≤ 100,
sıcak/soğuk bölge °C, nem %0–100, UVB, beslenme ≤ 300, zemin ≤ 100), **DeriDegistirmeKaydi** (Tam/Parçalı, not ≤ 300),
**EgzotikDegerlendirme** (uygun/uygun olmayan maddeler ≤ 1000, tüy/gaga/tırnak/diş ≤ 200, not ≤ 500).

### 3.4 Klinik

| Varlık | Alanlar |
|---|---|
| **Randevu** | MusteriId ✔, HayvanId?, KanatliPartiId?, VeterinerId ✔, Zaman (Baslangic, Bitis; süre 10–480 dk, geçmiş olamaz), Sikayet ✔ ≤ 500, Aciliyet (Acil/Bugün/Normal), AiKategori?, AiGerekce?, SahaRandevusuMu, Durum (varsayılan Planlandı), IptalNedeni? |
| **Muayene** | HayvanId?, KanatliPartiId? (biri zorunlu), VeterinerId ✔, RandevuId?, Tarih, Sikayet, Bulgular, Ates?, Tani, Notlar? |
| **TedaviUygulamasi** (muayene içi) | MuayeneId, UrunId, Doz (metin), GunSayisi, UygulamaYolu (metin) |
| **TedaviKaydi** | HayvanId? / KanatliPartiId? (tam biri), Tani ✔ ≤ 200, StokKalemiId ✔, LotNo? ≤ 200, Doz > 0, DozBirimi, UygulamaYolu (IM/IV/SC/Oral/İçme suyu/Meme içi), GunSayisi 1–60, GunlukTekrar 1–6, VeterinerId ✔, BaslangicTarihi, Süt/Et/Yumurta arınma bitişleri (hesaplanır), Not? ≤ 500, KarekodPartiId? |
| **Operasyon** | HayvanId, VeterinerId, Tarih, OperasyonTuru, AnesteziYontemi, AsaSinifi (varsayılan 1), SureDk, Komplikasyon?, TaburcuTalimati?, Durum (Planlandı/Başladı/Tamamlandı), BaslamaZamani?, AcilSonradanOnam, AcilGerekce? ≤ 500, BaslatanVeterinerId? |
| **Yatis** | HayvanId, VeterinerId, Giris, Cikis?, KafesNo |
| **YatisNotu** | YatisId, Tarih, Not, Ates?, VerilenIlaclar?, VeterinerId |
| **TahlilSonucu** | HayvanId, MuayeneId?, VeterinerId, Tarih, TahlilTuru, Sonuc (özet metin), Pozitif?, EkDosyaYolu?; antibiyogramda Numune, Etken ≤ 100, Duyarliliklar (Antibiyotik ≤ 100 + S/I/R); laboratuvarda PanelId, NumuneNo ≤ 30, AlinisZamani, Kaynak, CihazAdi ≤ 100, LabDosyasiId, KritikGoruldu, Degerler (Kod ≤ 20, ParametreAdi ≤ 100, Birim ≤ 30, Deger, Isaret, referans kopyası) |
| **OnamSablonu** | OnamTuru (Operasyon/Yatış), OperasyonTuru?, RiskMetni ≤ 2000; (tür, operasyon türü) benzersiz |
| **OnamFormu** | OnamTuru, OperasyonId?/YatisId?, HayvanId, MusteriId, VeterinerId, IslemAdi ≤ 120, RiskMetni, TahminiUcretAlt ≤ Ust, AnesteziGerekli, AnesteziOnayi, ImzalayanAdi (≥ 3, ≤ 120), ImzaPng (PNG, ≤ 512 KB), ImzaZamani |
| **TaburcuTalimati** | YatisId (benzersiz), HayvanId, MusteriId, Metin ≤ 6000, KontrolTarihi?, KuralTabanli, Durum (Taslak/Onaylandı), OnaylayanVeterinerId?, OnayZamani? |
| **KritikAntibiyotik** | Ad (≤ 60, benzersiz); varsayılan Florokinolon, Seftiofur, Sefkinom, Seftriakson, Kolistin |
| **KurbanBayramiTarihi** | Yil (2000–2100, benzersiz), IlkGun |

### 3.5 Koruyucu hekimlik

**KoruyucuIslemTanimi**: Ad, IslemTuru (Aşı/Parazit/Test-Tarama/Bakım/Kontrol), HedefTur, KuralTuru
(Periyodik/YaşaBağlı/OlayaBağlı/Mevsimsel/Manuel/Kampanya), AralikGun?, MinYasGun?, MaxYasGun?, CinsiyetKosulu?,
SagmalKosulu?, TetikleyiciOlay?, GunFarki?, BaslangicAy?, BitisAy?, VarsayilanUrunId?, GerekliUzmanlik, DozNo?,
DozArasiGun?, KisirKosulu?, YasamAlaniKosulu?, BoyutKosulu?, BolgeselRisk, EgzotikSinifKosulu?, EgzotikTurKosuluId?.

**KoruyucuIslemUygulamasi**: TanimId, HayvanId?/KanatliPartiId? (tam biri), UrunId?, VeterinerId, Tarih, Doz
(`UYGULANMAYACAK` özel değeri), Sonuc?, Not?, TopluIslemId?, LotNo?.

**Urun**: Ad, UrunTuru (Aşı/İlaç/Antiparaziter), EtkenMadde?, Birim (varsayılan "doz"), GebelerdeKullanilmaz, Uretici?.

### 3.6 Finans

| Varlık | Alanlar |
|---|---|
| **CariHareket** | MusteriId, Tarih, Tur (Borç/Ödeme/İptal), Tutar (Para: tutar ≥ 0 + para birimi ≤ 3, TRY), VadeTarihi?, OdemeYontemi? (Nakit/Kart/Havale/Çek/Senet), KaynakTuru?, KaynakId?, VeterinerId?, IptalEdilenHareketId?, Aciklama, MakbuzNo? (benzersiz), TahsilEdenId? |
| **OdemeKapama** | OdemeHareketId, BorcHareketId, KapananTutar |
| **CekSenet** | OdemeHareketId (benzersiz), MusteriId, Tur (Çek/Senet), Tutar, VadeTarihi, BankaVeyaBorclu ≤ 150, SeriNo ≤ 50, Durum (Portföyde/Tahsil edildi/Karşılıksız), DurumTarihi? |
| **Gider** | Kategori (İlaç-aşı alımı/Yakıt/Kira/Personel/Diğer), Tutar, Tarih, Aciklama ≤ 300, BelgeNo? ≤ 50, OdemeYontemi (varsayılan Nakit) |
| **HizmetFiyati** | HizmetTuru (Muayene/Koruyucu/Aşı/Parazit/Tahlil/Operasyon/Yatış/Diğer/Tohumlama), TanimId?, HayvanGrubu? (boş = tüm gruplar), BirimFiyat, GecerlilikBaslangic |

### 3.7 Stok (Depo)

| Varlık | Alanlar |
|---|---|
| **StokKalemi** | Ad ✔ ≤ 150, Tur (Aşı/İlaç/Sarf/Sperma), Birim (Doz/Ml/Adet/Gram/Payet), SiseBasinaMiktar > 0 (varsayılan 1), KritikSeviye ≥ 0, UygunTurler (liste, boşsa tüm türler), UrunId?, EtkenMadde? ≤ 150, AntibiyotikMi, AntibiyotikSinifi? ≤ 100 (antibiyotikte zorunlu), SutVerendeKullanilmaz, SatisFiyati ≥ 0, ArinmaSureleri (tür başına süt/et/yumurta gün ≥ 0), Gtin? (14 hane), BogaId? (yalnız spermada, zorunlu) |
| **StokPartisi** | StokKalemiId, LotNo ✔ ≤ 50, SonKullanmaTarihi, Miktar (≥ 0), AlisFiyati ≥ 0, Tedarikci? ≤ 150, GirisTarihi, AzotTankiId?, Kanister? (1–20) |
| **StokHareketi** (silinmez) | StokKalemiId, StokPartisiId, Tur (Giriş/Uygulama/Satış/Fire/İmha/Sayım düzeltme/İade), Miktar (işaretli; giriş/iade +, sayım ±, diğerleri −), KaynakTuru? ≤ 30, KaynakId?, Tarih, KullaniciId?, Aciklama? ≤ 300 |
| **AzotTanki** | Ad ✔ ≤ 100, Konum? ≤ 150, SonDolumTarihi, KanisterSayisi 1–20 (varsayılan 6) |

### 3.8 Üreme ve tohumlama

| Varlık | Alanlar |
|---|---|
| **UremeKaydi** | HayvanId, VeterinerId, OlayTuru (Kızgınlık/Tohumlama/Gebelik muayenesi/Düşük/Kuruya çıkarma/Doğum), Tarih, Yontem?, SpermaBilgisi?, Sonuc? (Gebe/Boş/Şüpheli), DogumKolayligi?, YavruSayisi?, BagliTohumlamaId?, TedaviKaydiId?, TohumlamaYontemi?, BogaId?, StokPartisiId?, TohumlayiciId?, KizginlikZamani?, KizginlikYontemi?, TohumlamaZamani?, TohumlamaSirasi? (≥ 1), ProtokolUygulamasiId?, Not? ≤ 500 |
| **UremeParametresi** | HayvanTuru, KizginlikDongusuGun, GebelikSuresiGun, MuayeneMinGun, MuayeneMaxGun, KuruyaCikarmaGun (sığırda 30–90, varsayılan 60), DogumSonrasiBeklemeGun |
| **Boga** | Ad ✔ ≤ 100, Tur (Sığır/Koyun/Keçi/At), Irk? ≤ 100, KayitNo ✔ ≤ 50, UretimMerkezi? ≤ 150, Not? ≤ 500 |
| **Tohumlayici** | AdSoyad ✔ ≤ 100, SertifikaNo? ≤ 50, Telefon? ≤ 20 |
| **TohumlamaAyari** (tek satır) | Pencere 4–24 saat, kızgınlık kontrolü 21. gün, gebelik muayenesi 30–35. gün, azot dolum aralığı 90 gün, azot uyarı 14 gün |
| **SenkronizasyonProtokolu** + `ProtokolAdimi` | Ad ✔ ≤ 100, Aciklama? ≤ 500; adım: Sıra, Gün 0–60, Açıklama ≤ 150, ilaç + doz > 0 ya da tohumlama adımı |
| **ProtokolUygulamasi** + `ProtokolGorevi` | ProtokolId, ProtokolAdi, HayvanId, VeterinerId, BaslangicTarihi; görev: tarih, ilaç, doz, yol, tamamlandı, tedavi/üreme kaydı bağı |

### 3.9 Saha

| Varlık | Alanlar |
|---|---|
| **SahaPlani** | VeterinerId, Tarih, ToplamKm, ToplamDakika, SupheliAyriTur |
| **SahaGorevi** | SahaPlaniId?, IsletmeId, GorevTuru (Koruyucu/Üreme/Randevu/Tahsilat/Gözetim), KaynakTuru? ≤ 40, KaynakId?, CanliId?, Oncelik, Sira, TurNo, TahminiDakika, Biyoguvenlik (Temiz/İzlemede/Şüpheli), Durum (Bekliyor/Tamamlandı/Ertelendi), Aciklama? |
| **SahaAyari** (tek satır) | İşlem süreleri (aşı 2, parazit 2, test 5, bakım 10, kontrol 10, gebelik muayenesi 8, kanatlı parti 30, tahsilat 10, gözetim 20 dk; 1–240), hazırlık 10 ve biyogüvenlik 20 dk (0–120), kıvrım katsayısı 1,3 (1–3), hız 50 km/sa (10–120), azami yol oranı %40 (%10–90), klinik konumu, güne başlama 08:30 |
| **TopluIslem** | IsletmeId, TanimId, UrunId?, VeterinerId, Tarih, HayvanSayisi, BirimFiyat, GeriAlindi |

### 3.10 Mesajlaşma

| Varlık | Alanlar |
|---|---|
| **MesajSablonu** | Tur (benzersiz: aşı hatırlatma, randevu teyidi, borç hatırlatma, arınma bitti, tahlil hazır, portal bağlantısı, taburcu talimatı), Ad ≤ 100, Metin ≤ 480 |
| **GidenMesaj** | MusteriId, Kanal (SMS/WhatsApp), Alici ≤ 30, Metin ≤ 1000, Durum (Kuyrukta/Gönderildi/Hata/İzin yok), SablonTuru?, Tarih, GonderimTarihi?, HataNedeni? ≤ 200, KaynakAnahtari? ≤ 120 (benzersiz), OtomatikMi |
| **PortalErisimi** | MusteriId, AnahtarOzeti (SHA-256, ≤ 64, benzersiz), SonGecerlilik (varsayılan 90 gün, 1–365), IptalTarihi?, SonErisim? |

### 3.11 Laboratuvar

LabPaneli (Hemogram/Biyokimya/Kan gazı-elektrolit/Serbest, Ad ≤ 100), LabParametresi (PanelId + Kod ≤ 20 benzersiz,
Ad ≤ 100, Birim ≤ 30, ondalık 0–4, eş anlamlılar ≤ 300, referans aralıkları: tür, yaş grubu?, alt ≤ üst, kritik
alt/üst, kaynak ≤ 200), LabAyari (BHB eşiği, kalsiyum alt eşiği, anyon açığı toleransı, risk ağırlığı, bellek eşiği),
Numune (NumuneNo ≤ 30 benzersiz `N-yyAAgg-0001`, HayvanId, tür, alınış zamanı), LabDosyasi (Ad ≤ 260, içerik türü,
içerik özeti SHA-256 benzersiz), CihazProfili (Ad, cihaz adı, ayırıcı, numune/hasta/tarih sütunu, sütun→parametre
eşleşmeleri), GelenSonuc (dosya adı, okuma yolu/nedeni, eşleşme önerisi ve güveni, durum Bekliyor/Onaylandı/Reddedildi),
IzlenenKlasor.

### 3.12 Ortak / sistem

AsistanKaydi (sesli/yazılı asistan denetim izi), AsistanAyari (saklama 1–365 gün, keep-alive 0–1440 dk, sesli yanıt,
sağlayıcı, mod, çalışma saatleri), DemoBilgisi (demo üretim tarihi).

### 3.13 Enum listesi

Aciliyet, AltTur, AsistanModu, AtKullanimi, BiyoguvenlikSinifi, BoyutSinifi, BuyukbasKullanimi, CariIslemTuru,
CekSenetDurumu, CikisNedeni, Cinsiyet (Dişi/Erkek/Belirlenmedi — sonuncusu yalnız egzotikte), DogumKolayligi,
DuyarlilikSonucu, EgzotikSinif, EgzotikTakip, DeriDegistirmeDurumu, GebelikSonucu, GiderKategorisi, GorevDurumu,
GorevTuru, HareketTuru, HayvanGrubu (flags), HayvanTuru (Sığır/Koyun/Keçi/Tavuk/At/Kedi/Köpek/Egzotik), HizmetTuru,
IslemTuru, IsletmeTuru, KanatliUretimAmaci, KuralTuru, PanelTuru, LabKaynagi, LabIsareti, LabYasGrubu,
GelenKaynakTuru, GelenSonucDurumu, EslesmeGuveni, MesajKanali, MesajDurumu, MesajSablonTuru, NumuneTuru, OdemeYontemi,
OperasyonDurumu, OnamTuru, TaburcuTalimatDurumu, OperasyonTuru, RandevuDurumu (Planlandı/Geldi/Tamamlandı/İptal/
Gelmedi), Rol, StokTuru, StokBirimi, StokHareketTuru, SutDurumu, SagimZamani, TahlilTuru, TohumlamaYontemi,
KizginlikTespitYontemi, UremeDurumu (Boş/Tohumlandı/Gebe/Kuruda/Doğum sonrası), UremeOlayTuru, UygulamaYolu,
YasamAlani, YzSaglayici.

## 4. İlişkiler

Web kodunda varlıkların çoğu birbirine **yalnız Guid kimliğiyle** bağlıdır (navigation property ve FK kısıtı yoktur);
bütünlük servis katmanında sağlanır. Fluent API ile tanımlı gerçek FK'ler:

| İlişki | Tür | Silme davranışı |
|---|---|---|
| Veteriner → VeterinerCalismaSaati | 1-N | Cascade |
| Veteriner → VeterinerIzin | 1-N | Cascade |
| Urun → StokKalemi (`UrunId`) | 1-N | Restrict |
| Boga → StokKalemi (`BogaId`) | 1-N | Restrict |
| StokKalemi → StokPartisi | 1-N | Restrict |
| AzotTanki → StokPartisi | 1-N | Restrict |
| StokKalemi / StokPartisi → StokHareketi | 1-N | Restrict |
| StokKalemi → TedaviKaydi, StokPartisi → TedaviKaydi (`KarekodPartiId`) | 1-N | Restrict |
| Boga → UremeKaydi | 1-N | Restrict |
| Sahipli koleksiyonlar (owned) | TahlilSonucu → AntibiyotikDuyarliligi, LabDegeri; StokKalemi → StokArinmaSuresi; LabParametresi → ReferansAraligi; CihazProfili → SutunEslesmesi; SenkronizasyonProtokolu → ProtokolAdimi; ProtokolUygulamasi → ProtokolGorevi | sahibiyle birlikte silinir |

Kimlikle (FK kısıtsız) kurulan mantıksal ilişkiler: Müşteri 1-N İşletme; İşletme 1-N Hayvan/KanatliParti;
Müşteri 1-N Evcil/Egzotik hayvan (`SahipMusteriId`); Hayvan 1-N Muayene, TedaviKaydi, KoruyucuIslemUygulamasi,
UremeKaydi, KiloOlcumu, SutOlcumu, TahlilSonucu, Operasyon, Yatis; Randevu N-1 Müşteri/Veteriner/Hayvan;
Muayene 1-N TedaviUygulamasi; Yatis 1-N YatisNotu, 1-1 TaburcuTalimati; Operasyon/Yatis 1-1 OnamFormu;
CariHareket N-1 Müşteri, ödeme N-N borç (OdemeKapama ara tablosu); CariHareket 1-1 CekSenet; SahaPlani 1-N SahaGorevi;
KoruyucuIslemTanimi 1-N Uygulama; Irk 1-N Hayvan; EgzotikTurTanimi 1-N EgzotikHayvan; Hayvan (anne) 1-N Hayvan.

N-N ilişkiler: Ödeme ↔ Borç (`OdemeKapama`); StokKalemi ↔ HayvanTuru (`UygunTurler`, sütunda virgüllü liste);
Veteriner ↔ HayvanGrubu (flags).

Kayıt silme: soft delete (`AktifMi=false`); finansal kayıtlar (CariHareket, StokHareketi) asla silinmez, ters kayıtla
iptal edilir; gider pasifleştirilir; hayvan yalnız hiç işlem görmemişse ve yalnız Yönetici tarafından kalıcı silinir.

## 5. Veritabanı şeması (tablo tablo)

SQLite (isteğe bağlı SQL Server). Tüm PK'lar Guid; tüm `AuditableEntity` tablolarında `OlusturmaTarihi`,
`OlusturanId`, `GuncellemeTarihi`, `GuncelleyenId`, `AktifMi`, `RowVersion` sütunları vardır.

| Tablo | İçerik | Önemli indeks / kısıt |
|---|---|---|
| Kullanicilar | Kullanici | |
| Veterinerler | Veteriner | DiplomaNo benzersiz |
| VeterinerCalismaSaatleri, VeterinerIzinleri | | FK Cascade |
| Musteriler | TPH Şahıs/Kurum (`Tur`), IletisimIzni sütunları | |
| Isletmeler | İşletme + Konum_Enlem/Boylam | |
| Hayvanlar | TPH (`Tip`: Buyukbas, Kucukbas, At, Evcil, Kanatli, Egzotik) | |
| Irklar, KiloOlcumleri, KanatliOlumKayitlari, SutOlcumleri | | (PartiId,Tarih), (HayvanId,Tarih) |
| EgzotikTurTanimlari, EgzotikAyarlari, BakimKosullari, DeriDegistirmeKayitlari, EgzotikDegerlendirmeleri | | HayvanId |
| KoruyucuIslemTanimlari, KoruyucuIslemUygulamalari, Urunler | | |
| Randevular | Zaman_Baslangic/Bitis | (VeterinerId, AktifMi) |
| Muayeneler, TedaviUygulamalari | | |
| TedaviKayitlari | | HayvanId, KanatliPartiId, EtArinmaBitis |
| TahlilSonuclari, AntibiyotikDuyarliliklari, LabDegerleri | | (TahlilTuru,Tarih), NumuneNo, (HayvanId,Tarih) |
| KritikAntibiyotikler | | Ad benzersiz |
| KurbanBayramiTarihleri | | Yil benzersiz |
| Operasyonlar, Yatislar, YatisNotlari | | |
| OnamSablonlari, OnamFormlari, TaburcuTalimatlari | | (OnamTuru,OperasyonTuru) benzersiz; YatisId benzersiz |
| UremeParametreleri, UremeKayitlari | | (HayvanId,Tarih) |
| Bogalar, Tohumlayicilar, TohumlamaAyarlari, AzotTanklari | | KayitNo |
| SenkronizasyonProtokolleri, ProtokolAdimlari, ProtokolUygulamalari, ProtokolGorevleri | | Tarih |
| StokKalemleri, StokArinmaSureleri, StokPartileri, StokHareketleri | | Gtin; (StokKalemiId,SKT); (KaynakTuru,KaynakId); Tarih |
| HizmetFiyatlari | | |
| CariHareketler, OdemeKapamalari, CekSenetler, Giderler | | MusteriId, Tarih, MakbuzNo benzersiz; OdemeHareketId benzersiz |
| TopluIslemler, SahaPlanlari, SahaGorevleri, SahaAyarlari | | (KaynakTuru,KaynakId,CanliId) |
| MesajSablonlari, GidenMesajlar, PortalErisimleri | | Tur benzersiz; KaynakAnahtari benzersiz; AnahtarOzeti benzersiz |
| LabPanelleri, LabParametreleri, LabReferansAraliklari, LabAyarlari, Numuneler, LabDosyalari, CihazProfilleri, CihazProfiliSutunlari, GelenSonuclar, IzlenenKlasorler | | (PanelId,Kod), NumuneNo, IcerikOzeti benzersiz |
| AsistanKayitlari, AsistanAyarlari, DemoBilgileri | | Zaman |

## 6. Ekranlar

Sol menü sırası (MainLayout): Komuta Merkezi, Hayvanlar, Koruyucu Hekimlik, Randevular, Üreme, Operasyon & Yatış,
Toplu İşlem, Depo, Arınma Takvimi, Saha Planı, Risk Haritası, Antibiyogram, Laboratuvar | Müşteriler, Cari Hesap,
Mesajlar, Raporlar | Veterinerler, Ayarlar (yalnız Yönetici). Üstte kullanıcı adı, rolü ve çıkış.

| Sayfa (rota) | Amaç ve içerik | Arama / filtre | İşlemler |
|---|---|---|---|
| Giriş (`/giris`) | Kullanıcı adı + parola | – | Giriş |
| Komuta Merkezi (`/`) | Özet kartları: bugünkü randevular, gecikmiş/yaklaşan koruyucu işlemler (aşı/parazit/test/bakım), yüksek ML riski, bu hafta üreme olayları (gebelik muayenesi, tahmini doğum), yarının saha iş havuzu, depo kritik stok ve SKT, çek/senet vadeleri, azot dolumu, Kurban Bayramı et arınması kartı, laboratuvar gelen sonuç ve kritik değer ("Gördüm"), egzotik kartı | veteriner seçimi | demo sıfırla (Yönetici), ilgili sayfaya git, hızlı kayıt |
| Hayvanlar (`/hayvanlar`) | Sekmeler: Büyükbaş, Küçükbaş, Kanatlı, At, Evcil, Egzotik. Sütunlar: küpe/parti no ya da ad, tür, ırk, yaş, risk, üreme/süt durumu, kısır, PETVET, uyarılar (arınma, PETVET) | metin arama (küpe son 4–6 hane), akıllı arama (AI), pasifleri göster, küpe okut | ekle (tek / seri küpe aralığı), düzenle, kayıttan çıkar, kalıcı sil, hayvan kartı (sekmeler: Genel, Koruyucu takvim, Muayene, Tedavi, Tahlil/Lab, Üreme, Süt, Kilo, Egzotik, Yatış/Operasyon) |
| Koruyucu Hekimlik (`/koruyucu`) | Hayvan × tanım takvimi: kimlik, işlem, son uygulama, sonraki tarih, durum (gecikmiş/yaklaşan); yıllık kampanya kapsamı | işlem türü, durum, işletme, müşteri | uygula (doz, ürün), "uygulanmayacak" işaretle |
| Randevular (`/randevular`) | Haftalık veteriner takvimi | veteriner, hafta | oluştur (AI triyaj), ertele, veteriner değiştir, iptal (neden), muayeneye geç |
| Üreme (`/ureme`) | Gebe hayvanlar ve tahmini doğum, kontrol penceresi, tekrar edenler (başarısız tohumlama), kuruya ayrılacaklar, süt verimi, tohumlama kaydı, senkronizasyon, istatistikler | işletme, tarih aralığı | olay kaydet, tohumlama kaydet, kuruya ayır, protokol başlat/uygula, toplu süt girişi |
| Operasyon & Yatış (`/operasyon`) | Bugünkü operasyonlar (saat, hayvan, tür, veteriner, durum, onam), aktif yatışlar (kafes, giriş, gün), son 14 günde taburcular | tarih | operasyon ekle, onam formu (imza), başlat (acil-sonradan onam), sonuç kaydet; yatış başlat, not ekle, taburcu, taburcu talimatı |
| Toplu İşlem (`/toplu-islem`) | Bir işletmede tanımlı koruyucu işlemi birden çok hayvana uygulama sihirbazı | işletme, tanım, tür | önizle (stok yeterliliği), uygula, aynı gün geri al |
| Depo (`/depo`) | Sekmeler: Stok (kalem, tür, kullanılabilir, kritik seviye, en yakın SKT, durum rozeti), Hareketler, Sperma ve tanklar, ATS dışa aktarım | tür, durum, arama | kalem ekle/düzenle, stok girişi (karekod), fire/imha, SKT geçmiş partide imha, sayım, boğa/tank yönetimi, CSV dışa aktar |
| Arınma Takvimi (`/arinma`) | İşletme bazında arınmadaki hayvanlar (süt/et/yumurta bitişi, kalan gün), bugün bitenler; Kurban kontrolü sekmesi | işletme, tarih | süt yasağı PDF, kurban listesi PDF |
| Saha Planı (`/saha-plani`) | Veteriner + gün için işletme bazlı görev havuzu, önerilen rota, km/dk, biyogüvenlik sırası | veteriner, tarih | öneri al, işletme seç/çıkar, sırala, kaydet, saha listesi PDF |
| Risk Haritası (`/risk-haritasi`) | İlçe ve altıgen hücre bazında bölgesel risk (Leaflet harita), nedenler | ilçe, katman | saha planına ekle |
| Antibiyogram (`/antibiyogram`) | Etken × antibiyotik direnç ısı tablosu, en etkili 3 antibiyotik | ilçe, işletme, tarih, hayvan grubu | – |
| Laboratuvar (`/laboratuvar`, `/laboratuvar/dogrula/{id}`) | Gelen sonuçlar kutusu, dosya/fotoğraf yükleme, CSV sihirbazı, elle giriş; doğrulama ekranı | durum | onayla/reddet, eşleştir |
| Müşteriler (`/musteriler`) | Ad/unvan, tür, kimlik no, telefon, işletme, durum | arama, tür, pasifler | ekle/düzenle (şahıs/kurum), pasifleştir/aktifleştir, detay (işletmeler, hayvanlar, cari, portal bağlantısı) |
| İşletme (`/isletmeler/yeni`, `/isletmeler/{id}`) | İşletme formu ve detayı (hayvanlar, akılcı antibiyotik skoru) | – | ekle/düzenle, sorumlu veteriner ata |
| Cari Hesap (`/cari-hesap`) | Sekmeler: Tüm müşteriler (borç, tahsilat, bakiye, vadesi geçen, en eski borç yaşı, son tahsilat), Hareketler, Çek/Senet, Giderler, Kasa (gün sonu) + özet kartları | bakiye>0 / vadesi geçen / tümü, dönem (bugün/hafta/ay/aralık), müşteri, veteriner, işlem türü | borç / ürün satışı, tahsilat (makbuz), iptal (ters kayıt), çek/senet tahsil/karşılıksız, gider ekle/iptal, ekstre PDF, makbuz PDF, kasa PDF |
| Mesajlar (`/mesajlar`) | Giden kutusu (durum rozetleri), yeni mesaj (SMS/WhatsApp önizleme), şablonlar | durum, kanal | gönder, yeniden dene, şablon düzenle, günlük tetikleyicileri çalıştır |
| Raporlar (`/raporlar`) | PDF raporları + akılcı antibiyotik skor tablosu (işletme, ilçe, aylık/100 hayvan, kritik, antibiyogramsız, skor) | tarih, müşteri, işletme | PDF indir |
| Veterinerler (`/veterinerler`) | Ad, diploma, telefon, uzmanlık, renk, saha, durum | arama, pasifler | ekle/düzenle, çalışma saatleri, izin ekle, pasifleştir |
| Ayarlar (`/ayarlar/{sekme}`, Yönetici) | Sekmeler: Hizmet fiyatları, Koruyucu tanımlar (kampanya ayları), Irklar, Kurban Bayramı, Kritik antibiyotikler, Onam şablonları, Saha planı, Üreme, Egzotik, Laboratuvar, AI & ML, Asistan, Demo | – | ilgili tanımları düzenle |
| Portal (`/portal/{anahtar}`) | Müşteriye giriş gerektirmeyen salt okunur sayfa | – | – |
| Yetkisiz (`/yetkisiz`), Hata (`/Error`) | Bilgilendirme | – | – |

## 7. İş kuralları

### 7.1 Kayıt (müşteri, veteriner, işletme, hayvan)
- TCKN 11 hane, vergi no 10 hane, ikisi de pasifler dahil benzersiz; şahıs↔kurum türü değiştirilemez.
- Aktif evcil hayvanı ya da aktif işletmesi olan müşteri pasifleştirilemez; pasif müşteriye işletme eklenemez.
- SMS/WhatsApp izni için telefon gerekir; yeni kanal onayı tarihi yeniler.
- Veteriner diploma no benzersiz; ileri tarihli planlı randevusu olan veteriner pasifleştirilemez.
- İşletme koordinatı Türkiye sınır kutusu dışındaysa reddedilir.
- Küpe no (büyükbaş+küçükbaş), mikroçip (evcil+at), parti no benzersiz (kayıttan çıkarılmışlar dahil, nakil kaynağı hariç).
- Irk yalnız seçilen türün ırklarından; anne küpe no sistemde varsa dişi, aynı tür ve önce doğmuş olmalı.
- Düzenlemede sınıf değişmez; koyun↔keçi, kedi↔köpek değişebilir. RowVersion uyuşmazsa "Bu kayıt başka bir kullanıcı
  tarafından değiştirildi".
- Kayıttan çıkar: neden + tarih (≤ bugün, ≥ doğum/giriş); evcil/egzotikte Satış/Ölüm/Kayıp, kanatlıda
  Satış/Kesim/Ölüm, diğerlerinde + Kayıp/Nakil. Nakilde hedef işletme zorunlu ve farklı; hedefte kopya kayıt açılır,
  koruyucu geçmişi ve aktif üreme döngüsü taşınır.
- Seri ekleme: aynı önek ve hane sayısında küpe aralığı, en fazla 500; biri çakışırsa hiçbiri kaydedilmez.
- PETVET uyarısı: 6 aydan büyük ve PETVET kaydı olmayan evcil hayvan (ve PETVET kapsamındaki egzotik).
- Kanatlı ölüm adedi mevcut adetten fazla olamaz; başlangıç adedi kayıtlı ölümden az olamaz.

### 7.2 Randevu
- Süre 10–480 dk, başlangıç geçmiş olamaz, şikâyet zorunlu (≤ 500).
- Veterinerin aynı aralıkta iptal edilmemiş başka randevusu varsa reddedilir; izinli ya da çalışma saati dışındaysa
  "müsait değil veya izinli".
- Durum geçişleri: **Planlandı → İptal** (neden zorunlu), **Planlandı → Tamamlandı** (randevuya bağlı muayene
  kaydedilince). Erteleme ve veteriner değişikliği aynı çakışma/müsaitlik kontrolüyle. (`Geldi`, `Gelmedi` enum'da
  tanımlı; VARSAYIM: web kodunda bu durumlara geçiren bir işlem bulunamadı.)
- AI triyaj: aciliyet, kategori ve gerekçe önerir (Gemini/Demo).

### 7.3 Muayene, tedavi, arınma
- Muayenede hayvan ya da kanatlı parti zorunlu; kilo girilirse KiloOlcumu eklenir; muayene olayı hizmet fiyatından borç yazar.
- Tedavi: hayvan **ya da** parti; doz > 0; gün 1–60; günlük tekrar 1–6; toplam miktar = doz × tekrar × gün.
- Arınma bitişi = son uygulama günü (başlangıç + gün − 1) + ilacın o türdeki süresi; erkek hayvana süt arınması yazılmaz;
  aynı hayvanda en geç bitiş geçerlidir.
- Engeller: "süt veren hayvanda kullanılmaz" ilaç laktasyondaki hayvana yazılamaz (laktasyon: ≥ 24 ay, etçi olmayan,
  kuruda olmayan dişi sığır; ≥ 12 ay kuruda olmayan dişi koyun/keçi); yalnız ilaç seçilir; ilaç türe uygun olmalı;
  gıda hayvanında arınma süresi tanımlı olmalı; stok yetmeli.
- Tedavi stoktan FEFO ile düşer ve cariye ilacın satış fiyatından borç yazar (tek işlemde).
- Direnç uyarısı (engelleyici değil): ilçede son 12 ayda olası etkenlere karşı direnç > %50 ve ≥ 5 izolat.

### 7.4 Koruyucu takvim
- Kural türleri: Periyodik (son uygulama + aralık; hiç yoksa bugün), Yaşa bağlı (yaş penceresinde, doz serisi),
  Olaya bağlı (üreme olayı + gün farkı), Mevsimsel (ay aralığında, yılda bir), Kampanya (bir sonraki dönem; vade geçmişe
  düşmez; uygulamadan ≥ 120 gün sonra başlayan ilk dönem), Manuel (vade yok).
- Uygunluk: cinsiyet, yaş, sağmal, kısır, yaşam alanı, egzotik sınıf/tür koşulları.
- Uygulama stoktan FEFO düşer (kanatlıda mevcut adet kadar), fiyat listesinden borç yazar; "uygulanmayacak" borç/stok üretmez.
- Toplu işlem: yetersiz stok uygulamayı engeller; yalnız aynı gün geri alınabilir (borç ters kayıt, stok iade, uygulamalar pasif).

### 7.5 Cari hesap
- Borç tutarı > 0, açıklama zorunlu; tahsilat > 0; çek/senette vade (bugünden önce olamaz), banka/borçlu (≤ 150) ve
  seri no (≤ 50) zorunlu.
- FIFO: ödeme en eski vadeli açık borçtan başlayarak kapatır; iptal edilmiş hareketler hesaba katılmaz.
- İptal = ters kayıt; aynı hareket iki kez iptal edilemez; çek/senet tahsilatı yalnız karşılıksız işaretlenerek geri alınır.
- Çek/senet durumu yalnız Portföyde iken değişir (→ Tahsil edildi | Karşılıksız).
- Fiyat listesi: (hizmet türü, hayvan grubu) için önce gruba özel, yoksa genel fiyat; kanatlıda × mevcut adet; fiyat 0
  ise borç yazılmaz. Borç hayvanın cari sahibine yazılır (evcilde sahip, sürüde işletme sahibi).
- Özet: hafta pazartesi başlar; açık alacak = FIFO sonrası açık borçlar; bu ay net = tahsilat − gider.
- Yaşlandırma: 0–30, 31–60, 61–90, 90+ gün.
- Gün sonu kasa: açılış (önceki günlerin net nakdi) + giriş (nakit tahsilat) − çıkış (nakit gider + nakit tahsilat
  iptali) = kapanış.
- Makbuz no sıralı ve benzersiz.

### 7.6 Depo
- FEFO: SKT'si en yakın partiden düşülür; SKT'si geçmiş partiden düşülmez; yetmezse hiçbir şey yazılmaz
  ("… stokta yetersiz: gereken X, mevcut Y").
- Giriş: şişe adedi × şişe başına miktar ya da doğrudan miktar; SKT'si geçmiş parti ve aynı lotun farklı SKT ile girişi reddedilir.
- Fire/imha gerekçe zorunlu (≤ 300); sayım farkı ± hareket olarak yazılır; parti miktarı eksiye düşmez.
- Durum rozeti önceliği: Tükendi > Kritik (≤ kritik seviye) > SKT yaklaşıyor (30 gün) > Normal.
- Ürün satışı: miktar × birim fiyat; stok düşümü ve borç tek işlemde; borç iptalinde stok iade.

### 7.7 Operasyon, yatış, onam
- Operasyon durumu: **Planlandı → Başladı → Tamamlandı**. Başlatma imzalı onam ister; acilde "sonradan onam" gerekçesi
  ≥ 10 karakter. Başlatılmamış operasyonun sonucu kaydedilemez.
- Onam: imza (PNG), imzalayan adı (≥ 3), anestezi gerekiyorsa anestezi onayı, ücret alt ≤ üst; risk metni şablondan
  kopyalanır. Tahmini ücret: operasyonda liste fiyatı – ×1,5; yatışta 1–5 günlük ücret.
- Yatış: hayvanın tek aktif yatışı olabilir; taburcu edilmiş yatışa not eklenemez; çıkış girişten önce olamaz;
  taburcuda yatış ücreti borç yazılır.
- Taburcu talimatı: Taslak → Onaylandı; onaylı talimat değişmez; onaysız taslak PDF/SMS/portala çıkmaz. Kontrol tarihi:
  operasyonda çıkış + 10, değilse + 7 gün.

### 7.8 Üreme ve tohumlama
- Yalnız dişi tohumlanır; gebe hayvan yeniden tohumlanamaz. Durum: Boş → Tohumlandı → Gebe/Boş (muayene) → Kuruda →
  Doğum sonrası (laktasyon +1).
- Kuruya ayırma yalnız sağmal gebe inekte; planlanan tarih = beklenen doğum − kuru dönem günü; kuru dönem ilacı tedavi kaydıyla.
- Suni tohumlama: boğa zorunlu, 1 payet FEFO ile düşer, cariye "Tohumlama hizmeti" + "Sperma" iki kalem; kızgınlık
  tohumlamadan sonra olamaz; pencere dışı sarı uyarı; akrabalık (baba / anne tarafı büyükbaba) kırmızı uyarı;
  3+ başarısız tohumlama = tekrarlayan.
- Süt ölçümü: 0–80 L; ileri tarih ve 60 günden eski reddedilir; verim düşüşü: son 7 günün ortalaması önceki 7 güne göre
  > %20 düşüş (her pencerede ≥ 3 ölçüm günü).

### 7.9 Saha planı
- Tekil görev havuzu, pencere [plan − 7, plan + 14] + gecikmişler; öncelik skoru = gecikme (≤ 90) + bölge riski +
  işletme riski + yaklaşan vade (≤ 30); kapasite = veterinerin günlük dakikası; yol süresi ≤ %40; rota: biyogüvenlik
  sırası (Temiz → İzlemede → Şüpheli), en yakın komşu + 2-opt; izinli veteriner için plan kaydedilmez.

### 7.10 Mesajlar
- İletişim izni yoksa mesaj "İzin yok" doğar ve gönderilmez; şablon metni ≤ 480; doldurulamayan değişkenli metin gönderilmez.
- Günlük tetikleyiciler: yarınki koruyucu işlemler, yarınki randevular, vadesi geçen borç (7 günde bir), bugün biten arınma.
  Gönderim **simülasyondur** (`SimuleMesajGonderici`).

### 7.11 Laboratuvar ve antibiyogram
- Değer hayvanın türüne ait referansla işaretlenir; kan gazında anyon açığı = Na − (Cl + HCO3); BHB yüksek → ketozis,
  Ca düşük → hipokalsemi uyarısı; hiçbir sonuç doğrulamadan kaydedilmez.
- Antibiyogram: aynı antibiyotik iki kez girilemez; direnç oranı = R / test edilen; < 3 izolat "yetersiz veri".
- Akılcı antibiyotik skoru (son 6 ay): 3 ölçüt × 0–4 puan → A (0–2) … E (10–12).

### 7.12 Egzotik
- Doz: mg = mg/kg × gram / 1000, hacim = mg / konsantrasyon; < 0,1 ml seyreltme uyarısı; kilo kaybı ≥ %10 uyarısı;
  UVB değişimi gecikmesi; CITES belgesi eksikliği; ML risk modeli egzotiklerde yok.

### 7.13 Otomatik işlemler (domain olayları)
`HayvanKaydedildi` → koruyucu takvim; `MuayeneKaydedildi` → muayene borcu; `KoruyucuIslemUygulandi` → stok düşümü +
borç; `OperasyonKaydedildi` → operasyon borcu; `OdemeAlindi` → FIFO kapama; `TedaviKaydedildi` → stok + borç;
`TohumlamaKaydedildi` / `DogumKaydedildi` → üreme takvimi; `YatisBaslatildi`; `TopluIslemUygulandi`.

## 8. Raporlar ve istatistikler

PDF (QuestPDF, `RaporServisi`): Cari ekstre, Yaşlandırma, Tahsilat makbuzu, Gün sonu kasa, Saha listesi, İşletme sağlık
raporu (AI), Dijital aşı karnesi, Taburcu formu, Süt yasağı listesi, Kurban kontrol listesi, Reçete, Onam formu,
Taburcu talimatı, Akılcı antibiyotik raporu, Veteriner performans raporu.

Ekran istatistikleri: Komuta merkezi kartları; cari özet kartları (bugün/hafta/ay işlem ve tahsilat, açık alacak,
vadesi geçen, bu ay net); tohumlama istatistiği (boğa/tohumlayıcı başına gebelik oranı, ilk tohumlamada gebelik,
gebelik başına tohumlama, sıraya göre başarı, buzağılama aralığı); antibiyogram direnç tablosu; akılcı antibiyotik
skorları; bölgesel risk haritası; ATS CSV dışa aktarımı.

## 9. Web'e özgü kısımlar ve masaüstü karşılıkları

| Web | Masaüstü karşılığı |
|---|---|
| Cookie oturumu, antiforgery POST girişi, `ICurrentUser`/`OturumKullanicisi` (HTTP context) | Giriş formu + bellekte `Session.CurrentUser` |
| `[Authorize]`, `/yetkisiz` | Menü öğeleri ve düğmeler role göre gizlenir/pasifleşir |
| Responsive/mobil menü, CSS değişkenleri tema | Sabit sol menü + `Theme` sınıfı |
| Blazor sayfa yönlendirme | Sol menü + içerik paneline UserControl yükleme |
| SMS/WhatsApp gönderimi (zaten simülasyon) | Aynı simülasyon (giden kutusu kaydı) |
| `BackgroundService` günlük mesaj zamanlayıcısı | Elle "tetikleyicileri çalıştır" düğmesi |
| Müşteri portalı (`/portal/{anahtar}`), QR kod | Masaüstünde dış kullanıcıya sayfa sunulamaz → kapsam dışı |
| Kamera ile barkod/karekod (ZXing JS) | Elle giriş kutusu (USB barkod okuyucu klavye gibi yazar) |
| Canvas imza (`imza.js`) | WinForms `Panel` üzerine fare ile imza → PNG |
| Dosya yükleme (lab CSV/PDF/fotoğraf), izlenen klasör | `OpenFileDialog`, `FileSystemWatcher` |
| Leaflet harita (risk haritası, saha rotası) | Tablo/liste görünümü |
| Web Speech / Whisper ses, sesli asistan "Göz" | Kapsam dışı (yerel model ve mikrofon altyapısı) |
| Gemini/Ollama LLM, ML.NET risk modeli | Kapsam dışı ya da kural tabanlı karşılık (karar ADIM 2'de) |
| QuestPDF raporları | QuestPDF (masaüstünde de çalışır) |
| Serilog dosya logu | Global exception handler + dosya log |
| SQLite | SQL Server LocalDB (görev dosyası kararı) |

## 10. Belirsizlikler

- VARSAYIM: `RandevuDurumu.Geldi` ve `Gelmedi` enum'da var, web kodunda bu durumlara geçiş yapan işlem bulunamadı;
  masaüstünde de yalnız İptal ve Tamamlandı geçişleri uygulanacak.
- VARSAYIM: `Rol.Ciftci` tanımlı ama demo kullanıcısı ve ona özel ekran yok; masaüstünde Çiftçi rolüne yazma yetkisi
  verilmeyecek, yalnız okuma menüleri görünecek.
- VARSAYIM: Web'de parola değiştirme servisi var ama arayüzü yok; masaüstünde görev dosyası gereği ekran eklenecek.
- VARSAYIM: Web'de kullanıcı yönetimi ekranı yok; demo kullanıcılar koddan gelir. Masaüstünde ayrı kullanıcı yönetimi
  ekranı eklenmeyecek.
- VARSAYIM: Görev dosyası seed için `admin` / `<parola>` ister; web'in demo kullanıcıları (`yonetici`, `dr.ayse`,
  `dr.mehmet`, `sekreter`) da korunacak.
- VARSAYIM: Görev dosyası şifre için BCrypt ister; web PBKDF2 kullanır. Masaüstünde BCrypt kullanılacak (bilinçli fark).
- VARSAYIM: Görev dosyası `BaseEntity` alanlarını İngilizce (`CreatedAt`, `UpdatedAt`, `IsDeleted`) ister; web'de
  karşılıkları `OlusturmaTarihi`, `GuncellemeTarihi`, `AktifMi` (ters anlamlı). Masaüstünde `IsDeleted = !AktifMi`.
- Web'deki ilişkilerin çoğu FK kısıtsızdır; masaüstünde EF Core ile gerçek FK ve `Restrict` silme davranışı
  tanımlanacak (web şemasından bilinçli sapma, MIMARI.md'de gerekçelenecek).
- Arınma süreleri, referans aralıkları, kampanya ayları, protokol dozları web'de "demo amaçlı/örnek" olarak işaretli.
