using System.Text.Json;
using Translator.Models;
using Translator.Services;

namespace Translator
{
    public class AnaForm : Form
    {
        private readonly ICeviriServisi servis = new CeviriServisi();
        private readonly GecmisDeposu gecmis = new GecmisDeposu();
        private readonly Seslendirici seslendirici = new Seslendirici();
        private CancellationTokenSource? iptalKaynagi;

        private readonly ComboBox cmbKaynak = new ComboBox();
        private readonly ComboBox cmbHedef = new ComboBox();
        private readonly Button btnTakas = new Button();
        private readonly TextBox txtKaynak = new TextBox();
        private readonly TextBox txtCeviri = new TextBox();
        private readonly Label lblKarakter = new Label();
        private readonly Label lblEslesme = new Label();
        private readonly Button btnCevir = new Button();
        private readonly Button btnIptal = new Button();
        private readonly Button btnTemizle = new Button();
        private readonly Button btnKopyala = new Button();
        private readonly Button btnSesli = new Button();
        private readonly ProgressBar pbBekleme = new ProgressBar();
        private readonly ListView lvGecmis = new ListView();
        private readonly Button btnDisaAktar = new Button();
        private readonly Button btnGecmisTemizle = new Button();
        private readonly Label lblDurum = new Label();

        public AnaForm()
        {
            Text = "YMH219 Çok Dilli Sözlük ve Çeviri";
            Font = new Font("Segoe UI", 10F);
            Size = new Size(1150, 780);
            MinimumSize = new Size(900, 620);
            StartPosition = FormStartPosition.CenterScreen;
            KeyPreview = true;

            ArayuzuOlustur();
            DilleriDoldur();

            KeyDown += AnaForm_KeyDown;
            seslendirici.OkumaBitti += (s, e) => UiIs(() => btnSesli.Text = "🔊 Sesli Oku");
            Shown += (s, e) => GecmisiYukle();
        }

        // ---------------- Arayüz ----------------

        private void ArayuzuOlustur()
        {
            var ana = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(10, 6, 10, 6) };
            ana.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            ana.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            ana.RowStyles.Add(new RowStyle(SizeType.Percent, 45));

            // 1) Dil seçimi
            var dilSatiri = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
            dilSatiri.Controls.Add(Etiket("Kaynak dil:"));
            ComboHazirla(cmbKaynak);
            dilSatiri.Controls.Add(cmbKaynak);
            btnTakas.Text = "⇄";
            btnTakas.Width = 50;
            btnTakas.Height = 32;
            btnTakas.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btnTakas.Margin = new Padding(10, 3, 10, 3);
            btnTakas.Click += (s, e) => DilleriTakasEt();
            new ToolTip().SetToolTip(btnTakas, "Dilleri ve metinleri yer değiştir");
            dilSatiri.Controls.Add(btnTakas);
            dilSatiri.Controls.Add(Etiket("Hedef dil:"));
            ComboHazirla(cmbHedef);
            dilSatiri.Controls.Add(cmbHedef);
            dilSatiri.Controls.Add(new Label
            {
                Text = $"Servis: {servis.ServisAdi}",
                AutoSize = true,
                ForeColor = Color.DimGray,
                Margin = new Padding(24, 9, 3, 3)
            });

