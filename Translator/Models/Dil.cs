namespace Translator.Models
{
    /// <summary>Çeviri servisinin desteklediği bir dil: ISO kodu ve Türkçe adı.</summary>
    public record Dil(string Kod, string Ad, string KulturKodu)
    {
        public override string ToString() => $"{Ad} ({Kod})";

        /// <summary>Arayüzdeki hazır dil listesi.</summary>
        public static IReadOnlyList<Dil> Tumu { get; } = new List<Dil>
        {
            new Dil("tr", "Türkçe", "tr-TR"),
            new Dil("en", "İngilizce", "en-US"),
            new Dil("de", "Almanca", "de-DE"),
            new Dil("fr", "Fransızca", "fr-FR"),
            new Dil("es", "İspanyolca", "es-ES"),
            new Dil("it", "İtalyanca", "it-IT"),
            new Dil("pt", "Portekizce", "pt-PT"),
            new Dil("nl", "Felemenkçe", "nl-NL"),
            new Dil("ru", "Rusça", "ru-RU"),
            new Dil("ar", "Arapça", "ar-SA"),
            new Dil("ja", "Japonca", "ja-JP"),
            new Dil("ko", "Korece", "ko-KR"),
            new Dil("zh-CN", "Çince (Basitleştirilmiş)", "zh-CN"),
            new Dil("az", "Azerbaycanca", "az-Latn-AZ")
        };

        public static Dil? KodaGore(string kod) => Tumu.FirstOrDefault(d => d.Kod.Equals(kod, StringComparison.OrdinalIgnoreCase));
    }
}
