using System.Speech.Synthesis;

namespace Translator.Services
{
    /// <summary>
    /// Çevrilen metni Windows'ta yüklü seslerle (System.Speech) okur.
    /// Hedef dile uygun ses yoksa bunu bildirir; varsayılan sesle okumak isteğe bağlıdır.
    /// </summary>
    public sealed class Seslendirici : IDisposable
    {
        private readonly SpeechSynthesizer sentezleyici = new SpeechSynthesizer();

        public Seslendirici()
        {
            sentezleyici.SetOutputToDefaultAudioDevice();
            sentezleyici.SpeakCompleted += (s, e) => OkumaBitti?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler? OkumaBitti;

        public bool Okuyor => sentezleyici.State == SynthesizerState.Speaking;

        /// <summary>Verilen kültür (ör. "en-US" veya yalnızca "en") için yüklü bir ses var mı?</summary>
        public string? UygunSes(string kulturKodu)
        {
            string dil = kulturKodu.Split('-')[0];
            var sesler = sentezleyici.GetInstalledVoices().Where(v => v.Enabled).Select(v => v.VoiceInfo).ToList();
            VoiceInfo? tam = sesler.FirstOrDefault(v => v.Culture.Name.Equals(kulturKodu, StringComparison.OrdinalIgnoreCase));
            VoiceInfo? ayniDil = sesler.FirstOrDefault(v => v.Culture.TwoLetterISOLanguageName.Equals(dil, StringComparison.OrdinalIgnoreCase));
            return (tam ?? ayniDil)?.Name;
        }

        public void Oku(string metin, string? sesAdi)
        {
            Durdur();
            if (sesAdi != null)
                sentezleyici.SelectVoice(sesAdi);
            sentezleyici.SpeakAsync(metin);
        }

        public void Durdur()
        {
            if (sentezleyici.State != SynthesizerState.Ready)
                sentezleyici.SpeakAsyncCancelAll();
        }

        public void Dispose() => sentezleyici.Dispose();
    }
}