            // 2) Metin kutuları
            var metinler = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
            metinler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            metinler.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            MetinKutusu(txtKaynak, saltOkunur: false);
            txtKaynak.PlaceholderText = "Çevrilecek metni yazın... (Ctrl+Enter ile çevir)";
            txtKaynak.MaxLength = servis.AzamiKarakter;
            txtKaynak.TextChanged += (s, e) => KarakterSayaciniGuncelle();
            lblKarakter.Dock = DockStyle.Bottom;
            lblKarakter.Height = 24;
            lblKarakter.TextAlign = ContentAlignment.MiddleRight;
            lblKarakter.ForeColor = Color.DimGray;
            var grpKaynak = new GroupBox { Text = "Kaynak metin", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpKaynak.Controls.Add(txtKaynak);
            grpKaynak.Controls.Add(lblKarakter);

            MetinKutusu(txtCeviri, saltOkunur: true);
            txtCeviri.BackColor = Color.FromArgb(245, 248, 255);
            lblEslesme.Dock = DockStyle.Bottom;
            lblEslesme.Height = 24;
            lblEslesme.TextAlign = ContentAlignment.MiddleRight;
            lblEslesme.ForeColor = Color.DimGray;
            var grpCeviri = new GroupBox { Text = "Çeviri", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpCeviri.Controls.Add(txtCeviri);
            grpCeviri.Controls.Add(lblEslesme);

            metinler.Controls.Add(grpKaynak, 0, 0);
            metinler.Controls.Add(grpCeviri, 1, 0);

            // 3) Butonlar
            var butonlar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, WrapContents = true };
            Buton(btnCevir, "🌐 Çevir", async (s, e) => await CevirAsync());
            btnCevir.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            Buton(btnIptal, "İptal", (s, e) => iptalKaynagi?.Cancel());
            btnIptal.Enabled = false;
            Buton(btnTemizle, "Temizle", (s, e) => { txtKaynak.Clear(); txtCeviri.Clear(); lblEslesme.Text = ""; txtKaynak.Focus(); });
            Buton(btnKopyala, "📋 Çeviriyi Kopyala", (s, e) => CeviriyiKopyala());
            Buton(btnSesli, "🔊 Sesli Oku", (s, e) => SesliOku());
            pbBekleme.Style = ProgressBarStyle.Marquee;
            pbBekleme.Size = new Size(160, 18);
            pbBekleme.Margin = new Padding(12, 10, 3, 3);
            pbBekleme.Visible = false;
            butonlar.Controls.AddRange(new Control[] { btnCevir, btnIptal, btnTemizle, btnKopyala, btnSesli, pbBekleme });

            // 4) Geçmiş
            lvGecmis.Dock = DockStyle.Fill;
            lvGecmis.View = View.Details;
            lvGecmis.FullRowSelect = true;
            lvGecmis.GridLines = true;
            lvGecmis.MultiSelect = false;
            lvGecmis.HideSelection = false;
            lvGecmis.Columns.Add("Zaman", 175);
            lvGecmis.Columns.Add("Diller", 90);
            lvGecmis.Columns.Add("Kaynak metin", 380);
            lvGecmis.Columns.Add("Çeviri", 400);
            lvGecmis.SelectedIndexChanged += LvGecmis_SelectedIndexChanged;

            var gecmisButonlari = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
            Buton(btnDisaAktar, "Geçmişi TXT'ye Aktar...", (s, e) => GecmisiDisaAktar());
            Buton(btnGecmisTemizle, "Geçmişi Temizle", (s, e) => GecmisiTemizle());
            gecmisButonlari.Controls.AddRange(new Control[] { btnDisaAktar, btnGecmisTemizle });

            var grpGecmis = new GroupBox { Text = "Çeviri geçmişi (seçince metinler yukarı yüklenir)", Dock = DockStyle.Fill, Padding = new Padding(8) };
            grpGecmis.Controls.Add(lvGecmis);
            grpGecmis.Controls.Add(gecmisButonlari);

            ana.Controls.Add(dilSatiri, 0, 0);
            ana.Controls.Add(metinler, 0, 1);
            ana.Controls.Add(butonlar, 0, 2);
            ana.Controls.Add(grpGecmis, 0, 3);

            lblDurum.Dock = DockStyle.Bottom;
            lblDurum.Height = 28;
            lblDurum.TextAlign = ContentAlignment.MiddleLeft;
            lblDurum.Padding = new Padding(10, 0, 0, 0);
            DurumGoster("Hazır.", DurumTuru.Bilgi);

            Controls.Add(ana);
            Controls.Add(lblDurum);
            KarakterSayaciniGuncelle();
        }

        private static Label Etiket(string metin) =>
            new Label { Text = metin, AutoSize = true, Margin = new Padding(3, 9, 3, 3) };

        private static void ComboHazirla(ComboBox combo)
        {
            combo.DropDownStyle = ComboBoxStyle.DropDownList;
            combo.Width = 230;
            combo.Margin = new Padding(3, 5, 3, 3);
        }

        private static void MetinKutusu(TextBox kutu, bool saltOkunur)
        {
            kutu.Multiline = true;
            kutu.ScrollBars = ScrollBars.Vertical;
            kutu.Dock = DockStyle.Fill;
            kutu.Font = new Font("Segoe UI", 13F);
            kutu.ReadOnly = saltOkunur;
        }

        private static void Buton(Button buton, string metin, EventHandler tiklama)
        {
            buton.Text = metin;
            buton.AutoSize = true;
            buton.Padding = new Padding(6, 3, 6, 3);
            buton.Click += tiklama;
        }

        private void DilleriDoldur()
        {
            cmbKaynak.Items.AddRange(Dil.Tumu.ToArray<object>());
            cmbHedef.Items.AddRange(Dil.Tumu.ToArray<object>());
            cmbKaynak.SelectedItem = Dil.KodaGore("tr");
            cmbHedef.SelectedItem = Dil.KodaGore("en");
        }

        // ---------------- Çeviri ----------------

