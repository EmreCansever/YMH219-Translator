using Translator.Models;

namespace Translator.Services
{
    /// <summary>Bir çeviri sağlayıcısının uyması gereken sözleşme (başka bir API eklemek için).</summary>
    public interface ICeviriServisi
    {
        string ServisAdi { get; }
        int AzamiKarakter { get; }
        Task<CeviriKaydi> CevirAsync(string metin, string kaynakDil, string hedefDil, CancellationToken iptal = default);
    }
}
