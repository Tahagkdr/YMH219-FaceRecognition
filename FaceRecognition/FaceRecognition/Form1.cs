using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using OpenCvSharp;

namespace FaceRecognition
{
    public partial class Form1 : Form
    {
        private const string ModelDosyasi = "haarcascade_frontalface_default.xml";
        private readonly YuzTanima tanima = new YuzTanima();
        private readonly System.Windows.Forms.Timer zamanlayici =
            new System.Windows.Forms.Timer { Interval = 60 };

        private readonly Button btnBaslat = Dugme("Kamera Başlat");
        private readonly Button btnDurdur = Dugme("Kamera Durdur");
        private readonly Button btnResim = Dugme("Görüntü Seç");
        private readonly TextBox txtEtiket = new TextBox { Width = 130, PlaceholderText = "Etiket (ad)" };
        private readonly Button btnOrnek = Dugme("Örnek Ekle");
        private readonly PictureBox resimKutusu = new PictureBox
        { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Black };
        private readonly Label lblSonuc = AltYazi("Sonuç: -");
        private readonly Label lblDurum = AltYazi("Hazır");

        private VideoCapture? kamera;
        private Mat? sonKare;

        public Form1()
        {
            InitializeComponent();
            Text = "Yüz Tanıma";
            ClientSize = new System.Drawing.Size(900, 650);

            var panel = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true };
            panel.Controls.AddRange(new Control[]
                { btnBaslat, btnDurdur, btnResim, txtEtiket, btnOrnek });

            Controls.Add(resimKutusu);
            Controls.Add(lblSonuc);
            Controls.Add(lblDurum);
            Controls.Add(panel);

            btnBaslat.Click += btnBaslat_Click;
            btnDurdur.Click += (s, e) => KamerayiDurdur();
            btnResim.Click += btnResim_Click;
            btnOrnek.Click += btnOrnek_Click;
            zamanlayici.Tick += Zamanlayici_Tick;
            FormClosing += (s, e) => KamerayiDurdur();
            btnDurdur.Enabled = false;
        }

        private static Button Dugme(string yazi) => new Button { Text = yazi, AutoSize = true };

        private static Label AltYazi(string yazi) => new Label
        { Text = yazi, Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6) };

        private bool ModelHazirla()
        {
            if (tanima.Hazir)
                return true;

            string dosya = Path.Combine(AppContext.BaseDirectory, ModelDosyasi);
            if (!File.Exists(dosya))
            {
                using var pencere = new OpenFileDialog
                { Title = ModelDosyasi + " dosyasını seçin", Filter = "XML dosyası (*.xml)|*.xml" };

                if (pencere.ShowDialog() != DialogResult.OK)
                {
                    MessageBox.Show("Model dosyası bulunamadı.");
                    return false;
                }

                dosya = pencere.FileName;
            }

            try
            {
                tanima.ModelYukle(dosya);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Model yüklenemedi: " + ex.Message);
                return false;
            }
        }

        private void btnBaslat_Click(object? sender, EventArgs e)
        {
            if (!ModelHazirla())
                return;

            try
            {
                kamera = new VideoCapture(0, VideoCaptureAPIs.DSHOW);
                if (!kamera.IsOpened())
                    throw new InvalidOperationException("Kamera bulunamadı veya kullanımda.");

                btnBaslat.Enabled = false;
                btnDurdur.Enabled = true;
                lblDurum.Text = "● Kamera açık";
                zamanlayici.Start();
            }
            catch (Exception ex)
            {
                KamerayiDurdur();
                MessageBox.Show("Kamera açılamadı: " + ex.Message);
            }
        }

        private void KamerayiDurdur()
        {
            zamanlayici.Stop();
            kamera?.Dispose();
            kamera = null;
            btnBaslat.Enabled = true;
            btnDurdur.Enabled = false;
            lblDurum.Text = "Kamera kapalı";
        }

        private void Zamanlayici_Tick(object? sender, EventArgs e)
        {
            if (kamera == null)
                return;

            try
            {
                var kare = new Mat();
                if (!kamera.Read(kare) || kare.Empty())
                {
                    kare.Dispose();
                    throw new InvalidOperationException("Kameradan görüntü alınamadı.");
                }

                sonKare?.Dispose();
                sonKare = kare;
                Goster(sonKare);
            }
            catch (Exception ex)
            {
                KamerayiDurdur();
                MessageBox.Show("Kamera hatası: " + ex.Message);
            }
        }

        private void Goster(Mat kare)
        {
            using Mat cizim = kare.Clone();
            List<string> sonuclar = tanima.Isaretle(cizim);

            using var akis = new MemoryStream(cizim.ToBytes(".bmp"));
            using var gecici = new Bitmap(akis);
            Image? eski = resimKutusu.Image;
            resimKutusu.Image = new Bitmap(gecici);
            eski?.Dispose();

            lblSonuc.Text = sonuclar.Count == 0
                ? "Sonuç: yüz bulunamadı"
                : "Sonuç: " + string.Join(" | ", sonuclar);
        }

        private void btnResim_Click(object? sender, EventArgs e)
        {
            KamerayiDurdur();
            if (!ModelHazirla())
                return;

            using var pencere = new OpenFileDialog
            { Filter = "Resim dosyaları|*.jpg;*.jpeg;*.png;*.bmp" };

            if (pencere.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                Mat resim = Cv2.ImDecode(File.ReadAllBytes(pencere.FileName), ImreadModes.Color);
                if (resim.Empty())
                {
                    resim.Dispose();
                    throw new InvalidDataException("Resim okunamadı.");
                }

                sonKare?.Dispose();
                sonKare = resim;
                Goster(sonKare);
                lblDurum.Text = "Resim yüklendi";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Resim açılamadı: " + ex.Message);
            }
        }

        private void btnOrnek_Click(object? sender, EventArgs e)
        {
            string etiket = txtEtiket.Text.Trim();

            if (etiket.Length == 0 || etiket.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                MessageBox.Show("Geçerli bir etiket yazın.");
                return;
            }

            if (sonKare == null)
            {
                MessageBox.Show("Önce kamerayı başlatın veya resim seçin.");
                return;
            }

            try
            {
                int adet = tanima.OrnekEkle(sonKare, etiket);
                lblDurum.Text = $"{etiket} için {adet}. örnek kaydedildi";

                if (kamera == null)
                    Goster(sonKare);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Örnek eklenemedi: " + ex.Message);
            }
        }
    }
}