        private async Task CevirAsync()
        {
            if (cmbKaynak.SelectedItem is not Dil kaynak || cmbHedef.SelectedItem is not Dil hedef)
                return;

            iptalKaynagi = new CancellationTokenSource();
            txtCeviri.Clear();
            lblEslesme.Text = "";
            CalisiyorGoster(true);
            DurumGoster($"Çevriliyor ({kaynak.Ad} → {hedef.Ad})...", DurumTuru.Bekleme);

            try
            {
                CeviriKaydi kayit = await servis.CevirAsync(txtKaynak.Text, kaynak.Kod, hedef.Kod, iptalKaynagi.Token);
                txtCeviri.Text = kayit.CevrilenMetin;
                lblEslesme.Text = kayit.EslesmeOrani is double oran ? $"Eşleşme oranı: %{oran * 100:0}" : "";

                gecmis.Ekle(kayit);
                GecmisiGoster();
                GecmisiKaydet();
                DurumGoster($"Çeviri tamamlandı ({kaynak.Ad} → {hedef.Ad}).", DurumTuru.Basari);
            }
            catch (CeviriHatasi ex)
            {
                DurumGoster(ex.Message.Replace('\n', ' '), DurumTuru.Hata);
                MessageBoxIcon simge = ex.Tur == CeviriHataTuru.GecersizGirdi ? MessageBoxIcon.Information : MessageBoxIcon.Warning;
                string baslik = ex.Tur switch
                {
                    CeviriHataTuru.GecersizGirdi => "Eksik / Geçersiz Girdi",
                    CeviriHataTuru.BaglantiYok => "Bağlantı Hatası",
                    CeviriHataTuru.ZamanAsimi => "Zaman Aşımı",
                    CeviriHataTuru.KotaDoldu => "Kullanım Sınırı",
                    _ => "Çeviri Servisi Hatası"
                };
                MessageBox.Show(this, ex.Message, baslik, MessageBoxButtons.OK, simge);
            }
            catch (OperationCanceledException)
            {
                DurumGoster("Çeviri iptal edildi.", DurumTuru.Bilgi);
            }
            finally
            {
                CalisiyorGoster(false);
                iptalKaynagi.Dispose();
                iptalKaynagi = null;
            }
        }

        private void CalisiyorGoster(bool calisiyor)
        {
            btnCevir.Enabled = !calisiyor;
            btnTakas.Enabled = !calisiyor;
            cmbKaynak.Enabled = cmbHedef.Enabled = !calisiyor;
            btnIptal.Enabled = calisiyor;
            pbBekleme.Visible = calisiyor;
            UseWaitCursor = false;
        }

        private void DilleriTakasEt()
        {
            object? k = cmbKaynak.SelectedItem;
            cmbKaynak.SelectedItem = cmbHedef.SelectedItem;
            cmbHedef.SelectedItem = k;
            if (txtCeviri.TextLength > 0)
            {
                txtKaynak.Text = txtCeviri.Text;
                txtCeviri.Clear();
                lblEslesme.Text = "";
            }
        }

        private void KarakterSayaciniGuncelle()
        {
            lblKarakter.Text = $"{txtKaynak.TextLength} / {servis.AzamiKarakter} karakter";
            lblKarakter.ForeColor = txtKaynak.TextLength >= servis.AzamiKarakter ? Color.Firebrick : Color.DimGray;
        }

        private void AnaForm_KeyDown(object? sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter && btnCevir.Enabled)
            {
                e.SuppressKeyPress = true;
                btnCevir.PerformClick();
            }
        }

        private void CeviriyiKopyala()
        {
            if (txtCeviri.TextLength == 0)
            {
                DurumGoster("Kopyalanacak bir çeviri yok.", DurumTuru.Bilgi);
                return;
            }
            try
            {
                Clipboard.SetText(txtCeviri.Text);
                DurumGoster("Çeviri panoya kopyalandı.", DurumTuru.Basari);
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                DurumGoster("Pano şu an kullanılamıyor, tekrar deneyin.", DurumTuru.Hata);
            }
        }

