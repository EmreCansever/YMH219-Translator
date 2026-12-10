# YMH219 - Çok Dilli Sözlük ve Çeviri Uygulaması (API)

Kullanıcının yazdığı metni seçtiği dile çeviren Windows Forms uygulaması. Çeviri, **HttpClient** ile bir web servisine
(**MyMemory Translation API**) **asenkron** istek gönderilerek yapılır; servisten dönen **JSON** cevabı
`System.Text.Json` ile çözümlenir. İstek sürerken arayüz donmaz; ağ veya servis hatalarında uygulama kapanmadan
anlaşılır bir mesaj gösterilir.

> Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi.

## Kullanılan Teknolojiler / NuGet Paketleri

| Teknoloji | Kullanım amacı |
|---|---|
| C# / .NET 10 (`net10.0-windows`) | Uygulama dili ve çalışma zamanı |
| Windows Forms | Arayüz: TextBox, ComboBox, Button, ListView, ProgressBar |
| `System.Net.Http.HttpClient` | Web API'ye GET isteği (15 sn zaman aşımı, iptal desteği) |
| `async` / `await`, `CancellationToken` | İstek sırasında arayüzün donmaması, isteği iptal edebilme |
| `System.Text.Json` (`JsonDocument`, `JsonSerializer`) | API cevabını çözümleme, geçmişi JSON olarak saklama |
| **NuGet: `System.Speech` 10.0.0** | Çevrilen metni sesli okutma (isteğe bağlı geliştirme) |

### Tercih edilen API: MyMemory (ücretsiz, anahtarsız)

- Adres: `GET https://api.mymemory.translated.net/get?q=<metin>&langpair=<kaynak>|<hedef>`
- Örnek cevap (özet): `{ "responseData": { "translatedText": "Hello world", "match": 0.85 }, "responseStatus": 200, ... }`
- **API anahtarı gerektirmez**; bu nedenle depoda hiçbir anahtar/gizli bilgi bulunmaz.
- Ücretsiz kullanımda istek başına ~500 karakter ve günlük kullanım sınırı vardır (uygulama bunları kontrol eder ve bildirir).

## Proje Yapısı

```
YMH219-Translator/
├── Translator.sln
└── Translator/
    ├── Program.cs
    ├── AnaForm.cs                   → Arayüz: dil seçimi, metin kutuları, butonlar, geçmiş listesi, durum çubuğu
    ├── Models/
    │   ├── Dil.cs                   → Dil kodu/adı + hazır dil listesi (14 dil)
    │   └── CeviriKaydi.cs           → Bir çeviri: zaman, diller, kaynak metin, çeviri, eşleşme oranı
    └── Services/
        ├── ICeviriServisi.cs        → Çeviri sağlayıcısı arayüzü (başka bir API eklemeyi kolaylaştırır)
        ├── CeviriServisi.cs         → MyMemory API çağrısı (HttpClient + async) ve JSON çözümleme
        ├── CeviriHatasi.cs          → Kullanıcıya gösterilebilir mesaj taşıyan özel hata sınıfı + hata türleri
        ├── GecmisDeposu.cs          → Çeviri geçmişi: JSON'a kaydet/yükle, TXT'ye aktar
        └── Seslendirici.cs          → System.Speech ile sesli okuma
```

Arayüz yalnızca `ICeviriServisi` arayüzünü tanır; çeviri mantığı tamamen `CeviriServisi` sınıfında kapsüllenmiştir.
Servis, alt seviyedeki teknik hataları (`HttpRequestException`, `TaskCanceledException`, `JsonException`)
yakalayıp **`CeviriHatasi`** (türü: bağlantı yok, zaman aşımı, kota, servis hatası, geçersiz girdi/cevap) olarak arayüze iletir.

## Kurulum ve Çalıştırma

1. Gereksinim: Windows 10/11, **Visual Studio 2026** (".NET masaüstü geliştirme" iş yükü) veya .NET 10 SDK, **internet bağlantısı**.
2. Depoyu klonlayın:
   ```bash
   git clone https://github.com/EmreCansever/YMH219-Translator.git
   ```
