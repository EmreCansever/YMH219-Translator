using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text.Json;
using Translator.Models;

namespace Translator.Services
{
    /// <summary>
    /// MyMemory (https://mymemory.translated.net) ücretsiz ve anahtarsız çeviri API'si ile çeviri yapar.
    /// İstek: GET https://api.mymemory.translated.net/get?q=METIN&amp;langpair=tr|en
    /// Cevap (özet): { "responseData": { "translatedText": "...", "match": 0.98 }, "responseStatus": 200, ... }
    /// </summary>
    public class CeviriServisi : ICeviriServisi
    {
        private const string TemelAdres = "https://api.mymemory.translated.net/get";

        // HttpClient uygulama boyunca tek örnek olarak kullanılır (her istekte yeni nesne soket tüketir).
        private static readonly HttpClient Istemci = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };

        public string ServisAdi => "MyMemory Translation API";

        /// <summary>MyMemory ücretsiz kullanımda istek başına ~500 bayt sınırı uygular.</summary>
        public int AzamiKarakter => 500;

        public async Task<CeviriKaydi> CevirAsync(string metin, string kaynakDil, string hedefDil, CancellationToken iptal = default)
        {
            metin = (metin ?? "").Trim();
            GirdiyiDogrula(metin, kaynakDil, hedefDil);

            string adres = $"{TemelAdres}?q={Uri.EscapeDataString(metin)}&langpair={Uri.EscapeDataString(kaynakDil)}|{Uri.EscapeDataString(hedefDil)}";

            string json;
            try
            {
                using HttpResponseMessage cevap = await Istemci.GetAsync(adres, iptal);
                if (cevap.StatusCode == HttpStatusCode.TooManyRequests)
                    throw new CeviriHatasi(CeviriHataTuru.KotaDoldu, "Çeviri servisi çok fazla istek aldı. Lütfen biraz bekleyip tekrar deneyin.");
                if (!cevap.IsSuccessStatusCode)
                    throw new CeviriHatasi(CeviriHataTuru.ServisHatasi,
                        $"Çeviri servisi hata döndürdü (HTTP {(int)cevap.StatusCode} {cevap.ReasonPhrase}). Daha sonra tekrar deneyin.");
                json = await cevap.Content.ReadAsStringAsync(iptal);
            }
            catch (OperationCanceledException) when (iptal.IsCancellationRequested)
            {
                throw;
            }
            catch (TaskCanceledException ex)
            {
                throw new CeviriHatasi(CeviriHataTuru.ZamanAsimi,
                    "Çeviri servisi zamanında yanıt vermedi (15 sn). İnternet bağlantınızı kontrol edip tekrar deneyin.", ex);
            }
            catch (HttpRequestException ex)
            {
                bool dnsYok = ex.InnerException is SocketException se &&
                              (se.SocketErrorCode == SocketError.HostNotFound || se.SocketErrorCode == SocketError.NoData ||
                               se.SocketErrorCode == SocketError.TryAgain);
                string mesaj = dnsYok || ex.HttpRequestError == HttpRequestError.NameResolutionError
                    ? "İnternet bağlantısı yok gibi görünüyor: çeviri servisinin adresi çözümlenemedi.\nBağlantınızı kontrol edip tekrar deneyin."
                    : "Çeviri servisine bağlanılamadı. İnternet bağlantınızı veya güvenlik duvarını kontrol edip tekrar deneyin.";
                throw new CeviriHatasi(CeviriHataTuru.BaglantiYok, mesaj, ex);
            }

            return CevabiCozumle(json, metin, kaynakDil, hedefDil);
        }

        private void GirdiyiDogrula(string metin, string kaynakDil, string hedefDil)
        {
            if (metin.Length == 0)
                throw new CeviriHatasi(CeviriHataTuru.GecersizGirdi, "Çevrilecek bir metin yazın.");
            if (metin.Length > AzamiKarakter)
                throw new CeviriHatasi(CeviriHataTuru.GecersizGirdi,
                    $"Metin çok uzun ({metin.Length} karakter). Ücretsiz servis en fazla {AzamiKarakter} karakter kabul eder.");
            if (string.IsNullOrWhiteSpace(kaynakDil) || string.IsNullOrWhiteSpace(hedefDil))
                throw new CeviriHatasi(CeviriHataTuru.GecersizGirdi, "Kaynak ve hedef dili seçin.");
            if (string.Equals(kaynakDil, hedefDil, StringComparison.OrdinalIgnoreCase))
                throw new CeviriHatasi(CeviriHataTuru.GecersizGirdi, "Kaynak ve hedef dil aynı olamaz.");
        }

        /// <summary>MyMemory JSON cevabını System.Text.Json ile çözümler.</summary>
        private static CeviriKaydi CevabiCozumle(string json, string metin, string kaynakDil, string hedefDil)
        {
            try
            {
                using JsonDocument belge = JsonDocument.Parse(json);
                JsonElement kok = belge.RootElement;

                int durum = SayiOku(kok, "responseStatus") is double d ? (int)d : 0;
                string ayrinti = kok.TryGetProperty("responseDetails", out JsonElement det) && det.ValueKind == JsonValueKind.String
                    ? det.GetString() ?? "" : "";

                if (!kok.TryGetProperty("responseData", out JsonElement veri) || veri.ValueKind != JsonValueKind.Object)
                    throw new CeviriHatasi(CeviriHataTuru.GecersizCevap, "Çeviri servisinden beklenmeyen bir cevap geldi.");

                string ceviri = veri.TryGetProperty("translatedText", out JsonElement t) && t.ValueKind == JsonValueKind.String
                    ? t.GetString() ?? "" : "";

                if (durum == 429 || ceviri.StartsWith("MYMEMORY WARNING", StringComparison.OrdinalIgnoreCase))
                    throw new CeviriHatasi(CeviriHataTuru.KotaDoldu,
                        "Ücretsiz çeviri servisinin günlük kullanım sınırı doldu. Daha sonra tekrar deneyin.");
                if (durum != 200)
                {
                    string neden = !string.IsNullOrWhiteSpace(ayrinti) ? ayrinti : ceviri;
                    throw new CeviriHatasi(CeviriHataTuru.ServisHatasi, $"Çeviri servisi isteği kabul etmedi ({durum}): {neden}");
                }
                if (string.IsNullOrWhiteSpace(ceviri))
                    throw new CeviriHatasi(CeviriHataTuru.GecersizCevap, "Çeviri servisi boş bir sonuç döndürdü.");

                return new CeviriKaydi
                {
                    Zaman = DateTime.Now,
                    KaynakDil = kaynakDil,
                    HedefDil = hedefDil,
                    KaynakMetin = metin,
                    CevrilenMetin = WebUtility.HtmlDecode(ceviri),
                    EslesmeOrani = SayiOku(veri, "match")
                };
            }
            catch (JsonException ex)
            {
                throw new CeviriHatasi(CeviriHataTuru.GecersizCevap, "Çeviri servisinin cevabı okunamadı (geçersiz JSON).", ex);
            }
        }

        /// <summary>MyMemory bazı alanları sayı, bazen de metin ("200") olarak gönderir; ikisini de okur.</summary>
        private static double? SayiOku(JsonElement nesne, string alan)
        {
            if (!nesne.TryGetProperty(alan, out JsonElement deger))
                return null;
            if (deger.ValueKind == JsonValueKind.Number)
                return deger.GetDouble();
            if (deger.ValueKind == JsonValueKind.String &&
                double.TryParse(deger.GetString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double sonuc))
                return sonuc;
            return null;
        }
    }
}