        private void SesliOku()
        {
            if (seslendirici.Okuyor)
            {
                seslendirici.Durdur();
                btnSesli.Text = "🔊 Sesli Oku";
                return;
            }
            if (txtCeviri.TextLength == 0 || cmbHedef.SelectedItem is not Dil hedef)
            {
                DurumGoster("Sesli okunacak bir çeviri yok.", DurumTuru.Bilgi);
                return;
            }

            string? ses = seslendirici.UygunSes(hedef.KulturKodu);
            if (ses == null)
            {
                DialogResult secim = MessageBox.Show(this,
                    $"Bu bilgisayarda {hedef.Ad} için yüklü bir Windows sesi bulunamadı.\nMetin varsayılan sesle (farklı bir aksanla) okunsun mu?",
                    "Ses Bulunamadı", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (secim != DialogResult.Yes)
                    return;
            }

            try
            {
                seslendirici.Oku(txtCeviri.Text, ses);
                btnSesli.Text = "■ Okumayı Durdur";
                DurumGoster(ses != null ? $"Sesli okunuyor: {ses}" : "Varsayılan sesle okunuyor.", DurumTuru.Bilgi);
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is ArgumentException || ex is PlatformNotSupportedException)
            {
                MessageBox.Show(this, "Metin sesli okunamadı: " + ex.Message, "Sesli Okuma", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        // ---------------- Geçmiş ----------------

        private void GecmisiYukle()
        {
            try
            {
                gecmis.Yukle();
                if (gecmis.Kayitlar.Count > 0)
                    DurumGoster($"{gecmis.Kayitlar.Count} kayıtlık çeviri geçmişi yüklendi.", DurumTuru.Bilgi);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is JsonException)
            {
                DurumGoster("Çeviri geçmişi okunamadı, boş geçmişle başlandı: " + ex.Message, DurumTuru.Hata);
            }
            GecmisiGoster();
        }

        private void GecmisiKaydet()
        {
            try
            {
                gecmis.Kaydet();
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                DurumGoster("Geçmiş dosyaya kaydedilemedi: " + ex.Message, DurumTuru.Hata);
            }
        }

        private void GecmisiGoster()
        {
            lvGecmis.BeginUpdate();
            lvGecmis.Items.Clear();
            foreach (CeviriKaydi k in gecmis.Kayitlar)
            {
                lvGecmis.Items.Add(new ListViewItem(new[]
                {
                    k.Zaman.ToString("dd.MM.yyyy HH:mm:ss"),
                    k.DilCifti,
                    TekSatir(k.KaynakMetin),
                    TekSatir(k.CevrilenMetin)
                }) { Tag = k });
            }
            lvGecmis.EndUpdate();
            btnDisaAktar.Enabled = btnGecmisTemizle.Enabled = gecmis.Kayitlar.Count > 0;
        }

        private static string TekSatir(string metin) => metin.Replace("\r", " ").Replace("\n", " ");

        private void LvGecmis_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (lvGecmis.SelectedItems.Count == 0 || lvGecmis.SelectedItems[0].Tag is not CeviriKaydi k)
                return;
            cmbKaynak.SelectedItem = Dil.KodaGore(k.KaynakDil) ?? cmbKaynak.SelectedItem;
            cmbHedef.SelectedItem = Dil.KodaGore(k.HedefDil) ?? cmbHedef.SelectedItem;
            txtKaynak.Text = k.KaynakMetin;
            txtCeviri.Text = k.CevrilenMetin;
            lblEslesme.Text = k.EslesmeOrani is double oran ? $"Eşleşme oranı: %{oran * 100:0}" : "";
        }

        private void GecmisiDisaAktar()
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Metin dosyası (*.txt)|*.txt",
                FileName = $"ceviri_gecmisi_{DateTime.Now:yyyyMMdd_HHmm}.txt"
            };
            if (dialog.ShowDialog(this) != DialogResult.OK)
                return;
            try
            {
                gecmis.TxtOlarakDisaAktar(dialog.FileName);
                DurumGoster("Geçmiş kaydedildi: " + dialog.FileName, DurumTuru.Basari);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                MessageBox.Show(this, ex.Message, "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void GecmisiTemizle()
        {
            if (MessageBox.Show(this, "Tüm çeviri geçmişi silinsin mi?", "Geçmişi Temizle",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            gecmis.Temizle();
            GecmisiKaydet();
            GecmisiGoster();
            DurumGoster("Geçmiş temizlendi.", DurumTuru.Bilgi);
        }

        // ---------------- Yardımcılar ----------------

        private enum DurumTuru { Bilgi, Bekleme, Basari, Hata }

        private void DurumGoster(string metin, DurumTuru tur)
        {
            lblDurum.Text = $"{DateTime.Now:HH:mm:ss}   {metin}";
            (lblDurum.BackColor, lblDurum.ForeColor) = tur switch
            {
                DurumTuru.Bekleme => (Color.FromArgb(255, 243, 205), Color.FromArgb(102, 77, 3)),
                DurumTuru.Basari => (Color.FromArgb(212, 237, 218), Color.FromArgb(21, 87, 36)),
                DurumTuru.Hata => (Color.FromArgb(248, 215, 218), Color.FromArgb(114, 28, 36)),
                _ => (Color.FromArgb(236, 239, 241), Color.Black)
            };
        }

        private void UiIs(Action is_)
        {
            if (IsDisposed)
                return;
            if (InvokeRequired)
                BeginInvoke(is_);
            else
                is_();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            iptalKaynagi?.Cancel();
            seslendirici.Dispose();
            base.OnFormClosed(e);
        }
    }
}