3. `Translator.sln` dosyasını açın ve **Ctrl+F5** ile çalıştırın (NuGet paketi otomatik geri yüklenir).
4. Kaynak ve hedef dili seçin, metni yazın ve **Çevir**'e basın (veya **Ctrl+Enter**).

Komut satırından: `dotnet run --project Translator`

API anahtarı veya ek ayar gerekmez.

## Temel Özellikler

- **Kaynak / hedef dil seçimi:** hazır listeden 14 dil (Türkçe, İngilizce, Almanca, Fransızca, İspanyolca, İtalyanca,
  Portekizce, Felemenkçe, Rusça, Arapça, Japonca, Korece, Çince, Azerbaycanca).
- **⇄ Takas butonu:** dilleri ve metinleri yer değiştirir.
- **Asenkron çeviri:** istek sürerken arayüz donmaz, bekleme çubuğu gösterilir; istek **İptal** edilebilir.
- **Eşleşme oranı:** servisin bildirdiği kalite/eşleşme yüzdesi gösterilir.
- **Karakter sayacı:** 500 karakter sınırı canlı olarak gösterilir.
- **Çeviri geçmişi** (isteğe bağlı geliştirme): her çeviri zaman ve dil çiftiyle listelenir; bir satır seçilince metinler
  yukarı yüklenir. Geçmiş `%LocalAppData%\YMH219-Translator\gecmis.json` dosyasında saklanır, uygulama açılışta yükler.
- **Geçmişi TXT dosyasına aktarma** (isteğe bağlı geliştirme) ve geçmişi temizleme.
- **Çeviriyi panoya kopyalama.**
- **Sesli okuma** (isteğe bağlı geliştirme): hedef dile uygun Windows sesi seçilir; yoksa kullanıcıya sorulur.
- **Renkli durum çubuğu:** bekleniyor (sarı), başarılı (yeşil), hata (kırmızı).
- **Hata yönetimi:** boş/uzun metin, aynı kaynak-hedef dil, internet yok, zaman aşımı (15 sn), HTTP hata kodları,
  günlük kota, bozuk JSON ve geçmiş dosyası okuma/yazma hataları ayrı ayrı yakalanır; uygulama kapanmaz.

## Ekran Görüntüleri

**Türkçe → İngilizce çeviri ve çeviri geçmişi**

![Çeviri ve geçmiş](docs/screenshots/01-ceviri-ve-gecmis.png)

**İnternet bağlantısı kapalıyken çeviri denemesi — zaman aşımı mesajı (uygulama kapanmıyor)**

![Çevrimdışı hata](docs/screenshots/02-cevrimdisi-hata.png)

**Uygulama yeniden açıldığında geçmiş yüklenir; seçilen kayıt metin kutularına gelir**

![Geçmişten yükleme](docs/screenshots/03-gecmisten-yukleme.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- MyMemory'nin ücretsiz sürümünde istek başına ~500 karakter ve günlük kelime sınırı vardır; sınır dolunca uygulama uyarır.
- Çeviri kalitesi servise bağlıdır; MyMemory insan çevirisi hafızası + makine çevirisi kullanır, bazı cümleler birebir çevrilebilir.
- Otomatik dil algılama yoktur; kaynak dil kullanıcı tarafından seçilir.
- Sesli okuma, yalnızca Windows'ta ilgili dil için yüklü bir ses varsa o dilin aksanıyla yapılır.
- Çevrimdışı durumda Windows bağlantıyı hemen reddetmezse hata 15 saniyelik zaman aşımıyla bildirilir.
- Geliştirme fikirleri: anahtarlı bir servis (DeepL / Azure Translator) için ikinci `ICeviriServisi` uygulaması
  (anahtar yerel ayar dosyasında, `.gitignore` ile hariç), otomatik dil algılama, sözlük modu (kelime anlamları).

## Öğrenci

- **Ad Soyad:** Emre Cansever
- **Öğrenci No:** 250541060
- **Ders:** Nesne Tabanlı Programlama (YMH 219)
