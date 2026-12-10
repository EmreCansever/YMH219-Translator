namespace Translator.Models
{
    /// <summary>Tamamlanmış bir çeviri: geçmiş listesinde ve geçmiş dosyasında tutulur.</summary>
    public class CeviriKaydi
    {
        public DateTime Zaman { get; set; } = DateTime.Now;
        public string KaynakDil { get; set; } = "";
        public string HedefDil { get; set; } = "";
        public string KaynakMetin { get; set; } = "";
        public string CevrilenMetin { get; set; } = "";

        /// <summary>Servisin bildirdiği eşleşme/kalite oranı (0-1). Bilinmiyorsa null.</summary>
        public double? EslesmeOrani { get; set; }

        public string DilCifti => $"{KaynakDil} → {HedefDil}";
    }
}
