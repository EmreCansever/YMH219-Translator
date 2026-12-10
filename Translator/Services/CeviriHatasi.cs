namespace Translator.Services
{
    /// <summary>Hata türleri: arayüz, türe göre farklı simge ve öneri gösterebilir.</summary>
    public enum CeviriHataTuru
    {
        GecersizGirdi,
        BaglantiYok,
        ZamanAsimi,
        ServisHatasi,
        KotaDoldu,
        GecersizCevap
    }

    /// <summary>
    /// Çeviri sırasında oluşan, kullanıcıya gösterilebilir (anlaşılır) mesaj taşıyan hata.
    /// Alt seviyedeki teknik hata InnerException olarak saklanır.
    /// </summary>
    public class CeviriHatasi : Exception
    {
        public CeviriHatasi(CeviriHataTuru tur, string mesaj, Exception? icHata = null) : base(mesaj, icHata)
        {
            Tur = tur;
        }

        public CeviriHataTuru Tur { get; }
    }
}
