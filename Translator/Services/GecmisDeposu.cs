using System.Text;
using System.Text.Json;
using Translator.Models;

namespace Translator.Services
{
    /// <summary>
    /// Çeviri geçmişini bellekte tutar, JSON olarak kalıcı saklar ve TXT olarak dışa aktarır.
    /// Dosya: %LocalAppData%\YMH219-Translator\gecmis.json
    /// </summary>
    public class GecmisDeposu
    {
        private static readonly JsonSerializerOptions JsonAyarlari = new JsonSerializerOptions { WriteIndented = true };
        private readonly List<CeviriKaydi> kayitlar = new List<CeviriKaydi>();

        public GecmisDeposu(string? dosyaYolu = null)
        {
            DosyaYolu = dosyaYolu ?? Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YMH219-Translator", "gecmis.json");
        }

        public string DosyaYolu { get; }
        public int AzamiKayit { get; set; } = 200;

        /// <summary>En yeni kayıt başta olacak şekilde.</summary>
        public IReadOnlyList<CeviriKaydi> Kayitlar => kayitlar;

        public void Ekle(CeviriKaydi kayit)
        {
            kayitlar.Insert(0, kayit);
            if (kayitlar.Count > AzamiKayit)
                kayitlar.RemoveRange(AzamiKayit, kayitlar.Count - AzamiKayit);
        }

        public void Temizle() => kayitlar.Clear();

        /// <summary>Dosya yoksa boş geçmişle başlar; bozuksa hata fırlatır (arayüz bildirir).</summary>
        public void Yukle()
        {
            kayitlar.Clear();
            if (!File.Exists(DosyaYolu))
                return;
            string json = File.ReadAllText(DosyaYolu, Encoding.UTF8);
            List<CeviriKaydi>? okunan = JsonSerializer.Deserialize<List<CeviriKaydi>>(json);
            if (okunan != null)
                kayitlar.AddRange(okunan);
        }

        public void Kaydet()
        {
            string? klasor = Path.GetDirectoryName(DosyaYolu);
            if (!string.IsNullOrEmpty(klasor))
                Directory.CreateDirectory(klasor);
            File.WriteAllText(DosyaYolu, JsonSerializer.Serialize(kayitlar, JsonAyarlari), Encoding.UTF8);
        }

        public void TxtOlarakDisaAktar(string yol)
        {
            using var yazici = new StreamWriter(yol, false, new UTF8Encoding(true));
            yazici.WriteLine("YMH219 Translator - Çeviri Geçmişi");
            yazici.WriteLine($"Oluşturulma: {DateTime.Now:dd.MM.yyyy HH:mm}   Kayıt sayısı: {kayitlar.Count}");
            yazici.WriteLine(new string('=', 60));
            foreach (CeviriKaydi k in kayitlar)
            {
                yazici.WriteLine($"[{k.Zaman:dd.MM.yyyy HH:mm:ss}] {k.DilCifti}");
                yazici.WriteLine($"  Kaynak : {k.KaynakMetin}");
                yazici.WriteLine($"  Çeviri : {k.CevrilenMetin}");
                yazici.WriteLine();
            }
        }
    }
}
