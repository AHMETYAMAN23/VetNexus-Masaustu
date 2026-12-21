# Demo Senaryosu

Yaklaşık 10 dakika. Örnek veriyle hazırlanmıştır.

## Önce

- Uygulamayı bir kez açıp kapatın; ilk açılış veritabanını kurduğu için uzun sürer.
- Ollama çalışıyor olsun. İlk soru modeli belleğe yüklediği için yavaştır, sunumdan önce asistana bir soru sorun.
- Ollama açılmazsa sunum yine yürür: aynı düğmeler kural tabanlı çalışır ve kaynağını ekranda yazar.

## Akış

| Dakika | Ekran | Yapılacak | Söylenecek |
|---|---|---|---|
| 0–1 | Giriş, Gösterge paneli | `admin` ile girin | Klinik gününe bu özetle başlar; parola BCrypt ile saklanır |
| 1–2 | Müşteriler | Yeni müşteri: TC alanına `123` yazıp kaydedin, sonra düzeltin | Kural `Business` katmanında, arayüz yalnız hatayı gösterir |
| 2–4 | Randevular | Yeni randevu, şikayet `Köpek fare zehiri yedi, titriyor`, **Aciliyet öner** | Yapay zeka 1. Öneri kaydedilmez, kullanıcı onaylar |
| 4–5 | Muayene ve tedavi | Yeni muayene, not: `Sahibi iki gündür yemediğini söyledi. Ateş 39,8. Ketozis düşünüldü. Serum verildi.`, **Alanlara dağıt** | Yapay zeka 2. Notta olmayan sayı uyarı verir |
| 5–6 | Cari hesap | Bir müşteriden 100 TL tahsilat, makbuz | En eski borç önce kapanır |
| 6–7 | Saha planı | **Otomatik öneri** | Rota, süre ve biyogüvenlik sırası |
| 7–8 | Klinik asistanı | `En çok kimin borcu var?` | Model yalnız konuyu seçer, rakam veritabanından gelir |
| 8–9 | Raporlar | İşletme sağlık raporu, PDF olarak kaydedin | Bütün belgeler tek modelden çizilir |
| 9–10 | Visual Studio | `RegisteredAnimal.cs`, `ScheduleRules.cs`, `ServiceBase.cs` | Kalıtım, çok biçimlilik, tek yerden hata ve yetki denetimi |

## Olası sorular

- **Neden tek tabloda kalıtım?** Muayene, tedavi ve tahlil tek anahtarla bütün hayvan türlerine bağlanır.
- **Neden repository ve unit of work?** Bir tedavi stok, borç ve arınma kaydını tek işlemde yazar.
- **Yapay zeka yanılırsa?** Sonuç taslaktır; kaydeden hekimdir. Kişisel bilgi modele gitmez.
- **Kodun ne kadarı yapay zekayla yazıldı?** Raporun 7. bölümünde yazıyor.
